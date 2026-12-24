using System.Collections.Generic;

namespace RealismCommonLib.Schema
{
    public enum FaceShieldAdsReason
    {
        Blocked,
        NoShoulderContact,
        WeaponAllows,
        StockAllows
    }

    public readonly struct StockPart
    {
        public StockKind Kind { get; }
        public bool HasShoulderContact { get; }
        public bool AllowsFaceShieldAds { get; }

        public StockPart(StockKind kind, bool hasShoulderContact, bool allowsFaceShieldAds)
        {
            Kind = kind;
            HasShoulderContact = hasShoulderContact;
            AllowsFaceShieldAds = allowsFaceShieldAds;
        }
    }

    public static class ShoulderContactRules
    {
        // The gun's own stat or any shoulder stock gives contact, none while folded.
        public static bool HasShoulderContact(bool gunHasShoulderContact, bool weaponFolded, IEnumerable<StockPart> parts, out bool stockAllowsFaceShieldAds)
        {
            stockAllowsFaceShieldAds = false;
            if (weaponFolded) return false;

            bool contact = gunHasShoulderContact;
            foreach (StockPart part in parts)
            {
                if (!part.Kind.IsShoulderStock()) continue;
                contact |= part.HasShoulderContact;
                stockAllowsFaceShieldAds |= part.AllowsFaceShieldAds;
            }
            return contact;
        }

        public static FaceShieldAdsReason FaceShieldAds(bool weaponAllowsAds, bool hasShoulderContact, bool stockAllowsAds)
        {
            if (!hasShoulderContact) return FaceShieldAdsReason.NoShoulderContact;
            if (weaponAllowsAds) return FaceShieldAdsReason.WeaponAllows;
            if (stockAllowsAds) return FaceShieldAdsReason.StockAllows;
            return FaceShieldAdsReason.Blocked;
        }
    }
}
