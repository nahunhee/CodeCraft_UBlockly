using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Returns the current RunSession clock to the expression that requested elapsed time.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class ElapsedTimeBlock : BuiltInBlock
    {
        public override string Id => "elapsed";

        protected override BlockValue ReadValue(Execution context) => BlockValue.Number(context.Time);
    }
}
