# CodeCraft architecture

Start with [CodecraftObjectInterface](../Assets/CodeCraft/Objects/CodecraftObjectInterface.cs) to connect a target, [CodecraftPanelView](../Assets/CodeCraft/UI/Window/CodecraftPanelView.cs) to edit the panel, or [Block Catalog](../Assets/CodeCraft/Editor/BlockCatalog/BlockCatalogWindow.cs) to add a command. Paths below are relative to `Assets/CodeCraft/`.

## Where to make a change

| Responsibility | Files and settings |
| --- | --- |
| Original binding and per-clone command routing | `Objects/CodecraftObjectInterface.cs` |
| Click notifications, reset and clone creation | `Objects/CodecraftObjectBehaviour.cs` |
| Movement and rotation contract | `Objects/IBlockMotion.cs` |
| Color overrides, reset and cloning renderer properties | `Objects/CodecraftRenderer.cs` |
| Example target that moves a Transform | `Demos/CubeDemoBehaviour.cs` |
| Fire definitions, handlers and target contract | `CustomBlocks/Fire/` and the demo's `IBlockFire` implementation |
| Timing and waits inside a target action | `Core/Interpreter/CodecraftActionContext.cs` |
| Timing, limits and packs shared across panels | `Settings/CodecraftSettings.cs` on GameManager |
| Shared variables, lists, functions and signals | `Settings/CodecraftGlobals.cs` and `Core/Interpreter/GameScope.cs` |
| Default block theme | GameManager → CodecraftSettings → Default Theme, normally `UI/Themes/ThemeSetting.asset` |
| Theme properties | `UI/Themes/BlockTheme.cs` and `UI/Themes/Styles/` |
| Serialized prefab references | `UI/Window/CodecraftPanelView.cs` |
| Panel, library and workspace layout | RectTransforms and layout groups in `Prefabs/CodeCraftPanel.prefab` |
| Category buttons, visibility and library contents | `UI/BlockLibrary/BlockLibrary.cs` and `BlockCategorySelection.cs` |
| Library width | `UI/BlockLibrary/LibraryResizeHandle.cs` and `UI/BlockEditor/CodecraftBlockEditor.Layout.cs` |
| Dynamic text fields and dropdowns | `UI/BlockRendering/BlockWidgetFactory.cs` |
| Overlay references and listener binding | `UI/Dialogs/CodecraftOverlayView.cs` |
| Keyboard and mouse picker layout | `PanelRoot/Overlay/InputPickerOverlay` in the prefab |
| JSON display, validation and import | `UI/Dialogs/WorkspaceJsonDialog.cs` and `Core/Workspace/WorkspaceSession.Json.cs` |
| Right-click copy, paste and delete | `UI/Dialogs/WorkspaceContextMenu.cs` |
| Trash, pan, zoom and centering | `UI/DragAndDrop/WorkspaceDragController.cs` and `UI/BlockEditor/CodecraftBlockEditor.Commands.cs` |
| Variable, function and signal dialogs | `UI/Dialogs/WorkspaceDialogs.cs` and `BlockEditorDialogs.cs` |
| Toolbar and language dropdown | `UI/BlockEditor/CodecraftBlockEditor.Bindings.cs` |
| Panel background and opacity | `CodecraftPanelView.backgroundColor` and the prefab's Slider |
| Block contours, sockets and measurements | `UI/BlockRendering/BlockShape.cs` and `BlockVisualLayout.cs` |
| Workspace views and library templates | `UI/BlockRendering/WorkspaceRenderer.cs` |
| Pointer events, temporary drag layer and insertion preview | `UI/DragAndDrop/BlockDragHandler.cs` and `WorkspaceDragController.cs` |
| Keyboard and mouse bindings | `UI/Input/CodecraftInput.cs` and `UI/BlockEditor/CodecraftBlockEditor.Input.cs` |
| Window movement, resizing and compact mode | `UI/Window/CodecraftPanelWindow.cs` and `CodecraftPanelPresentation.cs` |
| Floating execution log | `UI/Debug/CodecraftDebugWindow.cs` |
| World-space speech | `Objects/CodecraftSpeechBubble.cs` |
| Language loading and string tables | `Localization/BlockLocalization.cs` and the `NativeBlocks` collection |
| Translated block sentences | `UI/BlockRendering/BlockPresentation.cs` |
| Custom blocks | Pack asset and C# handler in `CustomBlocks/<name>/` |
| Built-in definitions and library order | `Resources/NativeBlocks/BlockPacks/StandardBlocks.json` |
| Built-in behavior | `BuiltInBlocks/<category>/<name>Block.cs` |
| Graph model and validation | `Core/Blocks/BlockNode.cs` and `Core/Workspace/WorkspaceDocument.cs` |
| Connect, move, remove, copy and paste | `Core/Workspace/WorkspaceSession.GraphEditing.cs` |
| Variable and parameter edits | `Core/Workspace/WorkspaceSession.Variables.cs` and `WorkspaceSession.Procedures.cs` |
| Undo and Redo | `Core/Workspace/WorkspaceSession.cs` and `HistoryEntry.cs` |
| Scheduling, cancellation and event dispatch | `Core/Interpreter/RunSession.cs` |
| Expression evaluation, statements and actions | `RunSession.Expressions.cs`, `RunSession.Statements.cs` and `RunSession.TargetActions.cs` |
| Custom execution contracts | `Core/Extensions/BlockContext.cs` and `ExecutionRegistry.cs` |
| Catalog UI and generated registrations | `Editor/BlockCatalog/BlockCatalogWindow.cs` and `BlockRegistryGenerator.cs` |

Unity compiles runtime scripts into `Assembly-CSharp` and the `Editor` tools into `Assembly-CSharp-Editor`. This project uses Unity's default assemblies. The block and registry generators follow the same layout.

## How the parts work together

### Opening a panel

One `CodecraftBlockEditor` owns each panel's editing session. The `CodecraftBlockEditor.*` partial files separate bindings, commands, input, execution, layout and theme updates. `CodecraftObjectInterface.Workspace` checks that there is exactly one editor. Duplicate editors would compete for input and could export a different document from the one on screen.

`InitializeWorkspace` reuses an existing session. It loads the registered block packs, installs extension handlers and registers with the shared game scope. The panel binds its prefab controls immediately. The library and workspace wait for the first language table request before drawing blocks. A failed request falls back to the definitions' labels.

When **Load Example On Start** is enabled, `LoadExample()` reads `ExampleWorkspaceJson` in [CodecraftBlockEditor.cs](../Assets/CodeCraft/UI/BlockEditor/CodecraftBlockEditor.cs). Replace that string with a workspace export to customize the first program.

### Editing a stack

`WorkspaceDragController` handles the gesture. `WorkspaceRenderer` measures the blocks, renders a preview and tracks the current views. `BlockLibrary` filters definitions and requests templates. `WorkspaceDialogs` handles the dialogs. The document changes only when the session commits an edit.

Use one `Session.Edit(...)` call per user action. Direct writes to `Document.blocks` from the UI bypass validation and Undo/Redo. `WorkspaceDocument` indexes blocks by ID and collects child IDs to identify roots while preserving document order. `BlockNode.Clone()` copies fields and links independently. Update its copy logic when adding a mutable collection. Adjacent history entries can reuse the same JSON snapshot at their shared boundary.

Undo and Redo buttons update when the session changes. `BringToFront` and `FocusWorkspace` determine which panel receives shortcuts. UI code that depends on Unity assets or scene objects accesses the extension layer in `Core/Extensions/Unity`.

### Running a program

The editor passes a document snapshot and `CodecraftObjectInterface.Host` to `RunSession`. Each frame, `Tick` advances independent flows. Repeated activations of a single event block on a single actor wait in order. The actor also keeps its movement queue and speech revision separate from other actors.

Built-in handlers extend `BuiltInBlock`. `StandardBlockCatalog` joins their IDs to pack definitions. For example, change a distance default in `StandardBlocks.json`, follow the request in [MoveForwardBlock](../Assets/CodeCraft/BuiltInBlocks/Motion/MoveForwardBlock.cs), or inspect loop scheduling in [RepeatBlock](../Assets/CodeCraft/BuiltInBlocks/Control/RepeatBlock.cs).

The original and each clone have separate `TargetBinding` instances implementing [IBlockHost](../Assets/CodeCraft/Core/Interpreter/IBlockHost.cs). A movement resolves `Motion` to an active `IBlockMotion` on the object. The host skips unsupported movement with a diagnostic. `CreateClone()` returns a new host and `RemoveClone()` releases the copy when execution ends.

Custom handlers use `[BlockAction]` or `[BlockValueProvider]`. Within a handler, `ctx.TargetObject()` gives the actual object for that flow. See [implementing target actions](CustomBlocks.md) for examples.

## Components on the panel

| Component | Role |
| --- | --- |
| `CodecraftObjectInterface` | Target binding, library selection and public execution API |
| `CodecraftPanelView` | Serialized UI references and panel background |
| `CodecraftBlockEditor` | One session per panel, input routing and execution |
| `CodecraftPanelWindow` | Move, resize and keep part of the title bar reachable |
| `CodecraftPanelPresentation` | Compact transitions and library visibility |
| `BlockDragHandler` | Forward individual block gestures |
| `WorkspaceNavigationHandler` | Pan and zoom the empty workspace |
| `PanelWindowInputHandler` | Move by the title bar and resize by the bottom-right handle. Enable **Is Resize Handle** only on that handle. |

## Panel hierarchy

```text
CodeCraftPanel
└─ PanelRoot
   ├─ WindowBackground
   ├─ WindowTitleBar
   │  ├─ ConnectedObjectLabel
   │  ├─ LanguageDropdown
   │  ├─ OpacitySlider / Track / FillArea / HandleSlideArea
   │  ├─ OpacityLabel
   │  ├─ MinimizeButton
   │  └─ RestoreButton
   ├─ Body
   │  ├─ BlockLibraryPanel
   │  │  ├─ Header / TitleLabel
   │  │  ├─ CategoryTabs / Content / <Category>CategoryButton
   │  │  ├─ CategoryLabel
   │  │  ├─ BlockScrollView / Content / <block_type>_Template
   │  │  └─ LibraryResizeHandle
   │  ├─ BlockWorkspacePanel
   │  │  ├─ Header
   │  │  │  └─ PlaybackToolbar
   │  │  │     ├─ RunButton / Icon
   │  │  │     ├─ StepButton / Icon
   │  │  │     ├─ StopButton / Icon
   │  │  │     ├─ UndoButton / Icon
   │  │  │     ├─ RedoButton / Icon
   │  │  │     ├─ ExportButton / Icon
   │  │  │     ├─ LoadButton / Icon
   │  │  │     └─ DebugButton / Icon
   │  │  ├─ BlockViewport
   │  │  │  ├─ BlockCanvas
   │  │  │  │  ├─ GridBackground
   │  │  │  │  ├─ ConnectionPreview
   │  │  │  │  └─ <block_type>_<short_id>
   │  │  │  └─ WorkspaceTools
   │  │  └─ DebugWindow
   │  └─ LibraryToggleButton / Icon
   ├─ Overlay
   │  ├─ TextMeasurement
   │  ├─ ContextMenuBackdrop / JsonModalBackdrop / FunctionSignatureOverlay
   │  └─ NewVariableOverlay / NewSignalOverlay / InputPickerOverlay
   └─ ResizeHandles / BottomRightResizeHandle
```

## Editing the prefab

Edit static layout, fonts, sprites and colors in [CodeCraftPanel.prefab](../Assets/CodeCraft/Prefabs/CodeCraftPanel.prefab). Runtime code binds serialized references. Renaming a referenced control preserves its connection. Assign a replacement object to the corresponding view field. Keep the `<Category>CategoryButton` naming convention because the library looks up categories by name.

Keep overlays inactive by default. To preview a dialog, enable it in Prefab Mode, edit it and disable it again. `CodecraftOverlayView` owns the references. Opening a dialog replaces its own temporary listeners and content while keeping Inspector listeners intact. Dynamic block fields and variable rows are populated from data.

Match component class names to C# filenames. Move existing scripts with their `.meta` files to preserve GUIDs. Changing serialized identifiers such as `type`, `id`, `fields` or `links` affects existing JSON. Plan a migration before renaming them. Exports contain the document only. The clipboard and Undo/Redo history belong to the current editing session.

See the [development tools](../Tools/Development/README.md) for prefab inspection, localization and builds. Check a change in [Play mode](../DEVELOPMENT.md#run-the-cube-demo) and [in a browser](../DEVELOPMENT.md#run-in-a-browser).
