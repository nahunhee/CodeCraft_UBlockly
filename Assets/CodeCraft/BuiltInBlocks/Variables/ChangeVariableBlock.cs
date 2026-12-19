using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Adds the numeric input to the shared variable and writes the sum through BuiltInExecution.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class ChangeVariableBlock : BuiltInBlock
    {
        public override string Id => "var_change";

        protected override void ExecuteAction(Execution context)
            => context.SetVariable(BlockValue.Number(context.Variable().Num + context.Inputs["VALUE"].Num));
    }
}
