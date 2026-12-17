using System;
using System.IO;
using MSCLoader;
using UnityEngine;

namespace BackupSave
{
    public sealed class AutoRestoreManager
    {
        private readonly BackupManager manager;
        private readonly LocalizationManager localization;
        private int mode = 1;
        private string firstName;
        private string activeBackup;
        private string mainPath;
        private float nextCheck;
        private bool missing;
        internal bool IsMonitoring => mode != 0 && activeBackup != null;

        public AutoRestoreManager(BackupManager backupManager, string mscSavesPath, LocalizationManager localizationManager = null)
        {
            manager = backupManager;
            localization = localizationManager ?? new LocalizationManager();
        }

        public void SetCharacterFirstName(string name) { firstName = name; }
        public void SetAutoRestoreMode(int value) { mode = value == 1 || value == 2 ? value : 0; }

        private string Marker(string folder) => Path.Combine(manager.GetBackupRootPath(folder), "auto_restore.flag");

        public void InitializeAutoRestore(string gameFolder, string customBackupName, int backupLimit)
        {
            activeBackup = null;
            missing = false;
            bool? permaDeath;
            string name = manager.CreateAutomatic(gameFolder, customBackupName, backupLimit, firstName, out permaDeath);
            if (name == null) return;
            string status = localization.GetAutoRestoreModeValues()[mode];
            if (mode != 0 && permaDeath != true)
                status = permaDeath == false
                    ? LocalizationManager.Text("Off (immortal save)", "Desligada (save imortal)")
                    : LocalizationManager.Text("Off (unknown mortality)", "Desligada (modo de morte desconhecido)");
            ModConsole.Log("[BackupSave] " + name + LocalizationManager.Text(" | Auto restore - ", " | Restauração automática - ") + status);
            if (mode == 0 || permaDeath != true) return;

            GameProfile game = GameProfile.For(gameFolder);
            mainPath = Path.Combine(manager.SavePath(game), game.MainFile);
            activeBackup = name;
            nextCheck = Time.realtimeSinceStartup + 1f;
        }

        public void MonitorPlayerDeath(string gameFolder)
        {
            if (!IsMonitoring) return;
            Poll(gameFolder, Time.realtimeSinceStartup);
        }

        // A missing file during a rewrite is not enough to trigger a restore.
        internal void Poll(string folder, float now)
        {
            if (!IsMonitoring || now < nextCheck) return;
            nextCheck = now + 1f;
            try
            {
                if (!IsDeleted(mainPath))
                {
                    missing = false;
                    return;
                }
                if (!missing)
                {
                    missing = true;
                    nextCheck = now + 0.5f;
                    return;
                }

                string name = activeBackup;
                string marker = Marker(folder);
                File.WriteAllText(marker, "mortal-pending:" + mode + ":" + name);
                activeBackup = null;
                if (manager.Restore(folder, name, false, mode == 2))
                    File.WriteAllText(marker, "mortal-done:" + mode + ":" + name);
            }
            catch (Exception ex)
            {
                nextCheck = now + 10f;
                GameIntegration.Error("Death check failed", "Falha na verificação de morte", ex);
            }
        }

        private static bool IsDeleted(string path)
        {
            if (File.Exists(path)) return false;
            // Confirm the parent can be read. Unity Mono reports a missing file and
            // some access errors with the same exception from File.GetAttributes.
            return Directory.GetFileSystemEntries(Path.GetDirectoryName(path), Path.GetFileName(path)).Length == 0;
        }

        public void CompleteAutoRestore(string gameFolder)
        {
            activeBackup = null;
            try
            {
                string marker = Marker(gameFolder);
                if (!File.Exists(marker)) return;
                string[] parts = File.ReadAllText(marker).Split(':');
                File.Delete(marker);
                if (mode == 0 || parts.Length != 3 || (parts[0] != "mortal-pending" && parts[0] != "mortal-done")
                    || (parts[1] != "1" && parts[1] != "2") || !SaveArchive.ValidName(parts[2])) return;

                GameProfile game = GameProfile.For(gameFolder);
                bool deleted = IsDeleted(Path.Combine(manager.SavePath(game), game.MainFile));
                if (!deleted && parts[0] != "mortal-done") return;
                bool keepGraves = parts[1] == "2";
                bool restored = deleted ? manager.Restore(gameFolder, parts[2], false, keepGraves)
                                        : manager.ValidateSaveFiles(gameFolder);
                if (!restored)
                {
                    ModUI.ShowMessage(LocalizationManager.Text("Automatic restore failed. Check your backups.",
                        "Falha na restauração automática. Verifique seus backups."), "BackupSave");
                    return;
                }
                string message = LocalizationManager.Text("You died! Backup restored.", "Você morreu! Backup restaurado.");
                if (keepGraves) message += LocalizationManager.Text("\nGravestones preserved.", "\nLápides preservadas.");
                ModUI.ShowMessage(message + "\n<color=#00ff00>" + parts[2] + "</color>", "BackupSave");
            }
            catch (Exception ex)
            {
                GameIntegration.Error("Menu restore failed", "Falha ao restaurar no menu", ex);
            }
        }
    }
}
