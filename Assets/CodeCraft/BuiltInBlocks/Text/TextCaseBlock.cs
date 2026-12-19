using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Applies the selected case conversion or whitespace trim to the evaluated text input.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class TextCaseBlock : BuiltInBlock
    {
        public override string Id => "text_case";

        protected override BlockValue ReadValue(Execution context)
        {
            string text = context.Inputs["TEXT"].ToString();
            return new BlockValue(context.Block.Field("OP") switch
            {
                "upper" => text.ToUpperInvariant(),
                "lower" => text.ToLowerInvariant(),
                _ => text.Trim()
            });
        }
    }
}
