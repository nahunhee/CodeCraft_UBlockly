using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Reports whether the list selected by BuiltInExecution contains no items.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class ListIsEmptyBlock : BuiltInBlock
    {
        public override string Id => "list_empty";

        protected override BlockValue ReadValue(Execution context) => new BlockValue(context.List().Count == 0);
    }
}
