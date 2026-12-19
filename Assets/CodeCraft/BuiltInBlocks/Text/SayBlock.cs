using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Passes the evaluated text to the current host for display in its speech bubble.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class SayBlock : BuiltInBlock
    {
        public override string Id => "say";

        protected override void ExecuteAction(Execution context) => context.Say(context.Inputs["TEXT"].ToString());
    }
}
