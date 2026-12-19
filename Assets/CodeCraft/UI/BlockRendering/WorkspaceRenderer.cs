using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Measures the document and updates the block views owned by one editor. The library and drag
    /// controller reuse its template rendering.
    /// </summary>
    internal sealed class WorkspaceRenderer
    {
        readonly CodecraftBlockEditor editor;
        readonly BlockWidgetFactory widgets;
        readonly WorkspaceDialogs dialogs;
        WorkspaceSession Session => editor.Session;
        BlockTheme CurrentTheme => editor.CurrentTheme;

        public WorkspaceRenderer(CodecraftBlockEditor editor, BlockWidgetFactory widgets, WorkspaceDialogs dialogs)
        {
            this.editor = editor;
            this.widgets = widgets;
            this.dialogs = dialogs;
        }

        readonly HashSet<string> visitedViews = new HashSet<string>();
        public readonly Dictionary<string, BlockViewState> Views = new Dictionary<string, BlockViewState>();
        readonly Dictionary<string, BlockVisualLayout> visualLayouts = new Dictionary<string, BlockVisualLayout>();
        readonly Dictionary<string, Dictionary<string, string>> fieldPreviews = new Dictionary<string, Dictionary<string, string>>();
        TMP_Text measurementText;
        /// <summary>
        /// Caches a rendered block's shape, transform, socket positions and signature so WorkspaceRenderer
        /// can reuse unchanged views.
        /// </summary>
        internal sealed class BlockViewState
        {
            public RectTransform rect;
            public BlockShape shape;
            public float width, height, total;
            public string signature;
            public readonly Dictionary<string, Vector2> slots = new Dictionary<string, Vector2>();
        }

        public float MeasureText(string text)
        {
            if (!measurementText)
            {
                measurementText = editor.PanelView.overlay.Find("TextMeasurement")?.GetComponent<TMP_Text>();
                if (!measurementText)
                    measurementText = widgets.CreateLabel("TextMeasurement", editor.PanelView.overlay, "", -10000, -10000, 1000, 40, 16);
                measurementText.fontStyle = FontStyles.Bold;
                measurementText.gameObject.SetActive(false);
            }

            return Mathf.Ceil(measurementText.GetPreferredValues(text ?? "", 10000, 1000).x) + 2;
        }

        public BlockVisualLayout MeasureVisual(string id, int depth = 0)
        {
            if (visualLayouts.TryGetValue(id, out var existing))
                return existing;
            if (depth > 512)
                throw new InvalidOperationException("Layout depth limit reached");
            var b = Session.Document.Get(id);
            if (fieldPreviews.TryGetValue(id, out var pending))
            {
                var preview = new BlockNode{id = b.id, type = b.type, collapsed = b.collapsed, links = b.links, extraInputs = b.extraInputs, parameters = b.parameters, fields = new Dictionary<string, string>(b.fields)};
                foreach (var change in pending)
                    preview.fields[change.Key] = change.Value;
                b = preview;
            }

            var layout = BlockVisualLayout.Measure(b, Session.Catalog[b.type], Session.Document.Inputs(b, Session.Catalog), child => MeasureVisual(child, depth + 1), MeasureText, theme: CurrentTheme);
            visualLayouts[id] = layout;
            return layout;
        }

        public void Rebuild()
        {
            editor.PruneThemeBindings();
            visualLayouts.Clear();
            visitedViews.Clear();
            foreach (var b in Session.Document.Roots)
                Layout(b.id, b.x, b.y);
            foreach (var id in Views.Keys.Where(id => !visitedViews.Contains(id)).ToArray())
            {
                Views[id].rect.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(Views[id].rect.gameObject);
                Views.Remove(id);
            }

            if (editor.PanelView.connectionPreview)
                editor.PanelView.connectionPreview.transform.SetAsLastSibling();
        }

        void Layout(string id, float x, float y)
        {
            var b = Session.Document.Get(id);
            var d = Session.Catalog[b.type];
            var size = MeasureVisual(id);
            visitedViews.Add(id);
            string signature = Newtonsoft.Json.JsonConvert.SerializeObject(new
            {
                b.type, b.fields, b.links, b.collapsed, b.disabled, b.extraInputs, b.parameters, size.width, size.height,
                locale = BlockLocalization.Revision,
                functions = b.IsCall ? dialogs.FunctionDefinitions().Select(node => new { node.id, name = node.Field("NAME"), node.parameters, node.parameterIds }).ToArray() : null,
                signals = b.type == "broadcast" || b.type == "event_message" ? dialogs.SignalNames().ToArray() : null,
                variables = b.fields.ContainsKey("VAR") ? dialogs.VariableNames(b).ToArray() : null
            });
            if (Views.TryGetValue(id, out var previous))
            {
                if (previous.signature == signature)
                {
                    previous.rect.anchoredPosition = new Vector2(x, -y);
                    previous.rect.SetAsLastSibling();
                    foreach (var item in size.children)
                        Layout(b.Link(item.Key), x + item.Value.x, y + item.Value.y);
                    return;
                }

                previous.rect.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(previous.rect.gameObject);
            }

            var rect = widgets.CreateRect(d.type + "_" + id.Substring(0, Math.Min(id.Length, 8)), editor.Content, x, y, size.width, size.height);
            var view = new BlockViewState{rect = rect, width = size.width, height = size.height, total = size.total, signature = signature};
            Views[id] = view;
            var surface = DrawShape(rect, d, size, editor.BlockColor(d, b.disabled));
            surface.selected = id == editor.Selected;
            view.shape = surface;
            foreach (var slot in size.slots)
                view.slots[slot.Key] = slot.Value;
            var pointer = rect.gameObject.AddComponent<BlockDragHandler>();
            pointer.owner = editor;
            pointer.id = id;
            pointer.type = b.type;
            DrawInlineParts(rect, b, d, size, false);
            foreach (var item in size.children)
                Layout(b.Link(item.Key), x + item.Value.x, y + item.Value.y);
        }

        internal static string InlinePartName(BlockVisualLayout.Item item, int index)
        {
            if (item.label)
                return "Label_" + index.ToString("D2");
            return (item.variable ? "Variable_" : item.function ? "Function_" : item.message ? "Message_" : item.keyPicker ? "Key_" : item.options != null && item.options.Length > 0 ? "Dropdown_" : "Input_") + item.key;
        }

        void DrawInlineParts(RectTransform parent, BlockNode block, BlockDefinition definition, BlockVisualLayout layout, bool template)
        {
            int partIndex = 0;
            foreach (var item in layout.items)
            {
                int part = partIndex++;
                var r = item.rect;
                if (item.label)
                {
                    var text = widgets.CreateLabel("Sentence", parent, item.text, r.x, r.y, r.width, r.height, 16, localize: false);
                    text.fontStyle = FontStyles.Bold;
                    text.overflowMode = TextOverflowModes.Overflow;
                    text.name = InlinePartName(item, part);
                    continue;
                }

                if (item.connected)
                    continue;
                string key = item.key;
                if (template)
                {
                    var image = widgets.CreatePanel("Default_" + key, parent, r.x, r.y, r.width, r.height, CurrentTheme.paletteInput, role: ThemeColorRole.PaletteInput);
                    widgets.ApplyInputSkin(image);
                    widgets.CreateLabel("ValueLabel", image.transform, item.text, 8, 0, r.width - 16, r.height, 15, CurrentTheme.inputText, false, ThemeColorRole.InputText).alignment = TextAlignmentOptions.Center;
                }
                else
                {
                    if (item.function)
                        dialogs.DrawFunctionField(parent, block, item, part);
                    else if (item.message)
                        dialogs.DrawMessageField(parent, block, item, part);
                    else if (item.keyPicker)
                        dialogs.DrawKeyField(parent, block, item, part);
                    else if (item.variable)
                        dialogs.DrawVariableField(parent, block, item, part);
                    else if (item.options != null && item.options.Length > 0)
                        widgets.CreateDropdown(parent, item.options, Mathf.Max(0, Array.IndexOf(item.options, block.Field(key))), r.x, r.y, r.width, i => Session.SetField(block.id, key, item.options[i])).name = InlinePartName(item, part);
                    else
                    {
                        var input = widgets.CreateInputField(parent, block.Field(key), r.x, r.y, r.width, v => Session.SetField(block.id, key, v));
                        input.name = InlinePartName(item, part);
                        if (item.check == "Number")
                            input.textComponent.alignment = TextAlignmentOptions.Center;
                        input.onValueChanged.AddListener(value => PreviewField(block.id, key, value));
                        input.onEndEdit.AddListener(_ =>
                        {
                            if (fieldPreviews.TryGetValue(block.id, out var values))
                            {
                                values.Remove(key);
                                if (values.Count == 0)
                                    fieldPreviews.Remove(block.id);
                            }

                            editor.RequestRedraw();
                        });
                    }
                }
            }
        }

        void PreviewField(string id, string field, string value)
        {
            if (!fieldPreviews.TryGetValue(id, out var values))
            {
                values = new Dictionary<string, string>();
                fieldPreviews[id] = values;
            }

            values[field] = value;
            visualLayouts.Clear();
            foreach (var root in Session.Document.Roots)
                PositionPreview(root.id, root.x, root.y);
        }

        void PositionPreview(string id, float x, float y)
        {
            if (!Views.TryGetValue(id, out var view))
                return;
            var layout = MeasureVisual(id);
            var block = Session.Document.Get(id);
            view.rect.anchoredPosition = new Vector2(x, -y);
            view.rect.sizeDelta = new Vector2(layout.width, layout.height);
            view.width = layout.width;
            view.height = layout.height;
            view.total = layout.total;
            view.shape.SetGeometry(layout.width, layout.height, layout.bodies);
            view.slots.Clear();
            foreach (var slot in layout.slots)
                view.slots[slot.Key] = slot.Value;
            for (int i = 0; i < layout.items.Count; i++)
            {
                var item = layout.items[i];
                if (item.connected)
                    continue;
                var element = view.rect.Find(InlinePartName(item, i)) as RectTransform;
                if (!element)
                    continue;
                element.anchoredPosition = new Vector2(item.rect.x, -item.rect.y);
                element.sizeDelta = item.rect.size;
                var input = element.GetComponent<TMP_InputField>();
                if (input)
                {
                    input.textComponent.rectTransform.sizeDelta = new Vector2(item.rect.width - 16, 29);
                }

                var dropdown = element.GetComponent<TMP_Dropdown>();
                if (dropdown)
                {
                    dropdown.captionText.rectTransform.sizeDelta = new Vector2(item.rect.width - 28, 29);
                    var arrow = element.Find("Arrow") as RectTransform;
                    if (arrow)
                        arrow.anchoredPosition = new Vector2(item.rect.width - 20, 0);
                }
            }

            foreach (var child in layout.children)
                PositionPreview(block.Link(child.Key), x + child.Value.x, y + child.Value.y);
        }

        public void HighlightSelection(string id)
        {
            foreach (var pair in Views)
            {
                pair.Value.shape.selected = pair.Key == id;
                pair.Value.shape.SetVerticesDirty();
            }
        }

        public BlockShape DrawShape(RectTransform rect, BlockDefinition definition, BlockVisualLayout layout, Color color)
        {
            var shape = rect.gameObject.AddComponent<BlockShape>();
            editor.StyleShape(shape);
            shape.color = color;
            shape.reporter = definition.IsValue;
            shape.boolean = definition.output == "Boolean";
            shape.hat = definition.hat;
            shape.terminal = definition.terminal;
            shape.SetGeometry(layout.width, layout.height, layout.bodies);
            return shape;
        }

        public float DrawTemplate(BlockNode node, RectTransform parent, Vector2 position, bool dragging)
        {
            var definition = Session.Catalog[node.type];
            var layout = BlockVisualLayout.Measure(node, definition, Session.Document.Inputs(node, Session.Catalog),
                _ => null, MeasureText, true, CurrentTheme);
            var name = dragging ? "NewBlockGhost" : definition.type + "_Template";
            var rect = widgets.CreateRect(name, parent, position.x, position.y, layout.width, layout.height);
            var shape = DrawShape(rect, definition, layout, editor.BlockColor(definition));
            shape.selected = dragging;
            if (!dragging)
            {
                var pointer = rect.gameObject.AddComponent<BlockDragHandler>();
                pointer.owner = editor;
                pointer.template = true;
                pointer.type = definition.type;
            }
            DrawInlineParts(rect, node, definition, layout, true);
            return layout.height;
        }

        public void RefreshAppearance(bool colorsChanged)
        {
            foreach (var pair in Views)
            {
                var node = Session.Document.Find(pair.Key);
                if (node == null)
                    continue;
                if (colorsChanged && node.type == "cube_color")
                {
                    pair.Value.signature = null;
                    editor.RequestRedraw();
                }
                editor.StyleShape(pair.Value.shape);
                pair.Value.shape.color = editor.BlockColor(Session.Catalog[node.type], node.disabled);
            }

            visualLayouts.Clear();
            foreach (var root in Session.Document.Roots)
                PositionPreview(root.id, root.x, root.y);
        }
    }
}
