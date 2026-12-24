using System.Linq;
using EFT.InventoryLogic;
using RealismCommonLib.Schema;
using SPTushonka.Reflection.Il2Cpp;

namespace RealismCommonLib.ItemStats
{
    public readonly struct WeaponAdsInfo
    {
        public bool HasShoulderContact { get; }
        public bool StockAllowsFaceShieldAds { get; }
        public FaceShieldAdsReason FaceShieldAds { get; }

        // True when a lowered face shield (or other blocking gear) doesn't stop this weapon from aiming.
        public bool AllowsFaceShieldAds => FaceShieldAds != FaceShieldAdsReason.Blocked;

        public WeaponAdsInfo(bool hasShoulderContact, bool stockAllowsFaceShieldAds, FaceShieldAdsReason faceShieldAds)
        {
            HasShoulderContact = hasShoulderContact;
            StockAllowsFaceShieldAds = stockAllowsFaceShieldAds;
            FaceShieldAds = faceShieldAds;
        }
    }

    // Facts about any weapon (in hands or not), from the Realism item stats. No policy: modules decide what to do with them.
    public static class WeaponRules
    {
        public static WeaponAdsInfo Evaluate(Weapon weapon)
        {
            var parts = weapon.Mods.ToManagedList().Select(m => new StockPart((StockKind)m.Template.RealismStockKind, m.Template.HasShoulderContact, m.Template.RealismStockAllowADS));
            bool contact = ShoulderContactRules.HasShoulderContact(weapon.Template.RealismGunHasShoulderContact, weapon.Folded, parts, out bool stockAllows);
            var reason = ShoulderContactRules.FaceShieldAds(weapon.Template.RealismWeaponAllowADS, contact, stockAllows);
            return new WeaponAdsInfo(contact, stockAllows, reason);
        }

        public static StockKind GetStockKind(Mod mod) => (StockKind)mod.Template.RealismStockKind;
    }
}
