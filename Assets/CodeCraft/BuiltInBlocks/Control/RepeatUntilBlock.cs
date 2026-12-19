using System.Collections;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Asks RunSession to reevaluate the condition before each iteration and stops when it becomes true.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class RepeatUntilBlock : BuiltInBlock
    {
        public override string Id => "until";

        public override ControlScope BodyScope => ControlScope.Loop;
        public override bool EvaluateInputsFirst => false;

        public override IEnumerator Execute(Execution context)
        {
            while (!context.IsReturning)
            {
                BlockValue condition = null;
                yield return context.Input("TEST", value => condition = value);
                if (condition.Bool) yield break;

                yield return context.Body("DO");
                if (context.ConsumeLoopBreak()) yield break;
                yield return null;
            }
        }
    }
}
