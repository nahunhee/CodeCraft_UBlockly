using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Invokes the scheduler's stop operation to cancel all flows in the current run.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class StopAllFlowsBlock : BuiltInBlock
    {
        public override string Id => "stop_all";

        protected override void ExecuteAction(Execution context) => context.StopAllFlows();
    }
}
