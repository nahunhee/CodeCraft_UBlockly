using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Sends the selected signal through GameScope and lets the sender continue without waiting for
    /// receivers.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class BroadcastBlock : BuiltInBlock
    {
        public override string Id => "broadcast";

        protected override void ExecuteAction(Execution context)
            => context.Broadcast(context.Block.Field("MESSAGE", "hello"));
    }
}
