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

        /// <summary>
        /// Extracts an archive into data\, overwriting older files. A single leading
        /// "data/" folder (common in save packs from elsewhere) is stripped. Returns the
        /// number of files written. Refuses entries that would land outside data\.
        /// </summary>
        public static int Import(string root, string zipPath)
        {
            string dir = DataDir(root);
            Directory.CreateDirectory(dir);
            string baseDir = Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

            int files = 0;
            using (ZipArchive archive = ZipFile.OpenRead(zipPath))
            {
                string prefix = DetectDataPrefix(archive);
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    string name = entry.FullName.Replace('\\', '/');
                    if (prefix.Length > 0 && name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        name = name.Substring(prefix.Length);
                    if (name.Length == 0) continue;

                    string target = Path.GetFullPath(Path.Combine(dir, name.Replace('/', Path.DirectorySeparatorChar)));
                    if (!target.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Archive entry points outside the save folder: " + entry.FullName);

                    if (name.EndsWith("/", StringComparison.Ordinal))
                    {
                        Directory.CreateDirectory(target);
                        continue;
                    }

                    string parent = Path.GetDirectoryName(target);
                    if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                    entry.ExtractToFile(target, true);
                    files++;
                }
            }
            return files;
        }

        /// <summary>Returns "data/" when every entry lives under it, otherwise "".</summary>
        private static string DetectDataPrefix(ZipArchive archive)
        {
            bool any = false;
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                any = true;
                string normalized = entry.FullName.Replace('\\', '/');
                if (!normalized.StartsWith("data/", StringComparison.OrdinalIgnoreCase)) return "";
            }
            return any ? "data/" : "";
        }
    }
}
