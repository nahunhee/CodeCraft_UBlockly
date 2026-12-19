# CodeCraft_UBlockly

**A native C# implementation of Blockly-style visual programming for Unity3D**

**[▶ Play the WebGL demo in your browser](https://nahunhee.github.io/CodeCraft_UBlockly/)**

Add visual programming to **2D games, 3D worlds, and VR experiences**. Players snap blocks together, press **Run**, and see their code control objects in the scene.

![CodeCraft_UBlockly in action with draggable blocks, a repeat loop and a programmable cube](Docs/Media/main.gif)

## What can you build?

- **2D games** — Connect movement blocks to a sprite and let players guide it through a maze.
- **3D worlds** — Program a robot to move, turn, and respond to signals from other objects.
- **VR experiences** — Adapt the panel to a world-space Canvas and connect your XR input so players can assemble blocks with controllers.

## Why use CodeCraft_UBlockly?

- **Run directly in Unity.** The block editor uses Unity UI, and the C# interpreter calls your gameplay code in the scene.
- **Connect blocks to GameObjects.** Give each object a panel and coordinate their actions with shared variables and signals.
- **Design lessons in the Inspector.** Start with movement blocks and introduce loops, conditions, and functions as players progress.
- **Create custom blocks.** Preview each block in the Block Catalog and connect it to your own C# gameplay code.
- **See what runs.** Step through a program and inspect block inputs and results in the debug window.
- **Localize with Unity.** English and Korean translations are included. Korean on WebGL requires a [font with Hangul support](Docs/Localization.md#korean-text-in-webgl).

## Create custom blocks

Open **CodeCraft → Block Catalog** in Unity and choose **+ New block**. Define the inputs, preview the block and connect its generated C# handler to a game action. The [Fire example](Assets/CodeCraft/CustomBlocks/README.md) shows how a block can launch a projectile from the current object.

![Block Catalog in the Unity Editor showing the New block button and a preview of the built-in Space key event](Docs/Media/block-catalog.png)

## Try the cube demo

Open [CubeDemo.unity](Assets/CodeCraft/Demos/CubeDemo.unity) in Unity 6000.6.0f1. Press **Play** in Unity, then **Run** in the panel. The cube moves three times and speaks. Press **Space** to fire a sphere.

To build your own browser version, follow the [WebGL build guide](DEVELOPMENT.md#run-in-a-browser).

[Setup and developer guide](DEVELOPMENT.md) · [User guide](Docs/GettingStarted.md) · [Custom blocks](Docs/CustomBlocks.md) · [Architecture](Docs/Architecture.md)

## Credits and usage

CodeCraft_UBlockly builds on ideas from [Google Blockly](https://developers.google.com/blockly), [Blocks Engine 2 on the Unity Asset Store](https://assetstore.unity.com/packages/templates/systems/blocks-engine-2-201602), and [Sebastian Lague’s YouTube channel](https://www.youtube.com/channel/UCmtyQOKKmrMVaKuRXz02jbQ).

**Anyone can use CodeCraft_UBlockly in their own projects**, from classroom coding lessons to games and interactive experiences.
