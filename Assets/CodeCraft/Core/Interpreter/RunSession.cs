using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Interprets a workspace snapshot. CodecraftBlockEditor ticks the scheduler and disposes it to stop
    /// pending work.
    /// </summary>
    public partial class RunSession : IDisposable
    {
        /// <summary>
        /// Associates one IBlockHost with its motion queue so concurrent flows can address the original or
        /// a specific clone.
        /// </summary>
        internal class Actor
        {
            public int id, positionOwner, speechVersion;
            public IBlockHost host;
            public bool clone;
            public readonly LinkedList<int> positionQueue = new LinkedList<int>();
        }

        /// <summary>
        /// Carries a document, arguments and control flow state through one sequence or function
        /// invocation.
        /// </summary>
        internal class Scope
        {
            public WorkspaceDocument document;
            public Dictionary<string, BlockValue> arguments;
            public bool returning;
            public string flow;
            public int depth;
            public BlockValue result = new BlockValue(null);
        }

        /// <summary>
        /// Tracks one independently scheduled flow, including its actor, current block, completion and
        /// error state.
        /// </summary>
        public class Fiber
        {
            public int id;
            internal BlockNode current;
            public string blockId => current?.id;
            public string error;
            public string eventId;
            public bool done;
            internal Actor actor;
            internal BlockTrigger trigger;
            internal Stack<IEnumerator> stack = new Stack<IEnumerator>();
            internal double wake;
            internal double nextStatementTime;
            internal Fiber precedingEvent;
        }

        /// <summary>Records the scheduler time at which a waiting flow can resume.</summary>
        class Delay
        {
            public double until;
        }

        readonly WorkspaceDocument document;
        readonly BlockCatalog catalog;
        readonly List<Actor> actors = new List<Actor>();
        readonly ExecutionRegistry registry;
        public RunOptions Options { get; }

        readonly List<Fiber> fibers = new List<Fiber>();
        readonly Random random;
        readonly GameScope game;
        readonly GameScope.Function[] gameFunctions;
        readonly HashSet<BlockNode> validatedGameFunctions = new HashSet<BlockNode>();
        readonly List<string> trace = new List<string>();
        int nextId, nextActorId, roundRobin;
        bool stopped, stepping, disposed;
        public int CloneCount => actors.Count(actor => actor.clone);
        int completedStatements;
        public bool Paused { get; set; }

        public double Clock { get; private set; }

        public int InstructionBudget { get; set; } = 512;
        public IReadOnlyList<Fiber> Fibers => fibers;
        public IReadOnlyList<string> Trace => trace;
        // Statements report their resolved inputs, expressions report the value actually returned.
        internal event Action<Fiber, BlockNode, IReadOnlyDictionary<string, BlockValue>, BlockValue> Logged;
        public IReadOnlyDictionary<string, BlockValue> Variables => game.Values;
        public bool Running => fibers.Any(f => !f.done);
        public RunSession(
            WorkspaceDocument source,
            BlockCatalog catalog,
            IBlockHost host,
            ExecutionRegistry registry = null,
            int seed = 1,
            RunOptions options = null,
            GameScope game = null
        )
        {
            Options = options ?? new RunOptions();
            InstructionBudget = Options.InstructionBudget;
            source.Validate(catalog);
            document = source.Clone();
            this.catalog = catalog;
            this.game = game ?? new GameScope();
            gameFunctions = this.game.SnapshotFunctions(source, document);
            actors.Add(new Actor { id = ++nextActorId, host = host });
            this.registry = registry ?? new ExecutionRegistry();
            random = new Random(seed);
            ValidateControlScopes(document, document.Roots);
            if (gameFunctions.GroupBy(f => f.Name).Any(group => group.Count() > 1))
                throw new InvalidOperationException("Duplicate function name.");

            this.game.InitializeValues(document);
            foreach (var block in MatchingEvents(BlockTrigger.RunStarted))
                Spawn(block);
            this.game.Runs.Add(this);
        }

        Fiber Spawn(BlockNode hat, Actor actor = null, bool skipIfFull = false)
        {
            if (fibers.Count(f => !f.done) >= Options.MaximumFlows)
            {
                if (skipIfFull)
                    return null;
                throw new InvalidOperationException("Too many active flows");
            }
            var f = new Fiber
            {
                actor = actor ?? actors[0],
                trigger = catalog[hat.type].Implementation.Trigger,
                id = ++nextId
            };
            f.stack.Push(Sequence(hat.Link("$next"), new Scope { document = document }, f, hat));
            fibers.Add(f);
            return f;
        }

        void ValidateControlScopes(WorkspaceDocument program, IEnumerable<BlockNode> roots)
        {
            var pending = new Stack<(string id, ControlScope scope)>();
            foreach (var root in roots)
                pending.Push((root.id, ControlScope.None));
            while (pending.Count > 0)
            {
                var item = pending.Pop();
                var block = program.Get(item.id);
                if (block.disabled)
                    continue;
                var definition = catalog[block.type];
                if (definition.missing)
                    throw new InvalidOperationException("Install the missing block pack: " + block.type + " [block " + block.id + "]");

                var required = definition.Implementation?.RequiredScope ?? ControlScope.None;
                if ((required & item.scope) != required)
                    throw new InvalidOperationException(block.type + " requires a " + required.ToString().ToLowerInvariant() + " [block " + block.id + "]");

                var bodyScope = item.scope | (definition.Implementation?.BodyScope ?? ControlScope.None);
                foreach (var link in block.links)
                    pending.Push((link.Value, link.Key == "$next" ? item.scope : bodyScope));
            }
        }

        public void Dispatch(string message)
        {
            if (stopped || string.IsNullOrWhiteSpace(message)) return;
            game.SendSignal(message);
        }

        public void Key(string key) => InputPressed(input => input == key);

        internal void InputPressed(Predicate<string> matches)
            => StartEvents(BlockTrigger.InputPressed, matches);

        public void Click(IBlockHost target = null)
        {
            if (stopped) return;
            var actor = target == null ? actors[0] : actors.FirstOrDefault(candidate => ReferenceEquals(candidate.host, target));
            if (actor == null) return;
            foreach (var block in MatchingEvents(BlockTrigger.ObjectClicked))
                StartEvent(block, actor);
        }

        void CreateClone(Fiber source)
        {
            // A shared input reaches every actor. Only the original creates a copy for that input.
            if (source.actor.clone && source.trigger == BlockTrigger.InputPressed)
                return;

            if (CloneCount >= Options.MaximumClones)
                throw new InvalidOperationException("Clone limit reached (" + Options.MaximumClones + ")");
            var host = source.actor.host.CreateClone();
            if (host == null) return;
            var actor = new Actor { id = ++nextActorId, host = host, clone = true };
            actors.Add(actor);
            foreach (var block in MatchingEvents(BlockTrigger.Cloned))
                StartEvent(block, actor);
        }

        void StartEvent(BlockNode hat, Actor actor, bool skipIfFull = false)
        {
            // Only repeated runs of the same event on the same actor wait for one another.
            var previous = fibers.LastOrDefault(f => f.actor == actor && f.eventId == hat.id && !f.done);
            var next = Spawn(hat, actor, skipIfFull);
            if (next == null)
                return;
            next.eventId = hat.id;
            next.precedingEvent = previous;
        }

        internal void ReceiveSignal(string message)
            => StartEvents(BlockTrigger.SignalReceived, candidate => candidate == message, skipIfFull: true);

        void StartEvents(BlockTrigger trigger, Predicate<string> matches, bool skipIfFull = false)
        {
            if (stopped) return;
            var handlers = MatchingEvents(trigger, matches).ToArray();
            foreach (var actor in actors.ToArray())
                foreach (var block in handlers)
                    StartEvent(block, actor, skipIfFull);
        }

        IEnumerable<BlockNode> MatchingEvents(BlockTrigger trigger, Predicate<string> matches = null)
        {
            foreach (var block in document.Roots)
            {
                var implementation = catalog[block.type].Implementation;
                if (!block.disabled && implementation?.Trigger == trigger && implementation.Matches(block, matches))
                    yield return block;
            }
        }

        public void Tick(double delta)
        {
            if (stopped || Paused)
                return;
            if (delta < 0 || double.IsNaN(delta) || double.IsInfinity(delta))
                throw new ArgumentOutOfRangeException(nameof(delta));
            Clock += delta;
            int budget = InstructionBudget;
            int count = fibers.Count;
            if (count == 0)
                return;
            int start = roundRobin % count;
            roundRobin = (start + 1) % count;
            for (int i = 0; i < count && budget > 0 && !Paused; i++)
            {
                var f = fibers[(start + i) % count];
                if (f.done || f.wake > Clock)
                    continue;
                if (f.precedingEvent != null)
                {
                    if (!f.precedingEvent.done)
                        continue;
                    string error = f.precedingEvent.error;
                    f.precedingEvent = null;
                    if (error != null)
                    {
                        Fail(f, new InvalidOperationException("Previous event failed: " + error));
                        continue;
                    }
                }

                Advance(f, Math.Min(32, budget), ref budget);
            }

            if (fibers.Count > 2048)
                fibers.RemoveAll(f => f.done);
        }

        /// <summary>Advance simulated time to one completed statement, then pause all flows.</summary>
        public void Step()
        {
            if (stopped)
                return;
            int before = completedStatements;
            Paused = false;
            stepping = true;
            try
            {
                // A bounded slice also makes stepping an empty infinite/custom loop safe for the editor.
                for (int i = 0; i < 4096 && Running && !Paused && completedStatements == before; i++)
                {
                    double delta = 1d / 60;
                    var active = fibers.Where(f => !f.done).ToArray();
                    if (active.All(f => f.wake > Clock || f.precedingEvent?.done == false))
                    {
                        double next = active.Where(f => f.wake > Clock && f.precedingEvent?.done != false).Select(f => f.wake).DefaultIfEmpty(Clock + delta).Min();
                        delta = Math.Max(delta, next - Clock);
                    }

                    Tick(delta);
                }
            }
            finally
            {
                stepping = false;
                Paused = true;
            }
        }

        void Advance(Fiber f, int quantum, ref int budget)
        {
            try
            {
                for (int i = 0; i < quantum && budget > 0; i++)
                {
                    if (f.stack.Count == 0)
                    {
                        f.done = true;
                        return;
                    }

                    budget--;
                    var top = f.stack.Peek();
                    bool advanced = top.MoveNext();
                    if (stopped)
                    {
                        Close(f);
                        return;
                    }

                    if (!advanced)
                    {
                        (top as IDisposable)?.Dispose();
                        f.stack.Pop();
                        continue;
                    }

                    if (top.Current is IEnumerator child)
                    {
                        f.stack.Push(child);
                        continue;
                    }

                    if (top.Current is Delay delay)
                    {
                        f.wake = delay.until;
                        return;
                    }

                    return;
                }
            }
            catch (Exception e)
            {
                Fail(f, e);
            }
        }

        void Fail(Fiber f, Exception e)
        {
            f.error = e.Message + " [block " + f.blockId + "]";
            Logged?.Invoke(f, f.current, null, null);
            Close(f);
        }

        void StopAllFlows(Fiber origin)
        {
            foreach (var fiber in fibers.Where(fiber => fiber != origin).ToArray())
                Close(fiber);
            stopped = true;
            origin.done = true;
        }

        void Close(Fiber f)
        {
            while (f.stack.Count > 0)
            {
                try
                {
                    (f.stack.Pop() as IDisposable)?.Dispose();
                }
                catch
                {
                }
            }

            f.done = true;
            f.precedingEvent = null;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            stopped = true;
            game.Runs.Remove(this);
            foreach (var fiber in fibers) Close(fiber);
            foreach (var actor in actors.Where(actor => actor.clone))
                actor.host.RemoveClone();
            actors.RemoveAll(actor => actor.clone);
            foreach (var actor in actors) { actor.positionOwner = 0; actor.positionQueue.Clear(); }
        }

        void Mark(Fiber f, BlockNode b)
        {
            f.current = b;
            trace.Add(f.id + ":" + b.type + ":" + b.id);
            if (trace.Count > 500)
                trace.RemoveAt(0);
        }
    }
}
