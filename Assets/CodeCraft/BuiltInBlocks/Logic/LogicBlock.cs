using System;
using System.Collections;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Evaluates AND or OR lazily so RunSession skips the right input when the left already determines the
    /// result.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class LogicBlock : BuiltInBlock
    {
        public override string Id => "logic";

        public override bool EvaluateInputsFirst => false;

        public override IEnumerator Evaluate(Execution context, Action<BlockValue> receive)
        {
            BlockValue left = null;
            yield return context.Input("A", value => left = value);
            string operation = context.Block.Field("OP");
            if ((operation == "and" && !left.Bool) || (operation == "or" && left.Bool))
            {
                receive(left);
                yield break;
            }

            BlockValue right = null;
            yield return context.Input("B", value => right = value);
            receive(new BlockValue(operation == "and" ? left.Bool && right.Bool : left.Bool || right.Bool));
        }
    }
}
