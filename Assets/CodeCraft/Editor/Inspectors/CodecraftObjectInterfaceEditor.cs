using System;
using System.Collections.Generic;
using System.Linq;
using CodeCraft.Blocks.UI;
using UnityEditor;
using UnityEngine;

namespace CodeCraft.Blocks.Editor
{
    /// <summary>
    /// Custom Inspector for CodecraftObjectInterface. It reads the GameManager catalog to offer a
    /// per-panel block selection.
    /// </summary>
    [CustomEditor(typeof(CodecraftObjectInterface))]
    public class CodecraftObjectInterfaceEditor : UnityEditor.Editor
    {
        readonly HashSet<string> expanded = new HashSet<string>();
        BlockDefinition[] blocks;
        string error;
        bool preview;

        void OnEnable()
        {
            EditorApplication.projectChanged += Refresh;
            Undo.undoRedoPerformed += Refresh;
        }

        void OnDisable()
        {
            EditorApplication.projectChanged -= Refresh;
            Undo.undoRedoPerformed -= Refresh;
        }

        void Refresh()
        {
            blocks = null;
            error = null;
            Repaint();
        }

        void LoadBlocks()
        {
            try
            {
                var settings = UnityEngine.Object.FindAnyObjectByType<CodecraftSettings>();
                preview = !settings;
                if (settings)
                {
                    blocks = settings.CreateBlockCatalog().Library.ToArray();
                    return;
                }

                // A prefab can be edited without a GameManager in the open scene.
                var custom = BlockRegistryGenerator.FindPacks()
                    .Where(pack => pack && pack.kind == BlockPackKind.Custom)
                    .SelectMany(pack => pack.Read()).Where(d => !d.hiddenFromLibrary);
                blocks = BlockPackAsset.CreateStandardCatalog().Library.Concat(custom)
                    .GroupBy(d => d.type).Select(group => group.First()).ToArray();
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var useSelection = serializedObject.FindProperty(nameof(CodecraftObjectInterface.useCustomBlockSelection));
            var types = serializedObject.FindProperty(nameof(CodecraftObjectInterface.enabledBlockTypes));
            DrawPropertiesExcluding(serializedObject, useSelection.name, types.name);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Block Library", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                var row = EditorGUILayout.GetControlRect();
                var label = new GUIContent(useSelection.displayName, useSelection.tooltip);
                using (new EditorGUI.PropertyScope(row, label, useSelection))
                    useSelection.boolValue = EditorGUI.ToggleLeft(row, label, useSelection.boolValue);
                if (useSelection.boolValue)
                    DrawSelection(types);
            }
            serializedObject.ApplyModifiedProperties();
        }

        void DrawSelection(SerializedProperty types)
        {
            if (blocks == null && error == null) LoadBlocks();
            if (error != null)
            {
                EditorGUILayout.HelpBox(error, MessageType.Error);
                if (GUILayout.Button("Reload Block Packs")) Refresh();
                return;
            }
            if (preview)
                EditorGUILayout.HelpBox("Previewing project packs. At runtime only packs on GameManager are available.", MessageType.Info);

            var selected = new HashSet<string>();
            for (int i = 0; i < types.arraySize; i++)
                selected.Add(types.GetArrayElementAtIndex(i).stringValue);

            int count = blocks.Count(d => selected.Contains(d.type));
            var row = EditorGUILayout.GetControlRect();
            var summary = new GUIContent($"Visible blocks  {count} / {blocks.Length}");
            using (new EditorGUI.PropertyScope(row, summary, types))
                EditorGUI.LabelField(row, summary);

            bool changed = false;
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Select All"))
                {
                    selected.UnionWith(blocks.Select(d => d.type));
                    changed = true;
                }
                if (GUILayout.Button("Deselect All"))
                {
                    selected.Clear();
                    changed = true;
                }
            }

            foreach (var group in blocks.GroupBy(d => d.category))
            {
                int total = group.Count();
                int enabled = group.Count(d => selected.Contains(d.type));
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUI.showMixedValue = enabled > 0 && enabled < total;
                    bool check = EditorGUILayout.Toggle(enabled == total, GUILayout.Width(18));
                    EditorGUI.showMixedValue = false;
                    if (check != (enabled == total))
                    {
                        foreach (var block in group)
                            SetSelected(selected, block.type, check);
                        changed = true;
                    }

                    bool open = EditorGUILayout.Foldout(expanded.Contains(group.Key), $"{group.Key}  ({enabled}/{total})", true);
                    SetSelected(expanded, group.Key, open);
                }
                if (!expanded.Contains(group.Key)) continue;

                using (new EditorGUI.IndentLevelScope())
                {
                    foreach (var block in group)
                    {
                        var label = new GUIContent(string.IsNullOrEmpty(block.label) ? block.type : block.label, block.type);
                        bool check = EditorGUILayout.ToggleLeft(label, selected.Contains(block.type));
                        changed |= SetSelected(selected, block.type, check);
                    }
                }
            }

            if (!changed) return;
            // Preserve IDs from packs that may only be available in a different scene.
            types.arraySize = selected.Count;
            int index = 0;
            foreach (var id in selected.OrderBy(id => id, StringComparer.Ordinal))
                types.GetArrayElementAtIndex(index++).stringValue = id;
        }

        static bool SetSelected(HashSet<string> set, string id, bool value)
            => value ? set.Add(id) : set.Remove(id);
    }
}
