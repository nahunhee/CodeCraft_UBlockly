using System;
using System.Collections;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Yields a forward movement on the current actor's motion queue for the duration supplied by the
    /// block.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class GlideForwardBlock : BuiltInBlock
    {
        public override string Id => "cube_glide";

        public override IEnumerator Execute(Execution context)
            => context.MoveForward(context.Inputs["X"].Num, Math.Max(0, context.Inputs["TIME"].Num));
    }
}
