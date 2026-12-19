using System.Collections;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Queues an absolute X position through IBlockMotion and waits for the target to finish moving.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class SetPositionXBlock : BuiltInBlock
    {
        public override string Id => "cube_set_x";

        public override IEnumerator Execute(Execution context)
            => context.SetPositionX(context.Inputs["X"].Num, context.Options.BlockDuration);
    }
}
