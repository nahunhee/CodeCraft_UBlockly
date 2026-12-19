using System;
using Newtonsoft.Json;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Stores one edit's before and after snapshots, including clipboard changes that Undo and Redo must
    /// replay.
    /// </summary>
    [Serializable]
    public class HistoryEntry
    {
        public string label, before, after;
        public string clipboardBefore, clipboardAfter;
    }
}
