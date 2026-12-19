using System;
using System.Collections.Generic;

namespace CodeCraft.Blocks
{
    /// <summary>Shares index validation and circular reference checks across built-in list handlers.</summary>
    internal static class ListBlockOperations
    {
        public static int Index(BlockValue value, int count)
        {
            double number = value.Num;
            if (number != Math.Floor(number) || number < 1 || number > count)
                throw new InvalidOperationException("List index outside 1.." + count);
            return (int)number - 1;
        }

        public static void ValidateWrite(List<BlockValue> target, BlockValue value, bool grows)
        {
            if (grows && target.Count >= 10000)
                throw new InvalidOperationException("List capacity exceeded (10000)");

            var pending = new Stack<BlockValue>();
            var seen = new HashSet<List<BlockValue>>();
            pending.Push(value);
            while (pending.Count > 0)
            {
                var item = pending.Pop();
                if (!(item.Raw is List<BlockValue> list))
                    continue;
                if (ReferenceEquals(list, target))
                    throw new InvalidOperationException("A list cannot contain itself");
                if (seen.Add(list))
                    foreach (var child in list)
                        pending.Push(child);
            }
        }
    }
}
