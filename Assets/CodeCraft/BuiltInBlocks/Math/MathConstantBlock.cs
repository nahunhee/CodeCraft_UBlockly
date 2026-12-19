using System;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Resolves the selected constant into a finite numeric BlockValue for the expression evaluator.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class MathConstantBlock : BuiltInBlock
    {
        public override string Id => "math_constant";

        protected override BlockValue ReadValue(Execution context) => BlockValue.Number(context.Block.Field("VALUE") switch
        {
            "pi" => Math.PI,
            "e" => Math.E,
            _ => throw new InvalidOperationException("Infinity is not a finite number")
        });
    }
}
