using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Formats the evaluated BlockValue as text for use by the parent block.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class ToTextBlock : BuiltInBlock
    {
        public override string Id => "to_text";

        protected override BlockValue ReadValue(Execution context) => new BlockValue(context.Inputs["VALUE"].ToString());
    }
}
