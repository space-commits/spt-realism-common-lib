using System;
using System.Collections.Generic;
using System.Linq;
using EFT;
using EFT.InventoryLogic;
using RealismCommonLib.Events;
using RealismCommonLib.ItemStats;
using UnityEngine;
using static RealismCommonLib.Plugin;

namespace RealismCommonLib.StateControllers.InstanceState
{
    public class GearState : MonoBehaviour
    {
        public GearState(IntPtr pointer) : base(pointer)
        {
        }

        public bool HasGasMask { get; private set; }

        public bool FaceShieldIsActive { get; private set; }

        public bool NVGIsActive { get; private set; }

        public bool ThermalIsActive { get; private set; }

        public bool GearBlocksMouth { get; private set; }

        /// <summary>
        /// True if any worn item with RealismAllowADS = false is in effect: always, or only while lowered if it has a
        /// toggleable face shield. Whether that actually blocks ADS is up to the module (e.g. weapon exceptions).
        /// </summary>
        public bool GearBlocksAds { get; private set; }

        /// <summary>Names of the worn items that make GearBlocksAds true, for logs and UI.</summary>
        public IReadOnlyList<string> AdsBlockingGear => _adsBlockingGear;

        private List<string> _adsBlockingGear = new List<string>();

        // Weapons and containers aren't gear you wear on your head/face/body.
        private static readonly EquipmentSlot[] WornGearSlots =
        {
            EquipmentSlot.Headwear, EquipmentSlot.FaceCover, EquipmentSlot.Eyewear, EquipmentSlot.Earpiece,
            EquipmentSlot.ArmorVest, EquipmentSlot.TacticalVest, EquipmentSlot.Backpack, EquipmentSlot.ArmBand,
        };

        /// <summary>
        /// Fires from CheckGear when a gear flag (face shield, NVG, thermal, ADS-blocking gear) actually changes, after the flags are updated.
        /// Use this instead of the events CheckGear listens to, or you can end up reading the flags before they're refreshed.
        /// </summary>
        public Action? OnGearStateChanged;

        void Awake()
        {

            CheckGear();

            // the gear flags can only change with these
            PlayerEvents.OnPlayerInit += CheckGear;
            PlayerEvents.OnItemAddedOrRemoved += CheckGear;
            PlayerEvents.ToggleHeadDevice += CheckGear;

            // these don't change the gear flags, but hip inaccuracy also depends on the weapon in hands, its sight and its state
            InputEvents.ChangeScopeInput += OnWeaponChanged;
            InputEvents.ChangeScopeMagnificationInput += OnWeaponChanged;
            PlayerEvents.OnHandsControllerAssigned += OnWeaponChanged;
            WeaponStateInstance.OnWeaponStateChanged += OnWeaponChanged;
        }

        void OnDestroy()
        {
            PlayerEvents.OnItemAddedOrRemoved -= CheckGear;
            PlayerEvents.OnPlayerInit -= CheckGear;
            PlayerEvents.ToggleHeadDevice -= CheckGear;
            InputEvents.ChangeScopeInput -= OnWeaponChanged;
            InputEvents.ChangeScopeMagnificationInput -= OnWeaponChanged;
            PlayerEvents.OnHandsControllerAssigned -= OnWeaponChanged;
            WeaponStateInstance.OnWeaponStateChanged -= OnWeaponChanged;
        }

        private void OnWeaponChanged()
        {
            CheckGear(); // cheap, and picks up a flag change that none of the gear events reported
            PlayerStateInstance?.RequestHipInaccuracyRefresh();
        }

        /// <summary>
        /// Re-reads the gear flags. Hip inaccuracy refresh and OnGearStateChanged only happen if one changed.
        /// </summary>
        public void CheckGear()
        {
            if (PlayerStateInstance == null || PlayerStateInstance.Player == null || GameStateInstance == null || !GameStateInstance.PlayerIsInRaidOrHideout)
                return;

            Player player = PlayerStateInstance.Player;
            FaceShieldComponent fsComponent = player.FaceShieldObserver.Component;
            NightVisionComponent nvgComponent = player.NightVisionObserver.Component;
            ThermalVisionComponent thermComponent = player.ThermalVisionObserver.Component;

            bool faceShield = fsComponent != null && (fsComponent.Togglable == null || fsComponent.Togglable.On);
            bool nvg = nvgComponent != null && (nvgComponent.Togglable == null || nvgComponent.Togglable.On);
            bool thermal = thermComponent != null && (thermComponent.Togglable == null || thermComponent.Togglable.On);

            List<string> blocking = FindAdsBlockingGear(player);
            bool adsBlockChanged = !blocking.SequenceEqual(_adsBlockingGear);

            if (faceShield == FaceShieldIsActive && nvg == NVGIsActive && thermal == ThermalIsActive && !adsBlockChanged)
                return;

            FaceShieldIsActive = faceShield;
            NVGIsActive = nvg;
            ThermalIsActive = thermal;
            _adsBlockingGear = blocking;
            GearBlocksAds = blocking.Count > 0;

            PlayerStateInstance.RequestHipInaccuracyRefresh();

            BaseEventHandler.RaiseEvent(OnGearStateChanged);
        }

        // Worn items and everything attached to them through slots (visors, plates), not container contents.
        private static List<string> FindAdsBlockingGear(Player player)
        {
            var blocking = new List<string>();
            foreach (EquipmentSlot slotName in WornGearSlots)
            {
                Item? item = player.Equipment.GetSlot(slotName)?.ContainedItem;
                if (item != null) CollectBlocking(item, blocking);
            }
            return blocking;
        }

        private static void CollectBlocking(Item item, List<string> blocking)
        {
            if (!item.Template.RealismAllowADS && BlockIsInEffect(item))
                blocking.Add($"{item.LocalizedName()} ({item.TemplateId})");

            if (item is CompoundItem compound && compound.Slots != null)
            {
                foreach (Slot slot in compound.Slots)
                {
                    if (slot.ContainedItem != null) CollectBlocking(slot.ContainedItem, blocking);
                }
            }
        }

        // A toggleable face shield only blocks while lowered; anything else blocks while worn.
        private static bool BlockIsInEffect(Item item)
        {
            FaceShieldComponent? faceShield = item.GetItemComponent<FaceShieldComponent>();
            return faceShield?.Togglable == null || faceShield.Togglable.On;
        }
    }
}
