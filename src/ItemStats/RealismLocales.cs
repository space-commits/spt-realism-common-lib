using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using EFT;

namespace RealismCommonLib.ItemStats
{
    // Module-owned text merged into EFT's own locale tables. Modules embed
    // Locales/<lang>.json (flat key -> text) and call AddEmbedded. Every EFT language gets our keys it's missing, from
    // that language's file, else English. Keys the server already sent are left alone, so server-side text overrides ours.
    public static class RealismLocales
    {
        public const string FallbackLanguage = "en";
        private const string ResourceFolder = "Locales.";
        private const string ResourceExtension = ".json";

        private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };

        // language -> key -> text
        private static readonly Dictionary<string, Dictionary<string, string>> _tables = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        // key -> module that supplied it, for duplicate warnings and the debug dump
        private static readonly Dictionary<string, string> _keyOwners = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        // key -> key whose text it copies
        private static readonly Dictionary<string, string> _aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Load every embedded resource named "Locales.&lt;lang&gt;.json" (any namespace prefix) from the assembly. Call
        /// once, e.g. in the plugin's Awake. A key another module already supplied for that language is ignored.
        /// </summary>
        public static void AddEmbedded(Assembly assembly)
        {
            string module = assembly.GetName().Name;
            foreach (string resource in assembly.GetManifestResourceNames())
            {
                string? language = LanguageOf(resource);
                if (language == null) continue;

                Dictionary<string, string>? entries;
                try
                {
                    using Stream stream = assembly.GetManifestResourceStream(resource)!;
                    entries = JsonSerializer.Deserialize<Dictionary<string, string>>(stream, _jsonOptions);
                }
                catch (Exception ex)
                {
                    Plugin.ModLogger.LogError($"Locales: reading {resource} from {module} failed: {ex.Message}");
                    continue;
                }
                if (entries == null) continue;

                if (!_tables.TryGetValue(language, out var table))
                    _tables[language] = table = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                foreach (KeyValuePair<string, string> entry in entries)
                {
                    if (table.ContainsKey(entry.Key))
                    {
                        Plugin.ModLogger.LogWarning($"Locales: {module} {language} key \"{entry.Key}\" is already supplied by {OwnerOf(entry.Key)}, ignored.");
                        continue;
                    }
                    table[entry.Key] = entry.Value;
                    if (!_keyOwners.ContainsKey(entry.Key)) _keyOwners[entry.Key] = module;
                }
            }

            FillLoaded();
        }

        /// <summary>
        /// Give <paramref name="key"/> the text of an existing key (usually vanilla) in every language that's missing it,
        /// e.g. a new type's label that should read like its vanilla counterpart. Free in every EFT language.
        /// </summary>
        public static void AddAlias(string key, string sourceKey)
        {
            if (_aliases.ContainsKey(key))
            {
                Plugin.ModLogger.LogWarning($"Locales: alias \"{key}\" is already set, ignored.");
                return;
            }
            _aliases[key] = sourceKey;
            FillLoaded();
        }

        // Languages EFT loaded before a module registered. Read the field so we never create the manager early.
        private static void FillLoaded()
        {
            LocalizationManager? manager = LocalizationManager._instance;
            if (manager == null) return;
            foreach (var loaded in manager._locales)
                Fill(loaded.Key, loaded.Value);
        }

        /// <summary>The text for a key in the current language (EFT's own lookup; a missing key returns the key).</summary>
        public static string Text(string key) => key.Localized();

        // Called after every EFT locale load (LocaleUpdatePatch).
        internal static void Fill(string language, EFT.Locale locale)
        {
            if (_tables.TryGetValue(language, out var own))
                foreach (KeyValuePair<string, string> entry in own) AddMissing(locale, entry.Key, entry.Value);

            if (!language.Equals(FallbackLanguage, StringComparison.OrdinalIgnoreCase) && _tables.TryGetValue(FallbackLanguage, out var fallback))
                foreach (KeyValuePair<string, string> entry in fallback) AddMissing(locale, entry.Key, entry.Value);

            // A partial load may not have the source key yet; a later load fills it.
            foreach (KeyValuePair<string, string> alias in _aliases)
                if (!locale.ContainsKey(alias.Key) && locale.TryGetValue(alias.Value, out string text)) locale[alias.Key] = text;
        }

        private static void AddMissing(EFT.Locale locale, string key, string text)
        {
            if (!locale.ContainsKey(key)) locale[key] = text;
        }

        internal static string OwnerOf(string key) => _keyOwners.TryGetValue(key, out string owner) ? owner : "?";

        internal static IEnumerable<string> AllKeys => _keyOwners.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase);

        internal static bool TryGetOwn(string language, string key, out string text)
        {
            text = string.Empty;
            return _tables.TryGetValue(language, out var table) && table.TryGetValue(key, out text);
        }

        // "Locales.en.json" or "Some.Namespace.Locales.es-mx.json" -> "en" / "es-mx"
        private static string? LanguageOf(string resource)
        {
            if (!resource.EndsWith(ResourceExtension, StringComparison.OrdinalIgnoreCase)) return null;

            int start;
            if (resource.StartsWith(ResourceFolder, StringComparison.OrdinalIgnoreCase)) start = ResourceFolder.Length;
            else
            {
                int at = resource.LastIndexOf("." + ResourceFolder, StringComparison.OrdinalIgnoreCase);
                if (at < 0) return null;
                start = at + 1 + ResourceFolder.Length;
            }

            int length = resource.Length - start - ResourceExtension.Length;
            if (length <= 0) return null;
            string language = resource.Substring(start, length);
            return language.Contains('.') ? null : language;
        }
    }
}
