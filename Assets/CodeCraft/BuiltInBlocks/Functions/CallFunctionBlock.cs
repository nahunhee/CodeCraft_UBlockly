using System.Collections;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Yields the function call to RunSession and discards its result when used as a statement.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class CallFunctionBlock : BuiltInBlock
    {
        public override string Id => "call";

        public override IEnumerator Execute(Execution context) => context.CallFunction(_ => { });
    }
}
