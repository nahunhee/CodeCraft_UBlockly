using System.Collections;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Yields the target's IBlockMotion rotation around the Y axis for the configured block duration.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class RotateYBlock : BuiltInBlock
    {
        public override string Id => "cube_rotate";

        public override IEnumerator Execute(Execution context)
            => context.RotateY(context.Inputs["ANGLE"].Num, context.Options.BlockDuration);
    }
}
