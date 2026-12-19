using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Exposes the panel prefab's serialized control references and appearance settings to
    /// CodecraftBlockEditor.
    /// </summary>
    [DisallowMultipleComponent]
    public class CodecraftPanelView : MonoBehaviour
    {
        [Header("Appearance")]
        [Tooltip("Applies only to the assigned Background image. Style all other UI directly in the prefab.")]
        public Color backgroundColor = new Color32(17, 27, 44, 255);
        [Header("Window")]
        public RectTransform panelRoot;
        public UnityEngine.UI.Image background;
        public RectTransform titleBar;
        public TMP_Text connectedObjectLabel;
        public TMP_Dropdown languageDropdown;
        public RectTransform dragGripIcon;
        public RectTransform body;
        public RectTransform resizeHandles;
        public UnityEngine.UI.Button minimizeButton;
        public UnityEngine.UI.Button restoreButton;
        public CanvasGroup windowCanvasGroup;
        public Slider opacitySlider;
        public TMP_Text opacityLabel;
        [Header("Block library")]
        public RectTransform libraryPanel;
        public LibraryResizeHandle libraryResizeHandle;
        public RectTransform libraryHeader;
        public TMP_Text libraryTitle;
        public RectTransform categoryTabs;
        public RectTransform categoryContent;
        public TMP_Text categoryTitle;
        public ScrollRect libraryScroll;
        public UnityEngine.UI.Button libraryToggleButton;
        public UnityEngine.UI.Image libraryToggleIcon;
        public Sprite expandLibrarySprite;
        [Header("Workspace")]
        public RectTransform workspacePanel;
        public RectTransform workspaceHeader; 
        public RectTransform workspaceViewport;
        public RectTransform blockContent;
        public UnityEngine.UI.Image connectionPreview;
        [Header("Toolbar")]
        public RectTransform toolbar;
        public UnityEngine.UI.Button runButton;
        public UnityEngine.UI.Image runIcon;
        public Sprite pauseSprite;
        public UnityEngine.UI.Button stepButton;
        public UnityEngine.UI.Button stopButton;
        public UnityEngine.UI.Button undoButton;
        public UnityEngine.UI.Button redoButton;
        public UnityEngine.UI.Button exportButton;
        public UnityEngine.UI.Button loadButton;
        public UnityEngine.UI.Button debugButton;
        public CodecraftDebugWindow debugWindow;
        [Header("Workspace tools")]
        public RectTransform workspaceTools;
        public UnityEngine.UI.Image trashTarget;
        public UnityEngine.UI.Image trashIcon;
        public Sprite trashOpenSprite;
        public Color trashHoverColor = new Color32(235, 75, 75, 255);
        public UnityEngine.UI.Button zoomInButton;
        public UnityEngine.UI.Button zoomOutButton;
        public UnityEngine.UI.Button centerWorkspaceButton;
        [Header("Overlays")] 
        public RectTransform overlay;
        public bool IsConfigured => panelRoot && workspaceViewport && blockContent && overlay;

        public void SetOpacity(float value)
        {
            if (opacitySlider)
            {
                opacitySlider.SetValueWithoutNotify(value);
                value = opacitySlider.value;
            }
            if (windowCanvasGroup) windowCanvasGroup.alpha = value;
            if (opacityLabel) opacityLabel.text = Mathf.RoundToInt(value * 100) + "%";
        }

        void OnEnable() => ApplyBackgroundColor();
        void OnValidate() => ApplyBackgroundColor();

        public void SetBackgroundColor(Color color)
        {
            backgroundColor = color;
            ApplyBackgroundColor();
        }

        void ApplyBackgroundColor()
        {
            if (background) background.color = backgroundColor;
        }
    }
}
