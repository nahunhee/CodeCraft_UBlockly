using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Parses the block's literal field as a Boolean result for the expression evaluator.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class BooleanBlock : BuiltInBlock
    {
        public override string Id => "boolean";

        protected override BlockValue ReadValue(Execution context) => BlockValue.Literal(context.Block.Field("VALUE"), "Boolean");
    }
}
