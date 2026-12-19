using System;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Applies the selected unary math function to the numeric input provided by BuiltInExecution.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class MathFunctionBlock : BuiltInBlock
    {
        public override string Id => "math_unary";

        protected override BlockValue ReadValue(Execution context)
        {
            double number = context.Inputs["VALUE"].Num;
            return BlockValue.Number(context.Block.Field("OP") switch
            {
                "round" => Math.Round(number),
                "floor" => Math.Floor(number),
                "ceil" => Math.Ceiling(number),
                "abs" => Math.Abs(number),
                "sqrt" => Math.Sqrt(number),
                "sin" => Math.Sin(number * Math.PI / 180),
                "cos" => Math.Cos(number * Math.PI / 180),
                _ => Math.Log(number)
            });
        }
    }
}
