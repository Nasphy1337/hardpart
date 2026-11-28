using System;
using System.Collections.Generic;
using System.IO;

namespace osu_trainer
{
    sealed class TrainerCleanup
    {
        public List<string> Removed = new List<string>();
        public List<string> Failed = new List<string>();
        public List<string> AudioRemoved = new List<string>();
    }

    static class TrainerMaps
    {
        public const string Tag = "osutrainer";
        public const string OwnTag = "hardpart";

        public static List<string> Find(string songsFolder)
        {
            var found = new List<string>();
            if (string.IsNullOrEmpty(songsFolder) || !Directory.Exists(songsFolder))
                return found;
            string root = Path.GetFullPath(songsFolder);
            string[] files;
            try
            {
                files = Directory.GetFiles(root, "*.osu", SearchOption.AllDirectories);
            }
            catch (Exception)
            {
                return found;
            }
            foreach (string file in files)
            {
                try
                {
                    if (IsTrainerDifficulty(file, root))
                        found.Add(file);
                }
                catch (Exception)
                {
                }
            }
            found.Sort(StringComparer.OrdinalIgnoreCase);
            return found;
        }

        public static TrainerCleanup Delete(string songsFolder, IList<string> files)
        {
            var result = new TrainerCleanup();
            if (string.IsNullOrEmpty(songsFolder) || !Directory.Exists(songsFolder))
                return result;
            string root = Path.GetFullPath(songsFolder);
            var removedDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string file in files)
            {
                string full = UnderRoot(root, file);
                if (full == null || !IsTrainerDifficulty(full, root))
                {
                    result.Failed.Add(file);
                    continue;
                }
                try
                {
                    Recycle(full);
                    result.Removed.Add(full);
                    removedDirs.Add(Path.GetDirectoryName(full));
                }
                catch (Exception)
                {
                    result.Failed.Add(full);
                }
            }
            RemoveOrphanAudio(root, removedDirs, result);
            return result;
        }

        public static bool IsTrainerDifficulty(string path, string songsRoot)
        {
            string full = UnderRoot(songsRoot, path);
            if (full == null)
                return false;
            if (!full.EndsWith(".osu", StringComparison.OrdinalIgnoreCase))
                return false;
            if (!File.Exists(full))
                return false;
            return HasTrainerTag(full);
        }

        static bool HasTrainerTag(string path)
        {
            int lines = 0;
            string version = "";
            string tags = null;
            foreach (string line in File.ReadLines(path))
            {
                lines++;
                if (lines > 160 || line.StartsWith("[Events]", StringComparison.Ordinal) || line.StartsWith("[TimingPoints]", StringComparison.Ordinal))
                    break;
                if (line.StartsWith("Version:", StringComparison.OrdinalIgnoreCase))
                    version = line.Substring("Version:".Length).Trim();
                if (line.StartsWith("Tags:", StringComparison.OrdinalIgnoreCase))
                    tags = line.Substring("Tags:".Length);
            }
            if (tags == null)
                return false;
            bool shared = false;
            foreach (string token in tags.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (string.Equals(token, OwnTag, StringComparison.OrdinalIgnoreCase))
                    return true;
                if (string.Equals(token, Tag, StringComparison.OrdinalIgnoreCase))
                    shared = true;
            }
            return shared && HasCutWord(version);
        }

        public static bool HasCutWord(string version)
        {
            if (string.IsNullOrEmpty(version))
                return false;
            foreach (string token in version.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (string.Equals(token, "spike", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(token, "onward", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(token, "cut", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public static bool FolderUsesAudio(string audioFile)
        {
            if (string.IsNullOrEmpty(audioFile))
                return true;
            string full;
            try
            {
                full = Path.GetFullPath(audioFile);
            }
            catch (Exception)
            {
                return true;
            }
            string folder = Path.GetDirectoryName(full);
            string name = Path.GetFileName(full);
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                return true;
            string[] files;
            try
            {
                files = Directory.GetFiles(folder, "*.osu");
            }
            catch (Exception)
            {
                return true;
            }
            foreach (string osu in files)
            {
                try
                {
                    if (ReferencesAudio(osu, name))
                        return true;
                }
                catch (Exception)
                {
                    return true;
                }
            }
            return false;
        }

        public static void RecycleFile(string path)
        {
            Recycle(path);
        }

        static void Recycle(string path)
        {
            Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(
                path,
                Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
        }

        static void RemoveOrphanAudio(string root, HashSet<string> dirs, TrainerCleanup result)
        {
            string manifestPath = Path.Combine(root, "modified_mp3_list.txt");
            if (!File.Exists(manifestPath))
                return;
            string[] lines;
            try
            {
                lines = File.ReadAllLines(manifestPath);
            }
            catch (Exception)
            {
                return;
            }
            var keep = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in lines)
            {
                int split = line.IndexOf(" | ", StringComparison.Ordinal);
                if (split <= 0)
                {
                    if (line.Length > 0)
                        keep.Add(line);
                    continue;
                }
                string relative = line.Substring(0, split).Trim();
                string absolute = UnderRoot(root, Path.Combine(root, relative));
                if (absolute == null || !absolute.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
                {
                    keep.Add(line);
                    continue;
                }
                if (!seen.Add(absolute))
                    continue;
                if (!File.Exists(absolute))
                    continue;
                string folder = Path.GetDirectoryName(absolute);
                if (!dirs.Contains(folder))
                {
                    keep.Add(line);
                    continue;
                }
                if (AudioStillUsed(folder, Path.GetFileName(absolute)))
                {
                    keep.Add(line);
                    continue;
                }
                try
                {
                    Recycle(absolute);
                    result.AudioRemoved.Add(absolute);
                }
                catch (Exception)
                {
                    keep.Add(line);
                    result.Failed.Add(absolute);
                }
            }
            try
            {
                File.WriteAllLines(manifestPath, keep);
            }
            catch (Exception)
            {
            }
        }

        static bool AudioStillUsed(string folder, string audioName)
        {
            if (!Directory.Exists(folder))
                return true;
            foreach (string osu in Directory.GetFiles(folder, "*.osu"))
            {
                if (ReferencesAudio(osu, audioName))
                    return true;
            }
            return false;
        }

        static bool ReferencesAudio(string path, string audioName)
        {
            int lines = 0;
            foreach (string line in File.ReadLines(path))
            {
                lines++;
                if (lines > 80)
                    return false;
                if (!line.StartsWith("AudioFilename:", StringComparison.OrdinalIgnoreCase))
                    continue;
                string name = line.Substring("AudioFilename:".Length).Trim();
                return string.Equals(name, audioName, StringComparison.OrdinalIgnoreCase);
            }
            return false;
        }

        static string UnderRoot(string root, string path)
        {
            if (string.IsNullOrEmpty(path))
                return null;
            string fullRoot;
            string full;
            try
            {
                fullRoot = Path.GetFullPath(root);
                full = Path.GetFullPath(path);
            }
            catch (Exception)
            {
                return null;
            }
            string prefix = fullRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return null;
            return full;
        }
    }
}
