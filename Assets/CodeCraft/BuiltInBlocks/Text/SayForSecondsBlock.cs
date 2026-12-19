using System;
using System.Collections;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Shows text for a timed interval and clears it only if a newer message has not replaced it.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class SayForSecondsBlock : BuiltInBlock
    {
        public override string Id => "say_for";

        public override IEnumerator Execute(Execution context)
        {
            int version = context.Say(context.Inputs["TEXT"].ToString());
            yield return context.Wait(Math.Max(0, context.Inputs["TIME"].Num));
            if (context.SpeechVersion == version)
                context.Host.Say("");
        }
    }
}
