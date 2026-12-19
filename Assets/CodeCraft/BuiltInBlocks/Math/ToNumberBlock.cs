using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Converts the evaluated input to a number using the same literal parser as numeric fields.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class ToNumberBlock : BuiltInBlock
    {
        public override string Id => "to_number";

        protected override BlockValue ReadValue(Execution context) => BlockValue.Literal(context.Inputs["VALUE"].ToString(), "Number");
    }
}
