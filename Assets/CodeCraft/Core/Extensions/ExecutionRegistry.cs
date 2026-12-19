using System;
using System.Collections;
using System.Collections.Generic;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Maps custom block IDs to callable handlers. RunSession consults it when executing a custom
    /// statement or expression.
    /// </summary>
    public class ExecutionRegistry
    {
        public readonly Dictionary<string, Action<BlockNode, Dictionary<string, BlockValue>, IBlockHost>> Actions = new Dictionary<string, Action<BlockNode, Dictionary<string, BlockValue>, IBlockHost>>();
        public readonly Dictionary<string, Func<BlockNode, Dictionary<string, BlockValue>, IBlockHost, BlockValue>> Values = new Dictionary<string, Func<BlockNode, Dictionary<string, BlockValue>, IBlockHost, BlockValue>>();
        public readonly Dictionary<string, Func<BlockContext, IEnumerator>> AsyncActions = new Dictionary<string, Func<BlockContext, IEnumerator>>();
        public readonly Dictionary<string, Func<BlockContext, BlockValue>> ContextValues = new Dictionary<string, Func<BlockContext, BlockValue>>();
    }
}
