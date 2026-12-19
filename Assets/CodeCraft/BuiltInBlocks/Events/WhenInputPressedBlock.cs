using System;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Filters input events by the configured key or mouse ID before RunSession starts the attached stack.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class WhenInputPressedBlock : BuiltInBlock
    {
        public override string Id => "event_key";

        public override BlockTrigger Trigger => BlockTrigger.InputPressed;

        public override bool Matches(BlockNode block, Predicate<string> matchesInput)
            => matchesInput(block.Field("KEY", "space"));
    }
}
