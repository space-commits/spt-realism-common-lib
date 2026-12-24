using System;
using System.Reflection;
using EFT.InventoryLogic;
using RealismCommonLib.ItemStats;
using SPTushonka.Reflection.Patching;

namespace RealismCommonLib.Patches
{
    // Every item goes through the base constructor, so one postfix covers all item types. It runs before the leaf
    // type's constructor body, so these rows come before the type's own vanilla rows.
    public class ItemConstructorPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(Item).GetConstructor(new Type[] { typeof(string), typeof(ItemTemplate) });
        }

        [PatchPostfix]
        private static void PatchPostfix(Item __instance)
        {
            ItemAttributeRegistry.AddTo(__instance);
        }
    }
}
