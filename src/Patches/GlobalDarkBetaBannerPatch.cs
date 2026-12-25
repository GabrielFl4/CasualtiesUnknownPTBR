namespace CasualtiesUnknownPTBR.Patches
{
    // The full game dropped the beta banner. Keep the refresh call harmless when the language changes.
    internal static class GlobalDarkBetaBannerPatch
    {
        internal static void RefreshForCurrentLocale() { }
    }
}
