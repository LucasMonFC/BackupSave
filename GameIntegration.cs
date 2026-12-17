using System;
using System.IO;
using HutongGames.PlayMaker;
using MSCLoader;
using UnityEngine;

namespace BackupSave
{
    internal static class GameIntegration
    {
        public static string CurrentFolder
        {
            get { return ModLoader.CurrentGame == Game.MySummerCar ? GameProfile.Summer : GameProfile.Winter; }
        }

        public static string SaveRoot()
        {
            DirectoryInfo save = new DirectoryInfo(Application.persistentDataPath);
            if (save.Parent == null || !save.Name.Equals(CurrentFolder, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Unexpected Unity save path: " + save.FullName);
            return save.Parent.FullName;
        }

        public static Mod FindMod(string id)
        {
            if (ModLoader.LoadedMods != null)
                foreach (Mod mod in ModLoader.LoadedMods)
                    if (mod != null && string.Equals(mod.ID, id, StringComparison.OrdinalIgnoreCase))
                        return mod;
            return null;
        }

        public static string SettingsFolder(GameProfile game)
        {
            if (game.Folder != CurrentFolder) return null;
            Mod mod = FindMod(game.SettingsId);
            return mod == null ? null : ModLoader.GetModSettingsFolder(mod);
        }

        // Let the same ES2 reader used by the game advance through tag headers.
        // Reject truncated records before replacing a live save or rotating backups.
        public static bool? ValidateSave(string path)
        {
            using (ES2Reader reader = ES2Reader.Create(path))
            {
                bool player = false;
                bool? permaDeath = null;
                int size = reader.Length;
                while (reader.Next())
                {
                    ES2Tag tag = reader.currentTag;
                    if (tag.nextTagPosition <= tag.settingsPosition || tag.nextTagPosition > size)
                        throw new IOException(Path.GetFileName(path));
                    if (tag.tag == "PlayerFirstName") player = true;
                    if (tag.tag == "PlayerPermaDeath") permaDeath = ReadPermaDeath(reader);
                }
                if (!player) throw new IOException("PlayerFirstName - " + Path.GetFileName(path));
                return permaDeath;
            }
        }

        private static bool? ReadPermaDeath(ES2Reader reader)
        {
            // Next() already positioned the reader at this tag. No second scan of the save.
            try
            {
                ES2Header header = reader.ReadHeader();
                if (header.collectionType != ES2Keys.Key._Null || header.settings.encrypt
                    || header.valueType != ES2Type.GetHash(typeof(bool))
                    || reader.stream.Position >= reader.currentTag.nextTagPosition - 1) return null;
                byte value = reader.Read_byte();
                return value <= 1 ? (bool?)(value == 1) : null;
            }
            catch (Exception)
            {
                // An unreadable optional setting must not block backups or enable restores.
                return null;
            }
        }

        public static string FirstName(GameProfile game)
        {
            if (game.Folder != CurrentFolder) return "";
            try
            {
                FsmString field = FsmVariables.GlobalVariables.FindFsmString("PlayerFirstName");
                string name = field == null ? null : field.Value;
                if (!string.IsNullOrEmpty(name) && name != "Firstname") return name.Trim();
                string tag = game.MainFile + "?tag=PlayerFirstName";
                return ES2.Exists(tag) ? (ES2.Load<string>(tag) ?? "").Trim() : "";
            }
            catch (Exception ex)
            {
                Error("Could not read player name", "Falha ao ler o nome do jogador", ex);
                return "";
            }
        }

        public static void Error(string english, string portuguese, Exception error)
        {
            ModConsole.Error("[BackupSave] " + LocalizationManager.Text(english, portuguese)
                + "\n" + error.GetType().Name + " - " + error.Message);
        }
    }
}
