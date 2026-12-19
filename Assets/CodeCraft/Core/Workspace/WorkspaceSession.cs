using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Coordinates edits to one panel's document. It validates each transaction, records undo history and
    /// notifies the editor on commit.
    /// </summary>
    public partial class WorkspaceSession
    {
        public BlockCatalog Catalog { get; }
        public GameScope Game { get; }

        public WorkspaceDocument Document { get; private set; } = new WorkspaceDocument();
        readonly List<HistoryEntry> history = new List<HistoryEntry>();
        public IReadOnlyList<HistoryEntry> History => history;
        public int Cursor { get; private set; }

        public bool CanUndo => Cursor > 0;
        public bool CanRedo => Cursor < history.Count;
        public event Action Changed;
        public string Clipboard { get; private set; } = "";
        public event Action<string> ClipboardChanged;
        public WorkspaceSession(BlockCatalog catalog, GameScope game = null)
        {
            Catalog = catalog;
            Game = game ?? new GameScope();
            Game.Register(this);
        }

        public void Edit(string label, Action<WorkspaceDocument> action)
        {
            var before = Document.Json();
            var draft = Document.Clone();
            action(draft);
            ResolveSymbols(draft);
            ValidateProgram(draft);
            var after = draft.Json();
            if (before == after)
                return;
            RecordHistory(new HistoryEntry{label = label, before = before, after = after});
            Document = draft.Clone();
            Changed?.Invoke();
        }

        void ValidateProgram(WorkspaceDocument document)
        {
            document.Validate(Catalog);
            Game.ValidateFunctions(this, document);
        }

        void RecordHistory(HistoryEntry entry)
        {
            if (Cursor < history.Count)
                history.RemoveRange(Cursor, history.Count - Cursor);
            // Adjacent undo steps normally share one identical snapshot.
            if (Cursor > 0 && history[Cursor - 1].after == entry.before)
                entry.before = history[Cursor - 1].after;
            history.Add(entry);
            if (history.Count > 200)
                history.RemoveAt(0);
            Cursor = history.Count;
        }

        void SetClipboard(string value)
        {
            Clipboard = value ?? "";
            ClipboardChanged?.Invoke(Clipboard);
        }

        public void Undo()
        {
            if (!CanUndo)
                return;
            var entry = history[Cursor - 1];
            var d = WorkspaceDocument.Read(entry.before);
            ValidateProgram(d);
            Document = d;
            Cursor--;
            if (entry.clipboardBefore != null)
                SetClipboard(entry.clipboardBefore);
            Changed?.Invoke();
        }

        public void Redo()
        {
            if (!CanRedo)
                return;
            var entry = history[Cursor];
            var d = WorkspaceDocument.Read(entry.after);
            ValidateProgram(d);
            Document = d;
            Cursor++;
            if (entry.clipboardAfter != null)
                SetClipboard(entry.clipboardAfter);
            Changed?.Invoke();
        }
    }
}
