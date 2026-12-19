using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Sets the current function's result and signals the interpreter to unwind the function body.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class ReturnBlock : BuiltInBlock
    {
        public override string Id => "return";

        public override ControlScope RequiredScope => ControlScope.Function;

        protected override void ExecuteAction(Execution context) => context.Return(context.Inputs["VALUE"]);
    }
}
