using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Asks RunSession to clone the current target and dispatch clone events to the new actor.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class CreateCloneBlock : BuiltInBlock
    {
        public override string Id => "clone";

        protected override void ExecuteAction(Execution context) => context.CreateClone();
    }
}
