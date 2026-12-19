using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Removes the item at the one-based position validated by ListBlockOperations.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class DeleteListItemBlock : BuiltInBlock
    {
        public override string Id => "list_delete";

        protected override void ExecuteAction(Execution context)
        {
            var list = context.List();
            list.RemoveAt(ListBlockOperations.Index(context.Inputs["INDEX"], list.Count));
        }
    }
}
