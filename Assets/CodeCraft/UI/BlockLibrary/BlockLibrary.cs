using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Binds category buttons and asks WorkspaceRenderer to draw each visible template in the library
    /// scroll view.
    /// </summary>
    internal sealed class BlockLibrary
    {
        readonly CodecraftPanelView view;
        readonly CodecraftBlockEditor editor;
        readonly WorkspaceRenderer renderer;
        readonly BlockCategorySelection selection;
        readonly Dictionary<string, UnityEngine.UI.Button> categoryButtons = new Dictionary<string, UnityEngine.UI.Button>();
        public string SelectedCategory => selection.SelectedCategory;
        public int CategoryCount => categoryButtons.Count;

        public BlockLibrary(CodecraftBlockEditor editor, WorkspaceRenderer renderer)
        {
            this.editor = editor;
            this.renderer = renderer;
            view = editor.PanelView;
            var target = editor.ObjectInterface;
            selection = new BlockCategorySelection(editor.Session.Catalog,
                target.useCustomBlockSelection ? target.enabledBlockTypes : null);
        }

        float DrawTemplate(BlockDefinition definition, RectTransform parent, float y)
        {
            var node = editor.Session.NewNode(definition.type);
            if (node.fields.ContainsKey("TEXT")) node.fields["TEXT"] = "Hello!";
            if (node.type == "text") node.fields["VALUE"] = "text";
            return renderer.DrawTemplate(node, parent, new Vector2(10, y), false);
        }

        public void BuildCategories()
        {
            if (!view.categoryContent) return;
            categoryButtons.Clear();
            const string suffix = "CategoryButton";
            var categories = new HashSet<string>(selection.AvailableDefinitions.Select(d => d.category));
            foreach (Transform tab in view.categoryContent)
            {
                if (!tab.name.EndsWith(suffix, StringComparison.Ordinal) || !tab.TryGetComponent<UnityEngine.UI.Button>(out var button))
                    continue;
                string category = tab.name.Substring(0, tab.name.Length - suffix.Length);
                if (!categories.Contains(category))
                {
                    tab.gameObject.SetActive(false);
                    continue;
                }
                button.onClick.AddListener(() => SelectCategory(category));
                categoryButtons.Add(category, button);
            }
            ApplySelectionStyle();
        }

        public void SelectCategory(string category)
        {
            selection.Toggle(category);
            ApplySelectionStyle();
            RebuildBlocks();
            if (view.libraryScroll) view.libraryScroll.content.anchoredPosition = Vector2.zero;
        }

        public void RebuildBlocks()
        {
            if (!BlockLocalization.IsReady) return;
            editor.PruneThemeBindings();
            if (!view.libraryScroll || !view.libraryScroll.content) return;
            var content = view.libraryScroll.content;
            BlockWidgetFactory.Clear(content);
            float height = 10;
            foreach (var definition in selection.VisibleDefinitions)
                height += DrawTemplate(definition, content, height) + editor.CurrentTheme.spacing.paletteGap;
            content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(((RectTransform)content.parent).rect.height, height));
        }

        public void ApplySelectionStyle()
        {
            foreach (var entry in categoryButtons)
            {
                var button = entry.Value;
                if (!button) continue;
                bool selected = entry.Key == selection.SelectedCategory;
                // Colors and effect settings belong to the prefab; selection only toggles them.
                foreach (var effect in button.GetComponents<UnityEngine.UI.Shadow>())
                    effect.enabled = selected;
            }

            if (view.categoryTitle) view.categoryTitle.text = (selection.SelectedCategory == null ? BlockPresentation.Chrome("All blocks") : BlockPresentation.Category(selection.SelectedCategory)).ToUpperInvariant();
        }
    }
}
