using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using EFT.InventoryLogic;
using SPTushonka.Common.Http;

namespace RealismCommonLib.ItemStats
{
    // The Realism item stats the server mod writes into each item's _props. The game's template classes are native, so
    // they can't get extra fields and the game drops the keys. We read them from the same /client/items response instead.
    // Read them through the properties in RealismTemplateProperties.
    internal static class TemplateStats
    {
        public const string AllowAds = "RealismAllowADS";
        public const string GunHasShoulderContact = "RealismGunHasShoulderContact";
        public const string WeaponAllowAds = "RealismWeaponAllowADS";
        public const string StockAllowAds = "RealismStockAllowADS";
        public const string StockKind = "RealismStockKind";

        private const string ItemsRoute = "/client/items";
        private const int MaxWaitMs = 30000;

        private static readonly string[] _names = { AllowAds, GunHasShoulderContact, WeaponAllowAds, StockAllowAds, StockKind };
        private static readonly Dictionary<string, Dictionary<string, int>> _empty = new Dictionary<string, Dictionary<string, int>>();

        private static Task<Dictionary<string, Dictionary<string, int>>>? _loading;
        private static Dictionary<string, Dictionary<string, int>>? _stats;

        // Off the main thread, as the response is tens of MB. Touches no game objects.
        internal static void BeginLoad()
        {
            _loading ??= Task.Run(LoadAsync);
        }

        internal static bool Get(ItemTemplate template, string name, bool defaultValue) => Get(template, name, defaultValue ? 1 : 0) != 0;

        internal static int Get(ItemTemplate template, string name, int defaultValue)
        {
            Dictionary<string, Dictionary<string, int>> stats = _stats ??= WaitForLoad();
            if (stats.Count == 0) return defaultValue;
            return stats.TryGetValue(template.StringId, out var values) && values.TryGetValue(name, out int value) ? value : defaultValue;
        }

        // Done long before the first item is built, so this normally doesn't wait.
        private static Dictionary<string, Dictionary<string, int>> WaitForLoad()
        {
            BeginLoad();
            if (_loading!.Wait(MaxWaitMs)) return _loading.Result;

            Plugin.ModLogger.LogError($"Item stats: {ItemsRoute} took over {MaxWaitMs / 1000} s, every Realism item stat uses its default.");
            return _empty;
        }

        private static async Task<Dictionary<string, Dictionary<string, int>>> LoadAsync()
        {
            try
            {
                byte[] response = await RequestHandler.GetDataAsync(ItemsRoute).ConfigureAwait(false);
                Dictionary<string, Dictionary<string, int>> stats = Parse(response);
                if (stats.Count == 0)
                    Plugin.ModLogger.LogWarning("Item stats: the server sent none, so every item uses the defaults. Is spt-realism-common-lib-server installed?");
                else
                    Plugin.ModLogger.LogInfo($"Item stats: loaded for {stats.Count} item(s).");
                return stats;
            }
            catch (Exception ex)
            {
                Plugin.ModLogger.LogError($"Item stats: reading {ItemsRoute} failed, every item uses the defaults: {ex}");
                return _empty;
            }
        }

        // { "err": 0, "data": { "<item id>": { "_props": { "RealismAllowADS": false, ... } } } }
        internal static Dictionary<string, Dictionary<string, int>> Parse(ReadOnlySpan<byte> json)
        {
            var stats = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
            var reader = new Utf8JsonReader(json);

            reader.Read();
            while (NextProperty(ref reader))
            {
                if (!EnterObject(ref reader, "data"u8)) continue;
                while (NextProperty(ref reader))
                {
                    string id = reader.GetString()!;
                    reader.Read();
                    if (reader.TokenType != JsonTokenType.StartObject)
                    {
                        reader.Skip();
                        continue;
                    }

                    while (NextProperty(ref reader))
                    {
                        if (!EnterObject(ref reader, "_props"u8)) continue;
                        while (NextProperty(ref reader)) ReadStat(ref reader, id, stats);
                    }
                }
            }
            return stats;
        }

        private static void ReadStat(ref Utf8JsonReader reader, string id, Dictionary<string, Dictionary<string, int>> stats)
        {
            string? name = null;
            if (reader.ValueTextEquals(_names[0]) || reader.ValueTextEquals(_names[1]) || reader.ValueTextEquals(_names[2])
                || reader.ValueTextEquals(_names[3]) || reader.ValueTextEquals(_names[4]))
                name = reader.GetString();

            reader.Read();
            int value;
            switch (reader.TokenType)
            {
                case JsonTokenType.True: value = 1; break;
                case JsonTokenType.False: value = 0; break;
                case JsonTokenType.Number when reader.TryGetInt32(out int number): value = number; break;
                default:
                    reader.Skip();
                    return;
            }
            if (name == null) return;

            if (!stats.TryGetValue(id, out var values)) stats[id] = values = new Dictionary<string, int>(StringComparer.Ordinal);
            values[name] = value;
        }

        // Moves to the next property name of the current object. False at its end.
        private static bool NextProperty(ref Utf8JsonReader reader) => reader.Read() && reader.TokenType == JsonTokenType.PropertyName;

        // On a property name: steps into its value if it has this name and is an object, else skips the value.
        private static bool EnterObject(ref Utf8JsonReader reader, ReadOnlySpan<byte> name)
        {
            bool matches = reader.ValueTextEquals(name);
            reader.Read();
            if (matches && reader.TokenType == JsonTokenType.StartObject) return true;
            reader.Skip();
            return false;
        }
    }

    /// <summary>
    /// The Realism stats of an item template, used like its own properties: <c>item.Template.RealismAllowADS</c>.
    /// On SPT 4.1 these were fields the prepatcher added. An item the server sent no value for has the default.
    /// </summary>
    public static class RealismTemplateProperties
    {
        extension(ItemTemplate template)
        {
            public bool RealismAllowADS => TemplateStats.Get(template, TemplateStats.AllowAds, true);
        }

        extension(WeaponTemplate template)
        {
            public bool RealismGunHasShoulderContact => TemplateStats.Get(template, TemplateStats.GunHasShoulderContact, true);

            public bool RealismWeaponAllowADS => TemplateStats.Get(template, TemplateStats.WeaponAllowAds, true);
        }

        extension(ModTemplate template)
        {
            public bool RealismStockAllowADS => TemplateStats.Get(template, TemplateStats.StockAllowAds, false);

            /// <summary>A <see cref="Schema.StockKind"/>.</summary>
            public int RealismStockKind => TemplateStats.Get(template, TemplateStats.StockKind, (int)Schema.StockKind.None);
        }
    }
}
