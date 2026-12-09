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
    public class AppSettings
    {
        public string ThemePreset { get; set; }
        public string CardDensity { get; set; }
        public string Language { get; set; }
        public string CustomDownloadsDir { get; set; }
        public string PreferredBrowser { get; set; }
        public List<string> InstalledDownloadFiles { get; set; }
        public string ModSortOrder { get; set; }
        public bool SearchMatchFolders { get; set; }
        public bool PinActiveModsFirst { get; set; }
        public string UpdateUrl { get; set; }
        public bool WatchDownloads { get; set; }
        public bool AutoInstallDownloads { get; set; }
        public bool AutoApplyDownloadedUpdates { get; set; }
        public bool AutoCheckUpdates { get; set; }
        public bool AutoCheckModUpdates { get; set; }
        public bool AutoCheckModHealth { get; set; }
        public bool AutoScanOnStart { get; set; }
        public bool ConfirmBeforeDelete { get; set; }
        public bool AutoManageConfigBlk { get; set; }
        public bool ShowBrowseCard { get; set; }
        public bool ShowInspectorFiles { get; set; }

        public AppSettings()
        {
            ResetDefaults();
        }

        public void ResetDefaults()
        {
            ThemePreset = "afterburner";
            CardDensity = "standard";
            Language = "en";
            CustomDownloadsDir = "";
            PreferredBrowser = "Default";
            InstalledDownloadFiles = new List<string>();
            ModSortOrder = "az";
            SearchMatchFolders = true;
            PinActiveModsFirst = false;
            UpdateUrl = "https://github.com/Jay4DOT/ThunderDock---War-Thunder-Mod-Manager";
            WatchDownloads = true;
            AutoInstallDownloads = false;
            AutoApplyDownloadedUpdates = false;
            AutoCheckUpdates = true;
            AutoCheckModUpdates = true;
            AutoCheckModHealth = true;
            AutoScanOnStart = false;
            ConfirmBeforeDelete = true;
            AutoManageConfigBlk = true;
            ShowBrowseCard = true;
            ShowInspectorFiles = true;
        }
    }

    public class ModRecord
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public string DetectionReason { get; set; }
        public bool Enabled { get; set; }
        public string InstalledAt { get; set; }
        public string Thumbnail { get; set; }
        public string WtLiveId { get; set; }
        public string WtLiveUrl { get; set; }
        public string SourceDownloadUrl { get; set; }
        public string SourceFileHash { get; set; }
        public string SourceArchivePath { get; set; }
        public bool UpdateAvailable { get; set; }
        public string LatestDownloadUrl { get; set; }
        public string HealthStatus { get; set; }
        public string HealthIssue { get; set; }
        public List<string> HealthDetails { get; set; }
        public int LoadOrder { get; set; }
        public List<string> Files { get; set; }

        public ModRecord()
        {
            Id = "";
            Name = "";
            Type = "userskin";
            DetectionReason = "";
            Enabled = true;
            InstalledAt = "";
            Thumbnail = "";
            WtLiveId = "";
            WtLiveUrl = "";
            SourceDownloadUrl = "";
            SourceFileHash = "";
            SourceArchivePath = "";
            UpdateAvailable = false;
            LatestDownloadUrl = "";
            HealthStatus = "ok";
            HealthIssue = "";
            LoadOrder = 0;
            Files = new List<string>();
        }
    }

    public class ManifestData
    {
        public string ActiveServer { get; set; }
        public string WtDir { get; set; }
        public string DevWtDir { get; set; }
        public AppSettings Settings { get; set; }
        public List<ModRecord> Mods { get; set; }
        public List<ModRecord> DevMods { get; set; }

        public ManifestData()
        {
            ActiveServer = "live";
            WtDir = "";
            DevWtDir = "";
            Settings = new AppSettings();
            Mods = new List<ModRecord>();
            DevMods = new List<ModRecord>();
        }
    }

    public class LivePost
    {
        public string Id;
        public string Title;
        public string Author;
        public string Description;
        public int Likes;
        public int Downloads;
        public long SizeBytes;
        public string SizeText;
        public string PostUrl;
        public string DownloadUrl;
        public string ExternalUrl;
        public string CoverUrl;
        public List<string> Gallery;

        public LivePost()
        {
            Id = "";
            Title = "";
            Author = "";
            Description = "";
            SizeText = "";
            PostUrl = "";
            DownloadUrl = "";
            ExternalUrl = "";
            CoverUrl = "";
            Gallery = new List<string>();
        }
    }

    // =========================================================================
    // Safe config.blk Manager
    // =========================================================================
    public class ConfigBlkManager
    {
        private readonly string _configPath;
        private readonly string _backupPath;

        public ConfigBlkManager(string wtDir)
        {
            _configPath = Path.Combine(wtDir, "config.blk");
            _backupPath = Path.Combine(wtDir, "config.blk.thunderdock.bak");
        }

        public bool Exists { get { return File.Exists(_configPath); } }
        public bool BackupExists { get { return File.Exists(_backupPath); } }

        public void EnsureBackup()
        {
            if (Exists && !BackupExists) File.Copy(_configPath, _backupPath, false);
        }

        public bool RestoreBackup()
        {
            if (!BackupExists) return false;
            File.Copy(_backupPath, _configPath, true);
            _cachedText = null;
            return true;
        }

        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        private string _cachedText;

        private string ReadText()
        {
            if (_cachedText != null) return _cachedText;
            _cachedText = Exists ? File.ReadAllText(_configPath, Utf8NoBom) : "";
            return _cachedText;
        }

        public bool IsReadOnly
        {
            get
            {
                if (!Exists) return false;
                try { return (File.GetAttributes(_configPath) & FileAttributes.ReadOnly) != 0; }
                catch { return false; }
            }
        }

        private void WriteText(string content)
        {
            EnsureBackup();
            if (IsReadOnly)
            {
                try { File.SetAttributes(_configPath, File.GetAttributes(_configPath) & ~FileAttributes.ReadOnly); }
                catch { }
            }
            File.WriteAllText(_configPath, content, Utf8NoBom);
            _cachedText = content;
        }

        private int[] FindBlockSpan(string text, string blockName)
        {
            Match m = Regex.Match(text, @"(?m)^[ \t]*" + Regex.Escape(blockName) + @"\s*\{");
            if (!m.Success) return null;
            int openIdx = m.Index + m.Length - 1;
            int depth = 0;
            for (int i = openIdx; i < text.Length; i++)
            {
                if (text[i] == '{') depth++;
                else if (text[i] == '}')
                {
                    depth--;
                    if (depth == 0) return new int[] { m.Index, openIdx, i };
                }
            }
            return null;
        }

        public string GetBlockFlag(string blockName, string key)
        {
            string text = ReadText();
            int[] span = FindBlockSpan(text, blockName);
            if (span == null) return null;
            string body = text.Substring(span[1] + 1, span[2] - span[1] - 1);
            Match m = Regex.Match(body, @"(?m)^[ \t]*" + Regex.Escape(key) + @"\s*=\s*([^\r\n]+)");
            return m.Success ? m.Groups[1].Value.Trim() : null;
        }

        public void SetBlockFlag(string blockName, string key, string value)
        {
            if (!Exists) return;
            string text = ReadText();
            int[] span = FindBlockSpan(text, blockName);
            string line = "  " + key + "=" + value;

            if (span == null)
            {
                string sep = text.Length > 0 && !text.EndsWith("\n\n") ? "\r\n\r\n" : "";
                WriteText(text.TrimEnd() + sep + blockName + "{\r\n" + line + "\r\n}\r\n");
                return;
            }

            string body = text.Substring(span[1] + 1, span[2] - span[1] - 1);
            Regex keyRx = new Regex(@"(?m)^([ \t]*)" + Regex.Escape(key) + @"\s*=\s*[^\r\n]*");
            string newBody;
            if (keyRx.IsMatch(body))
                newBody = keyRx.Replace(body, "$1" + key + "=" + value, 1);
            else
                newBody = body.EndsWith("\n") ? body + line + "\r\n" : body + "\r\n" + line + "\r\n";

            WriteText(text.Substring(0, span[1] + 1) + newBody + text.Substring(span[2]));
        }

        public bool RemoveBlockFlag(string blockName, string key)
        {
            if (!Exists) return false;
            string text = ReadText();
            int[] span = FindBlockSpan(text, blockName);
            if (span == null) return false;
            string body = text.Substring(span[1] + 1, span[2] - span[1] - 1);
            Regex keyRx = new Regex(@"(?m)^[ \t]*" + Regex.Escape(key) + @"\s*=\s*[^\r\n]*\r?\n?");
            if (!keyRx.IsMatch(body)) return false;
            string newBody = keyRx.Replace(body, "");
            WriteText(text.Substring(0, span[1] + 1) + newBody + text.Substring(span[2]));
            return true;
        }

        private static int CountBraceDelta(string line)
        {
            int delta = 0;
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"') inQuotes = !inQuotes;
                else if (!inQuotes)
                {
                    if (c == '{') delta++;
                    else if (c == '}') delta--;
                }
            }
            return delta;
        }

        public string GetTopLevelFlag(string key)
        {
            if (!Exists) return null;
            string text = ReadText();
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            Regex rx = new Regex(@"^[ \t]*" + Regex.Escape(key) + @"\s*=\s*(.+)$");
            int depth = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (depth == 0)
                {
                    Match m = rx.Match(lines[i]);
                    if (m.Success) return m.Groups[1].Value.Trim().Trim('"');
                }
                depth += CountBraceDelta(lines[i]);
                if (depth < 0) depth = 0;
            }
            return null;
        }

        public void SetTopLevelFlag(string key, string rawValue)
        {
            if (!Exists) return;
            string text = ReadText();
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            Regex rx = new Regex(@"^[ \t]*" + Regex.Escape(key) + @"\s*=\s*.*$");
            string newLine = key + "=" + rawValue;
            List<string> outLines = new List<string>();
            int depth = 0;
            bool replaced = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string ln = lines[i];
                if (depth == 0 && rx.IsMatch(ln))
                {
                    if (!replaced)
                    {
                        outLines.Add(newLine);
                        replaced = true;
                    }
                    // skip any duplicate top-level occurrences
                }
                else
                {
                    outLines.Add(ln);
                }
                depth += CountBraceDelta(ln);
                if (depth < 0) depth = 0;
            }
            if (!replaced) outLines.Insert(0, newLine);
            WriteText(string.Join("\r\n", outLines.ToArray()));
        }

        public bool RemoveTopLevelFlag(string key)
        {
            if (!Exists) return false;
            string text = ReadText();
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            Regex rx = new Regex(@"^[ \t]*" + Regex.Escape(key) + @"\s*=\s*.*$");
            List<string> outLines = new List<string>();
            int depth = 0;
            bool removed = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string ln = lines[i];
                if (depth == 0 && rx.IsMatch(ln))
                {
                    removed = true;
                }
                else
                {
                    outLines.Add(ln);
                }
                depth += CountBraceDelta(ln);
                if (depth < 0) depth = 0;
            }
            if (!removed) return false;
            WriteText(string.Join("\r\n", outLines.ToArray()));
            return true;
        }

        public bool IsSoundEnabled { get { return GetBlockFlag("sound", "enable_mod:b") == "yes"; } }
        public bool IsLocalizationEnabled { get { return GetBlockFlag("debug", "testLocalization:b") == "yes"; } }
        public string ActiveHangarBlk { get { return GetTopLevelFlag("hangarBlk:t"); } }

        public void SetSoundEnabled(bool on)
        {
            if (on) SetBlockFlag("sound", "enable_mod:b", "yes");
            else RemoveBlockFlag("sound", "enable_mod:b");
        }

        public bool ToggleSoundEnabled()
        {
            if (IsSoundEnabled)
            {
                RemoveBlockFlag("sound", "enable_mod:b");
                return false;
            }
            SetBlockFlag("sound", "enable_mod:b", "yes");
            return true;
        }

        public void SetLocalizationEnabled(bool on) { SetBlockFlag("debug", "testLocalization:b", on ? "yes" : "no"); }

        public bool ToggleLocalizationEnabled()
        {
            bool next = !IsLocalizationEnabled;
            SetLocalizationEnabled(next);
            return next;
        }

        public void SetHangarBlk(string blkRelPath)
        {
            if (string.IsNullOrWhiteSpace(blkRelPath)) RemoveTopLevelFlag("hangarBlk:t");
            else SetTopLevelFlag("hangarBlk:t", "\"" + blkRelPath.Replace('\\', '/').TrimStart('/') + "\"");
        }
    }

    // =========================================================================
    // Sound & Localization Mod Fingerprinter (OPEX, RCSM, IASM, Realistic Lang, etc.)
    // =========================================================================
    internal static class ModFingerprinter
    {
        public class FingerprintResult
        {
            public string DisplayName;
            public string Summary;
        }

        private static string ExtractAsciiSample(string filePath)
        {
            try
            {
                FileInfo fi = new FileInfo(filePath);
                if (!fi.Exists || fi.Length == 0) return "";
                const int headMax = 196608; // 192 KB
                const int tailMax = 98304;  // 96 KB
                StringBuilder sb = new StringBuilder();
                using (FileStream fs = File.OpenRead(filePath))
                {
                    int hLen = (int)Math.Min(headMax, fi.Length);
                    byte[] buf = new byte[hLen];
                    int r = fs.Read(buf, 0, hLen);
                    AppendPrintableAscii(sb, buf, r);

                    if (fi.Length > headMax + 4096)
                    {
                        int tLen = (int)Math.Min(tailMax, fi.Length - headMax);
                        fs.Seek(fi.Length - tLen, SeekOrigin.Begin);
                        byte[] tbuf = new byte[tLen];
                        int tr = fs.Read(tbuf, 0, tLen);
                        sb.Append(' ');
                        AppendPrintableAscii(sb, tbuf, tr);
                    }
                }
                return sb.ToString().ToLowerInvariant();
            }
            catch { return ""; }
        }

        private static void AppendPrintableAscii(StringBuilder sb, byte[] buf, int count)
        {
            int run = 0;
            for (int i = 0; i < count; i++)
            {
                byte b = buf[i];
                if (b >= 32 && b <= 126)
                {
                    sb.Append((char)b);
                    run++;
                }
                else
                {
                    if (run > 0) { sb.Append(' '); run = 0; }
                }
            }
        }

        public static FingerprintResult IdentifySoundFiles(IEnumerable<string> absFiles, string hintName)
        {
            List<string> files = (absFiles ?? new string[0]).Where(f => !string.IsNullOrEmpty(f)).ToList();
            List<string> bankNames = files
                .Where(f => f.EndsWith(".bank", StringComparison.OrdinalIgnoreCase))
                .Select(f => Path.GetFileName(f).ToLowerInvariant())
                .ToList();

            StringBuilder corpus = new StringBuilder();
            if (!string.IsNullOrEmpty(hintName)) corpus.Append(hintName.ToLowerInvariant()).Append(' ');
            foreach (string fn in files) corpus.Append(Path.GetFileName(fn).ToLowerInvariant()).Append(' ');

            foreach (string txt in files.Where(f => f.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".md", StringComparison.OrdinalIgnoreCase)).Take(3))
            {
                try
                {
                    string t = File.ReadAllText(txt);
                    if (t.Length > 8192) t = t.Substring(0, 8192);
                    corpus.Append(t.ToLowerInvariant()).Append(' ');
                }
                catch { }
            }

            List<string> prioritizedBanks = files
                .Where(f => f.EndsWith(".bank", StringComparison.OrdinalIgnoreCase) && File.Exists(f))
                .OrderByDescending(f =>
                {
                    string n = Path.GetFileName(f).ToLowerInvariant();
                    if (n.Contains("masterbank") || n.Contains("strings")) return 3;
                    if (n.Contains("aircraft_gui") || n.Contains("crew") || n.Contains("weapons") || n.Contains("engines") || n.Contains("guns")) return 2;
                    return 1;
                })
                .Take(16)
                .ToList();

            foreach (string bf in prioritizedBanks)
                corpus.Append(ExtractAsciiSample(bf)).Append(' ');

            string text = corpus.ToString();

            List<string> detected = new List<string>();
            if (text.Contains("opex") || text.Contains("iwsm") || text.Contains("operation_exterieur") || text.Contains("operation exterieur"))
                detected.Add("OPEX Sound Mod");
            if (Regex.IsMatch(text, @"\brcsm\b") || text.Contains("firexsoldier") || text.Contains("realistic combat sound"))
                detected.Add("RCSM (Realistic Combat Sound Mod)");
            if (Regex.IsMatch(text, @"\biasm\b") || text.Contains("vikohusky") || text.Contains("immersive air sound"))
                detected.Add("IASM (Immersive Air Sound Mod)");
            if (text.Contains("epic_thunder") || text.Contains("epicthunder") || text.Contains("epic thunder"))
                detected.Add("Epic Thunder Sound Mod");
            if (text.Contains("fury_thunder") || text.Contains("furythunder") || text.Contains("fury thunder"))
                detected.Add("Fury Thunder Sound Mod");
            if (Regex.IsMatch(text, @"\bkagsm\b"))
                detected.Add("KAGSM Sound Mod");
            if (text.Contains("ace_combat") || text.Contains("ace combat"))
                detected.Add("Ace Combat Sound Mod");
            if (text.Contains("project_wingman") || text.Contains("project wingman"))
                detected.Add("Project Wingman Sound Mod");
            if (text.Contains("girls_und_panzer") || text.Contains("gup_crew"))
                detected.Add("Girls und Panzer Voice Pack");
            if (text.Contains("blue_archive") || text.Contains("bluearchive"))
                detected.Add("Blue Archive Voice Pack");

            List<string> subsystems = new List<string>();
            if (bankNames.Any(n => n.Contains("tanks_") || n.Contains("ground"))) subsystems.Add("Ground");
            if (bankNames.Any(n => n.Contains("aircraft_"))) subsystems.Add("Air");
            if (bankNames.Any(n => n.Contains("naval_") || n.Contains("ships_"))) subsystems.Add("Naval");
            if (bankNames.Any(n => n.Contains("crew_dialogs"))) subsystems.Add("Crew Voices");
            if (bankNames.Any(n => n.Contains("aircraft_gui") || n.Contains("rwr"))) subsystems.Add("RWR/Alerts");
            if (bankNames.Any(n => n.Contains("masterbank"))) subsystems.Add("Masterbank");

            List<string> crewNations = new List<string>();
            foreach (string bn in bankNames.Where(n => n.Contains("crew_dialogs")))
            {
                Match nm = Regex.Match(bn, @"_([a-z]{2})\.bank$");
                if (nm.Success)
                {
                    string code = nm.Groups[1].Value.ToUpperInvariant();
                    if (!crewNations.Contains(code)) crewNations.Add(code);
                }
            }

            string subStr = subsystems.Count > 0 ? string.Join(", ", subsystems.ToArray()) : (bankNames.Count + " .bank files");
            if (crewNations.Count > 0) subStr += " [" + string.Join("/", crewNations.ToArray()) + "]";

            if (detected.Count > 0)
            {
                return new FingerprintResult
                {
                    DisplayName = string.Join(" + ", detected.ToArray()),
                    Summary = "Detected: " + string.Join(" + ", detected.ToArray()) + " • " + subStr + " (" + bankNames.Count + " .bank)"
                };
            }

            if (bankNames.Count > 0 && bankNames.All(n => n.Contains("crew_dialogs")))
            {
                string nationTag = crewNations.Count > 0 ? " (" + string.Join(", ", crewNations.ToArray()) + ")" : "";
                return new FingerprintResult
                {
                    DisplayName = "Crew Voice Sound Mod" + nationTag,
                    Summary = "Crew Voice Pack • " + subStr
                };
            }
            if (bankNames.Count > 0 && bankNames.All(n => n.Contains("aircraft_gui") || n.Contains("aircraft_common")))
            {
                return new FingerprintResult
                {
                    DisplayName = "RWR / Cockpit Alerts Sound Mod",
                    Summary = "RWR & Cockpit Audio • " + bankNames.Count + " .bank"
                };
            }
            if (bankNames.Count >= 18 && bankNames.Any(n => n.Contains(".assets.bank")))
            {
                return new FingerprintResult
                {
                    DisplayName = "OPEX Sound Mod",
                    Summary = "OPEX Sound Overhaul (" + bankNames.Count + " .bank) • " + subStr
                };
            }

            return new FingerprintResult
            {
                DisplayName = !string.IsNullOrWhiteSpace(hintName) ? hintName : ("Custom Sound Mod (" + bankNames.Count + " .bank)"),
                Summary = "FMOD Sound Mod (" + bankNames.Count + " .bank) • " + subStr
            };
        }

        public static FingerprintResult IdentifyLocalizationDir(string langDir, string hintName)
        {
            if (string.IsNullOrEmpty(langDir) || !Directory.Exists(langDir))
                return new FingerprintResult { DisplayName = "Localization Mod", Summary = "lang folder" };

            List<string> csvFiles = Directory.GetFiles(langDir, "*.csv", SearchOption.AllDirectories).ToList();
            List<string> txtFiles = Directory.GetFiles(langDir, "*.txt", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(langDir, "*.md", SearchOption.AllDirectories)).ToList();

            StringBuilder metaText = new StringBuilder();
            if (!string.IsNullOrEmpty(hintName)) metaText.Append(hintName.ToLowerInvariant()).Append(' ');
            foreach (string tf in txtFiles.Take(3))
            {
                try
                {
                    string t = File.ReadAllText(tf);
                    if (t.Length > 6000) t = t.Substring(0, 6000);
                    metaText.Append(t.ToLowerInvariant()).Append(' ');
                }
                catch { }
            }

            string menuCsv = csvFiles.FirstOrDefault(f => Path.GetFileName(f).Equals("menu.csv", StringComparison.OrdinalIgnoreCase));
            string unitsCsv = csvFiles.FirstOrDefault(f => Path.GetFileName(f).Equals("units.csv", StringComparison.OrdinalIgnoreCase));
            string weapCsv = csvFiles.FirstOrDefault(f => Path.GetFileName(f).Equals("units_weaponry.csv", StringComparison.OrdinalIgnoreCase));

            string customKillMsg = null;
            bool hasCustomKill = false;
            bool hasRealisticNames = false;
            bool hasTranslationMod = false;
            List<string> tags = new List<string>();

            if (menuCsv != null && File.Exists(menuCsv))
            {
                try
                {
                    int checkedLines = 0;
                    foreach (string line in File.ReadLines(menuCsv))
                    {
                        checkedLines++;
                        if (checkedLines > 25000) break;
                        if (line.StartsWith("\"exp_reasons/kill\"", StringComparison.OrdinalIgnoreCase) ||
                            line.StartsWith("\"HUD/TARGET_DESTROYED\"", StringComparison.OrdinalIgnoreCase) ||
                            line.StartsWith("\"hit/kill\"", StringComparison.OrdinalIgnoreCase))
                        {
                            string[] cols = line.Split(';');
                            if (cols.Length >= 2)
                            {
                                string val = cols[1].Trim().Trim('"');
                                if (!string.IsNullOrEmpty(val) &&
                                    !val.Equals("Target destroyed", StringComparison.OrdinalIgnoreCase) &&
                                    !val.Equals("Target Destroyed", StringComparison.OrdinalIgnoreCase) &&
                                    !val.Equals("Aircraft destroyed", StringComparison.OrdinalIgnoreCase))
                                {
                                    hasCustomKill = true;
                                    if (customKillMsg == null) customKillMsg = val;
                                }
                            }
                        }
                        if (checkedLines <= 20) metaText.Append(line.ToLowerInvariant()).Append(' ');
                    }
                }
                catch { }
            }

            if (unitsCsv != null && File.Exists(unitsCsv))
            {
                try
                {
                    int checkedLines = 0;
                    int historicalHits = 0;
                    foreach (string line in File.ReadLines(unitsCsv))
                    {
                        checkedLines++;
                        if (checkedLines > 4000) break;
                        string ll = line.ToLowerInvariant();
                        if (ll.Contains("panzerkampfwagen") || ll.Contains("kampfflugzeug") ||
                            ll.Contains("general dynamics") || ll.Contains("mcdonnell douglas") ||
                            ll.Contains("mikoyan-gurevich") || ll.Contains("sukhoi su-") ||
                            ll.Contains("lockheed martin") || ll.Contains("sd.kfz."))
                        {
                            historicalHits++;
                        }
                        if (checkedLines <= 10) metaText.Append(ll).Append(' ');
                    }
                    if (historicalHits >= 3) hasRealisticNames = true;
                }
                catch { }
            }

            string mtxt = metaText.ToString();
            if (mtxt.Contains("realistic") || mtxt.Contains("historical") || mtxt.Contains("real name") || mtxt.Contains("nato"))
                hasRealisticNames = true;
            if (mtxt.Contains("translat") || mtxt.Contains("ukrainian") || mtxt.Contains("polish") || mtxt.Contains("czech") || mtxt.Contains("turkish") || mtxt.Contains("korean") || mtxt.Contains("vietnamese") || mtxt.Contains("lang pack"))
                hasTranslationMod = true;

            if (hasRealisticNames) tags.Add("Realistic / Historical Localization");
            if (hasTranslationMod) tags.Add("Translation Localization Pack");
            if (hasCustomKill) tags.Add("Custom Kill Messages");

            if (tags.Count == 0)
            {
                if (unitsCsv != null && weapCsv != null) tags.Add("Full Localization Mod");
                else if (menuCsv != null) tags.Add("UI / Menu Localization Mod");
                else tags.Add("Custom Localization Mod");
            }

            string title = string.Join(" + ", tags.ToArray());
            string detail = title + " (" + csvFiles.Count + " .csv)";
            if (!string.IsNullOrEmpty(customKillMsg))
            {
                string shortKill = customKillMsg.Length > 28 ? customKillMsg.Substring(0, 28) + "..." : customKillMsg;
                detail += " • Kill msg: \"" + shortKill + "\"";
            }

            return new FingerprintResult { DisplayName = title, Summary = detail };
        }
    }

    // =========================================================================
    // Core Mod Engine
    // =========================================================================
}
