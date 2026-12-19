using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Returns the literal text stored in this node to the enclosing expression.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class TextBlock : BuiltInBlock
    {
        public override string Id => "text";

        protected override BlockValue ReadValue(Execution context) => new BlockValue(context.Block.Field("VALUE"));
    }
}
