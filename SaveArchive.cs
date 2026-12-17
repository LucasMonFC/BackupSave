using System;
using System.IO;
using Ionic.Zip;

namespace BackupSave
{
    internal static class SaveArchive
    {
        private const string SettingsMarker = "BackupSave.Settings:";
        private static readonly char[] InvalidChars = Path.GetInvalidFileNameChars();

        public static bool ValidName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.IndexOfAny(InvalidChars) >= 0
                || name.IndexOf('/') >= 0 || name.IndexOf('\\') >= 0 || name.IndexOf(':') >= 0
                || name.EndsWith(".") || name.EndsWith(" ")) return false;
            string device = name.Split('.')[0].TrimEnd().ToUpperInvariant();
            if (device == "CON" || device == "PRN" || device == "AUX" || device == "NUL") return false;
            return !(device.Length == 4 && (device.StartsWith("COM") || device.StartsWith("LPT"))
                && char.IsDigit(device[3]));
        }

        public static void CheckLink(string path)
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Unexpected link: " + path);
        }

        internal static bool IsInside(string path, string directory)
        {
            string root = Path.GetFullPath(directory).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            return Path.GetFullPath(path).StartsWith(root, StringComparison.OrdinalIgnoreCase);
        }

        // A mod can use any extension, no extension, or an empty directory as a flag.
        private static void AddTree(ZipFile zip, string source, string relative)
        {
            CheckLink(source);
            FileSystemInfo[] entries = new DirectoryInfo(source).GetFileSystemInfos();
            if (entries.Length == 0 && relative.Length != 0) zip.AddDirectoryByName(relative);
            foreach (FileSystemInfo entry in entries)
            {
                if ((entry.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Unexpected link: " + entry.FullName);
                if (entry is DirectoryInfo)
                    AddTree(zip, entry.FullName, Path.Combine(relative, entry.Name));
                else
                    zip.AddFile(entry.FullName, relative);
            }
        }

        private static void AddSettings(ZipFile zip, GameProfile game, string source, string settings)
        {
            // Keep the extra settings separate even if a mod uses our old metadata folder name.
            zip.Comment = SettingsMarker;
            if (string.IsNullOrEmpty(settings) || !Directory.Exists(settings) || IsInside(settings, source)) return;
            string prefix = GameProfile.SettingsRoot;
            while (Directory.Exists(Path.Combine(source, prefix)) || File.Exists(Path.Combine(source, prefix)))
                prefix += "_";
            zip.Comment += prefix;
            AddTree(zip, settings, Path.Combine(prefix, game.SettingsId));
        }

        // Only publish a finished ZIP. A collision or a failed write leaves earlier copies intact.
        public static bool? Create(GameProfile game, string source, string settings, string destination)
        {
            if (IsInside(destination, source)) throw new IOException("ZIP inside save directory");
            CheckLink(source);
            if (!game.HasSave(source)) throw new IOException(game.MainFile);
            FileInfo main = new FileInfo(Path.Combine(source, game.MainFile));
            long originalLength = main.Length;
            DateTime originalTime = main.LastWriteTimeUtc;
            bool? permaDeath = GameIntegration.ValidateSave(main.FullName);
            string parent = Path.GetDirectoryName(destination);
            Directory.CreateDirectory(parent);
            CheckLink(parent);
            string temp = Path.Combine(parent, Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 65536))
                {
                    using (ZipFile zip = new ZipFile())
                    {
                        zip.CompressionLevel = Ionic.Zlib.CompressionLevel.Level3;
                        zip.AlternateEncoding = System.Text.Encoding.UTF8;
                        zip.AlternateEncodingUsage = ZipOption.AsNecessary;
                        zip.UseZip64WhenSaving = Zip64Option.AsNecessary;
                        AddTree(zip, source, "");
                        AddSettings(zip, game, source, settings);
                        zip.Save(stream);
                    }
                    stream.Position = 0;
                    using (ZipFile zip = ZipFile.Read(stream))
                    {
                        main.Refresh();
                        if (zip[game.MainFile] == null || zip[game.MainFile].UncompressedSize != originalLength
                            || main.Length != originalLength || main.LastWriteTimeUtc != originalTime)
                            throw new IOException(game.MainFile);
                    }
                }
                File.Move(temp, destination);
                return permaDeath;
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        // Compare entry metadata, not the ZIP timestamps regenerated on import.
        public static bool SameContents(string incoming, string existing)
        {
            try
            {
                using (ZipFile left = ZipFile.Read(incoming))
                using (ZipFile right = ZipFile.Read(existing))
                {
                    if (left.Count != right.Count) return false;
                    foreach (ZipEntry entry in left)
                    {
                        ZipEntry match = right[entry.FileName];
                        if (match == null || entry.UncompressedSize != match.UncompressedSize || entry.Crc != match.Crc)
                            return false;
                    }
                    return true;
                }
            }
            catch (ZipException) { return false; }
        }

        public static void Read(GameProfile game, string source, string stage)
        {
            CheckLink(source);
            string prefix = GameProfile.SettingsRoot;
            if (Directory.Exists(source))
            {
                if (IsInside(stage, source)) throw new IOException("Stage inside backup directory");
                CopyTree(source, stage);
            }
            else
            {
                using (ZipFile zip = ZipFile.Read(source))
                {
                    if (zip.Comment != null && zip.Comment.StartsWith(SettingsMarker, StringComparison.Ordinal))
                        prefix = zip.Comment.Substring(SettingsMarker.Length);
                    Extract(zip, stage);
                }
            }
            if (!game.HasSave(stage)) throw new IOException(game.MainFile);
            if (prefix.Length == 0) return;
            if (!ValidName(prefix) || !prefix.StartsWith(GameProfile.SettingsRoot, StringComparison.Ordinal))
                throw new IOException(prefix);
            string container = Path.Combine(stage, prefix);
            string settings = Path.Combine(container, game.SettingsId);
            if (Directory.Exists(settings))
            {
                Directory.Move(settings, SaveTransaction.SettingsStage(stage));
                if (Directory.GetFileSystemEntries(container).Length == 0) Directory.Delete(container);
            }
        }

        public static void CopyTree(string source, string destination)
        {
            CheckLink(source);
            Directory.CreateDirectory(destination);
            foreach (string file in Directory.GetFiles(source))
            {
                CheckLink(file);
                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
            }
            foreach (string child in Directory.GetDirectories(source))
                CopyTree(child, Path.Combine(destination, Path.GetFileName(child)));
        }

        private static long AvailableSpace(string stage)
        {
            try { return new DriveInfo(Path.GetPathRoot(stage)).AvailableFreeSpace; }
            // Unity's Windows Mono exposes DriveInfo but does not implement GetDrives.
            // FileStream still reports a full disk while writing to the isolated staging area.
            catch (NotImplementedException) { return long.MaxValue; }
        }

        private static void Extract(ZipFile zip, string stage)
        {
            long remaining = AvailableSpace(stage);
            foreach (ZipEntry entry in zip)
            {
                string name = entry.FileName.Replace('/', Path.DirectorySeparatorChar);
                if (entry.IsDirectory) name = name.TrimEnd(Path.DirectorySeparatorChar);
                foreach (string part in name.Split(Path.DirectorySeparatorChar))
                    if (!ValidName(part)) throw new IOException(name);

                string target = Path.Combine(stage, name);
                if (entry.IsDirectory)
                {
                    Directory.CreateDirectory(target);
                    continue;
                }
                if (entry.UncompressedSize < 0 || entry.UncompressedSize > remaining)
                    throw new IOException(name);
                remaining -= entry.UncompressedSize;
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                using (FileStream output = new FileStream(target, FileMode.CreateNew, FileAccess.Write))
                {
                    entry.Extract(output);
                    if (output.Length != entry.UncompressedSize) throw new IOException(name);
                }
            }
        }
    }
}
