using BepInEx;
using BepInEx.Logging;
using RealismCommonLib.Patches;
using UnityEngine;
using System.Collections.Generic;
using System.Text;
using RealismCommonLib.StateControllers.InstanceState;
using RealismCommonLib.StateControllers.GlobalState;
using EFT;
using RealismCommonLib.Events;
using EFT.InputSystem;

namespace RealismCommonLib
{
    [BepInPlugin(MOD_GUID, MOD_NAME, MOD_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        public const string MOD_GUID = "com.fontaine.spt-realism-common-lib";
        public const string MOD_NAME = "Fontaine-SPTRealismCommon-Lib";
        public const string MOD_VERSION = "1.0.0";

        //common lib's state and controller instances
        public static GameState GameStateInstance;
        public static PlayerState PlayerStateInstance;
        public static WeaponState WeaponStateInstance;
        public static HealthState HealthStateInstance;
        public static HazardsState HazardsStateInstance;
        public static GearState GearStateInstance;
        public static FiringState FiringStateInstance;
        public static AudioState AudioControllerInstance;
        public static SkillState SkillStateInstance;
        public static ReloadState ReloadStateInstance;
        public static AimingState AimStateInstance;

        //FPS
        private const float FPS_BASELINE = 144f;
        public static float FPS = 0f;
        public static float FPSFactor = 1f;
        private static float _averageFPS = 0f;

        public static ManualLogSource ModLogger;

        void Awake()
        {
            ModLogger = Logger;
            PluginConfig.InitConfigBindings(Config);
            PluginConfig.InitTempBindings(Config);
            EnablePatches();
            InstantiateInstanceControllers();
        }

        void Update()
        {
            GetFps();
            FPSFactor = GetFPSFactor();

            Utils.CurveDrawer.HandleInput();
            PlateTypesCheckPatch.ShowPendingNotice();
        }

        void OnGUI()
        {
            Utils.CurveDrawer.DrawGUI();
        }

        void EnablePatches()
        {
            //Input
            new KeyInputPatch1().Enable();
            new KeyInputPatch2().Enable();
            new ModKeybindRebuildPatch().Enable();
            new NVGTogglePatch().Enable();
            new ThermalTogglePatch().Enable();
            new FaceShieldTogglePatch().Enable();
            //new TryProceedPatch().Enable();
            new HandsControllerChangedPatch().Enable();


            //Aiming
            new ToggleAimPatch().Enable();
            new AimingChangedPatch().Enable();

            //Shooting
            new ShootPatch().Enable();

            //Player
            new OnItemAddedOrRemovedPatch().Enable();
            new OnWeightUpdatedPatch().Enable();
            new PlayerInitPatch().Enable();
            new ClampedSpeedPatch().Enable();
            new ApplyMotionPatch().Enable();
            new SetCharacterMovementSpeedPatch().Enable();
            new SetCharacterSprintSpeedPatch().Enable();
            new SetTiltPatch().Enable();
            new EnterMountedStatePatch().Enable();
            new ExitMountedStatePatch().Enable();
            new InventoryOpenPatch().Enable();

            //PWA Patches
            new UpdateWeaponVariablesPatch().Enable();
            new PwaWeaponParamsPatch().Enable();

            //Reload
            new SetAnimatorAndProceduralValuesPatch().Enable();
            new CheckAmmoPatch().Enable();
            new CheckChamberPatch().Enable();
            new BoltActionReloadPatch().Enable();
            new SetMalfRepairSpeedPatch().Enable();
            new RechamberPatch().Enable();
            new ReloadMagPatch().Enable();
            new QuickReloadMagPatch().Enable();
            new ReloadCylinderMagazinePatch().Enable();
            new ReloadWithAmmoPatch().Enable();
            new ReloadBarrelsPatch().Enable();
            new OnMagInsertedPatch().Enable();
            new CanStartReloadPatch().Enable();
            new SetMagTypeCurrentPatch().Enable();
            new SetMagTypeNewPatch().Enable();
            new SetMagInWeaponPatch().Enable();
            new SetSpeedParametersPatch().Enable();

            //Item stats
            new ItemConstructorPatch().Enable();
            new AttributeIconPatch().Enable();
            new LocaleUpdatePatch().Enable();
            new CompactAttributeLayoutPatch().Enable();
            new CompactAttributeTooltipPatch().Enable();
            new PlateTypesCheckPatch().Enable();

            //Bots (dev tools)
            new FreezeBotsPatch().Enable();

            //Hideout (dev tools)
            new InfiniteHideoutPowerPatch().Enable();
            PluginConfig.InfiniteHideoutPower.SettingChanged += InfiniteHideoutPowerPatch.OnSettingChanged;
        }

        void InstantiateInstanceControllers()
        {
            //global state lives for the whole EFT session
            InitGlobalComponents(this.gameObject);

            //player-scoped components get added on player init
            PlayerEvents.OnPlayerInitRef += InitPlayerComponents;
        }

        private void InitGlobalComponents(GameObject go)
        {
            GameStateInstance = go.gameObject.AddComponent<GameState>();
            AudioControllerInstance = go.gameObject.AddComponent<AudioState>();
        }

        private void InitPlayerComponents(Player player)
        {
            PlayerStateInstance = player.gameObject.AddComponent<PlayerState>();
            PlayerStateInstance.Player = player;

            WeaponStateInstance = player.gameObject.AddComponent<WeaponState>();
            AimStateInstance = player.gameObject.AddComponent<AimingState>();
            HealthStateInstance = player.gameObject.AddComponent<HealthState>();
            HazardsStateInstance = player.gameObject.AddComponent<HazardsState>();
            GearStateInstance = player.gameObject.AddComponent<GearState>();
            FiringStateInstance = player.gameObject.AddComponent<FiringState>();
            SkillStateInstance = player.gameObject.AddComponent<SkillState>();
            ReloadStateInstance = player.gameObject.AddComponent<ReloadState>();
        }

        private static readonly HashSet<string> _skippedNoPlayerState = new HashSet<string>();

        // Player-scoped state is only created for the local player, so it is null on a Fika headless host
        // (no local player) and before local player init. Patches that run for every animator must skip then.
        internal static bool LocalPlayerStateReady(string patchName)
        {
            if (PlayerStateInstance != null && ReloadStateInstance != null) return true;

            if (_skippedNoPlayerState.Add(patchName))
                ModLogger.LogInfo($"No local player state, skipping {patchName}");

            return false;
        }

        void GetFps()
        {
            _averageFPS += ((Time.deltaTime / Time.timeScale) - _averageFPS) * 0.035f;
            FPS = (1f / _averageFPS);
            if (float.IsNaN(FPS) || FPS <= 1f) FPS = 144f;
            FPS = Mathf.Clamp(FPS, 30f, 200f);
        }

        float GetFPSFactor()
        {
            float fpsFactor = Plugin.FPS >= 1f ? FPS_BASELINE / Plugin.FPS : 1f;
            fpsFactor = Mathf.Clamp(fpsFactor, 0.05f, 5f);
            return fpsFactor;
        }
    }
}



