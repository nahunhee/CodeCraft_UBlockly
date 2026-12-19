using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Panel entry point that connects a WorkspaceSession to its UI controllers and advances the active
    /// RunSession each frame.
    /// </summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "CodeCraft.Blocks.UI", "CodeCraft.Blocks.UGUI", "NativeWorkspace")]
    [DefaultExecutionOrder(-8000), DisallowMultipleComponent]
    public partial class CodecraftBlockEditor : MonoBehaviour
    {
        // Replace this JSON with an exported workspace to customize the startup example.
        public static readonly string ExampleWorkspaceJson = @"{
  ""version"": 1,
  ""blocks"": [
    {""id"": ""start_example"", ""type"": ""event_start"", ""x"": 45.0, ""y"": 30.0, ""links"": {""$next"": ""repeat_example""}},
    {""id"": ""repeat_example"", ""type"": ""repeat"", ""x"": 40.0, ""y"": 40.0, ""fields"": {""COUNT"": ""3""}, ""links"": {""DO"": ""move_example"", ""$next"": ""say_done_example""}},
    {""id"": ""move_example"", ""type"": ""cube_move"", ""x"": 40.0, ""y"": 40.0, ""fields"": {""X"": ""1""}, ""links"": {""$next"": ""wait_example""}},
    {""id"": ""wait_example"", ""type"": ""wait"", ""x"": 40.0, ""y"": 40.0, ""fields"": {""TIME"": ""0.35""}},
    {""id"": ""say_done_example"", ""type"": ""say"", ""x"": 40.0, ""y"": 40.0, ""fields"": {""TEXT"": ""Mission complete!""}},
    {""id"": ""click_example"", ""type"": ""event_click"", ""x"": 450.0, ""y"": 30.0, ""links"": {""$next"": ""condition_example""}},
    {""id"": ""condition_example"", ""type"": ""if"", ""x"": 40.0, ""y"": 40.0, ""fields"": {""TEST"": ""true""}, ""links"": {""TEST"": ""compare_example"", ""DO"": ""color_example"", ""ELSE"": ""say_else_example""}},
    {""id"": ""compare_example"", ""type"": ""compare"", ""x"": 40.0, ""y"": 40.0, ""fields"": {""A"": ""1"", ""OP"": "">"", ""B"": ""2""}, ""links"": {""A"": ""position_example""}, ""outputHint"": ""Boolean""},
    {""id"": ""position_example"", ""type"": ""number"", ""x"": 40.0, ""y"": 40.0, ""fields"": {""VALUE"": ""3""}, ""outputHint"": ""Number""},
    {""id"": ""color_example"", ""type"": ""cube_color"", ""x"": 40.0, ""y"": 40.0, ""fields"": {""COLOR"": ""violet""}},
    {""id"": ""say_else_example"", ""type"": ""say"", ""x"": 40.0, ""y"": 40.0, ""fields"": {""TEXT"": ""Hello there!""}},
    {""id"": ""space_example"", ""type"": ""event_key"", ""x"": 45.0, ""y"": 385.0, ""fields"": {""KEY"": ""space""}, ""links"": {""$next"": ""fire_example""}},
    {""id"": ""fire_example"", ""type"": ""custom_fire""}
  ],
  ""variables"": []
}";

        public void LoadExample()
        {
            Safe(() =>
            {
                var example = WorkspaceDocument.Read(ExampleWorkspaceJson);
                // Keep the rest of the example usable in scenes without the Fire pack.
                if (!Session.Catalog.Contains("custom_fire") && example.Find("space_example") != null)
                    WorkspaceSession.DeleteStack(example, "space_example");
                ImportJson(example.Json());
                content.localScale = Vector3.one;
                Status("Ready · drag a block from the library to begin");
            });
        }

        public Transform TargetTransform => ObjectInterface.targetObject ? ObjectInterface.targetObject.transform : null;
        internal TMP_FontAsset font { get; private set; }
        public WorkspaceSession Session { get; private set; }

        public RunSession Runner { get; private set; }

        public ExecutionRegistry Extensions { get; } = new ExecutionRegistry();
        public string Selected { get; private set; }

        public CodecraftObjectInterface ObjectInterface { get; private set; }

        public CodecraftSettings Settings { get; private set; }

        public string Speech => ObjectInterface ? ObjectInterface.Speech : "";
        public RectTransform Content => content;
        public RectTransform Viewport => viewport;
        BlockWidgetFactory widgets;
        WorkspaceRenderer renderer;
        WorkspaceDragController drag;
        BlockLibrary blockLibrary;
        WorkspaceDialogs dialogs;

        bool dragging => drag?.IsDragging == true;
        Camera EventCamera => drag.EventCamera;
        public GameObject DropPreview => drag?.DropPreview;
        public string SelectedCategory => blockLibrary?.SelectedCategory;
        public IReadOnlyDictionary<string, RectTransform> BlockRects => renderer.Views.ToDictionary(p => p.Key, p => p.Value.rect);
        RectTransform canvas;
        RectTransform content;
        RectTransform viewport;
        bool dirty = true;
        int gameScopeRevision = -1;
        void Awake()
        {
            try
            {
                Settings = CodecraftSettings.Require();
                ObjectInterface = GetComponent<CodecraftObjectInterface>();
                if (!ObjectInterface)
                    throw new InvalidOperationException("[CodeCraft] CodecraftObjectInterface is required on the panel prefab.");
                if (ObjectInterface.targetObject)
                    ObjectInterface.Bind(ObjectInterface.targetObject);
                InitializeWorkspace();
                BlockLocalization.Changed += RefreshLanguage;
                BlockLocalization.Initialize();
                BindPanelView();
                ApplyTheme();
                blockLibrary.BuildCategories();
                LayoutPanel();
                if (ObjectInterface.loadExampleOnStart)
                    LoadExample();
            }
            catch
            {
                enabled = false;
                var surface = GetComponent<CodecraftPanelView>()?.panelRoot;
                if (surface)
                    surface.gameObject.SetActive(false);
                throw;
            }
        }

        void InitializeWorkspace()
        {
            if (Session != null)
                return;
            widgets = new BlockWidgetFactory(() => CurrentTheme, () => font, BindColor, Safe);
            var catalog = Settings.CreateBlockCatalog();
            BlockExtensionRegistration.Install(Extensions);
            var shared = Settings.Globals.Scope;
            Session = new WorkspaceSession(catalog, shared);
            Session.Changed += OnChanged;
            Session.ClipboardChanged += WriteClipboard;
            if (Application.isPlaying && (Application.platform == RuntimePlatform.WindowsEditor || Application.platform == RuntimePlatform.WindowsPlayer))
                systemFallback = TMP_FontAsset.CreateFontAsset("Malgun Gothic", "Regular", 48);
        }

        static void Release(Object value)
        {
            if (!value)
                return;
            if (Application.isPlaying)
                Destroy(value);
            else
                DestroyImmediate(value);
        }

        void OnDestroy()
        {
            if (Session != null)
            {
                Session.Game.Unregister(Session);
                Session.ClipboardChanged -= WriteClipboard;
                Session.Changed -= OnChanged;
            }

            ReleaseKeyboardFocus();
            BlockLocalization.Changed -= RefreshLanguage;
            if (panelPresentation)
                panelPresentation.TransitionStarted -= PrepareViewTransition;
            Runner?.Dispose();
            if (systemFallback)
            {
                if (font && font.fallbackFontAssetTable != null)
                    font.fallbackFontAssetTable.Remove(systemFallback);
                Release(systemFallback);
            }
        }

        void OnDisable()
        {
            ReleaseKeyboardFocus();
            ClosePopups();
            dialogs?.Close();
            if (dragging)
                CancelDrag();
            Runner?.Dispose();
            Runner = null;
            if (ObjectInterface)
                ObjectInterface.ClearSpeech();
        }

        public void Select(string id)
        {
            FocusWorkspace();
            Selected = id;
            renderer.HighlightSelection(id);
        }

        public void SelectCategory(string category) => blockLibrary.SelectCategory(category);
        public Vector2 ToWorkspace(Vector2 screen) => drag.ToWorkspace(screen);
        public Vector2 BlockScreenPosition(string id) => drag.BlockScreenPosition(id);
        public Vector2 SocketScreenPosition(string id, string slot) => drag.SocketScreenPosition(id, slot);
        public void BeginBlockDrag(string id, string type, bool template, Vector2 screen, Vector2 grabOffset = default)
            => drag.BeginBlockDrag(id, type, template, screen, grabOffset);
        public void DragBlock(Vector2 screen) => drag.DragBlock(screen);
        public void EndBlockDrag(Vector2 screen) => drag.EndBlockDrag(screen);
        public void CancelDrag() => drag?.CancelDrag();
        public void EndPan() => drag.EndPan();
        public void Zoom(float delta, Vector2 screen) => drag.Zoom(delta, screen);

        internal void RequestRedraw() => dirty = true;

        public void RefreshNow()
        {
            if (!BlockLocalization.IsReady) return;
            dirty = false;
            renderer.Rebuild();
            RefreshHistoryButtons();
        }

        void RefreshHistoryButtons()
        {
            if (undoButton) undoButton.interactable = Session.CanUndo;
            if (redoButton) redoButton.interactable = Session.CanRedo;
        }

        void OnChanged()
        {
            if (dragging)
                CancelDrag();
            dirty = true;
            RefreshHistoryButtons();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && dragging)
                CancelDrag();
        }

        void Update()
        {
            if (Session == null) return;
            if (Session.Game.Revision != gameScopeRevision)
            {
                gameScopeRevision = Session.Game.Revision;
                dirty = true;
            }

            if (CurrentTheme != Settings.Theme || CurrentTheme.Revision != appliedThemeRevision)
                ApplyTheme();
            Runner?.Tick(Settings.useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime);
            HandleWorkspaceInput();
            RefreshExecutionStatus();
        }

        void LateUpdate()
        {
            LayoutPanel();
            if (dirty && !dragging)
                RefreshNow();

            UpdateExecutionHighlights();
        }

        public void Safe(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Status(e.Message, true);
            }
        }

        public void Status(string text, bool error = false)
        {
            if (status)
            {
                status.text = BlockPresentation.Chrome(text);
            }
        }
    }
}
