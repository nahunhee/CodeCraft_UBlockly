# CodeCraft Native Blocks

Native C# block document, transactional workspace editing, transactional Undo/Redo, cooperative execution, and a uGUI/TMP runtime editor for Unity 6.

The [developer guide](../../DEVELOPMENT.md) walks through dropping blocks, running a program, sending commands to a scene object and authoring a custom block. See the [project overview](../../README.md) for a demo.

## Where to make a change

| Folder | Responsibility |
| --- | --- |
| [Core/Blocks](Core/Blocks/) | Block definitions, catalog entries, nodes and values |
| [Core/Workspace](Core/Workspace/) | Graph validation, editing, Undo/Redo and JSON snapshots |
| [Core/Interpreter](Core/Interpreter/) | RunSession, expression evaluation, scheduling and target commands |
| [Core/Extensions](Core/Extensions/) | Custom handler contracts and the execution registry. The Unity subfolder connects these to assets and scene objects. |
| [BuiltInBlocks](BuiltInBlocks/) | One handler per standard block, grouped by category |
| [Resources/NativeBlocks](Resources/NativeBlocks/) | Standard definitions and library order in [StandardBlocks.json](Resources/NativeBlocks/BlockPacks/StandardBlocks.json), plus runtime resources |
| [CustomBlocks](CustomBlocks/) | Game-specific block packs and handlers |
| [Settings](Settings/) | GameManager settings and data shared across panels |
| [Objects](Objects/) | Target binding, motion, speech, rendering and cloning |
| [Prefabs](Prefabs/) and [UI](UI/) | Panel layout, editor input, drag and drop, block drawing, dialogs, debug window, icons and themes |
| [Localization](Localization/) | Language selection and Unity string tables |
| [Editor/BlockCatalog](Editor/BlockCatalog/) | Block Catalog tools and generation of [the handler registry](Generated/CodeCraftGeneratedRegistry.cs) |
| [Demos](Demos/) | [Cube scene](Demos/CubeDemo.unity) and a working object implementation |

## Follow a block from the panel to the scene

[CodecraftBlockEditor](UI/BlockEditor/CodecraftBlockEditor.cs) coordinates editing through [WorkspaceSession](Core/Workspace/WorkspaceSession.cs). During execution it advances [RunSession](Core/Interpreter/RunSession.cs), which dispatches the current block to a built-in or custom handler.

`CodecraftObjectInterface.Host` supplies the current panel's original binding. Each clone gets a separate binding. Implement `IBlockMotion` for timed movement and rotation. Derive from `CodecraftObjectBehaviour` for click notifications, reset and cloning. Speech uses `CodecraftSpeechBubble`, and color uses the target renderer. A custom block can call a game-specific component directly through `ctx.TargetObject()`. See [object behaviour authoring](../../Docs/CustomBlocks.md).

Open `Assets/CodeCraft/Demos/CubeDemo.unity` and enter Play Mode. Click Run, then press Space to launch a sphere with the [Fire block](CustomBlocks/Fire/). The [user guide](../../Docs/GettingStarted.md) covers setup and authoring.

Custom definitions and handlers live together under `Assets/CodeCraft/CustomBlocks/<block or pack name>/`. Use **CodeCraft > Block Catalog** to create an action or value block with its `.asset` and `.cs` in the same folder. Creation adds the pack to loaded GameManagers through `CodecraftSettings.customBlockPacks`. Save the scene to keep that reference. In other scenes, assign the packs under **Custom Block Packs**. The registry generator finds handlers in `CustomBlocks`, and each scene's GameManager selects the packs available in its catalog.

For file ownership, component roles, prefab hierarchy and common maintenance tasks, start with [the maintenance map](../../Docs/Architecture.md). Static UI is authored into the prefab and bound through `CodecraftPanelView`; Play Mode does not rebuild the panel hierarchy. The `CodecraftBlockEditor.*` files are feature sections of one workspace coordinator, while library, widget and dialog behavior have their own classes.

Programs are transferred through Export JSON / Load JSON panels and the clipboard. There is no workspace file I/O or save slot. Right-click blocks for Copy/Paste/Delete and blank workspace for Paste. Drop a dragged stack on the lower-right trash icon to delete it; the buttons below zoom in, zoom out and center the view. Variable fields select existing names or create a name in place.

All CodeCraft scripts live under Assets/CodeCraft without custom assembly definitions. The toolbar exposes Export/Load directly. CodecraftPanelView applies the opacity Slider's value; its range and initial value are configured on the prefab Slider component.

The startup example is the static ExampleWorkspaceJson string in UI/BlockEditor/CodecraftBlockEditor.cs. loadExampleOnStart loads it through the normal JSON import path; no separate example program script is needed.

Overlay windows and menus are inactive children of CodeCraftPanel.prefab. CodecraftOverlayView holds their serialized references. Opening a window only updates content/listeners and visibility; it does not construct or destroy the window. Variable rows reuse an inactive template inside the same prefab.
