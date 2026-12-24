using System.Reflection;
using EFT.InventoryLogic;
using EFT.UI;
using RealismCommonLib.ItemStats;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace RealismCommonLib.Patches
{
    // The inspect window only picks one or two stat columns once, after it's built, so a value that grows while it's
    // open (stock folded, mod compare) overflows into the next cell. Re-run EFT's own check whenever a row is measured.
    public class CompactAttributeLayoutPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(CompactCharacteristicPanel).GetMethod(nameof(CompactCharacteristicPanel.CalculateTextWidth));
        }

        [PatchPostfix]
        private static void PatchPostfix(CompactCharacteristicPanel __instance)
        {
            ItemSpecificationPanel panel = __instance.GetComponentInParent<ItemSpecificationPanel>();
            if (panel != null) panel.ProcessCompactCells(0f);
        }
    }

    // The whole-row tooltip is read once when the row is shown. Re-read it for our rows when their value updates, so it
    // matches the value after a fold. Vanilla rows keep vanilla behaviour.
    public class CompactAttributeTooltipPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(CompactCharacteristicPanel).GetMethod(nameof(CompactCharacteristicPanel.SetValues));
        }

        [PatchPostfix]
        private static void PatchPostfix(CompactCharacteristicPanel __instance)
        {
            ItemAttribute attribute = __instance.ItemAttribute;
            if (attribute?.Id != null && attribute.Id.TryUnbox(out EItemAttributeId id) && ItemAttributeRegistry.IsRealismId(id))
                __instance._dataForTooltip = attribute.FullStringValue.Invoke();
        }
    }
}
