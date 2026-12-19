using System.Collections.Generic;
using System.IO;
using System.Linq;
using CodeCraft.Blocks.UI;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor utility that inspects serialized panel references and writes the prefab hierarchy to a local
/// report.
/// </summary>
public static class InspectPanel
{
    public static object Run()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CodeCraft/Prefabs/CodeCraftPanel.prefab");
        var view = prefab.GetComponent<CodecraftPanelView>();
        var names = new List<string>();
        var duplicates = new List<string>();
        void Visit(Transform parent, int depth)
        {
            names.Add(new string(' ', depth * 2) + parent.name);
            duplicates.AddRange(parent.Cast<Transform>().GroupBy(child => child.name)
                .Where(group => group.Count() > 1).Select(group => parent.name + "/" + group.Key));
            if (parent == view.libraryScroll.content)
            {
                names.Add(new string(' ', (depth + 1) * 2) + "(" + parent.childCount + " block templates)");
                return;
            }
            foreach (Transform child in parent) Visit(child, depth + 1);
        }
        Visit(prefab.transform, 0);
        Directory.CreateDirectory("Temp/CodeCraftReports");
        File.WriteAllLines("Temp/CodeCraftReports/maintainability-hierarchy.txt", names);
        return new
        {
            configured = view.IsConfigured,
            missingScripts = prefab.GetComponentsInChildren<MonoBehaviour>(true).Count(component => !component),
            duplicateSiblingNames = duplicates,
            editorScript = AssetDatabase.GUIDToAssetPath("ef78e5e80aca75340b0ec898d0527764"),
            themeAsset = AssetDatabase.GUIDToAssetPath("9fcd75fafedd1294db16c51543228330")
        };
    }
}
