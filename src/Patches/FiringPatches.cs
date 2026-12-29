using EFT.Animations;
using EFT;
using HarmonyLib;
using RealismCommonLib.ModifierHandlers;
using SPT.Reflection.Patching;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using static EFT.Player;

namespace RealismCommonLib.Patches
{
    public class ShootPatch : ModulePatch
    {
        private static  FieldInfo _fcField;
        private static FieldInfo _playerField;

        protected override MethodBase GetTargetMethod()
        {
            _fcField = AccessTools.Field(typeof(ProceduralWeaponAnimation), "_firearmController");
            _playerField = AccessTools.Field(typeof(FirearmController), "_player");
            return typeof(ProceduralWeaponAnimation).GetMethod("Shoot");
        }

        [PatchPrefix]
        private static void PatchPrefix(ProceduralWeaponAnimation __instance, ref float str)
        {
            if (IsLocalPlayer(__instance))
                str = StatModifiers.RecoilStrength.Apply(str);
        }

        [PatchPostfix]
        public static void PatchPostfix(ProceduralWeaponAnimation __instance)
        {
            if (IsLocalPlayer(__instance))
                Plugin.FiringStateInstance.SetFiringState();
        }

        private static bool IsLocalPlayer(ProceduralWeaponAnimation pwa)
        {
            FirearmController firearmController = (FirearmController)_fcField.GetValue(pwa);
            if (firearmController == null) return false;

            Player player = (Player)_playerField.GetValue(firearmController);
            return player != null && player.IsYourPlayer;
        }
    }
}
