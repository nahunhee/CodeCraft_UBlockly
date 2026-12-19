using System;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Describes a named socket. WorkspaceDocument checks connections against its kind and accepted value
    /// type.
    /// </summary>
    [Serializable]
    public class InputDefinition
    {
        public string name, label, check;
        public SocketKind kind;
        public InputDefinition(string name, string label, string check = "Any", SocketKind kind = SocketKind.Value)
        {
            this.name = name;
            this.label = label;
            this.check = check;
            this.kind = kind;
        }
    }
}
