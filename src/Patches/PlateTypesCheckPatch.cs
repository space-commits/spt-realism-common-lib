using System.Linq;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.Communications;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using JsonType;
using RealismCommonLib.Schema;
using SPTushonka.Reflection.Patching;

namespace RealismCommonLib.Patches
{
    // The plates server mod puts our custom plate types on items, but only the plates client builds their hitboxes.
    // Without it those plates have no hitbox at all, silently. A BepInDependency can't pair a server mod with a client
    // plugin, so the check lives here. Templates are all in by the time ItemFactory is built.
    public class PlateTypesCheckPatch : ModulePatch
    {
        private static string? _pendingNotice;

        protected override MethodBase GetTargetMethod() => typeof(ItemFactory).GetConstructor(new[] { typeof(ItemTemplates) });

        [PatchPostfix]
        private static void PatchPostfix(ItemTemplates itemTemplates)
        {
            if (PluginRegistry.PlatesOverhaulEnabled) return;

            int count = 0;
            foreach (ItemTemplate template in itemTemplates.Values)
                if (UsesCustomPlate(template)) count++;

            if (count == 0) return;

            Plugin.ModLogger.LogError($"{count} item(s) use Plates Overhaul plate hitboxes, but the Plates Overhaul client plugin isn't installed: those plates won't stop anything. Install spt-plates-overhaul.dll, or remove the plates server mod.");
            _pendingNotice = "Plates Overhaul client plugin missing: some armour plates have no hitbox. See the BepInEx log.";
        }

        // Called every frame from the plugin; the notification manager only exists once the menu is up.
        internal static void ShowPendingNotice()
        {
            if (_pendingNotice == null || !Singleton<NotificationManager>.Instantiated) return;
            NotificationManager.DisplayWarningNotification(_pendingNotice, ENotificationDurationType.Long);
            _pendingNotice = null;
        }

        private static bool UsesCustomPlate(ItemTemplate template)
        {
            Il2CppStructArray<EArmorPlateCollider>? colliders = template switch
            {
                ArmoredEquipmentTemplate armor => armor.armorPlateColliders,
                VestTemplate vest => vest.armorPlateColliders,
                _ => null,
            };
            return colliders != null && colliders.Any(c => ((short)c & ArmorPlateColliderTypes.Mask) != 0);
        }
    }
}
