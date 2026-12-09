using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace ThunderDock
{
    // =========================================================================
    // Hardened Self-Updater (v6.0)
    // - Official GitHub Releases ONLY (never auto-runs files from Downloads)
    // - Mandatory SHA-256 checksum verification against release SHA256SUMS.txt
    // - Never compiles untrusted .cs files on the user's PC
    // =========================================================================
    internal static class SelfUpdater
    {
        public const string CurrentVersion = "v6.2";
        public const string DefaultRepoOwner = "Jay4DOT";
        public const string DefaultRepoName = "ThunderDock---War-Thunder-Mod-Manager";
        public const string DefaultRepoUrl = "https://github.com/" + DefaultRepoOwner + "/" + DefaultRepoName;

        public class UpdateInfo
        {
            public string Version;
            public string AssetName;
            public string DownloadUrl;
            public string ChecksumUrl;
            public string ExpectedSha256;
            public bool IsOnline;
        }

        public static int CompareVersions(string a, string b)
        {
            int[] pa = ParseVersion(a);
            int[] pb = ParseVersion(b);
            for (int i = 0; i < 4; i++)
            {
                if (pa[i] != pb[i]) return pa[i].CompareTo(pb[i]);
            }
            bool aExp = !string.IsNullOrEmpty(a) && a.IndexOf("exp", StringComparison.OrdinalIgnoreCase) >= 0;
            bool bExp = !string.IsNullOrEmpty(b) && b.IndexOf("exp", StringComparison.OrdinalIgnoreCase) >= 0;
            if (aExp != bExp) return aExp ? -1 : 1;
            return 0;
        }

        public static bool IsNewerVersion(string candidate, string current)
        {
            if (string.IsNullOrEmpty(candidate)) return false;
            return CompareVersions(candidate, current) > 0;
        }

        private static int[] ParseVersion(string v)
        {
            int[] parts = new int[4];
            if (string.IsNullOrEmpty(v)) return parts;
            Match m = Regex.Match(v, @"(\d+)(?:\.(\d+))?(?:\.(\d+))?(?:\.(\d+))?");
            if (!m.Success) return parts;
            for (int i = 0; i < 4; i++)
            {
                if (m.Groups[i + 1].Success)
                    int.TryParse(m.Groups[i + 1].Value, out parts[i]);
            }
            return parts;
        }

        private static bool IsTrustedGitHubUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u)) return false;
            if (!string.Equals(u.Scheme, "https", StringComparison.OrdinalIgnoreCase)) return false;
            string host = (u.Host ?? "").ToLowerInvariant();
            return host == "github.com" ||
                   host == "api.github.com" ||
                   host.EndsWith(".githubusercontent.com");
        }

        private static string HttpGetText(string url)
        {
            if (!IsTrustedGitHubUrl(url))
                throw new InvalidOperationException("Blocked untrusted update URL: " + url);
            using (WebClient wc = new WebClient())
            {
                wc.Encoding = Encoding.UTF8;
                wc.Headers.Add("User-Agent", "ThunderDock-Updater/" + CurrentVersion);
                wc.Headers.Add("Accept", "application/vnd.github+json");
                return wc.DownloadString(url);
            }
        }

        private static void HttpDownloadFile(string url, string destPath)
        {
            if (!IsTrustedGitHubUrl(url))
                throw new InvalidOperationException("Blocked untrusted download URL: " + url);
            using (WebClient wc = new WebClient())
            {
                wc.Headers.Add("User-Agent", "ThunderDock-Updater/" + CurrentVersion);
                wc.DownloadFile(url, destPath);
            }
        }

        public static UpdateInfo CheckOnlineUpdate(string ignoredCustomUrl)
        {
            try
            {
                string apiUrl = "https://api.github.com/repos/" + DefaultRepoOwner + "/" + DefaultRepoName + "/releases/latest";
                string json = HttpGetText(apiUrl);
                Dictionary<string, object> root = JsonCompat.DeserializeObject(json) as Dictionary<string, object>;
                if (root == null) return null;

                string tag = root.ContainsKey("tag_name") && root["tag_name"] != null ? root["tag_name"].ToString().Trim() : "";
                if (!IsNewerVersion(tag, CurrentVersion)) return null;

                object[] assets = root.ContainsKey("assets") ? root["assets"] as object[] : null;
                if (assets == null || assets.Length == 0) return null;

                string exeName = null, exeUrl = null, exeDigest = null;
                string zipName = null, zipUrl = null, zipDigest = null;
                string shaUrl = null;

                foreach (object a in assets)
                {
                    Dictionary<string, object> ad = a as Dictionary<string, object>;
                    if (ad == null) continue;
                    string name = ad.ContainsKey("name") && ad["name"] != null ? ad["name"].ToString() : "";
                    string dl = ad.ContainsKey("browser_download_url") && ad["browser_download_url"] != null ? ad["browser_download_url"].ToString() : "";
                    if (!IsTrustedGitHubUrl(dl)) continue;

                    string digestHex = "";
                    if (ad.ContainsKey("digest") && ad["digest"] != null)
                    {
                        string rawDig = ad["digest"].ToString().Trim();
                        Match dm = Regex.Match(rawDig, @"^sha256:([a-fA-F0-9]{64})$", RegexOptions.IgnoreCase);
                        if (dm.Success) digestHex = dm.Groups[1].Value.ToLowerInvariant();
                    }

                    if (name.Equals("SHA256SUMS.txt", StringComparison.OrdinalIgnoreCase))
                        shaUrl = dl;
                    else if (name.Equals("ThunderDock.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        exeName = name; exeUrl = dl; exeDigest = digestHex;
                    }
                    else if (name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) &&
                             name.IndexOf("ThunderDock", StringComparison.OrdinalIgnoreCase) >= 0 &&
                             name.IndexOf("Repo", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        zipName = name; zipUrl = dl; zipDigest = digestHex;
                    }
                }

                string pickName = !string.IsNullOrEmpty(exeUrl) ? exeName : zipName;
                string pickUrl = !string.IsNullOrEmpty(exeUrl) ? exeUrl : zipUrl;
                string pickDigest = !string.IsNullOrEmpty(exeUrl) ? exeDigest : zipDigest;
                if (string.IsNullOrEmpty(pickUrl)) return null;

                return new UpdateInfo
                {
                    Version = tag,
                    AssetName = pickName,
                    DownloadUrl = pickUrl,
                    ChecksumUrl = shaUrl ?? "",
                    ExpectedSha256 = pickDigest ?? "",
                    IsOnline = true
                };
            }
            catch
            {
                return null;
            }
        }

        private static string ComputeSha256Hex(string filePath)
        {
            using (FileStream fs = File.OpenRead(filePath))
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                    sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }

        private static string ParseExpectedSha256(string checksumsText, string targetFileName)
        {
            if (string.IsNullOrWhiteSpace(checksumsText) || string.IsNullOrWhiteSpace(targetFileName)) return "";
            string[] lines = checksumsText.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                Match m = Regex.Match(line, @"^([a-fA-F0-9]{64})\s+\*?(.+)$");
                if (!m.Success) continue;
                string hash = m.Groups[1].Value.ToLowerInvariant();
                string fname = Path.GetFileName(m.Groups[2].Value.Trim());
                if (fname.Equals(targetFileName, StringComparison.OrdinalIgnoreCase))
                    return hash;
            }
            return "";
        }

        public static void ApplyVerifiedGitHubUpdate(UpdateInfo info, Form owner)
        {
            if (info == null || string.IsNullOrEmpty(info.DownloadUrl))
                throw new InvalidOperationException("No valid official GitHub Release update information provided.");

            if (!IsTrustedGitHubUrl(info.DownloadUrl))
                throw new InvalidOperationException("Security error: Refusing to download update from an untrusted host.");

            bool hasShaFile = !string.IsNullOrEmpty(info.ChecksumUrl) && IsTrustedGitHubUrl(info.ChecksumUrl);
            bool hasApiDigest = !string.IsNullOrEmpty(info.ExpectedSha256) && Regex.IsMatch(info.ExpectedSha256, @"^[a-fA-F0-9]{64}$");
            if (!hasShaFile && !hasApiDigest)
                throw new InvalidOperationException("Security error: This GitHub Release is missing SHA256SUMS.txt and has no verified GitHub SHA-256 digest. Automatic update aborted to protect your PC.");

            string updatesRoot = Path.Combine(ModEngine.AppDataDir, "updates");
            Directory.CreateDirectory(updatesRoot);
            string stageDir = Path.Combine(updatesRoot, "verified_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(stageDir);

            string expectedHash = "";
            if (hasShaFile)
            {
                string checksumsText = HttpGetText(info.ChecksumUrl);
                expectedHash = ParseExpectedSha256(checksumsText, info.AssetName);
            }
            if (string.IsNullOrEmpty(expectedHash) && hasApiDigest)
                expectedHash = info.ExpectedSha256.ToLowerInvariant();
            if (string.IsNullOrEmpty(expectedHash))
                throw new InvalidOperationException("Security error: Could not find a valid SHA-256 checksum for '" + info.AssetName + "'. Update aborted.");

            string dlPath = Path.Combine(stageDir, info.AssetName);
            HttpDownloadFile(info.DownloadUrl, dlPath);

            string actualHash = ComputeSha256Hex(dlPath);
            if (!string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase))
            {
                try { Directory.Delete(stageDir, true); } catch { }
                throw new InvalidOperationException(
                    "Security error: SHA-256 checksum mismatch for '" + info.AssetName + "'!\r\n\r\n" +
                    "Expected: " + expectedHash + "\r\n" +
                    "Actual:   " + actualHash + "\r\n\r\nThe downloaded file was deleted and will NOT be executed.");
            }

            string readyExe = Path.Combine(stageDir, "ThunderDock.verified.exe");
            if (dlPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(dlPath, readyExe, true);
            }
            else if (dlPath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                string extractDir = Path.Combine(stageDir, "unpacked");
                ZipFile.ExtractToDirectory(dlPath, extractDir);
                string foundExe = null;
                foreach (string f in Directory.GetFiles(extractDir, "ThunderDock.exe", SearchOption.AllDirectories))
                {
                    foundExe = f;
                    break;
                }
                if (string.IsNullOrEmpty(foundExe) || !File.Exists(foundExe))
                    throw new InvalidOperationException("The verified release zip did not contain a pre-built ThunderDock.exe.");
                File.Copy(foundExe, readyExe, true);
            }
            else
            {
                throw new InvalidOperationException("Unsupported release asset type: " + info.AssetName);
            }

            string exePath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exePath)) exePath = Application.ExecutablePath;

            string batPath = Path.Combine(stageDir, "apply_verified_update.bat");
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("setlocal enabledelayedexpansion");
            sb.AppendLine("title ThunderDock Verified Updater");
            sb.AppendLine("echo Applying SHA-256 verified ThunderDock " + info.Version + "...");
            sb.AppendLine("timeout /t 2 /nobreak >NUL");
            sb.AppendLine("set \"COPIED=0\"");
            sb.AppendLine("for /L %%i in (1,1,15) do (");
            sb.AppendLine("  if \"!COPIED!\"==\"0\" (");
            sb.AppendLine("    copy /Y \"" + readyExe + "\" \"" + exePath + "\" >NUL 2>&1");
            sb.AppendLine("    if not errorlevel 1 set \"COPIED=1\"");
            sb.AppendLine("    if \"!COPIED!\"==\"0\" timeout /t 1 /nobreak >NUL");
            sb.AppendLine("  )");
            sb.AppendLine(")");
            sb.AppendLine("if \"!COPIED!\"==\"0\" (");
            sb.AppendLine("  echo Could not replace ThunderDock.exe because it is still open.");
            sb.AppendLine("  pause");
            sb.AppendLine("  exit /b 1");
            sb.AppendLine(")");
            sb.AppendLine("start \"\" \"" + exePath + "\"");
            sb.AppendLine("exit /b 0");

            File.WriteAllText(batPath, sb.ToString(), new UTF8Encoding(false));

            ProcessStartInfo psi = new ProcessStartInfo(batPath);
            psi.UseShellExecute = true;
            psi.WindowStyle = ProcessWindowStyle.Normal;
            Process.Start(psi);

            if (owner != null) owner.Close();
            Application.Exit();
            Environment.Exit(0);
        }
    }
}
