using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Shares variables, lists, functions and broadcasts across registered workspaces and running sessions
    /// on one GameManager.
    /// </summary>
    public class GameScope
    {
        /// <summary>
        /// Pairs a published definition with its owning document so RunSession can run its body on the
        /// caller's target.
        /// </summary>
        public class Function
        {
            public Function(WorkspaceDocument document, BlockNode definition)
            {
                Document = document;
                Definition = definition;
            }

            public WorkspaceDocument Document { get; }
            public BlockNode Definition { get; }
            public string Name => Definition.Field("NAME");
        }

        readonly List<WorkspaceSession> workspaces = new List<WorkspaceSession>();
        readonly Dictionary<string, BlockValue> values = new Dictionary<string, BlockValue>(StringComparer.Ordinal);
        readonly HashSet<string> signals = new HashSet<string>(StringComparer.Ordinal);
        readonly WorkspaceDocument library;
        Function[] publishedFunctions;
        internal readonly List<RunSession> Runs = new List<RunSession>();
        public int Revision { get; private set; }

        public GameScope(WorkspaceDocument library = null)
        {
            this.library = library?.Clone();
            ValidateFunctions(null, null);
        }

        public IReadOnlyDictionary<string, BlockValue> Values => values;

        public void Register(WorkspaceSession workspace)
        {
            if (workspaces.Contains(workspace)) return;
            ValidateFunctions(workspace, workspace.Document);
            workspaces.Add(workspace);
            workspace.Changed += WorkspaceChanged;
            WorkspaceChanged();
        }

        public void Unregister(WorkspaceSession workspace)
        {
            if (!workspaces.Remove(workspace)) return;
            workspace.Changed -= WorkspaceChanged;
            WorkspaceChanged();
        }

        void WorkspaceChanged()
        {
            publishedFunctions = null;
            Revision++;
        }

        IEnumerable<WorkspaceDocument> Documents(WorkspaceSession editing = null, WorkspaceDocument draft = null)
        {
            if (library != null) yield return library;
            foreach (var workspace in workspaces)
                if (workspace != editing) yield return workspace.Document;
            if (draft != null) yield return draft;
        }

        static IEnumerable<Function> Published(WorkspaceDocument document)
            => document.blocks.Where(block => block.type == "function" && !block.disabled)
                .Select(block => new Function(document, block));

        public IEnumerable<Function> Functions => publishedFunctions ?? (publishedFunctions = Documents().SelectMany(Published).ToArray());
        internal IEnumerable<Function> OtherFunctions(WorkspaceSession workspace)
            => Functions.Where(function => function.Document != workspace.Document);

        internal Function[] SnapshotFunctions(WorkspaceDocument source, WorkspaceDocument snapshot)
            => Published(snapshot).Concat(Documents().Where(doc => doc != source && Published(doc).Any())
                .SelectMany(doc => Published(doc.Clone()))).ToArray();

        internal void ValidateFunctions(WorkspaceSession editing, WorkspaceDocument draft)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var function in Documents(editing, draft).SelectMany(Published))
            {
                if (string.IsNullOrWhiteSpace(function.Name))
                    throw new InvalidOperationException("Enter a function name.");
                if (!names.Add(function.Name) || !ids.Add(function.Definition.id))
                    throw new InvalidOperationException("Function already exists: " + function.Name);
            }
        }

        public IEnumerable<string> VariableNames(bool listsOnly)
        {
            var names = values.Where(pair => !listsOnly || pair.Value.Raw is List<BlockValue>).Select(pair => pair.Key);
            if (!listsOnly) names = names.Concat(Documents().SelectMany(doc => doc.variables).Select(v => v.name));
            return names.Concat(Documents().SelectMany(doc => doc.blocks)
                .Where(block => block.fields.ContainsKey("VAR") && (!listsOnly || block.IsListBlock))
                .Select(block => block.Field("VAR"))).Distinct();
        }

        public IEnumerable<string> SignalNames => signals.Concat(Documents().SelectMany(doc => doc.blocks)
            .Where(block => block.type == "broadcast" || block.type == "event_message")
            .Select(block => block.Field("MESSAGE", "hello")).Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())).Distinct();

        public void DefineSignal(string name)
        {
            if (signals.Add(CheckName(name))) WorkspaceChanged();
        }

        // Re-running a panel must preserve values and list contents from earlier runs.
        internal void InitializeValues(WorkspaceDocument document)
        {
            var lists = new HashSet<string>(VariableNames(true));
            foreach (var block in document.blocks.Where(b => b.IsListBlock && b.fields.ContainsKey("VAR")))
            {
                string name = block.Field("VAR");
                if (!values.ContainsKey(name)) GetList(name);
            }
            foreach (var symbol in document.variables)
            {
                if (values.ContainsKey(symbol.name)) continue;
                if (lists.Contains(symbol.name)) GetList(symbol.name);
                else Set(symbol.name, BlockValue.Number(0));
            }
        }

        public BlockValue Get(string name)
        {
            if (values.TryGetValue(name, out var value)) return value;
            return VariableNames(true).Contains(name) ? new BlockValue(GetList(name)) : BlockValue.Number(0);
        }

        public void Set(string name, BlockValue value)
        {
            name = CheckName(name);
            if (value == null) throw new ArgumentNullException(nameof(value));
            bool choicesChanged = !values.TryGetValue(name, out var old)
                || (old.Raw is List<BlockValue>) != (value.Raw is List<BlockValue>);
            values[name] = value;
            if (choicesChanged) Revision++;
        }

        public List<BlockValue> GetList(string name)
        {
            if (values.TryGetValue(name, out var value)) return value.List;
            var list = new List<BlockValue>();
            Set(name, new BlockValue(list));
            return list;
        }

        public void SendSignal(string name)
        {
            name = CheckName(name);
            foreach (var run in Runs.ToArray())
                run.ReceiveSignal(name);
        }

        static string CheckName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Use a nonempty shared name.", nameof(name));
            return name.Trim();
        }
    }
}
