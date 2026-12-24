using System.Reflection;
using EFT.InputSystem;
using HarmonyLib;
using RealismCommonLib.Keybinds;
using SPTushonka.Reflection.Patching;

namespace RealismCommonLib.Patches
{
    // EFT rebuilds its input list from scratch on start and on every binding change, which drops the mod keybinds
    public class ModKeybindRebuildPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(InputPreset), nameof(InputPreset.UpdateBindings));
        }

        [PatchPostfix]
        private static void PatchPostfix(InputPreset __instance)
        {
            ModKeybinds.OnPresetRebuilt(__instance);
        }
    }
}
