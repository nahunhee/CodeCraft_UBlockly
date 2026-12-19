using System;
using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Distinguishes standard definitions from custom packs when CodecraftSettings builds the catalog.
    /// </summary>
    public enum BlockPackKind { Custom, Standard }

    /// <summary>
    /// Unity asset that parses embedded or referenced JSON into block definitions for CodecraftSettings
    /// and the Block Catalog editor.
    /// </summary>
    [CreateAssetMenu(menuName = "CodeCraft/Block Pack", fileName = "NewBlockPack")]
    public class BlockPackAsset : ScriptableObject
    {
        public const string AuthoringFolder = "Assets/CodeCraft/CustomBlocks";
        const string StandardResource = "NativeBlocks/BlockPacks/StandardBlockPack";

        public BlockPackKind kind;
        [Tooltip("Optional JSON file. Packs with no file use the embedded definitions below.")]
        public TextAsset definitionFile;

        [TextArea(8, 30)]
        public string definitions = "[]";
        public string DefinitionJson => definitionFile ? definitionFile.text : definitions;

        public List<BlockDefinition> Read() => ParseDefinitions(DefinitionJson, name);

        public static List<BlockDefinition> ParseDefinitions(string json, string packName)
        {
            var list = JsonConvert.DeserializeObject<List<BlockDefinition>>(json, new JsonSerializerSettings
            {
                TypeNameHandling = TypeNameHandling.None,
                ObjectCreationHandling = ObjectCreationHandling.Replace,
                MaxDepth = 64
            });
            return list ?? throw new InvalidOperationException("Empty block pack: " + packName);
        }

        public static BlockPackAsset LoadStandardPack()
        {
            var pack = Resources.Load<BlockPackAsset>(StandardResource);
            return pack ? pack : throw new InvalidOperationException("Missing standard block pack at Resources/" + StandardResource);
        }

        public static BlockCatalog CreateStandardCatalog(BlockPackAsset pack = null)
        {
            if (!pack) pack = LoadStandardPack();
            if (pack.kind != BlockPackKind.Standard)
                throw new InvalidOperationException("Standard Block Pack must use the Standard kind: " + pack.name);
            return StandardBlockCatalog.Create(pack.Read());
        }
    }
}
