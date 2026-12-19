# Implementing GameObject actions

Each panel points to one original **Target Object**. The [cube demo](../Assets/CodeCraft/Demos/CubeDemoBehaviour.cs) combines three independent responsibilities in one component.

- Extend [CodecraftObjectBehaviour](../Assets/CodeCraft/Objects/CodecraftObjectBehaviour.cs) to report clicks through `NotifyClicked()`, customize `ResetState()` or override `CreateClone()`. The default cloning behavior keeps the parent and copies renderer overrides.
- Implement [IBlockMotion](../Assets/CodeCraft/Objects/IBlockMotion.cs) to support motion. Move and glide call `MoveForward`, Y rotation calls `RotateY`, and the X position command uses `SetPositionX`. A separate MonoBehaviour can implement the interface.
- Implement [IBlockFire](../Assets/CodeCraft/CustomBlocks/Fire/IBlockFire.cs) to support the two custom firing blocks. [Fire](../Assets/CodeCraft/CustomBlocks/Fire/FireBlock.cs) calls `Fire()` and [Fire at speed](../Assets/CodeCraft/CustomBlocks/Fire/FireAtSpeedBlock.cs) calls `Fire(float speed)`.

`CodecraftObjectInterface.Host` supplies the original binding. Clone events use a separate binding for each clone. `RunSession` reads `Motion` from the active host. If the object has no active motion implementation, the host logs a message and execution continues past that command.

## Use the Fire blocks on a robot

In CubeDemo, click **Run** and press **Space**. The cube spawns a small sphere at a local offset and launches it along `transform.forward` at 8 units per second. Gravity is disabled and the sphere disappears after two seconds.

To reuse those blocks on a robot, attach this component and assign a Rigidbody prefab and a muzzle transform. The robot controls the projectile, speed and lifetime.

```csharp
using CodeCraft.CustomBlocks;
using UnityEngine;

public class RobotLauncher : MonoBehaviour, IBlockFire
{
    public Rigidbody projectile;
    public Transform muzzle;

    public void Fire() => Fire(12f);

    public void Fire(float speed)
    {
        var shot = Instantiate(projectile, muzzle.position, muzzle.rotation);
        shot.linearVelocity = muzzle.forward * speed;
        Destroy(shot.gameObject, 3f);
    }
}
```

## Find the active target

A handler receives a `BlockContext`. Import `CodeCraft.Blocks.UI` to use the `TargetObject()` extension. It resolves the object running this stack, which can be a clone.

```csharp
var target = ctx.TargetObject();
if (target && target.TryGetComponent<IBlockFire>(out var launcher))
    launcher.Fire();
```

Use a concrete component when only one type of object needs an action. A shared interface is useful when several objects, such as the cube and robot, implement the same command differently. Put the block's input handling in its handler and the game behavior on the target.

## Color and speech

The color block looks up a key in the theme and applies it to a renderer on the target or its children. The renderer keeps the original material and color overrides for reset.

Call `ctx.Host.Say("Hello")` to speak. The host adds a world-space `CodecraftSpeechBubble` if needed. Each message has a revision so stopping an earlier run preserves a newer message from another panel or script.

## Timing and cancellation

A built-in movement receives `CodecraftActionContext` from `CodeCraft.Blocks`. Custom actions can pass `BlockContext` directly to the target. The configured duration is available as `context.Duration` or `ctx.Options.BlockDuration` respectively.

Both contexts expose the interpreter clock through `Time` and `Wait(seconds)`. Yield the target's enumerator to make the next block wait. Use `finally` to release resources when a run is cancelled.

Stopping a program cannot undo a force already applied to a Rigidbody. Projectiles follow the Unity physics clock and can keep moving when the panel pauses. Manage their lifetime in the target component if they should stop with the program.

See [Creating a custom block](GettingStarted.md#creating-a-custom-block) for pack registration and input definitions.
