using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Inserts the evaluated value at the requested one-based position after checking the list can contain
    /// it.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class InsertListItemBlock : BuiltInBlock
    {
        public override string Id => "list_insert";

        protected override void ExecuteAction(Execution context)
        {
            var list = context.List();
            var value = context.Inputs["VALUE"];
            ListBlockOperations.ValidateWrite(list, value, grows: true);
            list.Insert(ListBlockOperations.Index(context.Inputs["INDEX"], list.Count + 1), value);
        }
    }
}
