using System;
using System.Collections.Generic;
using System.IO;
using MSCLoader;

namespace BackupSave
{
    public sealed class SaveImportManager
    {
        private readonly string root;
        private readonly BackupManager manager;
        private static readonly string[] SummerFiles =
            { "defaultES2File.txt", "graveyard.txt", "items.txt", "notepad.txt", "options.txt", "trophies.txt" };

        public SaveImportManager(string mscSavesPath, BackupManager backupManager = null, LocalizationManager localizationManager = null)
        {
            root = mscSavesPath;
            manager = backupManager ?? new BackupManager(root);
        }

        public bool HasMSCSave() => manager.ValidateSaveFiles(GameProfile.Summer);

        public void ImportSaveFromMSCToMWC(BackupManager backupManager, string customBackupName = "", int backupLimit = 50)
            => TryImportSummerSave(customBackupName, backupLimit, out _);

        internal bool TryImportSummerSave(string customBackupName, int backupLimit, out string reason)
        {
            reason = "";
            try
            {
                string source = manager.SavePath(GameProfile.MSC);
                string target = manager.SavePath(GameProfile.MWC);
                if (!HasMSCSave())
                {
                    reason = LocalizationManager.Text("No valid MSC save found.", "Nenhum save válido do MSC foi encontrado.");
                    throw new IOException(reason);
                }
                using (var transaction = new SaveTransaction(target))
                {
                    foreach (string name in SummerFiles)
                    {
                        string file = Path.Combine(source, name);
                        if (!File.Exists(file)) continue;
                        SaveArchive.CheckLink(file);
                        File.Copy(file, Path.Combine(transaction.Stage, name));
                    }

                    // The menu can already have created options.txt before the first winter save.
                    bool hasWinter = File.Exists(Path.Combine(target, GameProfile.MWC.MainFile));
                    if (hasWinter)
                    {
                        if (!manager.DoBackup(GameProfile.Winter, customBackupName, backupLimit))
                        {
                            reason = LocalizationManager.Text("Could not back up the current MWC save.",
                                "Não foi possível criar o backup de segurança do MWC.");
                            throw new IOException(reason);
                        }
                    }
                    else
                    {
                        if (File.Exists(Path.Combine(target, GameProfile.MSC.MainFile))
                            || File.Exists(Path.Combine(target, "carparts.txt")) || File.Exists(Path.Combine(target, "items2.txt")))
                        {
                            reason = LocalizationManager.Text("Incomplete or pending save in MWC.",
                                "Save incompleto ou importação pendente no MWC.");
                            throw new IOException(reason);
                        }
                        foreach (string name in SummerFiles)
                            if (File.Exists(Path.Combine(target, name))) File.Delete(Path.Combine(transaction.Stage, name));
                    }
                    transaction.Apply(GameProfile.MWC, false, null, true);
                }
                ModConsole.Log(LocalizationManager.Text("[BackupSave] MSC files copied to MWC.",
                    "[BackupSave] Arquivos do MSC copiados para o MWC."));
                return true;
            }
            catch (Exception ex)
            {
                GameIntegration.Error("MSC import failed", "Falha ao importar MSC", ex);
                if (reason.Length == 0) reason = LocalizationManager.Text("Check the save files and available space.",
                    "Confira os arquivos do save e o espaço disponível.");
                return false;
            }
        }

        private IEnumerable<string> ExternalBackups(GameProfile game)
        {
            string backup = Path.Combine(root, "Backup");
            string[] folders = {
                Path.Combine(manager.SavePath(game), "backups"),
                Path.Combine(backup, game.Code + "_Backup"),
                Path.Combine(Path.Combine(root, "RestorePoints"), game.Code + "_RestorePoints"),
                game == GameProfile.MSC ? backup : null
            };
            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder)) continue;
                foreach (string zip in Directory.GetFiles(folder, "*.zip")) yield return zip;
                foreach (string dir in Directory.GetDirectories(folder))
                    if (game.HasSave(dir)) yield return dir;
            }
        }

        public bool HasExternalBackups()
        {
            try
            {
                foreach (string path in ExternalBackups(GameProfile.For(GameIntegration.CurrentFolder))) return true;
            }
            catch (Exception ex)
            {
                GameIntegration.Error("Could not list imports", "Falha ao listar importações", ex);
            }
            return false;
        }

        public int ImportAllExternalBackups(int backupLimit)
            => ImportAllExternalBackups(backupLimit, out _, out _);

        internal int ImportAllExternalBackups(int backupLimit, out int duplicates, out int failures)
        {
            int count = 0;
            duplicates = 0;
            failures = 0;
            try
            {
                GameProfile game = GameProfile.For(GameIntegration.CurrentFolder);
                string prefix = LocalizationManager.Text("IMPORTED - ", "IMPORTADO - ");
                foreach (string source in ExternalBackups(game))
                {
                    string name = Directory.Exists(source) ? Path.GetFileName(source) : Path.GetFileNameWithoutExtension(source);
                    if (manager.ImportExternalBackupPath(game.Folder, source, prefix + name, backupLimit, false, true, out bool duplicate))
                        count++;
                    else if (duplicate) duplicates++;
                    else failures++;
                }
                ModConsole.Log("[BackupSave] " + count + LocalizationManager.Text(
                    " restore point(s) imported. Originals kept.", " ponto(s) importado(s). Originais preservados."));
            }
            catch (Exception ex)
            {
                failures++;
                GameIntegration.Error("Import failed", "Falha ao importar", ex);
            }
            return count;
        }
    }
}
