using System;
using System.Linq;
using Newtonsoft.Json;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Resolves names used by variable and list blocks and updates document symbols as part of the current
    /// edit.
    /// </summary>
    public partial class WorkspaceSession
    {
        static void ResolveSymbols(WorkspaceDocument d)
        {
            foreach (var b in d.blocks.Where(b => b.fields.ContainsKey("VAR")))
            {
                string name = b.Field("VAR").Trim();
                if (name.Length == 0)
                    throw new InvalidOperationException("Variable name cannot be empty");
                b.fields["VAR"] = name;
                var symbol = d.variables.FirstOrDefault(v => v.name == name);
                if (symbol == null)
                {
                    symbol = new VariableSymbol{name = name};
                    d.variables.Add(symbol);
                }

                b.variableId = symbol.id;
            }
        }

        public string CreateVariable(string name)
        {
            var symbol = new VariableSymbol{name = name.Trim()};
            Edit("Create variable", d =>
            {
                if (string.IsNullOrEmpty(symbol.name) || d.variables.Any(v => v.name == symbol.name))
                    throw new InvalidOperationException("Variable name must be unique and nonempty");
                d.variables.Add(symbol);
            });
            return symbol.id;
        }

        public void RenameVariable(string id, string name)
        {
            Edit("Rename variable", d =>
            {
                var symbol = d.variables.First(v => v.id == id);
                name = name.Trim();
                if (string.IsNullOrEmpty(name) || d.variables.Any(v => v.id != id && v.name == name))
                    throw new InvalidOperationException("Variable name must be unique and nonempty");
                symbol.name = name;
                foreach (var b in d.blocks.Where(b => b.variableId == id))
                    b.fields["VAR"] = name;
            });
        }

        public void RemoveVariable(string id)
        {
            Edit("Delete variable", d =>
            {
                if (d.blocks.Any(b => b.variableId == id))
                    throw new InvalidOperationException("Remove variable references before deleting the variable");
                d.variables.RemoveAll(v => v.id == id);
            });
        }
    }
}
