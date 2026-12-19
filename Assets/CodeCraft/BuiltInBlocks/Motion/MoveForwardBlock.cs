using System.Collections;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Requests forward movement through IBlockMotion and yields until the target finishes the action.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class MoveForwardBlock : BuiltInBlock
    {
        public override string Id => "cube_move";

        public override IEnumerator Execute(Execution context)
            => context.MoveForward(context.Inputs["X"].Num, context.Options.BlockDuration);
    }
}
