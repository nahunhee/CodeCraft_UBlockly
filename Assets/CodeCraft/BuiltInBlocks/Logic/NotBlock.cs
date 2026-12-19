using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Inverts the evaluated Boolean input and returns the result to the parent expression.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class NotBlock : BuiltInBlock
    {
        public override string Id => "not";

        protected override BlockValue ReadValue(Execution context) => new BlockValue(!context.Inputs["VALUE"].Bool);
    }
}
