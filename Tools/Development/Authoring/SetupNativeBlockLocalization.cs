using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CodeCraft.Blocks.UI;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

/// <summary>
/// Editor utility that configures the NativeBlocks collection and checks its locale tables for missing
/// translations.
/// </summary>
public static class SetupNativeBlockLocalization
{
    public static object Create()
    {
        const string folder = "Assets/CodeCraft/Localization";
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
        if (!settings)
        {
            settings = ScriptableObject.CreateInstance<LocalizationSettings>();
            AssetDatabase.CreateAsset(settings, folder + "/LocalizationSettings.asset");
            LocalizationEditorSettings.ActiveLocalizationSettings = settings;
        }

        var locales = new List<Locale>();
        foreach (string code in new[]{"en", "ko"})
        {
            var locale = LocalizationEditorSettings.GetLocales().FirstOrDefault(l => l.Identifier.Code == code);
            if (!locale)
            {
                locale = Locale.CreateLocale(code);
                AssetDatabase.CreateAsset(locale, folder + "/" + code + ".asset");
                LocalizationEditorSettings.AddLocale(locale);
            }

            locales.Add(locale);
        }

        // This studio should start in English regardless of the OS language.
        LocalizationSettings.StartupLocaleSelectors.RemoveAll(s => s is SpecificLocaleSelector);
        LocalizationSettings.StartupLocaleSelectors.Insert(0, new SpecificLocaleSelector{LocaleId = new LocaleIdentifier("en")});
        LocalizationSettings.ProjectLocale = locales[0];
        LocalizationSettings.SelectedLocale = locales[0];
        EditorUtility.SetDirty(settings);
        var collection = LocalizationEditorSettings.GetStringTableCollection(BlockLocalization.TableName) ?? LocalizationEditorSettings.CreateStringTableCollection(BlockLocalization.TableName, folder, locales);
        // Translation entries are authored directly in Unity's Localization Tables window.
        collection.SetPreloadTableFlag(true);
        EditorUtility.SetDirty(collection.SharedData);
        EditorUtility.SetDirty(collection);
        LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(null, collection);
        AssetDatabase.SaveAssets();
        return Check();
    }

    public static object Check()
    {
        var gaps = new List<string>();
        int count = 0;
        foreach (var col in LocalizationEditorSettings.GetStringTableCollections())
            foreach (var key in col.SharedData.Entries)
                foreach (var table in col.StringTables)
                {
                    count++;
                    if (string.IsNullOrWhiteSpace(table.GetEntry(key.Id)?.Value))
                        gaps.Add(col.TableCollectionName + " / " + table.LocaleIdentifier.Code + " / " + key.Key);
                }

        var result = new
        {
        status = count == 0 ? "INCONCLUSIVE" : gaps.Count == 0 ? "COMPLETE" : "GAPS", checkedEntries = count, gaps, locales = LocalizationEditorSettings.GetLocales().Select(l => l.Identifier.Code).ToArray(), startup = LocalizationSettings.StartupLocaleSelectors.Select(s => s.GetType().Name).ToArray()}

        ;
        Directory.CreateDirectory("Temp/CodeCraftReports");
        File.WriteAllText("Temp/CodeCraftReports/localization-completeness.json", JsonConvert.SerializeObject(result, Formatting.Indented));
        return result;
    }

    public static object BuildContent()
    {
        UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.BuildPlayerContent(out var result);
        if (!string.IsNullOrEmpty(result.Error))
            throw new InvalidOperationException(result.Error);
        return new
        {
        result.OutputPath, result.Duration
        }

        ;
    }
}
