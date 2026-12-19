using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Sends an empty message through BuiltInExecution to clear the current target's speech.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class ClearSpeechBlock : BuiltInBlock
    {
        public override string Id => "say_clear";

        protected override void ExecuteAction(Execution context) => context.Say("");
    }
}
