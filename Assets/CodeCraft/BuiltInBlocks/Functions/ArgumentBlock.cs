using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Reads a named parameter from the current function scope for use in an expression.</summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class ArgumentBlock : BuiltInBlock
    {
        public override string Id => "argument";

        public override ControlScope RequiredScope => ControlScope.Function;

        protected override BlockValue ReadValue(Execution context) => context.Argument(context.Block.Field("NAME"));
    }
}
