using System.Collections;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Evaluates conditions in order and asks the interpreter to run only the first matching body or the
    /// fallback branch.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class IfBlock : BuiltInBlock
    {
        public override string Id => "if";

        public override bool EvaluateInputsFirst => false;

        public override IEnumerator Execute(Execution context)
        {
            foreach (var input in context.ValueInputs)
            {
                BlockValue condition = null;
                yield return context.Input(input.name, value => condition = value);
                if (!condition.Bool) continue;

                string branch = input.name == "TEST" ? "DO" : input.name.Substring(0, input.name.Length - 5) + "_DO";
                yield return context.Body(branch);
                yield break;
            }
            yield return context.Body("ELSE");
        }
    }
}
