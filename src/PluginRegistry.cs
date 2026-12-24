using BepInEx.Unity.IL2CPP;

namespace RealismCommonLib
{
    public static class PluginRegistry
    {
        //Mod detection
        //Lazy, since plugins that depend on the lib aren't in Plugins yet during its Load.
        //Don't read these from any plugin's Load.
        public static bool AttachmentOverhaulEnabled => false; // IL2CPPChainloader.Instance.Plugins.ContainsKey("com.fontaine.attachmentoverhaul");
        public static bool MedicalOverhaulEnabled => false; // IL2CPPChainloader.Instance.Plugins.ContainsKey("com.fontaine.medicaloverhaul");
        public static bool StanceOverhaulEnabled => IL2CPPChainloader.Instance.Plugins.ContainsKey("com.fontaine.spt-stance-overhaul");
        public static bool RecoilOverhaulEnabled => false; // IL2CPPChainloader.Instance.Plugins.ContainsKey("com.fontaine.recoiloverhaul");
        public static bool BallisticsOverhaulEnabled => false; // IL2CPPChainloader.Instance.Plugins.ContainsKey("com.fontaine.ballisticsoverhaul");
        public static bool GearOverhaulIsEnabled => false; // IL2CPPChainloader.Instance.Plugins.ContainsKey("com.fontaine.gearoverhaul");
        public static bool FOVFixEnabled => IL2CPPChainloader.Instance.Plugins.ContainsKey("com.fontaine.fovfix");
        public static bool PlatesOverhaulEnabled => IL2CPPChainloader.Instance.Plugins.ContainsKey("com.fontaine.spt-plates-overhaul");
        public static bool FikaIsPresent => false; // IL2CPPChainloader.Instance.Plugins.ContainsKey("com.fika.fika");
    }
}
