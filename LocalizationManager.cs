using MSCLoader;

namespace BackupSave
{
    public sealed class LocalizationManager
    {
        private static bool portuguese;
        private static readonly string[] English = { "Disabled", "Restore All", "Restore keeping gravestones" };
        private static readonly string[] Portuguese = { "Desligada", "Restaurar Tudo", "Restaurar mantendo as lápides" };

        public LocalizationManager(string gameFolder = "") { Refresh(); }

        public static void Refresh()
        {
            portuguese = ModLoader.IsModPresent(GetBrazilianLocalizationModId());
        }

        public static string Text(string english, string translation) => portuguese ? translation : english;
        public string[] GetAutoRestoreModeValues() => portuguese ? Portuguese : English;

        public static string GetBrazilianLocalizationModId()
            => ModLoader.CurrentGame == Game.MySummerCar ? "MSC_Localization_Core_BR" : "MWC_Localization_Core_BR";
    }
}
