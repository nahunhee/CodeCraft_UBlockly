using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Requests a random integer from the current run using the two input values as inclusive bounds.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class RandomIntegerBlock : BuiltInBlock
    {
        public override string Id => "random";

        protected override BlockValue ReadValue(Execution context)
            => BlockValue.Number(context.NextRandom((int)context.Inputs["A"].Num, checked((int)context.Inputs["B"].Num + 1)));
    }
}
