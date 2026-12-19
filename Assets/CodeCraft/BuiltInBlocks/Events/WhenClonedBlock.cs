namespace CodeCraft.Blocks
{
    /// <summary>Marks a stack that RunSession starts on a newly created clone.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class WhenClonedBlock : BuiltInBlock
    {
        public override string Id => "event_clone";

        public override BlockTrigger Trigger => BlockTrigger.Cloned;
    }
}
