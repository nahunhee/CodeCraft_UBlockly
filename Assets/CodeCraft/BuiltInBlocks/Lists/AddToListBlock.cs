using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Appends the evaluated value to the shared list after checking that it cannot create a circular
    /// reference.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class AddToListBlock : BuiltInBlock
    {
        public override string Id => "list_add";

        protected override void ExecuteAction(Execution context)
        {
            var list = context.List();
            var value = context.Inputs["VALUE"];
            ListBlockOperations.ValidateWrite(list, value, grows: true);
            list.Add(value);
        }
    }
}
