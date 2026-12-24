using EFT;
using EFT.Animations;
using EFT.InventoryLogic;
using RealismCommonLib.Events;
using SPTushonka.Reflection.Patching;
using System.Reflection;
using UnityEngine;
using static EFT.Player;

namespace RealismCommonLib.Patches
{
    public class UpdateWeaponVariablesPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(EFT.Animations.ProceduralWeaponAnimation).GetMethod("UpdateWeaponVariables", BindingFlags.Instance | BindingFlags.Public);
        }

        [PatchPostfix]
        private static void PatchPostfix(EFT.Animations.ProceduralWeaponAnimation __instance)
        {
            FirearmController firearmController = __instance._firearmController;
            if (firearmController == null) return;
            Player player = firearmController._player;
            if (player != null && player.IsYourPlayer && player.MovementContext.CurrentState.Name != EPlayerState.Stationary)
            {
                PWAEvents.RaiseOnUpdateWeaponVariables(firearmController);
            }
        }
    }

    public class PwaWeaponParamsPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(EFT.Animations.ProceduralWeaponAnimation).GetMethod("OnAimOrPoseChanged", BindingFlags.Instance | BindingFlags.Public);
        }

        [PatchPostfix]
        private static void PatchPostfix(EFT.Animations.ProceduralWeaponAnimation __instance)
        {
            FirearmController firearmController = __instance._firearmController;
            if (firearmController == null) return;
            Player player = firearmController._player;

            if (player != null && player.IsYourPlayer && player.MovementContext.CurrentState.Name != EPlayerState.Stationary)
            {
                Weapon weapon = firearmController.Weapon;
                if (weapon != null)
                {
                    PWAEvents.RaiseOnUpdateWeaponVariables(firearmController);
                }
            }
        }
    }
}
