using System.Collections;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Reevaluates its condition before each pass and yields the loop body while the result is true.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class WhileBlock : BuiltInBlock
    {
        public override string Id => "while";

        public override ControlScope BodyScope => ControlScope.Loop;
        public override bool EvaluateInputsFirst => false;

        public override IEnumerator Execute(Execution context)
        {
            while (!context.IsReturning)
            {
                BlockValue condition = null;
                yield return context.Input("TEST", value => condition = value);
                if (!condition.Bool) yield break;

                yield return context.Body("DO");
                if (context.ConsumeLoopBreak()) yield break;
                yield return null;
            }
        }
    }
}
