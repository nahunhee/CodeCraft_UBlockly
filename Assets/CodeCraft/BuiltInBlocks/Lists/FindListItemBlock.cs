using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Returns the first matching one-based position to the caller, or zero when the list contains no
    /// match.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class FindListItemBlock : BuiltInBlock
    {
        public override string Id => "list_find";

        protected override BlockValue ReadValue(Execution context)
        {
            var value = context.Inputs["VALUE"];
            return BlockValue.Number(context.List().FindIndex(item => Equals(item.Raw, value.Raw)) + 1);
        }
    }
}
