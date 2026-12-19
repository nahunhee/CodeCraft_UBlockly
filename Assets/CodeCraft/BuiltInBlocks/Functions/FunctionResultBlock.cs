using System;
using System.Collections;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Calls a function through BuiltInExecution and forwards its return value to the enclosing
    /// expression.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class FunctionResultBlock : BuiltInBlock
    {
        public override string Id => "call_value";

        public override IEnumerator Evaluate(Execution context, Action<BlockValue> receive) => context.CallFunction(receive);
    }
}
