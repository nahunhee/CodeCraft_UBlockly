using System;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Returns a new list containing the inclusive range between two validated one-based positions.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class ListRangeBlock : BuiltInBlock
    {
        public override string Id => "list_slice";

        protected override BlockValue ReadValue(Execution context)
        {
            var list = context.List();
            int from = ListBlockOperations.Index(context.Inputs["FROM"], list.Count);
            int to = ListBlockOperations.Index(context.Inputs["TO"], list.Count);
            if (from > to)
                throw new InvalidOperationException("Reversed list range");

            return new BlockValue(list.GetRange(from, to - from + 1));
        }
    }
}
