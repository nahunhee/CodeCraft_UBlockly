using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Ends the current sequence through BuiltInExecution without requesting a global stop.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class StopFlowBlock : BuiltInBlock
    {
        public override string Id => "stop";

        protected override void ExecuteAction(Execution context) => context.EndSequence();
    }
}
