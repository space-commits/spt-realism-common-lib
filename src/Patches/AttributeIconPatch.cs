using System;
using System.Reflection;
using EFT.InventoryLogic;
using EFT.UI;
using RealismCommonLib.ItemStats;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace RealismCommonLib.Patches
{
    // Serves icons for our attribute ids from ItemAttributeRegistry. Looked up on first display, so EFT's settings
    // are always loaded by then; vanilla ids go to the original.
    public class AttributeIconPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(StaticIcons).GetMethod(nameof(StaticIcons.GetAttributeIcon), new Type[] { typeof(Il2CppSystem.Enum) });
        }

        [PatchPrefix]
        private static bool PatchPrefix(StaticIcons __instance, Il2CppSystem.Enum id, ref Sprite? __result)
        {
            if (id != null && id.TryUnbox(out EItemAttributeId attributeId) && ItemAttributeRegistry.TryGetIcon(__instance, attributeId, out Sprite? sprite))
            {
                __result = sprite;
                return false;
            }
            return true;
        }
    }
}
