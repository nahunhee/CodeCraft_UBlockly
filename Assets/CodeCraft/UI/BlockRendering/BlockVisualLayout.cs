using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Measures the block sentence, socket positions and nested bodies for WorkspaceRenderer and the
    /// catalog preview.
    /// </summary>
    public class BlockVisualLayout
    {
        public const float Indent = 22, ConnectionDepth = 5;
        /// <summary>
        /// Describes a measured piece of a block sentence so WorkspaceRenderer can place its label, field
        /// or picker.
        /// </summary>
        public class Item
        {
            public string text, key, check;
            public Rect rect;
            public bool label, connected;
            public bool variable, function, message, keyPicker;
            public string[] options;
        }

        /// <summary>
        /// Records the vertical opening for a statement input so BlockShape can trace the outline around
        /// its nested stack.
        /// </summary>
        public class Body
        {
            public string key;
            public float top, bottom;
        }

        public readonly List<Item> items = new List<Item>();
        public readonly List<Body> bodies = new List<Body>();
        public readonly Dictionary<string, Vector2> slots = new Dictionary<string, Vector2>();
        public readonly Dictionary<string, Vector2> children = new Dictionary<string, Vector2>();
        public float width, height, total;
        public static BlockVisualLayout Measure(
            BlockNode block,
            BlockDefinition definition,
            IEnumerable<InputDefinition> sourceInputs,
            Func<string, BlockVisualLayout> child,
            Func<string, float> textWidth,
            bool palette = false,
            BlockTheme theme = null,
            Func<string, string, string> translate = null
        )
        {
            // Catalog previews can choose a locale without changing the game's selected locale.
            translate ??= BlockLocalization.Get;
            var layout = new BlockVisualLayout();
            var inputs = sourceInputs.ToList();
            var inputMap = inputs.ToDictionary(i => i.name);
            bool value = definition.IsValue;
            var spacing = theme ? theme.spacing : null;
            float gap = spacing?.inlineGap ?? 8, padding = 2 * (spacing?.headerPadding ?? 6), indent = spacing?.bodyIndent ?? Indent;
            float left = value ? 12 : 16, y = definition.hat ? 14 : 0, largest = value ? 40 : 116;
            var used = new HashSet<string>();
            float Row(string sentence, float top, float minimum)
            {
                var row = new List<Item>();
                float x = left, rowHeight = minimum;
                foreach (var piece in Regex.Split(sentence, @"(\{[A-Za-z0-9_]+\})"))
                {
                    if (string.IsNullOrEmpty(piece))
                        continue;
                    if (piece[0] != '{')
                    {
                        string label = piece.Trim();
                        if (label.Length == 0)
                            continue;
                        float w = textWidth(label);
                        row.Add(new Item{label = true, text = label, rect = new Rect(x, 0, w, 24)});
                        x += w + gap;
                        continue;
                    }

                    string key = piece.Substring(1, piece.Length - 2);
                    if (used.Contains(key))
                        continue;
                    inputMap.TryGetValue(key, out var input);
                    var field = definition.fields.FirstOrDefault(f => f.name == key);
                    if (input == null && field == null || key.StartsWith("ARG") && input == null)
                        continue;
                    used.Add(key);
                    string linked = palette ? null : block.Link(key);
                    var nested = linked == null ? null : child(linked);
                    string text = block.Field(key, field?.initial ?? "0");
                    if (block.type == "cube_color" && key == "COLOR")
                    {
                        if (field?.options == null || field.options.Length == 0)
                        {
                            row.Add(new Item{label = true, text = "—", rect = new Rect(x, 0, 24, 24)});
                            x += 24 + gap;
                            continue;
                        }
                        if (!field.options.Contains(text)) text = field.initial;
                    }
                    if (field?.options?.Length > 0)
                        text = translate("option." + text, text);
                    bool variablePicker = key == "VAR";
                    bool functionPicker = key == "NAME" && (block.type == "function" || block.type == "call" || block.type == "call_value");
                    bool messagePicker = key == "MESSAGE" && (block.type == "event_message" || block.type == "broadcast");
                    bool keyPicker = key == "KEY" && block.type == "event_key";
                    if (keyPicker)
                        text = CodecraftInput.Label(text);
                    bool picker = variablePicker || functionPicker || messagePicker || keyPicker;
                    if (functionPicker && block.type == "function")
                        text += " (" + string.Join(", ", block.parameters) + ")";
                    float w2 = nested?.width ?? Mathf.Clamp(textWidth(text) + (field?.options?.Length > 0 || picker ? 34 : 22), picker ? 100 : input?.check == "Boolean" ? 62 : 40, 220);
                    float h = nested?.height ?? 28;
                    row.Add(new Item{key = key, text = text, rect = new Rect(x, 0, w2, h), connected = nested != null, variable = variablePicker, function = functionPicker, message = messagePicker, keyPicker = keyPicker, options = field?.options, check = input?.check ?? (block.type == "boolean" ? "Boolean" : block.type == "number" ? "Number" : "String")});
                    rowHeight = Mathf.Max(rowHeight, h + padding);
                    x += w2 + gap;
                }

                if (row.Count == 0)
                {
                    string label = BlockPresentation.Label(definition);
                    row.Add(new Item{label = true, text = label, rect = new Rect(left, 0, textWidth(label), 24)});
                }

                foreach (var item in row)
                {
                    item.rect = new Rect(item.rect.x, top + (rowHeight - item.rect.height) / 2, item.rect.width, item.rect.height);
                    layout.items.Add(item);
                    if (item.key != null && inputMap.ContainsKey(item.key))
                    {
                        layout.slots[item.key] = item.rect.position;
                        if (item.connected)
                            layout.children[item.key] = item.rect.position;
                    }
                }

                largest = Mathf.Max(largest, x - gap + left);
                return rowHeight;
            }

            if (block.collapsed)
                y += Row(BlockPresentation.Label(definition), y, 38);
            else
            {
                string message = BlockPresentation.Message(block, definition, inputs, translate);
                foreach (var extra in block.extraInputs.Where(i => i.kind == SocketKind.Value))
                    message = message.Replace("{" + extra.name + "}", "");
                y += Row(message, y, value ? 36 : 44);
                if (block.type == "join")
                {
                    var extras = block.extraInputs.Where(i => i.kind == SocketKind.Value).ToArray();
                    if (extras.Length > 0)
                        y += Row(string.Join(" ", extras.Select(i => "{" + i.name + "}")), y, 38);
                }

                var statements = inputs.Where(i => i.kind == SocketKind.Statement).ToArray();
                for (int i = 0; i < statements.Length; i++)
                {
                    var input = statements[i];
                    if (i > 0)
                    {
                        string caption = input.name == "ELSE" ? translate("body.else", "else") : input.name.EndsWith("_DO") ? translate("body.else_if", "else if {CONDITION} then").Replace("{CONDITION}", "{" + input.name.Substring(0, input.name.Length - 3) + "_TEST}") : translate("body.branch", "branch {INDEX}").Replace("{INDEX}", (i + 1).ToString());
                        y += Row(caption, y, 38);
                    }

                    var nested = !palette && block.Link(input.name) != null ? child(block.Link(input.name)) : null;
                    float cavity = palette ? Mathf.Max(24, (spacing?.minimumBodyHeight ?? 34) - 10) : Mathf.Max(spacing?.minimumBodyHeight ?? 34, (nested?.total ?? 0) - ConnectionDepth);
                    layout.bodies.Add(new Body{key = input.name, top = y, bottom = y + cavity});
                    layout.slots[input.name] = new Vector2(indent, y);
                    if (nested != null)
                    {
                        layout.children[input.name] = new Vector2(indent, y);
                        largest = Mathf.Max(largest, indent + nested.width + 12);
                    }

                    y += cavity;
                }

                if (statements.Length > 0)
                    y += 16;
            }

            layout.width = Mathf.Ceil(largest);
            layout.height = Mathf.Ceil(y + (value ? 0 : ConnectionDepth));
            layout.total = layout.height;
            if (!value && !definition.terminal)
            {
                float advance = layout.height - ConnectionDepth + (spacing?.connectedStackGap ?? 0);
                layout.slots["$next"] = new Vector2(0, advance);
                string next = palette ? null : block.Link("$next");
                if (next != null)
                {
                    layout.children["$next"] = new Vector2(0, advance);
                    layout.total = advance + child(next).total;
                }
            }

            return layout;
        }
    }
}
