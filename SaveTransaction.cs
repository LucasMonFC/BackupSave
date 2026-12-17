using System;
using System.Collections.Generic;
using System.IO;

namespace BackupSave
{
    // Work next to the saves so file moves stay on the same volume.
    internal sealed class SaveTransaction : IDisposable
    {
        private readonly string work;
        private readonly string destination;
        private readonly List<string> originals = new List<string>();
        private readonly List<string> installed = new List<string>();
        private readonly List<string> createdFolders = new List<string>();
        private bool keepOriginals;
        public readonly string Stage;
        public string ExtraSettings => SettingsStage(Stage);
        internal static string SettingsStage(string stage) => Path.Combine(Path.GetDirectoryName(stage), "settings");

        public SaveTransaction(string destination)
        {
            this.destination = destination;
            work = Path.Combine(Path.GetDirectoryName(destination), "BackupSave-" + Guid.NewGuid().ToString("N"));
            Stage = Path.Combine(work, "stage");
            Directory.CreateDirectory(Stage);
        }

        public void Apply(GameProfile game, bool keepGraves, string settings, bool fromSummer = false)
        {
            GameProfile incoming = fromSummer ? GameProfile.MSC : game;
            if (!incoming.HasSave(Stage))
                throw new IOException("Incomplete save");
            GameIntegration.ValidateSave(Path.Combine(Stage, incoming.MainFile));
            Directory.CreateDirectory(destination);
            SaveArchive.CheckLink(destination);
            if (!string.IsNullOrEmpty(settings) && Directory.Exists(ExtraSettings)
                && SaveArchive.IsInside(settings, destination))
            {
                // Older ZIPs could also include a separate copy of the same Mods folder.
                string local = Path.Combine(Stage, Path.GetFullPath(settings).Substring(destination.Length + 1));
                if (!Directory.Exists(local))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(local));
                    Directory.Move(ExtraSettings, local);
                }
                settings = null;
            }
            bool replace = !fromSummer || game.HasSave(destination);
            try
            {
                // Only vanilla root files have known deletion semantics. Merge mod data by path.
                if (replace)
                {
                    foreach (string path in Directory.GetFiles(destination))
                    {
                        string name = Path.GetFileName(path);
                        if (keepGraves && name.Equals(GameProfile.Graveyard, StringComparison.OrdinalIgnoreCase)) continue;
                        if (game.Owns(name) && !File.Exists(Path.Combine(Stage, name))) SaveOriginal(path);
                    }
                }
                InstallTree(Stage, destination, keepGraves);
                if (!string.IsNullOrEmpty(settings) && Directory.Exists(ExtraSettings))
                    ReplaceSettings(ExtraSettings, settings);
            }
            catch
            {
                keepOriginals = true;
                try
                {
                    foreach (string target in installed) File.Delete(target);
                    foreach (string target in originals) File.Move(OriginalPath(target), target);
                    for (int i = createdFolders.Count - 1; i >= 0; i--) Directory.Delete(createdFolders[i]);
                    keepOriginals = false;
                }
                catch (Exception error)
                {
                    throw new IOException("Recovery files: " + work + "\n" + error.Message, error);
                }
                throw;
            }
        }

        private string OriginalPath(string target)
        {
            return Path.Combine(Path.Combine(work, "originals"), target.Substring(destination.Length + 1));
        }

        private void SaveOriginal(string target)
        {
            SaveArchive.CheckLink(target);
            string original = OriginalPath(target);
            Directory.CreateDirectory(Path.GetDirectoryName(original));
            File.Move(target, original);
            originals.Add(target);
        }

        private void InstallTree(string source, string folder, bool keepGraves)
        {
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
                createdFolders.Add(folder);
            }
            SaveArchive.CheckLink(folder);
            foreach (string file in Directory.GetFiles(source))
            {
                string name = Path.GetFileName(file);
                if (keepGraves && name.Equals(GameProfile.Graveyard, StringComparison.OrdinalIgnoreCase)) continue;
                string target = Path.Combine(folder, name);
                if (File.Exists(target))
                {
                    try { SaveOriginal(target); }
                    catch (IOException)
                    {
                        // A loaded mod can lock its DLL. Leave it alone only if it is byte-identical.
                        SaveArchive.CheckLink(target);
                        if (SameBytes(file, target)) continue;
                        throw;
                    }
                }
                File.Move(file, target);
                installed.Add(target);
            }
            foreach (string child in Directory.GetDirectories(source))
                InstallTree(child, Path.Combine(folder, Path.GetFileName(child)), false);
        }

        private static bool SameBytes(string source, string target)
        {
            using (FileStream a = File.OpenRead(source))
            using (FileStream b = File.OpenRead(target))
            {
                if (a.Length != b.Length) return false;
                byte[] left = new byte[32768], right = new byte[32768];
                int count;
                while ((count = a.Read(left, 0, left.Length)) > 0)
                {
                    if (b.Read(right, 0, count) != count) return false;
                    for (int i = 0; i < count; i++)
                        if (left[i] != right[i]) return false;
                }
                return b.Position == b.Length;
            }
        }

        private static void ReplaceSettings(string staged, string settings)
        {
            string temp = settings + "." + Guid.NewGuid().ToString("N");
            string old = temp + ".old";
            try
            {
                SaveArchive.CopyTree(staged, temp);
                if (Directory.Exists(settings))
                {
                    SaveArchive.CheckLink(settings);
                    Directory.Move(settings, old);
                }
                try
                {
                    Directory.Move(temp, settings);
                }
                catch
                {
                    if (Directory.Exists(old)) Directory.Move(old, settings);
                    throw;
                }
                Cleanup(old);
            }
            finally
            {
                Cleanup(temp);
            }
        }

        private static void Cleanup(string path)
        {
            try
            {
                if (Directory.Exists(path)) Directory.Delete(path, true);
            }
            catch (Exception ex)
            {
                GameIntegration.Error("Could not clean up " + path, "Falha ao limpar " + path, ex);
            }
        }

        public void Dispose()
        {
            if (!keepOriginals) Cleanup(work);
        }
    }
}
