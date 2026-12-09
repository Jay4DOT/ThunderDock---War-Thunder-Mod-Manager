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
    public class SettingsDialog : Form
    {
        private readonly ModEngine _engine;
        private readonly Action _onChanged;
        private readonly Panel _contentHost;
        private readonly Dictionary<string, SmoothButton> _tabBtns = new Dictionary<string, SmoothButton>();
        private string _activeTab = "appearance";

        public SettingsDialog(ModEngine engine, Action onChanged, string initialTab = null)
        {
            _engine = engine;
            _onChanged = onChanged;

            Text = I18n.T("settings") + " - ThunderDock";
            Size = new Size(780, 580);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.BgWindow;
            ForeColor = Theme.TextPrimary;
            Font = new Font("Segoe UI", 9.5f);
            DoubleBuffered = true;

            HandleCreated += delegate
            {
                NativeWin.ApplyDarkTitleBar(this, Theme.BgSidebar);
                NativeWin.ApplyAppIcon(this);
            };

            TacticalTopStripe stripe = new TacticalTopStripe();

            Panel rail = new Panel { Dock = DockStyle.Left, Width = 196, BackColor = Theme.BgSidebar, Padding = new Padding(12, 16, 12, 14) };
            rail.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.BorderSubtle, 1)) e.Graphics.DrawLine(p, rail.Width - 1, 0, rail.Width - 1, rail.Height);
            };

            rail.Controls.Add(new Label { Text = I18n.T("settings"), Location = new Point(14, 16), AutoSize = true, Font = new Font("Segoe UI", 13f, FontStyle.Bold), ForeColor = Theme.TextPrimary });
            Label verPill = new Label { Text = "ThunderDock " + SelfUpdater.CurrentVersion, Location = new Point(14, 412), AutoSize = true, Font = new Font("Consolas", 8.5f, FontStyle.Bold), ForeColor = Theme.EmeraldSoft };
            rail.Controls.Add(verPill);

            string[][] tabs = new string[][]
            {
                new string[] { "appearance", I18n.T("appearance") },
                new string[] { "language",   I18n.T("language") },
                new string[] { "automation", I18n.T("automation") },
                new string[] { "gamedata",   I18n.T("game_data") },
                new string[] { "updates",    "Updates" }
            };
            int ty = 58;
            foreach (string[] t in tabs)
            {
                string key = t[0];
                SmoothButton tb = new SmoothButton(t[1], Color.Transparent, Theme.BgSurface, Color.Transparent)
                {
                    Location = new Point(12, ty),
                    Size = new Size(172, 36),
                    LeftAlign = true,
                    Radius = 8
                };
                tb.Click += delegate { _activeTab = key; RenderTab(); };
                _tabBtns[key] = tb;
                rail.Controls.Add(tb);
                ty += 42;
            }

            Panel footer = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = Theme.BgSidebar, Padding = new Padding(16, 10, 16, 10) };
            footer.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.BorderSubtle, 1)) e.Graphics.DrawLine(p, 0, 0, footer.Width, 0);
            };

            SmoothButton btnReset = new SmoothButton(I18n.T("reset_defaults"), Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Dock = DockStyle.Left, Width = 136 };
            btnReset.Click += delegate
            {
                _engine.Data.Settings.ResetDefaults();
                ApplyAndSave();
                RenderTab();
            };

            SmoothButton btnDone = new SmoothButton(I18n.T("save_close"), Theme.Accent, Theme.AccentHover, Theme.AccentSoft) { Dock = DockStyle.Right, Width = 136 };
            btnDone.Click += delegate { ApplyAndSave(); Close(); };

            footer.Controls.Add(btnReset);
            footer.Controls.Add(btnDone);

            _contentHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgWindow, Padding = new Padding(22, 18, 22, 16), AutoScroll = true };

            Controls.Add(_contentHost);
            Controls.Add(rail);
            Controls.Add(footer);
            Controls.Add(stripe);

            if (!string.IsNullOrEmpty(initialTab) && _tabBtns.ContainsKey(initialTab))
                _activeTab = initialTab;
            RenderTab();
        }

        private void ApplyAndSave()
        {
            Theme.ApplySettings(_engine.Data.Settings);
            _engine.Save();
            BackColor = Theme.BgWindow;
            _contentHost.BackColor = Theme.BgWindow;
            NativeWin.ApplyDarkTitleBar(this, Theme.BgSidebar);
            if (_onChanged != null) _onChanged();
        }

        private void RenderTab()
        {
            foreach (KeyValuePair<string, SmoothButton> kv in _tabBtns)
            {
                bool active = kv.Key == _activeTab;
                kv.Value.ShowActiveBar = active;
                kv.Value.NormalBg = active ? Theme.BgSelected : Color.Transparent;
                kv.Value.ForeColor = active ? Theme.TextPrimary : Theme.TextMuted;
                kv.Value.Invalidate();
            }

            _contentHost.SuspendLayout();
            Theme.DisposeChildren(_contentHost);

            AppSettings s = _engine.Data.Settings;
            if (_activeTab == "appearance") BuildAppearanceTab(s);
            else if (_activeTab == "language") BuildLanguageTab(s);
            else if (_activeTab == "automation") BuildAutomationTab(s);
            else if (_activeTab == "gamedata") BuildGameDataTab(s);
            else BuildUpdatesTab(s);

            _contentHost.ResumeLayout();
        }

        private static Label MakeSectionTitle(string text, int y)
        {
            return new Label { Text = text, Location = new Point(4, y), AutoSize = true, Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = Theme.TextPrimary };
        }

        private static Label MakeSubLabel(string text, int y)
        {
            return new Label { Text = text, Location = new Point(4, y), AutoSize = true, Font = new Font("Segoe UI", 8.5f), ForeColor = Theme.TextMuted };
        }

        private RoundedBox MakeToggleRow(string title, string desc, bool initial, int y, Action<bool> onToggle)
        {
            RoundedBox row = new RoundedBox { Location = new Point(4, y), Size = new Size(512, 56), FillColor = Theme.BgSurface, BorderColor = Theme.BorderSubtle, Radius = 10 };
            Label l1 = new Label { Text = title, Location = new Point(14, 9), Size = new Size(416, 20), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = Theme.TextPrimary, BackColor = Theme.BgSurface };
            Label l2 = new Label { Text = desc, Location = new Point(14, 30), Size = new Size(416, 18), Font = new Font("Segoe UI", 8f), ForeColor = Theme.TextMuted, BackColor = Theme.BgSurface };
            PillSwitch sw = new PillSwitch(initial) { Location = new Point(452, 17) };
            sw.Click += delegate
            {
                sw.Checked = !sw.Checked;
                onToggle(sw.Checked);
                ApplyAndSave();
            };
            row.Controls.Add(l1);
            row.Controls.Add(l2);
            row.Controls.Add(sw);
            return row;
        }

        private void BuildAppearanceTab(AppSettings s)
        {
            _contentHost.Controls.Add(MakeSectionTitle("Tactical Color Themes", 4));
            _contentHost.Controls.Add(MakeSubLabel("Curated War Thunder cockpit palettes (updates entire UI live).", 28));

            object[][] themes = new object[][]
            {
                new object[] { "afterburner", "Afterburner Crimson", "Gunmetal & Red",     Color.FromArgb(230, 57, 70),  Color.FromArgb(24, 28, 38) },
                new object[] { "nightvision", "Night Vision",        "Ops Black & Green",  Color.FromArgb(16, 185, 129), Color.FromArgb(14, 24, 20) },
                new object[] { "hudcyan",     "F-16 HUD Cyan",       "Cockpit & Cyan",     Color.FromArgb(6, 182, 212),  Color.FromArgb(18, 28, 40) },
                new object[] { "desert",      "Desert Storm",        "Charcoal & Gold",    Color.FromArgb(245, 158, 11), Color.FromArgb(32, 28, 23) },
                new object[] { "stealth",     "Stealth Violet",      "Carbon & Plasma",    Color.FromArgb(139, 92, 246), Color.FromArgb(26, 22, 38) },
                new object[] { "cobalt",      "Cobalt Strike",       "Midnight & Blue",    Color.FromArgb(59, 130, 246), Color.FromArgb(21, 29, 47) }
            };

            int idx = 0;
            foreach (object[] th in themes)
            {
                string key = (string)th[0];
                string title = (string)th[1];
                string sub = (string)th[2];
                Color swatch = (Color)th[3];
                Color cardBg = (Color)th[4];
                bool sel = (s.ThemePreset ?? "afterburner") == key;

                int col = idx % 2;
                int row = idx / 2;
                idx++;

                RoundedBox card = new RoundedBox
                {
                    Location = new Point(4 + col * 260, 54 + row * 66),
                    Size = new Size(250, 58),
                    FillColor = cardBg,
                    BorderColor = sel ? swatch : Theme.BorderSubtle,
                    BorderThickness = sel ? 2 : 1,
                    Radius = 10,
                    Cursor = Cursors.Hand
                };
                RoundedBox dot = new RoundedBox { Location = new Point(12, 16), Size = new Size(24, 24), FillColor = swatch, BorderColor = Color.White, BorderThickness = sel ? 2 : 0, Radius = 12, Cursor = Cursors.Hand };
                Label l1 = new Label { Text = title, Location = new Point(46, 10), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = Theme.TextPrimary, BackColor = cardBg, Cursor = Cursors.Hand };
                Label l2 = new Label { Text = sub, Location = new Point(46, 31), AutoSize = true, Font = new Font("Segoe UI", 7.75f), ForeColor = Theme.TextMuted, BackColor = cardBg, Cursor = Cursors.Hand };

                EventHandler pick = delegate { s.ThemePreset = key; ApplyAndSave(); RenderTab(); };
                card.Click += pick; dot.Click += pick; l1.Click += pick; l2.Click += pick;
                card.Controls.Add(dot); card.Controls.Add(l1); card.Controls.Add(l2);
                _contentHost.Controls.Add(card);
            }

            _contentHost.Controls.Add(MakeSectionTitle("Mod Card Size", 262));
            string[][] densities = new string[][]
            {
                new string[] { "compact",  "Compact" },
                new string[] { "standard", "Standard" },
                new string[] { "large",    "Large" }
            };
            int dx = 4;
            foreach (string[] dn in densities)
            {
                string key = dn[0];
                bool sel = s.CardDensity == key;
                SmoothButton sb = new SmoothButton(dn[1], sel ? Theme.BgSelected : Theme.BgSurface, Theme.BgSurfaceHov, sel ? Theme.Accent : Theme.BorderSubtle)
                {
                    Location = new Point(dx, 290),
                    Size = new Size(165, 36),
                    Radius = 9
                };
                sb.Click += delegate { s.CardDensity = key; ApplyAndSave(); RenderTab(); };
                _contentHost.Controls.Add(sb);
                dx += 173;
            }

            _contentHost.Controls.Add(MakeToggleRow("Show '+ WT Live Store' Card", "Display the quick-launch WT Live card at the start of your grid.", s.ShowBrowseCard, 342, delegate(bool v) { s.ShowBrowseCard = v; }));
            _contentHost.Controls.Add(MakeToggleRow("Show Tracked Files in Inspector", "Display the installed file list inside the right inspector drawer.", s.ShowInspectorFiles, 408, delegate(bool v) { s.ShowInspectorFiles = v; }));

            _contentHost.Controls.Add(MakeSectionTitle("Mod Filtering, Search & Organizing", 482));
            RoundedBox sortBox = new RoundedBox { Location = new Point(4, 510), Size = new Size(512, 62), FillColor = Theme.BgSurface, BorderColor = Theme.BorderSubtle, Radius = 10 };
            Label sortTitle = new Label { Text = "Default Folder Sort Order", Location = new Point(14, 10), Size = new Size(290, 20), Font = new Font("Segoe UI", 9.25f, FontStyle.Bold), ForeColor = Theme.TextPrimary, BackColor = Theme.BgSurface };
            Label sortSub = new Label { Text = "Organizes mods across UserSkins, Sounds, Sights, Missions & Hangars.", Location = new Point(14, 32), Size = new Size(306, 20), Font = new Font("Segoe UI", 7.75f), ForeColor = Theme.TextMuted, BackColor = Theme.BgSurface };
            ComboBox cmbSort = new ComboBox { Location = new Point(326, 18), Width = 172, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Theme.BgInput, ForeColor = Theme.TextPrimary, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8.75f) };
            string[][] sortOpts = new string[][]
            {
                new string[] { "custom", "Load Order (Priority)" },
                new string[] { "az", "Name (A -> Z)" },
                new string[] { "za", "Name (Z -> A)" },
                new string[] { "newest", "Newest Installed" },
                new string[] { "oldest", "Oldest Installed" },
                new string[] { "active_first", "Active First (A -> Z)" },
                new string[] { "folder", "By Folder Path" },
                new string[] { "files_desc", "Most Files First" }
            };
            int sIdx = 0;
            for (int si = 0; si < sortOpts.Length; si++)
            {
                cmbSort.Items.Add(sortOpts[si][1]);
                if (string.Equals(sortOpts[si][0], s.ModSortOrder ?? "az", StringComparison.OrdinalIgnoreCase)) sIdx = si;
            }
            cmbSort.SelectedIndex = sIdx;
            cmbSort.SelectedIndexChanged += delegate
            {
                if (cmbSort.SelectedIndex >= 0 && cmbSort.SelectedIndex < sortOpts.Length)
                {
                    s.ModSortOrder = sortOpts[cmbSort.SelectedIndex][0];
                    ApplyAndSave();
                }
            };
            sortBox.Controls.Add(sortTitle); sortBox.Controls.Add(sortSub); sortBox.Controls.Add(cmbSort);
            _contentHost.Controls.Add(sortBox);

            _contentHost.Controls.Add(MakeToggleRow("Deep Folder & File Search", "Match folder names, vehicle IDs, .blk/.bank/.csv paths & mod tags when searching.", s.SearchMatchFolders, 580, delegate(bool v) { s.SearchMatchFolders = v; }));
            _contentHost.Controls.Add(MakeToggleRow("Pin Active Mods to Top", "Always keep enabled mods at the top of every mod folder.", s.PinActiveModsFirst, 646, delegate(bool v) { s.PinActiveModsFirst = v; }));
        }

        private void BuildLanguageTab(AppSettings s)
        {
            _contentHost.Controls.Add(MakeSectionTitle("Display Language", 4));
            _contentHost.Controls.Add(MakeSubLabel("Choose your preferred interface language (updates immediately).", 28));

            string[][] langs = new string[][]
            {
                new string[] { "en", "English",          "Default (US / Global)" },
                new string[] { "es", "Español",          "Spanish" },
                new string[] { "de", "Deutsch",          "German" },
                new string[] { "fr", "Français",         "French" },
                new string[] { "ru", "Русский",          "Russian" },
                new string[] { "zh", "中文 (简体)",       "Chinese Simplified" },
                new string[] { "ja", "日本語",            "Japanese" },
                new string[] { "pt", "Português",        "Portuguese" }
            };

            int idx = 0;
            foreach (string[] lg in langs)
            {
                string code = lg[0];
                bool sel = s.Language == code;
                int col = idx % 2;
                int row = idx / 2;
                idx++;

                RoundedBox card = new RoundedBox
                {
                    Location = new Point(4 + col * 260, 62 + row * 72),
                    Size = new Size(250, 62),
                    FillColor = sel ? Theme.BgSelected : Theme.BgSurface,
                    BorderColor = sel ? Theme.Accent : Theme.BorderSubtle,
                    BorderThickness = sel ? 2 : 1,
                    Radius = 10,
                    Cursor = Cursors.Hand
                };
                Label l1 = new Label { Text = lg[1], Location = new Point(14, 10), AutoSize = true, Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = Theme.TextPrimary, BackColor = card.FillColor, Cursor = Cursors.Hand };
                Label l2 = new Label { Text = lg[2], Location = new Point(14, 34), AutoSize = true, Font = new Font("Segoe UI", 8f), ForeColor = Theme.TextMuted, BackColor = card.FillColor, Cursor = Cursors.Hand };
                EventHandler pick = delegate { s.Language = code; ApplyAndSave(); RenderTab(); };
                card.Click += pick; l1.Click += pick; l2.Click += pick;
                card.Controls.Add(l1); card.Controls.Add(l2);
                _contentHost.Controls.Add(card);
            }
        }

        private void BuildAutomationTab(AppSettings s)
        {
            _contentHost.Controls.Add(MakeSectionTitle("Automation & Downloads", 4));
            _contentHost.Controls.Add(MakeSubLabel("Control how ThunderDock detects browser downloads and updates War Thunder.", 28));

            _contentHost.Controls.Add(MakeToggleRow("Watch Browser Downloads Folder", "Detect new mods from Chrome, Edge, Firefox, Opera, Opera GX, Brave & Vivaldi.", s.WatchDownloads, 62, delegate(bool v) { s.WatchDownloads = v; }));
            _contentHost.Controls.Add(MakeToggleRow("Auto-Install New Mod Downloads", "Automatically install new mod archives the moment your browser finishes downloading them.", s.AutoInstallDownloads, 128, delegate(bool v) { s.AutoInstallDownloads = v; }));
            _contentHost.Controls.Add(MakeToggleRow("Auto-Scan War Thunder on Startup", "Automatically import new UserSkins & UserSights when ThunderDock opens.", s.AutoScanOnStart, 194, delegate(bool v) { s.AutoScanOnStart = v; }));
            _contentHost.Controls.Add(MakeToggleRow("Confirm Before Removing Mods", "Ask for confirmation before permanently deleting a mod's files.", s.ConfirmBeforeDelete, 260, delegate(bool v) { s.ConfirmBeforeDelete = v; }));
            _contentHost.Controls.Add(MakeToggleRow("Auto-Manage config.blk Flags", "Automatically toggle sound (enable_mod) & localization flags safely.", s.AutoManageConfigBlk, 326, delegate(bool v) { s.AutoManageConfigBlk = v; }));

            RoundedBox brBox = new RoundedBox { Location = new Point(4, 396), Size = new Size(512, 74), FillColor = Theme.BgSurface, BorderColor = Theme.BorderSubtle, Radius = 10 };
            Label brTitle = new Label { Text = "Preferred Web Browser  (" + BrowserHelper.GetWindowsVersionLabel() + ")", Location = new Point(14, 10), Size = new Size(310, 20), Font = new Font("Segoe UI", 9.25f, FontStyle.Bold), ForeColor = Theme.TextPrimary, BackColor = Theme.BgSurface };
            Label brSub = new Label { Text = "Used when opening WT Live posts (works with all Windows 10 & 11 browsers).", Location = new Point(14, 34), Size = new Size(310, 28), Font = new Font("Segoe UI", 8f), ForeColor = Theme.TextMuted, BackColor = Theme.BgSurface };
            ComboBox cmbBrowser = new ComboBox { Location = new Point(332, 22), Width = 166, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Theme.BgInput, ForeColor = Theme.TextPrimary, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f) };
            List<string> availBrowsers = BrowserHelper.GetAvailableBrowsers();
            foreach (string bn in availBrowsers) cmbBrowser.Items.Add(bn == "Default" ? "Default System Browser" : bn);
            int bIdx = 0;
            for (int bi = 0; bi < availBrowsers.Count; bi++)
                if (string.Equals(availBrowsers[bi], s.PreferredBrowser, StringComparison.OrdinalIgnoreCase)) bIdx = bi;
            cmbBrowser.SelectedIndex = bIdx;
            cmbBrowser.SelectedIndexChanged += delegate
            {
                if (cmbBrowser.SelectedIndex >= 0 && cmbBrowser.SelectedIndex < availBrowsers.Count)
                {
                    s.PreferredBrowser = availBrowsers[cmbBrowser.SelectedIndex];
                    ApplyAndSave();
                }
            };
            brBox.Controls.Add(brTitle); brBox.Controls.Add(brSub); brBox.Controls.Add(cmbBrowser);
            _contentHost.Controls.Add(brBox);

            _contentHost.Controls.Add(MakeToggleRow("Auto-Check Downloaded Mods for Updates", "Automatically check installed WT Live mods for newer versions on startup.", s.AutoCheckModUpdates, 484, delegate(bool v) { s.AutoCheckModUpdates = v; }));
            _contentHost.Controls.Add(MakeToggleRow("Auto-Check for Bugged / Broken Mods", "Verify installed mod files for missing or corrupted files and offer 1-click Reinstall.", s.AutoCheckModHealth, 550, delegate(bool v) { s.AutoCheckModHealth = v; }));
        }

        private void BuildGameDataTab(AppSettings s)
        {
            _contentHost.Controls.Add(MakeSectionTitle("War Thunder LIVE Server Folder", 4));
            RoundedBox wtBox = new RoundedBox { Location = new Point(4, 32), Size = new Size(512, 82), FillColor = Theme.BgSurface, BorderColor = Theme.BorderSubtle, Radius = 10 };
            Label pathLbl = new Label { Text = string.IsNullOrEmpty(_engine.Data.WtDir) ? "Not connected yet" : _engine.Data.WtDir, Location = new Point(14, 10), Size = new Size(484, 22), Font = new Font("Consolas", 8.5f), ForeColor = Theme.TextPrimary, BackColor = Theme.BgSurface, AutoEllipsis = true };

            SmoothButton btnBrowse = new SmoothButton("Change Live Folder...", Theme.Accent, Theme.AccentHover, Theme.AccentSoft) { Location = new Point(14, 38), Size = new Size(156, 32) };
            btnBrowse.Click += delegate
            {
                string picked = ModernFolderPicker.PickFolder(this, "Select your War Thunder LIVE Server folder", _engine.Data.WtDir);
                if (!string.IsNullOrEmpty(picked)) { _engine.Data.WtDir = picked; ApplyAndSave(); RenderTab(); }
            };
            SmoothButton btnAuto = new SmoothButton("Auto-Detect Live", Theme.BgInput, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(178, 38), Size = new Size(146, 32) };
            btnAuto.Click += delegate
            {
                string found = ModEngine.GuessWarThunderDir();
                if (!string.IsNullOrEmpty(found)) { _engine.Data.WtDir = found; ApplyAndSave(); RenderTab(); }
                else MessageBox.Show(this, "Could not auto-detect War Thunder Live. Click Change Live Folder.", "ThunderDock");
            };
            wtBox.Controls.Add(pathLbl); wtBox.Controls.Add(btnBrowse); wtBox.Controls.Add(btnAuto);
            _contentHost.Controls.Add(wtBox);

            _contentHost.Controls.Add(MakeSectionTitle("War Thunder DEV Server Folder (Separate Profile)", 126));
            RoundedBox devBox = new RoundedBox { Location = new Point(4, 154), Size = new Size(512, 82), FillColor = Theme.BgSurface, BorderColor = Theme.BorderSubtle, Radius = 10 };
            Label devPathLbl = new Label { Text = string.IsNullOrEmpty(_engine.Data.DevWtDir) ? "Not configured (optional)" : _engine.Data.DevWtDir, Location = new Point(14, 10), Size = new Size(484, 22), Font = new Font("Consolas", 8.5f), ForeColor = Theme.AmberSoft, BackColor = Theme.BgSurface, AutoEllipsis = true };

            SmoothButton btnDevBrowse = new SmoothButton("Change Dev Folder...", Theme.BgInput, Theme.BgSurfaceHov, Theme.Amber) { Location = new Point(14, 38), Size = new Size(156, 32) };
            btnDevBrowse.Click += delegate
            {
                string startDev = !string.IsNullOrEmpty(_engine.Data.DevWtDir) && Directory.Exists(_engine.Data.DevWtDir)
                    ? _engine.Data.DevWtDir : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string picked = ModernFolderPicker.PickFolder(this, "Select your War Thunder DEV Server folder (WarThunderDev)", startDev);
                if (!string.IsNullOrEmpty(picked)) { _engine.Data.DevWtDir = picked; ApplyAndSave(); RenderTab(); }
            };
            SmoothButton btnDevAuto = new SmoothButton("Auto-Detect Dev", Theme.BgInput, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(178, 38), Size = new Size(146, 32) };
            btnDevAuto.Click += delegate
            {
                string found = ModEngine.GuessDevServerDir(_engine.Data.WtDir);
                if (!string.IsNullOrEmpty(found)) { _engine.Data.DevWtDir = found; ApplyAndSave(); RenderTab(); }
                else MessageBox.Show(this, "Could not auto-detect WarThunderDev. Click Change Dev Folder.", "ThunderDock");
            };
            devBox.Controls.Add(devPathLbl); devBox.Controls.Add(btnDevBrowse); devBox.Controls.Add(btnDevAuto);
            _contentHost.Controls.Add(devBox);

            _contentHost.Controls.Add(MakeSectionTitle("Watched Downloads Folder", 248));
            RoundedBox dlBox = new RoundedBox { Location = new Point(4, 276), Size = new Size(512, 78), FillColor = Theme.BgSurface, BorderColor = Theme.BorderSubtle, Radius = 10 };
            Label dlPathLbl = new Label { Text = _engine.ActiveDownloadsDir, Location = new Point(14, 10), Size = new Size(484, 20), Font = new Font("Consolas", 8.5f), ForeColor = Theme.TextPrimary, BackColor = Theme.BgSurface, AutoEllipsis = true };
            SmoothButton btnDlPick = new SmoothButton("Change Downloads Folder...", Theme.BgInput, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(14, 36), Size = new Size(210, 30) };
            btnDlPick.Click += delegate
            {
                string picked = ModernFolderPicker.PickFolder(this, "Select where your browser saves downloaded mods", _engine.ActiveDownloadsDir);
                if (!string.IsNullOrEmpty(picked)) { s.CustomDownloadsDir = picked; ApplyAndSave(); RenderTab(); }
            };
            dlBox.Controls.Add(dlPathLbl); dlBox.Controls.Add(btnDlPick);
            _contentHost.Controls.Add(dlBox);

            _contentHost.Controls.Add(MakeSectionTitle("Data & Backup Tools", 366));
            SmoothButton btnOpenData = new SmoothButton("Open ThunderDock Data Folder (.thunderdock)", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(4, 394), Size = new Size(340, 34), LeftAlign = true };
            btnOpenData.Click += delegate { try { Process.Start("explorer.exe", "\"" + ModEngine.AppDataDir + "\""); } catch { } };
            _contentHost.Controls.Add(btnOpenData);

            SmoothButton btnRestore = new SmoothButton("Restore Active Server config.blk Backup", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(4, 434), Size = new Size(340, 34), LeftAlign = true };
            btnRestore.Click += delegate
            {
                if (!string.IsNullOrEmpty(_engine.ActiveWtDir) && new ConfigBlkManager(_engine.ActiveWtDir).RestoreBackup())
                    MessageBox.Show(this, "Restored original config.blk backup for " + (_engine.IsDevServer ? "DEV Server" : "LIVE Server") + "!", "ThunderDock");
                else
                    MessageBox.Show(this, "No config.blk backup exists yet for this server.", "ThunderDock");
            };
            _contentHost.Controls.Add(btnRestore);
        }

        private void BuildUpdatesTab(AppSettings s)
        {
            if (string.IsNullOrWhiteSpace(s.UpdateUrl)) s.UpdateUrl = SelfUpdater.DefaultRepoUrl;

            _contentHost.Controls.Add(MakeSectionTitle("ThunderDock Updates (" + SelfUpdater.CurrentVersion + ")", 4));
            _contentHost.Controls.Add(MakeSubLabel("Check GitHub for new versions and download & install in 1 click without losing any mods.", 28));

            // Ask3lad-style 1-Click Update Hero Card
            RoundedBox heroBox = new RoundedBox { Location = new Point(4, 54), Size = new Size(512, 84), FillColor = Theme.BgSurface, BorderColor = Theme.Accent, Radius = 10 };
            Label hTitle = new Label { Text = "Check for Updates", Location = new Point(14, 12), AutoSize = true, Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = Theme.TextPrimary, BackColor = Theme.BgSurface };
            Label hStatus = new Label { Text = "Current version: " + SelfUpdater.CurrentVersion + "  •  Ready to check GitHub", Location = new Point(14, 36), Size = new Size(295, 36), Font = new Font("Segoe UI", 8.25f), ForeColor = Theme.TextMuted, BackColor = Theme.BgSurface };

            SelfUpdater.UpdateInfo foundOnline = null;
            SmoothButton btnHeroCheck = new SmoothButton("CHECK NOW", Theme.Accent, Theme.AccentHover, Theme.AccentSoft) { Location = new Point(320, 22), Size = new Size(176, 38) };
            btnHeroCheck.Click += delegate
            {
                if (foundOnline != null)
                {
                    btnHeroCheck.Enabled = false;
                    btnHeroCheck.Text = "VERIFYING...";
                    hStatus.Text = "Downloading & verifying SHA-256 for " + foundOnline.Version + "...";
                    SelfUpdater.UpdateInfo target = foundOnline;
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        try
                        {
                            SelfUpdater.ApplyVerifiedGitHubUpdate(target, null);
                            if (!IsDisposed) BeginInvoke((Action)delegate { Close(); Application.Exit(); });
                        }
                        catch (Exception ex)
                        {
                            if (!IsDisposed)
                            {
                                BeginInvoke((Action)delegate
                                {
                                    btnHeroCheck.Enabled = true;
                                    btnHeroCheck.Text = "DOWNLOAD " + target.Version;
                                    hStatus.Text = "Update failed: " + ex.Message;
                                    hStatus.ForeColor = Theme.DangerText;
                                });
                            }
                        }
                    });
                    return;
                }

                btnHeroCheck.Enabled = false;
                btnHeroCheck.Text = "CHECKING...";
                hStatus.Text = "Checking official GitHub Releases...";
                hStatus.ForeColor = Theme.TextMuted;
                string repoUrl = string.IsNullOrWhiteSpace(s.UpdateUrl) ? SelfUpdater.DefaultRepoUrl : s.UpdateUrl;

                ThreadPool.QueueUserWorkItem(delegate
                {
                    SelfUpdater.UpdateInfo upd = SelfUpdater.CheckOnlineUpdate(repoUrl);
                    if (!IsDisposed)
                    {
                        BeginInvoke((Action)delegate
                        {
                            btnHeroCheck.Enabled = true;
                            if (upd != null)
                            {
                                foundOnline = upd;
                                hStatus.Text = "New version " + upd.Version + " available! Click to download & update.";
                                hStatus.ForeColor = Theme.EmeraldSoft;
                                btnHeroCheck.Text = "DOWNLOAD " + upd.Version;
                                btnHeroCheck.NormalBg = Theme.Emerald;
                                btnHeroCheck.HoverBg = Theme.EmeraldHover;
                                btnHeroCheck.BorderCol = Theme.EmeraldSoft;
                                btnHeroCheck.Invalidate();
                            }
                            else
                            {
                                hStatus.Text = "✓ Up to date! You are running the latest version (" + SelfUpdater.CurrentVersion + ").";
                                hStatus.ForeColor = Theme.EmeraldSoft;
                                btnHeroCheck.Text = "CHECK NOW";
                            }
                        });
                    }
                });
            };
            heroBox.Controls.Add(hTitle); heroBox.Controls.Add(hStatus); heroBox.Controls.Add(btnHeroCheck);
            _contentHost.Controls.Add(heroBox);

            RoundedBox autoBox = new RoundedBox { Location = new Point(4, 148), Size = new Size(512, 92), FillColor = Theme.BgSurface, BorderColor = Theme.Emerald, Radius = 10 };
            Label secBadge = new Label
            {
                Text = "✓ Verified GitHub Releases Only  •  SHA-256 Checksum Enforced",
                Location = new Point(14, 12),
                Size = new Size(484, 22),
                ForeColor = Theme.EmeraldSoft,
                BackColor = Theme.BgSurface,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold)
            };
            Label secSub = new Label
            {
                Text = "Downloads-folder auto-execution is permanently disabled. Updates require SHA256SUMS.txt verification and your click.",
                Location = new Point(14, 34),
                Size = new Size(484, 18),
                ForeColor = Theme.TextMuted,
                BackColor = Theme.BgSurface,
                Font = new Font("Segoe UI", 7.75f)
            };
            CheckBox chkAutoOnline = new CheckBox
            {
                Text = "Check official GitHub Releases for newer versions on startup (notify only)",
                Checked = s.AutoCheckUpdates,
                Location = new Point(14, 58),
                Size = new Size(484, 24),
                ForeColor = Theme.TextPrimary,
                BackColor = Theme.BgSurface,
                Font = new Font("Segoe UI", 8.75f)
            };
            chkAutoOnline.CheckedChanged += delegate { s.AutoCheckUpdates = chkAutoOnline.Checked; ApplyAndSave(); };
            autoBox.Controls.Add(secBadge); autoBox.Controls.Add(secSub); autoBox.Controls.Add(chkAutoOnline);
            _contentHost.Controls.Add(autoBox);

            RoundedBox urlBox = new RoundedBox { Location = new Point(4, 250), Size = new Size(512, 134), FillColor = Theme.BgSurface, BorderColor = Theme.BorderSubtle, Radius = 10 };
            Label u1 = new Label { Text = "Official GitHub Releases Repository", Location = new Point(14, 10), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = Theme.TextPrimary, BackColor = Theme.BgSurface };
            Label u2 = new Label { Text = "Updates are fetched exclusively from GitHub Releases and verified against SHA256SUMS.txt.", Location = new Point(14, 30), Size = new Size(484, 18), Font = new Font("Segoe UI", 8.25f), ForeColor = Theme.TextMuted, BackColor = Theme.BgSurface };
            TextBox txtUrl = new TextBox { Location = new Point(14, 54), Size = new Size(484, 24), Text = s.UpdateUrl ?? SelfUpdater.DefaultRepoUrl, BackColor = Theme.BgInput, ForeColor = Theme.TextPrimary, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Consolas", 8.5f), ReadOnly = true };

            SmoothButton btnOpenRel = new SmoothButton("Open GitHub Releases Page", Theme.BgInput, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(14, 88), Size = new Size(220, 34) };
            btnOpenRel.Click += delegate
            {
                BrowserHelper.OpenUrl(SelfUpdater.DefaultRepoUrl + "/releases", s.PreferredBrowser);
            };
            urlBox.Controls.Add(u1); urlBox.Controls.Add(u2); urlBox.Controls.Add(txtUrl); urlBox.Controls.Add(btnOpenRel);
            _contentHost.Controls.Add(urlBox);

            Label locNote = new Label
            {
                Text = "Install folder: " + AppDomain.CurrentDomain.BaseDirectory + "\r\nData & Mods stored safely in: " + ModEngine.AppDataDir,
                Location = new Point(6, 504),
                Size = new Size(510, 40),
                Font = new Font("Consolas", 8f),
                ForeColor = Theme.TextDim
            };
            _contentHost.Controls.Add(locNote);
        }
    }

    // =========================================================================
    // In-App WT Live Browser Dialog (curl.exe Direct Downloads + Paste URL)
    // =========================================================================
    public class WTLiveDialog : Form
    {
        private readonly ModEngine _engine;
        private readonly Action<ModRecord> _onInstalled;
        private readonly ComboBox _cmbType;
        private readonly RoundedSearchBox _searchBox;
        private readonly SmoothButton _btnPop;
        private readonly SmoothButton _btnRec;
        private readonly SmoothButton _btnWk;
        private readonly SmoothButton _btnMo;
        private readonly SmoothFlowPanel _cardFlow;
        private readonly Panel _detailPanel;
        private readonly SmoothFlowPanel _galleryStrip;
        private readonly PictureBox _heroPic;
        private readonly Label _lblAuthor;
        private readonly Label _lblStats;
        private readonly Label _lblTitle;
        private readonly TextBox _txtDesc;
        private readonly ModernProgressBar _dlProgress;
        private readonly SmoothButton _btnInstall;
        private readonly Label _lblStatus;

        private string _sort = "popular";
        private string _period = "week";
        private int _page = 0;
        private int _feedToken = 0;
        private int _detailToken = 0;
        private static readonly Font FontLiveCardTitle = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        private static readonly Font FontLiveCardMeta = new Font("Segoe UI", 8.25f);
        private static readonly Font FontLiveCardBtn = new Font("Segoe UI", 8.5f, FontStyle.Bold);

        private LivePost _activePost;
        private SmoothButton _btnLoadMore;
        private Panel _activeThumbWrap;
        private readonly HashSet<string> _seenPostKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public WTLiveDialog(ModEngine engine, string initialType, Action<ModRecord> onInstalled)
        {
            _engine = engine;
            _onInstalled = onInstalled;

            Text = "WT Live Store - ThunderDock";
            Size = new Size(1210, 800);
            MinimumSize = new Size(960, 640);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.BgWindow;
            ForeColor = Theme.TextPrimary;
            Font = new Font("Segoe UI", 9.5f);
            DoubleBuffered = true;

            HandleCreated += delegate
            {
                NativeWin.ApplyDarkTitleBar(this, Theme.BgSidebar);
                NativeWin.ApplyAppIcon(this);
            };

            TacticalTopStripe stripe = new TacticalTopStripe();

            Panel topBar = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Theme.BgSidebar, Padding = new Padding(16, 14, 16, 12) };

            FlowLayoutPanel leftCtrl = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 540, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.Transparent };

            _cmbType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 128, Height = 34, BackColor = Theme.BgSurface, ForeColor = Theme.TextPrimary, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Margin = new Padding(0, 4, 10, 0) };
            _cmbType.Items.AddRange(new object[] { "Camouflages", "Sound Mods", "User Sights", "Missions", "Locations" });
            _cmbType.SelectedIndex = initialType == "sound" ? 1 : (initialType == "sight" ? 2 : (initialType == "mission" ? 3 : (initialType == "location" ? 4 : 0)));
            _cmbType.SelectedIndexChanged += delegate { LoadFeedAsync(true); };
            leftCtrl.Controls.Add(_cmbType);

            _searchBox = new RoundedSearchBox("Search WT Live (e.g. f16, leopard, mig29)...") { Width = 290, Height = 34, Margin = new Padding(0, 0, 8, 0) };
            _searchBox.Inner.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; LoadFeedAsync(true); } };
            leftCtrl.Controls.Add(_searchBox);

            SmoothButton btnSearch = new SmoothButton("Search", Theme.Accent, Theme.AccentHover, Theme.AccentSoft) { Size = new Size(80, 34), Margin = new Padding(0) };
            btnSearch.Click += delegate { LoadFeedAsync(true); };
            leftCtrl.Controls.Add(btnSearch);

            FlowLayoutPanel rightCtrl = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 540, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.Transparent };

            SmoothButton btnSite = new SmoothButton("Open Website", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Size = new Size(108, 34), Margin = new Padding(6, 0, 0, 0) };
            btnSite.Click += delegate { OpenFullSite(); };

            SmoothButton btnPasteUrl = new SmoothButton("Paste Link", Theme.BgSurface, Theme.BgSurfaceHov, Theme.Accent) { Size = new Size(92, 34), Margin = new Padding(6, 0, 0, 0) };
            btnPasteUrl.Click += delegate { InstallFromPastedUrl(); };

            _btnMo = new SmoothButton("Month", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Size = new Size(64, 34), Margin = new Padding(6, 0, 0, 0) };
            _btnMo.Click += delegate { _period = "month"; UpdateSortPills(); LoadFeedAsync(true); };

            _btnWk = new SmoothButton("Week", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Size = new Size(58, 34), Margin = new Padding(6, 0, 0, 0) };
            _btnWk.Click += delegate { _period = "week"; UpdateSortPills(); LoadFeedAsync(true); };

            _btnRec = new SmoothButton("Recent", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Size = new Size(66, 34), Margin = new Padding(6, 0, 0, 0) };
            _btnRec.Click += delegate { _sort = "recent"; UpdateSortPills(); LoadFeedAsync(true); };

            _btnPop = new SmoothButton("Popular", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Size = new Size(70, 34), Margin = new Padding(0) };
            _btnPop.Click += delegate { _sort = "popular"; UpdateSortPills(); LoadFeedAsync(true); };

            rightCtrl.Controls.Add(btnSite);
            rightCtrl.Controls.Add(btnPasteUrl);
            rightCtrl.Controls.Add(_btnMo);
            rightCtrl.Controls.Add(_btnWk);
            rightCtrl.Controls.Add(_btnRec);
            rightCtrl.Controls.Add(_btnPop);

            topBar.Controls.Add(rightCtrl);
            topBar.Controls.Add(leftCtrl);

            Panel tagBar = new Panel { Dock = DockStyle.Top, Height = 42, BackColor = Theme.BgSidebar, Padding = new Padding(16, 4, 16, 8) };
            tagBar.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.BorderSubtle, 1)) e.Graphics.DrawLine(p, 0, tagBar.Height - 1, tagBar.Width, tagBar.Height - 1);
            };
            FlowLayoutPanel tagFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Theme.BgSidebar };
            tagFlow.Controls.Add(new Label { Text = "Quick Tags:", AutoSize = true, ForeColor = Theme.TextDim, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold), Margin = new Padding(0, 6, 8, 0) });

            string[][] quickTags = new string[][]
            {
                new string[] { "Trending", "" }, new string[] { "F-16", "f16" }, new string[] { "F-14", "f14" },
                new string[] { "MiG-29", "mig29" }, new string[] { "Su-27", "su27" }, new string[] { "Leopard 2", "leopard2" },
                new string[] { "M1 Abrams", "abrams" }, new string[] { "T-80", "t80" }, new string[] { "AH-64", "ah64" },
                new string[] { "Historical", "historical" }, new string[] { "Anime", "anime" }
            };
            foreach (string[] qt in quickTags)
            {
                string tagVal = qt[1];
                SmoothButton chip = new SmoothButton(qt[0], Theme.BgInput, Theme.BgSurfaceHov, Theme.BorderSubtle)
                {
                    Size = new Size(Math.Max(58, qt[0].Length * 8 + 20), 26),
                    Radius = 13,
                    Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                    ForeColor = Theme.TextMuted,
                    Margin = new Padding(0, 1, 6, 0)
                };
                chip.Click += delegate { _searchBox.Inner.Text = tagVal; LoadFeedAsync(true); };
                tagFlow.Controls.Add(chip);
            }
            tagBar.Controls.Add(tagFlow);

            Panel botBar = new Panel { Dock = DockStyle.Bottom, Height = 32, BackColor = Theme.BgSidebar, Padding = new Padding(16, 0, 16, 0) };
            botBar.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.BorderSubtle, 1)) e.Graphics.DrawLine(p, 0, 0, botBar.Width, 0);
            };
            _lblStatus = new Label { Text = "Loading War Thunder Live...", Dock = DockStyle.Fill, ForeColor = Theme.TextMuted, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 8.5f), UseMnemonic = false };
            botBar.Controls.Add(_lblStatus);

            _cardFlow = new SmoothFlowPanel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.BgWindow, Padding = new Padding(18, 16, 12, 16) };

            _detailPanel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgWindow, Padding = new Padding(18), Visible = false };
            _galleryStrip = new SmoothFlowPanel { Dock = DockStyle.Left, Width = 118, AutoScroll = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Theme.BgWindow };

            RoundedBox rightInfo = new RoundedBox { Dock = DockStyle.Right, Width = 344, FillColor = Theme.BgSidebar, BorderColor = Theme.BorderSubtle, Radius = 12, Padding = new Padding(16) };
            _lblAuthor = new Label { Dock = DockStyle.Top, Height = 26, Font = new Font("Segoe UI", 12f, FontStyle.Bold), ForeColor = Theme.AccentSoft, BackColor = Theme.BgSidebar };
            _lblStats = new Label { Dock = DockStyle.Top, Height = 24, Font = new Font("Segoe UI", 8.5f), ForeColor = Theme.TextMuted, BackColor = Theme.BgSidebar };
            _lblTitle = new Label { Dock = DockStyle.Top, Height = 48, Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = Theme.TextPrimary, BackColor = Theme.BgSidebar };

            Panel btnStack = new Panel { Dock = DockStyle.Bottom, Height = 152, BackColor = Theme.BgSidebar };
            _dlProgress = new ModernProgressBar { Dock = DockStyle.Top, Height = 8, Visible = false };
            _btnInstall = new SmoothButton("Download & Install", Theme.Accent, Theme.AccentHover, Theme.AccentSoft) { Dock = DockStyle.Top, Height = 40 };
            _btnInstall.Click += delegate { if (_activePost != null) DownloadAndInstallAsync(_activePost); };

            SmoothButton btnOpenPost = new SmoothButton("Open Post on WT Live", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Dock = DockStyle.Top, Height = 36 };
            btnOpenPost.Click += delegate
            {
                if (_activePost != null)
                {
                    string safeUrl = WTLiveClient.NormalizePostUrlForBrowser(_activePost.PostUrl, _activePost.Id, "", _activePost.Title);
                    BrowserHelper.OpenUrl(safeUrl, _engine.Data.Settings.PreferredBrowser);
                }
            };

            SmoothButton btnBack = new SmoothButton("Back to Results", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Dock = DockStyle.Top, Height = 36 };
            btnBack.Click += delegate { _detailPanel.Visible = false; _cardFlow.Visible = true; };

            btnStack.Controls.Add(btnBack);
            btnStack.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Theme.BgSidebar });
            btnStack.Controls.Add(btnOpenPost);
            btnStack.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Theme.BgSidebar });
            btnStack.Controls.Add(_btnInstall);
            btnStack.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Theme.BgSidebar });
            btnStack.Controls.Add(_dlProgress);

            _txtDesc = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Theme.BgInput, ForeColor = Color.FromArgb(203, 213, 225), BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 9.25f) };

            rightInfo.Controls.Add(_txtDesc);
            rightInfo.Controls.Add(btnStack);
            rightInfo.Controls.Add(_lblTitle);
            rightInfo.Controls.Add(_lblStats);
            rightInfo.Controls.Add(_lblAuthor);

            Panel heroWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 14, 0), BackColor = Theme.BgWindow };
            _heroPic = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Theme.BgInput };
            heroWrap.Controls.Add(_heroPic);

            _detailPanel.Controls.Add(heroWrap);
            _detailPanel.Controls.Add(rightInfo);
            _detailPanel.Controls.Add(_galleryStrip);

            Controls.Add(_detailPanel);
            Controls.Add(_cardFlow);
            Controls.Add(tagBar);
            Controls.Add(topBar);
            Controls.Add(botBar);
            Controls.Add(stripe);

            UpdateSortPills();
            Shown += delegate { LoadFeedAsync(true); };
            FormClosed += delegate
            {
                Theme.DisposeChildren(_cardFlow);
                Theme.DisposeChildren(_galleryStrip);
                if (_heroPic.Image != null) { Image im = _heroPic.Image; _heroPic.Image = null; im.Dispose(); }
            };
        }

        private void InstallFromPastedUrl()
        {
            using (DarkPromptDialog dlg = new DarkPromptDialog("Install from WT Live Link", "Paste a WT Live post URL or direct download URL:", ""))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dlg.InputText)) return;
                string raw = dlg.InputText.Trim();
                LivePost p = new LivePost();
                Match idM = Regex.Match(raw, @"/post/(\d+)", RegexOptions.IgnoreCase);
                p.Id = idM.Success ? idM.Groups[1].Value : "";
                p.Title = p.Id.Length > 0 ? "WT Live Mod #" + p.Id : "Direct Download Mod";
                p.Author = "WT Live";
                if (raw.IndexOf("/dl/", StringComparison.OrdinalIgnoreCase) >= 0 || raw.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) || raw.EndsWith(".7z", StringComparison.OrdinalIgnoreCase) || raw.EndsWith(".rar", StringComparison.OrdinalIgnoreCase))
                {
                    p.DownloadUrl = raw;
                    p.PostUrl = "https://live.warthunder.com/";
                }
                else
                {
                    p.PostUrl = raw;
                }
                OpenDetail(p);
                DownloadAndInstallAsync(p);
            }
        }

        private void UpdateSortPills()
        {
            SetPillState(_btnPop, _sort == "popular");
            SetPillState(_btnRec, _sort == "recent");
            SetPillState(_btnWk, _period == "week");
            SetPillState(_btnMo, _period == "month");
        }

        private static void SetPillState(SmoothButton b, bool active)
        {
            b.NormalBg = active ? Theme.BgSelected : Theme.BgSurface;
            b.BorderCol = active ? Theme.Accent : Theme.BorderSubtle;
            b.ForeColor = active ? Theme.AccentSoft : Theme.TextMuted;
            b.Invalidate();
        }

        private string GetSelectedContentSlug()
        {
            string s = _cmbType.SelectedItem != null ? _cmbType.SelectedItem.ToString() : "Camouflages";
            if (s == "Sound Mods") return "sound";
            if (s == "User Sights") return "sight";
            if (s == "Missions") return "mission";
            if (s == "Locations") return "location";
            return "camouflage";
        }

        private void OpenFullSite()
        {
            string slug = GetSelectedContentSlug();
            string path = slug == "camouflage" ? "camouflages" : (slug == "sound" ? "sounds" : (slug == "sight" ? "sights" : (slug == "mission" ? "missions" : "locations")));
            string q = _searchBox.Inner.Text.Trim();
            string url = q.Length > 0
                ? "https://live.warthunder.com/feed/" + path + "/?q=" + Uri.EscapeDataString(q)
                : "https://live.warthunder.com/feed/" + path + "/";
            BrowserHelper.OpenUrl(url, _engine.Data.Settings.PreferredBrowser);
        }

        private void LoadFeedAsync(bool reset)
        {
            int token = Interlocked.Increment(ref _feedToken);
            if (reset)
            {
                _page = 0;
                _seenPostKeys.Clear();
                _detailPanel.Visible = false;
                _cardFlow.Visible = true;
                _cardFlow.SuspendLayout();
                Theme.DisposeChildren(_cardFlow);
                _cardFlow.ResumeLayout();
                _btnLoadMore = null;
            }
            else if (_btnLoadMore != null)
            {
                _btnLoadMore.Enabled = false;
                _btnLoadMore.Text = "Loading more...";
            }

            string slug = GetSelectedContentSlug();
            string q = _searchBox.Inner.Text.Trim();
            int reqPage = _page;
            _lblStatus.Text = reset ? "Connecting to War Thunder Live (TLS 1.3)..." : "Loading page " + (reqPage + 1) + "...";

            ThreadPool.QueueUserWorkItem(delegate
            {
                string err;
                List<LivePost> posts = WTLiveClient.SearchFeed(slug, q, _sort, _period, reqPage, out err);
                if (IsDisposed || token != _feedToken) return;

                try
                {
                    BeginInvoke((Action)delegate
                    {
                        if (IsDisposed || token != _feedToken) return;
                        _cardFlow.SuspendLayout();

                        if (_btnLoadMore != null && _cardFlow.Controls.Contains(_btnLoadMore))
                        {
                            _cardFlow.Controls.Remove(_btnLoadMore);
                            _btnLoadMore.Dispose();
                            _btnLoadMore = null;
                        }

                        if (posts.Count == 0 && reset)
                        {
                            string msg = string.IsNullOrEmpty(err)
                                ? "No mods found for that search.\r\nTry one of the Quick Tags above, click 'Paste Link', or click 'Open Website'."
                                : "Could not reach War Thunder Live (" + err + ").\r\nClick 'Open Website' to browse in your browser — ThunderDock auto-detects any zip you download!";
                            Label empty = new Label { Text = msg, ForeColor = Theme.TextMuted, AutoSize = true, Padding = new Padding(12), Font = new Font("Segoe UI", 10.5f) };
                            _cardFlow.Controls.Add(empty);
                            _lblStatus.Text = "No results — click 'Open Website' or 'Paste Link'.";
                            _cardFlow.ResumeLayout();
                            return;
                        }

                        int addedNow = 0;
                        foreach (LivePost p in posts)
                        {
                            string key = !string.IsNullOrEmpty(p.Id)
                                ? "id:" + p.Id
                                : (!string.IsNullOrEmpty(p.CoverUrl) ? "img:" + p.CoverUrl : "txt:" + p.Author + "|" + p.Title);
                            if (!_seenPostKeys.Add(key)) continue;
                            _cardFlow.Controls.Add(CreateLiveCard(p, token));
                            addedNow++;
                        }

                        if (addedNow >= 6)
                        {
                            _btnLoadMore = new SmoothButton("Load More Results", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Size = new Size(220, 40), Margin = new Padding(8, 12, 8, 24) };
                            _btnLoadMore.Click += delegate { _page++; LoadFeedAsync(false); };
                            _cardFlow.Controls.Add(_btnLoadMore);
                        }

                        _cardFlow.ResumeLayout();
                        int totalShown = _cardFlow.Controls.Count - (_btnLoadMore != null ? 1 : 0);
                        _lblStatus.Text = "Loaded " + totalShown + " unique mods from War Thunder Live. Click any card for gallery & 1-click install.";
                    });
                }
                catch { }
            });
        }

        private RoundedBox CreateLiveCard(LivePost post, int token)
        {
            bool installed = _engine.IsPostInstalled(post);
            const int cardW = 346;
            const int cardH = 426;
            const int picW = 342;
            const int picH = 336;

            RoundedBox card = new RoundedBox { Size = new Size(cardW, cardH), Margin = new Padding(0, 0, 14, 14), FillColor = Theme.BgSurface, BorderColor = installed ? Theme.Emerald : Theme.BorderSubtle, Radius = 12, Cursor = Cursors.Hand };
            CoverImageBox pic = new CoverImageBox
            {
                Location = new Point(2, 2),
                Size = new Size(picW, picH),
                TopRadius = 11,
                FitFullImage = true,
                PlaceholderText = "WT LIVE",
                TopLeftBadge = installed ? "✓ Installed" : "",
                TopLeftBg = Theme.Emerald,
                TopLeftFg = Color.White,
                TopRightBadge = post.Gallery.Count > 1 ? ("◫ " + post.Gallery.Count) : ""
            };
            Label title = new Label { Text = post.Title, Location = new Point(12, picH + 10), Size = new Size(cardW - 24, 22), Font = FontLiveCardTitle, ForeColor = Theme.TextPrimary, BackColor = Theme.BgSurface, AutoEllipsis = true, UseMnemonic = false, Cursor = Cursors.Hand };
            string metaText = post.Author + (post.SizeText.Length > 0 ? "  •  " + post.SizeText : "") + "  •  ♥ " + post.Likes;
            Label meta = new Label { Text = metaText, Location = new Point(12, picH + 40), Size = new Size(220, 22), Font = FontLiveCardMeta, ForeColor = Theme.TextMuted, BackColor = Theme.BgSurface, AutoEllipsis = true, UseMnemonic = false, Cursor = Cursors.Hand };

            SmoothButton dlBtn = new SmoothButton(installed ? "Reinstall" : "Install", installed ? Theme.BgSurfaceHov : Theme.Accent, Theme.AccentHover, installed ? Theme.Emerald : Theme.AccentSoft)
            {
                Location = new Point(cardW - 106, picH + 36),
                Size = new Size(94, 34),
                Font = FontLiveCardBtn
            };
            dlBtn.Click += delegate { OpenDetail(post); DownloadAndInstallAsync(post); };

            Action<bool> setHover = delegate(bool on)
            {
                Color bg = on ? Theme.BgSurfaceHov : Theme.BgSurface;
                card.FillColor = bg;
                card.BorderColor = on ? Theme.BorderHover : (installed ? Theme.Emerald : Theme.BorderSubtle);
                title.BackColor = bg;
                meta.BackColor = bg;
                card.Invalidate();
            };

            EventHandler enterH = delegate { setHover(true); };
            EventHandler leaveH = delegate
            {
                if (!card.ClientRectangle.Contains(card.PointToClient(Cursor.Position))) setHover(false);
            };

            EventHandler openClick = delegate { OpenDetail(post); };
            foreach (Control c in new Control[] { card, pic, title, meta })
            {
                c.MouseEnter += enterH;
                c.MouseLeave += leaveH;
                c.Click += openClick;
            }
            dlBtn.MouseLeave += leaveH;

            card.Controls.Add(pic);
            card.Controls.Add(title);
            card.Controls.Add(meta);
            card.Controls.Add(dlBtn);

            if (post.CoverUrl.Length > 0)
            {
                string coverUrl = post.CoverUrl;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    if (IsDisposed || pic.IsDisposed || token != _feedToken) return;
                    Image raw = WTLiveClient.LoadImageFromPathOrUrl(coverUrl);
                    if (raw == null) return;
                    if (IsDisposed || pic.IsDisposed || token != _feedToken) { raw.Dispose(); return; }
                    Bitmap scaled = Theme.ResizeContainFull(raw, picW, picH);
                    raw.Dispose();
                    if (scaled == null) return;
                    if (IsDisposed || pic.IsDisposed || token != _feedToken) { scaled.Dispose(); return; }
                    try
                    {
                        BeginInvoke((Action)delegate
                        {
                            if (IsDisposed || pic.IsDisposed || token != _feedToken) { scaled.Dispose(); return; }
                            pic.SetImage(scaled);
                        });
                    }
                    catch { scaled.Dispose(); }
                });
            }
            return card;
        }

        private void OpenDetail(LivePost post)
        {
            int token = Interlocked.Increment(ref _detailToken);
            _activePost = post;
            _activeThumbWrap = null;
            _lblAuthor.Text = post.Author;
            _lblStats.Text = "Likes: " + post.Likes + "  •  Downloads: " + post.Downloads + (post.SizeText.Length > 0 ? "  •  " + post.SizeText : "");
            _lblTitle.Text = post.Title;
            _txtDesc.Text = post.Description.Length > 0 ? post.Description : "No description provided.";
            _btnInstall.Text = _engine.IsPostInstalled(post) ? "Reinstall Mod" : "Download & Install";
            _btnInstall.Enabled = true;
            _dlProgress.Visible = false;
            _dlProgress.Value = 0;

            if (_heroPic.Image != null)
            {
                Image old = _heroPic.Image;
                _heroPic.Image = null;
                old.Dispose();
            }
            Theme.DisposeChildren(_galleryStrip);

            if (post.CoverUrl.Length > 0)
            {
                string cover = post.CoverUrl;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    Image img = WTLiveClient.LoadImageFromPathOrUrl(cover);
                    if (img == null) return;
                    if (IsDisposed || token != _detailToken) { img.Dispose(); return; }
                    try
                    {
                        BeginInvoke((Action)delegate
                        {
                            if (IsDisposed || token != _detailToken) { img.Dispose(); return; }
                            if (_heroPic.Image != null) _heroPic.Image.Dispose();
                            _heroPic.Image = img;
                        });
                    }
                    catch { img.Dispose(); }
                });
            }

            int idx = 0;
            foreach (string url in post.Gallery.Take(10))
            {
                string imgUrl = url;
                bool isFirst = idx == 0;
                idx++;

                Panel wrap = new Panel { Size = new Size(98, 66), Margin = new Padding(0, 0, 0, 8), Padding = new Padding(2), BackColor = isFirst ? Theme.Accent : Theme.BorderSubtle, Cursor = Cursors.Hand };
                PictureBox thumb = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Theme.BgSidebar, Cursor = Cursors.Hand };
                if (isFirst) _activeThumbWrap = wrap;

                thumb.Click += delegate
                {
                    if (thumb.Image != null)
                    {
                        if (_activeThumbWrap != null && !_activeThumbWrap.IsDisposed) _activeThumbWrap.BackColor = Theme.BorderSubtle;
                        wrap.BackColor = Theme.Accent;
                        _activeThumbWrap = wrap;

                        Image clone = new Bitmap(thumb.Image);
                        if (_heroPic.Image != null) _heroPic.Image.Dispose();
                        _heroPic.Image = clone;
                    }
                };
                wrap.Controls.Add(thumb);
                _galleryStrip.Controls.Add(wrap);

                ThreadPool.QueueUserWorkItem(delegate
                {
                    Image img = WTLiveClient.LoadImageFromPathOrUrl(imgUrl);
                    if (img == null) return;
                    if (IsDisposed || thumb.IsDisposed || token != _detailToken) { img.Dispose(); return; }
                    try
                    {
                        BeginInvoke((Action)delegate
                        {
                            if (IsDisposed || thumb.IsDisposed || token != _detailToken) { img.Dispose(); return; }
                            thumb.Image = img;
                        });
                    }
                    catch { img.Dispose(); }
                });
            }

            _cardFlow.Visible = false;
            _detailPanel.Visible = true;
        }

        private void DownloadAndInstallAsync(LivePost post)
        {
            string liveCatHint = _cmbType.SelectedIndex == 4 ? "location"
                : (_cmbType.SelectedIndex == 3 ? "mission"
                : (_cmbType.SelectedIndex == 2 ? "sight"
                : (_cmbType.SelectedIndex == 1 ? "sound" : "skin")));
            string trackedType = liveCatHint == "location" ? "hangar"
                : (liveCatHint == "mission" ? "usermission"
                : (liveCatHint == "sight" ? "usersight"
                : (liveCatHint == "sound" ? "sound" : "userskin")));
            string cleanPostUrl = WTLiveClient.NormalizePostUrlForBrowser(post.PostUrl, post.Id, "", post.Title);
            DownloadEntry dlEntry = DownloadManager.StartEntry(post.Title, trackedType, "WT Live", post.SizeBytes, cleanPostUrl, "");

            _btnInstall.Enabled = false;
            _btnInstall.Text = "Finding file...";
            _dlProgress.Visible = true;
            _dlProgress.Value = 8;
            _lblStatus.Text = "Resolving download link for '" + post.Title + "'...";

            ThreadPool.QueueUserWorkItem(delegate
            {
                string archivePath = null;
                string tmpThumb = null;
                try
                {
                    string dlUrl = WTLiveClient.ResolveDownloadUrl(post);
                    if (string.IsNullOrEmpty(dlUrl))
                    {
                        DownloadManager.MarkFailed(dlEntry.Id, "External host (open in browser)");
                        string targetUrl = !string.IsNullOrEmpty(post.ExternalUrl) ? post.ExternalUrl : cleanPostUrl;
                        if (!IsDisposed)
                        {
                            BeginInvoke((Action)delegate
                            {
                                _btnInstall.Enabled = true;
                                _btnInstall.Text = "Download & Install";
                                _dlProgress.Visible = false;
                                _lblStatus.Text = "External host detected — download in browser and track it in Downloads!";
                                if (MessageBox.Show(this,
                                    "This post doesn't expose a direct WT Live archive (many 8K skins link to Google Drive or Mega).\r\n\r\nOpen " + targetUrl + " in your browser? Once you download the zip, ThunderDock will automatically track it in the Downloads tab!",
                                    "External Host", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                                {
                                    BrowserHelper.OpenUrl(targetUrl, _engine.Data.Settings.PreferredBrowser);
                                }
                            });
                        }
                        return;
                    }

                    DownloadManager.UpdateProgress(dlEntry.Id, "Downloading", 0, post.SizeBytes, 5);
                    if (!IsDisposed)
                        BeginInvoke((Action)delegate { _btnInstall.Text = "Downloading..."; _lblStatus.Text = "Downloading (live progress tracked in Downloads tab)..."; });

                    archivePath = Path.Combine(ModEngine.StagingDir, ModEngine.SanitizeName(post.Title) + "_" + Guid.NewGuid().ToString("N").Substring(0, 5) + ".pkg");
                    WTLiveClient.DownloadFileWithProgress(dlUrl, cleanPostUrl, archivePath, post.SizeBytes, delegate(long recv, long tot, int pct)
                    {
                        DownloadManager.UpdateProgress(dlEntry.Id, "Downloading", recv, tot, pct);
                        if (!IsDisposed && IsHandleCreated)
                        {
                            try
                            {
                                BeginInvoke((Action)delegate
                                {
                                    if (!IsDisposed)
                                    {
                                        _dlProgress.Value = pct;
                                        _btnInstall.Text = "Downloading " + pct + "%...";
                                    }
                                });
                            }
                            catch { }
                        }
                    });

                    DownloadManager.UpdateProgress(dlEntry.Id, "Installing", post.SizeBytes, post.SizeBytes, 100);
                    if (!IsDisposed)
                        BeginInvoke((Action)delegate { _dlProgress.Value = 100; _btnInstall.Text = "Installing..."; });

                    if (post.CoverUrl.Length > 0)
                    {
                        try
                        {
                            tmpThumb = Path.Combine(ModEngine.StagingDir, "thumb_" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".jpg");
                            WTLiveClient.DownloadFileWithProgress(post.CoverUrl, cleanPostUrl, tmpThumb, 0, (Action<int>)null);
                        }
                        catch { tmpThumb = null; }
                    }

                    ModRecord rec = _engine.InstallFromSource(archivePath, post.Title, tmpThumb, post.Id, cleanPostUrl, liveCatHint);
                    rec.SourceDownloadUrl = dlUrl ?? "";
                    rec.SourceFileHash = WTLiveClient.ExtractDlHash(dlUrl);
                    _engine.Save();
                    DownloadManager.MarkCompleted(dlEntry.Id, rec);

                    if (!IsDisposed)
                    {
                        BeginInvoke((Action)delegate
                        {
                            _btnInstall.Text = "Installed!";
                            _dlProgress.Visible = false;
                            _lblStatus.Text = "Installed '" + rec.Name + "' directly into War Thunder!";
                            _onInstalled(rec);
                        });
                    }
                    else
                    {
                        try { _onInstalled(rec); } catch { }
                    }
                }
                catch (Exception ex)
                {
                    DownloadManager.MarkFailed(dlEntry.Id, ex.Message);
                    if (!IsDisposed)
                    {
                        BeginInvoke((Action)delegate
                        {
                            _btnInstall.Enabled = true;
                            _btnInstall.Text = "Download & Install";
                            _dlProgress.Visible = false;
                            _lblStatus.Text = "Download failed: " + ex.Message;
                            if (MessageBox.Show(this,
                                "Direct install failed: " + ex.Message + "\r\n\r\nOpen the WT Live post in your browser instead? (ThunderDock watches your Downloads folder automatically.)",
                                "ThunderDock", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                            {
                                BrowserHelper.OpenUrl(cleanPostUrl, _engine.Data.Settings.PreferredBrowser);
                            }
                        });
                    }
                }
                finally
                {
                    try { if (archivePath != null && File.Exists(archivePath)) File.Delete(archivePath); } catch { }
                    try { if (tmpThumb != null && File.Exists(tmpThumb)) File.Delete(tmpThumb); } catch { }
                }
            });
        }
    }

    // =========================================================================
    // Main ThunderDock Window (Afterburner Crimson & Gunmetal Tactical UI)
    // =========================================================================
    // =========================================================================
    // Tactical Dark Popup Menu Renderer (Zero White Borders)
    // =========================================================================

    // =========================================================================
    // v6.2: Detailed Mod Health & Corrupted File Scanner Dialog
    // =========================================================================
    public class ModHealthDialog : Form
    {
        private readonly ModEngine _engine;
        private readonly Action<ModRecord> _onJumpToMod;
        private readonly Action<ModRecord> _onReinstallMod;
        private readonly Label _lblSummary;
        private readonly ListBox _lstMods;
        private readonly TextBox _txtDetails;
        private readonly SmoothButton _btnJump;
        private readonly SmoothButton _btnReinstall;
        private readonly SmoothButton _btnOpenDir;
        private readonly List<ModRecord> _buggedMods = new List<ModRecord>();

        public ModHealthDialog(ModEngine engine, Action<ModRecord> onJumpToMod, Action<ModRecord> onReinstallMod)
        {
            _engine = engine;
            _onJumpToMod = onJumpToMod;
            _onReinstallMod = onReinstallMod;

            Text = "Mod Health Scanner - ThunderDock";
            Size = new Size(860, 560);
            MinimumSize = new Size(720, 460);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.BgWindow;
            ForeColor = Theme.TextPrimary;
            Font = new Font("Segoe UI", 9.5f);

            HandleCreated += delegate
            {
                NativeWin.ApplyDarkTitleBar(this, Theme.BgSidebar);
                NativeWin.ApplyAppIcon(this);
            };

            TacticalTopStripe stripe = new TacticalTopStripe();

            Panel header = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Theme.BgSidebar, Padding = new Padding(18, 12, 18, 10) };
            Label title = new Label { Text = "Mod Health & Corrupted File Diagnostics", Dock = DockStyle.Top, Height = 24, Font = new Font("Segoe UI", 12.5f, FontStyle.Bold), ForeColor = Theme.TextPrimary };
            _lblSummary = new Label { Text = "Scanning installed mods...", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.75f), ForeColor = Theme.TextMuted, UseMnemonic = false };
            header.Controls.Add(_lblSummary);
            header.Controls.Add(title);

            Panel body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 14, 18, 10), BackColor = Theme.BgWindow };

            Panel leftCol = new Panel { Dock = DockStyle.Left, Width = 320, Padding = new Padding(0, 0, 12, 0), BackColor = Color.Transparent };
            Label lblLeft = new Label { Text = "MODS WITH PROBLEMS", Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 8f, FontStyle.Bold), ForeColor = Theme.TextDim };
            _lstMods = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.BgInput,
                ForeColor = Theme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.25f),
                ItemHeight = 26,
                IntegralHeight = false
            };
            _lstMods.SelectedIndexChanged += delegate { RefreshSelectedDetails(); };
            leftCol.Controls.Add(_lstMods);
            leftCol.Controls.Add(lblLeft);

            Panel rightCol = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            Label lblRight = new Label { Text = "EXACT MISSING / CORRUPTED FILES", Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 8f, FontStyle.Bold), ForeColor = Theme.TextDim };
            _txtDetails = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Both,
                WordWrap = false,
                BackColor = Theme.BgInput,
                ForeColor = Color.FromArgb(248, 250, 252),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 9.25f)
            };
            rightCol.Controls.Add(_txtDetails);
            rightCol.Controls.Add(lblRight);

            body.Controls.Add(rightCol);
            body.Controls.Add(leftCol);

            Panel footer = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = Theme.BgSidebar, Padding = new Padding(18, 11, 18, 11) };
            FlowLayoutPanel leftBtns = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 540, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.Transparent };

            _btnJump = new SmoothButton("Select in Library", Theme.Accent, Theme.AccentHover, Theme.AccentSoft) { Size = new Size(138, 36), Margin = new Padding(0, 0, 8, 0), Enabled = false };
            _btnJump.Click += delegate
            {
                ModRecord sel = GetSelectedMod();
                if (sel != null && _onJumpToMod != null) { _onJumpToMod(sel); Close(); }
            };

            _btnReinstall = new SmoothButton("↻ Reinstall Mod", Theme.Emerald, Theme.EmeraldHover, Theme.EmeraldSoft) { Size = new Size(136, 36), Margin = new Padding(0, 0, 8, 0), Enabled = false };
            _btnReinstall.Click += delegate
            {
                ModRecord sel = GetSelectedMod();
                if (sel != null && _onReinstallMod != null) { _onReinstallMod(sel); Close(); }
            };

            _btnOpenDir = new SmoothButton("Open Folder", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Size = new Size(112, 36), Margin = new Padding(0, 0, 8, 0), Enabled = false };
            _btnOpenDir.Click += delegate
            {
                ModRecord sel = GetSelectedMod();
                if (sel != null)
                {
                    string dir = _engine.GetModFolder(sel);
                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) { try { Process.Start("explorer.exe", "\"" + dir + "\""); } catch { } }
                }
            };

            SmoothButton btnRescan = new SmoothButton("Rescan All", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Size = new Size(100, 36), Margin = new Padding(0) };
            btnRescan.Click += delegate { RunScanNow(); };

            leftBtns.Controls.Add(_btnJump);
            leftBtns.Controls.Add(_btnReinstall);
            leftBtns.Controls.Add(_btnOpenDir);
            leftBtns.Controls.Add(btnRescan);

            SmoothButton btnClose = new SmoothButton("Close", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Dock = DockStyle.Right, Width = 96 };
            btnClose.Click += delegate { Close(); };

            footer.Controls.Add(btnClose);
            footer.Controls.Add(leftBtns);

            Controls.Add(body);
            Controls.Add(footer);
            Controls.Add(header);
            Controls.Add(stripe);

            RunScanNow();
        }

        private ModRecord GetSelectedMod()
        {
            int idx = _lstMods.SelectedIndex;
            if (idx < 0 || idx >= _buggedMods.Count) return null;
            return _buggedMods[idx];
        }

        private void RunScanNow()
        {
            _engine.VerifyAllModsHealth();
            _buggedMods.Clear();
            _lstMods.Items.Clear();

            foreach (ModRecord m in _engine.ActiveMods)
            {
                if (string.Equals(m.HealthStatus, "bugged", StringComparison.OrdinalIgnoreCase))
                {
                    _buggedMods.Add(m);
                    _lstMods.Items.Add("[" + Theme.GetTypeLabel(m.Type) + "] " + m.Name + " (" + (m.HealthIssue ?? "Issue") + ")");
                }
            }

            int total = _engine.ActiveMods.Count;
            if (_buggedMods.Count == 0)
            {
                _lblSummary.Text = "✓ All " + total + " installed mods passed health verification — 0 missing or corrupted files found!";
                _lblSummary.ForeColor = Theme.EmeraldSoft;
                _txtDetails.Text = "Everything looks healthy!\r\n\r\nChecked " + total + " installed mods across War Thunder and Documents\\My Games\\WarThunder\\Saves\\<account>\\production\\UserSights.";
                _btnJump.Enabled = false;
                _btnReinstall.Enabled = false;
                _btnOpenDir.Enabled = false;
            }
            else
            {
                _lblSummary.Text = "⚠ Found " + _buggedMods.Count + " mod" + (_buggedMods.Count == 1 ? "" : "s") + " with missing or corrupted files (out of " + total + " installed). Select a mod below to inspect exact files.";
                _lblSummary.ForeColor = Theme.AmberSoft;
                _lstMods.SelectedIndex = 0;
            }
        }

        private void RefreshSelectedDetails()
        {
            ModRecord m = GetSelectedMod();
            bool has = m != null;
            _btnJump.Enabled = has;
            _btnReinstall.Enabled = has;
            _btnOpenDir.Enabled = has;
            if (!has) return;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Mod Name:   " + m.Name);
            sb.AppendLine("Category:   " + Theme.GetTypeLabel(m.Type));
            sb.AppendLine("State:      " + (m.Enabled ? "Active" : "Disabled"));
            sb.AppendLine("Summary:    " + (m.HealthIssue ?? "Issue detected"));
            if (!string.IsNullOrEmpty(m.WtLiveUrl))
                sb.AppendLine("WT Live:    " + m.WtLiveUrl);
            sb.AppendLine(new string('-', 62));
            sb.AppendLine("Problematic Files:");
            if (m.HealthDetails != null && m.HealthDetails.Count > 0)
            {
                foreach (string d in m.HealthDetails)
                    sb.AppendLine("  • " + d);
            }
            else
            {
                sb.AppendLine("  • " + (m.HealthIssue ?? "Unknown file issue"));
            }
            sb.AppendLine();
            sb.AppendLine("Tip: Click '↻ Reinstall Mod' to download a clean copy (or pick a local archive), or 'Select in Library' to inspect/remove it.");
            _txtDetails.Text = sb.ToString();
        }
    }
}
