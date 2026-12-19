using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Writes the evaluated input to the variable selected by the current block.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class SetVariableBlock : BuiltInBlock
    {
        public override string Id => "var_set";

        protected override void ExecuteAction(Execution context) => context.SetVariable(context.Inputs["VALUE"]);
    }
}
