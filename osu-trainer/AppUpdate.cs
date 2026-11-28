using Newtonsoft.Json.Linq;
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace osu_trainer
{
    static class AppUpdate
    {
        const int ApiTimeoutMs = 20000;
        const int DownloadTimeoutMs = 120000;
        const int MaxZipBytes = 80 * 1024 * 1024;
        static bool asked;

        public static void CheckAsync(Form owner)
        {
            if (owner == null || asked)
                return;
            asked = true;
            string folder = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string errorPath = Path.Combine(folder, "update-error.txt");
            if (File.Exists(errorPath))
            {
                string message = File.ReadAllText(errorPath);
                try
                {
                    File.Delete(errorPath);
                }
                catch (Exception)
                {
                }
                MessageBox.Show(owner, string.IsNullOrWhiteSpace(message) ? "The last update did not copy." : message, "Update failed");
            }
            Task.Run(() =>
            {
                try
                {
                    Offer offer = Look(folder);
                    if (offer == null)
                        return;
                    owner.BeginInvoke(new Action(() => OfferUpdate(owner, offer)));
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.Message);
                }
            });
        }

        static Offer Look(string folder)
        {
            string versionPath = Path.Combine(folder, "version.txt");
            if (!File.Exists(versionPath))
                return null;
            string repo = null;
            string current = null;
            bool enabled = true;
            foreach (string line in File.ReadAllLines(versionPath))
            {
                int split = line.IndexOf(':');
                if (split <= 0)
                    continue;
                string key = line.Substring(0, split).Trim().ToLowerInvariant();
                string value = line.Substring(split + 1).Trim();
                if (key == "github repository name")
                    repo = value;
                else if (key == "current version")
                    current = value;
                else if (key == "check for updates" && (value.Equals("false", StringComparison.OrdinalIgnoreCase) || value.Equals("no", StringComparison.OrdinalIgnoreCase)))
                    enabled = false;
            }
            if (!enabled || string.IsNullOrEmpty(repo) || string.IsNullOrEmpty(current))
                return null;
            if (!IsRepoName(repo))
                return null;

            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            using (var http = new HttpClient())
            {
                http.Timeout = TimeSpan.FromMilliseconds(ApiTimeoutMs);
                http.DefaultRequestHeaders.UserAgent.ParseAdd("hardpart");
                string json = http.GetStringAsync("https://api.github.com/repos/" + repo + "/releases/latest").Result;
                var release = JObject.Parse(json);
                string tag = (string)release["tag_name"];
                if (!ReleaseVersion.IsNewer(tag, current))
                    return null;
                string asset = null;
                string digest = null;
                if (!WindowsZip(release["assets"] as JArray, repo, out asset, out digest))
                    return null;
                return new Offer
                {
                    Notes = (string)release["body"] ?? "",
                    Tag = tag,
                    AssetUrl = asset,
                    Digest = digest,
                    Folder = folder
                };
            }
        }

        static void OfferUpdate(Form owner, Offer offer)
        {
            using (var dialog = new UpdaterForm(string.IsNullOrWhiteSpace(offer.Notes) ? offer.Tag : offer.Notes))
            {
                if (dialog.ShowDialog(owner) != DialogResult.OK)
                {
                    if (dialog.DoNotCheckForUpdates)
                        WriteCheck(offer.Folder, false);
                    return;
                }
                bool keepChecking = !dialog.DoNotCheckForUpdates;
                owner.UseWaitCursor = true;
                Task.Run(() =>
                {
                    try
                    {
                        string extracted = Download(offer);
                        WriteCheck(extracted, keepChecking);
                        StartSwap(extracted, offer.Folder);
                        owner.BeginInvoke(new Action(() => Application.Exit()));
                    }
                    catch (Exception ex)
                    {
                        owner.BeginInvoke(new Action(() =>
                        {
                            owner.UseWaitCursor = false;
                            MessageBox.Show(owner, ex.Message, "Update failed");
                        }));
                    }
                });
            }
        }

        static string Download(Offer offer)
        {
            string root = Path.Combine(Path.GetTempPath(), "hardpart-update-" + Process.GetCurrentProcess().Id);
            string zipPath = Path.Combine(root, "release.zip");
            string extract = Path.Combine(root, "files");
            Directory.CreateDirectory(root);
            using (var http = new HttpClient())
            {
                http.Timeout = TimeSpan.FromMilliseconds(DownloadTimeoutMs);
                http.DefaultRequestHeaders.UserAgent.ParseAdd("hardpart");
                using (var response = http.GetAsync(offer.AssetUrl, HttpCompletionOption.ResponseHeadersRead).Result)
                {
                    response.EnsureSuccessStatusCode();
                    using (var input = response.Content.ReadAsStreamAsync().Result)
                    using (var output = File.Create(zipPath))
                    {
                        var buffer = new byte[81920];
                        int read;
                        int total = 0;
                        while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            total += read;
                            if (total > MaxZipBytes)
                                throw new IOException("The release archive is too large.");
                            output.Write(buffer, 0, read);
                        }
                    }
                }
            }
            if (!string.IsNullOrEmpty(offer.Digest) && !HashMatches(zipPath, offer.Digest))
                throw new IOException("The release archive hash does not match.");
            ExtractSafe(zipPath, extract);
            return extract;
        }

        static bool HashMatches(string path, string digest)
        {
            const string prefix = "sha256:";
            if (!digest.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || digest.Length != prefix.Length + 64)
                return false;
            string expected = digest.Substring(prefix.Length);
            using (var sha = SHA256.Create())
            using (var input = File.OpenRead(path))
            {
                byte[] hash = sha.ComputeHash(input);
                var got = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                    got.Append(hash[i].ToString("x2"));
                return string.Equals(got.ToString(), expected, StringComparison.OrdinalIgnoreCase);
            }
        }

        static void ExtractSafe(string zipPath, string dest)
        {
            Directory.CreateDirectory(dest);
            string root = Path.GetFullPath(dest) + Path.DirectorySeparatorChar;
            using (ZipArchive archive = ZipFile.OpenRead(zipPath))
            {
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.FullName) || entry.FullName.IndexOf("..", StringComparison.Ordinal) >= 0)
                        continue;
                    string relative = entry.FullName.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
                    string target = Path.GetFullPath(Path.Combine(dest, relative));
                    if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (string.IsNullOrEmpty(entry.Name))
                    {
                        Directory.CreateDirectory(target);
                        continue;
                    }
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    entry.ExtractToFile(target, true);
                }
            }
        }

        static void StartSwap(string source, string dest)
        {
            string script = Path.Combine(Path.GetTempPath(), "hardpart-update-" + Process.GetCurrentProcess().Id + ".cmd");
            int pid = Process.GetCurrentProcess().Id;
            var text = new StringBuilder();
            text.AppendLine("@echo off");
            text.AppendLine(":wait");
            text.AppendLine("tasklist /FI \"PID eq " + pid + "\" | find \"" + pid + "\" >nul");
            text.AppendLine("if not errorlevel 1 (");
            text.AppendLine("  timeout /t 1 /nobreak >nul");
            text.AppendLine("  goto wait");
            text.AppendLine(")");
            text.AppendLine("robocopy \"%HARD_SRC%\" \"%HARD_DST%\" /E /R:15 /W:1 /NFL /NDL /NJH /NJS /XF userprofiles.txt");
            text.AppendLine("if errorlevel 8 (");
            text.AppendLine("  echo The update copy failed.> \"%HARD_DST%\\update-error.txt\"");
            text.AppendLine("  exit /b 1");
            text.AppendLine(")");
            text.AppendLine("start \"\" \"%HARD_DST%\\osu-trainer.exe\"");
            text.AppendLine("del \"%~f0\"");
            File.WriteAllText(script, text.ToString(), Encoding.ASCII);
            Environment.SetEnvironmentVariable("HARD_SRC", source);
            Environment.SetEnvironmentVariable("HARD_DST", dest);
            Process.Start(new ProcessStartInfo
            {
                FileName = script,
                UseShellExecute = true,
                WindowStyle = ProcessWindowStyle.Hidden
            });
        }

        static void WriteCheck(string folder, bool enabled)
        {
            string path = Path.Combine(folder, "version.txt");
            if (!File.Exists(path))
                return;
            var lines = File.ReadAllLines(path);
            for (int i = 0; i < lines.Length; i++)
            {
                int split = lines[i].IndexOf(':');
                if (split <= 0)
                    continue;
                string key = lines[i].Substring(0, split).Trim().ToLowerInvariant();
                if (key == "check for updates")
                    lines[i] = "check for updates: " + (enabled ? "true" : "false");
            }
            File.WriteAllLines(path, lines);
        }

        static bool IsRepoName(string repo)
        {
            int slash = repo.IndexOf('/');
            if (slash <= 0 || slash != repo.LastIndexOf('/'))
                return false;
            for (int i = 0; i < repo.Length; i++)
            {
                char c = repo[i];
                if (c == '/' || char.IsLetterOrDigit(c) || c == '.' || c == '_' || c == '-')
                    continue;
                return false;
            }
            return true;
        }

        static bool WindowsZip(JArray assets, string repo, out string url, out string digest)
        {
            url = null;
            digest = null;
            if (assets == null)
                return false;
            string fallbackUrl = null;
            string fallbackDigest = null;
            string prefix = "https://github.com/" + repo + "/releases/download/";
            foreach (var asset in assets)
            {
                string name = (string)asset["name"] ?? "";
                string assetUrl = (string)asset["browser_download_url"] ?? "";
                if (!name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!assetUrl.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (name.IndexOf("windows", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    url = assetUrl;
                    digest = (string)asset["digest"];
                    return true;
                }
                if (fallbackUrl == null)
                {
                    fallbackUrl = assetUrl;
                    fallbackDigest = (string)asset["digest"];
                }
            }
            url = fallbackUrl;
            digest = fallbackDigest;
            return url != null;
        }

        sealed class Offer
        {
            public string Notes;
            public string Tag;
            public string AssetUrl;
            public string Digest;
            public string Folder;
        }
    }
}
