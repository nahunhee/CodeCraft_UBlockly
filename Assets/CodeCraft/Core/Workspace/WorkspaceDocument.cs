using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Newtonsoft.Json;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Holds the serializable block graph. WorkspaceSession validates a draft before committing it, and
    /// RunSession executes a separate copy.
    /// </summary>
    [Serializable]
    public class WorkspaceDocument
    {
        public int version = 1;
        public List<BlockNode> blocks = new List<BlockNode>();
        public List<VariableSymbol> variables = new List<VariableSymbol>();
        // Store positions rather than references so replacing a node cannot return a stale object.
        readonly Dictionary<string, int> positions = new Dictionary<string, int>();

        public BlockNode Get(string id) => Find(id) ?? throw new InvalidOperationException("Missing block " + id);

        public BlockNode Find(string id)
        {
            if (id == null) return null;
            if (positions.Count != blocks.Count)
                IndexBlocks();
            if (positions.TryGetValue(id, out var position) && blocks[position].id == id)
                return blocks[position];

            // A draft can replace or reorder nodes without changing the list length.
            int current = blocks.FindIndex(b => b.id == id);
            if (current < 0) return null;
            IndexBlocks();
            return blocks[current];
        }

        void IndexBlocks()
        {
            positions.Clear();
            for (int i = 0; i < blocks.Count; i++)
            {
                string id = blocks[i]?.id;
                if (string.IsNullOrEmpty(id) || !positions.TryAdd(id, i))
                    throw new InvalidDataException("Invalid/duplicate block ID");
            }
        }

        [JsonIgnore]
        public IEnumerable<BlockNode> Roots
        {
            get
            {
                // Draft links can change during a drag. Build the child set once per traversal.
                var children = new HashSet<string>();
                foreach (var block in blocks)
                    children.UnionWith(block.links.Values);
                foreach (var block in blocks)
                    if (!children.Contains(block.id))
                        yield return block;
            }
        }

        public IEnumerable<InputDefinition> Inputs(BlockNode b, BlockCatalog c)
        {
            if (c[b.type].missing)
                return b.links.Where(p => p.Key != "$next").Select(p => new InputDefinition(p.Key, p.Key, "Any", Find(p.Value) != null && c.Contains(Get(p.Value).type) && c[Get(p.Value).type].IsValue ? SocketKind.Value : SocketKind.Statement)).Concat(b.extraInputs.Where(i => !b.links.ContainsKey(i.name)));
            return b.type == "call" || b.type == "call_value" ? b.parameters.Select((name, i) => new InputDefinition("ARG" + i, name)) : b.type == "if" ? c[b.type].inputs.Where(i => i.name != "ELSE").Concat(b.extraInputs).Concat(c[b.type].inputs.Where(i => i.name == "ELSE")) : c[b.type].inputs.Concat(b.extraInputs);
        }

        public string Json() => JsonConvert.SerializeObject(this, Formatting.None);
        public WorkspaceDocument Clone() => new WorkspaceDocument
        {
            version = version,
            blocks = blocks.ConvertAll(block => block.Clone()),
            variables = variables.ConvertAll(v => new VariableSymbol { id = v.id, name = v.name })
        };

        public static WorkspaceDocument Read(string json)
        {
            var d = JsonConvert.DeserializeObject<WorkspaceDocument>(json, new JsonSerializerSettings{MaxDepth = 128, TypeNameHandling = TypeNameHandling.None, ObjectCreationHandling = ObjectCreationHandling.Replace});
            if (d == null || d.version != 1 || d.blocks == null || d.variables == null || d.blocks.Count > 10000)
                throw new InvalidDataException("Unsupported or invalid workspace");
            return d;
        }

        public void Validate(BlockCatalog c)
        {
            if (version != 1 || blocks.Count > 10000)
                throw new InvalidDataException("Unsupported or invalid workspace");
            IndexBlocks();
            var owned = new HashSet<string>();
            if (variables.Any(v => v == null || string.IsNullOrWhiteSpace(v.id) || string.IsNullOrWhiteSpace(v.name)) || variables.Select(v => v.id).Distinct().Count() != variables.Count || variables.Select(v => v.name).Distinct().Count() != variables.Count)
                throw new InvalidDataException("Invalid variable symbols");
            foreach (var b in blocks)
            {
                if (b.fields == null || b.links == null || b.extraInputs == null || b.parameters == null || b.parameterIds == null || b.extraInputs.Contains(null))
                    throw new InvalidDataException("Invalid/duplicate block ID");
                var d = c[b.type];
                if (float.IsNaN(b.x) || float.IsInfinity(b.x) || float.IsNaN(b.y) || float.IsInfinity(b.y))
                    throw new InvalidDataException("Invalid block position");
                var inputs = Inputs(b, c).ToList();
                if (inputs.Select(i => i.name).Distinct().Count() != inputs.Count)
                    throw new InvalidDataException("Duplicate input");
                foreach (var link in b.links)
                {
                    var child = Find(link.Value);
                    if (child == null)
                        throw new InvalidDataException("Missing child " + link.Value);
                    var cd = c[child.type];
                    if (!owned.Add(child.id) || child.id == b.id)
                        throw new InvalidDataException("Multiple parents or self link");
                    if (link.Key == "$next")
                    {
                        if (d.IsValue || d.terminal || cd.hat || cd.IsValue)
                            throw new InvalidDataException("Invalid next connection");
                    }
                    else
                    {
                        var input = inputs.FirstOrDefault(i => i.name == link.Key) ?? throw new InvalidDataException("Missing input " + link.Key);
                        if (input.kind == SocketKind.Statement ? cd.IsValue || cd.hat : !cd.IsValue || !Accepts(input.check, cd.output))
                            throw new InvalidDataException("Incompatible socket " + link.Key);
                    }
                }
            }

            int visitedCount = 0;
            var todo = new Stack<(string id, int depth)>(blocks.Where(b => !owned.Contains(b.id)).Select(b => (b.id, 0)));
            while (todo.Count > 0)
            {
                var item = todo.Pop();
                if (item.depth > 512)
                    throw new InvalidDataException("Block nesting exceeds 512");
                visitedCount++;
                foreach (var child in Get(item.id).links.Values)
                    todo.Push((child, item.depth + 1));
            }

            if (visitedCount != blocks.Count)
                throw new InvalidDataException("Cyclic block ownership");
        }

        public static bool Accepts(string check, string output) => string.IsNullOrEmpty(check) || check == "Any" || output == "Any" || check == output;
    }
}
