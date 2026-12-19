using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Passes the selected palette key to IBlockHost so the target binding can apply its color.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class SetColorBlock : BuiltInBlock
    {
        public override string Id => "cube_color";

        protected override void ExecuteAction(Execution context)
            => context.Host.SetColor(context.Block.Field("COLOR"));
    }
}
