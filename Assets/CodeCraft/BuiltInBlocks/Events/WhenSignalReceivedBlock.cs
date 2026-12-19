using System;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Matches the selected signal name when RunSession dispatches a broadcast to listening stacks.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class WhenSignalReceivedBlock : BuiltInBlock
    {
        public override string Id => "event_message";

        public override BlockTrigger Trigger => BlockTrigger.SignalReceived;

        public override bool Matches(BlockNode block, Predicate<string> matchesInput)
            => matchesInput(block.Field("MESSAGE", "hello")?.Trim());
    }
}
