using System.Linq;
using System.IO;
using Newtonsoft.Json;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Imports and exports workspace JSON. Import checks the incoming graph and preserves unknown block
    /// types before committing the edit.
    /// </summary>
    public partial class WorkspaceSession
    {
        void PrepareMissing(WorkspaceDocument d)
        {
            foreach (var b in d.blocks.Where(b => b != null && !Catalog.Contains(b.type)))
            {
                var placeholder = new BlockDefinition(b.type, "Missing: " + b.type, "Missing")
                {missing = true};
                if (!string.IsNullOrEmpty(b.outputHint))
                    placeholder.Value(b.outputHint);
                foreach (var f in b.fields)
                    placeholder.Field(f.Key, f.Value);
                var parent = d.blocks.FirstOrDefault(p => p.links.Any(link => link.Value == b.id));
                if (parent != null && Catalog.Contains(parent.type))
                {
                    var link = parent.links.First(p => p.Value == b.id);
                    var input = Catalog[parent.type].inputs.Concat(parent.extraInputs).FirstOrDefault(i => i.name == link.Key);
                    if (input?.kind == SocketKind.Value)
                        placeholder.Value(input.check ?? "Any");
                }

                Catalog.Register(placeholder);
            }
        }

        public string ExportProgram() => JsonConvert.SerializeObject(Document, Formatting.Indented);

        public void ImportProgram(string json)
        {
            var value = Newtonsoft.Json.Linq.JObject.Parse(json);
            if (value["version"]?.Type != Newtonsoft.Json.Linq.JTokenType.Integer || !(value["blocks"] is Newtonsoft.Json.Linq.JArray) || !(value["variables"] is Newtonsoft.Json.Linq.JArray))
                throw new InvalidDataException("Expected workspace JSON with version, blocks and variables.");
            var incoming = WorkspaceDocument.Read(json);
            PrepareMissing(incoming);
            incoming.Validate(Catalog);
            Edit("Load JSON", document =>
            {
                document.blocks = incoming.blocks;
                document.variables = incoming.variables;
            });
        }
    }
}
