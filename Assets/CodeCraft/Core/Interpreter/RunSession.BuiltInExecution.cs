using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Connects standard block handlers to the current flow, function scope and target through
    /// BuiltInExecution.
    /// </summary>
    public partial class RunSession
    {
        /// <summary>
        /// Gives a BuiltInBlock access to its evaluated inputs, nested bodies and the scheduler operations
        /// for this invocation.
        /// </summary>
        internal class BuiltInExecution
        {
            readonly RunSession run;
            readonly Scope scope;
            readonly Fiber fiber;
            readonly Dictionary<string, BlockValue> inputs;

            public BuiltInExecution(RunSession run, Scope scope, Fiber fiber, BlockNode block, Dictionary<string, BlockValue> inputs)
            {
                this.run = run;
                this.scope = scope;
                this.fiber = fiber;
                this.inputs = inputs;
                Block = block;
            }

            public BlockNode Block { get; }
            public IReadOnlyDictionary<string, BlockValue> Inputs => inputs;
            public IBlockHost Host => fiber.actor.host;
            public RunOptions Options => run.Options;
            public double Time => run.Clock;
            public IEnumerable<InputDefinition> ValueInputs => scope.document.Inputs(Block, run.catalog).Where(input => input.kind == SocketKind.Value);
            public bool IsReturning => scope.returning;
            public bool EndsSequence { get; private set; }
            public int SpeechVersion => fiber.actor.speechVersion;

            // Conditions are evaluated lazily, sometimes many times in one loop.
            public IEnumerator Input(string name, Action<BlockValue> receive) => run.Input(Block, name, scope, fiber, value =>
            {
                fiber.current = Block;
                inputs[name] = value;
                if (!run.catalog[Block.type].IsValue)
                    run.Logged?.Invoke(fiber, Block, inputs, value);
                receive(value);
            });
            public IEnumerator Body(string name) => run.Sequence(Block.Link(name), scope, fiber);
            public IEnumerator Wait(double seconds) => run.WaitFor(seconds);
            public BlockValue Variable() => run.game.Get(Block.Field("VAR"));
            public void SetVariable(BlockValue value) => run.game.Set(Block.Field("VAR"), value);
            public BlockValue Argument(string name) => scope.arguments != null && scope.arguments.TryGetValue(name, out var value) ? value : BlockValue.Number(0);
            public List<BlockValue> List() => run.game.GetList(Block.Field("VAR"));
            public int NextRandom(int min, int maxExclusive) => run.random.Next(min, maxExclusive);
            public IEnumerator CallFunction(Action<BlockValue> receive) => run.Call(Block, inputs, scope, fiber, receive);

            public void Return(BlockValue result)
            {
                scope.result = result;
                scope.returning = true;
            }

            public void BreakLoop() => scope.flow = "break";
            public void ContinueLoop() => scope.flow = "continue";
            public bool ConsumeLoopBreak()
            {
                bool shouldBreak = scope.flow == "break";
                scope.flow = null;
                return shouldBreak;
            }

            public void EndSequence() => EndsSequence = true;
            public void StopAllFlows()
            {
                run.StopAllFlows(fiber);
                EndSequence();
            }

            public IEnumerator MoveForward(double distance, double duration) => run.MoveTarget(fiber, distance, duration);
            public IEnumerator SetPositionX(double position, double duration) => run.MoveTarget(fiber, position, duration, true);
            public IEnumerator RotateY(double degrees, double duration) => Host.Motion?.RotateY(degrees, new CodecraftActionContext(duration, () => run.Clock, Host));
            public void CreateClone() => run.CreateClone(fiber);
            public void Broadcast(string signal) => run.Dispatch(signal);

            public int Say(string text)
            {
                int version = ++fiber.actor.speechVersion;
                Host.Say(text);
                return version;
            }
        }
    }
}
