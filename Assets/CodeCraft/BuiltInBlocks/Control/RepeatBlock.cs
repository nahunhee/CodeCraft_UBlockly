using System;
using System.Collections;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Executes the loop body for the requested count, honoring loop control and function returns from
    /// nested statements.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class RepeatBlock : BuiltInBlock
    {
        public override string Id => "repeat";

        public override ControlScope BodyScope => ControlScope.Loop;

        public override IEnumerator Execute(Execution context)
        {
            double count = context.Inputs["COUNT"].Num;
            if (count < 0 || count > 100000000 || Math.Floor(count) != count)
                throw new InvalidOperationException("Invalid repeat count");

            for (int i = 0; i < count && !context.IsReturning; i++)
            {
                yield return context.Body("DO");
                if (context.ConsumeLoopBreak()) yield break;
                yield return null;
            }
        }
    }
}
