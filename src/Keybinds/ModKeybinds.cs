using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP.Configuration;
using EFT.InputSystem;
using SPTushonka.Reflection.Il2Cpp;
using UnityEngine;

namespace RealismCommonLib.Keybinds
{
    // Puts mod keybinds into EFT's input list, so mod and vanilla chords are resolved together by EFT's rule:
    // the chord with more keys wins the shared keys. Mod chords have no special priority and sort after vanilla
    // chords of the same size, so EFT's bindings win ties. Identical chords both fire, as in vanilla.
    // One exception: blind fire never takes Alt from a mod chord, as with vanilla's Alt actions.
    public static class ModKeybinds
    {
        private static readonly List<ModKeybind> _binds = new List<ModKeybind>();
        private static InputPreset? _preset;

        public static ModKeybind Register(ConfigEntry<KeyboardShortcut> entry, EModBindType type)
        {
            var bind = new ModKeybind(entry, type);
            _binds.Add(bind);
            entry.SettingChanged += OnSettingChanged;
            Rebuild();
            return bind;
        }

        // Same keys, in any order. Unbound shortcuts never match.
        public static bool SameChord(KeyboardShortcut a, KeyboardShortcut b)
        {
            if (a.MainKey == KeyCode.None || b.MainKey == KeyCode.None) return false;

            var aKeys = new HashSet<KeyCode>(a.Modifiers) { a.MainKey };
            return aKeys.SetEquals(b.Modifiers.Append(b.MainKey));
        }

        public static void Unregister(ModKeybind bind)
        {
            if (!_binds.Remove(bind)) return;

            bind.Combination?.ReleaseKeys();
            bind.Combination = null;
            bind.OnUp();

            if (_binds.All(b => b.Entry != bind.Entry))
                bind.Entry.SettingChanged -= OnSettingChanged;

            Rebuild();
        }

        // Called by ModKeybindRebuildPatch after EFT rebuilds its list
        internal static void OnPresetRebuilt(InputPreset preset)
        {
            _preset = preset;
            Rebuild();
        }

        private static void OnSettingChanged(object sender, EventArgs args)
        {
            Rebuild();
        }

        internal static void Rebuild()
        {
            // Plugins can register before EFT creates its input manager. The patch catches the first build then.
            _preset ??= InputManager._currentPreset;
            InputPreset? preset = _preset;
            if (preset?._workingKeyCombinations == null) return;

            try
            {
                RebuildInto(preset);
            }
            catch (Exception ex)
            {
                Plugin.ModLogger.LogError($"Mod keybinds weren't added to EFT's input: {ex}");
            }
        }

        private static void RebuildInto(InputPreset preset)
        {
            var updateInputs = new List<IInputUpdater>();
            if (preset._updateInputs != null) updateInputs.AddRange(preset._updateInputs);
            var known = new HashSet<IInputUpdater>(updateInputs);
            var modCombinations = new List<InputCombination>();

            foreach (ModKeybind bind in _binds)
            {
                if (bind.Combination != null)
                {
                    bind.Combination.ReleaseKeys();
                    bind.Combination = null;
                    bind.OnUp();
                }

                KeyboardShortcut shortcut = bind.Entry.Value;
                if (shortcut.MainKey == KeyCode.None) continue;

                var keys = new List<IGameKey>();
                foreach (KeyCode keyCode in new[] { shortcut.MainKey }.Concat(shortcut.Modifiers).Distinct())
                {
                    InputKey key = InputKey.GetKey(keyCode); // pooled, so it's the same key object vanilla chords use
                    keys.Add(key);

                    // Keys outside EFT's list never update
                    if (known.Add(key)) updateInputs.Add(key);
                }

                var combination = new ModKeyCombination(bind);
                combination.UpdateInput(keys.ToIl2CppList(), bind.Type == EModBindType.Press ? EPressType.Press : EPressType.Continuous);
                bind.Combination = combination;
                modCombinations.Add(combination);
            }

            // Same order EFT builds: largest chord first. The sort is stable, so vanilla keeps its own order
            // and mod chords land after vanilla ones of the same size.
            InputCombination[] working = preset._workingKeyCombinations
                .Where(c => c is not ModKeyCombination)
                .Concat(modCombinations)
                .OrderByDescending(c => c.GetInputCount())
                .ToArray();

            for (int i = 0; i < working.Length; i++)
                working[i].Order = i;

            preset._workingKeyCombinations = working;
            preset._updateInputs = updateInputs.ToArray();

            LogIdenticalChords(working, modCombinations);
        }

        // EFT never blocks identical chords against each other, so both actions fire
        private static void LogIdenticalChords(InputCombination[] working, List<InputCombination> modCombinations)
        {
            foreach (ModKeyCombination mod in modCombinations.Cast<ModKeyCombination>())
            {
                HashSet<KeyCode> modKeys = KeyCodes(mod)!;

                foreach (InputCombination other in working)
                {
                    if (other == mod || other is not InputKeyCombination otherCombination) continue;

                    // Report each pair of mod binds once
                    if (other is ModKeyCombination otherMod && otherMod.Order < mod.Order) continue;

                    HashSet<KeyCode>? otherKeys = KeyCodes(otherCombination);
                    if (otherKeys == null || !otherKeys.SetEquals(modKeys)) continue;

                    string otherName = other is ModKeyCombination m ? m.Bind.Name : otherCombination.GameKey.ToString();
                    Plugin.ModLogger.LogWarning($"Keybind '{mod.Bind.Name}' uses the same keys as '{otherName}'. Both will fire, as with two identical EFT bindings.");
                }
            }
        }

        // Null for wheel chords, which aren't keys only
        private static HashSet<KeyCode>? KeyCodes(InputKeyCombination combination)
        {
            var keys = new HashSet<KeyCode>();
            foreach (IGameKey key in combination.InputKeys)
            {
                if (key is not InputKey inputKey) return null;
                keys.Add(inputKey.Key);
            }
            return keys;
        }
    }
}
