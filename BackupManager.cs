using System;
using System.IO;

namespace BackupSave
{
    public sealed class BackupManager
    {
        private readonly string root;

        public BackupManager(string mscSavesPath, LocalizationManager localizationManager = null)
        {
            root = Path.GetFullPath(mscSavesPath);
        }

        internal string SavePath(GameProfile game) => Path.Combine(root, game.Folder);
        private BackupCatalog Catalog(string folder) => new BackupCatalog(root, GameProfile.For(folder));

        public string GetBackupRootPath(string gameFolder) => Catalog(gameFolder).Root;

        internal void EnsureRestorePointFolder(string gameFolder)
        {
            try
            {
                string folder = GetRestorePointPath(gameFolder);
                Directory.CreateDirectory(folder);
                SaveArchive.CheckLink(folder);
            }
            catch (Exception ex)
            {
                GameIntegration.Error("Could not prepare restore point folder",
                    "Falha ao preparar a pasta de pontos de restauração", ex);
            }
        }

        public string GetBackupPath(string gameFolder, string backupName = "")
        {
            string folder = Catalog(gameFolder).Automatic;
            return string.IsNullOrEmpty(backupName) ? folder : BackupCatalog.ItemPath(folder, backupName);
        }

        public string GetRestorePointPath(string gameFolder, string restorePointName = "")
        {
            BackupCatalog catalog = Catalog(gameFolder);
            if (string.IsNullOrEmpty(restorePointName)) return catalog.Points;
            FileSystemInfo item = catalog.Resolve(restorePointName, true);
            return BackupCatalog.ItemPath(item == null ? catalog.Points : Path.GetDirectoryName(item.FullName), restorePointName);
        }

        public bool ValidateSaveFiles(string gameFolder)
        {
            GameProfile game = GameProfile.For(gameFolder);
            return game.HasSave(SavePath(game));
        }

        public string GetCharacterFirstName(string gameFolder) => GameIntegration.FirstName(GameProfile.For(gameFolder));

        public bool DoBackup(string gameFolder, string customBackupName, int backupLimit = 50, string characterFirstName = "")
            => CreateAutomatic(gameFolder, customBackupName, backupLimit, characterFirstName, out _) != null;

        internal string CreateAutomatic(string folder, string label, int limit, string firstName, out bool? permaDeath)
        {
            if (!string.IsNullOrEmpty(firstName))
            {
                foreach (char c in Path.GetInvalidFileNameChars()) firstName = firstName.Replace(c, '_');
                if (firstName.Length > 40) firstName = firstName.Substring(0, 40);
                label = string.IsNullOrEmpty(label) ? firstName : firstName + " - " + label;
            }
            return Create(folder, label, false, limit, out permaDeath);
        }

        public string CreateRestorePoint(string gameFolder, string restorePointName)
            => Create(gameFolder, restorePointName, true, 0, out _);

        private string Create(string folder, string label, bool point, int limit, out bool? permaDeath)
        {
            permaDeath = null;
            try
            {
                GameProfile game = GameProfile.For(folder);
                BackupCatalog catalog = Catalog(folder);
                string prefix = string.IsNullOrEmpty(label) ? "" : label.Trim() + " - ";
                string name = catalog.UniqueName(prefix + DateTime.Now.ToString("dd.MM.yyyy HH-mm-ss"), point);
                string destination = Path.Combine(point ? catalog.Points : catalog.Automatic, name + ".zip");
                permaDeath = SaveArchive.Create(game, SavePath(game), GameIntegration.SettingsFolder(game), destination);
                if (!point) catalog.Trim(limit, name);
                return name;
            }
            catch (Exception ex)
            {
                GameIntegration.Error("Could not create backup", "Falha ao criar backup", ex);
                return null;
            }
        }

        public void ManageBackupLimit(string gameFolder, int backupLimit) => Catalog(gameFolder).Trim(backupLimit, null);

        public bool RestoreLatestBackupAuto(string gameFolder, bool preserveGraveyard = false)
            => Restore(gameFolder, GetLatestBackupName(gameFolder), false, preserveGraveyard);

        public bool RestoreBackupByName(string gameFolder, string backupName)
            => Restore(gameFolder, backupName, false, false);

        public bool RestoreRestorePointByName(string gameFolder, string restorePointName)
            => Restore(gameFolder, restorePointName, true, false);

        internal bool Restore(string folder, string name, bool point, bool keepGraves)
        {
            try
            {
                GameProfile game = GameProfile.For(folder);
                FileSystemInfo item = Catalog(folder).Resolve(name, point);
                if (item == null) return false;
                using (var transaction = new SaveTransaction(SavePath(game)))
                {
                    SaveArchive.Read(game, item.FullName, transaction.Stage);
                    transaction.Apply(game, keepGraves, GameIntegration.SettingsFolder(game));
                }
                return true;
            }
            catch (Exception ex)
            {
                GameIntegration.Error("Restore failed", "Falha na restauração", ex);
                return false;
            }
        }

        public bool DeleteBackupByName(string gameFolder, string backupName) => Delete(gameFolder, backupName, false);
        public bool DeleteRestorePointByName(string gameFolder, string restorePointName) => Delete(gameFolder, restorePointName, true);

        private bool Delete(string folder, string name, bool point)
        {
            BackupCatalog catalog = Catalog(folder);
            return catalog.Delete(catalog.Resolve(name, point));
        }

        public bool DeleteMeshSaveFile(string gameFolder) => DeleteMeshSaveFile(gameFolder, out _);

        internal bool DeleteMeshSaveFile(string gameFolder, out bool missing)
        {
            missing = false;
            try
            {
                string file = Path.Combine(SavePath(GameProfile.For(gameFolder)), "meshsave.txt");
                if (!File.Exists(file))
                {
                    missing = true;
                    return false;
                }
                File.Delete(file);
                return true;
            }
            catch (Exception ex)
            {
                GameIntegration.Error("Could not delete meshsave.txt", "Falha ao excluir meshsave.txt", ex);
                return false;
            }
        }

        private string[] Names(string folder, bool point)
        {
            try
            {
                return Catalog(folder).List(point).ConvertAll(BackupCatalog.NameOf).ToArray();
            }
            catch (Exception ex)
            {
                GameIntegration.Error("Could not list backups", "Falha ao listar backups", ex);
                return new string[0];
            }
        }

        public string GetLatestBackupName(string gameFolder)
        {
            string[] names = GetBackupList(gameFolder);
            return names.Length > 0 ? names[0] : "";
        }

        public string[] GetBackupList(string gameFolder) => Names(gameFolder, false);
        public string[] GetRestorePointList(string gameFolder) => Names(gameFolder, true);

        public bool ImportExternalBackupPath(string externalBackupPath, string importedName, int backupLimit, bool manageLimit = true)
            => ImportExternalBackupPath(GameProfile.Summer, externalBackupPath, importedName, backupLimit, manageLimit);

        public bool ImportExternalBackupPath(string gameFolder, string externalBackupPath, string importedName,
            int backupLimit, bool manageLimit = true, bool asRestorePoint = false)
            => ImportExternalBackupPath(gameFolder, externalBackupPath, importedName, backupLimit, manageLimit, asRestorePoint, out _);

        internal bool ImportExternalBackupPath(string gameFolder, string externalBackupPath, string importedName,
            int backupLimit, bool manageLimit, bool asRestorePoint, out bool duplicate)
        {
            duplicate = false;
            try
            {
                GameProfile game = GameProfile.For(gameFolder);
                BackupCatalog catalog = Catalog(gameFolder);
                string name;
                using (var transaction = new SaveTransaction(SavePath(game)))
                {
                    SaveArchive.Read(game, externalBackupPath, transaction.Stage);
                    string zip = Path.Combine(Path.GetDirectoryName(transaction.Stage), "import.zip");
                    SaveArchive.Create(game, transaction.Stage, transaction.ExtraSettings, zip);
                    name = catalog.UniqueName(importedName, asRestorePoint, zip);
                    if (name == null)
                    {
                        duplicate = true;
                        return false;
                    }
                    string folder = asRestorePoint ? catalog.Points : catalog.Automatic;
                    Directory.CreateDirectory(folder);
                    SaveArchive.CheckLink(folder);
                    File.Move(zip, Path.Combine(folder, name + ".zip"));
                }
                if (manageLimit && !asRestorePoint) catalog.Trim(backupLimit, name);
                return true;
            }
            catch (Exception ex)
            {
                GameIntegration.Error("Import failed", "Falha ao importar", ex);
                return false;
            }
        }
    }
}
