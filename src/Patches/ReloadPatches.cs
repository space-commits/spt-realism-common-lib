using Comfort.Common;
using EFT;
using HarmonyLib;
using RealismCommonLib.StateControllers.InstanceState;
using RealismCommonLib.Events;
using RealismCommonLib.ModifierHandlers;
using SPT.Reflection.Patching;
using System;
using System.Reflection;
using UnityEngine;
using static EFT.Player;
using static RealismCommonLib.Plugin;
using WeaponStatSubclass = EFT.Player.FirearmController.PullOutMagOperation;
using WeaponEventHandlerClass = EFT.Player.FirearmController.InsertMagResult;
using MagReloadClass = EFT.Player.FirearmController.InsertMagOperation;

namespace RealismCommonLib.Patches
{
    public class SetAnimatorAndProceduralValuesPatch : ModulePatch
    {
        private static FieldInfo _playerField;

        protected override MethodBase GetTargetMethod()
        {
            _playerField = AccessTools.Field(typeof(FirearmController), "_player");
            return typeof(EFT.Player.FirearmController).GetMethod("SetAnimatorAndProceduralValues", BindingFlags.Instance | BindingFlags.Public);
        }

        // The time limit probably keeps a quick draw that never finished from speeding up a later one.
        // FastSlotSelection covers that without it: it's reset by the next weapon key
        [PatchPrefix]
        private static void PatchPrefix(EFT.Player.FirearmController __instance)
        {
            if (BoolHandlers.QuickDrawTimeLimit.Evaluate()) return;

            Player player = (Player)_playerField.GetValue(__instance);
            if (player.IsYourPlayer && player.QuickdrawWeaponFast && player.FastSlotSelection)
                player.QuickdrawTime = GameHelper.PastTime;
        }

        [PatchPostfix]
        private static void PatchPostfix(EFT.Player.FirearmController __instance)
        {
            Player player = (Player)_playerField.GetValue(__instance);
            if (player.IsYourPlayer)
            {
                if (PluginConfig.EnableReloadLogging.Value) Logger.LogWarning("SetAnimatorAndProceduralValues");

                ReloadEvents.RaiseWeaponAnimationStateReset();
                ApplyDrawSpeed(__instance, player);
            }
        }

        // EFT sets the draw speed before the draw starts and again once the gun is ready, so this only affects the draw itself
        private static void ApplyDrawSpeed(EFT.Player.FirearmController controller, Player player)
        {
            bool isQuickDraw = QuickDrawPatch.IsQuickDraw;
            QuickDrawPatch.IsQuickDraw = false;

            var operation = controller.CurrentOperation;
            if (operation != null && !(operation is EFT.Player.FirearmController.SpawnOperation)) return;

            IAnimator animator = controller.FirearmsAnimator.Animator;
            float baseSpeed = AnimationControllerParametersTable.GetFloatSpeedDraw(animator);
            WeaponEvents.RaiseWeaponDraw(new WeaponDrawArgs(controller.Item, isQuickDraw, baseSpeed));

            MultiplyDrawSpeed(animator);
            // EFT leaves the body's speed alone for a quick draw
            if (!isQuickDraw)
                MultiplyDrawSpeed(player.MovementContext.PlayerAnimator.Animator);
        }

        private static void MultiplyDrawSpeed(IAnimator animator)
        {
            float speed = AnimationControllerParametersTable.GetFloatSpeedDraw(animator);
            AnimationControllerParametersTable.SetSpeedDraw(animator, StatModifiers.DrawSpeed.Apply(speed));
        }
    }

    // EFT only asks for this speed when it has accepted a quick draw
    public class QuickDrawPatch : ModulePatch
    {
        private static FieldInfo _playerField;

        // for the draw that's being set up right now
        internal static bool IsQuickDraw;

        protected override MethodBase GetTargetMethod()
        {
            _playerField = AccessTools.Field(typeof(FirearmController), "_player");
            return typeof(EFT.Player.FirearmController).GetMethod("GetWeaponDrawSpeedMultiplier", BindingFlags.Instance | BindingFlags.Public);
        }

        [PatchPostfix]
        private static void PatchPostfix(EFT.Player.FirearmController __instance, bool useFastDropAnimationSpeed)
        {
            // also used for putting the last gun away
            if (useFastDropAnimationSpeed) return;

            Player player = (Player)_playerField.GetValue(__instance);
            if (player.IsYourPlayer)
                IsQuickDraw = true;
        }
    }

    public class CheckAmmoPatch : ModulePatch
    {
        private static FieldInfo _playerField;

        protected override MethodBase GetTargetMethod()
        {
            _playerField = AccessTools.Field(typeof(FirearmController), "_player");
            return typeof(EFT.Player.FirearmController).GetMethod("CheckAmmo", BindingFlags.Instance | BindingFlags.Public);
        }

        [PatchPostfix]
        private static void PatchPostfix(EFT.Player.FirearmController __instance)
        {
            // during a draw, input still goes to the previous weapon's destroyed controller
            if (__instance.FirearmsAnimator == null) return;

            Player player = (Player)_playerField.GetValue(__instance);
            if (player.IsYourPlayer)
            {
                if (PluginConfig.EnableReloadLogging.Value) Logger.LogWarning("===CheckAmmo===");

                ReloadEvents.RaiseCheckAmmo();

                float config =
                    WeaponStateInstance.IsPistol ? PluginConfig.GlobalCheckAmmoPistolSpeedMulti.Value :
                    PluginConfig.GlobalCheckAmmoMulti.Value;

                float speed = StatModifiers.CheckAmmoSpeed.Apply(config) * ReloadStateInstance.BaseGameAnimationSpeed;
                speed = Mathf.Clamp(speed, 0.7f, 1.35f);

                __instance.FirearmsAnimator.SetAnimationSpeed(speed);
            }
        }
    }

    public class CheckChamberPatch : ModulePatch
    {
        private static FieldInfo _playerField;

        protected override MethodBase GetTargetMethod()
        {
            _playerField = AccessTools.Field(typeof(FirearmController), "_player");
            return typeof(EFT.Player.FirearmController).GetMethod("CheckChamber", BindingFlags.Instance | BindingFlags.Public);
        }

        [PatchPrefix]
        private static void PatchPostfix(EFT.Player.FirearmController __instance)
        {
            // during a draw, input still goes to the previous weapon's destroyed controller
            if (__instance.FirearmsAnimator == null) return;

            Player player = (Player)_playerField.GetValue(__instance);
            if (player == null) return;
            if (player.IsYourPlayer)
            {
                if (PluginConfig.EnableReloadLogging.Value == true) Logger.LogWarning("===CheckChamber===");

                ReloadEvents.RaiseChamberCheck();

                float config =
                    WeaponStateInstance.IsPistol ? PluginConfig.GlobalCheckChamberPistolSpeedMulti.Value :
                    WeaponStateInstance.IsShotgun ? PluginConfig.GlobalCheckChamberShotgunSpeedMulti.Value :
                    PluginConfig.GlobalCheckChamberSpeedMulti.Value;


                float speed = StatModifiers.CheckChamberSpeed.Apply(config) * ReloadStateInstance.BaseGameAnimationSpeed;
                speed = Mathf.Clamp(speed, 0.6f, 1.8f);

                __instance.FirearmsAnimator.SetAnimationSpeed(speed);
            }
        }
    }


    public class BoltActionReloadPatch : ModulePatch
    {
        private static FieldInfo _playerField;

        protected override MethodBase GetTargetMethod()
        {
            _playerField = AccessTools.Field(typeof(FirearmController), "_player");
            return typeof(Player.FirearmController).GetMethod("InitiateShot", BindingFlags.Instance | BindingFlags.Public);
        }

        [PatchPrefix]
        private static void PatchPrefix(Player.FirearmController __instance)
        {
            Player player = (Player)_playerField.GetValue(__instance);
            if (player == null || !player.IsYourPlayer) return;
            bool isUBGL = __instance.Item.IsUnderBarrelDeviceActive || __instance.Item.IsGrenadeLauncher;
            if (WeaponStateInstance.IsManuallyOperated || isUBGL)
            {
                if (PluginConfig.EnableReloadLogging.Value) Logger.LogWarning("===SetBoltActionReload===");

                ReloadEvents.RaiseBoltActionPump();

                float config =
                    WeaponStateInstance.IsShotgun ? PluginConfig.GlobalShotgunRackSpeedMulti.Value :
                    isUBGL ? PluginConfig.GlobalUBGLReloadMulti.Value :
                    WeaponStateInstance.IsBoltAction ? PluginConfig.GlobalBoltSpeedMulti.Value :
                    1f;

                float speed = StatModifiers.PumpBoltSpeed.Apply(config) * ReloadStateInstance.BaseGameAnimationSpeed;
                speed = Mathf.Clamp(speed, 0.7f, 1.5f);

                __instance.FirearmsAnimator.SetAnimationSpeed(speed);
            }
        }
    }

    public class SetMalfRepairSpeedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(FirearmsAnimator).GetMethod("SetMalfRepairSpeed", BindingFlags.Instance | BindingFlags.Public);
        }

        [PatchPrefix]
        private static void Prefix(FirearmsAnimator __instance, float fix)
        {
            if (PlayerStateInstance == null) return;
            Player player = Plugin.PlayerStateInstance.Player;
            if (player == null) return;
            Player.FirearmController fc = player.HandsController as Player.FirearmController;
            if (fc == null) return;
            if (fc.FirearmsAnimator == __instance)
            {
                if (PluginConfig.EnableReloadLogging.Value) Logger.LogWarning("===SetMalfRepairSpeed===");

                ReloadEvents.RaiseOnSetMalfFix();

                float baseSpeed = fix * PluginConfig.GlobalFixSpeedMulti.Value;
                float speed = StatModifiers.MalfFixSpeed.Apply(baseSpeed);
                speed = Mathf.Clamp(speed, 0.75f, 1.18f);

                __instance.SetAnimationSpeed(speed);
            }
        }
    }

    public class RechamberPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(FirearmsAnimator).GetMethod("Rechamber");
        }

        // EFT calls Rechamber(true) when the rechamber starts and Rechamber(false) from RechamberOperation.SwitchToIdle when it ends,
        // so only the true call is a rechamber starting
        [PatchPrefix]
        private static void PatchPrefix(FirearmsAnimator __instance, bool val)
        {
            if (!val) return;
            if (PlayerStateInstance == null) return;
            Player player = Plugin.PlayerStateInstance.Player;
            if (player == null) return;
            Player.FirearmController fc = player.HandsController as Player.FirearmController;
            if (fc == null) return;
            if (fc.FirearmsAnimator == __instance)
            {
                if (PluginConfig.EnableReloadLogging.Value == true) Logger.LogWarning("===Rechamber===");

                ReloadEvents.RaiseOnRechamber();

                float config =
                    WeaponStateInstance.IsPistol ? PluginConfig.RechamberPistolSpeedMulti.Value :
                    PluginConfig.GlobalRechamberSpeedMulti.Value;

                float speed = StatModifiers.RechamberSpeed.Apply(config);
                speed = Mathf.Clamp(speed * ReloadStateInstance.BaseGameAnimationSpeed, 0.75f, 1.75f);

                fc.FirearmsAnimator.SetAnimationSpeed(speed);
            }
        }
    }

    public class CanStartReloadPatch : ModulePatch
    {
        private static FieldInfo _playerField;

        protected override MethodBase GetTargetMethod()
        {
            _playerField = AccessTools.Field(typeof(FirearmController), "_player");
            return typeof(Player.FirearmController).GetMethod("CanStartReload", BindingFlags.Instance | BindingFlags.Public);
        }

        [PatchPostfix]
        private static void PatchPostfix(Player.FirearmController __instance, bool __result)
        {
            Player player = (Player)_playerField.GetValue(__instance);
            if (player.IsYourPlayer == true)
            {
                if (__result == true)
                {
                    if (PluginConfig.EnableReloadLogging.Value)
                    {
                        ModLogger.LogWarning("===CanStartReload===");
                        ModLogger.LogWarning($"Current magazine = {__instance.Item.GetCurrentMagazine()?.LocalizedName() ?? "null"}");
                    }

                    var mag = __instance.Item.GetCurrentMagazine();
                    var hasMag = mag != null;

                    if (hasMag && __instance.Weapon.ReloadMode == EFT.InventoryLogic.Weapon.EReloadMode.ExternalMagazine)
                    {
                        ReloadStateInstance.MagReloadState = EMagReloadState.RemovingCurrentMag;
                        ReloadStateInstance.CurrentMagazine = mag;
                        ReloadStateInstance.IsMagReloading = true;
                        ReloadEvents.RaiseOnRemovingCurrentMag();
                    }
                    else
                    {
                        ReloadStateInstance.CurrentMagazine = null;
                        ReloadEvents.RaiseOnNoMagReload();
                    }
                }
            }
        }
    }

    //Runs second, after SetMagTypeCurrent, but only ever once, so it's the reliable entry point.
    //magazine is the one being reloaded to.
    public class ReloadMagPatch : ModulePatch
    {
        private static FieldInfo _playerField;

        protected override MethodBase GetTargetMethod()
        {
            _playerField = AccessTools.Field(typeof(FirearmController), "_player");
            return typeof(Player.FirearmController).GetMethod("ReloadMag", BindingFlags.Instance | BindingFlags.Public);
        }

        [PatchPrefix]
        private static void PatchPrefix(Player.FirearmController __instance, EFT.InventoryLogic.Magazine magazine)
        {
            Player player = (Player)_playerField.GetValue(__instance);
            if (player.IsYourPlayer)
            {
                if (PluginConfig.EnableReloadLogging.Value)
                {
                    Logger.LogWarning("==ReloadMag Patch==");
                    Logger.LogWarning("magazine = " + magazine.LocalizedName());
                    Logger.LogWarning("magazine weight = " + magazine.TotalWeight);
                }

                ReloadStateInstance.NextMagazine = magazine;
                ReloadStateInstance.IsMagReloading = true;
                ReloadEvents.RaiseOnMagReload();
            }
        }
    }

    public class QuickReloadMagPatch : ModulePatch
    {
        private static FieldInfo _playerField;

        protected override MethodBase GetTargetMethod()
        {
            _playerField = AccessTools.Field(typeof(FirearmController), "_player");
            return typeof(Player.FirearmController).GetMethod("QuickReloadMag", BindingFlags.Instance | BindingFlags.Public);
        }

        [PatchPrefix]
        private static void PatchPrefix(Player.FirearmController __instance, EFT.InventoryLogic.Magazine magazine)
        {
            Player player = (Player)_playerField.GetValue(__instance);
            if (player.IsYourPlayer)
            {
                if (PluginConfig.EnableReloadLogging.Value)
                {
                    Logger.LogWarning("==QuickReloadMag Patch==");
                    Logger.LogWarning("magazine = " + magazine.LocalizedName());
                    Logger.LogWarning("magazine weight = " + magazine.TotalWeight);
                }

                ReloadStateInstance.NextMagazine = magazine;
                ReloadStateInstance.IsQuickReloading = true;
                ReloadStateInstance.IsMagReloading = true;
                ReloadEvents.RaiseOnQuickMagReload();
            }
        }
    }

    //Reload speed for the current mag. Always the first call in a reload, even with no mag in.
    //Runs twice: at the start, and again once the new mag is in but before OnMagInsertedPatch.
    public class SetMagTypeCurrentPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(FirearmsAnimator).GetMethod("SetMagTypeCurrent", BindingFlags.Instance | BindingFlags.Public);
        }

        [PatchPostfix]
        private static void PatchPostfix(FirearmsAnimator __instance)
        {
            if (PlayerStateInstance == null) return;
            Player player = PlayerStateInstance.Player;
            if (player == null) return;
            Player.FirearmController fc = player.HandsController as Player.FirearmController;
            if (fc == null) return;
            if (fc.FirearmsAnimator == __instance)
            {
                if (PluginConfig.EnableReloadLogging.Value)
                {
                    Logger.LogWarning("===SetMagTypeCurrent===");
                    Logger.LogWarning("magazine = " + (ReloadStateInstance?.CurrentMagazine?.LocalizedName() ?? "null"));
                    Logger.LogWarning("magazine weight = " + (ReloadStateInstance?.CurrentMagazine?.TotalWeight ?? 0));
                }
            }
        }
    }

    //edge cases for current mag reload
    public class SetMagTypeNewPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(MagReloadClass).GetMethod("Start", new Type[] { typeof(WeaponEventHandlerClass), typeof(Callback) });
        }

        [PatchPostfix]
        private static void PatchPostfix(MagReloadClass __instance)
        {
            if (__instance.Player.IsYourPlayer)
            {
                if (PluginConfig.EnableReloadLogging.Value == true) Logger.LogWarning("===SetMagTypeNew===");
            }
        }
    }

    //Speed of putting the mag in. Runs twice, straight after the last SetMagTypeCurrent.
    public class SetMagInWeaponPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(FirearmsAnimator).GetMethod("SetMagInWeapon", BindingFlags.Instance | BindingFlags.Public);
        }

        [PatchPostfix]
        private static void PatchPostfix(FirearmsAnimator __instance)
        {
            if (PlayerStateInstance == null) return;
            Player player = PlayerStateInstance.Player;
            if (player == null) return;
            Player.FirearmController fc = player.HandsController as Player.FirearmController;
            if (fc == null) return;
            if (fc.FirearmsAnimator == __instance)
            {
                if (!ReloadStateInstance.IsMagReloading) return;

                if (PluginConfig.EnableReloadLogging.Value) Logger.LogWarning("===SetMagInWeapon===");

                ReloadEvents.RaiseOnInsertingNewMag(); // fires more than once
                ReloadStateInstance.MagReloadState = EMagReloadState.InsertingNewMag;
            }
        }
    }

    //reset mag reload speed
    public class OnMagInsertedPatch : ModulePatch
    {
        private static FieldInfo _playerField;

        protected override MethodBase GetTargetMethod()
        {
            _playerField = AccessTools.Field(typeof(FirearmController), "_player");
            return typeof(Player.FirearmController).GetMethod("method_50", BindingFlags.Instance | BindingFlags.Public);
        }

        [PatchPostfix]
        private static void PatchPostfix(ref Player.FirearmController __instance)
        {
            //number changes between versions, it's the one whose body is just CurrentOperation.OnMagInsertedToWeapon()
            Player player = (Player)_playerField.GetValue(__instance);
            if (player.IsYourPlayer == true)
            {
                if (PluginConfig.EnableReloadLogging.Value == true) Logger.LogWarning("===OnMagInsertedPatch/method_50===");

                ReloadStateInstance.ResetMagazineReloadState();
            }
        }
    }

    public class ReloadCylinderMagazinePatch : ModulePatch
    {
        private static FieldInfo _playerField;

        protected override MethodBase GetTargetMethod()
        {
            _playerField = AccessTools.Field(typeof(FirearmController), "_player");
            return typeof(Player.FirearmController).GetMethod("ReloadCylinderMagazine", BindingFlags.Instance | BindingFlags.Public);
        }

        // Checked before EFT runs, as once a reload starts the op is no longer Idling.
        // Idling refuses a full cylinder (unless quick reload) without leaving Idling, so no reset would ever follow.
        [PatchPrefix]
        private static void PatchPrefix(Player.FirearmController __instance, bool quickReload, out bool __state)
        {
            var mag = __instance.Item.GetCurrentMagazine();
            bool idleAndFull = __instance.CurrentOperation is Player.FirearmController.Idling && mag != null && !quickReload && mag.Count >= mag.MaxCount;
            __state = !__instance.Blindfire && mag != null && !idleAndFull;
        }

        [PatchPostfix]
        private static void PatchPostfix(Player.FirearmController __instance, bool __state)
        {
            Player player = (Player)_playerField.GetValue(__instance);
            if (player.IsYourPlayer == true)
            {
                if (!__state) return;

                ReloadStateInstance.IsAttemptingToReloadInternalMag = true;
                ReloadStateInstance.IsAttemptingRevolverReload = true;

                ReloadEvents.RaiseOnInternalMagReload();

                if (PluginConfig.EnableReloadLogging.Value) Logger.LogWarning("===ReloadCylinderMagazine===");
            }
        }
    }

    public class ReloadWithAmmoPatch : ModulePatch
    {
        private static FieldInfo _playerField;

        protected override MethodBase GetTargetMethod()
        {
            _playerField = AccessTools.Field(typeof(FirearmController), "_player");
            return typeof(Player.FirearmController).GetMethod("ReloadWithAmmo", BindingFlags.Instance | BindingFlags.Public);
        }

        // Checked before EFT runs, as once a reload starts the op is no longer Idling.
        // Idling refuses a full tube without leaving Idling, so no reset would ever follow.
        [PatchPrefix]
        private static void PatchPrefix(Player.FirearmController __instance, out bool __state)
        {
            var mag = __instance.Item.GetCurrentMagazine();
            bool idleAndFull = __instance.CurrentOperation is Player.FirearmController.Idling && mag != null && mag.Count >= mag.MaxCount;
            __state = !__instance.Blindfire && mag != null && !idleAndFull;
        }

        [PatchPostfix]
        private static void PatchPostfix(Player.FirearmController __instance, bool __state)
        {
            Player player = (Player)_playerField.GetValue(__instance);
            if (player.IsYourPlayer == true)
            {
                if (!__state) return;

                ReloadStateInstance.IsAttemptingToReloadInternalMag = true;

                ReloadEvents.RaiseOnInternalMagReload();

                if (PluginConfig.EnableReloadLogging.Value) Logger.LogWarning("===ReloadWithAmmo===");
            }
        }
    }

    public class ReloadBarrelsPatch : ModulePatch
    {
        private static FieldInfo _playerField;

        protected override MethodBase GetTargetMethod()
        {
            _playerField = AccessTools.Field(typeof(FirearmController), "_player");
            return typeof(Player.FirearmController).GetMethod("ReloadBarrels", BindingFlags.Instance | BindingFlags.Public);
        }

        [PatchPostfix]
        private static void PatchPostfix(Player.FirearmController __instance)
        {
            Player player = (Player)_playerField.GetValue(__instance);
            if (player.IsYourPlayer == true)
            {
                ReloadStateInstance.IsAttemptingToReloadInternalMag = true;

                if (PluginConfig.EnableReloadLogging.Value == true) Logger.LogWarning("===ReloadBarrels===");
            }
        }
    }

    //EFT resets reload speed here, so grab its base speed and clear the mag reload state
    public class SetSpeedParametersPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(FirearmsAnimator).GetMethod("SetSpeedParameters", BindingFlags.Instance | BindingFlags.Public);
        }

        [PatchPostfix]
        private static void PatchPostfix(FirearmsAnimator __instance, float reload)
        {
            if (PlayerStateInstance == null) return;
            Player player = PlayerStateInstance.Player;
            if (player == null) return;
            Player.FirearmController fc = player.HandsController as Player.FirearmController;
            if (fc == null) return;
            if (fc.FirearmsAnimator == __instance)
            {
                ReloadStateInstance.ResetMagazineReloadState();
                ReloadStateInstance.BaseGameAnimationSpeed = reload;

                if (PluginConfig.EnableReloadLogging.Value == true) Logger.LogWarning("===SetSpeedParameters===");
            }
        }
    }
}
