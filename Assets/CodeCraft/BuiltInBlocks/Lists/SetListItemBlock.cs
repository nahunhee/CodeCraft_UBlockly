using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Replaces a list item after validating its position and checking the new value for circular
    /// references.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class SetListItemBlock : BuiltInBlock
    {
        public override string Id => "list_set";

        protected override void ExecuteAction(Execution context)
        {
            var list = context.List();
            var value = context.Inputs["VALUE"];
            ListBlockOperations.ValidateWrite(list, value, grows: false);
            list[ListBlockOperations.Index(context.Inputs["INDEX"], list.Count)] = value;
        }
    }
}
