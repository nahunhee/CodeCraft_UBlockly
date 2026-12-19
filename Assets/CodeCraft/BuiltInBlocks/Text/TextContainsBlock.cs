using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Reports whether the evaluated text includes the requested substring.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class TextContainsBlock : BuiltInBlock
    {
        public override string Id => "text_contains";

        protected override BlockValue ReadValue(Execution context)
            => new BlockValue(context.Inputs["TEXT"].ToString().Contains(context.Inputs["PART"].ToString()));
    }
}
