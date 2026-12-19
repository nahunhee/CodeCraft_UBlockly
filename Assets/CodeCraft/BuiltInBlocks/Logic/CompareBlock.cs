using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Applies the selected comparison to two evaluated inputs and returns a Boolean BlockValue.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class CompareBlock : BuiltInBlock
    {
        public override string Id => "compare";

        protected override BlockValue ReadValue(Execution context)
        {
            var left = context.Inputs["A"];
            var right = context.Inputs["B"];
            return new BlockValue(context.Block.Field("OP") switch
            {
                "=" => Equals(left.Raw, right.Raw),
                "!=" => !Equals(left.Raw, right.Raw),
                "<" => left.Num < right.Num,
                ">" => left.Num > right.Num,
                "<=" => left.Num <= right.Num,
                _ => left.Num >= right.Num
            });
        }
    }
}
