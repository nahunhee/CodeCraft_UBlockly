using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Indexes registered definitions by block ID. The library filters these definitions while RunSession
    /// can still resolve hidden blocks.
    /// </summary>
    public class BlockCatalog
    {
        readonly Dictionary<string, BlockDefinition> definitions = new Dictionary<string, BlockDefinition>();
        public IEnumerable<BlockDefinition> All => definitions.Values;
        public IEnumerable<BlockDefinition> Library => All.Where(definition => !definition.hiddenFromLibrary);
        public BlockDefinition this[string type] => definitions.TryGetValue(type, out var d) ? d : throw new InvalidOperationException("Unknown block: " + type);
        public bool Contains(string type) => definitions.ContainsKey(type);
        public void Register(BlockDefinition d)
        {
            if (string.IsNullOrWhiteSpace(d?.type) || definitions.ContainsKey(d.type))
                throw new InvalidOperationException("Duplicate/empty block type: " + d?.type);
            if (d.inputs.Select(i => i.name).Distinct().Count() != d.inputs.Count)
                throw new InvalidOperationException("Duplicate input: " + d.type);
            definitions.Add(d.type, d);
        }

    }
}
