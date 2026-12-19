using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Applies GameManager theme changes to dynamic block views and refreshes the panel when
    /// BlockLocalization changes.
    /// </summary>
    public partial class CodecraftBlockEditor
    {
        TMP_FontAsset systemFallback;
        internal BlockTheme CurrentTheme { get; private set; }
        int appliedThemeRevision = -1;
        // Runtime-created block labels and fields only. Fixed UI is styled in the prefab.
        readonly List<(Graphic graphic, ThemeColorRole role)> blockThemeGraphics = new List<(Graphic, ThemeColorRole)>();
        public static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value.TrimStart('#'), out var c);
            return c;
        }

        internal void PruneThemeBindings() => blockThemeGraphics.RemoveAll(binding => !binding.graphic);

        void BindColor(Graphic graphic, ThemeColorRole role)
        {
            if (role == ThemeColorRole.None)
                return;
            graphic.color = CurrentTheme.ColorFor(role);
            blockThemeGraphics.Add((graphic, role));
        }

        internal Color BlockColor(BlockDefinition definition, bool disabled = false)
        {
            var c = CurrentTheme.BlockColor(definition);
            return disabled ? Color.Lerp(c, CurrentTheme.states.disabledColor, CurrentTheme.states.disabledBlend) : c;
        }

        internal void StyleShape(BlockShape shape)
        {
            shape.theme = CurrentTheme;
            shape.radius = CurrentTheme.cornerRadius;
            shape.SetVerticesDirty();
        }

        public void ApplyTheme()
        {
            CurrentTheme = Settings.Theme;
            appliedThemeRevision = CurrentTheme.Revision;
            var themeFont = CurrentTheme.font ? CurrentTheme.font : TMP_Settings.defaultFontAsset;
            if (themeFont != font)
            {
                if (font && systemFallback)
                    font.fallbackFontAssetTable?.Remove(systemFallback);
                font = themeFont;
                if (font && systemFallback)
                {
                    if (font.fallbackFontAssetTable == null)
                        font.fallbackFontAssetTable = new List<TMP_FontAsset>();
                    if (!font.fallbackFontAssetTable.Contains(systemFallback))
                        font.fallbackFontAssetTable.Add(systemFallback);
                }
            }

            ObjectInterface.RefreshColor();
            if (!canvas)
                return;
            bool colorsChanged = CurrentTheme.ApplySetColorOptions(Session.Catalog);
            if (dragging)
                CancelDrag();
            PruneThemeBindings();
            foreach (var binding in blockThemeGraphics)
                binding.graphic.color = CurrentTheme.ColorFor(binding.role);

            if (snapIndicator && snapOutline)
            {
                snapIndicator.color = CurrentTheme.dragFeedback.snapColor;
                snapOutline.effectColor = CurrentTheme.dragFeedback.snapColor;
            }

            renderer.RefreshAppearance(colorsChanged);
            blockLibrary.ApplySelectionStyle();
            RefreshHistoryButtons();
            blockLibrary.RebuildBlocks();
        }

        void RefreshLanguage()
        {
            if (!canvas)
                return;
            RefreshPanelLanguage();
            CancelDrag();
            dialogs?.Close();
            blockLibrary.ApplySelectionStyle();
            blockLibrary.RebuildBlocks();
            dirty = true;
        }
    }
}
