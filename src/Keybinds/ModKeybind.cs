using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP.Configuration;
using UnityEngine;

namespace RealismCommonLib.Keybinds
{
    // A mod keybind that EFT resolves together with its own bindings. Get one from ModKeybinds.Register.
    public sealed class ModKeybind
    {
        public ConfigEntry<KeyboardShortcut> Entry { get; }

        public EModBindType Type
        {
            get => _type;
            set
            {
                if (_type == value) return;
                _type = value;
                ModKeybinds.Rebuild();
            }
        }

        // Hold binds only
        public bool IsHeld { get; private set; }

        internal ModKeyCombination? Combination;

        private EModBindType _type;
        private bool _pressPending;
        private int _pressFrame;

        internal ModKeybind(ConfigEntry<KeyboardShortcut> entry, EModBindType type)
        {
            Entry = entry;
            _type = type;
        }

        // True once per press. Only valid on the frame of the press or the next one (EFT's input may update after
        // the caller), so a press made while the caller isn't checking doesn't fire later.
        public bool ConsumePress()
        {
            bool pressed = _pressPending && Time.frameCount - _pressFrame <= 1;
            _pressPending = false;
            return pressed;
        }

        // Called from inside EFT's input update, so nothing here may throw
        internal void OnDown()
        {
            IsHeld = _type == EModBindType.Hold;
            _pressPending = true;
            _pressFrame = Time.frameCount;
        }

        internal void OnUp()
        {
            IsHeld = false;
        }

        internal string Name => $"{Entry.Definition.Section} / {Entry.Definition.Key}";
    }
}
