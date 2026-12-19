using System;
using UnityEngine;
using UnityEngine.UI;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Coordinates the library, viewport and window controls when CodecraftPanelPresentation changes the
    /// window mode.
    /// </summary>
    public partial class CodecraftBlockEditor
    {
        CodecraftPanelWindow panelWindow;
        CodecraftPanelPresentation panelPresentation;
        UnityEngine.UI.Button minimizeButton;
        UnityEngine.UI.Button restoreButton;
        bool presentationCaptured;
        Vector3 toolScale;
        float preferredLibraryWidth;
        float libraryGap;
        float workspaceCollapsedLeft;
        bool libraryWasVisible;
        bool toggleWasVisible;

        const float MinLibraryWidth = 200, MaxLibraryWidth = 600, MinWorkspaceWidth = 400;

        float LibraryWidthLimit => Mathf.Max(MinLibraryWidth,
            PanelView.body.rect.width + PanelView.workspacePanel.offsetMax.x - workspaceCollapsedLeft - libraryGap - MinWorkspaceWidth);

        internal void ResizeLibrary(float width)
        {
            if (panelPresentation.IsCompact || panelPresentation.IsAnimating || panelWindow.IsInteracting || dragging) return;
            preferredLibraryWidth = Mathf.Clamp(width, MinLibraryWidth, Mathf.Min(MaxLibraryWidth, LibraryWidthLimit));
        }

        void LayoutPanel()
        {
            if (!PanelView || !panelPresentation) return;
            var library = PanelView.libraryPanel;
            var workspace = PanelView.workspacePanel;
            if (!presentationCaptured)
            {
                if (PanelView.workspaceTools) toolScale = PanelView.workspaceTools.localScale;
                preferredLibraryWidth = library ? library.rect.width : 0;
                workspaceCollapsedLeft = library ? library.offsetMin.x : 0;
                libraryGap = workspace ? workspace.offsetMin.x - workspaceCollapsedLeft - preferredLibraryWidth : 0;
                libraryWasVisible = library && library.gameObject.activeSelf;
                toggleWasVisible = PanelView.libraryToggleButton && PanelView.libraryToggleButton.gameObject.activeSelf;
                presentationCaptured = true;
            }
            UpdateModeButtons();
            float visibility = panelPresentation.IsLibraryCollapsed ? 0 : 1 - panelPresentation.CompactAmount;
            if (library && workspace && PanelView.body && visibility == 1)
            {
                float width = Mathf.Min(preferredLibraryWidth, LibraryWidthLimit);
                if (!Mathf.Approximately(library.rect.width, width))
                    library.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            }
            if (workspace)
            {
                float width = library ? library.rect.width : 0;
                var offset = workspace.offsetMin;
                float left = workspaceCollapsedLeft + (width + libraryGap) * visibility;
                if (!Mathf.Approximately(offset.x, left))
                    workspace.offsetMin = new Vector2(left, offset.y);
            }
            // Keep the four tools inside the viewport even at the compact minimum size.
            var tools = PanelView.workspaceTools;
            if (tools && tools.parent == viewport && tools.rect.height > 0 && toolScale.y > 0)
            {
                float available = viewport.rect.height - tools.anchoredPosition.y - 4;
                float fit = Mathf.Clamp01(available / (tools.rect.height * toolScale.y));
                tools.localScale = new Vector3(toolScale.x * fit, toolScale.y * fit, toolScale.z);
            }
            // Collapsing the library and minimizing the window are independent.
            bool showLibrary = libraryWasVisible && visibility > .001f;
            if (library && library.gameObject.activeSelf != showLibrary)
                library.gameObject.SetActive(showLibrary);
            var toggle = PanelView.libraryToggleButton;
            bool showToggle = toggleWasVisible && panelPresentation.CompactAmount < .999f;
            if (toggle && toggle.gameObject.activeSelf != showToggle)
                toggle.gameObject.SetActive(showToggle);
        }

        void UpdateModeButtons()
        {
            if (PanelView.libraryToggleIcon)
                PanelView.libraryToggleIcon.overrideSprite = panelPresentation.IsLibraryCollapsed ? PanelView.expandLibrarySprite : null;
            if (minimizeButton)
                minimizeButton.interactable = !panelPresentation.IsCompact;
            if (restoreButton)
                restoreButton.interactable = panelPresentation.IsCompact;
        }

        void PrepareViewTransition()
        {
            CancelDrag();
            EndPan();
            dialogs?.Close();
            contextMenu?.Close();
        }

    }
}
