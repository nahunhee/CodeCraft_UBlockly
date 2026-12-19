using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Updates function definitions and remaps caller sockets so argument links follow their parameters
    /// during edits.
    /// </summary>
    public partial class WorkspaceSession
    {
        static void RebindCall(WorkspaceDocument d, BlockNode call, BlockNode def)
        {
            var links = new Dictionary<string, string>(call.links);
            var fields = new Dictionary<string, string>(call.fields);
            foreach (var slot in call.links.Keys.Where(k => k.StartsWith("ARG")).ToArray())
                call.links.Remove(slot);
            for (int i = 0; i < def.parameters.Count; i++)
            {
                int old = call.parameterIds.Count == call.parameters.Count ? call.parameterIds.IndexOf(def.parameterIds[i]) : -1;
                if (old < 0)
                    old = call.parameters.IndexOf(def.parameters[i]);
                if (old < 0 && call.parameterIds.Count == 0 && i < call.parameters.Count)
                    old = i;
                if (old >= 0 && links.TryGetValue("ARG" + old, out var child))
                {
                    call.links["ARG" + i] = child;
                    links.Remove("ARG" + old);
                }

                call.fields["ARG" + i] = old >= 0 && fields.TryGetValue("ARG" + old, out var field) ? field : "0";
            }

            foreach (var child in links.Where(p => p.Key.StartsWith("ARG")).Select(p => p.Value))
            {
                d.Get(child).x = call.x + 340;
                d.Get(child).y = call.y + 70;
            }

            call.parameters = new List<string>(def.parameters);
            call.parameterIds = new List<string>(def.parameterIds);
        }

        public string CreateFunction(string name, string[] parameters, float x, float y, string callId = null)
        {
            var definition = NewNode("function", x, y);
            Edit("Create function", document =>
            {
                document.blocks.Add(definition);
                SetField(document, definition.id, "NAME", name?.Trim());
                ChangeSignature(document, definition.id, parameters);
                if (callId != null)
                {
                    var call = document.Get(callId);
                    if (call.type != "call" && call.type != "call_value")
                        throw new InvalidOperationException("Select a function call.");
                    SetField(document, callId, "NAME", definition.Field("NAME"));
                }
            });
            return definition.id;
        }

        public void UpdateFunction(string id, string name, string[] parameters)
        {
            Edit("Edit function", document =>
            {
                if (document.Get(id).type != "function")
                    throw new InvalidOperationException("Select a function definition.");
                SetField(document, id, "NAME", name?.Trim());
                ChangeSignature(document, id, parameters);
            });
        }

        public void ChangeSignature(string id, string[] names)
            => Edit("Change function signature", document => ChangeSignature(document, id, names));

        void ChangeSignature(WorkspaceDocument d, string id, string[] names)
        {
            if (names == null || names.Any(string.IsNullOrWhiteSpace) || names.Distinct().Count() != names.Length)
                throw new InvalidOperationException("Argument names must be unique and nonempty.");
            var def = d.Get(id);
            if (def.type != "function")
                throw new InvalidOperationException("Select a function definition");
            var oldNames = new List<string>(def.parameters);
            var oldIds = new List<string>(def.parameterIds);
            while (oldIds.Count < oldNames.Count)
                oldIds.Add(Guid.NewGuid().ToString("N"));
            var used = new HashSet<string>();
            var ids = new List<string>();
            for (int i = 0; i < names.Length; i++)
            {
                int old = oldNames.IndexOf(names[i]);
                if (old < 0 && i < oldNames.Count && !names.Contains(oldNames[i]))
                    old = i;
                string param = old < 0 ? Guid.NewGuid().ToString("N") : oldIds[old];
                if (!used.Add(param))
                    param = Guid.NewGuid().ToString("N");
                ids.Add(param);
            }

            def.parameters = names.ToList();
            def.parameterIds = ids;
            var pending = new Stack<string>();
            if (def.Link("DO") != null)
                pending.Push(def.Link("DO"));
            while (pending.Count > 0)
            {
                var node = d.Get(pending.Pop());
                if (node.type == "argument")
                {
                    int old = oldNames.IndexOf(node.Field("NAME"));
                    if (old >= 0)
                    {
                        int updated = ids.IndexOf(oldIds[old]);
                        if (updated >= 0)
                            node.fields["NAME"] = names[updated];
                    }
                }

                foreach (var child in node.links.Values)
                    pending.Push(child);
            }

            foreach (var call in d.blocks.Where(n => n.IsCall && (n.procedureId == id || n.procedureId == null && n.Field("NAME") == def.Field("NAME"))))
            {
                call.procedureId = id;
                RebindCall(d, call, def);
            }
        }
    }
}
