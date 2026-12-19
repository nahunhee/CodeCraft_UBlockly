using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Converts the numeric literal stored in the block's field into a BlockValue.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class NumberBlock : BuiltInBlock
    {
        public override string Id => "number";

        protected override BlockValue ReadValue(Execution context) => BlockValue.Literal(context.Block.Field("VALUE"), "Number");
    }
}
