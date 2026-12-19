using System.Collections.Generic;
using System.Linq;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Resolves labels and message templates for block rendering while preserving the socket names used by
    /// the interpreter.
    /// </summary>
    public static class BlockPresentation
    {
        public static string Category(string category) => BlockLocalization.Get("category." + category, category);
        public static string Chrome(string text) => BlockLocalization.Chrome(text);
        public static string Label(BlockDefinition definition) => BlockLocalization.Get("label." + definition.type, definition.label);

        public static string Message(BlockNode block, BlockDefinition definition, IEnumerable<InputDefinition> inputs,
            System.Func<string, string, string> translate = null)
        {
            translate ??= BlockLocalization.Get;
            string fallback = string.IsNullOrWhiteSpace(definition.message)
                ? translate("label." + definition.type, definition.label)
                : definition.message;
            string message = translate("block." + block.type, fallback);
            var keys = definition.fields.Select(f => f.name).Concat(inputs.Where(i => i.kind == SocketKind.Value).Select(i => i.name)).Distinct();
            foreach (var key in keys)
                if (!message.Contains("{" + key + "}") && !key.StartsWith("EXTRA_"))
                    message += " {" + key + "}";
            return message;
        }
    }
}
