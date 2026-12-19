using System;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Marks a static coroutine as a custom statement handler. BlockRegistryGenerator binds the declared
    /// ID to that method.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public class BlockActionAttribute : Attribute
    {
        public string Type { get; }

        public BlockActionAttribute(string type)
        {
            Type = type;
        }
    }
}
