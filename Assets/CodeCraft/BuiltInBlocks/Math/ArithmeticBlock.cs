using System;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Applies the selected binary operation to two numbers and reports division or remainder by zero to
    /// the interpreter.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class ArithmeticBlock : BuiltInBlock
    {
        public override string Id => "arithmetic";

        protected override BlockValue ReadValue(Execution context)
        {
            double left = context.Inputs["A"].Num;
            double right = context.Inputs["B"].Num;
            string operation = context.Block.Field("OP");
            if ((operation == "/" || operation == "%") && right == 0)
                throw new InvalidOperationException("Division by zero");

            return BlockValue.Number(operation switch
            {
                "+" => left + right,
                "-" => left - right,
                "*" => left * right,
                "/" => left / right,
                _ => left % right
            });
        }
    }
}
