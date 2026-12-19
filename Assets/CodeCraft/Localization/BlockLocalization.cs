using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Loads the selected Unity string table and notifies open editors when they can remeasure translated
    /// blocks.
    /// </summary>
    public static class BlockLocalization
    {
        public const string TableName = "NativeBlocks";
        static StringTable table;
        static bool initialized;
        static int request;
        public static Locale CurrentLocale { get; private set; }
        public static int Revision { get; private set; }
        public static bool IsReady => Revision > 0;

        public static event Action Changed;

        public static string Get(string key, string fallback)
        {
            var translated = table?.GetEntry(key)?.Value;
            return string.IsNullOrWhiteSpace(translated) ? fallback : translated;
        }

        public static string Chrome(string text) => Get("ui." + text, text);
        public static string Option(string text) => Get("option." + text, text);
        public static void Initialize()
        {
            if (initialized)
                return;
            initialized = true;
            LocalizationSettings.SelectedLocaleChanged += Load;
            int version = request;
            var operation = LocalizationSettings.SelectedLocaleAsync;
            if (operation.IsDone)
                Load(operation.Result);
            else
                operation.Completed += loaded =>
                {
                    if (initialized && request == version)
                        Load(loaded.Result);
                };
        }

        static void Load(Locale locale)
        {
            int version = ++request;
            if (locale == null)
            {
                SetTable(null, null);
                return;
            }
            var operation = LocalizationSettings.StringDatabase.GetTableAsync(TableName, locale);
            void Apply(AsyncOperationHandle<StringTable> loaded)
            {
                if (version == request && initialized)
                    SetTable(locale, loaded.Status == AsyncOperationStatus.Succeeded ? loaded.Result : null);
            }

            if (operation.IsDone)
                Apply(operation);
            else
                operation.Completed += Apply;
        }

        static void SetTable(Locale locale, StringTable result)
        {
            if (IsReady && CurrentLocale == locale && table == result) return;
            if (!result)
                Debug.LogWarning($"[CodeCraft] Could not load {TableName}. Using default block labels.");
            CurrentLocale = locale;
            table = result;
            Revision++;
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            if (initialized)
                LocalizationSettings.SelectedLocaleChanged -= Load;
            initialized = false;
            CurrentLocale = null;
            table = null;
            Changed = null;
            Revision = 0;
            request++;
        }
    }
}
