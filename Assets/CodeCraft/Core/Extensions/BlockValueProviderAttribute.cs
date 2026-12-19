using System;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Marks a static value handler for discovery by BlockRegistryGenerator when registering custom
    /// expression blocks.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public class BlockValueProviderAttribute : Attribute
    {
        public string Type { get; }

        public BlockValueProviderAttribute(string type)
        {
            Type = type;
        }
    }
}
