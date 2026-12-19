# Custom blocks

Open **CodeCraft → Block Catalog** to create a block. The catalog places the definition asset and its C# handler together in this folder. The scene's GameManager chooses which packs to load through **Custom Block Packs**.

## Fire example

Each asset contains the complete JSON definition of one block. You can register either pack independently. Both handlers look for [IBlockFire](Fire/IBlockFire.cs) on the object running the block, including a clone.

| Definition | Handler | Block ID | Target method |
| --- | --- | --- | --- |
| [FireBlock.asset](Fire/FireBlock.asset) | [Fire](Fire/FireBlock.cs) | `custom_fire` | `Fire()` uses the target's default speed. |
| [FireAtSpeedBlock.asset](Fire/FireAtSpeedBlock.asset) | [Fire at speed](Fire/FireAtSpeedBlock.cs) | `custom_fire_at_speed` | `Fire(float speed)` sets the speed for this shot only. |

On [CubeDemoBehaviour](../Demos/CubeDemoBehaviour.cs), **Fire Offset** sets the launch point in local space, **Fire Speed** sets the default speed and **Fire Lifetime** controls when the sphere disappears. The speed input accepts a number or a connected numeric block. Its initial value is 8 units per second.

To reuse the same blocks with a robot, implement `CodeCraft.CustomBlocks.IBlockFire` on its component. See the [robot example](../../../Docs/CustomBlocks.md) and the [authoring guide](../../../Docs/GettingStarted.md#creating-a-custom-block).
