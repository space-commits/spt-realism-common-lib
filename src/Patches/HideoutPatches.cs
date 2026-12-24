using Comfort.Common;
using EFT.Hideout;
using HarmonyLib;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Patching;
using System;
using System.Linq;
using System.Reflection;

namespace RealismCommonLib.Patches
{
    // Dev tool: client-only hideout power with no fuel, using EFT's own EnergyController.SetInfinityGeneration.
    // The server still drains its saved fuel and crafts at its own speed, so this only changes what the client sees.
    public class InfiniteHideoutPowerPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(EnergyController), nameof(EnergyController.Update));
        }

        // EFT calls SetInfinityGeneration(IsGuest) on every hideout entry, which is false for your own hideout. Its callers
        // have their own copy of that method, so it can't be patched. Turn it back on before the next fuel update instead.
        [PatchPrefix]
        private static void PatchPrefix(EnergyController __instance)
        {
            if (PluginConfig.InfiniteHideoutPower.Value && !__instance.IsInfinityGeneration) __instance.SetInfinityGeneration(true);
        }

        public static void OnSettingChanged(object sender, EventArgs e)
        {
            if (!Singleton<EnergyController>.Instantiated) return;

            EnergyController energy = Singleton<EnergyController>.Instance;
            bool isOn = PluginConfig.InfiniteHideoutPower.Value;
            energy.SetInfinityGeneration(isOn);
            if (isOn) return;

            // While infinite, EFT ignores power button presses in its own switched state, so resync it from the generator.
            GeneratorBehaviour? generator = energy._generators.ToManagedList().OfType<GeneratorBehaviour>().FirstOrDefault();
            if (generator != null) energy.SetSwitchedStatus(generator.SwitchedOn);
        }
    }
}
