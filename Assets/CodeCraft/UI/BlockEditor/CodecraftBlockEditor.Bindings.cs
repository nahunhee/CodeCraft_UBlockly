using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Wires the panel prefab's serialized controls to editor commands and creates the renderer, dialogs,
    /// drag controller and library.
    /// </summary>
    public partial class CodecraftBlockEditor
    {
        public CodecraftPanelView PanelView { get; private set; }

        void BindPanelView()
        {
            PanelView = GetComponent<CodecraftPanelView>();
            if (!PanelView || !PanelView.IsConfigured)
                throw new InvalidOperationException("[CodeCraft] Assign Panel Root, Workspace Viewport, Block Content and Overlay on CodecraftPanelView.");
            canvas = (RectTransform)transform;
            panelWindow = GetComponent<CodecraftPanelWindow>();
            panelPresentation = GetComponent<CodecraftPanelPresentation>();
            panelWindow.EnsureCanvasParent();
            var host = GetComponentInParent<Canvas>();
            if (host)
                BlockWidgetFactory.GetOrAddComponent<GraphicRaycaster>(host.gameObject);
            panelPresentation.TransitionStarted += PrepareViewTransition;
            content = PanelView.blockContent;
            viewport = PanelView.workspaceViewport;
            undoButton = PanelView.undoButton;
            redoButton = PanelView.redoButton;
            minimizeButton = PanelView.minimizeButton;
            restoreButton = PanelView.restoreButton;
            snapIndicator = PanelView.connectionPreview;
            snapOutline = snapIndicator ? snapIndicator.GetComponent<UnityEngine.UI.Outline>() : null;
            var target = ObjectInterface.targetObject;
            if (PanelView.connectedObjectLabel)
                PanelView.connectedObjectLabel.text = target ? $"Connected: {target.name}" : "Connected: null";
            RefreshPanelLanguage();
            if (PanelView.languageDropdown)
                PanelView.languageDropdown.onValueChanged.AddListener(index =>
                    LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales[index]);
            blockThemeGraphics.Clear();
            // Prefab graphics keep their serialized colors and fonts.
            var overlayView = PanelView.overlay.GetComponent<CodecraftOverlayView>();
            if (!overlayView)
                throw new InvalidOperationException("[CodeCraft] Assign CodecraftOverlayView on the panel's Overlay object.");
            overlayView.HideAll();
            dialogs = new WorkspaceDialogs(this, widgets, overlayView);
            renderer = new WorkspaceRenderer(this, widgets, dialogs);
            drag = new WorkspaceDragController(this, renderer, widgets, panelWindow);
            blockLibrary = new BlockLibrary(this, renderer);
            contextMenu = new WorkspaceContextMenu(overlayView, () => EventCamera);
            BindAction(PanelView.runButton, ToggleRun);
            BindAction(PanelView.stepButton, StepOnce);
            BindAction(PanelView.stopButton, () =>
            {
                CancelDrag();
                Stop();
            });
            BindAction(PanelView.undoButton, Undo);
            BindAction(PanelView.redoButton, Redo);
            BindAction(PanelView.exportButton, ShowExportJson);
            BindAction(PanelView.loadButton, ShowLoadJson);
            if (PanelView.debugWindow)
                BindAction(PanelView.debugButton, PanelView.debugWindow.Toggle);
            if (PanelView.opacitySlider)
            {
                PanelView.opacitySlider.onValueChanged.AddListener(PanelView.SetOpacity);
                PanelView.SetOpacity(PanelView.opacitySlider.value);
            }
            BindAction(PanelView.zoomInButton, () => Zoom(1, RectTransformUtility.WorldToScreenPoint(EventCamera, viewport.TransformPoint(viewport.rect.center))));
            BindAction(PanelView.zoomOutButton, () => Zoom(-1, RectTransformUtility.WorldToScreenPoint(EventCamera, viewport.TransformPoint(viewport.rect.center))));
            BindAction(PanelView.centerWorkspaceButton, CenterWorkspace);
            BindAction(PanelView.libraryToggleButton, panelPresentation.ToggleLibrary);
            BindAction(PanelView.minimizeButton, panelPresentation.Minimize);
            BindAction(PanelView.restoreButton, panelPresentation.Restore);
        }

        void RefreshPanelLanguage()
        {
            if (PanelView.libraryTitle)
                PanelView.libraryTitle.text = BlockLocalization.Chrome("Block library");

            var dropdown = PanelView.languageDropdown;
            if (!dropdown) return;

            if (!BlockLocalization.IsReady || !BlockLocalization.CurrentLocale)
            {
                dropdown.interactable = false;
                return;
            }
            var locales = LocalizationSettings.AvailableLocales.Locales;
            dropdown.interactable = locales.Count > 1;
            dropdown.options = locales.Select(locale =>
                new TMP_Dropdown.OptionData(locale.Identifier.CultureInfo?.NativeName ?? locale.LocaleName)).ToList();
            dropdown.SetValueWithoutNotify(locales.IndexOf(BlockLocalization.CurrentLocale));
        }

        void BindAction(UnityEngine.UI.Button button, Action action)
        {
            if (!button) return;
            button.onClick.AddListener(() =>
            {
                FocusWorkspace();
                Safe(action);
            });
        }

        TMP_Text status;
        TMP_Text runState;
        UnityEngine.UI.Button undoButton;
        UnityEngine.UI.Button redoButton;
        UnityEngine.UI.Image snapIndicator;
        UnityEngine.UI.Outline snapOutline;
    }
}
