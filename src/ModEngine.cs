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
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ThunderDock
{
    public class ModEngine
    {
        public static readonly string AppDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".thunderdock");
        public static readonly string ManifestPath = Path.Combine(AppDataDir, "manifest.json");
        public static readonly string DisabledDir = Path.Combine(AppDataDir, "disabled_mods");
        public static readonly string DevDisabledDir = Path.Combine(AppDataDir, "disabled_mods_dev");
        public static readonly string SoundCacheDir = Path.Combine(AppDataDir, "sound_cache");
        public static readonly string DevSoundCacheDir = Path.Combine(AppDataDir, "sound_cache_dev");
        public static readonly string ThumbsDir = Path.Combine(AppDataDir, "thumbnails");
        public static readonly string StagingDir = Path.Combine(AppDataDir, "staging");
        public static readonly string CookieJarPath = Path.Combine(AppDataDir, "wtlive_cookies.txt");
        public static readonly string DefaultDownloadsDir = BrowserHelper.GetWindowsDownloadsFolder();

        // v5.6-exp (.NET 8): Uses System.Text.Json via JsonCompat

        public ManifestData Data { get; private set; }

        public bool IsDevServer
        {
            get { return Data != null && string.Equals(Data.ActiveServer, "dev", StringComparison.OrdinalIgnoreCase); }
        }

        public string ActiveWtDir
        {
            get { return IsDevServer ? (Data.DevWtDir ?? "") : (Data.WtDir ?? ""); }
            set
            {
                if (IsDevServer) Data.DevWtDir = value ?? "";
                else Data.WtDir = value ?? "";
            }
        }

        public List<ModRecord> ActiveMods
        {
            get
            {
                if (IsDevServer)
                {
                    if (Data.DevMods == null) Data.DevMods = new List<ModRecord>();
                    return Data.DevMods;
                }
                if (Data.Mods == null) Data.Mods = new List<ModRecord>();
                return Data.Mods;
            }
        }

        public string ActiveDisabledDir
        {
            get { return IsDevServer ? DevDisabledDir : DisabledDir; }
        }

        public string ActiveSoundCacheDir
        {
            get { return IsDevServer ? DevSoundCacheDir : SoundCacheDir; }
        }

        public void SetActiveServer(string server)
        {
            Data.ActiveServer = string.Equals(server, "dev", StringComparison.OrdinalIgnoreCase) ? "dev" : "live";
            if (IsDevServer && (string.IsNullOrEmpty(Data.DevWtDir) || !Directory.Exists(Data.DevWtDir)))
                Data.DevWtDir = GuessDevServerDir(Data.WtDir);
            Save();
        }

        public string ActiveDownloadsDir
        {
            get
            {
                if (Data != null && Data.Settings != null && !string.IsNullOrEmpty(Data.Settings.CustomDownloadsDir) && Directory.Exists(Data.Settings.CustomDownloadsDir))
                    return Data.Settings.CustomDownloadsDir;
                return DefaultDownloadsDir;
            }
        }

        public ModEngine()
        {
            Directory.CreateDirectory(AppDataDir);
            Directory.CreateDirectory(DisabledDir);
            Directory.CreateDirectory(DevDisabledDir);
            Directory.CreateDirectory(SoundCacheDir);
            Directory.CreateDirectory(DevSoundCacheDir);
            Directory.CreateDirectory(ThumbsDir);
            Directory.CreateDirectory(StagingDir);
            Data = LoadManifest();
            if (Data.Settings == null) Data.Settings = new AppSettings();
            Theme.ApplySettings(Data.Settings);
        }

        private ManifestData LoadManifest()
        {
            if (File.Exists(ManifestPath))
            {
                try
                {
                    ManifestData m = JsonCompat.Deserialize<ManifestData>(File.ReadAllText(ManifestPath, Encoding.UTF8));
                    if (m != null)
                    {
                        if (m.Mods == null) m.Mods = new List<ModRecord>();
                        if (m.DevMods == null) m.DevMods = new List<ModRecord>();
                        foreach (ModRecord mr in m.Mods.Concat(m.DevMods))
                        {
                            if (!string.IsNullOrEmpty(mr.Thumbnail))
                            {
                                string tn = Path.GetFileName(mr.Thumbnail);
                                if (tn.StartsWith("wtlive_", StringComparison.OrdinalIgnoreCase) &&
                                    !tn.StartsWith("wtlive_v2_", StringComparison.OrdinalIgnoreCase))
                                {
                                    try { if (File.Exists(mr.Thumbnail)) File.Delete(mr.Thumbnail); } catch { }
                                    mr.Thumbnail = "";
                                }
                            }
                        }
                        if (string.IsNullOrEmpty(m.ActiveServer)) m.ActiveServer = "live";
                        if (m.Settings == null) m.Settings = new AppSettings();
                        if (string.IsNullOrWhiteSpace(m.Settings.UpdateUrl))
                            m.Settings.UpdateUrl = SelfUpdater.DefaultRepoUrl;
                        if (string.IsNullOrEmpty(m.WtDir) || !Directory.Exists(m.WtDir))
                            m.WtDir = GuessWarThunderDir();
                        if (string.IsNullOrEmpty(m.DevWtDir) || !Directory.Exists(m.DevWtDir))
                            m.DevWtDir = GuessDevServerDir(m.WtDir);
                        return m;
                    }
                }
                catch { }
            }
            ManifestData fresh = new ManifestData();
            fresh.WtDir = GuessWarThunderDir();
            fresh.DevWtDir = GuessDevServerDir(fresh.WtDir);
            return fresh;
        }

        public void Save()
        {
            string tmpPath = ManifestPath + ".tmp";
            File.WriteAllText(tmpPath, JsonCompat.Serialize(Data), Encoding.UTF8);
            File.Copy(tmpPath, ManifestPath, true);
            try { File.Delete(tmpPath); } catch { }
        }

        public static string GuessDevServerDir(string liveWtDir)
        {
            List<string> cands = new List<string>();
            if (!string.IsNullOrEmpty(liveWtDir))
            {
                try
                {
                    string parent = Path.GetDirectoryName(liveWtDir.TrimEnd('\\', '/'));
                    if (!string.IsNullOrEmpty(parent))
                    {
                        cands.Add(Path.Combine(parent, "WarThunderDev"));
                        cands.Add(Path.Combine(parent, "War Thunder Dev"));
                    }
                }
                catch { }
            }
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            cands.Add(Path.Combine(localApp, "WarThunderDev"));
            cands.Add(@"C:\WarThunderDev");
            cands.Add(@"D:\WarThunderDev");
            cands.Add(@"E:\WarThunderDev");
            cands.Add(@"C:\Program Files (x86)\WarThunderDev");
            cands.Add(@"C:\Program Files\WarThunderDev");
            cands.Add(@"C:\Program Files (x86)\Steam\steamapps\common\War Thunder Dev");
            cands.Add(@"D:\SteamLibrary\steamapps\common\War Thunder Dev");

            try
            {
                object gObj = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Gaijin\WarThunderDev", "install_dir", null);
                if (gObj != null) cands.Insert(0, gObj.ToString());
            }
            catch { }

            foreach (string c in cands)
            {
                if (!string.IsNullOrEmpty(c) && Directory.Exists(c) &&
                    (File.Exists(Path.Combine(c, "config.blk")) || File.Exists(Path.Combine(c, "launcher.exe"))))
                    return c;
            }
            return "";
        }

        public static string GuessWarThunderDir()
        {
            List<string> candidates = new List<string>();
            try
            {
                object spObj = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null);
                if (spObj == null) spObj = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null);
                if (spObj != null)
                {
                    string steamRoot = spObj.ToString().Replace('/', '\\');
                    candidates.Add(Path.Combine(steamRoot, @"steamapps\common\War Thunder"));

                    string vdfPath = Path.Combine(steamRoot, @"steamapps\libraryfolders.vdf");
                    if (File.Exists(vdfPath))
                    {
                        string vdf = File.ReadAllText(vdfPath);
                        foreach (Match m in Regex.Matches(vdf, @"""path""\s*""([^""]+)"""))
                        {
                            string libPath = m.Groups[1].Value.Replace(@"\\", @"\");
                            candidates.Add(Path.Combine(libPath, @"steamapps\common\War Thunder"));
                        }
                    }
                }
            }
            catch { }

            candidates.AddRange(new string[]
            {
                @"C:\Program Files (x86)\Steam\steamapps\common\War Thunder",
                @"C:\Program Files\Steam\steamapps\common\War Thunder",
                @"D:\SteamLibrary\steamapps\common\War Thunder",
                @"E:\SteamLibrary\steamapps\common\War Thunder",
                @"F:\SteamLibrary\steamapps\common\War Thunder",
                @"C:\WarThunder",
                @"D:\WarThunder",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WarThunder")
            });

            foreach (string c in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (Directory.Exists(c) && File.Exists(Path.Combine(c, "config.blk"))) return c;
            }
            return "";
        }

        public static string CleanDisplayName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "Unnamed Mod";
            string s = raw.Trim();
            try { s = Uri.UnescapeDataString(s); } catch { }
            if (s.Contains("+")) s = s.Replace('+', ' ');
            s = Regex.Replace(s, @"\s{2,}", " ").Trim();
            return string.IsNullOrEmpty(s) ? raw.Trim() : s;
        }

        public static string SanitizeName(string name)
        {
            string cleaned = Regex.Replace(name ?? "", @"[<>:""/\\|?*]+", "_").Trim(' ', '.');
            if (cleaned.Length > 64) cleaned = cleaned.Substring(0, 64).Trim(' ', '.');
            if (string.IsNullOrEmpty(cleaned)) return "mod_" + Guid.NewGuid().ToString("N").Substring(0, 6);
            return cleaned;
        }

        public static string DetectArchiveExtension(string filePath)
        {
            try
            {
                byte[] hdr = new byte[16];
                using (FileStream fs = File.OpenRead(filePath))
                {
                    int read = fs.Read(hdr, 0, hdr.Length);
                    if (read >= 4)
                    {
                        if (hdr[0] == 0x50 && hdr[1] == 0x4B) return ".zip";
                        if (hdr[0] == 0x52 && hdr[1] == 0x61 && hdr[2] == 0x72 && hdr[3] == 0x21) return ".rar";
                        if (hdr[0] == 0x37 && hdr[1] == 0x7A && hdr[2] == 0xBC && hdr[3] == 0xAF) return ".7z";
                        string headStr = Encoding.ASCII.GetString(hdr, 0, read).TrimStart().ToLowerInvariant();
                        if (headStr.StartsWith("<") || headStr.StartsWith("<!doc") || headStr.StartsWith("<html")) return ".html";
                    }
                }
            }
            catch { }
            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            if (ext == ".pkg")
            {
                try
                {
                    string sample = File.ReadAllText(filePath);
                    if (sample.Length > 0 && !sample.TrimStart().StartsWith("<") && (sample.Contains("{") || sample.Contains("=")))
                        return ".blk";
                }
                catch { }
            }
            return ext;
        }

        public static bool IsFileReady(string filePath)
        {
            try
            {
                using (FileStream fs = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.None))
                    return fs.Length > 0;
            }
            catch { return false; }
        }

        private static void ExtractArchive(string archivePath, string destDir)
        {
            string ext = DetectArchiveExtension(archivePath);
            if (ext == ".html")
                throw new InvalidOperationException("The server returned a webpage instead of a mod archive (this post may require manual download from Google Drive/Mega).");

            if (ext == ".zip")
            {
                ZipFile.ExtractToDirectory(archivePath, destDir);
                return;
            }
            string[] extractors = new string[]
            {
                @"C:\Program Files\7-Zip\7z.exe",
                @"C:\Program Files (x86)\7-Zip\7z.exe",
                @"C:\Program Files\WinRAR\UnRAR.exe",
                @"C:\Program Files (x86)\WinRAR\UnRAR.exe",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "tar.exe")
            };
            foreach (string tool in extractors)
            {
                if (!File.Exists(tool)) continue;
                string toolName = Path.GetFileName(tool);
                bool isUnrar = toolName.Equals("UnRAR.exe", StringComparison.OrdinalIgnoreCase);
                bool isTar = toolName.Equals("tar.exe", StringComparison.OrdinalIgnoreCase);
                string args;
                if (isUnrar) args = "x -o+ \"" + archivePath + "\" \"" + destDir + "\\\"";
                else if (isTar) args = "-xf \"" + archivePath + "\" -C \"" + destDir + "\"";
                else args = "x -y \"-o" + destDir + "\" \"" + archivePath + "\"";
                ProcessStartInfo psi = new ProcessStartInfo(tool, args);
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                try
                {
                    using (Process p = Process.Start(psi))
                    {
                        p.WaitForExit();
                        if (p.ExitCode == 0 && Directory.GetFiles(destDir, "*", SearchOption.AllDirectories).Length > 0) return;
                    }
                }
                catch { }
            }
            throw new InvalidOperationException(
                "Cannot extract '" + Path.GetFileName(archivePath) + "' (" + ext + "). .zip works built-in (and .7z/.rar on Windows 11); install free 7-Zip if extraction fails.");
        }

        private static string UnwrapSingleRoot(string dir)
        {
            string cur = dir;
            while (true)
            {
                string[] entries = Directory.GetFileSystemEntries(cur)
                    .Where(e => Path.GetFileName(e) != "__MACOSX")
                    .ToArray();
                if (entries.Length == 1 && Directory.Exists(entries[0])) cur = entries[0];
                else break;
            }
            return cur;
        }

        private static string ReadBlkSampleLower(string blkPath)
        {
            try
            {
                using (StreamReader sr = new StreamReader(blkPath, Encoding.UTF8, true))
                {
                    char[] buf = new char[65536];
                    int n = sr.Read(buf, 0, buf.Length);
                    if (n <= 0) return "";
                    return new string(buf, 0, n).ToLowerInvariant();
                }
            }
            catch { return ""; }
        }

        private static bool IsLikelyHangarBlkContent(string sample)
        {
            if (string.IsNullOrEmpty(sample)) return false;
            if (sample.Contains("crosshairhorvert") || sample.Contains("drawlines") || sample.Contains("drawcircles")) return false;
            if (sample.Contains("replace_tex{") || sample.Contains("set_tex{")) return false;
            if (sample.Contains("camerapos") || sample.Contains("defcamera") || sample.Contains("hangarplace") ||
                sample.Contains("backgroundmodel") || sample.Contains("modelpos") || sample.Contains("unitpos") ||
                sample.Contains("shippos") || sample.Contains("tankpos") || sample.Contains("aircraftpos") ||
                sample.Contains("hydroplanepos") || sample.Contains("for_unit") || sample.Contains("hangar_field") ||
                sample.Contains("allow_camera_") || sample.Contains("camera_target"))
                return true;
            if (sample.Contains("level:t=") && (sample.Contains("env{") || sample.Contains("dof") || sample.Contains("camera") || sample.Contains("defaulttime") || sample.Contains("hangar")))
                return true;
            return false;
        }

        private static int ScoreHangarBlk(string absPath, string relPath)
        {
            string fname = Path.GetFileName(relPath).ToLowerInvariant();
            if (fname == "config.blk") return -10000;
            string normRel = relPath.Replace('\\', '/').TrimStart('/').ToLowerInvariant();
            int depth = normRel.Split('/').Length - 1;
            int score = 0;
            if (depth == 0) score += 1000;
            else if (depth == 1) score += 250;
            else score -= depth * 120;

            if (normRel.StartsWith("content/") || normRel.StartsWith("levels/") || normRel.StartsWith("pkg_local/") ||
                normRel.Contains("/content/") || normRel.Contains("/levels/") || normRel.Contains("/pkg_local/"))
                score -= 600;

            if (fname.Contains("hangar")) score += 350;

            if (!string.IsNullOrEmpty(absPath) && File.Exists(absPath))
            {
                string sample = ReadBlkSampleLower(absPath);
                if (sample.Contains("level:t=")) score += 450;
                if (IsLikelyHangarBlkContent(sample)) score += 400;
                if (sample.Contains("mission_settings") && !sample.Contains("camerapos") && !sample.Contains("unitpos")) score -= 300;
            }
            return score;
        }

        public static string FindPrimaryHangarBlk(ModRecord hangarMod, string wtDir)
        {
            if (hangarMod == null || hangarMod.Files == null) return "";
            List<string> blks = hangarMod.Files
                .Where(f => f.EndsWith(".blk", StringComparison.OrdinalIgnoreCase) &&
                            !Path.GetFileName(f).Equals("config.blk", StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (blks.Count == 0) return "";
            string bestRel = "";
            int bestScore = int.MinValue;
            foreach (string rel in blks)
            {
                string abs = !string.IsNullOrEmpty(wtDir) ? Path.Combine(wtDir, rel.Replace('/', '\\')) : "";
                int sc = ScoreHangarBlk(abs, rel);
                if (sc > bestScore)
                {
                    bestScore = sc;
                    bestRel = rel;
                }
            }
            return bestRel.Replace('\\', '/').TrimStart('/');
        }

        public static string ExtractHangarLevelPath(string blkAbsPath)
        {
            if (string.IsNullOrEmpty(blkAbsPath) || !File.Exists(blkAbsPath)) return "";
            try
            {
                string text = ReadBlkSampleLower(blkAbsPath);
                Match m = Regex.Match(text, "level\\s*:\\s*t\\s*=\\s*\"([^\"]+)\"");
                return m.Success ? m.Groups[1].Value.Trim().Replace('\\', '/').TrimStart('/') : "";
            }
            catch { return ""; }
        }

        private static string ResolveSkinRoot(string workDir)
        {
            // War Thunder only reads UserSkins\<skin_folder>\*.blk (1 level deep).
            // If an archive has README.txt + Subfolder\vehicle.blk + Subfolder\*.dds, unwrap to Subfolder.
            List<string> rootBlks = Directory.GetFiles(workDir, "*.blk", SearchOption.TopDirectoryOnly)
                .Where(f => !Path.GetFileName(f).Equals("config.blk", StringComparison.OrdinalIgnoreCase)).ToList();
            if (rootBlks.Count > 0) return workDir;

            List<string> allBlks = Directory.GetFiles(workDir, "*.blk", SearchOption.AllDirectories)
                .Where(f => !f.Contains("__MACOSX") && !Path.GetFileName(f).Equals("config.blk", StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => f.Length).ToList();
            if (allBlks.Count > 0)
            {
                string parent = Path.GetDirectoryName(allBlks[0]);
                if (!string.IsNullOrEmpty(parent) && parent.Length >= workDir.Length)
                    return parent;
            }
            return workDir;
        }

        private static string ResolveHangarRoot(string workDir)
        {
            // 1. Find primary hangar .blk and check its level:t="..." target path first
            List<string> blks = Directory.GetFiles(workDir, "*.blk", SearchOption.AllDirectories)
                .Where(f => !f.Contains("__MACOSX") && !Path.GetFileName(f).Equals("config.blk", StringComparison.OrdinalIgnoreCase))
                .ToList();
            string bestBlk = null;
            int bestScore = int.MinValue;
            foreach (string blk in blks)
            {
                string rel = blk.Substring(workDir.Length).TrimStart('\\', '/');
                int sc = ScoreHangarBlk(blk, rel);
                if (sc > bestScore)
                {
                    bestScore = sc;
                    bestBlk = blk;
                }
            }

            if (!string.IsNullOrEmpty(bestBlk))
            {
                string lvlRel = ExtractHangarLevelPath(bestBlk);
                if (!string.IsNullOrEmpty(lvlRel))
                {
                    string lvlName = Path.GetFileName(lvlRel);
                    string lvlSuffix = "/" + lvlRel.ToLowerInvariant();
                    List<string> binMatches = Directory.GetFiles(workDir, lvlName, SearchOption.AllDirectories)
                        .Where(f => !f.Contains("__MACOSX")).ToList();
                    foreach (string bm in binMatches)
                    {
                        string bmNorm = bm.Replace('\\', '/');
                        if (bmNorm.ToLowerInvariant().EndsWith(lvlSuffix))
                        {
                            string rootCand = bm.Substring(0, bm.Length - lvlRel.Length).TrimEnd('\\', '/');
                            if (rootCand.Length >= workDir.TrimEnd('\\', '/').Length && Directory.Exists(rootCand))
                                return rootCand;
                        }
                    }
                }
            }

            // 2. Otherwise locate the folder containing content/, levels/, or pkg_local/
            List<string> dirs = new List<string>();
            dirs.Add(workDir);
            try { dirs.AddRange(Directory.GetDirectories(workDir, "*", SearchOption.AllDirectories)); } catch { }

            foreach (string d in dirs.OrderBy(p => p.Length))
            {
                string name = Path.GetFileName(d).ToLowerInvariant();
                if (name == "__macosx") continue;
                if (name == "content" || name == "levels" || name == "pkg_local")
                {
                    string parent = Path.GetDirectoryName(d);
                    if (!string.IsNullOrEmpty(parent) && parent.Length >= workDir.Length)
                    {
                        string parentName = Path.GetFileName(parent).ToLowerInvariant();
                        if (parentName != "content" && parentName != "pkg_local")
                            return parent;
                    }
                }
            }

            // 3. Fallback to primary hangar .blk parent
            if (!string.IsNullOrEmpty(bestBlk))
            {
                string parent = Path.GetDirectoryName(bestBlk);
                if (!string.IsNullOrEmpty(parent) && parent.Length >= workDir.Length)
                    return parent;
            }
            return workDir;
        }

        private static string[] DetectModType(string workDir, string modName, string typeHint)
        {
            List<string> files = Directory.GetFiles(workDir, "*", SearchOption.AllDirectories)
                .Where(f => !f.Contains("__MACOSX")).ToList();
            if (files.Count == 0) return new string[] { "userskin", "Empty archive" };

            HashSet<string> exts = new HashSet<string>(files.Select(f => Path.GetExtension(f).ToLowerInvariant()));
            if (exts.Contains(".bank")) return new string[] { "sound", "FMOD .bank sound mod" };

            string nameLow = (modName ?? "").ToLowerInvariant();
            string hintLow = (typeHint ?? "").ToLowerInvariant();
            bool nameSaysHangar = nameLow.Contains("hangar");
            bool hintSaysLocation = hintLow == "location" || hintLow == "hangar";
            bool hintSaysSight = hintLow == "sight" || hintLow == "usersight";
            bool nameSaysSight = nameLow.Contains("sight") || nameLow.Contains("прицел") ||
                                 nameLow.Contains("reticle") || nameLow.Contains("crosshair");

            List<string> blks = files
                .Where(f => f.EndsWith(".blk", StringComparison.OrdinalIgnoreCase) &&
                            !Path.GetFileName(f).Equals("config.blk", StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => f.Substring(workDir.Length).Split('\\', '/').Length)
                .ToList();

            bool hasPkgLocalOrLevels = files.Any(f =>
            {
                string lp = f.ToLowerInvariant().Replace('\\', '/');
                return lp.Contains("/pkg_local/") || lp.Contains("/content/") ||
                       (lp.Contains("/levels/") && lp.EndsWith(".bin"));
            });

            bool hasSightBlk = false;
            bool hasMissionBlk = false;
            bool hasSkinBlk = false;
            string hangarBlkFound = null;

            foreach (string blk in blks)
            {
                string lp = blk.ToLowerInvariant().Replace('\\', '/');
                string fname = Path.GetFileName(lp);
                if (lp.Contains("/usersights/") || lp.Contains("/all_tanks/")) return new string[] { "usersight", "UserSights folder" };

                string sample = ReadBlkSampleLower(blk);
                if (sample.Contains("crosshair") || sample.Contains("drawlines") || sample.Contains("drawcircles") ||
                    sample.Contains("drawquads") || sample.Contains("drawtexts") || sample.Contains("matchexpclass") ||
                    sample.Contains("thousandth") || sample.Contains("fontsizemult") || sample.Contains("linesizemult") ||
                    sample.Contains("rangefinder") || sample.Contains("drawcentralline") || sample.Contains("ballisticstable") ||
                    sample.Contains("sight_quads"))
                {
                    hasSightBlk = true;
                    continue;
                }
                if (sample.Contains("replace_tex{") || sample.Contains("set_tex{"))
                {
                    hasSkinBlk = true;
                    continue;
                }
                if (IsLikelyHangarBlkContent(sample) || fname.Contains("hangar"))
                {
                    hangarBlkFound = Path.GetFileName(blk);
                    break;
                }
                if (lp.Contains("/usermissions/") || sample.Contains("mission_settings") || sample.Contains("triggers{"))
                    hasMissionBlk = true;
            }

            // Custom hangars take priority over .dds/.tga (hangars often bundle custom textures) and over usermission fallback
            if (!string.IsNullOrEmpty(hangarBlkFound))
                return new string[] { "hangar", "Custom hangar (" + hangarBlkFound + ")" };
            if (blks.Count > 0 && !hasSightBlk && !hasSkinBlk && (nameSaysHangar || hintSaysLocation || hasPkgLocalOrLevels))
                return new string[] { "hangar", "Custom hangar location (" + Path.GetFileName(blks[0]) + ")" };

            if (exts.Contains(".csv") && !exts.Contains(".dds") && !exts.Contains(".tga"))
                return new string[] { "localization", "CSV localization files" };
            if (exts.Contains(".dds") || exts.Contains(".tga") || hasSkinBlk)
                return new string[] { "userskin", "DDS / TGA skin textures" };
            if (hasSightBlk || (hintSaysSight && blks.Count > 0))
                return new string[] { "usersight", "Custom tank sight .blk" };
            if (hasMissionBlk)
                return new string[] { "usermission", "Custom mission .blk" };
            // A .blk-only archive with zero .dds/.tga skin textures is a custom sight, never a UserSkin
            if (blks.Count > 0 && (nameSaysSight || !exts.Contains(".dds") && !exts.Contains(".tga")))
                return new string[] { "usersight", "Custom tank sight .blk" };

            return new string[] { "userskin", "UserSkin package" };
        }

        private static string FindPreviewImage(List<string> files)
        {
            string[] imgExts = new string[] { ".jpg", ".jpeg", ".png", ".bmp" };
            List<string> imgs = files.Where(f => imgExts.Contains(Path.GetExtension(f).ToLowerInvariant())).ToList();
            if (imgs.Count == 0) return null;
            string pref = imgs.FirstOrDefault(f => Regex.IsMatch(Path.GetFileName(f), "preview|thumb|cover|screen", RegexOptions.IgnoreCase));
            if (pref != null) return pref;
            return imgs.OrderByDescending(f => new FileInfo(f).Length).First();
        }

        public string ResolveUserSightsRoot()
        {
            // Modern War Thunder stores UserSights in:
            //   <Documents>\My Games\WarThunder\Saves\<account_id>\production\UserSights
            // Resolve MyDocuments dynamically so both standard Documents and OneDrive-redirected Documents work per user.
            List<string> docCandidates = new List<string>();
            Action<string> addDoc = delegate(string p)
            {
                if (string.IsNullOrWhiteSpace(p)) return;
                try
                {
                    string full = Path.GetFullPath(p).TrimEnd('\\', '/');
                    if (Directory.Exists(full) && !docCandidates.Contains(full, StringComparer.OrdinalIgnoreCase))
                        docCandidates.Add(full);
                }
                catch { }
            };

            addDoc(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrEmpty(userProfile)) addDoc(Path.Combine(userProfile, "Documents"));
            string oneDrive = Environment.GetEnvironmentVariable("OneDrive");
            if (!string.IsNullOrEmpty(oneDrive)) addDoc(Path.Combine(oneDrive, "Documents"));
            string oneDriveCons = Environment.GetEnvironmentVariable("OneDriveConsumer");
            if (!string.IsNullOrEmpty(oneDriveCons)) addDoc(Path.Combine(oneDriveCons, "Documents"));

            string bestSightsDir = null;
            DateTime bestWrite = DateTime.MinValue;
            bool bestExistsAlready = false;

            foreach (string docs in docCandidates)
            {
                string savesDir = Path.Combine(docs, "My Games", "WarThunder", "Saves");
                if (!Directory.Exists(savesDir)) continue;
                try
                {
                    foreach (string acctDir in Directory.GetDirectories(savesDir))
                    {
                        string acctName = Path.GetFileName(acctDir);
                        if (!Regex.IsMatch(acctName ?? "", @"^\d+$")) continue;

                        string branch = IsDevServer && Directory.Exists(Path.Combine(acctDir, "dev")) ? "dev" : "production";
                        string branchDir = Path.Combine(acctDir, branch);
                        if (!Directory.Exists(branchDir)) continue;

                        string usDir = Path.Combine(branchDir, "UserSights");
                        bool hasUs = Directory.Exists(usDir);
                        DateTime wt = hasUs ? Directory.GetLastWriteTimeUtc(usDir) : Directory.GetLastWriteTimeUtc(branchDir);

                        if (bestSightsDir == null || (hasUs && !bestExistsAlready) || (hasUs == bestExistsAlready && wt > bestWrite))
                        {
                            bestSightsDir = usDir;
                            bestWrite = wt;
                            bestExistsAlready = hasUs;
                        }
                    }
                }
                catch { }
            }

            if (!string.IsNullOrEmpty(bestSightsDir)) return bestSightsDir;
            return !string.IsNullOrEmpty(ActiveWtDir) ? Path.Combine(ActiveWtDir, "UserSights") : "";
        }

        public string ResolveInstallDestPath(string modType, string destRel)
        {
            string winRel = (destRel ?? "").Replace('/', '\\').TrimStart('\\');
            if (Path.IsPathRooted(winRel)) return winRel;
            if (string.Equals(modType, "usersight", StringComparison.OrdinalIgnoreCase) ||
                winRel.StartsWith("UserSights\\", StringComparison.OrdinalIgnoreCase))
            {
                string sightsRoot = ResolveUserSightsRoot();
                if (!string.IsNullOrEmpty(sightsRoot))
                {
                    string sub = StripLeadingFolder(winRel, "UserSights");
                    return Path.Combine(sightsRoot, sub);
                }
            }
            return Path.Combine(ActiveWtDir, winRel);
        }

        public string ResolveModFilePath(ModRecord mod, string relPath)
        {
            string winRel = (relPath ?? "").Replace('/', '\\').TrimStart('\\');
            if (Path.IsPathRooted(winRel)) return winRel;

            bool isSightPath = (mod != null && string.Equals(mod.Type, "usersight", StringComparison.OrdinalIgnoreCase)) ||
                               winRel.StartsWith("UserSights\\", StringComparison.OrdinalIgnoreCase);
            if (isSightPath)
            {
                string sightsRoot = ResolveUserSightsRoot();
                if (!string.IsNullOrEmpty(sightsRoot))
                {
                    string sub = StripLeadingFolder(winRel, "UserSights");
                    string docsPath = Path.Combine(sightsRoot, sub);
                    if (File.Exists(docsPath)) return docsPath;

                    // Backwards compatibility for legacy sights still inside <WT>\UserSights
                    if (!string.IsNullOrEmpty(ActiveWtDir))
                    {
                        string legacyPath = Path.Combine(ActiveWtDir, winRel);
                        if (File.Exists(legacyPath)) return legacyPath;
                    }
                    return docsPath;
                }
            }
            return Path.Combine(ActiveWtDir, winRel);
        }

        private void PruneEmptyParents(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return;
            List<string> protectedRoots = new List<string>();
            if (!string.IsNullOrEmpty(ActiveWtDir))
            {
                string rootNorm = Path.GetFullPath(ActiveWtDir).TrimEnd('\\', '/').ToLowerInvariant();
                protectedRoots.Add(rootNorm);
                protectedRoots.Add(Path.Combine(rootNorm, "userskins"));
                protectedRoots.Add(Path.Combine(rootNorm, "usersights"));
                protectedRoots.Add(Path.Combine(rootNorm, "usermissions"));
                protectedRoots.Add(Path.Combine(rootNorm, "sound"));
                protectedRoots.Add(Path.Combine(rootNorm, "sound\\mod"));
                protectedRoots.Add(Path.Combine(rootNorm, "lang"));
                protectedRoots.Add(Path.Combine(rootNorm, "content"));
                protectedRoots.Add(Path.Combine(rootNorm, "content\\pkg_local"));
                protectedRoots.Add(Path.Combine(rootNorm, "levels"));
            }
            string sightsRoot = ResolveUserSightsRoot();
            string sightsNorm = "";
            if (!string.IsNullOrEmpty(sightsRoot))
            {
                sightsNorm = Path.GetFullPath(sightsRoot).TrimEnd('\\', '/').ToLowerInvariant();
                protectedRoots.Add(sightsNorm);
                protectedRoots.Add(Path.Combine(sightsNorm, "all_tanks"));
                protectedRoots.Add(Path.Combine(sightsNorm, "tank_sight_presets"));
            }

            string wtRootNorm = !string.IsNullOrEmpty(ActiveWtDir) ? Path.GetFullPath(ActiveWtDir).TrimEnd('\\', '/').ToLowerInvariant() : "";
            string dir = Path.GetDirectoryName(filePath);
            while (!string.IsNullOrEmpty(dir))
            {
                string norm = Path.GetFullPath(dir).TrimEnd('\\', '/').ToLowerInvariant();
                bool insideWt = wtRootNorm.Length > 0 && norm.StartsWith(wtRootNorm);
                bool insideSights = sightsNorm.Length > 0 && norm.StartsWith(sightsNorm);
                if (protectedRoots.Contains(norm) || (!insideWt && !insideSights)) break;
                try
                {
                    if (Directory.Exists(dir) && Directory.GetFileSystemEntries(dir).Length == 0)
                    {
                        Directory.Delete(dir, false);
                        dir = Path.GetDirectoryName(dir);
                    }
                    else break;
                }
                catch { break; }
            }
        }

        public ModRecord InstallFromSource(string sourcePath, string customName, string localThumbPath, string wtLiveId, string wtLiveUrl)
        {
            return InstallFromSource(sourcePath, customName, localThumbPath, wtLiveId, wtLiveUrl, "");
        }

        public ModRecord InstallFromSource(string sourcePath, string customName, string localThumbPath, string wtLiveId, string wtLiveUrl, string typeHint)
        {
            if (string.IsNullOrEmpty(ActiveWtDir) || !Directory.Exists(ActiveWtDir))
                throw new InvalidOperationException("Please select your War Thunder folder first (bottom-left Game Link card or Settings).");

            string tmp = Path.Combine(Path.GetTempPath(), "thunderdock_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(tmp);
            try
            {
                string workDir;
                string defaultName;
                if (Directory.Exists(sourcePath))
                {
                    workDir = sourcePath;
                    defaultName = Path.GetFileName(sourcePath.TrimEnd('\\', '/'));
                }
                else if (DetectArchiveExtension(sourcePath) == ".blk")
                {
                    string blkName = SanitizeName(string.IsNullOrWhiteSpace(customName) ? Path.GetFileNameWithoutExtension(sourcePath) : customName) + ".blk";
                    File.Copy(sourcePath, Path.Combine(tmp, blkName), true);
                    workDir = tmp;
                    defaultName = Path.GetFileNameWithoutExtension(sourcePath);
                }
                else if (Path.GetExtension(sourcePath).Equals(".bank", StringComparison.OrdinalIgnoreCase) ||
                         Path.GetExtension(sourcePath).Equals(".csv", StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(sourcePath, Path.Combine(tmp, Path.GetFileName(sourcePath)), true);
                    workDir = tmp;
                    defaultName = Path.GetFileNameWithoutExtension(sourcePath);
                }
                else
                {
                    ExtractArchive(sourcePath, tmp);
                    workDir = UnwrapSingleRoot(tmp);
                    defaultName = Path.GetFileNameWithoutExtension(sourcePath);

                    // v5.5: Auto-extract nested .zip/.7z/.rar archives (1 level deep) so sound/mod packs wrapping inner zips never miss files
                    try
                    {
                        List<string> initialFiles = Directory.GetFiles(workDir, "*", SearchOption.AllDirectories)
                            .Where(f => !IsJunkFile(f)).ToList();
                        bool hasDirectPayload = initialFiles.Any(f =>
                        {
                            string e = Path.GetExtension(f).ToLowerInvariant();
                            return e == ".bank" || e == ".fsb" || e == ".blk" || e == ".csv" || e == ".dds" || e == ".tga";
                        });
                        List<string> nestedArchives = initialFiles.Where(f =>
                        {
                            string e = Path.GetExtension(f).ToLowerInvariant();
                            return e == ".zip" || e == ".7z" || e == ".rar";
                        }).ToList();
                        if (nestedArchives.Count > 0 && (!hasDirectPayload || string.Equals(typeHint, "sound", StringComparison.OrdinalIgnoreCase)))
                        {
                            int nIdx = 0;
                            foreach (string na in nestedArchives)
                            {
                                string subDst = Path.Combine(workDir, "_nested_" + (nIdx++));
                                Directory.CreateDirectory(subDst);
                                try { ExtractArchive(na, subDst); } catch { }
                            }
                        }
                    }
                    catch { }
                }

                string modName = CleanDisplayName(string.IsNullOrWhiteSpace(customName) ? defaultName : customName.Trim());
                string[] det = DetectModType(workDir, modName, typeHint);
                string modType = det[0];
                string reason = det[1];
                string slug = SanitizeName(modName);
                string modId = Guid.NewGuid().ToString("N").Substring(0, 10);

                List<string> files = Directory.GetFiles(workDir, "*", SearchOption.AllDirectories)
                    .Where(f => !IsJunkFile(f)).ToList();
                if (files.Count == 0) throw new InvalidOperationException("No files found inside that archive.");

                string savedThumb = "";
                if (!string.IsNullOrEmpty(localThumbPath) && File.Exists(localThumbPath))
                {
                    string ext = Path.GetExtension(localThumbPath).ToLowerInvariant();
                    if (string.IsNullOrEmpty(ext)) ext = ".jpg";
                    string dst = Path.Combine(ThumbsDir, modId + ext);
                    File.Copy(localThumbPath, dst, true);
                    savedThumb = dst;
                }
                else
                {
                    string found = FindPreviewImage(files);
                    if (found != null)
                    {
                        string dst = Path.Combine(ThumbsDir, modId + Path.GetExtension(found).ToLowerInvariant());
                        File.Copy(found, dst, true);
                        savedThumb = dst;
                    }
                }

                // Only one custom hangar can be active in War Thunder at a time
                if (modType == "hangar")
                {
                    foreach (ModRecord otherHangar in ActiveMods.Where(m => m.Type == "hangar" && m.Enabled).ToList())
                    {
                        try { ToggleMod(otherHangar.Id); } catch { }
                    }
                }

                List<string> installedRel = new List<string>();
                List<string> filesToCopy = files;
                string copyBaseDir = workDir;
                if (modType == "userskin")
                {
                    copyBaseDir = ResolveSkinRoot(workDir);
                    filesToCopy = Directory.GetFiles(copyBaseDir, "*", SearchOption.AllDirectories)
                        .Where(f => !IsJunkFile(f)).ToList();
                }
                else if (modType == "sound")
                {
                    List<string> bankFiles = files.Where(f =>
                        f.EndsWith(".bank", StringComparison.OrdinalIgnoreCase) ||
                        f.EndsWith(".fsb", StringComparison.OrdinalIgnoreCase)).ToList();
                    if (bankFiles.Count > 0)
                        filesToCopy = DeduplicateSoundFiles(bankFiles, workDir);
                }
                else if (modType == "hangar")
                {
                    copyBaseDir = ResolveHangarRoot(workDir);
                    filesToCopy = Directory.GetFiles(copyBaseDir, "*", SearchOption.AllDirectories)
                        .Where(f => !IsJunkFile(f)).ToList();
                    if (!copyBaseDir.Equals(workDir, StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (string outerBlk in Directory.GetFiles(workDir, "*.blk", SearchOption.TopDirectoryOnly))
                        {
                            if (!Path.GetFileName(outerBlk).Equals("config.blk", StringComparison.OrdinalIgnoreCase) &&
                                !filesToCopy.Any(x => Path.GetFileName(x).Equals(Path.GetFileName(outerBlk), StringComparison.OrdinalIgnoreCase)))
                            {
                                filesToCopy.Add(outerBlk);
                            }
                        }
                    }
                }

                string soundCacheModDir = modType == "sound" ? Path.Combine(ActiveSoundCacheDir, modId) : null;
                if (soundCacheModDir != null) Directory.CreateDirectory(soundCacheModDir);

                foreach (string src in filesToCopy)
                {
                    string rel = src.StartsWith(copyBaseDir, StringComparison.OrdinalIgnoreCase)
                        ? src.Substring(copyBaseDir.Length).TrimStart('\\', '/')
                        : Path.GetFileName(src);
                    string ext = Path.GetExtension(src).ToLowerInvariant();
                    string fname = Path.GetFileName(src);
                    if (ext == ".zip" || ext == ".7z" || ext == ".rar") continue;
                    string destRel;
                    if (modType == "userskin") destRel = Path.Combine("UserSkins", Path.Combine(slug, rel));
                    else if (modType == "sound") destRel = Path.Combine("sound\\mod", fname);
                    else if (modType == "localization") destRel = ext == ".csv" ? Path.Combine("lang", fname) : Path.Combine("lang", rel);
                    else if (modType == "usersight")
                    {
                        string cleanRel = StripLeadingFolder(rel, "UserSights").Replace('/', '\\').TrimStart('\\');
                        bool hasSubfolder = cleanRel.Contains("\\");
                        if (hasSubfolder)
                            destRel = Path.Combine("UserSights", cleanRel);
                        else
                            destRel = Path.Combine("UserSights", Path.Combine("all_tanks", cleanRel));
                    }
                    else if (modType == "usermission")
                    {
                        string cleanRel = StripLeadingFolder(rel, "UserMissions");
                        destRel = Path.Combine("UserMissions", cleanRel);
                    }
                    else if (modType == "hangar")
                    {
                        // Never overwrite the user's War Thunder config.blk or dump root README/preview images into <WT>\
                        if (fname.Equals("config.blk", StringComparison.OrdinalIgnoreCase)) continue;
                        bool isRootFile = !rel.Contains("\\") && !rel.Contains("/");
                        if (isRootFile && (ext == ".txt" || ext == ".md" || ext == ".url" || ext == ".pdf" || ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".bmp"))
                            continue;
                        string normRel = rel.Replace('\\', '/');
                        if (normRel.StartsWith("pkg_local/", StringComparison.OrdinalIgnoreCase))
                            destRel = Path.Combine("content", rel);
                        else
                            destRel = rel;
                    }
                    else destRel = Path.Combine("UserSkins", Path.Combine(slug, rel));

                    string destAbs = ResolveInstallDestPath(modType, destRel);
                    Directory.CreateDirectory(Path.GetDirectoryName(destAbs));
                    File.Copy(src, destAbs, true);
                    if (soundCacheModDir != null)
                    {
                        try { File.Copy(src, Path.Combine(soundCacheModDir, fname), true); } catch { }
                    }
                    installedRel.Add(destRel.Replace('\\', '/'));
                }

                if (modType == "sound")
                {
                    ModFingerprinter.FingerprintResult fp = ModFingerprinter.IdentifySoundFiles(
                        installedRel.Select(r => Path.Combine(ActiveWtDir, r.Replace('/', '\\'))), modName);
                    reason = fp.Summary;
                }
                else if (modType == "localization")
                {
                    ModFingerprinter.FingerprintResult fp = ModFingerprinter.IdentifyLocalizationDir(
                        Path.Combine(ActiveWtDir, "lang"), modName);
                    reason = fp.Summary;
                }

                ModRecord rec = new ModRecord();
                rec.Id = modId;
                rec.Name = modName;
                rec.Type = modType;
                rec.DetectionReason = reason;
                rec.Enabled = true;
                rec.InstalledAt = DateTime.Now.ToString("MMM d, yyyy");
                rec.Thumbnail = savedThumb;
                rec.WtLiveId = wtLiveId ?? "";
                rec.WtLiveUrl = wtLiveUrl ?? "";
                rec.SourceArchivePath = (!string.IsNullOrEmpty(sourcePath) && File.Exists(sourcePath) && !sourcePath.StartsWith(StagingDir, StringComparison.OrdinalIgnoreCase)) ? sourcePath : "";
                rec.HealthStatus = "ok";
                rec.HealthIssue = "";
                rec.Files = installedRel.Distinct().OrderBy(x => x).ToList();

                // v5.5: Assign smart LoadOrder (crew/voice add-ons default above main sound overhauls)
                NormalizeCategoryLoadOrders(modType);
                List<ModRecord> sameType = ActiveMods.Where(m => string.Equals(m.Type, modType, StringComparison.OrdinalIgnoreCase)).ToList();
                if (modType == "sound" && IsFocusedSoundAddon(rec))
                {
                    List<ModRecord> overhauls = sameType.Where(m => IsMainSoundOverhaul(m)).ToList();
                    if (overhauls.Count > 0)
                    {
                        int minOverhaul = overhauls.Min(m => m.LoadOrder);
                        rec.LoadOrder = minOverhaul - 1;
                    }
                    else
                    {
                        rec.LoadOrder = sameType.Count > 0 ? sameType.Min(m => m.LoadOrder) - 1 : 1;
                    }
                }
                else
                {
                    rec.LoadOrder = sameType.Count > 0 ? sameType.Max(m => m.LoadOrder) + 1 : 1;
                }

                ActiveMods.Add(rec);
                NormalizeCategoryLoadOrders(modType);
                if (modType == "sound") ApplySoundLoadOrder();
                SyncConfigFlags(null);
                Save();
                return rec;
            }
            finally
            {
                try { Directory.Delete(tmp, true); } catch { }
            }
        }

        public int ScanExistingMods()
        {
            if (string.IsNullOrEmpty(ActiveWtDir) || !Directory.Exists(ActiveWtDir)) return 0;
            HashSet<string> existing = new HashSet<string>(ActiveMods.Select(m => m.Name.ToLowerInvariant()));
            int added = 0;

            string[][] scanTargets = new string[][]
            {
                new string[] { "UserSkins", "userskin", "Imported from UserSkins" },
                new string[] { "UserMissions", "usermission", "Imported from UserMissions" }
            };

            foreach (string[] st in scanTargets)
            {
                string folder = Path.Combine(ActiveWtDir, st[0]);
                if (!Directory.Exists(folder)) continue;
                foreach (string dir in Directory.GetDirectories(folder))
                {
                    string rawName = Path.GetFileName(dir);
                    string name = CleanDisplayName(rawName);
                    if (existing.Contains(name.ToLowerInvariant()) || existing.Contains(rawName.ToLowerInvariant())) continue;
                    List<string> files = Directory.GetFiles(dir, "*", SearchOption.AllDirectories).ToList();
                    if (files.Count == 0) continue;

                    string modId = Guid.NewGuid().ToString("N").Substring(0, 10);
                    string savedThumb = "";
                    string found = FindPreviewImage(files);
                    if (found != null)
                    {
                        string dst = Path.Combine(ThumbsDir, modId + Path.GetExtension(found).ToLowerInvariant());
                        File.Copy(found, dst, true);
                        savedThumb = dst;
                    }

                    ModRecord rec = new ModRecord();
                    rec.Id = modId;
                    rec.Name = name;
                    rec.Type = st[1];
                    rec.DetectionReason = st[2];
                    rec.Enabled = true;
                    rec.InstalledAt = DateTime.Now.ToString("MMM d, yyyy");
                    rec.Thumbnail = savedThumb;
                    rec.Files = files.Select(f => f.Substring(ActiveWtDir.Length).TrimStart('\\', '/').Replace('\\', '/')).ToList();
                    ActiveMods.Add(rec);
                    existing.Add(name.ToLowerInvariant());
                    added++;
                }
            }

            // Scan modern UserSights folder in Documents\My Games\WarThunder\Saves\<id>\production\UserSights
            string sightsRoot = ResolveUserSightsRoot();
            if (!string.IsNullOrEmpty(sightsRoot) && Directory.Exists(sightsRoot))
            {
                HashSet<string> trackedSightFiles = new HashSet<string>(
                    ActiveMods.Where(m => m.Type == "usersight" && m.Files != null).SelectMany(m => m.Files),
                    StringComparer.OrdinalIgnoreCase);

                foreach (string dir in Directory.GetDirectories(sightsRoot))
                {
                    string rawName = Path.GetFileName(dir);
                    if (string.Equals(rawName, "tank_sight_presets", StringComparison.OrdinalIgnoreCase)) continue;
                    List<string> files = Directory.GetFiles(dir, "*.blk", SearchOption.AllDirectories).ToList();
                    if (files.Count == 0) continue;

                    if (string.Equals(rawName, "all_tanks", StringComparison.OrdinalIgnoreCase))
                    {
                        // Track individual untracked .blk sights inside all_tanks
                        foreach (string blk in files)
                        {
                            string relSub = blk.Substring(sightsRoot.Length).TrimStart('\\', '/').Replace('\\', '/');
                            string relKey = "UserSights/" + relSub;
                            if (trackedSightFiles.Contains(relKey)) continue;
                            string sName = CleanDisplayName(Path.GetFileNameWithoutExtension(blk));
                            if (existing.Contains(sName.ToLowerInvariant())) continue;

                            ModRecord rec = new ModRecord();
                            rec.Id = Guid.NewGuid().ToString("N").Substring(0, 10);
                            rec.Name = sName;
                            rec.Type = "usersight";
                            rec.DetectionReason = "Imported from UserSights (all_tanks)";
                            rec.Enabled = true;
                            rec.InstalledAt = DateTime.Now.ToString("MMM d, yyyy");
                            rec.Thumbnail = "";
                            rec.Files = new List<string> { relKey };
                            ActiveMods.Add(rec);
                            existing.Add(sName.ToLowerInvariant());
                            trackedSightFiles.Add(relKey);
                            added++;
                        }
                    }
                    else
                    {
                        string name = CleanDisplayName(rawName);
                        if (existing.Contains(name.ToLowerInvariant()) || existing.Contains(rawName.ToLowerInvariant())) continue;
                        List<string> relFiles = files.Select(f => "UserSights/" + f.Substring(sightsRoot.Length).TrimStart('\\', '/').Replace('\\', '/')).ToList();
                        if (relFiles.All(rf => trackedSightFiles.Contains(rf))) continue;

                        ModRecord rec = new ModRecord();
                        rec.Id = Guid.NewGuid().ToString("N").Substring(0, 10);
                        rec.Name = name;
                        rec.Type = "usersight";
                        rec.DetectionReason = "Imported from UserSights";
                        rec.Enabled = true;
                        rec.InstalledAt = DateTime.Now.ToString("MMM d, yyyy");
                        rec.Thumbnail = "";
                        rec.Files = relFiles;
                        ActiveMods.Add(rec);
                        existing.Add(name.ToLowerInvariant());
                        added++;
                    }
                }
            }

            // Also detect loose .blk mission files sitting directly inside UserMissions\
            string missionsDir = Path.Combine(ActiveWtDir, "UserMissions");
            if (Directory.Exists(missionsDir))
            {
                HashSet<string> trackedMissionFiles = new HashSet<string>(
                    ActiveMods.SelectMany(m => m.Files ?? new List<string>()),
                    StringComparer.OrdinalIgnoreCase);
                foreach (string blkFile in Directory.GetFiles(missionsDir, "*.blk", SearchOption.TopDirectoryOnly))
                {
                    string rel = blkFile.Substring(ActiveWtDir.Length).TrimStart('\\', '/').Replace('\\', '/');
                    string rawName = Path.GetFileNameWithoutExtension(blkFile);
                    string name = CleanDisplayName(rawName);
                    if (trackedMissionFiles.Contains(rel) || existing.Contains(name.ToLowerInvariant()) || existing.Contains(rawName.ToLowerInvariant()))
                        continue;

                    ModRecord mrec = new ModRecord();
                    mrec.Id = Guid.NewGuid().ToString("N").Substring(0, 10);
                    mrec.Name = name;
                    mrec.Type = "usermission";
                    mrec.DetectionReason = "Imported from UserMissions";
                    mrec.Enabled = true;
                    mrec.InstalledAt = DateTime.Now.ToString("MMM d, yyyy");
                    mrec.Files = new List<string> { rel };
                    ActiveMods.Add(mrec);
                    existing.Add(name.ToLowerInvariant());
                    added++;
                }
            }

            // Clean URL-encoded '+' in previously imported UserSkin names
            bool updatedAny = false;
            foreach (ModRecord existingSkin in ActiveMods.Where(m => m.Type == "userskin" && m.Name != null && (m.Name.Contains("+") || m.Name.Contains("%20"))).ToList())
            {
                string cleaned = CleanDisplayName(existingSkin.Name);
                if (cleaned != existingSkin.Name)
                {
                    existingSkin.Name = cleaned;
                    updatedAny = true;
                }
            }

            // Refresh fingerprint on any existing generic Sound Mod Pack entries
            foreach (ModRecord existingMod in ActiveMods.Where(m => m.Type == "sound" && m.Enabled).ToList())
            {
                if (existingMod.Name.StartsWith("Sound Mod Pack", StringComparison.OrdinalIgnoreCase) ||
                    existingMod.Name.StartsWith("Full Sound Overhaul Pack", StringComparison.OrdinalIgnoreCase) ||
                    existingMod.DetectionReason == "Imported from sound\\mod")
                {
                    List<string> absList = (existingMod.Files ?? new List<string>())
                        .Select(r => Path.Combine(ActiveWtDir, r.Replace('/', '\\')))
                        .Where(File.Exists).ToList();
                    if (absList.Count > 0)
                    {
                        ModFingerprinter.FingerprintResult fp = ModFingerprinter.IdentifySoundFiles(absList, "");
                        existingMod.Name = fp.DisplayName;
                        existingMod.DetectionReason = fp.Summary;
                        updatedAny = true;
                    }
                }
            }

            // Detect untracked .bank sound files sitting in sound\mod (OPEX, RCSM, IASM, Crew Voices, etc.)
            string soundModDir = Path.Combine(ActiveWtDir, "sound\\mod");
            if (Directory.Exists(soundModDir))
            {
                HashSet<string> trackedFiles = new HashSet<string>(
                    ActiveMods.SelectMany(m => m.Files ?? new List<string>()),
                    StringComparer.OrdinalIgnoreCase);
                List<string> untrackedAbs = Directory.GetFiles(soundModDir, "*.bank", SearchOption.TopDirectoryOnly)
                    .Where(f => !trackedFiles.Contains(f.Substring(ActiveWtDir.Length).TrimStart('\\', '/').Replace('\\', '/')))
                    .OrderBy(x => x)
                    .ToList();
                if (untrackedAbs.Count > 0)
                {
                    List<string> allInDir = Directory.GetFiles(soundModDir, "*", SearchOption.TopDirectoryOnly).ToList();
                    ModFingerprinter.FingerprintResult fp = ModFingerprinter.IdentifySoundFiles(allInDir, "");
                    ModRecord srec = new ModRecord();
                    srec.Id = Guid.NewGuid().ToString("N").Substring(0, 10);
                    srec.Name = fp.DisplayName;
                    srec.Type = "sound";
                    srec.DetectionReason = fp.Summary;
                    srec.Enabled = true;
                    srec.InstalledAt = DateTime.Now.ToString("MMM d, yyyy");
                    srec.Files = untrackedAbs.Select(f => f.Substring(ActiveWtDir.Length).TrimStart('\\', '/').Replace('\\', '/')).ToList();
                    ActiveMods.Add(srec);
                    added++;
                }
            }

            // Detect installed Localization mods in <WT>\lang (Realistic Localization, Translation Packs, Custom Kill Messages)
            string langDir = Path.Combine(ActiveWtDir, "lang");
            if (Directory.Exists(langDir))
            {
                List<string> langCsvs = Directory.GetFiles(langDir, "*.csv", SearchOption.TopDirectoryOnly).ToList();
                if (langCsvs.Count > 0)
                {
                    bool alreadyHasLang = ActiveMods.Any(m => m.Type == "localization");
                    if (!alreadyHasLang)
                    {
                        ModFingerprinter.FingerprintResult lfp = ModFingerprinter.IdentifyLocalizationDir(langDir, "");
                        ModRecord lrec = new ModRecord();
                        lrec.Id = Guid.NewGuid().ToString("N").Substring(0, 10);
                        lrec.Name = lfp.DisplayName;
                        lrec.Type = "localization";
                        lrec.DetectionReason = lfp.Summary;
                        lrec.Enabled = true;
                        lrec.InstalledAt = DateTime.Now.ToString("MMM d, yyyy");
                        lrec.Files = langCsvs.Select(f => f.Substring(ActiveWtDir.Length).TrimStart('\\', '/').Replace('\\', '/')).ToList();
                        ActiveMods.Add(lrec);
                        added++;
                    }
                    else
                    {
                        ModRecord existingLoc = ActiveMods.FirstOrDefault(m => m.Type == "localization" && m.Enabled);
                        if (existingLoc != null)
                        {
                            ModFingerprinter.FingerprintResult lfp = ModFingerprinter.IdentifyLocalizationDir(langDir, existingLoc.Name);
                            existingLoc.DetectionReason = lfp.Summary;
                            updatedAny = true;
                        }
                    }
                }
            }

            // Detect active custom hangar wired in config.blk if not yet tracked
            try
            {
                ConfigBlkManager hcfg = new ConfigBlkManager(ActiveWtDir);
                string activeHgr = hcfg.ActiveHangarBlk;
                if (!string.IsNullOrEmpty(activeHgr))
                {
                    string hAbs = Path.Combine(ActiveWtDir, activeHgr.Replace('/', '\\'));
                    bool alreadyTracked = ActiveMods.Any(m => m.Type == "hangar" && m.Files != null &&
                        m.Files.Any(f => f.Equals(activeHgr, StringComparison.OrdinalIgnoreCase)));
                    if (!alreadyTracked && File.Exists(hAbs))
                    {
                        ModRecord hrec = new ModRecord();
                        hrec.Id = Guid.NewGuid().ToString("N").Substring(0, 10);
                        hrec.Name = CleanDisplayName(Path.GetFileNameWithoutExtension(activeHgr));
                        hrec.Type = "hangar";
                        hrec.DetectionReason = "Detected from config.blk (" + Path.GetFileName(activeHgr) + ")";
                        hrec.Enabled = true;
                        hrec.InstalledAt = DateTime.Now.ToString("MMM d, yyyy");
                        hrec.Files = new List<string> { activeHgr.Replace('\\', '/') };
                        ActiveMods.Add(hrec);
                        added++;
                    }
                }
            }
            catch { }

            // Detect untracked root *hangar*.blk files placed manually in the War Thunder folder
            try
            {
                foreach (string rblk in Directory.GetFiles(ActiveWtDir, "*hangar*.blk", SearchOption.TopDirectoryOnly))
                {
                    string fn = Path.GetFileName(rblk);
                    if (fn.Equals("config.blk", StringComparison.OrdinalIgnoreCase)) continue;
                    string rel = fn;
                    bool already = ActiveMods.Any(m => m.Type == "hangar" && m.Files != null &&
                        m.Files.Any(f => f.Equals(rel, StringComparison.OrdinalIgnoreCase)));
                    if (already) continue;
                    string hName = CleanDisplayName(Path.GetFileNameWithoutExtension(fn));
                    if (existing.Contains(hName.ToLowerInvariant())) continue;

                    ModRecord hrec = new ModRecord();
                    hrec.Id = Guid.NewGuid().ToString("N").Substring(0, 10);
                    hrec.Name = hName;
                    hrec.Type = "hangar";
                    hrec.DetectionReason = "Detected hangar .blk in game root";
                    hrec.Enabled = false; // keep disabled unless wired in config.blk
                    hrec.InstalledAt = DateTime.Now.ToString("MMM d, yyyy");
                    hrec.Files = new List<string> { rel };
                    ActiveMods.Add(hrec);
                    existing.Add(hName.ToLowerInvariant());
                    added++;
                }
            }
            catch { }

            if (added > 0 || updatedAny)
            {
                SyncConfigFlags(null);
                Save();
            }
            return added;
        }

        public void ToggleMod(string modId)
        {
            if (string.IsNullOrEmpty(ActiveWtDir) || !Directory.Exists(ActiveWtDir)) return;
            ModRecord mod = ActiveMods.FirstOrDefault(m => m.Id == modId);
            if (mod == null) return;
            string stash = Path.Combine(ActiveDisabledDir, modId);

            try
            {
                if (mod.Enabled)
                {
                    if (mod.Type == "sound") EnsureSoundModCached(mod);
                    Directory.CreateDirectory(stash);
                    foreach (string rel in mod.Files)
                    {
                        string winRel = rel.Replace('/', '\\');
                        string srcFile = ResolveModFilePath(mod, rel);
                        bool sharedWithOther = ActiveMods.Any(o => o.Id != mod.Id && o.Enabled && o.Files != null && o.Files.Contains(rel, StringComparer.OrdinalIgnoreCase));
                        if (File.Exists(srcFile))
                        {
                            string dst = Path.Combine(stash, winRel);
                            Directory.CreateDirectory(Path.GetDirectoryName(dst));
                            if (File.Exists(dst)) File.Delete(dst);
                            if (sharedWithOther)
                            {
                                File.Copy(srcFile, dst, true);
                            }
                            else
                            {
                                File.Move(srcFile, dst);
                                PruneEmptyParents(srcFile);
                            }
                        }
                    }
                    mod.Enabled = false;
                }
                else
                {
                    if (mod.Type == "hangar")
                    {
                        foreach (ModRecord otherH in ActiveMods.Where(m => m.Id != mod.Id && m.Type == "hangar" && m.Enabled).ToList())
                        {
                            try { ToggleMod(otherH.Id); } catch { }
                        }
                    }
                    foreach (string rel in mod.Files)
                    {
                        string winRel = rel.Replace('/', '\\');
                        string srcFile = Path.Combine(stash, winRel);
                        if (File.Exists(srcFile))
                        {
                            string dst = ResolveInstallDestPath(mod.Type, rel);
                            Directory.CreateDirectory(Path.GetDirectoryName(dst));
                            if (File.Exists(dst)) File.Delete(dst);
                            File.Move(srcFile, dst);
                        }
                    }
                    try { if (Directory.Exists(stash)) Directory.Delete(stash, true); } catch { }
                    mod.Enabled = true;
                }
            }
            catch (IOException)
            {
                throw new InvalidOperationException("A file in '" + mod.Name + "' is currently locked by War Thunder. Close the game first and try again.");
            }
            catch (UnauthorizedAccessException)
            {
                throw new InvalidOperationException("Permission denied while modifying '" + mod.Name + "'. Close War Thunder or run ThunderDock as Administrator.");
            }
            if (mod.Type == "sound") ApplySoundLoadOrder();
            SyncConfigFlags(null);
            Save();
        }

        public void SetAllEnabled(bool enable)
        {
            foreach (ModRecord m in ActiveMods.ToList())
            {
                if (m.Enabled != enable) ToggleMod(m.Id);
            }
        }

        public void SetModeEnabled(bool skinsMode, bool enable)
        {
            foreach (ModRecord m in ActiveMods.ToList())
            {
                bool isSkin = m.Type == "userskin";
                if (isSkin == skinsMode && m.Enabled != enable) ToggleMod(m.Id);
            }
        }

        public string EnsureSubfolder(string relSubfolder)
        {
            if (string.Equals(relSubfolder, "UserSights", StringComparison.OrdinalIgnoreCase))
            {
                string sightsDir = ResolveUserSightsRoot();
                if (string.IsNullOrEmpty(sightsDir))
                    throw new InvalidOperationException("Please select your War Thunder folder first.");
                if (!Directory.Exists(sightsDir)) Directory.CreateDirectory(sightsDir);
                return sightsDir;
            }
            if (string.IsNullOrEmpty(ActiveWtDir) || !Directory.Exists(ActiveWtDir))
                throw new InvalidOperationException("Please select your War Thunder folder first.");
            string full = Path.Combine(ActiveWtDir, relSubfolder);
            if (!Directory.Exists(full)) Directory.CreateDirectory(full);
            return full;
        }

        public int PurgeAllSoundModsAndConfig()
        {
            if (string.IsNullOrEmpty(ActiveWtDir) || !Directory.Exists(ActiveWtDir))
                throw new InvalidOperationException("Please select your War Thunder folder first.");

            int deletedFiles = 0;
            string soundModDir = Path.Combine(ActiveWtDir, "sound\\mod");
            if (Directory.Exists(soundModDir))
            {
                foreach (string f in Directory.GetFiles(soundModDir, "*", SearchOption.AllDirectories))
                {
                    try { File.Delete(f); deletedFiles++; } catch { }
                }
                foreach (string d in Directory.GetDirectories(soundModDir))
                {
                    try { Directory.Delete(d, true); } catch { }
                }
            }

            List<ModRecord> soundMods = ActiveMods.Where(m => m.Type == "sound").ToList();
            foreach (ModRecord sm in soundMods)
            {
                try { string stash = Path.Combine(ActiveDisabledDir, sm.Id); if (Directory.Exists(stash)) Directory.Delete(stash, true); } catch { }
                try { if (!string.IsNullOrEmpty(sm.Thumbnail) && File.Exists(sm.Thumbnail)) File.Delete(sm.Thumbnail); } catch { }
                ActiveMods.Remove(sm);
            }

            ConfigBlkManager cfg = new ConfigBlkManager(ActiveWtDir);
            if (cfg.Exists) cfg.RemoveBlockFlag("sound", "enable_mod:b");
            Save();
            return deletedFiles;
        }

        public List<string> VerifyLocalizationSystem(out bool allReady)
        {
            List<string> lines = new List<string>();
            allReady = true;
            if (string.IsNullOrEmpty(ActiveWtDir) || !Directory.Exists(ActiveWtDir))
            {
                lines.Add("✗ War Thunder folder is not set.");
                allReady = false;
                return lines;
            }
            lines.Add("✓ Game folder: " + ActiveWtDir);

            string langDir = Path.Combine(ActiveWtDir, "lang");
            if (!Directory.Exists(langDir))
            {
                lines.Add("✗ lang\\ folder does not exist yet (click Open / Create lang Folder or install a localization mod).");
                allReady = false;
            }
            else
            {
                string[] csvs = Directory.GetFiles(langDir, "*.csv", SearchOption.TopDirectoryOnly);
                if (csvs.Length == 0)
                {
                    lines.Add("! lang\\ folder exists, but has 0 .csv files.");
                    allReady = false;
                }
                else
                {
                    lines.Add("✓ Found " + csvs.Length + " .csv localization file(s) in lang\\.");
                    ModFingerprinter.FingerprintResult lfp = ModFingerprinter.IdentifyLocalizationDir(langDir, "");
                    lines.Add("✓ Recognized Localization: " + lfp.Summary);
                }
            }

            ConfigBlkManager cfg = new ConfigBlkManager(ActiveWtDir);
            if (!cfg.Exists)
            {
                lines.Add("✗ config.blk not found in War Thunder root.");
                allReady = false;
            }
            else
            {
                if (cfg.IsReadOnly)
                    lines.Add("! config.blk is marked Read-Only (ThunderDock will auto-unlock it when writing).");
                else
                    lines.Add("✓ config.blk found and writable.");

                if (cfg.IsLocalizationEnabled)
                    lines.Add("✓ debug{ testLocalization:b=yes } is ACTIVE in config.blk.");
                else
                {
                    lines.Add("✗ debug{ testLocalization:b=yes } is OFF or MISSING in config.blk (click Add / Remove testLocalization:b=yes).");
                    allReady = false;
                }
            }
            lines.Add(allReady ? "✓ LOCALIZATION SYSTEM READY — launch War Thunder!" : "✗ Localization needs attention (see items above).");
            return lines;
        }

        public List<string> VerifySoundSystem(out bool allReady)
        {
            List<string> lines = new List<string>();
            allReady = true;

            if (string.IsNullOrEmpty(ActiveWtDir) || !Directory.Exists(ActiveWtDir))
            {
                lines.Add("✗ War Thunder game folder is not set.");
                allReady = false;
                return lines;
            }
            lines.Add("✓ Game folder: " + ActiveWtDir);

            string soundModDir = Path.Combine(ActiveWtDir, "sound\\mod");
            if (Directory.Exists(soundModDir))
            {
                string[] bankFiles = Directory.GetFiles(soundModDir, "*.bank", SearchOption.TopDirectoryOnly);
                int bankCount = bankFiles.Length;
                lines.Add("✓ sound\\mod folder ready (" + bankCount + " .bank file" + (bankCount == 1 ? "" : "s") + ")");
                if (bankCount > 0)
                {
                    ModFingerprinter.FingerprintResult sfp = ModFingerprinter.IdentifySoundFiles(
                        Directory.GetFiles(soundModDir, "*", SearchOption.TopDirectoryOnly), "");
                    lines.Add("✓ Recognized Sound Mod: " + sfp.DisplayName);
                }
                if (bankCount == 0)
                {
                    lines.Add("! No .bank files in sound\\mod yet — install a sound mod .zip.");
                    allReady = false;
                }
            }
            else
            {
                lines.Add("✗ sound\\mod folder does not exist yet (click Open / Create sound\\mod).");
                allReady = false;
            }

            ConfigBlkManager cfg = new ConfigBlkManager(ActiveWtDir);
            if (!cfg.Exists)
            {
                lines.Add("✗ config.blk not found in game folder.");
                allReady = false;
            }
            else
            {
                if (cfg.IsReadOnly)
                    lines.Add("! config.blk is marked Read-Only (ThunderDock will auto-unlock it when writing).");
                else
                    lines.Add("✓ config.blk found and writable.");

                if (cfg.IsSoundEnabled)
                    lines.Add("✓ sound{ enable_mod:b=yes } is ACTIVE in config.blk.");
                else
                {
                    lines.Add("✗ enable_mod:b=yes is MISSING from sound{} in config.blk.");
                    allReady = false;
                }
            }

            string langDir = Path.Combine(ActiveWtDir, "lang");
            if (Directory.Exists(langDir) && Directory.GetFiles(langDir, "*.csv", SearchOption.TopDirectoryOnly).Length > 0)
            {
                ModFingerprinter.FingerprintResult lfp = ModFingerprinter.IdentifyLocalizationDir(langDir, "");
                lines.Add("✓ Recognized Localization: " + lfp.Summary);
            }
            lines.Add(allReady ? "✓ SOUND SYSTEM READY — launch War Thunder!" : "✗ Sound system needs attention (see items above).");
            return lines;
        }

        public void RenameMod(string modId, string newName)
        {
            ModRecord mod = ActiveMods.FirstOrDefault(m => m.Id == modId);
            if (mod == null || string.IsNullOrWhiteSpace(newName)) return;
            mod.Name = newName.Trim();
            Save();
        }

        public void RemoveMod(string modId)
        {
            ModRecord mod = ActiveMods.FirstOrDefault(m => m.Id == modId);
            if (mod == null) return;
            if (!string.IsNullOrEmpty(ActiveWtDir))
            {
                foreach (string rel in mod.Files)
                {
                    bool usedByOtherEnabled = ActiveMods.Any(o => o.Id != mod.Id && o.Enabled && o.Files != null && o.Files.Contains(rel, StringComparer.OrdinalIgnoreCase));
                    if (usedByOtherEnabled) continue;
                    string target = ResolveModFilePath(mod, rel);
                    try
                    {
                        if (File.Exists(target))
                        {
                            File.Delete(target);
                            PruneEmptyParents(target);
                        }
                    }
                    catch { }
                }
            }
            try { string stash = Path.Combine(ActiveDisabledDir, modId); if (Directory.Exists(stash)) Directory.Delete(stash, true); } catch { }
            try { string sc = Path.Combine(ActiveSoundCacheDir, modId); if (Directory.Exists(sc)) Directory.Delete(sc, true); } catch { }
            try { if (!string.IsNullOrEmpty(mod.Thumbnail) && File.Exists(mod.Thumbnail)) File.Delete(mod.Thumbnail); } catch { }

            bool wasSound = mod.Type == "sound";
            ActiveMods.Remove(mod);
            if (wasSound) ApplySoundLoadOrder();
            SyncConfigFlags(mod.Type);
            Save();
        }

        // =====================================================================
        // v5.5: Load Order & Sound Priority Layering + Archive Placement Helpers
        // =====================================================================
        private static bool IsJunkFile(string path)
        {
            if (string.IsNullOrEmpty(path)) return true;
            if (path.IndexOf("__MACOSX", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            string fn = Path.GetFileName(path);
            return fn.Equals("Thumbs.db", StringComparison.OrdinalIgnoreCase) ||
                   fn.Equals(".DS_Store", StringComparison.OrdinalIgnoreCase) ||
                   fn.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase);
        }

        private static string StripLeadingFolder(string rel, string folderName)
        {
            if (string.IsNullOrEmpty(rel)) return rel;
            string norm = rel.Replace('/', '\\').TrimStart('\\');
            string prefix = folderName + "\\";
            while (norm.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                norm = norm.Substring(prefix.Length);
            return norm;
        }

        private static int ScoreSoundBankPath(string fullPath, string workDir)
        {
            string rel = fullPath.StartsWith(workDir, StringComparison.OrdinalIgnoreCase)
                ? fullPath.Substring(workDir.Length).TrimStart('\\', '/')
                : Path.GetFileName(fullPath);
            string low = rel.Replace('\\', '/').ToLowerInvariant();
            int score = 100;
            if (low.Contains("sound/mod/") || low.StartsWith("mod/")) score += 50;
            else if (!low.Contains("/")) score += 20;
            if (low.Contains("optional") || low.Contains("alt/") || low.Contains("alternative") ||
                low.Contains("backup") || low.Contains("old/") || low.Contains("disabled") ||
                low.Contains("vanilla") || low.Contains("extra"))
                score -= 60;
            // Prefer shallower paths when otherwise equal
            int depth = low.Count(c => c == '/');
            score -= depth * 2;
            return score;
        }

        private static List<string> DeduplicateSoundFiles(List<string> bankFiles, string workDir)
        {
            Dictionary<string, string> bestByName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, int> bestScore = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (string f in bankFiles)
            {
                string fn = Path.GetFileName(f);
                int sc = ScoreSoundBankPath(f, workDir);
                int prev;
                if (!bestScore.TryGetValue(fn, out prev) || sc > prev)
                {
                    bestScore[fn] = sc;
                    bestByName[fn] = f;
                }
            }
            return bestByName.Values.ToList();
        }

        public void NormalizeCategoryLoadOrders(string modType)
        {
            List<ModRecord> list = ActiveMods
                .Where(m => string.IsNullOrEmpty(modType) || string.Equals(m.Type, modType, StringComparison.OrdinalIgnoreCase))
                .OrderBy(m => m.LoadOrder > 0 ? m.LoadOrder : int.MaxValue)
                .ThenBy(m => (m.Type == "sound" && IsFocusedSoundAddon(m)) ? 0 : 1)
                .ThenBy(m => m.Name ?? "", StringComparer.OrdinalIgnoreCase)
                .ToList();
            for (int i = 0; i < list.Count; i++)
                list[i].LoadOrder = i + 1;
        }

        public void EnsureSoundModCached(ModRecord mod)
        {
            if (mod == null || mod.Type != "sound" || mod.Files == null || string.IsNullOrEmpty(ActiveWtDir)) return;
            string cacheDir = Path.Combine(ActiveSoundCacheDir, mod.Id);
            Directory.CreateDirectory(cacheDir);
            string stashDir = Path.Combine(ActiveDisabledDir, mod.Id);
            foreach (string rel in mod.Files)
            {
                string fname = Path.GetFileName(rel.Replace('/', '\\'));
                if (string.IsNullOrEmpty(fname)) continue;
                string cached = Path.Combine(cacheDir, fname);
                if (File.Exists(cached)) continue;
                string livePath = Path.Combine(ActiveWtDir, rel.Replace('/', '\\'));
                string stashPath = Path.Combine(stashDir, rel.Replace('/', '\\'));
                try
                {
                    if (mod.Enabled && File.Exists(livePath)) File.Copy(livePath, cached, true);
                    else if (File.Exists(stashPath)) File.Copy(stashPath, cached, true);
                    else if (File.Exists(livePath)) File.Copy(livePath, cached, true);
                }
                catch { }
            }
        }

        public int ApplySoundLoadOrder()
        {
            if (string.IsNullOrEmpty(ActiveWtDir) || !Directory.Exists(ActiveWtDir)) return 0;
            NormalizeCategoryLoadOrders("sound");
            List<ModRecord> enabledSounds = ActiveMods
                .Where(m => m.Type == "sound" && m.Enabled)
                .OrderByDescending(m => m.LoadOrder)
                .ThenBy(m => m.Name ?? "", StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (enabledSounds.Count == 0) return 0;

            string soundModDir = Path.Combine(ActiveWtDir, "sound\\mod");
            Directory.CreateDirectory(soundModDir);

            // Seed cache for any legacy sound mod installed before v5.5
            foreach (ModRecord sm in enabledSounds)
                EnsureSoundModCached(sm);

            // Layer bottom (highest LoadOrder number = lowest priority) to top (LoadOrder 1 = highest priority)
            // Higher-placed mods in the list always overwrite identically named .bank/.fsb files below them.
            int applied = 0;
            foreach (ModRecord sm in enabledSounds)
            {
                string cacheDir = Path.Combine(ActiveSoundCacheDir, sm.Id);
                if (!Directory.Exists(cacheDir)) continue;
                foreach (string rel in sm.Files)
                {
                    string fname = Path.GetFileName(rel.Replace('/', '\\'));
                    if (string.IsNullOrEmpty(fname)) continue;
                    string src = Path.Combine(cacheDir, fname);
                    if (!File.Exists(src)) continue;
                    string dst = Path.Combine(soundModDir, fname);
                    try
                    {
                        File.Copy(src, dst, true);
                        applied++;
                    }
                    catch { }
                }
            }
            return applied;
        }

        public bool MoveModInVisibleOrder(string modId, int delta, List<string> visibleOrderIds)
        {
            if (string.IsNullOrEmpty(modId) || visibleOrderIds == null || visibleOrderIds.Count < 2) return false;
            int idx = visibleOrderIds.IndexOf(modId);
            if (idx < 0) return false;
            int targetIdx = idx + delta;
            if (targetIdx < 0 || targetIdx >= visibleOrderIds.Count) return false;

            // Rebuild ordered list from current visible order and swap selected mod with neighbor
            List<ModRecord> ordered = new List<ModRecord>();
            foreach (string id in visibleOrderIds)
            {
                ModRecord rec = ActiveMods.FirstOrDefault(m => m.Id == id);
                if (rec != null) ordered.Add(rec);
            }
            if (idx >= ordered.Count || targetIdx >= ordered.Count) return false;

            ModRecord moved = ordered[idx];
            ordered[idx] = ordered[targetIdx];
            ordered[targetIdx] = moved;

            // Assign clean sequential LoadOrder values preserving any non-visible mods after them
            HashSet<string> seen = new HashSet<string>(ordered.Select(m => m.Id));
            int rank = 1;
            foreach (ModRecord m in ordered)
                m.LoadOrder = rank++;
            foreach (ModRecord m in ActiveMods.Where(x => !seen.Contains(x.Id)).OrderBy(x => x.LoadOrder > 0 ? x.LoadOrder : int.MaxValue))
                m.LoadOrder = rank++;

            if (moved.Type == "sound" || ordered[idx].Type == "sound")
                ApplySoundLoadOrder();
            Save();
            return true;
        }

        // =====================================================================
        // v5.6: Mod Health Verification & Clean In-Place Reinstall
        // =====================================================================
        public bool VerifyModHealth(ModRecord mod)
        {
            if (mod == null) return true;
            if (string.IsNullOrEmpty(ActiveWtDir) || !Directory.Exists(ActiveWtDir)) return true;

            List<string> details = new List<string>();
            if (mod.Files == null || mod.Files.Count == 0)
            {
                details.Add("[INCOMPLETE] No tracked files recorded for this mod.");
                mod.HealthStatus = "bugged";
                mod.HealthIssue = "No tracked files (incomplete install)";
                mod.HealthDetails = details;
                return false;
            }

            int missingCount = 0;
            int emptyCount = 0;
            string stashDir = Path.Combine(ActiveDisabledDir, mod.Id);
            string soundCacheDir = Path.Combine(ActiveSoundCacheDir, mod.Id);

            foreach (string rel in mod.Files)
            {
                string winRel = rel.Replace('/', '\\');
                string checkPath;
                if (mod.Enabled)
                {
                    checkPath = ResolveModFilePath(mod, rel);
                }
                else
                {
                    checkPath = Path.Combine(stashDir, winRel);
                    if (!File.Exists(checkPath) && mod.Type == "sound")
                        checkPath = Path.Combine(soundCacheDir, Path.GetFileName(winRel));
                }

                if (!File.Exists(checkPath))
                {
                    missingCount++;
                    details.Add("[MISSING] " + rel);
                }
                else
                {
                    try
                    {
                        FileInfo fi = new FileInfo(checkPath);
                        string ext = fi.Extension.ToLowerInvariant();
                        if (fi.Length == 0 && (ext == ".bank" || ext == ".fsb" || ext == ".blk" || ext == ".csv" || ext == ".dds" || ext == ".tga"))
                        {
                            emptyCount++;
                            details.Add("[CORRUPTED 0-BYTE] " + rel);
                        }
                    }
                    catch { }
                }
            }

            if (mod.Type == "sound" && !mod.Files.Any(f => f.EndsWith(".bank", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".fsb", StringComparison.OrdinalIgnoreCase)))
                details.Add("[MISSING PAYLOAD] No .bank or .fsb sound files found.");
            if (mod.Type == "userskin" && !mod.Files.Any(f => f.EndsWith(".blk", StringComparison.OrdinalIgnoreCase)))
                details.Add("[MISSING CONFIG] No skin .blk file found.");
            if (mod.Type == "usersight" && !mod.Files.Any(f => f.EndsWith(".blk", StringComparison.OrdinalIgnoreCase)))
                details.Add("[MISSING CONFIG] No sight .blk file found.");
            if (mod.Type == "localization" && !mod.Files.Any(f => f.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)))
                details.Add("[MISSING PAYLOAD] No .csv localization files found.");

            if (details.Count > 0)
            {
                mod.HealthStatus = "bugged";
                List<string> parts = new List<string>();
                if (missingCount > 0) parts.Add(missingCount + " missing file" + (missingCount == 1 ? "" : "s"));
                if (emptyCount > 0) parts.Add(emptyCount + " corrupted (0-byte) file" + (emptyCount == 1 ? "" : "s"));
                if (parts.Count == 0) parts.Add(details[0].Replace("[MISSING PAYLOAD] ", "").Replace("[MISSING CONFIG] ", ""));
                mod.HealthIssue = string.Join(", ", parts.ToArray());
                mod.HealthDetails = details;
                return false;
            }

            mod.HealthStatus = "ok";
            mod.HealthIssue = "";
            mod.HealthDetails = new List<string>();
            return true;
        }

        public int VerifyAllModsHealth()
        {
            if (string.IsNullOrEmpty(ActiveWtDir) || !Directory.Exists(ActiveWtDir)) return 0;
            int bugged = 0;
            foreach (ModRecord m in ActiveMods.ToList())
            {
                if (!VerifyModHealth(m)) bugged++;
            }
            Save();
            return bugged;
        }

        public ModRecord ReinstallModFromSource(ModRecord existing, string sourcePath, string newDownloadUrl)
        {
            if (existing == null) throw new ArgumentNullException("existing");
            string keepId = existing.Id;
            string keepName = existing.Name;
            int keepOrder = existing.LoadOrder;
            string keepThumb = existing.Thumbnail;
            string keepLiveId = existing.WtLiveId;
            string keepLiveUrl = existing.WtLiveUrl;
            string keepType = existing.Type;
            bool wasEnabled = existing.Enabled;

            // Temporarily copy thumbnail so RemoveMod doesn't lose custom cover art
            string tempThumb = null;
            if (!string.IsNullOrEmpty(keepThumb) && File.Exists(keepThumb))
            {
                try
                {
                    tempThumb = Path.Combine(StagingDir, "reinst_thumb_" + Guid.NewGuid().ToString("N").Substring(0, 6) + Path.GetExtension(keepThumb));
                    File.Copy(keepThumb, tempThumb, true);
                }
                catch { tempThumb = null; }
            }

            try
            {
                RemoveMod(keepId);
                ModRecord fresh = InstallFromSource(sourcePath, keepName, tempThumb, keepLiveId, keepLiveUrl, keepType);
                fresh.LoadOrder = keepOrder;
                if (!string.IsNullOrEmpty(newDownloadUrl))
                {
                    fresh.SourceDownloadUrl = newDownloadUrl;
                    fresh.SourceFileHash = WTLiveClient.ExtractDlHash(newDownloadUrl);
                }
                fresh.UpdateAvailable = false;
                fresh.LatestDownloadUrl = "";
                if (!wasEnabled && fresh.Enabled)
                {
                    try { ToggleMod(fresh.Id); } catch { }
                }
                NormalizeCategoryLoadOrders(fresh.Type);
                if (fresh.Type == "sound") ApplySoundLoadOrder();
                VerifyModHealth(fresh);
                Save();
                return fresh;
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempThumb))
                {
                    try { if (File.Exists(tempThumb)) File.Delete(tempThumb); } catch { }
                }
            }
        }

        public void SetThumbnail(string modId, string imagePath)
        {
            ModRecord mod = ActiveMods.FirstOrDefault(m => m.Id == modId);
            if (mod == null || !File.Exists(imagePath)) return;
            string ext = Path.GetExtension(imagePath).ToLowerInvariant();
            if (string.IsNullOrEmpty(ext)) ext = ".png";
            string dst = Path.Combine(ThumbsDir, modId + ext);
            File.Copy(imagePath, dst, true);
            mod.Thumbnail = dst;
            Save();
        }

        public string GetModFolder(ModRecord mod)
        {
            if (mod == null || string.IsNullOrEmpty(ActiveWtDir)) return ActiveWtDir;
            if (mod.Files != null && mod.Files.Count > 0)
            {
                string first = ResolveModFilePath(mod, mod.Files[0]);
                string dir = Path.GetDirectoryName(first);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) return dir;
            }
            if (mod.Type == "usersight")
            {
                string sr = ResolveUserSightsRoot();
                if (!string.IsNullOrEmpty(sr) && Directory.Exists(sr)) return sr;
            }
            return ActiveWtDir;
        }

        private static bool IsAddonSoundBank(string relPath)
        {
            string fn = Path.GetFileName(relPath ?? "").ToLowerInvariant();
            return fn.Contains("crew_dialogs") || fn.Contains("crew_") || fn.Contains("dialogs_") ||
                   fn.Contains("voice") || fn.Contains("speech") || fn.Contains("radio") ||
                   fn.Contains("rwr") || fn.Contains("music") || fn.Contains("announcer") ||
                   fn.Contains("chatter") || fn.Contains("siren");
        }

        private static bool IsMainSoundOverhaul(ModRecord m)
        {
            if (m == null || m.Type != "sound" || m.Files == null) return false;
            int coreCount = 0;
            foreach (string f in m.Files)
            {
                string fn = Path.GetFileName(f ?? "").ToLowerInvariant();
                if (fn.EndsWith(".bank") && !IsAddonSoundBank(fn)) coreCount++;
            }
            return coreCount >= 4 || m.Files.Count >= 10;
        }

        private static bool IsFocusedSoundAddon(ModRecord m)
        {
            if (m == null || m.Type != "sound" || m.Files == null || m.Files.Count == 0) return false;
            int bankCount = 0;
            int addonCount = 0;
            foreach (string f in m.Files)
            {
                string fn = Path.GetFileName(f ?? "").ToLowerInvariant();
                if (!fn.EndsWith(".bank")) continue;
                bankCount++;
                if (IsAddonSoundBank(fn)) addonCount++;
            }
            if (bankCount > 0 && addonCount == bankCount) return true;
            string low = ((m.Name ?? "") + " " + (m.DetectionReason ?? "")).ToLowerInvariant();
            bool namedAddon = low.Contains("crew") || low.Contains("voice") || low.Contains("optionnal") ||
                              low.Contains("optional") || low.Contains("addon") || low.Contains("add-on") ||
                              low.Contains("rwr") || low.Contains("radio");
            return namedAddon && bankCount > 0 && (addonCount * 2 >= bankCount);
        }

        private static bool IsCompatibleSoundOverridePair(ModRecord a, ModRecord b, List<string> sharedFiles)
        {
            if (a == null || b == null || a.Type != "sound" || b.Type != "sound" || sharedFiles.Count == 0) return false;
            foreach (string sf in sharedFiles)
            {
                if (!IsAddonSoundBank(sf)) return false;
            }
            bool aMain = IsMainSoundOverhaul(a);
            bool bMain = IsMainSoundOverhaul(b);
            bool aAddon = IsFocusedSoundAddon(a);
            bool bAddon = IsFocusedSoundAddon(b);
            return (aMain && bAddon) || (bMain && aAddon);
        }

        public List<string> FindConflicts(ModRecord target)
        {
            List<string> conflicts = new List<string>();
            if (target == null || !target.Enabled || target.Files == null) return conflicts;
            HashSet<string> targetFiles = new HashSet<string>(target.Files, StringComparer.OrdinalIgnoreCase);
            foreach (ModRecord other in ActiveMods)
            {
                if (other.Id == target.Id || !other.Enabled || other.Files == null) continue;
                List<string> shared = other.Files.Where(f => targetFiles.Contains(f)).ToList();
                if (shared.Count == 0) continue;
                if (IsCompatibleSoundOverridePair(target, other, shared)) continue;
                conflicts.Add(other.Name);
            }
            return conflicts;
        }

        public List<string> FindCompatibleOverrides(ModRecord target)
        {
            List<string> overrides = new List<string>();
            if (target == null || !target.Enabled || target.Files == null || target.Type != "sound") return overrides;
            bool targetIsMain = IsMainSoundOverhaul(target);
            bool targetIsAddon = !targetIsMain && IsFocusedSoundAddon(target);
            if (!targetIsMain && !targetIsAddon) return overrides;

            HashSet<string> targetFiles = new HashSet<string>(target.Files, StringComparer.OrdinalIgnoreCase);
            foreach (ModRecord other in ActiveMods)
            {
                if (other.Id == target.Id || !other.Enabled || other.Files == null || other.Type != "sound") continue;
                List<string> shared = other.Files.Where(f => targetFiles.Contains(f)).ToList();
                if (targetIsMain && IsFocusedSoundAddon(other))
                {
                    // Either overrides a crew bank in the overhaul (US/FR/DE) OR adds a new nation's crew bank (RU/JP/CN/etc.)
                    if (shared.Count == 0 || shared.All(f => IsAddonSoundBank(f)))
                        overrides.Add(other.Name);
                }
                else if (targetIsAddon && IsMainSoundOverhaul(other))
                {
                    if (shared.Count == 0 || shared.All(f => IsAddonSoundBank(f)))
                        overrides.Add(other.Name);
                }
            }
            return overrides;
        }

        public bool IsPostInstalled(LivePost post)
        {
            if (post == null) return false;
            return ActiveMods.Any(m =>
                (!string.IsNullOrEmpty(post.Id) && m.WtLiveId == post.Id) ||
                m.Name.Equals(post.Title, StringComparison.OrdinalIgnoreCase));
        }

        public void SyncConfigFlags(string affectedType)
        {
            if (!Data.Settings.AutoManageConfigBlk) return;
            if (string.IsNullOrEmpty(ActiveWtDir) || !Directory.Exists(ActiveWtDir)) return;
            ConfigBlkManager cfg = new ConfigBlkManager(ActiveWtDir);
            if (!cfg.Exists) return;

            HashSet<string> types = new HashSet<string>(ActiveMods.Select(m => m.Type));
            if (affectedType != null) types.Add(affectedType);

            bool hasSound = ActiveMods.Any(m => m.Enabled && m.Type == "sound");
            bool hasLoc = ActiveMods.Any(m => m.Enabled && m.Type == "localization");
            ModRecord activeHangar = ActiveMods.LastOrDefault(m => m.Enabled && m.Type == "hangar");

            if (types.Contains("sound") || hasSound) cfg.SetSoundEnabled(hasSound);
            if (types.Contains("localization") || hasLoc) cfg.SetLocalizationEnabled(hasLoc);

            if (types.Contains("hangar") || activeHangar != null)
            {
                if (activeHangar != null && activeHangar.Files != null)
                {
                    string hBlk = FindPrimaryHangarBlk(activeHangar, ActiveWtDir);
                    cfg.SetHangarBlk(hBlk ?? "");
                }
                else
                {
                    cfg.SetHangarBlk("");
                }
            }
        }
    }

    // =========================================================================
    // Universal Browser & Windows 10/11 Helper
    // =========================================================================
}
