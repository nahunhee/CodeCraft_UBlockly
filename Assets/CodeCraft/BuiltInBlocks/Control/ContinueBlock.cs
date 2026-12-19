using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Tells the enclosing loop to skip the remaining statements and start its next iteration.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class ContinueBlock : BuiltInBlock
    {
        public override string Id => "continue";

        public override ControlScope RequiredScope => ControlScope.Loop;

        protected override void ExecuteAction(Execution context) => context.ContinueLoop();
    }
}
