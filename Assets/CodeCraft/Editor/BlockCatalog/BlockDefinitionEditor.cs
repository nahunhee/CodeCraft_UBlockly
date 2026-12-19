using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace CodeCraft.Blocks.Editor
{
    /// <summary>
    /// Builds controls for a detached draft and reports edits to BlockCatalogWindow. Only saving writes
    /// the pack.
    /// </summary>
    internal sealed class BlockDefinitionEditor
    {
        readonly ScrollView form;
        readonly Action changed;
        readonly Action rebuild;
        readonly bool readOnly;
        readonly BlockDefinition d;
        static readonly string[] Types = { "Number", "String", "Boolean", "Any", "List" };

        public BlockDefinitionEditor(ScrollView form, BlockDefinition definition, bool readOnly, Action changed, Action rebuild)
        {
            this.form = form;
            this.readOnly = readOnly;
            d = definition;
            this.changed = changed;
            this.rebuild = rebuild;
        }

        public void Build(bool creating, List<string> categories, bool autoId)
        {
            form.Clear();
            form.EnableInClassList("locked", readOnly);
            var first = Row();
            var name = Text(first, "Label", d.label, v => d.label = v, "label");
            var id = Text(first, "Block ID", d.type, v => d.type = v, "type");
            id.isReadOnly = !creating;
            id.tooltip = "Stable ID used by saved programs and C# handlers.";
            if (creating)
            {
                bool linked = autoId;
                id.RegisterValueChangedCallback(_ => linked = false);
                name.RegisterValueChangedCallback(evt =>
                {
                    if (!linked) return;
                    d.type = BlockCreator.SuggestId(evt.newValue);
                    id.SetValueWithoutNotify(d.type);
                    changed();
                });
            }

            var second = Row();
            Choice(second, "Category", d.category, categories, v => d.category = v, "category");
            var kind = Choice(second, "Block type", d.IsValue ? d.output : "Action",
                new[] { "Action", "Number", "String", "Boolean" }, v =>
                {
                    d.output = v == "Action" ? null : v;
                    if (d.IsValue) d.hat = d.terminal = false;
                    rebuild();
                }, "kind");
            kind.SetEnabled(creating);
            kind.tooltip = "The action or value handler is fixed when the block is created.";
            var message = Text(Row(), "Message", d.message, v => d.message = string.IsNullOrEmpty(v) ? null : v, "message");
            message.tooltip = "Use {NAME} to place a field or input. If empty, the label and fields are used.";
            message.textEdition.placeholder = readOnly ? "Automatic" : "Optional, e.g. Fire at speed {SPEED}";
            var flags = Row();
            Flag(flags, "Hat", d.hat, v => d.hat = v, !d.IsValue);
            Flag(flags, "Terminal", d.terminal, v => d.terminal = v, !d.IsValue);
            Flag(flags, "Hidden from library", d.hiddenFromLibrary, v => d.hiddenFromLibrary = v);

            if (creating)
            {
                var details = new Label { name = "generated-path" };
                details.AddToClassList("hint");
                form.Add(details);
            }

            Section("Inputs", "+ Add input", () =>
            {
                string key = Unique("VALUE");
                d.inputs.Add(new InputDefinition(key, "value", "Number"));
                d.fields.Add(new FieldDefinition(key, "0"));
            });
            if (d.inputs.Count == 0) Hint("No input sockets");
            foreach (var input in d.inputs) Input(input);

            Section("Fields", "+ Add field", () => d.fields.Add(new FieldDefinition(Unique("FIELD"), "")));
            var standalone = d.fields.Where(f => !d.inputs.Any(i => i.name == f.name)).ToList();
            if (standalone.Count == 0) Hint("Add a standalone field for text or a dropdown.");
            foreach (var field in standalone) Field(field, standalone);
        }

        void Input(InputDefinition input)
        {
            var row = Row();
            var pair = d.fields.FirstOrDefault(f => f.name == input.name);
            Text(row, "Name", input.name, value =>
            {
                Rename(input.name, value);
                input.name = value;
                if (pair != null) pair.name = value;
                rebuild();
            }, "input-name", true);
            Text(row, "Label", input.label, value => input.label = value, "input-label");
            bool body = input.kind == SocketKind.Statement;
            Choice(row, "Type", body ? "Statement" : input.check, Types.Append("Statement"), value =>
            {
                input.kind = value == "Statement" ? SocketKind.Statement : SocketKind.Value;
                input.check = value == "Statement" ? null : value;
                if (input.kind == SocketKind.Statement)
                {
                    if (pair != null) d.fields.Remove(pair);
                    RemoveToken(input.name);
                }
                else if (pair == null)
                    d.fields.Add(new FieldDefinition(input.name, Default(value)));
                else if (pair.initial == Default("Number") || pair.initial == Default("Boolean") || string.IsNullOrEmpty(pair.initial))
                    pair.initial = Default(value);
                rebuild();
            }, "input-type");
            if (pair != null)
            {
                Text(row, "Default", pair.initial, v => pair.initial = v, "input-default");
                Options(row, pair);
            }
            Controls(row, d.inputs, input, () =>
            {
                if (pair != null) d.fields.Remove(pair);
                RemoveToken(input.name);
            });
        }

        void Field(FieldDefinition field, List<FieldDefinition> standalone)
        {
            var row = Row();
            Text(row, "Name", field.name, value =>
            {
                Rename(field.name, value);
                field.name = value;
                rebuild();
            }, "field-name", true);
            Text(row, "Default", field.initial, v => field.initial = v, "field-" + field.name);
            Options(row, field);
            Controls(row, standalone, field, () =>
            {
                d.fields.Remove(field);
                RemoveToken(field.name);
            });
        }

        void Options(VisualElement row, FieldDefinition field)
        {
            Text(row, "Options", string.Join(", ", field.options ?? Array.Empty<string>()),
                v => field.options = v.Split(',').Select(s => s.Trim()).Where(s => s != "").ToArray(), "options")
                .tooltip = "Separate choices with commas. Leave empty for a plain input.";
        }

        static string Default(string check) => check == "Number" ? "0" : check == "Boolean" ? "false" : "";

        void Rename(string from, string to)
        {
            if (!string.IsNullOrEmpty(from)) d.message = d.message?.Replace("{" + from + "}", "{" + to + "}");
        }

        void RemoveToken(string key) => d.message = d.message?.Replace("{" + key + "}", "").Trim();

        string Unique(string prefix)
        {
            string key = prefix;
            for (int i = 2; d.inputs.Any(p => p.name == key) || d.fields.Any(p => p.name == key); i++)
                key = prefix + i;
            return key;
        }

        void Controls<T>(VisualElement row, List<T> list, T item, Action remove) where T : class
        {
            if (readOnly) return;
            var buttons = new VisualElement();
            buttons.AddToClassList("row");
            buttons.AddToClassList("controls");
            row.Add(buttons);
            int index = list.IndexOf(item);
            void Move(int offset)
            {
                // Keep matching defaults in the same order for implicit messages.
                FieldDefinition FieldOf(T value) => value is FieldDefinition field ? field :
                    d.fields.Find(f => f.name == (value as InputDefinition)?.name);
                int from = d.fields.IndexOf(FieldOf(item));
                int to = d.fields.IndexOf(FieldOf(list[index + offset]));
                if (from >= 0 && to >= 0)
                    (d.fields[from], d.fields[to]) = (d.fields[to], d.fields[from]);
                list.RemoveAt(index);
                list.Insert(index + offset, item);
                rebuild();
            }
            buttons.Add(new Button(() => Move(-1)) { text = "↑", tooltip = "Move up", name = "up" });
            buttons.Add(new Button(() => Move(1)) { text = "↓", tooltip = "Move down", name = "down" });
            buttons.Add(new Button(() => { remove(); list.Remove(item); rebuild(); }) { text = "×", tooltip = "Remove", name = "remove" });
            buttons[0].SetEnabled(index > 0);
            buttons[1].SetEnabled(index < list.Count - 1);
        }

        VisualElement Row()
        {
            var row = new VisualElement();
            row.AddToClassList("row");
            form.Add(row);
            return row;
        }

        void Section(string title, string action, Action add)
        {
            var row = Row();
            row.AddToClassList("section");
            var heading = new Label(title);
            heading.AddToClassList("section-title");
            heading.AddToClassList("grow");
            row.Add(heading);
            if (!readOnly)
                row.Add(new Button(() => { add(); rebuild(); }) { name = title == "Inputs" ? "add-input" : "add-field", text = action });
        }

        void Hint(string text)
        {
            var hint = new Label(text);
            hint.AddToClassList("hint");
            form.Add(hint);
        }

        static void Cell(VisualElement row, string title, VisualElement field)
        {
            var cell = new VisualElement();
            cell.AddToClassList("cell");
            cell.Add(new Label(title));
            cell.Add(field);
            row.Add(cell);
        }

        TextField Text(VisualElement row, string title, string value, Action<string> set, string name, bool delayed = false)
        {
            var field = new TextField { name = name, value = value ?? "", isReadOnly = readOnly, isDelayed = delayed };
            field.RegisterValueChangedCallback(e => { set(e.newValue); changed(); });
            Cell(row, title, field);
            return field;
        }

        DropdownField Choice(VisualElement row, string title, string value, IEnumerable<string> choices, Action<string> set, string name)
        {
            var field = new DropdownField { name = name, choices = choices.Append(value).Distinct().ToList(), value = value };
            field.SetEnabled(!readOnly);
            field.RegisterValueChangedCallback(e => { set(e.newValue); changed(); });
            Cell(row, title, field);
            return field;
        }

        void Flag(VisualElement row, string title, bool value, Action<bool> set, bool enabled = true)
        {
            var field = new Toggle(title) { value = value };
            field.SetEnabled(!readOnly && enabled);
            field.RegisterValueChangedCallback(e => { set(e.newValue); changed(); });
            row.Add(field);
        }
    }
}
