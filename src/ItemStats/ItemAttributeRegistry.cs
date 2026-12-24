using System;
using System.Collections.Generic;
using System.Linq;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace RealismCommonLib.ItemStats
{
    // Inspect panel rows for Realism stats. Modules register providers; one Item
    // constructor postfix (ItemConstructorPatch) asks every provider for rows. Rows use the prepatched EItemAttributeId
    // members (Schema.ItemAttributeIds); their icons come from SetIcon, served by AttributeIconPatch.
    public static class ItemAttributeRegistry
    {
        private static readonly List<Func<Item, IEnumerable<ItemAttribute>?>> _providers = new List<Func<Item, IEnumerable<ItemAttribute>?>>();
        private static readonly HashSet<int> _failedProviders = new HashSet<int>();

        private static readonly HashSet<EItemAttributeId> _realismIds = new HashSet<EItemAttributeId>(Schema.ItemAttributeIds.All.Select(a => (EItemAttributeId)a.Value));
        private static readonly Dictionary<EItemAttributeId, IconSource> _iconSources = new Dictionary<EItemAttributeId, IconSource>();
        private static readonly Dictionary<EItemAttributeId, Sprite> _icons = new Dictionary<EItemAttributeId, Sprite>();
        private static readonly HashSet<EItemAttributeId> _missingIcons = new HashSet<EItemAttributeId>();

        /// <summary>
        /// Register a provider that returns rows to add to an item, or null/empty for none. Called once per item
        /// construction, so keep the check cheap; put live values in the attribute's funcs.
        /// </summary>
        public static void Register(Func<Item, IEnumerable<ItemAttribute>?> provider)
        {
            _providers.Add(provider);
        }

        /// <summary>
        /// Set the icon for one of our attribute ids. The module that owns the row picks it; one icon per id.
        /// </summary>
        public static void SetIcon(int attributeId, IconSource icon)
        {
            var id = (EItemAttributeId)attributeId;
            if (!IsRealismId(id))
            {
                Plugin.ModLogger.LogWarning($"Item attribute icon: {attributeId} isn't a Realism attribute id, ignored.");
                return;
            }
            if (_iconSources.TryGetValue(id, out IconSource existing))
            {
                Plugin.ModLogger.LogWarning($"Item attribute icon: {id} already uses {existing}, ignoring {icon}.");
                return;
            }
            _iconSources[id] = icon;
        }

        /// <summary>
        /// A compact row with a fixed English name (localisation comes later) and a live value. The tooltip shows when
        /// hovering anywhere on the row; it's read each time the row is shown.
        /// </summary>
        public static ItemAttribute CreateCompact(int attributeId, string name, Func<string> value, Func<string>? tooltip = null)
        {
            return CreateCompact(attributeId, name, value, tooltip, () => name);
        }

        private static ItemAttribute CreateCompact(int attributeId, string name, Func<string> value, Func<string>? tooltip, Func<string> displayName)
        {
            var attribute = new ItemAttribute(BoxEnum((EItemAttributeId)attributeId))
            {
                Name = name,
                DisplayNameFunc = displayName,
                Base = new Func<float>(() => 1f),
                StringValue = value,
                DisplayType = new Func<EItemAttributeDisplayType>(() => EItemAttributeDisplayType.Compact),
                LabelVariations = EItemAttributeLabelVariations.None,
            };
            // FullStringValue, not Tooltip: the panel shows it on hovering the whole row (as vanilla's "Limited discard"
            // does); Tooltip only hovers the value text, which some of our rows leave empty.
            if (tooltip != null) attribute.FullStringValue = tooltip;
            return attribute;
        }

        /// <summary>The row's locale key, vanilla's form: "EItemAttributeId/&lt;Member&gt;". Tooltip and value keys extend it.</summary>
        public static string LocaleKey(int attributeId)
        {
            // The interop enum doesn't have our members, so our names come from the schema
            string? name = Schema.ItemAttributeIds.All.FirstOrDefault(a => a.Value == attributeId).Name;
            return $"{nameof(EItemAttributeId)}/{name ?? ((EItemAttributeId)attributeId).ToString()}";
        }

        internal static Il2CppSystem.Enum BoxEnum(Enum value) =>
            Il2CppSystem.Enum.ToObject(Il2CppType.From(value.GetType()), Convert.ToInt64(value)).Cast<Il2CppSystem.Enum>();

        /// <summary>
        /// A compact row whose text comes from locale keys (RealismLocales): the name from LocaleKey(id), and value and
        /// tooltip funcs that return keys. Keys resolve when the row is shown, so the text follows the game language.
        /// An empty value key shows no value.
        /// </summary>
        public static ItemAttribute CreateLocalizedCompact(int attributeId, Func<string> valueKey, Func<string>? tooltipKey = null)
        {
            string nameKey = LocaleKey(attributeId);
            return CreateCompact(attributeId, nameKey, () => valueKey().Localized(), tooltipKey != null ? () => tooltipKey().Localized() : null, () => nameKey.Localized());
        }

        internal static bool IsRealismId(EItemAttributeId id) => _realismIds.Contains(id);

        // True for our ids, with the sprite or null (no icon). False for vanilla ids, which EFT handles.
        internal static bool TryGetIcon(StaticIcons icons, EItemAttributeId id, out Sprite? sprite)
        {
            sprite = null;
            if (!IsRealismId(id)) return false;
            if (_icons.TryGetValue(id, out Sprite cached) && cached != null)
            {
                sprite = cached;
                return true;
            }
            if (_missingIcons.Contains(id)) return true;

            if (!_iconSources.TryGetValue(id, out IconSource source))
            {
                Plugin.ModLogger.LogWarning($"Item attribute icon: no icon set for {id}.");
            }
            else
            {
                try
                {
                    sprite = source.Load(icons);
                }
                catch (Exception ex)
                {
                    Plugin.ModLogger.LogError($"Item attribute icon: loading {source} for {id} failed: {ex}");
                }
                if (sprite == null) Plugin.ModLogger.LogWarning($"Item attribute icon: {source} for {id} didn't load.");
            }

            if (sprite != null) _icons[id] = sprite;
            else _missingIcons.Add(id); // warn once, show no icon
            return true;
        }

        internal static void AddTo(Item item)
        {
            for (int i = 0; i < _providers.Count; i++)
            {
                try
                {
                    IEnumerable<ItemAttribute>? rows = _providers[i](item);
                    if (rows == null) continue;
                    foreach (ItemAttribute row in rows) item.Attributes.Add(row);
                }
                catch (Exception ex)
                {
                    // one report per provider, items are built in bulk
                    if (_failedProviders.Add(i)) Plugin.ModLogger.LogError($"Item attribute provider {i} failed on {item.TemplateId}: {ex}");
                }
            }
        }
    }
}
