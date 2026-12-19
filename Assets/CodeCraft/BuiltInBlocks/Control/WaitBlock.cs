using System;
using System.Collections;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Yields a delay on the interpreter clock so other flows can continue during the wait.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class WaitBlock : BuiltInBlock
    {
        public override string Id => "wait";

        public override IEnumerator Execute(Execution context)
            => context.Wait(Math.Max(0, context.Inputs["TIME"].Num));
    }
}
