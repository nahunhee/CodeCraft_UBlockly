using System;
using System.Collections;
using CodeCraft.Blocks;

namespace CodeCraft.CustomBlocks
{
    /// <summary>
    /// Reads the speed input from BlockContext and calls the speed overload of IBlockFire on the current
    /// target.
    /// </summary>
    public static class FireAtSpeedBlock
    {
        [BlockAction("custom_fire_at_speed")]
        public static IEnumerator Run(BlockContext ctx)
        {
            double speed = ctx.Inputs["SPEED"].Num;
            if (speed < 0 || speed > float.MaxValue)
                throw new InvalidOperationException("Fire speed must be a non-negative number within the float range.");

            FireBlock.GetLauncher(ctx)?.Fire((float)speed);
            yield break;
        }
    }
}
