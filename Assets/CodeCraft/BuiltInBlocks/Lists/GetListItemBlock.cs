using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Looks up a value in the selected list using the one-based index checked by ListBlockOperations.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class GetListItemBlock : BuiltInBlock
    {
        public override string Id => "list_get";

        protected override BlockValue ReadValue(Execution context)
        {
            var list = context.List();
            return list[ListBlockOperations.Index(context.Inputs["INDEX"], list.Count)];
        }
    }
}
