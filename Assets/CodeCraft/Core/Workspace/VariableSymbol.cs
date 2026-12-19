using System;
using Newtonsoft.Json;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Gives a named variable a stable ID that WorkspaceSession can preserve across renames and JSON
    /// transfers.
    /// </summary>
    [Serializable]
    public class VariableSymbol
    {
        public string id = Guid.NewGuid().ToString("N"), name;
    }
}
