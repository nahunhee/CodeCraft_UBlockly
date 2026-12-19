using System;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Defines a field's starting value and choices. WorkspaceSession copies the starting value into each
    /// new node.
    /// </summary>
    [Serializable]
    public class FieldDefinition
    {
        public string name, initial;
        public string[] options;
        public FieldDefinition(string name, string initial, params string[] options)
        {
            this.name = name;
            this.initial = initial;
            this.options = options;
        }
    }
}
