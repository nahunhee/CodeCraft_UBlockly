using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using CodeCraft.Blocks.UI;

namespace CodeCraft.Blocks.Editor
{
    /// <summary>
    /// Creates the definition asset and handler source requested by BlockCatalogWindow and registers the
    /// pack with the scene's GameManager.
    /// </summary>
    internal static class BlockCreator
    {
        public static string SuggestId(string label)
        {
            string words = Regex.Replace(label, "([a-z0-9])([A-Z])", "$1_$2");
            string id = Regex.Replace(words, "[^A-Za-z0-9]+", "_").Trim('_').ToLowerInvariant();
            return id.Length == 0 ? "" : "custom_" + id;
        }

        static string Stem(string id) => string.Concat(Regex.Replace(id, "^custom_", "")
            .Split('_').Where(s => s.Length != 0).Select(s => char.ToUpperInvariant(s[0]) + s.Substring(1)));

        public static string ClassName(string id) => Stem(id) + "Block";
        public static string Folder(string id) => BlockPackAsset.AuthoringFolder + "/" + Stem(id);
        public static string AssetPath(string id) => Folder(id) + "/" + ClassName(id) + ".asset";

        public static void CheckName(string id)
        {
            string stem = Stem(id);
            if (!Regex.IsMatch(stem, "^[A-Za-z][A-Za-z0-9]*$") || stem.Length > 64 ||
                Regex.IsMatch(stem, "^(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])$", RegexOptions.IgnoreCase))
                throw new InvalidOperationException("Choose a short English ID starting with a letter after custom_.");
            if (File.Exists(AssetPath(id)) || File.Exists(Path.ChangeExtension(AssetPath(id), ".cs")) ||
                Type.GetType(ClassName(id) + ", Assembly-CSharp") != null)
                throw new InvalidOperationException(ClassName(id) + " already exists. Choose a different ID.");
        }

        public static BlockPackAsset Create(BlockDefinition d, string json, CodecraftSettings manager)
        {
            CheckName(d.type);
            string folder = Folder(d.type);
            string path = AssetPath(d.type);
            string script = Path.ChangeExtension(path, ".cs");
            string code = Template(d);
            var pack = ScriptableObject.CreateInstance<BlockPackAsset>();
            pack.kind = BlockPackKind.Custom;
            pack.definitions = json;
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder(BlockPackAsset.AuthoringFolder, Stem(d.type));
            AssetDatabase.CreateAsset(pack, path);
            if (!AssetDatabase.Contains(pack)) throw new IOException("Could not create " + path);
            try
            {
                using var writer = new StreamWriter(new FileStream(script, FileMode.CreateNew, FileAccess.Write));
                writer.Write(code);
            }
            catch
            {
                AssetDatabase.DeleteAsset(path);
                throw;
            }
            if (manager)
            {
                Undo.RecordObject(manager, "Register " + d.label);
                manager.customBlockPacks = manager.customBlockPacks.Append(pack).ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(manager);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            }
            AssetDatabase.ImportAsset(script);
            return pack;
        }

        // Only new definitions get a handler stub. Saving a pack preserves existing C# code.
        static string Template(BlockDefinition d)
        {
            string body = d.output switch
            {
                "String" => "new BlockValue(string.Empty)",
                "Boolean" => "new BlockValue(false)",
                "Number" => "BlockValue.Number(0)",
                _ => null
            };
            string method = d.IsValue
                ? $"[BlockValueProvider(\"{d.type}\")]\n    public static BlockValue Value(BlockContext ctx) => {body};"
                : $"[BlockAction(\"{d.type}\")]\n    public static IEnumerator Run(BlockContext ctx)\n    {{\n        ctx.Host.Say(\"Custom block ready!\");\n        yield return ctx.Wait(0.5);\n    }}";
            string summary = d.IsValue
                ? "RunSession calls this registered value provider when another block needs the result."
                : "RunSession invokes this registered action and waits for its coroutine before advancing the stack.";
            return $"using System.Collections;\nusing CodeCraft.Blocks;\n\n/// <summary>{summary}</summary>\npublic static class {ClassName(d.type)}\n{{\n    {method}\n}}\n";
        }
    }
}
