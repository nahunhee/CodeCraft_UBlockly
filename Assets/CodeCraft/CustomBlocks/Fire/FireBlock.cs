using System.Collections;
using CodeCraft.Blocks;
using UnityEngine;

namespace CodeCraft.CustomBlocks
{
    /// <summary>
    /// Custom statement that looks up IBlockFire on the current target and requests a shot at the target's
    /// default speed.
    /// </summary>
    public static class FireBlock
    {
        [BlockAction("custom_fire")]
        public static IEnumerator Run(BlockContext ctx)
        {
            GetLauncher(ctx)?.Fire();
            yield break;
        }

        internal static IBlockFire GetLauncher(BlockContext ctx)
        {
            // A clone runs this block through its own launcher.
            var target = ctx.Host.Target as GameObject;
            if (target && target.TryGetComponent<IBlockFire>(out var launcher))
                return launcher;

            Debug.LogWarning("[CodeCraft] Fire skipped. The target needs IBlockFire.", target);
            return null;
        }
    }
}
