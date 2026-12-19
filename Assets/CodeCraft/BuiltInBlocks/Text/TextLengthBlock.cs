using System.Globalization;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Counts Unicode text elements so a multi-unit character can contribute one to the reported length.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class TextLengthBlock : BuiltInBlock
    {
        public override string Id => "text_length";

        protected override BlockValue ReadValue(Execution context)
            => BlockValue.Number(new StringInfo(context.Inputs["TEXT"].ToString()).LengthInTextElements);
    }
}
