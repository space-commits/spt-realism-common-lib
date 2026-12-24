using EFT.Animations;
using EFT;
using SPTushonka.Reflection.Patching;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using static EFT.Player;

namespace RealismCommonLib.Patches
{
    public class ShootPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(ProceduralWeaponAnimation).GetMethod("Shoot");
        }

        [PatchPostfix]
        public static void PatchPostfix(ProceduralWeaponAnimation __instance, float str)
        {
            FirearmController firearmController = __instance._firearmController;
            if (firearmController == null) return;
            Player player = firearmController._player;

            if (player != null && player.IsYourPlayer)
            {
                Plugin.FiringStateInstance.SetFiringState();
            }
        }
    }
}
