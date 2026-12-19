# CodeCraft Unity developer guide

[Project overview](README.md)

Build a program by snapping blocks together, then run it on a GameObject. CodeCraft is a native Unity block editor built with C#, uGUI and TextMesh Pro. Each panel controls one object. Multiple panels can share data, call functions and exchange signals.

[Getting started](Docs/GettingStarted.md) · [Source map](Assets/CodeCraft/README.md) · [Architecture](Docs/Architecture.md) · [Custom blocks](Docs/CustomBlocks.md) · [Localization](Docs/Localization.md)

## Run the cube demo

1. Clone [CodeCraft](https://github.com/nahunhee/CodeCraft_UBlockly) or download and extract the source ZIP. The images and fonts are included.
2. Open the folder containing `Assets`, `Packages` and `ProjectSettings` in Unity Hub. Use [Unity 6000.6.0f1](ProjectSettings/ProjectVersion.txt) and let Unity finish importing packages and assets.
3. Open [CubeDemo.unity](Assets/CodeCraft/Demos/CubeDemo.unity) and press **Play** in Unity. Drag the panel by its title bar to uncover the cube.
4. Click **Run** in the panel. The example moves the cube forward three times and displays “Mission complete!” Click the cube to change its color or press **Space** in the Game view to launch a sphere.

To keep your edits after you leave Play mode, copy the output of **Export JSON** and paste it into **Load JSON** next time. To build your own stack from scratch, turn off **Load Example On Start** before entering Play mode.

## Run in a browser

1. Install **Web Build Support** for Unity 6000.6.0f1 in Unity Hub.
2. Open **File → Build Profiles**, select [Web - Desktop - Development](Assets/Settings/Build%20Profiles/Web%20-%20Desktop%20-%20Development.asset) and choose **Switch Profile** if needed. The profile uses the shared scene list with the cube demo.
3. Choose **Build And Run** and save the build under `Builds/Web`. Unity serves the game over HTTP. Click inside the game before using the keyboard.

The four Localization groups use **LZ4** for their local Addressables bundles. Keep **Use Default Schema Settings** off for these groups so the Web build uses the saved compression setting. Rebuild the content after changing the string tables. For Korean text, [configure a font for WebGL](Docs/Localization.md#korean-text-in-webgl) before building.

The included profile is for development. For a public deployment, disable **Development Build** in a copy of the profile and serve the entire output directory over HTTPS. Keep generated builds out of the source repository.

## Add a panel to a scene

1. Place [GameManager.prefab](Assets/CodeCraft/Prefabs/GameManager.prefab) in the scene. Use one active [CodecraftSettings](Assets/CodeCraft/Settings/CodecraftSettings.cs) on the GameManager. If you turn off **Create Event System**, provide an EventSystem with an InputSystemUIInputModule.
2. Add [CodeCraftPanel.prefab](Assets/CodeCraft/Prefabs/CodeCraftPanel.prefab) under a Canvas. Set **Codecraft Object Interface → Target Object** to the GameObject you want to control. Add another panel to control a second target.
3. Implement [IBlockMotion](Assets/CodeCraft/Objects/IBlockMotion.cs) on a component for movement and rotation. Extend [CodecraftObjectBehaviour](Assets/CodeCraft/Objects/CodecraftObjectBehaviour.cs) for clicks, reset and cloning. [CubeDemoBehaviour](Assets/CodeCraft/Demos/CubeDemoBehaviour.cs) demonstrates both.

### Choose which blocks to show

The GameManager loads the **Standard Block Pack** and **Custom Block Packs**. On a panel, enable **Block Library → Use Custom Block Selection**. Check a category or expand it to select individual blocks. **Select All** and **Deselect All** change the entire list.

- When selection is off, the library shows every public block and retains your saved choices.
- When selection is on, a new block needs to be checked before it appears. Categories with no visible blocks are hidden.
- The filter controls the library only. The full catalog is available to programs, JSON imports and pasted stacks. A library filter cannot restrict which commands a program may run.

Keep `BlockScrollView/Content` empty in the prefab. The panel builds its list after the first localization request finishes. In Prefab Mode, the Inspector can preview available packs even without a scene GameManager.

## Follow a block from drag to execution

```text
when run starts
    repeat 3 times
        move forward 1
    say "Done"
```

1. [WorkspaceDragController](Assets/CodeCraft/UI/DragAndDrop/WorkspaceDragController.cs) identifies a compatible socket. [WorkspaceSession](Assets/CodeCraft/Core/Workspace/WorkspaceSession.GraphEditing.cs) records the connection in a [WorkspaceDocument](Assets/CodeCraft/Core/Workspace/WorkspaceDocument.cs). The repeat block's `DO` link points to the first block inside it. Its `$next` link points to the speech block.
2. [CodecraftBlockEditor.Run](Assets/CodeCraft/UI/BlockEditor/CodecraftBlockEditor.Execution.cs) starts a [RunSession](Assets/CodeCraft/Core/Interpreter/RunSession.cs) with a snapshot of the program. Changes made while it runs apply on the next run.
3. The interpreter evaluates [expressions](Assets/CodeCraft/Core/Interpreter/RunSession.Expressions.cs) and schedules [statements](Assets/CodeCraft/Core/Interpreter/RunSession.Statements.cs). [MoveForwardBlock](Assets/CodeCraft/BuiltInBlocks/Motion/MoveForwardBlock.cs) passes the distance and duration to the active target through [CodecraftObjectInterface](Assets/CodeCraft/Objects/CodecraftObjectInterface.cs).
4. Each move waits for the target's coroutine to finish. After the third move, the target displays a world-space speech bubble. If the target lacks an active motion component, the editor logs a message and skips the movement.

### Timing, events and shared data

[CodecraftBlockEditor.Update](Assets/CodeCraft/UI/BlockEditor/CodecraftBlockEditor.cs) advances the interpreter each frame. The default minimum statement duration is 0.2 seconds, followed by a 0.1-second interval. A one-second movement takes the full second. Use [CodecraftActionContext](Assets/CodeCraft/Core/Interpreter/CodecraftActionContext.cs) for actions that should follow the interpreter's clock.

- **Pause** freezes that clock. **Step** advances one statement. **Stop** cancels the panel's pending work and removes its clones.
- Repeated calls to the same event block on the same object run in arrival order. Separate event blocks can progress concurrently, even on the same key. Movement commands on one target take turns.
- Keyboard input reaches the original and its clones. For input-triggered stacks, only the original executes the clone command. The new copy runs `when cloned`, while the creating object continues its own stack. Clicking a clone targets that copy.
- Panels using the same GameManager share variables, lists, functions and signals through [GameScope](Assets/CodeCraft/Core/Interpreter/GameScope.cs). [Functions](Assets/CodeCraft/Core/Interpreter/RunSession.Functions.cs) execute on the caller's object with their own arguments. Restarting a panel preserves shared variables and lists.
- [Broadcast](Assets/CodeCraft/BuiltInBlocks/Events/BroadcastBlock.cs) sends a signal to matching active listeners, including clones. The sender continues without waiting for them.

## Add a custom block

Open **CodeCraft → Block Catalog → + New block**. Set the label, ID, category, block type and inputs, then choose **Create block**. The [catalog](Assets/CodeCraft/Editor/BlockCatalog/BlockCatalogWindow.cs) creates an asset and a handler under [CustomBlocks](Assets/CodeCraft/CustomBlocks/README.md). Save the scene to keep the GameManager's pack reference. Use **Definition** or **JSON** to edit an existing block.

### Example — Fire

[FireBlock.asset](Assets/CodeCraft/CustomBlocks/Fire/FireBlock.asset) defines the `custom_fire` ID. The [handler](Assets/CodeCraft/CustomBlocks/Fire/FireBlock.cs) asks the current object to launch a projectile.

```csharp
[BlockAction("custom_fire")]
public static IEnumerator Run(BlockContext ctx)
{
    GetLauncher(ctx)?.Fire();
    yield break;
}
```

`GetLauncher` finds [IBlockFire](Assets/CodeCraft/CustomBlocks/Fire/IBlockFire.cs) on the current target. If the component is missing, it logs a warning and the program continues. The cube creates a sphere and sets its Rigidbody velocity. The sphere keeps moving after the block finishes. [Fire at speed](Assets/CodeCraft/CustomBlocks/Fire/FireAtSpeedBlock.cs) overrides the speed for one launch. See the [robot example](Docs/CustomBlocks.md#use-the-fire-blocks-on-a-robot) to reuse these blocks.

The [registry generator](Assets/CodeCraft/Editor/BlockCatalog/BlockRegistryGenerator.cs) discovers handlers after compilation. A value block uses `[BlockValueProvider("block_id")]` and returns a `BlockValue`. Both kinds of handler read evaluated inputs from [BlockContext](Assets/CodeCraft/Core/Extensions/BlockContext.cs) and can access the current object with `ctx.TargetObject()`.

## Where to make a change

| Task | File or setting |
| --- | --- |
| Edit a built-in block's inputs, order or defaults | [StandardBlocks.json](Assets/CodeCraft/Resources/NativeBlocks/BlockPacks/StandardBlocks.json) |
| Implement built-in behavior | [BuiltInBlocks](Assets/CodeCraft/BuiltInBlocks/), one handler per block |
| Change editing and Undo/Redo | [WorkspaceSession](Assets/CodeCraft/Core/Workspace/WorkspaceSession.cs) |
| Set timing, limits or available packs | **GameManager → CodecraftSettings** |
| Change block colors, spacing or drop previews | [ThemeSetting.asset](Assets/CodeCraft/UI/Themes/ThemeSetting.asset) under **Default Theme**. Type overrides category, then the default color applies. |
| Edit buttons, panel layout or overlays | [CodeCraftPanel.prefab](Assets/CodeCraft/Prefabs/CodeCraftPanel.prefab) |
| Edit the startup program | `ExampleWorkspaceJson` in [CodecraftBlockEditor.cs](Assets/CodeCraft/UI/BlockEditor/CodecraftBlockEditor.cs) |

**Block definitions** describe library entries. Standard and custom packs use the same loader. A custom pack can embed JSON or reference a **Definition File**. **Workspace JSON** describes the player's block instances, fields, positions and links. The startup example uses this same format.

## Before sharing changes

- Connect blocks, undo and redo the connection, then switch languages. Values and links should survive. Open the debug window to inspect targets, execution order and values.
- For new blocks, check the GameManager's pack list and the panel's library filter. Use **CodeCraft → Validate and Generate Block Registry** and review the [generated registry](Assets/CodeCraft/Generated/CodeCraftGeneratedRegistry.cs).
- Commit Unity assets with their `.meta` files. Keep [manifest.json](Packages/manifest.json) and [packages-lock.json](Packages/packages-lock.json) together when packages change. Unity generates `Library`, `Temp`, `Logs` and `Builds` locally.
- See [development tools](Tools/Development/README.md) for localization, panel inspection and Web or Windows builds.
