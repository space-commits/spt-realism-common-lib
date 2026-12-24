using System.Reflection;
using EFT;
using RealismCommonLib.ItemStats;
using SPTushonka.Reflection.Patching;

namespace RealismCommonLib.Patches
{
    // Every EFT locale load (backend, main menu, trader dialogs) merges through UpdateLocale, so after each one we add
    // whatever of our keys that language is missing.
    public class LocaleUpdatePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(LocalizationManager).GetMethod(nameof(LocalizationManager.UpdateLocale), new[] { typeof(string), typeof(EFT.Locale) });
        }

        [PatchPostfix]
        private static void PatchPostfix(LocalizationManager __instance, string localeId)
        {
            if (!__instance._locales.TryGetValue(localeId, out EFT.Locale locale)) return;
            RealismLocales.Fill(localeId, locale);
        }
    }
}
