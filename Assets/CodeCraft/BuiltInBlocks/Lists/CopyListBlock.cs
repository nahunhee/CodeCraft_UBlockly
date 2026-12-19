using System.Collections.Generic;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Returns a new list container so the caller can change its membership independently of the source
    /// list.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class CopyListBlock : BuiltInBlock
    {
        public override string Id => "list_copy";

        protected override BlockValue ReadValue(Execution context) => new BlockValue(new List<BlockValue>(context.List()));
    }
}
