using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// ScriptableObject selected on GameManager that supplies colors, spacing and rendering styles to the
    /// editor and preview.
    /// </summary>
    [CreateAssetMenu(menuName = "CodeCraft/Block Theme", fileName = "BlockTheme")]
    public class BlockTheme : ScriptableObject
    {
        [Header("Block fields and labels")]
        public Color input = new Color(.91f, .95f, .98f), inputText = Hex("182538");
        public Color text = Color.white, accent = new Color(.32f, .83f, .83f), paletteInput = Hex("F0F4FA");
        [Header("Block appearance")]
        [Range(0, 20)]
        public float cornerRadius = 8;
        [Range(.5f, 1.5f)]
        public float topBrightness = 1.045f, bottomBrightness = .94f;
        public BlockShadowStyle shadow = new BlockShadowStyle();
        public BlockOutlineStyle outline = new BlockOutlineStyle();
        public BlockSpacingStyle spacing = new BlockSpacingStyle();
        public BlockStateStyle states = new BlockStateStyle();
        [Header("Drag and drop feedback")]
        public BlockDragFeedbackStyle dragFeedback = new BlockDragFeedbackStyle();
        [Header("Block colors (type overrides category)")]
        public Color defaultBlockColor = Hex("526580");
        [Tooltip("Category IDs, e.g. Events, Motion, Control, or a custom category name.")]
        public List<ThemeColorRule> categoryColors = new List<ThemeColorRule>{Rule("Events", "CD922E"), Rule("Motion", "397FD5"), Rule("Control", "D8892D"), Rule("Logic", "6172CF"), Rule("Math", "7566CD"), Rule("Text", "30978D"), Rule("Variables", "C8587E"), Rule("Lists", "AC65BC"), Rule("Functions", "8A65C5"), Rule("Custom", "348EAB")};
        [Tooltip("Optional exact block type IDs, e.g. repeat, if, cube_move. First enabled matching rule wins.")]
        public List<ThemeColorRule> blockTypeColors = new List<ThemeColorRule>();
        [Header("Set Color To (Block)")]
        [UnityEngine.Serialization.FormerlySerializedAs("objectColors")]
        [Tooltip("Enabled keys appear in the block dropdown in this order. The first is the default. Keep keys stable for saved programs.")]
        public List<ThemeColorRule> setColorToOptions = new List<ThemeColorRule>();
        [Header("Typography")]
        public TMPro.TMP_FontAsset font;
        int revision;
        public int Revision => revision;
        public void NotifyChanged() => Interlocked.Increment(ref revision);
        void OnValidate()
        {
            shadow = shadow ?? new BlockShadowStyle();
            outline = outline ?? new BlockOutlineStyle();
            spacing = spacing ?? new BlockSpacingStyle();
            states = states ?? new BlockStateStyle();
            dragFeedback = dragFeedback ?? new BlockDragFeedbackStyle();
            spacing.paletteGap = Mathf.Max(0, spacing.paletteGap);
            spacing.inlineGap = Mathf.Max(0, spacing.inlineGap);
            spacing.connectedStackGap = Mathf.Clamp(spacing.connectedStackGap, 0, 24);
            spacing.bodyIndent = Mathf.Clamp(spacing.bodyIndent, 16, 64);
            spacing.minimumBodyHeight = Mathf.Max(16, spacing.minimumBodyHeight);
            spacing.headerPadding = Mathf.Clamp(spacing.headerPadding, 2, 24);
            shadow.spread = Mathf.Clamp(shadow.spread, 0, 12);
            NotifyChanged();
        }

        static ThemeColorRule Rule(string key, string hex) => new ThemeColorRule(key, Hex(hex));
        static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out var c);
            return c;
        }

        static bool Find(List<ThemeColorRule> rules, string key, out Color color)
        {
            if (rules != null)
                foreach (var rule in rules)
                    if (rule != null && rule.enabled && string.Equals(rule.key, key, StringComparison.Ordinal))
                    {
                        color = rule.color;
                        return true;
                    }

            color = default;
            return false;
        }

        public Color BlockColor(BlockDefinition definition)
        {
            return Find(blockTypeColors, definition.type, out var c) || Find(categoryColors, definition.category, out c) ? c : defaultBlockColor;
        }

        IEnumerable<ThemeColorRule> EnabledColors => setColorToOptions.Where(rule =>
            rule != null && rule.enabled && !string.IsNullOrWhiteSpace(rule.key));

        public bool ApplySetColorOptions(BlockCatalog catalog)
        {
            if (!catalog.Contains("cube_color")) return false;
            var field = catalog["cube_color"].fields.FirstOrDefault(f => f.name == "COLOR");
            if (field == null) return false;

            var keys = EnabledColors.Select(rule => rule.key).Distinct().ToArray();
            var initial = keys.FirstOrDefault() ?? "";
            if (field.initial == initial && field.options != null && field.options.SequenceEqual(keys)) return false;
            field.options = keys;
            field.initial = initial;
            return true;
        }

        public Color? ResolveSetColor(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return null;
            var rule = EnabledColors.FirstOrDefault(r => r.key == key) ?? EnabledColors.FirstOrDefault();
            return rule?.color;
        }

        public Color ColorFor(ThemeColorRole role)
        {
            switch (role)
            {
                case ThemeColorRole.Input:
                    return input;
                case ThemeColorRole.InputText:
                    return inputText;
                case ThemeColorRole.Accent:
                    return accent;
                case ThemeColorRole.PaletteInput:
                    return paletteInput;
                default:
                    return text;
            }
        }
    }
}
