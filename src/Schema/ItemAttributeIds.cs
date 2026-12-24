namespace RealismCommonLib.Schema
{
    // Inspect panel row ids. Added to the game's EItemAttributeId by ItemStats.EnumMembers.
    public static class ItemAttributeIds
    {
        public const int RealismBlocksAds = 200;
        public const int RealismAllowsFaceShieldAds = 201;
        public const int RealismShoulderContact = 202;
        public const int RealismFaceShieldAds = 203;
        public const int RealismAllowsAds = 204;

        public static readonly (string Name, int Value)[] All =
        {
            (nameof(RealismBlocksAds), RealismBlocksAds),
            (nameof(RealismAllowsFaceShieldAds), RealismAllowsFaceShieldAds),
            (nameof(RealismShoulderContact), RealismShoulderContact),
            (nameof(RealismFaceShieldAds), RealismFaceShieldAds),
            (nameof(RealismAllowsAds), RealismAllowsAds),
        };
    }
}
