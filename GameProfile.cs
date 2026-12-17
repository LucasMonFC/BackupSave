using System;
using System.IO;

namespace BackupSave
{
    internal sealed class GameProfile
    {
        public const string Summer = "My Summer Car";
        public const string Winter = "My Winter Car";
        public const string Graveyard = "graveyard.txt";
        public const string SettingsRoot = "_BackupSaveModSettings";

        public static readonly GameProfile MSC = new GameProfile(Summer, "MSC", "defaultES2File.txt", "SatsumaTurboCharger",
            "items.txt", "leaderboard.txt");
        public static readonly GameProfile MWC = new GameProfile(Winter, "MWC", "savefile.txt", "MwcTurbocharger",
            "carparts.txt", "items2.txt", "hockeyleague.txt", "speedcam.txt", "trophies1999.txt",
            "defaultES2File.txt", "items.txt");

        public readonly string Folder, Code, MainFile, SettingsId;
        private readonly string[] extraFiles;

        private GameProfile(string folder, string code, string mainFile, string settingsId, params string[] extra)
        {
            Folder = folder;
            Code = code;
            MainFile = mainFile;
            SettingsId = settingsId;
            extraFiles = extra;
        }

        public static GameProfile For(string folder)
        {
            if (folder == Summer) return MSC;
            if (folder == Winter) return MWC;
            throw new ArgumentException("Unknown game", "folder");
        }

        public bool HasSave(string directory)
        {
            FileInfo main = new FileInfo(Path.Combine(directory, MainFile));
            return main.Exists && main.Length > 0 && (main.Attributes & FileAttributes.ReparsePoint) == 0;
        }

        // Remove stale game files only. Unrelated data (including other mods) stays in place.
        public bool Owns(string name)
        {
            switch (name.ToLowerInvariant())
            {
                case Graveyard:
                case "meshsave.txt":
                case "options.txt":
                case "notepad.txt":
                case "trophies.txt":
                    return true;
            }
            return name.Equals(MainFile, StringComparison.OrdinalIgnoreCase)
                || Array.Exists(extraFiles, file => name.Equals(file, StringComparison.OrdinalIgnoreCase));
        }
    }
}
