using System;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;

namespace RizzAmd
{
    /// <summary>ZIP export/import of the game save folder (data\).</summary>
    internal static class SaveArchive
    {
        private static readonly Regex ContainerIdRx = new Regex("^[0-9A-Fa-f]{12,24}$", RegexOptions.Compiled);

        public static string DataDir(string root)
        {
            return Path.Combine(root, "data");
        }

        /// <summary>The folder the title actually reads: data\&lt;title id&gt;\saves when present.</summary>
        public static string SavesRoot(string root)
        {
            string data = DataDir(root);
            if (!Directory.Exists(data)) return data;
            try
            {
                foreach (string dir in Directory.GetDirectories(data))
                {
                    if (Directory.Exists(Path.Combine(dir, "saves"))) return Path.Combine(dir, "saves");
                }
            }
            catch { }
            return data;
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
        /// Extracts an archive into the save tree, overwriting older files. A leading
        /// "data/" folder is stripped. A zip that holds only a save container (such as
        /// <c>0009000000000001\...</c>) is placed under <c>data\&lt;title&gt;\saves\</c>,
        /// which is where the title looks for it. Returns the number of files written.
        /// </summary>
        public static int Import(string root, string zipPath)
        {
            string dataDir = DataDir(root);
            Directory.CreateDirectory(dataDir);

            using (ZipArchive archive = ZipFile.OpenRead(zipPath))
            {
                string prefix = DetectDataPrefix(archive);
                string targetRoot = ChooseTargetRoot(root, dataDir, archive, prefix);
                string baseDir = Path.GetFullPath(targetRoot).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

                int files = 0;
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    string name = entry.FullName.Replace('\\', '/');
                    if (prefix.Length > 0 && name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        name = name.Substring(prefix.Length);
                    if (name.Length == 0) continue;

                    string target = Path.GetFullPath(Path.Combine(targetRoot, name.Replace('/', Path.DirectorySeparatorChar)));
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
                return files;
            }
        }

        /// <summary>
        /// Full data\ exports land in data\. A save-only archive (container folder such as
        /// 0009000000000001) lands in the title's saves\ folder instead.
        /// </summary>
        private static string ChooseTargetRoot(string root, string dataDir, ZipArchive archive, string prefix)
        {
            string savesRoot = SavesRoot(root);
            if (string.Equals(savesRoot, dataDir, StringComparison.OrdinalIgnoreCase)) return dataDir;

            bool hasTitleFolder = false;
            bool hasContainer = false;
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                string name = entry.FullName.Replace('\\', '/');
                if (prefix.Length > 0 && name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    name = name.Substring(prefix.Length);
                if (name.Length == 0) continue;

                int slash = name.IndexOf('/');
                string first = slash < 0 ? name : name.Substring(0, slash);
                if (Directory.Exists(Path.Combine(dataDir, first, "saves"))) hasTitleFolder = true;
                if (ContainerIdRx.IsMatch(first)) hasContainer = true;
            }

            if (!hasTitleFolder && hasContainer) return savesRoot;
            return dataDir;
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
