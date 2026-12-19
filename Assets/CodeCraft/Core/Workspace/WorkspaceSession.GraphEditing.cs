using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Handles graph edits requested by the editor, including stack insertion, disconnection, deletion and
    /// clipboard operations.
    /// </summary>
    public partial class WorkspaceSession
    {
        public BlockNode NewNode(string type, float x = 40, float y = 40)
        {
            var d = Catalog[type];
            var b = new BlockNode{type = type, x = x, y = y, outputHint = d.output};
            foreach (var f in d.fields)
                b.fields[f.name] = f.initial;
            if (type == "function")
            {
                string initialName = b.Field("NAME");
                int suffix = 2;
                while (Game.Functions.Any(f => f.Name == b.Field("NAME")))
                    b.fields["NAME"] = initialName + suffix++;
                b.parameterIds.Add(Guid.NewGuid().ToString("N"));
            }
            if (b.IsCall)
            {
                var def = Game.Functions.FirstOrDefault()?.Definition;
                if (def != null)
                {
                    b.procedureId = def.id;
                    b.parameters = new List<string>(def.parameters);
                    b.parameterIds = new List<string>(def.parameterIds);
                    b.fields["NAME"] = def.Field("NAME");
                }
            }

            return b;
        }

        public string Create(string type, float x, float y)
        {
            var b = NewNode(type, x, y);
            Edit("Add " + Catalog[type].label, d => d.blocks.Add(b));
            return b.id;
        }

        public static void Unplug(WorkspaceDocument d, string id)
        {
            foreach (var b in d.blocks)
                foreach (var key in b.links.Where(p => p.Value == id).Select(p => p.Key).ToArray())
                    b.links.Remove(key);
        }

        public void Connect(WorkspaceDocument d, string childId, string parentId, string slot)
        {
            if (childId == parentId)
                throw new InvalidOperationException("Cannot connect a block to itself");
            var child = d.Get(childId);
            var parent = d.Get(parentId);
            var cd = Catalog[child.type];
            if (cd.hat)
                throw new InvalidOperationException("Event/function roots cannot be attached");
            Unplug(d, childId);
            var old = parent.Link(slot);
            parent.links.Remove(slot);
            parent.links[slot] = childId;
            if (old != null && old != childId)
            {
                bool statement = slot == "$next" || d.Inputs(parent, Catalog).Any(input => input.name == slot && input.kind == SocketKind.Statement);
                if (statement && !cd.IsValue)
                {
                    var tail = child;
                    var seen = new HashSet<string>();
                    while (tail.Link("$next") != null)
                    {
                        if (!seen.Add(tail.id))
                            throw new InvalidOperationException("Cycle");
                        tail = d.Get(tail.Link("$next"));
                    }

                    if (!Catalog[tail.type].terminal)
                        tail.links["$next"] = old;
                }

                d.Get(old).x = parent.x + 320;
                d.Get(old).y = parent.y + 60;
            }
        }

        public void Place(string id, float x, float y, string parent = null, string slot = null)
        {
            Edit("Move / connect", d =>
            {
                if (parent == null) Unplug(d, id);
                var b = d.Get(id);
                b.x = x;
                b.y = y;
                if (parent != null)
                    Connect(d, id, parent, slot);
            });
        }

        public void SetField(string id, string field, string value)
            => Edit("Edit " + field, d => SetField(d, id, field, value));

        void SetField(WorkspaceDocument d, string id, string field, string value)
        {
            var b = d.Get(id);
            var old = b.Field(field);
            b.fields[field] = value;
            var input = d.Inputs(b, Catalog).FirstOrDefault(i => i.name == field);
            var spec = Catalog[b.type].fields.FirstOrDefault(f => f.name == field);
            if (input?.check == "Number" || b.type == "number" && field == "VALUE")
                BlockValue.Literal(value, "Number");
            if (spec?.options != null && spec.options.Length > 0 && !spec.options.Contains(value))
                throw new InvalidOperationException("Invalid option for " + field);
            if (field == "NAME" && b.type == "function")
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new InvalidOperationException("Enter a function name.");
                if (d.blocks.Any(n => n.id != id && n.type == "function" && n.Field("NAME") == value))
                    throw new InvalidOperationException("Function name already exists");
                foreach (var call in d.blocks.Where(n => n.IsCall && (n.procedureId == id || n.procedureId == null && n.Field("NAME") == old)))
                {
                    call.procedureId = id;
                    call.fields[field] = value;
                }
            }

            if (b.IsCall && field == "NAME")
            {
                var def = FindFunction(d, b);
                b.procedureId = def?.id;
                if (def != null)
                    RebindCall(d, b, def);
            }
        }

        BlockNode FindFunction(WorkspaceDocument draft, BlockNode call)
        {
            var definitions = draft.blocks.Where(node => node.type == "function" && !node.disabled)
                .Concat(Game.OtherFunctions(this).Select(entry => entry.Definition));
            return definitions.FirstOrDefault(node => node.id == call.procedureId && node.Field("NAME") == call.Field("NAME"))
                ?? definitions.FirstOrDefault(node => node.Field("NAME") == call.Field("NAME"));
        }

        public void Delete(string id) => Edit("Delete stack", d => DeleteStack(d, id));

        internal static void DeleteStack(WorkspaceDocument d, string id)
        {
            var pending = new Stack<string>();
            pending.Push(id);
            var remove = new HashSet<string>();
            while (pending.Count > 0)
            {
                var b = d.Get(pending.Pop());
                if (!remove.Add(b.id))
                    continue;
                foreach (var ch in b.links.Values)
                    pending.Push(ch);
            }

            Unplug(d, id);
            d.blocks.RemoveAll(b => remove.Contains(b.id));
        }

        public void AddInput(string id)
        {
            Edit("Add input", d =>
            {
                var b = d.Get(id);
                if (!new[]{"if", "join"}.Contains(b.type))
                    throw new InvalidOperationException("This block has no dynamic inputs");
                int index = b.extraInputs.Count;
                var kind = Catalog[b.type].IsValue ? SocketKind.Value : SocketKind.Statement;
                var name = "EXTRA_" + Guid.NewGuid().ToString("N").Substring(0, 8);
                if (b.type == "if")
                {
                    b.extraInputs.Add(new InputDefinition(name + "_TEST", "else if", "Boolean"));
                    b.fields[name + "_TEST"] = "false";
                    b.extraInputs.Add(new InputDefinition(name + "_DO", "then", null, SocketKind.Statement));
                }
                else
                {
                    b.extraInputs.Add(new InputDefinition(name, kind == SocketKind.Value ? "item " + (index + 3) : "branch " + (index + 3), "Any", kind));
                    b.fields[name] = "0";
                }
            });
        }

        public void RemoveInput(string id)
        {
            Edit("Remove input", d =>
            {
                var b = d.Get(id);
                if (b.extraInputs.Count == 0)
                    return;
                int count = b.type == "if" ? 2 : 1;
                for (int i = 0; i < count; i++)
                {
                    var input = b.extraInputs[b.extraInputs.Count - 1];
                    if (b.links.TryGetValue(input.name, out var ch))
                    {
                        var n = d.Get(ch);
                        n.x = b.x + 340;
                        n.y = b.y + 60;
                        b.links.Remove(input.name);
                    }

                    b.extraInputs.RemoveAt(b.extraInputs.Count - 1);
                    b.fields.Remove(input.name);
                }
            });
        }

        public string Copy(string id, string previousClipboard = null)
        {
            var payload = new WorkspaceDocument();
            var stack = new Stack<string>();
            stack.Push(id);
            while (stack.Count > 0)
            {
                var b = Document.Get(stack.Pop());
                payload.blocks.Add(b);
                foreach (var ch in b.links.Values)
                    stack.Push(ch);
            }

            string copied = payload.Json();
            string document = Document.Json();
            RecordHistory(new HistoryEntry{label = "Copy stack", before = document, after = document, clipboardBefore = previousClipboard ?? Clipboard, clipboardAfter = copied});
            SetClipboard(copied);
            Changed?.Invoke();
            return copied;
        }

        public string Paste(string json, float x, float y)
        {
            var payload = WorkspaceDocument.Read(json);
            payload.Validate(Catalog);
            var root = payload.Roots.First();
            var dx = x - root.x;
            var dy = y - root.y;
            var map = payload.blocks.ToDictionary(b => b.id, b => Guid.NewGuid().ToString("N"));
            foreach (var b in payload.blocks)
            {
                b.id = map[b.id];
                b.x += dx;
                b.y += dy;
                foreach (var key in b.links.Keys.ToArray())
                    b.links[key] = map[b.links[key]];
                if (b.procedureId != null && map.TryGetValue(b.procedureId, out var function))
                    b.procedureId = function;
            }

            Edit("Paste stack", d => d.blocks.AddRange(payload.blocks));
            return root.id;
        }
    }
}
