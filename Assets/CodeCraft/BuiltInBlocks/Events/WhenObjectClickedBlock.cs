namespace CodeCraft.Blocks
{
    /// <summary>
    /// Marks the entry stack that RunSession dispatches to the actor whose host received the click.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class WhenObjectClickedBlock : BuiltInBlock
    {
        public override string Id => "event_click";

        public override BlockTrigger Trigger => BlockTrigger.ObjectClicked;
    }
}
