# Using CodeCraft in Unity

Start with the [cube demo](../DEVELOPMENT.md#run-the-cube-demo). This guide covers setting up a scene, building a program and extending the editor. For class responsibilities and prefab structure, see the [architecture guide](Architecture.md).

## Set up a scene

1. Add [GameManager.prefab](../Assets/CodeCraft/Prefabs/GameManager.prefab) once. Keep one enabled `CodecraftSettings` on the GameManager. Missing, duplicate or incorrectly placed settings stop initialization.
2. Place [CodeCraftPanel.prefab](../Assets/CodeCraft/Prefabs/CodeCraftPanel.prefab) inside a Canvas. If the scene already owns an EventSystem, use an InputSystemUIInputModule. The GameManager can create one when needed.
3. Set **Codecraft Object Interface → Target Object** to the original GameObject. Attach [CubeDemoBehaviour](../Assets/CodeCraft/Demos/CubeDemoBehaviour.cs) for a quick example or [implement your own actions](CustomBlocks.md).
4. Enable **Load Example On Start** for the demo program or clear it for an empty document. Enter Play mode. The title bar identifies the target. An unassigned target displays `null`.

Each panel has one original target. Spawn and bind a panel from a game script with the following calls. The prefab argument is its `CodecraftObjectInterface` component. Pass the parent Canvas transform as the third argument.

```csharp
var panel = CodecraftObjectInterface.Spawn(panelPrefab, targetObject, parentCanvas.transform);
panel.Run();

// Rebinding stops the active run before changing targets.
panel.Bind(anotherObject);
```

### GameManager settings

| Setting | Default and behavior |
| --- | --- |
| Block Execution Interval | 0.1 seconds between statements in the same flow |
| Block Execution Duration | 0.2 seconds minimum for a statement, also used for ordinary movement and rotation |
| Use Unscaled Time | Enabled. The interpreter can progress independently of `Time.timeScale`. |
| Instruction Budget | 512 interpreter steps per tick |
| Maximum Concurrent Flows | 128 active flows per run, including queued events |
| Maximum Clones | 128 copies per run |
| Snap Distance | Connection search radius, adjusted for zoom |
| Drop Preview Opacity | 0.35 for the placement preview |
| Dragged Block Opacity | 0.7 for the moving template or stack |
| Default Theme | Shared style for rendered blocks, normally [ThemeSetting.asset](../Assets/CodeCraft/UI/Themes/ThemeSetting.asset) |
| Standard Block Pack | The pack that reads [StandardBlocks.json](../Assets/CodeCraft/Resources/NativeBlocks/BlockPacks/StandardBlocks.json) |
| Custom Block Packs | Additional packs available to panels in this scene. Assign or remove empty entries. |

Value expressions are evaluated without adding a statement delay. Timed actions such as wait, glide and timed speech respect their own durations and the statement minimum. A coroutine taking one second still runs for one second when the minimum is 0.2 seconds. The interval starts after the action finishes.

## Use the panel

Drag the title bar with a mouse or touch to move the window. Drag the bottom-right handle to resize it. A portion of the title bar stays reachable when you move the window beyond the Canvas. The default reachable area is 120 × 24 canvas units. **Keep Fully Inside Parent** applies stricter bounds. A second pointer cannot take over an active gesture.

Click a visible part of a panel to bring it to the front. The selected panel receives editing shortcuts. Use the library toggle to collapse or reopen the library. Drag its divider to adjust the library width without scaling the block templates. The workspace uses the remaining width.

Use **Minimize** to show the compact workspace and **Restore** to return to the previous size. The library's collapsed state is independent of compact mode. `CodecraftPanelPresentation` controls the animation. Its class defaults are **Compact Size** 640 × 420, **Compact Minimum Size** 460 × 300 and **Transition Duration** 0.24 seconds. A duration of zero skips the animation. **Easing** controls its pace. Edit title bar height directly in the prefab.

The opacity slider affects the whole window. Set its minimum, maximum and starting value in the prefab's Slider. **Codecraft Panel View → Background Color** controls the assigned background Image. Set other static control colors, fonts and sprites on the prefab.

## Assemble a program

1. Clear the category filter by clicking the selected icon again. Choose **Events** and drag `when run starts` onto the workspace.
2. Choose **Control** and drag `repeat 3 times` under the start block. Release when the insertion line appears.
3. Choose **Motion** and drop `move forward 1` inside the repeat block. A gray preview shows where the block will fit.
4. Place a `say` block below the entire loop. Press **Run**. The object should move three times and speak once.

### Connections and previews

The dragged block follows the pointer over the library and the workspace. Move near a compatible socket to preview the insertion. Releasing commits the connection. Moving away or pressing Escape dismisses the preview. A preview uses a temporary layout and leaves the document and history untouched.

- Insert a statement between two connected blocks to keep the rest of the stack attached.
- Connect a value to a matching input or an `Any` input. Disconnect it to restore the field's previous value.
- A value preview follows its block's shape and nested inputs. Boolean values use a hexagon. Numbers, text, lists and calculations use rounded contours.
- Drag empty workspace to pan and turn the mouse wheel to zoom. The controls below the trash can zoom in, zoom out and center the program.

### Editing and history

Right-click a block to copy, paste or delete. Right-click the workspace to paste at that location. Ctrl/Cmd+V pastes at the current pointer position, including after panning or zooming. You can also drag a stack onto the trash can. Its background highlights when it can accept the drop.

Use **Undo** and **Redo** in the toolbar or Ctrl+Z and Ctrl+Y. An active text field gets editing shortcuts first. Undo restores document edits such as pasting or reconnecting blocks. It does not reverse movement already applied to a GameObject.

`WorkspaceSession.AddInput` and `RemoveInput` manage dynamic inputs on blocks such as `if` and `join`. Removing a connected input leaves the child in the workspace. Undo restores the connection.

## Run and debug

| Control | Effect |
| --- | --- |
| Run | Start a snapshot of the current program. Edits made while it runs take effect on the next run. |
| Pause / Resume | Freeze or resume the interpreter clock and actions using that clock. |
| Step | Start a run if necessary, complete one statement and pause the flows. |
| Stop | Cancel actions and waits, clear speech from this run and remove its clones. Already applied changes to the original remain. |
| Debug | Toggle a floating log of targets, block order and evaluated values. Drag the title and bottom-right corner to move and resize it. |

Running blocks are highlighted. A failed block uses the error color. To reset a target in game code, stop the panel and call `ResetTarget()`. The target defines which state it restores.

### Events and clones

Start blocks run once per run. Two separate event blocks can run concurrently, even when they listen to the same key. Repeating the same event on the same actor queues another activation behind the previous one. A target's movement operations also take turns.

Click the input field in `when … is pressed`. Choose a key or mouse button in the picker, or press a key, then click **Apply**. Mouse bindings include left, right, middle and the two side buttons. The editor records a binding change in Undo/Redo.

`when this object clicked` targets the clicked object. The demo uses a collider and the main camera, and filters clicks over UI. Game scripts can also call `panel.NotifyTargetClicked()` or `NotifyClicked()` on the target behavior.

`create clone of this object` gives the copy its own host. Only that copy starts its `when cloned` stacks. The creator continues its own stack. The clone retains its parent's renderer overrides and can move, change color, speak and run custom blocks independently. The panel stays bound to the original.

Keyboard and mouse input reaches existing clones too. Only the original performs clone creation in an input-triggered stack. A single clone command under Space adds one copy per press. Signal handlers still run for every matching actor, so a clone command under a signal can multiply copies. Avoid an unconditional clone command under `when cloned`. Stop, a new run or disabling the panel removes the copies. Override `CodecraftObjectBehaviour.CreateClone()` for custom initialization.

## Share data between panels

Panels on the same GameManager share variables, lists, functions and signals. Reusing a name gives access to the same value. Choose different names for independent values. A new variable starts at zero. Click a variable field to choose an existing name or use **+ New variable**. Remove references before deleting a variable.

Click the function name on `define` to edit its name and parameters together. Separate parameters with commas. Leave the parameter field empty for a function with no arguments. The dialog rejects blank or duplicate names and empty entries. Cancel leaves the document unchanged. Applying a signature change creates one undoable edit.

Calls track parameter IDs. Reordering parameters moves the corresponding values or connected blocks with them. Changing a function's name updates its callers. When one panel calls a shared function defined in another, movement affects the caller's object. Arguments belong to that invocation.

### Signals and external input

Use the name field on `broadcast` or `when I receive` to select a signal or create one. Signals go to matching listeners in active panels. The sender continues immediately. If a receiving panel is at its flow limit, other panels can still receive the signal.

To trigger the same action from touch, a keyboard or a controller, create a signal named `Jump` and attach the desired stack to `when I receive Jump`.

1. On a touch UI button, connect **On Click** to `CodecraftObjectInterface.SendSignal` and pass `Jump`.
2. In an Input Actions asset, create a Button action named `Jump`. Bind Space, a controller button or another input.
3. Set PlayerInput's notification behavior to **Invoke Unity Events**. Connect the action to `CodecraftObjectInterface.OnInputAction`. The callback sends the action name only in the performed phase.

For built-in key and mouse IDs, see [CodecraftInput](../Assets/CodeCraft/UI/Input/CodecraftInput.cs). Keep device mapping separate from the object behavior so the same block can serve multiple devices.

## Export and load JSON

Click **Export JSON** to copy the current workspace. **Load JSON** opens a paste field. A successful import stops the active run and replaces the document as an undoable edit. The program contains `version`, `blocks` and `variables`. History, the clipboard and live scene state are local to the session.

The runtime API is `editor.ExportJson()` and `editor.ImportJson(json)`. The panel transfers text and does not write save slots or open a file picker. To customize the starting program, replace `ExampleWorkspaceJson` in [CodecraftBlockEditor.cs](../Assets/CodeCraft/UI/BlockEditor/CodecraftBlockEditor.cs). Double internal quotes in the C# verbatim string. `LoadExample()` uses the same import path.

## Creating a custom block

Open **CodeCraft → Block Catalog**. The catalog reads the standard and custom definitions and provides a preview.

1. Choose **+ New block**. Enter a label such as `Fire Laser` and check the proposed ID. Keep the ID stable once programs reference it.
2. Choose a category and an action or value type. An action joins a stack. A value block plugs into a compatible input.
3. Use **+ Add input** for a numeric input. Set **Name** to `SPEED` and **Default** to `8`. An optional message such as `fire at speed {SPEED}` positions the input in the sentence.
4. Click **Create block**. The catalog writes a definition asset and C# handler into `Assets/CodeCraft/CustomBlocks/<name>/`. Save the scene to retain the new GameManager reference. In another scene, add the pack under **Custom Block Packs**.
5. Implement the handler and let Unity compile. The registry generator updates the handler list. Start Play mode again. If the panel uses a custom block selection, enable the new block in its Inspector.

Edit existing definitions under **Definition** or **JSON** and choose **Save changes**. An asset can contain JSON or reference a separate definition file. Built-in definitions use the same loader. The JSON tab shows the selected block's properties.

A statement handler uses `[BlockAction("block_id")]` and returns an `IEnumerator`. Use `[BlockValueProvider("block_id")]` and return `BlockValue` for an expression. `ctx.Inputs` contains evaluated inputs. Import `CodeCraft.Blocks.UI` for `ctx.TargetObject()`.

The [Fire examples](../Assets/CodeCraft/CustomBlocks/README.md) each have an asset and a handler. Both call the same target interface. The cube implements that interface and handles actual physics. See [Custom blocks](CustomBlocks.md) for the complete target example.

## World-space speech

A speech block finds or adds a [CodecraftSpeechBubble](../Assets/CodeCraft/Objects/CodecraftSpeechBubble.cs) on the current target. The GameManager component supplies shared defaults. Each speaker owns its own anchor, world-space Canvas, timer and text. A bubble can also be used from a script.

```csharp
using CodeCraft.Blocks.UI;

var bubble = CodecraftSpeechBubble.GetOrAdd(anyGameObject);
bubble.Say("Hello, explorer!");         // Keep this message until replaced or cleared.
bubble.SayFor("Mission complete!", 3); // Hide after three seconds of real time.
bubble.Clear();
```

Set an anchor for a character's head or let the bubble use the target's renderer bounds. Adjust the world offset and scale for the scene. The bubble faces the assigned camera or Main Camera. The component builds the bubble and tail mesh at runtime using uGUI and TextMesh Pro resources. The visual reference is [Spirit Rover's ThoughtBubble](https://github.com/SebLague/Spirit-Rover/blob/master/Assets/Scripts/ThoughtBubble.cs).

## Customize the editor

### Theme

All panels use **GameManager → CodecraftSettings → Default Theme**. If the field is empty, the GameManager creates a shared default. Edit [ThemeSetting.asset](../Assets/CodeCraft/UI/Themes/ThemeSetting.asset) in the Inspector. After changing a theme through code, call `theme.NotifyChanged()`.

| Theme setting | Effect |
| --- | --- |
| Block fields and labels | Generated fields, text and accent colors |
| Corner Radius, Top Brightness, Bottom Brightness | Contours and shading |
| Shadow | Visibility, color, opacity, offset and spread. Positive X is right, positive Y is up. `(4, -6)` moves the shadow down and right. Spread does not change hit areas. |
| Outline | Normal, hover and selection outlines |
| Palette Gap | Space between library templates |
| Connected Stack Gap | Space between connected statements |
| Inline Gap and Header Padding | Horizontal spacing and vertical padding inside a sentence |
| Body Indent and Minimum Body Height | Nested stacks and empty body space |
| States | Disabled, executing and error colors |
| Drag Feedback | Preview color, snap line color and thickness, indicator visibility and socket fill opacity |
| Block Type Colors | Overrides for a specific ID such as `repeat` or `cube_move` |
| Category Colors | Rules for categories such as Events, Motion and Control |
| Default Block Color | Used when no more specific rule applies |
| Set Color To Options | Color names and target colors offered by the `set color to` block |
| Font | TextMesh Pro font for blocks |

Block type rules take priority over categories. The target color palette is separate from the colors of the blocks. Category button shadows and outlines come from the prefab. Selection toggles those effects.

### Prefab and language

Edit the panel layout, fixed controls, icons and overlay dialogs in `Prefabs/CodeCraftPanel.prefab`. To inspect an overlay, enable the desired child under `PanelRoot/Overlay` in Prefab Mode and disable it after editing. Reassign the view reference when you replace an object. Leave the library content empty so the panel can generate the current selection.

The title bar language menu applies to all panels. The initial draw waits for the selected table. Changing language repositions fields and remeasures blocks while keeping player text, links and history intact. See [Localization](Localization.md) for translation keys, placeholders and fonts.
