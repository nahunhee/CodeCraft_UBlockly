namespace CodeCraft.Blocks
{
    /// <summary>
    /// Marks a function body for scope validation and publication so callers can execute it on their own
    /// target.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class DefineFunctionBlock : BuiltInBlock
    {
        public override string Id => "function";

        public override ControlScope BodyScope => ControlScope.Function;
    }
}
