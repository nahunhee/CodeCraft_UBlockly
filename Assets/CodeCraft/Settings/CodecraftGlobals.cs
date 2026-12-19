using System;
using System.Linq;
using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Creates the GameScope shared by panels on this GameManager and exposes signal dispatch to game
    /// scripts.
    /// </summary>
    [DisallowMultipleComponent]
    public class CodecraftGlobals : MonoBehaviour
    {
        /// <summary>
        /// Stores an Inspector name and literal that CodecraftGlobals uses to seed a shared variable.
        /// </summary>
        [Serializable]
        public class InitialVariable
        {
            public string name;
            public string value;
        }

        /// <summary>Stores the initial items that CodecraftGlobals converts into a shared list.</summary>
        [Serializable]
        public class InitialList
        {
            public string name;
            public string[] items = Array.Empty<string>();
        }

        [SerializeField] InitialVariable[] variables = Array.Empty<InitialVariable>();
        [SerializeField] InitialList[] lists = Array.Empty<InitialList>();
        [SerializeField] string[] signals = Array.Empty<string>();

        [Tooltip("Optional workspace JSON containing function definitions available without a panel.")]
        [SerializeField, TextArea(3, 12)] string functionLibraryJson;

        GameScope scope;
        public GameScope Scope => scope ?? (scope = CreateScope());

        GameScope CreateScope()
        {
            WorkspaceDocument library = null;
            if (!string.IsNullOrWhiteSpace(functionLibraryJson))
            {
                library = WorkspaceDocument.Read(functionLibraryJson);
                var settings = GetComponent<CodecraftSettings>();
                library.Validate(settings.CreateBlockCatalog());
            }

            var shared = new GameScope(library);
            foreach (var variable in variables)
                AddValue(shared, variable.name, BlockValue.Literal(variable.value ?? ""));
            foreach (var list in lists)
                AddValue(shared, list.name, new BlockValue(list.items.Select(item => BlockValue.Literal(item ?? "")).ToList()));
            foreach (var signal in signals)
                if (!string.IsNullOrWhiteSpace(signal)) shared.DefineSignal(signal);
            return shared;
        }

        static void AddValue(GameScope shared, string name, BlockValue value)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            if (shared.Values.ContainsKey(name.Trim()))
                throw new InvalidOperationException("Duplicate shared variable or list: " + name.Trim());
            shared.Set(name, value);
        }

        public void SendSignal(string name) => Scope.SendSignal(name);
    }
}
