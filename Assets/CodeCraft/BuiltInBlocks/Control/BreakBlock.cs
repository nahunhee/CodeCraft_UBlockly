using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Signals the enclosing loop through BuiltInExecution to exit after the current statement.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class BreakBlock : BuiltInBlock
    {
        public override string Id => "break";

        public override ControlScope RequiredScope => ControlScope.Loop;

        protected override void ExecuteAction(Execution context) => context.BreakLoop();
    }
}
