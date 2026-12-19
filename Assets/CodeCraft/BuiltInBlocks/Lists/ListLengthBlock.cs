using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Returns the selected list's item count as a numeric BlockValue.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class ListLengthBlock : BuiltInBlock
    {
        public override string Id => "list_length";

        protected override BlockValue ReadValue(Execution context) => BlockValue.Number(context.List().Count);
    }
}
