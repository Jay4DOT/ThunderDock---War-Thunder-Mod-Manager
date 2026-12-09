using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ThunderDock
{
    internal static class BrowserHelper
    {
        public static readonly string[] SupportedBrowserNames = new string[]
        {
            "Default", "Microsoft Edge", "Google Chrome", "Mozilla Firefox",
            "Opera GX", "Opera", "Brave", "Vivaldi"
        };

        public static string GetWindowsDownloadsFolder()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("{374DE290-123F-4565-9164-39C4925E467B}");
                        if (val != null)
                        {
                            string expanded = Environment.ExpandEnvironmentVariables(val.ToString()).Trim();
                            if (!string.IsNullOrEmpty(expanded) && Directory.Exists(expanded))
                                return expanded;
                        }
                    }
                }
            }
            catch { }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        }

        public static bool IsBrowserTempDownload(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return false;
            string low = fileName.ToLowerInvariant();
            return low.EndsWith(".crdownload") || low.EndsWith(".opdownload") ||
                   low.EndsWith(".part") || low.EndsWith(".download") ||
                   low.EndsWith(".fdmdownload") || low.EndsWith(".tmp");
        }

        public static string DetectBrowserNameFromTempExt(string fileName)
        {
            string low = (fileName ?? "").ToLowerInvariant();
            if (low.EndsWith(".opdownload")) return "Opera / Opera GX";
            if (low.EndsWith(".part")) return "Firefox";
            if (low.EndsWith(".crdownload")) return "Chrome / Edge / Brave";
            return "Browser";
        }

        public static string FindBrowserExe(string browserName)
        {
            if (string.IsNullOrEmpty(browserName) || browserName == "Default") return null;
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            List<string> candidates = new List<string>();
            if (browserName == "Google Chrome")
            {
                candidates.Add(Path.Combine(pf, @"Google\Chrome\Application\chrome.exe"));
                candidates.Add(Path.Combine(pf86, @"Google\Chrome\Application\chrome.exe"));
                candidates.Add(Path.Combine(local, @"Google\Chrome\Application\chrome.exe"));
            }
            else if (browserName == "Microsoft Edge")
            {
                candidates.Add(Path.Combine(pf86, @"Microsoft\Edge\Application\msedge.exe"));
                candidates.Add(Path.Combine(pf, @"Microsoft\Edge\Application\msedge.exe"));
            }
            else if (browserName == "Mozilla Firefox")
            {
                candidates.Add(Path.Combine(pf, @"Mozilla Firefox\firefox.exe"));
                candidates.Add(Path.Combine(pf86, @"Mozilla Firefox\firefox.exe"));
                candidates.Add(Path.Combine(local, @"Mozilla Firefox\firefox.exe"));
            }
            else if (browserName == "Opera GX")
            {
                candidates.Add(Path.Combine(local, @"Programs\Opera GX\opera.exe"));
                candidates.Add(Path.Combine(local, @"Programs\Opera GX\launcher.exe"));
                candidates.Add(Path.Combine(pf, @"Opera GX\opera.exe"));
            }
            else if (browserName == "Opera")
            {
                candidates.Add(Path.Combine(local, @"Programs\Opera\opera.exe"));
                candidates.Add(Path.Combine(local, @"Programs\Opera\launcher.exe"));
                candidates.Add(Path.Combine(pf, @"Opera\opera.exe"));
            }
            else if (browserName == "Brave")
            {
                candidates.Add(Path.Combine(pf, @"BraveSoftware\Brave-Browser\Application\brave.exe"));
                candidates.Add(Path.Combine(pf86, @"BraveSoftware\Brave-Browser\Application\brave.exe"));
                candidates.Add(Path.Combine(local, @"BraveSoftware\Brave-Browser\Application\brave.exe"));
            }
            else if (browserName == "Vivaldi")
            {
                candidates.Add(Path.Combine(local, @"Vivaldi\Application\vivaldi.exe"));
                candidates.Add(Path.Combine(pf, @"Vivaldi\Application\vivaldi.exe"));
            }

            foreach (string c in candidates)
            {
                try { if (!string.IsNullOrEmpty(c) && File.Exists(c)) return c; }
                catch { }
            }
            return null;
        }

        public static List<string> GetAvailableBrowsers()
        {
            List<string> list = new List<string>();
            list.Add("Default");
            foreach (string name in SupportedBrowserNames)
            {
                if (name == "Default") continue;
                if (!string.IsNullOrEmpty(FindBrowserExe(name))) list.Add(name);
            }
            return list;
        }

        public static string GetWindowsVersionLabel()
        {
            try
            {
                int build = Environment.OSVersion.Version.Build;
                if (build >= 22000) return "Windows 11 (Build " + build + ")";
                if (build >= 10240) return "Windows 10 (Build " + build + ")";
                return "Windows (" + Environment.OSVersion.Version + ")";
            }
            catch { return "Windows 10 / 11"; }
        }

        public static bool OpenUrl(string url, string preferredBrowser)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            string clean = url.Trim();
            if (!clean.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !clean.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                if (clean.StartsWith("/")) clean = "https://live.warthunder.com" + clean;
                else clean = "https://" + clean;
            }

            // 1. User-selected preferred browser (Chrome, Edge, Firefox, Opera, Opera GX, Brave, Vivaldi)
            string exe = FindBrowserExe(preferredBrowser);
            if (!string.IsNullOrEmpty(exe))
            {
                try
                {
                    Process.Start(new ProcessStartInfo(exe, "\"" + clean + "\"") { UseShellExecute = true });
                    return true;
                }
                catch { }
            }

            // 2. Default Windows 10/11 system browser via ShellExecute
            try
            {
                Process.Start(new ProcessStartInfo(clean) { UseShellExecute = true });
                return true;
            }
            catch { }

            // 3. Fallback: launch first detected installed browser directly (no cmd.exe shell wrapper)
            // (avoids unnecessary command-prompt spawning while supporting all major Win 10/11 browsers)
            foreach (string b in SupportedBrowserNames)
            {
                if (b == "Default") continue;
                string alt = FindBrowserExe(b);
                if (!string.IsNullOrEmpty(alt))
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo(alt, "\"" + clean + "\"") { UseShellExecute = true });
                        return true;
                    }
                    catch { }
                }
            }
            return false;
        }
    }

    // =========================================================================
    // Steam-Style Download Manager (WT Live + All-Browser Downloads Tracker)
    // =========================================================================
    internal sealed class DownloadEntry
    {
        public string Id;
        public string Title;
        public string ModType;
        public string Source;       // "WT Live" | "Browser" | "Local"
        public string Status;       // "Resolving" | "Downloading" | "Installing" | "Completed" | "Failed" | "Ready"
        public long BytesReceived;
        public long TotalBytes;
        public int Percent;
        public double SpeedBps;
        public int EtaSeconds;
        public string ErrorText;
        public string PostUrl;
        public string LocalFilePath;
        public string InstalledModId;
        public DateTime StartedAt;
        public DateTime FinishedAt;
        public long LastSampleBytes;
        public DateTime LastSampleTime;

        public DownloadEntry()
        {
            Id = Guid.NewGuid().ToString("N").Substring(0, 10);
            Title = "";
            ModType = "userskin";
            Source = "WT Live";
            Status = "Downloading";
            ErrorText = "";
            PostUrl = "";
            LocalFilePath = "";
            InstalledModId = "";
            StartedAt = DateTime.Now;
            LastSampleTime = DateTime.Now;
        }

        public bool IsActive
        {
            get { return Status == "Resolving" || Status == "Downloading" || Status == "Installing"; }
        }
    }

    internal static class DownloadManager
    {
        private static readonly object _lock = new object();
        private static readonly List<DownloadEntry> _entries = new List<DownloadEntry>();
        private static readonly Queue<double> _speedHistory = new Queue<double>();
        private static double _peakSpeedBps = 0;
        private static long _sessionTotalBytes = 0;

        public static event Action Changed;

        private static void RaiseChanged()
        {
            Action h = Changed;
            if (h != null)
            {
                try { h(); }
                catch { }
            }
        }

        public static DownloadEntry StartEntry(string title, string modType, string source, long expectedBytes, string postUrl, string localPath)
        {
            DownloadEntry e = new DownloadEntry
            {
                Title = string.IsNullOrWhiteSpace(title) ? "Mod Download" : title.Trim(),
                ModType = string.IsNullOrEmpty(modType) ? "userskin" : modType,
                Source = string.IsNullOrEmpty(source) ? "WT Live" : source,
                Status = "Resolving",
                TotalBytes = Math.Max(0, expectedBytes),
                PostUrl = postUrl ?? "",
                LocalFilePath = localPath ?? "",
                StartedAt = DateTime.Now,
                LastSampleTime = DateTime.Now
            };
            lock (_lock)
            {
                _entries.Insert(0, e);
                if (_entries.Count > 40) _entries.RemoveRange(40, _entries.Count - 40);
            }
            RaiseChanged();
            return e;
        }

        public static void UpdateProgress(string id, string status, long bytesReceived, long totalBytes, int percent)
        {
            lock (_lock)
            {
                DownloadEntry e = _entries.FirstOrDefault(x => x.Id == id);
                if (e == null) return;
                if (!string.IsNullOrEmpty(status)) e.Status = status;

                DateTime now = DateTime.Now;
                double dt = (now - e.LastSampleTime).TotalSeconds;
                long delta = bytesReceived - e.LastSampleBytes;
                if (delta > 0) _sessionTotalBytes += delta;

                if (dt >= 0.35 && delta >= 0)
                {
                    double instSpeed = delta / dt;
                    e.SpeedBps = e.SpeedBps > 0 ? (e.SpeedBps * 0.55 + instSpeed * 0.45) : instSpeed;
                    if (e.SpeedBps > _peakSpeedBps) _peakSpeedBps = e.SpeedBps;
                    e.LastSampleBytes = bytesReceived;
                    e.LastSampleTime = now;
                }

                if (bytesReceived > e.BytesReceived) e.BytesReceived = bytesReceived;
                if (totalBytes > 0) e.TotalBytes = totalBytes;
                if (percent >= 0) e.Percent = Math.Max(0, Math.Min(100, percent));

                if (e.TotalBytes > e.BytesReceived && e.SpeedBps > 1024)
                    e.EtaSeconds = (int)Math.Min(3599, (e.TotalBytes - e.BytesReceived) / e.SpeedBps);
                else
                    e.EtaSeconds = 0;
            }
            RaiseChanged();
        }

        public static void MarkCompleted(string id, ModRecord rec)
        {
            lock (_lock)
            {
                // Automatically remove from Downloads library once installed into War Thunder
                _entries.RemoveAll(x => x.Id == id);
            }
            RaiseChanged();
        }

        public static void MarkFailed(string id, string error)
        {
            lock (_lock)
            {
                DownloadEntry e = _entries.FirstOrDefault(x => x.Id == id);
                if (e == null) return;
                e.Status = "Failed";
                e.SpeedBps = 0;
                e.EtaSeconds = 0;
                e.ErrorText = error ?? "Download failed";
                e.FinishedAt = DateTime.Now;
            }
            RaiseChanged();
        }

        public static void ClearCompleted()
        {
            lock (_lock)
            {
                _entries.RemoveAll(x => x.Status == "Completed" || x.Status == "Failed");
            }
            RaiseChanged();
        }

        public static List<DownloadEntry> GetSnapshot()
        {
            lock (_lock)
            {
                return _entries.Select(x => new DownloadEntry
                {
                    Id = x.Id,
                    Title = x.Title,
                    ModType = x.ModType,
                    Source = x.Source,
                    Status = x.Status,
                    BytesReceived = x.BytesReceived,
                    TotalBytes = x.TotalBytes,
                    Percent = x.Percent,
                    SpeedBps = x.SpeedBps,
                    EtaSeconds = x.EtaSeconds,
                    ErrorText = x.ErrorText,
                    PostUrl = x.PostUrl,
                    LocalFilePath = x.LocalFilePath,
                    InstalledModId = x.InstalledModId,
                    StartedAt = x.StartedAt,
                    FinishedAt = x.FinishedAt
                }).ToList();
            }
        }

        public static void SampleCurrentSpeed(double extraBrowserBps)
        {
            lock (_lock)
            {
                double cur = extraBrowserBps;
                foreach (DownloadEntry e in _entries)
                    if (e.IsActive) cur += e.SpeedBps;
                if (cur > _peakSpeedBps) _peakSpeedBps = cur;
                _speedHistory.Enqueue(cur);
                while (_speedHistory.Count > 36) _speedHistory.Dequeue();
            }
        }

        public static double[] GetSpeedHistory(out double currentBps, out double peakBps, out long totalBytes)
        {
            lock (_lock)
            {
                double cur = 0;
                foreach (DownloadEntry e in _entries)
                    if (e.IsActive) cur += e.SpeedBps;
                currentBps = cur;
                peakBps = _peakSpeedBps;
                totalBytes = _sessionTotalBytes;
                return _speedHistory.ToArray();
            }
        }

        public static int GetActiveCount()
        {
            lock (_lock)
            {
                return _entries.Count(x => x.IsActive);
            }
        }

        public static string FormatSpeed(double bps)
        {
            if (bps <= 512) return "0.0 MB/s";
            if (bps >= 1048576) return string.Format("{0:0.0} MB/s", bps / 1048576.0);
            return string.Format("{0:0} KB/s", bps / 1024.0);
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes <= 0) return "0 MB";
            if (bytes >= 1073741824L) return string.Format("{0:0.00} GB", bytes / 1073741824.0);
            if (bytes >= 1048576L) return string.Format("{0:0.0} MB", bytes / 1048576.0);
            if (bytes >= 1024L) return string.Format("{0:0} KB", bytes / 1024.0);
            return bytes + " B";
        }
    }

    // =========================================================================
    // War Thunder Live Client (Windows 11 Built-in curl.exe TLS 1.3 + HTTP/2)
    // =========================================================================
    public static class WTLiveClient
    {
        // v6.1 (.NET 8): System.Text.Json + throttled HttpClient image cache + deduplicated WT Live feed
        private static readonly CookieContainer Cookies = new CookieContainer();
        private const string UA = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
        private static readonly SemaphoreSlim ImageFetchGate = new SemaphoreSlim(4, 4);
        private static readonly object ImageCacheLock = new object();
        private static readonly Dictionary<string, byte[]> ImageBytesCache = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        private static readonly LinkedList<string> ImageCacheOrder = new LinkedList<string>();
        private const int MaxCachedImageBytesEntries = 48;
        private static readonly HttpClient ImageHttpClient = CreateImageHttpClient();

        private static HttpClient CreateImageHttpClient()
        {
            HttpClientHandler handler = new HttpClientHandler();
            handler.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            HttpClient client = new HttpClient(handler);
            client.Timeout = TimeSpan.FromSeconds(12);
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", UA);
            return client;
        }

        private static string CurlExePath
        {
            get
            {
                string sys = Path.Combine(Environment.SystemDirectory, "curl.exe");
                return File.Exists(sys) ? sys : "";
            }
        }

        private static string RunCurlText(string url, string postData, string referer, bool isAjax, bool useCookies = true)
        {
            string curl = CurlExePath;
            if (curl.Length == 0) return null;

            StringBuilder args = new StringBuilder();
            args.Append("-s -L --compressed --max-time 16 ");
            if (useCookies)
            {
                args.Append("-b \"").Append(ModEngine.CookieJarPath).Append("\" ");
                args.Append("-c \"").Append(ModEngine.CookieJarPath).Append("\" ");
            }
            args.Append("-A \"").Append(UA).Append("\" ");
            if (!string.IsNullOrEmpty(referer))
                args.Append("-H \"Referer: ").Append(referer).Append("\" ");
            if (isAjax)
            {
                args.Append("-H \"Origin: https://live.warthunder.com\" ");
                args.Append("-H \"X-Requested-With: XMLHttpRequest\" ");
                args.Append("-H \"Accept: application/json, text/javascript, */*; q=0.01\" ");
            }
            if (postData != null)
            {
                args.Append("-X POST -H \"Content-Type: application/x-www-form-urlencoded; charset=UTF-8\" ");
                args.Append("--data-raw \"").Append(postData.Replace("\"", "\\\"")).Append("\" ");
            }
            args.Append("\"").Append(url).Append("\"");

            ProcessStartInfo psi = new ProcessStartInfo(curl, args.ToString());
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = false;
            psi.StandardOutputEncoding = Encoding.UTF8;

            using (Process p = Process.Start(psi))
            {
                string stdout = p.StandardOutput.ReadToEnd();
                if (!p.WaitForExit(18000))
                {
                    try { p.Kill(); } catch { }
                    return null;
                }
                if (p.ExitCode == 0 && !string.IsNullOrEmpty(stdout)) return stdout;
            }
            return null;
        }

        private static bool RunCurlDownload(string url, string referer, string destPath, long expectedBytes, Action<long, long, int> onProgress)
        {
            string curl = CurlExePath;
            if (curl.Length == 0) return false;

            StringBuilder args = new StringBuilder();
            args.Append("-s -S -L -f --max-time 300 ");
            args.Append("-b \"").Append(ModEngine.CookieJarPath).Append("\" ");
            args.Append("-c \"").Append(ModEngine.CookieJarPath).Append("\" ");
            args.Append("-A \"").Append(UA).Append("\" ");
            if (!string.IsNullOrEmpty(referer) && url.IndexOf("live.warthunder.com", StringComparison.OrdinalIgnoreCase) >= 0)
                args.Append("-H \"Referer: ").Append(referer).Append("\" ");
            args.Append("-o \"").Append(destPath).Append("\" ");
            args.Append("\"").Append(url).Append("\"");

            ProcessStartInfo psi = new ProcessStartInfo(curl, args.ToString());
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardError = true;

            using (Process p = Process.Start(psi))
            {
                int tick = 0;
                while (!p.WaitForExit(250))
                {
                    tick++;
                    if (onProgress != null)
                    {
                        long cur = 0;
                        int pct = 10;
                        try
                        {
                            if (File.Exists(destPath))
                            {
                                cur = new FileInfo(destPath).Length;
                                if (expectedBytes > 0)
                                    pct = (int)Math.Max(5, Math.Min(98, (cur * 100L) / expectedBytes));
                                else
                                    pct = Math.Min(92, 10 + (tick * 3));
                            }
                            else
                            {
                                pct = Math.Min(92, 10 + (tick * 3));
                            }
                        }
                        catch { }
                        onProgress(cur, expectedBytes, pct);
                    }
                }
                if (p.ExitCode == 0 && File.Exists(destPath) && new FileInfo(destPath).Length > 128)
                {
                    if (onProgress != null)
                    {
                        long finalSz = new FileInfo(destPath).Length;
                        onProgress(finalSz, Math.Max(expectedBytes, finalSz), 100);
                    }
                    return true;
                }
            }
            return false;
        }

        private static string NormalizeUrl(string u)
        {
            if (string.IsNullOrEmpty(u)) return "";
            u = u.Trim().Replace("\\/", "/");
            if (u.StartsWith("//")) return "https:" + u;
            if (u.StartsWith("/")) return "https://live.warthunder.com" + u;
            if (u.StartsWith("post/", StringComparison.OrdinalIgnoreCase) || u.StartsWith("feed/", StringComparison.OrdinalIgnoreCase))
                return "https://live.warthunder.com/" + u;
            return u;
        }

        public static string NormalizePostUrlForBrowser(string rawUrl, string postId, string langHint, string fallbackTitle)
        {
            string u = NormalizeUrl(rawUrl);
            string id = (postId ?? "").Trim();
            string lang = (langHint ?? "").Trim().ToLowerInvariant();
            if (!Regex.IsMatch(lang, @"^[a-z]{2}$")) lang = "";

            // Extract numeric post ID from URL if not already provided (and never allow /api/post/ endpoints)
            if (u.Length > 0)
            {
                Match m = Regex.Match(u, @"/post/(\d+)(?:/([a-z]{2}))?", RegexOptions.IgnoreCase);
                if (m.Success)
                {
                    if (id.Length == 0) id = m.Groups[1].Value;
                    if (lang.Length == 0 && m.Groups[2].Success && !u.Contains("/api/"))
                        lang = m.Groups[2].Value.ToLowerInvariant();
                }
            }

            if (id.Length > 0 && Regex.IsMatch(id, @"^\d+$"))
            {
                // Use canonical post URL without forcing /en/ when post language is unknown (prevents WT Live SPA white screen)
                if (lang.Length == 2)
                    return "https://live.warthunder.com/post/" + id + "/" + lang + "/";
                return "https://live.warthunder.com/post/" + id + "/";
            }

            if (u.Length > 0 && !u.Contains("/api/") && (u.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || u.StartsWith("http://", StringComparison.OrdinalIgnoreCase)))
            {
                if (u.StartsWith("http://live.warthunder.com", StringComparison.OrdinalIgnoreCase))
                    u = "https://" + u.Substring(7);
                return u;
            }

            string q = (fallbackTitle ?? "").Trim();
            if (q.Length > 0)
                return "https://live.warthunder.com/feed/camouflages/?q=" + Uri.EscapeDataString(q);
            return "https://live.warthunder.com/feed/camouflages/";
        }

        private static string FormatSize(long bytes)
        {
            if (bytes <= 0) return "";
            if (bytes >= 1048576) return string.Format("{0:0.0} MB", bytes / 1048576.0);
            if (bytes >= 1024) return string.Format("{0:0} KB", bytes / 1024.0);
            return bytes + " B";
        }

        private static string Str(IDictionary<string, object> d, string key)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return "";
            return d[key].ToString();
        }

        private static string FirstStr(IDictionary<string, object> d, params string[] keys)
        {
            if (d == null) return "";
            foreach (string k in keys)
            {
                string v = Str(d, k).Trim();
                if (v.Length > 0) return v;
            }
            return "";
        }

        private static int IntVal(IDictionary<string, object> d, string key)
        {
            int v;
            return int.TryParse(Str(d, key), out v) ? v : 0;
        }

        private static string ExtractDownloadUrlFromObject(object obj, string parentKey)
        {
            if (obj == null) return "";

            string s = obj as string;
            if (s != null)
            {
                string clean = s.Trim().Replace("\\/", "/");
                if (clean.Length == 0) return "";
                string low = clean.ToLowerInvariant();
                if (low.Contains("live.warthunder.com/dl/") || low.StartsWith("/dl/"))
                    return NormalizeUrl(clean);
                if (low.Contains("cdn-live.warthunder.com") &&
                    (low.EndsWith(".zip") || low.EndsWith(".7z") || low.EndsWith(".rar") || low.EndsWith(".blk") || low.Contains(".zip?") || low.Contains(".rar?") || low.Contains(".7z?")))
                    return NormalizeUrl(clean);

                string pk = (parentKey ?? "").ToLowerInvariant();
                if ((pk.Contains("hash") || pk == "dl" || pk == "download" || pk == "file_hash") &&
                    Regex.IsMatch(clean, "^[a-fA-F0-9]{20,64}$"))
                    return "https://live.warthunder.com/dl/" + clean + "/";
                return "";
            }

            IDictionary<string, object> dict = obj as IDictionary<string, object>;
            if (dict != null)
            {
                string pk = (parentKey ?? "").ToLowerInvariant();
                if (pk.Contains("file") || pk.Contains("attach") || pk.Contains("download") || pk == "dl" || pk == "archive")
                {
                    string direct = FirstStr(dict, "url", "link", "download_url", "downloadUrl", "href", "src");
                    if (direct.Length > 0 && !direct.ToLowerInvariant().EndsWith(".jpg") && !direct.ToLowerInvariant().EndsWith(".png"))
                        return NormalizeUrl(direct);
                    string hash = FirstStr(dict, "hash", "file_hash", "fileHash", "md5", "sha1");
                    if (Regex.IsMatch(hash, "^[a-fA-F0-9]{20,64}$"))
                        return "https://live.warthunder.com/dl/" + hash + "/";
                }

                foreach (string prio in new string[] { "file", "files", "attachment", "attachments", "download", "downloads", "archive", "data", "post" })
                {
                    if (dict.ContainsKey(prio))
                    {
                        string found = ExtractDownloadUrlFromObject(dict[prio], prio);
                        if (found.Length > 0) return found;
                    }
                }

                foreach (KeyValuePair<string, object> kv in dict)
                {
                    string k = kv.Key.ToLowerInvariant();
                    if (k == "images" || k == "author" || k == "comments" || k == "tags") continue;
                    string found = ExtractDownloadUrlFromObject(kv.Value, kv.Key);
                    if (found.Length > 0) return found;
                }
                return "";
            }

            IEnumerable list = obj as IEnumerable;
            if (list != null)
            {
                foreach (object item in list)
                {
                    string found = ExtractDownloadUrlFromObject(item, parentKey);
                    if (found.Length > 0) return found;
                }
            }
            return "";
        }

        private static string ExtractExternalHostUrl(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            Match gd = Regex.Match(text, @"https?://drive\.google\.com/file/d/([a-zA-Z0-9_-]+)", RegexOptions.IgnoreCase);
            if (gd.Success) return "https://drive.google.com/uc?export=download&id=" + gd.Groups[1].Value;

            Match ext = Regex.Match(text, @"https?://(mega\.nz|www\.mediafire\.com|drive\.google\.com|www\.dropbox\.com)/[^\s""'<>]+", RegexOptions.IgnoreCase);
            if (ext.Success) return ext.Value;
            return "";
        }

        private static long ExtractSizeFromObject(object obj)
        {
            IDictionary<string, object> dict = obj as IDictionary<string, object>;
            if (dict == null) return 0;
            foreach (string k in new string[] { "file", "files", "attachment", "attachments" })
            {
                if (!dict.ContainsKey(k) || dict[k] == null) continue;
                IDictionary<string, object> fd = dict[k] as IDictionary<string, object>;
                if (fd != null)
                {
                    long sz;
                    if (long.TryParse(FirstStr(fd, "size", "file_size", "bytes"), out sz) && sz > 0) return sz;
                }
                IEnumerable arr = dict[k] as IEnumerable;
                if (arr != null && !(dict[k] is string))
                {
                    foreach (object el in arr)
                    {
                        IDictionary<string, object> ed = el as IDictionary<string, object>;
                        long sz;
                        if (ed != null && long.TryParse(FirstStr(ed, "size", "file_size", "bytes"), out sz) && sz > 0) return sz;
                    }
                }
            }
            return 0;
        }

        private static string FetchFeedJsonRaw(string postBody)
        {
            // Use stateless curl (no stale cookie jar) for public feed requests
            string jsonText = RunCurlText("https://live.warthunder.com/api/feed/get_regular/", postBody, "https://live.warthunder.com/feed/camouflages/", true, false);
            if (!string.IsNullOrEmpty(jsonText)) return jsonText;

            byte[] bodyBytes = Encoding.UTF8.GetBytes(postBody);
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create("https://live.warthunder.com/api/feed/get_regular/");
            req.Method = "POST";
            req.ContentType = "application/x-www-form-urlencoded; charset=UTF-8";
            req.UserAgent = UA;
            req.Headers["Origin"] = "https://live.warthunder.com";
            req.Headers["X-Requested-With"] = "XMLHttpRequest";
            req.Referer = "https://live.warthunder.com/feed/camouflages/";
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            req.Timeout = 15000;
            req.ContentLength = bodyBytes.Length;
            using (Stream reqStream = req.GetRequestStream()) reqStream.Write(bodyBytes, 0, bodyBytes.Length);
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                return sr.ReadToEnd();
        }

        private static List<LivePost> ParseFeedJson(string jsonText, out int rawItemCount)
        {
            rawItemCount = 0;
            List<LivePost> results = new List<LivePost>();
            if (string.IsNullOrWhiteSpace(jsonText)) return results;

            IDictionary<string, object> root = JsonCompat.DeserializeObject(jsonText) as IDictionary<string, object>;
            if (root == null) return results;

            IEnumerable rawList = null;
            if (root.ContainsKey("data") && root["data"] is IDictionary<string, object>)
            {
                IDictionary<string, object> dataDict = (IDictionary<string, object>)root["data"];
                if (dataDict.ContainsKey("list") && dataDict["list"] is IEnumerable) rawList = (IEnumerable)dataDict["list"];
            }
            else if (root.ContainsKey("list") && root["list"] is IEnumerable) rawList = (IEnumerable)root["list"];

            if (rawList == null) return results;

            HashSet<string> seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (object item in rawList)
            {
                IDictionary<string, object> p = item as IDictionary<string, object>;
                if (p == null) continue;
                rawItemCount++;

                LivePost post = new LivePost();
                post.Id = FirstStr(p, "id", "post_id", "postId", "nid", "item_id");
                string rawPostUrl = FirstStr(p, "url", "link", "post_url");
                string postLang = FirstStr(p, "language", "lang");
                post.PostUrl = NormalizePostUrlForBrowser(rawPostUrl, post.Id, postLang, FirstStr(p, "title", "name"));

                if (p.ContainsKey("author") && p["author"] is IDictionary<string, object>)
                    post.Author = FirstStr((IDictionary<string, object>)p["author"], "nickname", "name", "username");
                if (string.IsNullOrEmpty(post.Author)) post.Author = "WT Live Creator";

                string rawDesc = Regex.Replace(Str(p, "description"), "<[^>]+>", " ");
                post.Description = WebUtility.HtmlDecode(rawDesc).Trim();
                string rawTitle = FirstStr(p, "title", "name").Trim();
                if (rawTitle.Length == 0 && post.Description.Length > 0)
                    rawTitle = post.Description.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0].Trim();
                if (rawTitle.Length == 0) rawTitle = "WT Live Mod #" + post.Id;
                post.Title = rawTitle.Length > 64 ? rawTitle.Substring(0, 61) + "..." : rawTitle;

                post.Likes = IntVal(p, "likes") > 0 ? IntVal(p, "likes") : IntVal(p, "likes_count");
                post.Downloads = IntVal(p, "downloads") > 0 ? IntVal(p, "downloads") : IntVal(p, "downloads_count");

                if (p.ContainsKey("images") && p["images"] is IEnumerable)
                {
                    foreach (object im in (IEnumerable)p["images"])
                    {
                        string src = "";
                        if (im is string) src = (string)im;
                        else if (im is IDictionary<string, object>)
                        {
                            IDictionary<string, object> idict = (IDictionary<string, object>)im;
                            src = FirstStr(idict, "src", "url", "src_hq", "image");
                        }
                        if (src.Length > 0) post.Gallery.Add(NormalizeUrl(src));
                    }
                }
                if (post.Gallery.Count > 0) post.CoverUrl = post.Gallery[0];

                string dedupKey = !string.IsNullOrEmpty(post.Id)
                    ? "id:" + post.Id
                    : (!string.IsNullOrEmpty(post.CoverUrl) ? "img:" + post.CoverUrl : "txt:" + post.Author + "|" + post.Title);
                if (!seenKeys.Add(dedupKey)) continue;

                post.DownloadUrl = ExtractDownloadUrlFromObject(p, "");
                post.ExternalUrl = ExtractExternalHostUrl(post.Description);
                post.SizeBytes = ExtractSizeFromObject(p);
                if (post.SizeBytes > 0) post.SizeText = FormatSize(post.SizeBytes);

                results.Add(post);
            }
            return results;
        }

        public static List<LivePost> SearchFeed(string contentType, string query, string sort, string period, int page, out string errorMsg)
        {
            errorMsg = "";
            List<LivePost> results = new List<LivePost>();
            try
            {
                string q = (query ?? "").Trim();
                if (q.Length > 0 && !q.StartsWith("#")) q = "#" + q;

                StringBuilder sb = new StringBuilder();
                sb.Append("content=").Append(Uri.EscapeDataString(contentType));
                sb.Append("&sort=").Append(Uri.EscapeDataString(sort));
                sb.Append("&period=").Append(Uri.EscapeDataString(period));
                sb.Append("&page=").Append(page).Append("&limit=18&language=en");
                if (q.Length > 0) sb.Append("&searchString=").Append(Uri.EscapeDataString(q));
                string postBody = sb.ToString();

                int rawCount;
                string jsonText = FetchFeedJsonRaw(postBody);
                results = ParseFeedJson(jsonText, out rawCount);

                // Guard against WT Live API glitch that occasionally repeats 1 post 25 times
                if (rawCount > 2 && results.Count <= 1)
                {
                    StringBuilder retrySb = new StringBuilder();
                    retrySb.Append("content=").Append(Uri.EscapeDataString(contentType));
                    retrySb.Append("&sort=").Append(Uri.EscapeDataString(sort == "popular" ? "recent" : "popular"));
                    retrySb.Append("&period=").Append(Uri.EscapeDataString(period == "week" ? "month" : period));
                    retrySb.Append("&page=").Append(page).Append("&limit=18&language=en");
                    if (q.Length > 0) retrySb.Append("&searchString=").Append(Uri.EscapeDataString(q));

                    int retryRaw;
                    string retryJson = FetchFeedJsonRaw(retrySb.ToString());
                    List<LivePost> retryResults = ParseFeedJson(retryJson, out retryRaw);
                    if (retryResults.Count > results.Count) results = retryResults;
                }
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
            }
            return results;
        }

        private static string ExtractDownloadUrlFromText(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string clean = text.Replace("\\/", "/");

            Match m1 = Regex.Match(clean, @"https?://live\.warthunder\.com/dl/[a-fA-F0-9]{16,64}/?", RegexOptions.IgnoreCase);
            if (m1.Success) return m1.Value;

            Match m2 = Regex.Match(clean, @"[""'](/dl/[a-fA-F0-9]{16,64}/?)[""']", RegexOptions.IgnoreCase);
            if (m2.Success) return NormalizeUrl(m2.Groups[1].Value);

            Match m3 = Regex.Match(clean, @"https?://cdn-live\.warthunder\.com/[^""'\s<>\\]+\.(zip|7z|rar|blk)", RegexOptions.IgnoreCase);
            if (m3.Success) return m3.Value;

            Match m4 = Regex.Match(clean, @"""(?:file_)?hash""\s*:\s*""([a-fA-F0-9]{20,64})""", RegexOptions.IgnoreCase);
            if (m4.Success) return "https://live.warthunder.com/dl/" + m4.Groups[1].Value + "/";

            return "";
        }

        public static string ResolveDownloadUrl(LivePost post)
        {
            if (post == null) return "";
            if (!string.IsNullOrEmpty(post.DownloadUrl)) return post.DownloadUrl;

            string fromDesc = ExtractDownloadUrlFromText(post.Description);
            if (fromDesc.Length > 0) return fromDesc;

            // 1. Try WT Live Post API via curl.exe
            if (!string.IsNullOrEmpty(post.Id))
            {
                string apiJson = RunCurlText("https://live.warthunder.com/api/post/get/", "id=" + Uri.EscapeDataString(post.Id) + "&language=en", post.PostUrl, true);
                if (!string.IsNullOrEmpty(apiJson))
                {
                    try
                    {
                        object parsed = JsonCompat.DeserializeObject(apiJson);
                        string found = ExtractDownloadUrlFromObject(parsed, "");
                        if (found.Length > 0) return found;
                    }
                    catch { }
                    string fromRaw = ExtractDownloadUrlFromText(apiJson);
                    if (fromRaw.Length > 0) return fromRaw;
                }
            }

            // 2. Scrape full Post Page HTML via curl.exe (modern TLS 1.3 + cookies)
            if (!string.IsNullOrEmpty(post.PostUrl) && post.PostUrl.Contains("/post/"))
            {
                string html = RunCurlText(post.PostUrl, null, "https://live.warthunder.com/feed/camouflages/", false);
                if (!string.IsNullOrEmpty(html))
                {
                    string found = ExtractDownloadUrlFromText(html);
                    if (found.Length > 0) return found;
                    if (string.IsNullOrEmpty(post.ExternalUrl))
                        post.ExternalUrl = ExtractExternalHostUrl(html);
                }
            }

            // 3. If a direct Google Drive link was found, allow direct download attempt
            if (!string.IsNullOrEmpty(post.ExternalUrl) && post.ExternalUrl.Contains("drive.google.com/uc?export=download"))
                return post.ExternalUrl;

            return "";
        }

        public static string ExtractDlHash(string url)
        {
            if (string.IsNullOrEmpty(url)) return "";
            Match m = Regex.Match(url, @"/dl/([a-fA-F0-9]{16,64})/?", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value.ToLowerInvariant();
            return url.Trim().ToLowerInvariant();
        }

        public static bool CheckModPostUpdate(ModRecord mod, out string latestDlUrl)
        {
            latestDlUrl = "";
            if (mod == null) return false;
            if (string.IsNullOrEmpty(mod.WtLiveId) && (string.IsNullOrEmpty(mod.WtLiveUrl) || !mod.WtLiveUrl.Contains("live.warthunder.com/post/")))
                return false;

            LivePost probe = new LivePost();
            probe.Id = mod.WtLiveId ?? "";
            probe.PostUrl = NormalizePostUrlForBrowser(mod.WtLiveUrl, mod.WtLiveId, "", mod.Name);
            string resolved = ResolveDownloadUrl(probe);
            if (string.IsNullOrEmpty(resolved)) return false;

            string latestHash = ExtractDlHash(resolved);
            if (string.IsNullOrEmpty(mod.SourceFileHash) && string.IsNullOrEmpty(mod.SourceDownloadUrl))
            {
                // Baseline existing v5.5-or-older WT Live mod so future updates are detected
                mod.SourceDownloadUrl = resolved;
                mod.SourceFileHash = latestHash;
                return false;
            }

            string prevHash = !string.IsNullOrEmpty(mod.SourceFileHash) ? mod.SourceFileHash : ExtractDlHash(mod.SourceDownloadUrl);
            if (!string.IsNullOrEmpty(latestHash) && !string.Equals(latestHash, prevHash, StringComparison.OrdinalIgnoreCase))
            {
                latestDlUrl = resolved;
                mod.UpdateAvailable = true;
                mod.LatestDownloadUrl = resolved;
                return true;
            }
            mod.UpdateAvailable = false;
            mod.LatestDownloadUrl = "";
            return false;
        }

        public static void DownloadFileWithProgress(string url, string referer, string destPath, long expectedBytes, Action<int> onPercent)
        {
            DownloadFileWithProgress(url, referer, destPath, expectedBytes, delegate(long recv, long tot, int pct)
            {
                if (onPercent != null) onPercent(pct);
            });
        }

        public static void DownloadFileWithProgress(string url, string referer, string destPath, long expectedBytes, Action<long, long, int> onProgress)
        {
            string currentUrl = NormalizeUrl(url);

            // Primary: Windows 10/11 built-in curl.exe (handles TLS 1.3, HTTP/2, cookies & CDN redirects seamlessly)
            if (RunCurlDownload(currentUrl, referer, destPath, expectedBytes, onProgress))
                return;

            // Fallback: Manual redirect-following HttpWebRequest (supports older Windows 10 builds without curl.exe)
            for (int hop = 0; hop < 8; hop++)
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(currentUrl);
                req.UserAgent = UA;
                req.Accept = "*/*";
                req.AllowAutoRedirect = false;
                req.Timeout = 30000;
                req.ReadWriteTimeout = 30000;
                if (currentUrl.IndexOf("live.warthunder.com", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    req.CookieContainer = Cookies;
                    if (!string.IsNullOrEmpty(referer)) req.Referer = referer;
                }

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    int code = (int)resp.StatusCode;
                    if (code == 301 || code == 302 || code == 303 || code == 307 || code == 308)
                    {
                        string loc = resp.Headers["Location"];
                        if (string.IsNullOrEmpty(loc)) throw new InvalidOperationException("Redirect had no target URL.");
                        currentUrl = new Uri(new Uri(currentUrl), loc).AbsoluteUri;
                        continue;
                    }

                    using (Stream inStream = resp.GetResponseStream())
                    using (FileStream outStream = File.Create(destPath))
                    {
                        long total = resp.ContentLength > 0 ? resp.ContentLength : expectedBytes;
                        byte[] buf = new byte[32768];
                        long received = 0;
                        DateTime lastEmit = DateTime.MinValue;
                        int read;
                        while ((read = inStream.Read(buf, 0, buf.Length)) > 0)
                        {
                            outStream.Write(buf, 0, read);
                            received += read;
                            if (onProgress != null && (DateTime.Now - lastEmit).TotalMilliseconds >= 180)
                            {
                                lastEmit = DateTime.Now;
                                int pct = total > 0 ? (int)Math.Min(100, (received * 100L) / total) : 50;
                                onProgress(received, total, pct);
                            }
                        }
                        if (onProgress != null) onProgress(received, Math.Max(total, received), 100);
                    }
                    return;
                }
            }
            throw new InvalidOperationException("Too many redirects while downloading mod.");
        }

        public static Image LoadImageFromPathOrUrl(string pathOrUrl)
        {
            if (string.IsNullOrEmpty(pathOrUrl)) return null;
            try
            {
                byte[] bytes = null;
                if (pathOrUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    lock (ImageCacheLock)
                    {
                        byte[] cached;
                        if (ImageBytesCache.TryGetValue(pathOrUrl, out cached))
                            bytes = cached;
                    }

                    if (bytes == null)
                    {
                        ImageFetchGate.Wait();
                        try
                        {
                            using (HttpResponseMessage resp = ImageHttpClient.GetAsync(pathOrUrl).GetAwaiter().GetResult())
                            {
                                if (!resp.IsSuccessStatusCode) return null;
                                bytes = resp.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
                            }
                        }
                        finally
                        {
                            ImageFetchGate.Release();
                        }

                        if (bytes != null && bytes.Length > 128 && bytes.Length <= 18 * 1024 * 1024)
                        {
                            lock (ImageCacheLock)
                            {
                                if (!ImageBytesCache.ContainsKey(pathOrUrl))
                                {
                                    ImageBytesCache[pathOrUrl] = bytes;
                                    ImageCacheOrder.AddLast(pathOrUrl);
                                    while (ImageCacheOrder.Count > MaxCachedImageBytesEntries)
                                    {
                                        string oldest = ImageCacheOrder.First.Value;
                                        ImageCacheOrder.RemoveFirst();
                                        ImageBytesCache.Remove(oldest);
                                    }
                                }
                            }
                        }
                    }
                }
                else if (File.Exists(pathOrUrl))
                {
                    bytes = File.ReadAllBytes(pathOrUrl);
                }
                else return null;

                if (bytes == null || bytes.Length < 32) return null;
                using (MemoryStream ms = new MemoryStream(bytes))
                using (Image raw = Image.FromStream(ms, false, false))
                {
                    return new Bitmap(raw);
                }
            }
            catch { return null; }
        }
    }

    // =========================================================================
    // War Thunder Official Vehicle Art Resolver (static.encyclopedia.warthunder.com)
    // =========================================================================
    internal static class VehicleArtResolver
    {
        private static readonly string CacheDir = Path.Combine(ModEngine.AppDataDir, "vehicle_cache");
        private static readonly object LockObj = new object();
        private static readonly HashSet<string> MissCache = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> ModToVehicleCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly SemaphoreSlim FetchGate = new SemaphoreSlim(6, 6);

        private static void AddCandidate(List<string> list, HashSet<string> seen, string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return;
            string s = raw.Trim().ToLowerInvariant();
            if (s.Length < 2 || s.Length > 80) return;
            if (s == "config" || s == "template" || s == "skin" || s == "user_skin" || s == "custom") return;

            if (seen.Add(s)) list.Add(s);

            if (s.Contains("-"))
            {
                string under = s.Replace('-', '_');
                if (seen.Add(under)) list.Add(under);
            }

            // Common WT aircraft IDs use a hyphen between prefix and number (e.g. f-4e, bf-109g-6, p-51d-30, f-104g, ju-88a-4)
            Match m = Regex.Match(s, @"^([a-z]{1,4})_(\d+[a-z0-9_]*)$");
            if (m.Success)
            {
                string hyph = m.Groups[1].Value + "-" + m.Groups[2].Value;
                if (seen.Add(hyph)) list.Add(hyph);
            }
        }

        public static List<string> ExtractCandidateVehicleIds(ModRecord mod, string wtDir)
        {
            List<string> cands = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (mod == null) return cands;

            List<string> blkRelPaths = new List<string>();
            if (mod.Files != null)
            {
                foreach (string rel in mod.Files)
                {
                    if (rel.EndsWith(".blk", StringComparison.OrdinalIgnoreCase))
                    {
                        blkRelPaths.Add(rel);
                        string stem = Path.GetFileNameWithoutExtension(rel);
                        AddCandidate(cands, seen, stem);
                    }
                }
            }

            // Secondary: inspect .blk text for replace_tex from:t="<vehicle_id>_c*"
            if (!string.IsNullOrEmpty(wtDir) && blkRelPaths.Count > 0)
            {
                foreach (string rel in blkRelPaths.Take(3))
                {
                    string abs = Path.Combine(wtDir, rel.Replace('/', '\\'));
                    if (!File.Exists(abs))
                        abs = Path.Combine(Path.Combine(ModEngine.DisabledDir, mod.Id), rel.Replace('/', '\\'));
                    if (!File.Exists(abs)) abs = Path.Combine(Path.Combine(ModEngine.DevDisabledDir, mod.Id), rel.Replace('/', '\\'));
                    if (!File.Exists(abs)) continue;
                    try
                    {
                        string txt = File.ReadAllText(abs);
                        if (txt.Length > 4096) txt = txt.Substring(0, 4096);
                        foreach (Match m in Regex.Matches(txt, @"from\s*:\s*t\s*=\s*""([^""]+)""", RegexOptions.IgnoreCase))
                        {
                            string tex = m.Groups[1].Value.Trim().TrimEnd('*').ToLowerInvariant();
                            string stripped = Regex.Replace(tex, @"(_body|_turret|_gun|_hull|_wing|_fuselage|_cockpit|_c|_n|_a|_b|_dmg)+$", "");
                            if (stripped.Length >= 3) AddCandidate(cands, seen, stripped);
                        }
                    }
                    catch { }
                }
            }

            return cands;
        }

        private static bool DownloadPngToFile(string url, string destPath)
        {
            string tmp = destPath + "." + Guid.NewGuid().ToString("N").Substring(0, 6) + ".tmp";
            try
            {
                // Prefer Windows 11 built-in curl.exe for fast TLS 1.3 + HTTP/2
                string curlExe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "curl.exe");
                if (File.Exists(curlExe))
                {
                    ProcessStartInfo psi = new ProcessStartInfo(curlExe,
                        "-s -L --max-time 10 --fail -A \"Mozilla/5.0\" -o \"" + tmp + "\" \"" + url + "\"");
                    psi.CreateNoWindow = true;
                    psi.UseShellExecute = false;
                    using (Process p = Process.Start(psi))
                    {
                        if (!p.WaitForExit(12000)) { try { p.Kill(); } catch { } return false; }
                        if (p.ExitCode != 0) return false;
                    }
                }
                else
                {
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                    req.UserAgent = "Mozilla/5.0";
                    req.Timeout = 10000;
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (Stream rs = resp.GetResponseStream())
                    using (FileStream fs = File.Create(tmp))
                    {
                        byte[] buf = new byte[16384];
                        int r;
                        while ((r = rs.Read(buf, 0, buf.Length)) > 0) fs.Write(buf, 0, r);
                    }
                }

                if (!File.Exists(tmp)) return false;
                FileInfo fi = new FileInfo(tmp);
                if (fi.Length < 512) return false;

                // Verify PNG header bytes (89 50 4E 47)
                byte[] hdr = new byte[4];
                using (FileStream fs = File.OpenRead(tmp))
                {
                    if (fs.Read(hdr, 0, 4) < 4) return false;
                }
                if (hdr[0] != 0x89 || hdr[1] != 0x50 || hdr[2] != 0x4E || hdr[3] != 0x47) return false;

                if (File.Exists(destPath)) { try { File.Delete(tmp); } catch { } return true; }
                File.Move(tmp, destPath);
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            }
        }


        private static readonly SemaphoreSlim LiveCoverGate = new SemaphoreSlim(2, 2);

        public static string GetFriendlyVehicleName(ModRecord mod, string wtDir)
        {
            if (mod == null) return "";
            try
            {
                List<string> cands = ExtractCandidateVehicleIds(mod, wtDir);
                if (cands.Count == 0) return "";
                string id = cands[0];
                string clean = Regex.Replace(id, @"^(us|ussr|germ|uk|jp|cn|it|fr|sw|il)_", "", RegexOptions.IgnoreCase);
                clean = clean.Replace('_', ' ').Trim();
                if (clean.Length == 0) return id;
                string[] words = clean.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < words.Length; i++)
                {
                    if (words[i].Length <= 3) words[i] = words[i].ToUpperInvariant();
                    else words[i] = char.ToUpperInvariant(words[i][0]) + words[i].Substring(1);
                }
                return string.Join(" ", words);
            }
            catch { return ""; }
        }

        public static string TryFetchWtLiveCover(ModRecord mod, string wtDir, out string matchedPostUrl)
        {
            matchedPostUrl = "";
            if (mod == null || mod.Type != "userskin") return null;

            string thumbsDir = Path.Combine(ModEngine.AppDataDir, "thumbs");
            try { Directory.CreateDirectory(thumbsDir); } catch { }
            string cacheImg = Path.Combine(thumbsDir, "wtlive_v2_" + mod.Id + ".jpg");
            string missMarker = Path.Combine(thumbsDir, "wtlive_v2_" + mod.Id + ".miss");

            if (File.Exists(cacheImg) && new FileInfo(cacheImg).Length > 1024)
            {
                return cacheImg;
            }
            if (File.Exists(missMarker)) return null;

            LiveCoverGate.Wait();
            try
            {
                if (File.Exists(cacheImg) && new FileInfo(cacheImg).Length > 1024)
                {
                    return cacheImg;
                }
                if (File.Exists(missMarker)) return null;

                string cleanName = Regex.Replace(mod.Name ?? "", @"[\(\)\[\]_\-\+]+", " ").Trim();
                string vehFriendly = GetFriendlyVehicleName(mod, wtDir);
                string query = cleanName;
                if (query.Length < 6 && !string.IsNullOrEmpty(vehFriendly))
                    query = (query + " " + vehFriendly).Trim();
                if (query.Length > 48) query = query.Substring(0, 48).Trim();
                if (string.IsNullOrWhiteSpace(query))
                {
                    try { File.WriteAllText(missMarker, "empty"); } catch { }
                    return null;
                }

                string err;
                List<LivePost> posts = WTLiveClient.SearchFeed("camouflages", query, "popular", "all", 1, out err);
                if ((posts == null || posts.Count == 0) && !string.IsNullOrEmpty(vehFriendly) && !query.Equals(cleanName, StringComparison.OrdinalIgnoreCase))
                    posts = WTLiveClient.SearchFeed("camouflages", cleanName, "popular", "all", 1, out err);

                if (posts == null || posts.Count == 0)
                {
                    try { File.WriteAllText(missMarker, "nomatch"); } catch { }
                    return null;
                }

                // Strict vehicle-verified scoring so short names like "1981" never match unrelated posts
                HashSet<string> stopWords = new HashSet<string>(new string[] { "the", "and", "for", "with", "skin", "camo", "camouflage", "uss", "hms", "ijn", "mk", "mod", "type", "block", "late", "early", "usa", "ussr", "germ", "pack", "hd", "4k", "8k", "dds" });
                string[] nameTokens = Regex.Split(cleanName.ToLowerInvariant(), @"[^a-z0-9]+")
                    .Where(t => t.Length >= 2 && !stopWords.Contains(t)).Distinct().ToArray();
                string[] vehTokens = Regex.Split((vehFriendly ?? "").ToLowerInvariant(), @"[^a-z0-9]+")
                    .Where(t => t.Length >= 2 && !stopWords.Contains(t)).Distinct().ToArray();

                LivePost best = null;
                int bestScore = 0;
                foreach (LivePost p in posts.Take(12))
                {
                    if (string.IsNullOrEmpty(p.CoverUrl)) continue;
                    string hay = ((p.Title ?? "") + " " + (p.Description ?? "")).ToLowerInvariant();
                    int nameHits = 0;
                    int vehHits = 0;
                    int score = 0;
                    foreach (string t in nameTokens)
                    {
                        if (Regex.IsMatch(hay, @"(?<![a-z0-9])" + Regex.Escape(t) + @"(?![a-z0-9])"))
                        {
                            nameHits++;
                            score += (t.Length >= 4 ? 3 : 2);
                        }
                    }
                    foreach (string vt in vehTokens)
                    {
                        if (Regex.IsMatch(hay, @"(?<![a-z0-9])" + Regex.Escape(vt) + @"(?![a-z0-9])"))
                        {
                            vehHits++;
                            score += 3;
                        }
                    }
                    // Must match the vehicle when vehicle is known, AND at least 1 name token
                    if (vehTokens.Length > 0 && vehHits == 0) continue;
                    if (nameTokens.Length > 0 && nameHits == 0) continue;
                    if (vehTokens.Length == 0 && nameHits < 2) continue;

                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = p;
                    }
                }

                if (best == null || bestScore < 5)
                {
                    try { File.WriteAllText(missMarker, "lowscore"); } catch { }
                    return null;
                }

                // Download cover image via curl.exe or WebClient
                string tmpImg = cacheImg + ".tmp";
                bool ok = false;
                try
                {
                    string curlExe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "curl.exe");
                    if (File.Exists(curlExe))
                    {
                        ProcessStartInfo psi = new ProcessStartInfo(curlExe,
                            "-s -S -L --fail --max-time 12 -A \"Mozilla/5.0\" -o \"" + tmpImg + "\" \"" + best.CoverUrl + "\"");
                        psi.CreateNoWindow = true;
                        psi.UseShellExecute = false;
                        using (Process pr = Process.Start(psi))
                        {
                            pr.WaitForExit(14000);
                            ok = pr.ExitCode == 0 && File.Exists(tmpImg) && new FileInfo(tmpImg).Length > 1024;
                        }
                    }
                    else
                    {
                        using (WebClient wc = new WebClient())
                        {
                            wc.Headers.Add("User-Agent", "Mozilla/5.0");
                            wc.DownloadFile(best.CoverUrl, tmpImg);
                            ok = File.Exists(tmpImg) && new FileInfo(tmpImg).Length > 1024;
                        }
                    }
                }
                catch { ok = false; }

                if (ok)
                {
                    try
                    {
                        if (File.Exists(cacheImg)) File.Delete(cacheImg);
                        File.Move(tmpImg, cacheImg);
                        if (string.IsNullOrEmpty(mod.WtLiveUrl) && !string.IsNullOrEmpty(best.PostUrl))
                            mod.WtLiveUrl = best.PostUrl;
                        matchedPostUrl = best.PostUrl ?? "";
                        return cacheImg;
                    }
                    catch { }
                }
                try { if (File.Exists(tmpImg)) File.Delete(tmpImg); } catch { }
                try { File.WriteAllText(missMarker, "dlfail"); } catch { }
                return null;
            }
            finally { LiveCoverGate.Release(); }
        }

        public static string GetOrFetchVehicleImagePath(ModRecord mod, string wtDir, out string matchedVehicleId)
        {
            matchedVehicleId = null;
            if (mod == null) return null;

            try { Directory.CreateDirectory(CacheDir); } catch { }

            lock (LockObj)
            {
                string knownId;
                if (ModToVehicleCache.TryGetValue(mod.Id, out knownId))
                {
                    if (string.IsNullOrEmpty(knownId)) return null;
                    string cachedPath = Path.Combine(CacheDir, knownId + ".png");
                    if (File.Exists(cachedPath))
                    {
                        matchedVehicleId = knownId;
                        return cachedPath;
                    }
                }
            }

            List<string> candidates = ExtractCandidateVehicleIds(mod, wtDir);
            if (candidates.Count == 0)
            {
                lock (LockObj) { ModToVehicleCache[mod.Id] = ""; }
                return null;
            }

            // 1. Fast disk cache check first (no network needed)
            foreach (string id in candidates)
            {
                string cachedPath = Path.Combine(CacheDir, id + ".png");
                if (File.Exists(cachedPath))
                {
                    lock (LockObj) { ModToVehicleCache[mod.Id] = id; }
                    matchedVehicleId = id;
                    return cachedPath;
                }
            }

            // 2. Fetch from official War Thunder Encyclopedia CDN (same renders as Ask3lad Test Drive)
            FetchGate.Wait();
            try
            {
                foreach (string id in candidates)
                {
                    string cachedPath = Path.Combine(CacheDir, id + ".png");
                    if (File.Exists(cachedPath))
                    {
                        lock (LockObj) { ModToVehicleCache[mod.Id] = id; }
                        matchedVehicleId = id;
                        return cachedPath;
                    }

                    bool knownMiss;
                    lock (LockObj) { knownMiss = MissCache.Contains(id); }
                    if (knownMiss) continue;

                    string url = "https://static.encyclopedia.warthunder.com/images/" + Uri.EscapeDataString(id) + ".png";
                    if (DownloadPngToFile(url, cachedPath))
                    {
                        lock (LockObj) { ModToVehicleCache[mod.Id] = id; }
                        matchedVehicleId = id;
                        return cachedPath;
                    }
                    else
                    {
                        lock (LockObj) { MissCache.Add(id); }
                    }
                }
            }
            finally
            {
                FetchGate.Release();
            }

            lock (LockObj) { ModToVehicleCache[mod.Id] = ""; }
            return null;
        }
    }

    // =========================================================================
    // Custom Smooth Controls (Afterburner Stripe, Red Bolt Badge, Cover Cards)
    // =========================================================================
}
