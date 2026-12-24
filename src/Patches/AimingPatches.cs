using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System.Reflection;

namespace RealismCommonLib.Patches
{
    public class ToggleAimPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(Player.FirearmController).GetMethod("ToggleAim", BindingFlags.Public | BindingFlags.Instance);
        }

        [PatchPrefix]
        private static bool Prefix(Player.FirearmController __instance)
        {
            Player player = __instance._player;

            if (player.IsYourPlayer)
            {
                // Always allow exiting ADS; only block entering ADS
                if (__instance.IsAiming) return true;

                return Plugin.AimStateInstance.PlayerCanAim;
            }
            return true;
        }
    }

    // Every aim change of a firearm goes through this setter, forced cancels (sprint, jump, inventory, reloads, malfs)
    // included. Those never call SetAim, so patching that would miss them. PWA.IsAiming is already updated in the postfix.
    // Usable items (rangefinder) update PWA later, AimingState.Update reports those.
    // AimingChanged itself can't be patched on 5.0: it's empty, and the game shares its code with other empty methods.
    public class AimingChangedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.PropertySetter(typeof(Player.FirearmController), nameof(Player.FirearmController.IsAiming));
        }

        [PatchPostfix]
        private static void Postfix(Player.FirearmController __instance, bool value)
        {
            Player player = __instance._player;

            if (player != null && player.IsYourPlayer && Plugin.AimStateInstance != null)
            {
                Plugin.AimStateInstance.ReportAimState(value);
            }
        }
    }
}
