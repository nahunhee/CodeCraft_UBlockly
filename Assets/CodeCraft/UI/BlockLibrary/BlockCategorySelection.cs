using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Filters the catalog by the panel's allowed block IDs and selected category for BlockLibrary.
    /// </summary>
    public class BlockCategorySelection
    {
        public IReadOnlyList<BlockDefinition> AvailableDefinitions { get; }
        public string SelectedCategory { get; private set; }

        public IEnumerable<BlockDefinition> VisibleDefinitions => AvailableDefinitions.Where(definition => SelectedCategory == null || definition.category == SelectedCategory);

        // null uses the entire library. An empty selection intentionally shows no blocks.
        public BlockCategorySelection(BlockCatalog catalog, IEnumerable<string> enabledTypes = null)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            var allowed = enabledTypes == null ? null : new HashSet<string>(enabledTypes, StringComparer.Ordinal);
            AvailableDefinitions = catalog.Library.Where(d => allowed == null || allowed.Contains(d.type)).ToArray();
        }

        public void Toggle(string category)
        {
            if (!string.IsNullOrEmpty(category) && !AvailableDefinitions.Any(definition => definition.category == category))
                throw new ArgumentException("Unknown category: " + category, nameof(category));
            SelectedCategory = string.IsNullOrEmpty(category) || category == SelectedCategory ? null : category;
        }
    }
}
