using System;
using System.IO;
using System.Linq;
using System.Reflection;
using EFT.InventoryLogic;
using EFT.UI;
using UnityEngine;

namespace RealismCommonLib.ItemStats
{
    // Where an inspect row's icon comes from. Modules pick one per attribute id with
    // ItemAttributeRegistry.SetIcon; the sprite is only loaded the first time the UI asks for it.
    public sealed class IconSource
    {
        private readonly Enum? _vanillaKey;
        private readonly string? _resourcePath;
        private readonly Assembly? _assembly;
        private readonly string? _resourceName;

        private IconSource(Enum? vanillaKey, string? resourcePath, Assembly? assembly, string? resourceName)
        {
            _vanillaKey = vanillaKey;
            _resourcePath = resourcePath;
            _assembly = assembly;
            _resourceName = resourceName;
        }

        /// <summary>
        /// A vanilla icon by any key StaticIcons.GetAttributeIcon takes: EItemAttributeId, EDamageEffectType,
        /// EHealthFactorType or EStimulatorBuffType.
        /// </summary>
        public static IconSource Vanilla(Enum key)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (key is EItemAttributeId id && ItemAttributeRegistry.IsRealismId(id))
                throw new ArgumentException($"{key} is a Realism id, not a vanilla icon.", nameof(key));
            return new IconSource(key, null, null, null);
        }

        /// <summary>A sprite by Resources path, for icons no vanilla map uses, e.g. "characteristics/icons/Fold".</summary>
        public static IconSource Resource(string path)
        {
            if (string.IsNullOrEmpty(path)) throw new ArgumentException("Path is empty.", nameof(path));
            return new IconSource(null, path, null, null);
        }

        /// <summary>
        /// A PNG embedded in the given assembly (usually the calling module's), by manifest resource name or file name.
        /// Vanilla icons are about 17x17 px; the sprite uses 100 pixels per unit like them.
        /// </summary>
        public static IconSource Embedded(Assembly assembly, string resourceName)
        {
            if (assembly == null) throw new ArgumentNullException(nameof(assembly));
            if (string.IsNullOrEmpty(resourceName)) throw new ArgumentException("Resource name is empty.", nameof(resourceName));
            return new IconSource(null, null, assembly, resourceName);
        }

        internal Sprite? Load(StaticIcons icons)
        {
            if (_vanillaKey != null) return icons.GetAttributeIcon(ItemAttributeRegistry.BoxEnum(_vanillaKey));
            if (_resourcePath != null) return Resources.Load<Sprite>(_resourcePath);
            return LoadEmbedded();
        }

        private Sprite? LoadEmbedded()
        {
            string[] names = _assembly!.GetManifestResourceNames();
            string? name = names.Contains(_resourceName) ? _resourceName : names.SingleOrDefault(n => n.EndsWith("." + _resourceName, StringComparison.Ordinal));
            if (name == null) return null;

            byte[] bytes;
            using (Stream stream = _assembly.GetManifestResourceStream(name)!)
            using (var memory = new MemoryStream())
            {
                stream.CopyTo(memory);
                bytes = memory.ToArray();
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            if (!texture.LoadImage(bytes)) return null;
            texture.hideFlags = HideFlags.DontUnloadUnusedAsset;

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return sprite;
        }

        public override string ToString()
        {
            if (_vanillaKey != null) return $"Vanilla({_vanillaKey.GetType().Name}.{_vanillaKey})";
            if (_resourcePath != null) return $"Resource({_resourcePath})";
            return $"Embedded({_assembly!.GetName().Name}: {_resourceName})";
        }
    }
}
