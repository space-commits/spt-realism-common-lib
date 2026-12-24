namespace RealismCommonLib.Schema
{
    // Plate hitbox types for Plates Overhaul. Added to the game's EArmorPlateCollider by ItemStats.EnumMembers.
    public static class ArmorPlateColliderTypes
    {
        public const short Plate_Granit_SAPI_chest_low = 4096;
        public const short Plate_6B13_front = 8192;
        public const short Plate_Korund_back = 16384;

        public const short Mask = Plate_Granit_SAPI_chest_low | Plate_6B13_front | Plate_Korund_back;

        public static readonly (string Name, short Value)[] All =
        {
            (nameof(Plate_Granit_SAPI_chest_low), Plate_Granit_SAPI_chest_low),
            (nameof(Plate_6B13_front), Plate_6B13_front),
            (nameof(Plate_Korund_back), Plate_Korund_back),
        };

        public static readonly string[] VanillaNames =
        {
            "Plate_Granit_SAPI_chest", "Plate_Granit_SAPI_back",
            "Plate_Granit_SSAPI_side_left_high", "Plate_Granit_SSAPI_side_left_low",
            "Plate_Granit_SSAPI_side_right_high", "Plate_Granit_SSAPI_side_right_low",
            "Plate_Korund_chest", "Plate_6B13_back",
            "Plate_Korund_side_left_high", "Plate_Korund_side_left_low",
            "Plate_Korund_side_right_high", "Plate_Korund_side_right_low",
        };
    }
}
