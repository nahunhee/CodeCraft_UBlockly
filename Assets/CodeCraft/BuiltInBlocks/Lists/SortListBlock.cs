using System.Linq;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Sorts the selected list in place, comparing numeric lists by value and other lists by ordinal text.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class SortListBlock : BuiltInBlock
    {
        public override string Id => "list_sort";

        protected override void ExecuteAction(Execution context)
        {
            var list = context.List();
            bool numeric = list.All(item => item.Raw is double);
            int direction = context.Block.Field("ORDER") == "descending" ? -1 : 1;
            list.Sort((left, right) => direction * (numeric ? left.Num.CompareTo(right.Num) : string.CompareOrdinal(left.ToString(), right.ToString())));
        }
    }
}
