namespace CodeCraft.Blocks
{
    /// <summary>Marks a top-level stack that RunSession starts when a program begins.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class WhenRunStartsBlock : BuiltInBlock
    {
        public override string Id => "event_start";

        public override BlockTrigger Trigger => BlockTrigger.RunStarted;
    }
}
