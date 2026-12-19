# Development tools

Run these C# entry points from the project root with the Unity CLI's `script run` command. The tools live outside `Assets` and stay out of player builds.

| File | Entry point | Purpose |
| --- | --- | --- |
| [SetupNativeBlockLocalization.cs](Authoring/SetupNativeBlockLocalization.cs) | `SetupNativeBlockLocalization.Create` | Prepare the English and Korean locales and the `NativeBlocks` string tables. Edit translations in Unity and run `Check` to find missing entries. |
| [BuildCodecraftPlayer.cs](Build/BuildCodecraftPlayer.cs) | `BuildCodecraftPlayer.Build` | Build the [Web demo](../../DEVELOPMENT.md#run-in-a-browser) in `Builds/Web` with the Web development profile. Use `BuildWindows` for a separate Windows build. |
| [InspectPanel.cs](InspectPanel.cs) | `InspectPanel.Run` | Inspect prefab references, names and missing scripts, then write a hierarchy report. |

Edit the [panel prefab](../../Assets/CodeCraft/Prefabs/CodeCraftPanel.prefab) in the Inspector. Inspection and localization reports go to `Temp/CodeCraftReports`, which Git ignores.
