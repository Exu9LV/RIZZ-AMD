using System;
using System.IO;
using System.IO.Compression;

namespace RizzAmd
{
    /// <summary>ZIP export/import of the game save folder (data\).</summary>
    internal static class SaveArchive
    {
        public static string DataDir(string root)
        {
            return Path.Combine(root, "data");
        }

        public static bool HasSaves(string root)
        {
            string dir = DataDir(root);
            if (!Directory.Exists(dir)) return false;
            return Directory.GetFileSystemEntries(dir).Length > 0;
        }

        public static string Export(string root, string tag)
        {
            string dir = DataDir(root);
            string backup = Path.Combine(root, "saves-backup");
            Directory.CreateDirectory(backup);
            string file = Path.Combine(backup, "rizz-save-" + tag + ".zip");
            if (File.Exists(file)) File.Delete(file);
            ZipFile.CreateFromDirectory(dir, file, CompressionLevel.Optimal, false);
            return file;
        }

        /// <summary>Extracts every entry, overwriting older files, and refuses paths outside data\.</summary>
        public static void Import(string root, string zipPath)
        {
            string dir = DataDir(root);
            Directory.CreateDirectory(dir);
            string baseDir = Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

            using (ZipArchive archive = ZipFile.OpenRead(zipPath))
            {
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    string target = Path.GetFullPath(Path.Combine(dir, entry.FullName));
                    if (!target.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Archive entry points outside the save folder: " + entry.FullName);

                    if (entry.FullName.EndsWith("/", StringComparison.Ordinal))
                    {
                        Directory.CreateDirectory(target);
                        continue;
                    }

                    string parent = Path.GetDirectoryName(target);
                    if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                    entry.ExtractToFile(target, true);
                }
            }
        }
    }
}
