using System;
using System.Collections.Generic;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Describes a block type shared by all its nodes. The editor reads its shape and fields, and
    /// RunSession uses its implementation.
    /// </summary>
    [Serializable]
    public class BlockDefinition
    {
        public string type, label, category, output;
        public string message;
        public bool hat, terminal, missing;
        public bool hiddenFromLibrary;
        internal BuiltInBlock Implementation { get; set; }
        public List<InputDefinition> inputs = new List<InputDefinition>();
        public List<FieldDefinition> fields = new List<FieldDefinition>();
        public bool IsValue => !string.IsNullOrEmpty(output);
        public BlockDefinition(string type, string label, string category)
        {
            this.type = type;
            this.label = label;
            this.category = category;
        }

        public BlockDefinition Value(string check)
        {
            output = check;
            return this;
        }

        public BlockDefinition Input(string name, string label, string check = "Any")
        {
            inputs.Add(new InputDefinition(name, label, check));
            return this;
        }

        public BlockDefinition Body(string name, string label)
        {
            inputs.Add(new InputDefinition(name, label, null, SocketKind.Statement));
            return this;
        }

        public BlockDefinition Field(string name, string initial, params string[] options)
        {
            fields.Add(new FieldDefinition(name, initial, options));
            return this;
        }

    }
}
