using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Represents one placed block in a WorkspaceDocument, including its identity, editable fields and
    /// links to child nodes.
    /// </summary>
    [Serializable]
    public class BlockNode
    {
        public string id = Guid.NewGuid().ToString("N"), type;
        public float x, y;
        public bool disabled, collapsed;
        public string comment = "";
        public string procedureId;
        public string variableId;
        // Persisted exclusively by Newtonsoft.Json, never by Unity's Inspector serializer.
#pragma warning disable UAC1015
        public Dictionary<string, string> fields = new Dictionary<string, string>();
        public Dictionary<string, string> links = new Dictionary<string, string>();
#pragma warning restore UAC1015
        public string outputHint;
        public List<InputDefinition> extraInputs = new List<InputDefinition>();
        public List<string> parameters = new List<string>{"arg1"};
        public List<string> parameterIds = new List<string>();
        // Editing, execution and drag previews each need independent mutable collections.
        public BlockNode Clone()
        {
            var copy = (BlockNode)MemberwiseClone();
            copy.fields = new Dictionary<string, string>(fields);
            copy.links = new Dictionary<string, string>(links);
            copy.parameters = new List<string>(parameters);
            copy.parameterIds = new List<string>(parameterIds);
            copy.extraInputs = extraInputs.ConvertAll(i => new InputDefinition(i.name, i.label, i.check, i.kind));
            return copy;
        }

        [JsonIgnore] public bool IsCall => type == "call" || type == "call_value";
        [JsonIgnore] public bool IsListBlock => type.StartsWith("list_", StringComparison.Ordinal);
        public string Field(string key, string fallback = "") => fields.TryGetValue(key, out var v) ? v : fallback;
        public string Link(string slot) => links.TryGetValue(slot, out var v) ? v : null;
    }
}
