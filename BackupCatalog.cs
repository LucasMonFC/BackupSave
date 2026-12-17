using System;
using System.Collections.Generic;
using System.IO;

namespace BackupSave
{
    internal sealed class BackupCatalog
    {
        private readonly GameProfile game;
        public readonly string Root;
        public readonly string Automatic;
        public readonly string Points;
        private readonly string otherPoints;

        public BackupCatalog(string root, GameProfile game)
        {
            this.game = game;
            Root = Path.Combine(Path.Combine(root, "BackupSave"), game.Code + " BackupSave");
            Automatic = Path.Combine(Root, "Backups");
            string en = Path.Combine(Root, "Restoration Point");
            string pt = Path.Combine(Root, "Ponto de Restauração");
            // Write in the active language, but keep points from both folders accessible.
            Points = LocalizationManager.Text(en, pt);
            otherPoints = Points == en ? pt : en;
        }

        public static string NameOf(FileSystemInfo item)
        {
            return item is DirectoryInfo ? item.Name : Path.GetFileNameWithoutExtension(item.Name);
        }

        public static string ItemPath(string folder, string name)
        {
            if (!SaveArchive.ValidName(name)) throw new ArgumentException("Invalid backup name");
            return Path.Combine(folder, name);
        }

        public string UniqueName(string name, bool point, string importedZip = null)
        {
            if (!SaveArchive.ValidName(name)) throw new ArgumentException("Invalid backup name");
            string candidate = name;
            FileSystemInfo existing;
            for (int index = 2; (existing = Resolve(candidate, point)) != null; index++)
            {
                if (importedZip != null && existing is FileInfo && SaveArchive.SameContents(importedZip, existing.FullName))
                    return null;
                candidate = name + " (" + index + ")";
            }
            return candidate;
        }

        public FileSystemInfo Resolve(string name, bool point)
        {
            if (!SaveArchive.ValidName(name)) return null;
            FileSystemInfo found = null;
            foreach (string folder in Folders(point))
            {
                string path = ItemPath(folder, name);
                if (Directory.Exists(path)) found = Newest(found, new DirectoryInfo(path));
                if (File.Exists(path + ".zip")) found = Newest(found, new FileInfo(path + ".zip"));
            }
            return found;
        }

        private static FileSystemInfo Newest(FileSystemInfo first, FileSystemInfo second)
        {
            return first == null || second.LastWriteTimeUtc > first.LastWriteTimeUtc ? second : first;
        }

        private IEnumerable<string> Folders(bool point)
        {
            yield return point ? Points : Automatic;
            if (point) yield return otherPoints;
        }

        public List<FileSystemInfo> List(bool point)
        {
            var entries = new Dictionary<string, FileSystemInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (string folder in Folders(point))
            {
                if (!Directory.Exists(folder)) continue;
                SaveArchive.CheckLink(folder);
                foreach (FileSystemInfo item in new DirectoryInfo(folder).GetFileSystemInfos())
                {
                    if ((item.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                    if (item is DirectoryInfo ? !game.HasSave(item.FullName)
                        : !item.Extension.Equals(".zip", StringComparison.OrdinalIgnoreCase)) continue;
                    string name = NameOf(item);
                    if (!SaveArchive.ValidName(name)) continue;
                    FileSystemInfo previous;
                    entries.TryGetValue(name, out previous);
                    entries[name] = Newest(previous, item);
                }
            }

            var items = new List<FileSystemInfo>(entries.Values);
            items.Sort((a, b) => b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc));
            return items;
        }

        public bool Delete(FileSystemInfo item)
        {
            if (item == null) return false;
            try
            {
                SaveArchive.CheckLink(item.FullName);
                if (item is DirectoryInfo)
                {
                    if (!game.HasSave(item.FullName)) return false;
                    Directory.Delete(item.FullName, true);
                }
                else item.Delete();
                return true;
            }
            catch (Exception ex)
            {
                GameIntegration.Error("Could not delete backup", "Falha ao excluir backup", ex);
                return false;
            }
        }

        public void Trim(int limit, string protect)
        {
            if (limit <= 0) return;
            try
            {
                List<FileSystemInfo> items = List(false);
                for (int i = items.Count - 1, count = items.Count; count > limit && i >= 0; i--)
                {
                    if (NameOf(items[i]).Equals(protect, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!Delete(items[i])) break;
                    count--;
                }
            }
            catch (Exception ex)
            {
                GameIntegration.Error("Could not apply backup limit", "Falha ao aplicar limite de backups", ex);
            }
        }
    }
}
