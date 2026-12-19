using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Returns the current shared variable value to the expression evaluator.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class GetVariableBlock : BuiltInBlock
    {
        public override string Id => "var_get";

        protected override BlockValue ReadValue(Execution context) => context.Variable();
    }
}
