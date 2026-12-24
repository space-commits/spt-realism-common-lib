using System;
using System.Linq;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime.Injection;
using RealismCommonLib.Schema;

namespace RealismCommonLib.ItemStats
{
    // Adds our members to the game's own enums, which the prepatcher did on SPT 4.1. The game reads plate types by name
    // from the item JSON, so this has to run before it loads the templates.
    internal static class EnumMembers
    {
        public static void Add()
        {
            Add<EItemAttributeId>(ItemAttributeIds.All.Select(m => (m.Name, (object)m.Value)).ToArray());
            Add<EArmorPlateCollider>(ArmorPlateColliderTypes.All.Select(m => (m.Name, (object)m.Value)).ToArray());
        }

        private static void Add<T>((string Name, object Value)[] members) where T : struct, Enum
        {
            try
            {
                EnumInjector.InjectEnumValues<T>(members.ToDictionary(m => m.Name, m => m.Value));
            }
            catch (Exception ex)
            {
                Plugin.ModLogger.LogError($"Adding members to {typeof(T).Name} failed: {ex}");
            }
        }
    }
}
