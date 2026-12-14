namespace RealismCommonLib.Keybinds
{
    public enum EModBindType
    {
        // Fires once when the chord goes down, like EFT's Press bindings
        Press,
        // Held state, like EFT's Continuous bindings. Can start mid-hold once a bigger chord lets go of the keys.
        Hold
    }
}
