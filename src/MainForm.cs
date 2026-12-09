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
    public class MainForm : Form
    {
        private readonly ModEngine _engine = new ModEngine();
        private readonly TacticalTopStripe _topStripe;
        private readonly Panel _sidebar;
        private readonly Panel _inspector;
        private readonly Panel _centerWrap;
        private readonly Panel _topBar;
        private readonly Panel _filterBar;
        private readonly Panel _footer;
        private readonly Panel _brandPanel;
        private readonly RoundedBox _modeSwitchBox;
        private readonly SmoothButton _btnModeSkins;
        private readonly SmoothButton _btnModeMods;
        private readonly Panel _navWrap;
        private readonly RoundedBox _cfgCard;
        private readonly SmoothButton _btnSrvLive;
        private readonly SmoothButton _btnSrvDev;
        private readonly RoundedBox _picWrap;
        private readonly Panel _inspBtns;
        private readonly Label _lblSubtitle;
        private readonly Label _lblNavHdr;
        private readonly Label _lblCfgHdr;
        private readonly Label _lblFilesHdr;
        private readonly Label _lblModePill;
        private readonly Label _lblHeading;
        private readonly Label _lblSubHeading;
        private readonly Label _lblWtStatus;
        private readonly Label _lblCfgStatus;
        private readonly Label _lblStatus;
        private readonly RoundedSearchBox _searchBox;
        private readonly VirtualModGrid _cardFlow;
        private readonly CoverImageBox _inspPic;
        private readonly Label _inspTitle;
        private readonly Label _inspMeta;
        private readonly Label _inspConflict;
        private readonly ListBox _inspFiles;
        private readonly SmoothButton _btnDownloads;
        private readonly SmoothButton _btnSettings;
        private readonly SmoothButton _btnQuickFolder;
        private bool _downloadsOpen = false;
        private readonly Panel _downloadsView;
        private readonly RoundedBox _dlHeaderCard;
        private readonly Panel _dlGraphBox;
        private readonly Label _lblDlCurSpeed;
        private readonly Label _lblDlPeakSpeed;
        private readonly Label _lblDlTotalSession;
        private readonly Label _lblDlFolderPath;
        private readonly SmoothFlowPanel _dlListFlow;
        private readonly LinkLabel _lblFooterDownloads;
        private readonly System.Windows.Forms.Timer _dlUiTimer;
        private readonly Dictionary<string, long> _prevBrowserTempSizes = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private readonly List<FileInfo> _cachedBrowserTempFiles = new List<FileInfo>();
        private readonly List<FileInfo> _cachedReadyModFiles = new List<FileInfo>();
        private DateTime _lastDlDirScanTime = DateTime.MinValue;
        private Action _dlChangedHandler;
        private readonly Font _fntMenu = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        private readonly Font _fntDlSec = new Font("Segoe UI", 8.25f, FontStyle.Bold);
        private readonly Font _fntDlTitle = new Font("Segoe UI", 9.25f, FontStyle.Bold);
        private readonly Font _fntDlSub = new Font("Segoe UI", 8f);
        private readonly Font _fntDlMono = new Font("Consolas", 8f);
        private readonly Font _fntDlBadge = new Font("Segoe UI", 7.25f, FontStyle.Bold);
        private readonly SmoothButton _btnFolder;
        private readonly SmoothButton _btnRestore;
        private readonly SmoothButton _btnLaunch;
        private readonly SmoothButton _btnLive;
        private readonly SmoothButton _btnImport;
        private readonly SmoothButton _btnScan;
        private readonly SmoothButton _btnHealth;
        private readonly SmoothButton _btnToggle;
        private readonly SmoothButton _btnMoveUp;
        private readonly SmoothButton _btnMoveDown;
        private readonly SmoothButton _btnRename;
        private readonly SmoothButton _btnSetImg;
        private readonly SmoothButton _btnOpenDir;
        private readonly SmoothButton _btnOpenLive;
        private readonly SmoothButton _btnReinstall;
        private readonly SmoothButton _btnRemove;
        private readonly RoundedBox _dlBanner;
        private readonly Label _lblDlBanner;
        private readonly RoundedBox _updBanner;
        private readonly Label _lblUpdBanner;
        private readonly SmoothButton _btnUpdNow;
        private readonly SmoothButton _btnUpdCancel;
        private readonly HashSet<string> _dismissedUpdates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private SelfUpdater.UpdateInfo _pendingUpdate;
        private bool _updApplying = false;
        private readonly SmoothButton _btnStateAll;
        private readonly SmoothButton _btnStateOn;
        private readonly SmoothButton _btnStateOff;
        private readonly SmoothButton _btnFolderFilter;
        private readonly SmoothButton _btnSortOrder;
        private readonly List<string> _availableFolderGroups = new List<string>();
        private readonly List<string> _lastGridModIds = new List<string>();
        private string _selectedFolderFilter = "ALL";
        private readonly SmoothButton _btnVanilla;
        private readonly RoundedBox _toastBox;
        private readonly Label _toastLabel;
        private readonly System.Windows.Forms.Timer _toastTimer;

        // OPEX-style Tactical Sound Mod Control Deck (shown in User Mods -> Sound Mods)
        private readonly Panel _soundDeckWrap;
        private readonly RoundedBox _soundDeck;
        private readonly Label _lblDeckTitle;
        private readonly Label _lblDeckCfgBadge;
        private readonly SmoothButton _btnDeckToggle;
        private readonly Panel _soundDeckBody;
        private readonly SmoothButton _btnSndInstall;
        private readonly SmoothButton _btnSndOpenModDir;
        private readonly SmoothButton _btnSndOpenSightsDir;
        private readonly SmoothButton _btnSndCheckCfg;
        private readonly SmoothButton _btnSndToggleFlag;
        private readonly SmoothButton _btnSndVerify;
        private readonly SmoothButton _btnSndPurge;
        private readonly TextBox _txtSoundLog;
        private bool _soundDeckExpanded = true;

        private readonly Dictionary<string, SmoothButton> _navBtns = new Dictionary<string, SmoothButton>();
        private readonly Dictionary<string, string> _navI18nKeys = new Dictionary<string, string>();
        private readonly HashSet<string> _seenDownloads = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Two cleanly separated workspace modes: "skins" (UserSkins) and "mods" (Sound, Sights, Loc, Missions, Hangars)
        private string _workspaceMode = "skins";
        private string _activeFilter = "userskin";
        private string _stateFilter = "all";
        private string _selectedModId;
        private string _pendingDownload;
        private volatile bool _isBusy = false;

        private static readonly Font FontCardTitle = new Font("Segoe UI", 9.75f, FontStyle.Bold);
        private static readonly Font FontCardSub = new Font("Segoe UI", 8f);
        private static readonly Font FontBrowsePlus = new Font("Segoe UI", 24f, FontStyle.Bold);
        private static readonly Font FontBrowseTitle = new Font("Segoe UI", 11f, FontStyle.Bold);
        private static readonly Font FontBrowseSub = new Font("Segoe UI", 8.25f);

        public MainForm()
        {
            Text = "ThunderDock - Tactical War Thunder Mod Manager";
            Size = new Size(1360, 850);
            MinimumSize = new Size(1060, 700);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.BgWindow;
            ForeColor = Theme.TextPrimary;
            Font = new Font("Segoe UI", 9.5f);
            AllowDrop = true;
            DoubleBuffered = true;

            HandleCreated += delegate
            {
                NativeWin.ApplyDarkTitleBar(this, Theme.BgSidebar);
                NativeWin.ApplyAppIcon(this);
            };

            SeedSeenDownloads();

            _topStripe = new TacticalTopStripe();

            // =================================================================
            // LEFT SIDEBAR
            // =================================================================
            _sidebar = new Panel { Dock = DockStyle.Left, Width = 258, BackColor = Theme.BgSidebar, Padding = new Padding(14, 14, 14, 14) };
            _sidebar.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.BorderSubtle, 1)) e.Graphics.DrawLine(p, _sidebar.Width - 1, 0, _sidebar.Width - 1, _sidebar.Height);
            };

            _brandPanel = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Theme.BgSidebar };
            RedBoltBadge logoBadge = new RedBoltBadge { Location = new Point(0, 4) };
            _brandPanel.Controls.Add(logoBadge);
            _brandPanel.Controls.Add(new Label { Text = "ThunderDock", Location = new Point(50, 3), AutoSize = true, Font = new Font("Segoe UI", 13.5f, FontStyle.Bold), ForeColor = Theme.TextPrimary, BackColor = Color.Transparent });
            _lblSubtitle = new Label { Text = I18n.T("subtitle"), Location = new Point(51, 28), AutoSize = true, Font = new Font("Segoe UI", 7.25f, FontStyle.Bold), ForeColor = Theme.AccentSoft, BackColor = Color.Transparent };
            _brandPanel.Controls.Add(_lblSubtitle);

            // Top-level Mode Switcher (USER SKINS vs USER MODS)
            Panel modeWrap = new Panel { Dock = DockStyle.Top, Height = 48, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 8) };
            _modeSwitchBox = new RoundedBox { Dock = DockStyle.Fill, FillColor = Theme.BgInput, BorderColor = Theme.BorderSubtle, Radius = 10, Padding = new Padding(3) };
            _btnModeSkins = new SmoothButton("USER SKINS", Theme.Accent, Theme.AccentHover, Theme.AccentSoft)
            {
                Location = new Point(3, 3),
                Size = new Size(110, 30),
                Radius = 7,
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold)
            };
            _btnModeSkins.Click += delegate { SwitchWorkspaceMode("skins"); };

            _btnModeMods = new SmoothButton("USER MODS", Color.Transparent, Theme.BgSurface, Color.Transparent)
            {
                Location = new Point(115, 3),
                Size = new Size(110, 30),
                Radius = 7,
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold)
            };
            _btnModeMods.Click += delegate { SwitchWorkspaceMode("mods"); };

            _modeSwitchBox.Controls.Add(_btnModeSkins);
            _modeSwitchBox.Controls.Add(_btnModeMods);
            modeWrap.Controls.Add(_modeSwitchBox);

            _searchBox = new RoundedSearchBox(I18n.T("search_mods")) { Dock = DockStyle.Top, Height = 36 };
            _searchBox.Inner.TextChanged += delegate { RefreshGrid(); };

            _navWrap = new Panel { Dock = DockStyle.Top, Height = 386, AutoScroll = true, BackColor = Theme.BgSidebar, Padding = new Padding(0, 10, 0, 0) };
            _lblNavHdr = new Label { Text = "USER SKINS MODE", Location = new Point(6, 10), AutoSize = true, Font = new Font("Segoe UI", 7.5f, FontStyle.Bold), ForeColor = Theme.TextDim, BackColor = Color.Transparent };
            _navWrap.Controls.Add(_lblNavHdr);

            string[][] navDefs = new string[][]
            {
                new string[] { "userskin",     "userskins" },
                new string[] { "sound",        "sounds" },
                new string[] { "usersight",    "usersights" },
                new string[] { "localization", "localization" },
                new string[] { "usermission",  "usermissions" },
                new string[] { "hangar",       "hangars" },
                new string[] { "all_mods_only","all_mods" }
            };
            foreach (string[] nd in navDefs)
            {
                string key = nd[0];
                _navI18nKeys[key] = nd[1];
                SmoothButton nb = new SmoothButton(I18n.T(nd[1]), Color.Transparent, Theme.BgSurface, Color.Transparent)
                {
                    Location = new Point(0, 30),
                    Size = new Size(228, 34),
                    LeftAlign = true,
                    Radius = 8,
                    Font = new Font("Segoe UI", 9.25f, FontStyle.Bold)
                };
                nb.Click += delegate { _downloadsOpen = false; _selectedFolderFilter = "ALL"; _activeFilter = key; UpdateModeUI(); RefreshAll(); };
                _navBtns[key] = nb;
                _navWrap.Controls.Add(nb);
            }

            _btnQuickFolder = new SmoothButton("Open UserSkins Folder", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle)
            {
                Location = new Point(0, 74),
                Size = new Size(228, 34),
                LeftAlign = true,
                Radius = 8,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold)
            };
            _btnQuickFolder.Click += delegate
            {
                OpenGameSubfolder(_workspaceMode == "skins" ? "UserSkins" : "sound\\mod");
            };
            _navWrap.Controls.Add(_btnQuickFolder);

            _btnDownloads = new SmoothButton("↓  Downloads", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle)
            {
                Location = new Point(0, 114),
                Size = new Size(228, 34),
                LeftAlign = true,
                Radius = 8,
                Font = new Font("Segoe UI", 9.0f, FontStyle.Bold),
                RightBadge = "0"
            };
            _btnDownloads.Click += delegate { ToggleDownloadsView(true); };
            _navWrap.Controls.Add(_btnDownloads);

            _btnSettings = new SmoothButton("⚙  " + I18n.T("settings"), Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle)
            {
                Location = new Point(0, 154),
                Size = new Size(228, 34),
                LeftAlign = true,
                Radius = 8,
                Font = new Font("Segoe UI", 9.0f, FontStyle.Bold)
            };
            _btnSettings.Click += delegate { OpenSettings(); };
            _navWrap.Controls.Add(_btnSettings);

            _cfgCard = new RoundedBox { Dock = DockStyle.Bottom, Height = 194, FillColor = Theme.BgInput, BorderColor = Theme.BorderSubtle, Radius = 12, Padding = new Padding(12, 10, 12, 10) };
            _lblCfgHdr = new Label { Text = I18n.T("wt_status"), Dock = DockStyle.Top, Height = 16, Font = new Font("Segoe UI", 7.25f, FontStyle.Bold), ForeColor = Theme.TextDim, BackColor = Color.Transparent };

            Panel srvRow = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 2) };
            _btnSrvLive = new SmoothButton("LIVE SERVER", Theme.Emerald, Theme.EmeraldHover, Theme.EmeraldSoft)
            {
                Location = new Point(0, 4),
                Size = new Size(99, 25),
                Radius = 6,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold)
            };
            _btnSrvLive.Click += delegate { SwitchServer("live"); };
            _btnSrvDev = new SmoothButton("DEV SERVER", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle)
            {
                Location = new Point(105, 4),
                Size = new Size(99, 25),
                Radius = 6,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold)
            };
            _btnSrvDev.Click += delegate { SwitchServer("dev"); };
            srvRow.Controls.Add(_btnSrvLive);
            srvRow.Controls.Add(_btnSrvDev);

            _lblWtStatus = new Label { Text = "Checking...", Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = Theme.EmeraldSoft, BackColor = Color.Transparent, AutoEllipsis = true };
            _lblCfgStatus = new Label { Text = "Sound: OFF  •  Loc: OFF", Dock = DockStyle.Top, Height = 20, Font = new Font("Segoe UI", 8.25f), ForeColor = Theme.TextMuted, BackColor = Color.Transparent };

            Panel cfgBtns = new Panel { Dock = DockStyle.Bottom, Height = 66, BackColor = Color.Transparent };
            _btnFolder = new SmoothButton(I18n.T("change_folder"), Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Dock = DockStyle.Top, Height = 30, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) };
            _btnFolder.Click += delegate { ChooseFolder(); };
            _btnRestore = new SmoothButton(I18n.T("restore_cfg"), Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) };
            _btnRestore.Click += delegate
            {
                if (!string.IsNullOrEmpty(_engine.ActiveWtDir) && new ConfigBlkManager(_engine.ActiveWtDir).RestoreBackup())
                {
                    AppendSoundLog("✓ Restored original config.blk backup.");
                    ShowToast("Restored original config.blk backup!", Theme.Emerald);
                    RefreshAll();
                }
                else MessageBox.Show(this, "No config.blk backup exists yet.", "ThunderDock");
            };
            cfgBtns.Controls.Add(_btnFolder);
            cfgBtns.Controls.Add(_btnRestore);

            _cfgCard.Controls.Add(cfgBtns);
            _cfgCard.Controls.Add(_lblCfgStatus);
            _cfgCard.Controls.Add(_lblWtStatus);
            _cfgCard.Controls.Add(srvRow);
            _cfgCard.Controls.Add(_lblCfgHdr);

            _sidebar.Controls.Add(_cfgCard);
            _sidebar.Controls.Add(_navWrap);
            _sidebar.Controls.Add(_searchBox);
            _sidebar.Controls.Add(modeWrap);
            _sidebar.Controls.Add(_brandPanel);

            // =================================================================
            // RIGHT INSPECTOR DRAWER
            // =================================================================
            _inspector = new Panel { Dock = DockStyle.Right, Width = 316, BackColor = Theme.BgSidebar, Padding = new Padding(14) };
            _inspector.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.BorderSubtle, 1)) e.Graphics.DrawLine(p, 0, 0, 0, _inspector.Height);
            };

            _picWrap = new RoundedBox { Dock = DockStyle.Top, Height = 192, FillColor = Theme.BgInput, BorderColor = Theme.BorderSubtle, Radius = 11, Padding = new Padding(2) };
            _inspPic = new CoverImageBox { Dock = DockStyle.Fill, TopRadius = 10, FitFullImage = true, PlaceholderText = "PREVIEW" };
            _inspPic.Click += delegate { if (_selectedModId != null) ChangePreviewImage(); };
            _picWrap.Controls.Add(_inspPic);

            _inspTitle = new Label { Text = I18n.T("select_mod"), Dock = DockStyle.Top, Height = 34, Font = new Font("Segoe UI", 12f, FontStyle.Bold), ForeColor = Theme.TextPrimary, BackColor = Color.Transparent, Padding = new Padding(0, 8, 0, 0), AutoEllipsis = true };
            _inspMeta = new Label { Text = I18n.T("select_hint"), Dock = DockStyle.Top, Height = 44, ForeColor = Theme.TextMuted, BackColor = Color.Transparent, Font = new Font("Segoe UI", 8.5f) };
            _inspConflict = new Label { Text = "", Dock = DockStyle.Top, Height = 26, ForeColor = Theme.AmberSoft, BackColor = Color.Transparent, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold), Visible = false, AutoEllipsis = true };

            _inspBtns = new Panel { Dock = DockStyle.Bottom, Height = 240, BackColor = Color.Transparent };
            _btnToggle = new SmoothButton(I18n.T("disable_mod"), Theme.Accent, Theme.AccentHover, Theme.AccentSoft) { Dock = DockStyle.Top, Height = 36, Enabled = false };
            _btnToggle.Click += delegate
            {
                if (_selectedModId == null) return;
                try
                {
                    ModRecord m = _engine.ActiveMods.FirstOrDefault(x => x.Id == _selectedModId);
                    _engine.ToggleMod(_selectedModId);
                    if (m != null)
                    {
                        if (m.Type == "sound") AppendSoundLog((m.Enabled ? "✓ Enabled sound mod: " : "○ Disabled sound mod: ") + m.Name);
                        ShowToast((m.Enabled ? "Enabled " : "Disabled ") + m.Name, m.Enabled ? Theme.Emerald : Theme.Accent);
                    }
                    RefreshAll();
                }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "ThunderDock", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };

            Panel rowOrder = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = Color.Transparent };
            _btnMoveUp = new SmoothButton("▲ Move Up", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(0, 0), Size = new Size(139, 34), Enabled = false };
            _btnMoveUp.Click += delegate { MoveSelectedModOrder(-1); };
            _btnMoveDown = new SmoothButton("▼ Move Down", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(147, 0), Size = new Size(139, 34), Enabled = false };
            _btnMoveDown.Click += delegate { MoveSelectedModOrder(1); };
            rowOrder.Controls.Add(_btnMoveUp);
            rowOrder.Controls.Add(_btnMoveDown);

            Panel row2 = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = Color.Transparent };
            _btnRename = new SmoothButton(I18n.T("rename"), Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(0, 0), Size = new Size(139, 34), Enabled = false };
            _btnRename.Click += delegate { RenameSelectedMod(); };
            _btnSetImg = new SmoothButton(I18n.T("set_picture"), Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(147, 0), Size = new Size(139, 34), Enabled = false };
            _btnSetImg.Click += delegate { ChangePreviewImage(); };
            row2.Controls.Add(_btnRename);
            row2.Controls.Add(_btnSetImg);

            Panel row3 = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = Color.Transparent };
            _btnOpenDir = new SmoothButton(I18n.T("open_folder"), Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(0, 0), Size = new Size(139, 34), Enabled = false };
            _btnOpenDir.Click += delegate
            {
                ModRecord m = _engine.ActiveMods.FirstOrDefault(x => x.Id == _selectedModId);
                string dir = _engine.GetModFolder(m);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) { try { Process.Start("explorer.exe", "\"" + dir + "\""); } catch { } }
            };
            _btnOpenLive = new SmoothButton(I18n.T("wt_live_post"), Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(147, 0), Size = new Size(139, 34), Enabled = false };
            _btnOpenLive.Click += delegate
            {
                ModRecord m = _engine.ActiveMods.FirstOrDefault(x => x.Id == _selectedModId);
                if (m != null && !string.IsNullOrEmpty(m.WtLiveUrl)) BrowserHelper.OpenUrl(WTLiveClient.NormalizePostUrlForBrowser(m.WtLiveUrl, m.WtLiveId, "", m.Name), _engine.Data.Settings.PreferredBrowser);
            };
            row3.Controls.Add(_btnOpenDir);
            row3.Controls.Add(_btnOpenLive);

            Panel row4 = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = Color.Transparent };
            _btnReinstall = new SmoothButton("↻ Reinstall", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(0, 0), Size = new Size(139, 34), Enabled = false };
            _btnReinstall.Click += delegate { ReinstallSelectedMod(); };
            _btnRemove = new SmoothButton(I18n.T("remove_mod"), Theme.DangerBg, Theme.DangerHover, Theme.DangerBorder) { Location = new Point(147, 0), Size = new Size(139, 34), Enabled = false, ForeColor = Theme.DangerText };
            _btnRemove.Click += delegate
            {
                if (_selectedModId == null) return;
                ModRecord m = _engine.ActiveMods.FirstOrDefault(x => x.Id == _selectedModId);
                if (!_engine.Data.Settings.ConfirmBeforeDelete ||
                    MessageBox.Show(this, "Permanently remove this mod and delete its tracked files?", "Remove Mod", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    string removedName = m != null ? m.Name : "";
                    bool wasSound = m != null && m.Type == "sound";
                    _engine.RemoveMod(_selectedModId);
                    _selectedModId = null;
                    if (wasSound) AppendSoundLog("✗ Removed sound mod: " + removedName);
                    ShowToast("Mod removed cleanly.", Theme.Accent);
                    RefreshAll();
                }
            };
            row4.Controls.Add(_btnReinstall);
            row4.Controls.Add(_btnRemove);

            _inspBtns.Controls.Add(row4);
            _inspBtns.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.Transparent });
            _inspBtns.Controls.Add(row3);
            _inspBtns.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.Transparent });
            _inspBtns.Controls.Add(row2);
            _inspBtns.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.Transparent });
            _inspBtns.Controls.Add(rowOrder);
            _inspBtns.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.Transparent });
            _inspBtns.Controls.Add(_btnToggle);

            _lblFilesHdr = new Label { Text = I18n.T("installed_files"), Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 7.5f, FontStyle.Bold), ForeColor = Theme.TextDim, BackColor = Color.Transparent };
            _inspFiles = new ListBox { Dock = DockStyle.Fill, BackColor = Theme.BgInput, ForeColor = Theme.TextMuted, BorderStyle = BorderStyle.None, Font = new Font("Consolas", 8.25f) };

            _inspector.Controls.Add(_inspFiles);
            _inspector.Controls.Add(_lblFilesHdr);
            _inspector.Controls.Add(_inspBtns);
            _inspector.Controls.Add(_inspConflict);
            _inspector.Controls.Add(_inspMeta);
            _inspector.Controls.Add(_inspTitle);
            _inspector.Controls.Add(_picWrap);

            // =================================================================
            // CENTER WORKSPACE
            // =================================================================
            _centerWrap = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgWindow };

            _topBar = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = Theme.BgWindow, Padding = new Padding(20, 12, 20, 10) };
            _topBar.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.BorderSubtle, 1)) e.Graphics.DrawLine(p, 0, _topBar.Height - 1, _topBar.Width, _topBar.Height - 1);
            };

            Panel titleStack = new Panel { Dock = DockStyle.Left, Width = 280, BackColor = Color.Transparent };
            _lblModePill = new Label
            {
                Text = "SKINS MODE",
                Location = new Point(0, 2),
                AutoSize = true,
                Font = new Font("Segoe UI", 7f, FontStyle.Bold),
                ForeColor = Theme.AccentSoft,
                BackColor = Color.Transparent
            };
            _lblHeading = new Label { Text = I18n.T("userskins"), Location = new Point(0, 15), AutoSize = true, Font = new Font("Segoe UI", 14.5f, FontStyle.Bold), ForeColor = Theme.TextPrimary };
            _lblSubHeading = new Label { Text = "0 installed • Drop .zip", Location = new Point(1, 41), AutoSize = true, UseMnemonic = false, Font = new Font("Segoe UI", 8.25f), ForeColor = Theme.TextMuted };
            titleStack.Controls.Add(_lblModePill);
            titleStack.Controls.Add(_lblHeading);
            titleStack.Controls.Add(_lblSubHeading);

            FlowLayoutPanel actionBtns = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 616, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Padding = new Padding(0, 8, 0, 0), BackColor = Color.Transparent };

            _btnLaunch = new SmoothButton(I18n.T("play_wt"), Theme.Emerald, Theme.EmeraldHover, Theme.EmeraldSoft) { Size = new Size(92, 36), Margin = new Padding(8, 0, 0, 0) };
            _btnLaunch.Click += delegate { LaunchWT(); };

            _btnLive = new SmoothButton("WT Live Skins", Theme.Accent, Theme.AccentHover, Theme.AccentSoft) { Size = new Size(132, 36), Margin = new Padding(8, 0, 0, 0) };
            _btnLive.Click += delegate { OpenLiveBrowser(GetLiveTabForCurrentMode()); };

            _btnImport = new SmoothButton("+ Add Skin", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Size = new Size(102, 36), Margin = new Padding(8, 0, 0, 0) };
            _btnImport.Click += delegate { ImportZip(); };

            _btnScan = new SmoothButton("Scan Skins", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Size = new Size(98, 36), Margin = new Padding(8, 0, 0, 0) };
            _btnScan.Click += delegate { RunScanAsync(false); };

            _btnHealth = new SmoothButton("Scan Health", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Size = new Size(108, 36), Margin = new Padding(0) };
            _btnHealth.Click += delegate { OpenHealthScannerDialog(); };

            actionBtns.Controls.Add(_btnLaunch);
            actionBtns.Controls.Add(_btnLive);
            actionBtns.Controls.Add(_btnImport);
            actionBtns.Controls.Add(_btnScan);
            actionBtns.Controls.Add(_btnHealth);

            _topBar.Controls.Add(actionBtns);
            _topBar.Controls.Add(titleStack);

            // =================================================================
            // OPEX-STYLE TACTICAL SOUND MOD CONTROL DECK
            // =================================================================
            _soundDeckWrap = new Panel { Dock = DockStyle.Top, Height = 236, BackColor = Theme.BgWindow, Padding = new Padding(20, 10, 20, 4), Visible = false };
            _soundDeck = new RoundedBox { Dock = DockStyle.Fill, FillColor = Theme.BgSidebar, BorderColor = Theme.BorderSubtle, Radius = 12, Padding = new Padding(14, 10, 14, 12) };

            Panel deckHeader = new Panel { Dock = DockStyle.Top, Height = 30, BackColor = Color.Transparent };
            _lblDeckTitle = new Label
            {
                Text = "⚡ SOUND MOD CONTROL DECK  •  sound\\mod + config.blk",
                Dock = DockStyle.Left,
                Width = 370,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = Theme.AccentSoft,
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent
            };
            _btnDeckToggle = new SmoothButton("▲ Hide", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle)
            {
                Dock = DockStyle.Right,
                Width = 74,
                Height = 24,
                Radius = 7,
                Font = new Font("Segoe UI", 7.75f, FontStyle.Bold)
            };
            _btnDeckToggle.Click += delegate
            {
                _soundDeckExpanded = !_soundDeckExpanded;
                UpdateSoundDeckLayout();
            };
            _lblDeckCfgBadge = new Label
            {
                Text = "enable_mod:b=yes  OFF",
                Dock = DockStyle.Right,
                Width = 230,
                Font = new Font("Consolas", 8.25f, FontStyle.Bold),
                ForeColor = Theme.AmberSoft,
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 10, 0),
                BackColor = Color.Transparent
            };
            deckHeader.Controls.Add(_lblDeckTitle);
            deckHeader.Controls.Add(_lblDeckCfgBadge);
            deckHeader.Controls.Add(_btnDeckToggle);

            _soundDeckBody = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(0, 8, 0, 0) };

            TableLayoutPanel deckGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            deckGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));
            deckGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36f));
            deckGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34f));
            deckGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // Col 1: Install & Folders
            Panel col1 = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 10, 0), BackColor = Color.Transparent };
            Label col1Hdr = new Label { Text = "INSTALL + FOLDERS", Dock = DockStyle.Top, Height = 18, Font = new Font("Segoe UI", 7.25f, FontStyle.Bold), ForeColor = Theme.TextDim };
            _btnSndInstall = new SmoothButton("+ Select Sound Mod (.zip / .bank)", Theme.Accent, Theme.AccentHover, Theme.AccentSoft) { Dock = DockStyle.Top, Height = 34, Radius = 8, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _btnSndInstall.Click += delegate { if (_activeFilter == "localization") ImportLocalizationDirect(); else ImportSoundModDirect(); };
            _btnSndOpenModDir = new SmoothButton("Open / Create sound\\mod", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Dock = DockStyle.Top, Height = 32, Radius = 8, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) };
            _btnSndOpenModDir.Click += delegate { OpenGameSubfolder(_activeFilter == "localization" ? "lang" : "sound\\mod"); };
            _btnSndOpenSightsDir = new SmoothButton("Open UserSights Folder", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Dock = DockStyle.Top, Height = 32, Radius = 8, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) };
            _btnSndOpenSightsDir.Click += delegate { OpenGameSubfolder(_activeFilter == "localization" ? "UserMissions" : "UserSights"); };
            col1.Controls.Add(_btnSndOpenSightsDir);
            col1.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 7, BackColor = Color.Transparent });
            col1.Controls.Add(_btnSndOpenModDir);
            col1.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 7, BackColor = Color.Transparent });
            col1.Controls.Add(_btnSndInstall);
            col1.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 4, BackColor = Color.Transparent });
            col1.Controls.Add(col1Hdr);

            // Col 2: config.blk & Sound System
            Panel col2 = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 10, 0), BackColor = Color.Transparent };
            Label col2Hdr = new Label { Text = "CONFIG.BLK + SYSTEM", Dock = DockStyle.Top, Height = 18, Font = new Font("Segoe UI", 7.25f, FontStyle.Bold), ForeColor = Theme.TextDim };
            _btnSndCheckCfg = new SmoothButton("Check config.blk", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Dock = DockStyle.Top, Height = 29, Radius = 8, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) };
            _btnSndCheckCfg.Click += delegate { RunCheckConfigBlk(); };
            _btnSndToggleFlag = new SmoothButton("Add / Remove enable_mod:b=yes", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Dock = DockStyle.Top, Height = 29, Radius = 8, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) };
            _btnSndToggleFlag.Click += delegate { if (_activeFilter == "localization") RunToggleLocalizationConfigFlag(); else RunToggleSoundConfigFlag(); };
            _btnSndVerify = new SmoothButton("Verify Sound System Ready", Theme.Emerald, Theme.EmeraldHover, Theme.EmeraldSoft) { Dock = DockStyle.Top, Height = 29, Radius = 8, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) };
            _btnSndVerify.Click += delegate { if (_activeFilter == "localization") RunVerifyLocalizationSystem(); else RunVerifySoundSystem(); };
            _btnSndPurge = new SmoothButton("Delete All Sound Mods + Reset Config", Theme.DangerBg, Theme.DangerHover, Theme.DangerBorder) { Dock = DockStyle.Top, Height = 29, Radius = 8, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold), ForeColor = Theme.DangerText };
            _btnSndPurge.Click += delegate { if (_activeFilter == "localization") RunResetLocalizationFlag(); else RunPurgeAllSoundMods(); };
            col2.Controls.Add(_btnSndPurge);
            col2.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 5, BackColor = Color.Transparent });
            col2.Controls.Add(_btnSndVerify);
            col2.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 5, BackColor = Color.Transparent });
            col2.Controls.Add(_btnSndToggleFlag);
            col2.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 5, BackColor = Color.Transparent });
            col2.Controls.Add(_btnSndCheckCfg);
            col2.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 4, BackColor = Color.Transparent });
            col2.Controls.Add(col2Hdr);

            // Col 3: Live Sound Activity & Diagnostics Log
            Panel col3 = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            Label col3Hdr = new Label { Text = "ACTIVITY + DIAGNOSTICS LOG", Dock = DockStyle.Top, Height = 18, Font = new Font("Segoe UI", 7.25f, FontStyle.Bold), ForeColor = Theme.TextDim };
            RoundedBox logFrame = new RoundedBox { Dock = DockStyle.Fill, FillColor = Theme.BgInput, BorderColor = Theme.BorderSubtle, Radius = 8, Padding = new Padding(8, 6, 8, 6) };
            _txtSoundLog = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.None,
                BackColor = Theme.BgInput,
                ForeColor = Theme.TextMuted,
                Font = new Font("Consolas", 8.25f)
            };
            logFrame.Controls.Add(_txtSoundLog);
            col3.Controls.Add(logFrame);
            col3.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 4, BackColor = Color.Transparent });
            col3.Controls.Add(col3Hdr);

            deckGrid.Controls.Add(col1, 0, 0);
            deckGrid.Controls.Add(col2, 1, 0);
            deckGrid.Controls.Add(col3, 2, 0);
            _soundDeckBody.Controls.Add(deckGrid);

            _soundDeck.Controls.Add(_soundDeckBody);
            _soundDeck.Controls.Add(deckHeader);
            _soundDeckWrap.Controls.Add(_soundDeck);

            _filterBar = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Theme.BgWindow, Padding = new Padding(20, 8, 20, 4) };
            FlowLayoutPanel pillFlow = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 290, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.Transparent };
            _btnStateAll = new SmoothButton(I18n.T("filter_all"), Theme.BgSelected, Theme.BgSurfaceHov, Theme.Accent) { Size = new Size(60, 28), Radius = 14, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold), Margin = new Padding(0, 0, 6, 0) };
            _btnStateOn  = new SmoothButton(I18n.T("filter_on"), Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Size = new Size(78, 28), Radius = 14, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold), Margin = new Padding(0, 0, 6, 0) };
            _btnStateOff = new SmoothButton(I18n.T("filter_off"), Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Size = new Size(82, 28), Radius = 14, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold), Margin = new Padding(0) };
            _btnStateAll.Click += delegate { _stateFilter = "all"; UpdateStatePills(); RefreshGrid(); };
            _btnStateOn.Click  += delegate { _stateFilter = "on";  UpdateStatePills(); RefreshGrid(); };
            _btnStateOff.Click += delegate { _stateFilter = "off"; UpdateStatePills(); RefreshGrid(); };
            pillFlow.Controls.Add(_btnStateAll);
            pillFlow.Controls.Add(_btnStateOn);
            pillFlow.Controls.Add(_btnStateOff);

            _btnVanilla = new SmoothButton(I18n.T("disable_all"), Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Dock = DockStyle.Right, Width = 132, Height = 28, Radius = 14, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) };
            _btnVanilla.Click += delegate
            {
                bool skinsMode = _workspaceMode == "skins";
                bool anyEnabled = _engine.ActiveMods.Any(m => (m.Type == "userskin") == skinsMode && m.Enabled);
                _engine.SetModeEnabled(skinsMode, !anyEnabled);
                string scope = skinsMode ? "skins" : "user mods";
                ShowToast(anyEnabled ? "All " + scope + " disabled!" : "All " + scope + " enabled!", anyEnabled ? Theme.Accent : Theme.Emerald);
                if (!skinsMode) AppendSoundLog(anyEnabled ? "○ Disabled all user mods." : "✓ Enabled all user mods.");
                RefreshAll();
            };

            Panel orgRight = new Panel { Dock = DockStyle.Right, Width = 312, Height = 28, BackColor = Color.Transparent, Padding = new Padding(0, 0, 8, 0) };
            _btnFolderFilter = new SmoothButton("Folder: All  ▾", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle)
            {
                Location = new Point(0, 0),
                Size = new Size(150, 28),
                Radius = 14,
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                ForeColor = Theme.TextPrimary
            };
            _btnFolderFilter.Click += delegate { ShowFolderFilterMenu(); };

            _btnSortOrder = new SmoothButton("Sort: A → Z  ▾", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle)
            {
                Location = new Point(156, 0),
                Size = new Size(146, 28),
                Radius = 14,
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                ForeColor = Theme.TextPrimary
            };
            _btnSortOrder.Click += delegate { ShowSortOrderMenu(); };

            orgRight.Controls.Add(_btnFolderFilter);
            orgRight.Controls.Add(_btnSortOrder);

            _filterBar.Controls.Add(orgRight);
            _filterBar.Controls.Add(_btnVanilla);
            _filterBar.Controls.Add(pillFlow);

            _dlBanner = new RoundedBox { Dock = DockStyle.Top, Height = 46, FillColor = Theme.BgSelected, BorderColor = Theme.Accent, Radius = 10, Padding = new Padding(14, 6, 10, 6), Visible = false };
            SmoothButton btnDismiss = new SmoothButton("Dismiss", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Dock = DockStyle.Right, Width = 78 };
            btnDismiss.Click += delegate { _dlBanner.Visible = false; };
            SmoothButton btnInstallDl = new SmoothButton("Install Now", Theme.Accent, Theme.AccentHover, Theme.AccentSoft) { Dock = DockStyle.Right, Width = 110 };
            btnInstallDl.Click += delegate { InstallPendingDownload(); };
            _lblDlBanner = new Label { Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 9.25f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent, AutoEllipsis = true };
            _dlBanner.Controls.Add(_lblDlBanner);
            _dlBanner.Controls.Add(btnInstallDl);
            _dlBanner.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8, BackColor = Color.Transparent });
            _dlBanner.Controls.Add(btnDismiss);

            _updBanner = new RoundedBox { Dock = DockStyle.Top, Height = 48, FillColor = Color.FromArgb(20, 44, 34), BorderColor = Theme.Emerald, BorderThickness = 2, Radius = 10, Padding = new Padding(14, 6, 10, 6), Visible = false };
            _btnUpdCancel = new SmoothButton("Cancel", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Dock = DockStyle.Right, Width = 80 };
            _btnUpdCancel.Click += delegate
            {
                if (_pendingUpdate != null && !string.IsNullOrEmpty(_pendingUpdate.Version))
                    _dismissedUpdates.Add(_pendingUpdate.Version);
                _updBanner.Visible = false;
                ShowToast("Update dismissed. You can update anytime from Settings -> Updates.", Theme.AmberSoft);
            };
            _btnUpdNow = new SmoothButton("Verify & Update", Theme.Emerald, Theme.EmeraldHover, Theme.EmeraldSoft) { Dock = DockStyle.Right, Width = 136 };
            _btnUpdNow.Click += delegate { TriggerPendingUpdateNow(); };
            _lblUpdBanner = new Label { Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 9.25f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent, AutoEllipsis = true };
            _updBanner.Controls.Add(_lblUpdBanner);
            _updBanner.Controls.Add(_btnUpdNow);
            _updBanner.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8, BackColor = Color.Transparent });
            _updBanner.Controls.Add(_btnUpdCancel);

            _cardFlow = new VirtualModGrid { Dock = DockStyle.Fill, BackColor = Theme.BgWindow };
            _cardFlow.OnBrowseClick = delegate { OpenLiveBrowser(GetLiveTabForCurrentMode()); };
            _cardFlow.OnSelectMod = delegate(string modId) { SelectModWithoutRebuild(modId); };
            _cardFlow.OnToggleMod = delegate(ModRecord mod)
            {
                try
                {
                    _engine.ToggleMod(mod.Id);
                    if (mod.Type == "sound") AppendSoundLog((mod.Enabled ? "✓ Enabled sound mod: " : "○ Disabled sound mod: ") + mod.Name);
                    ShowToast((mod.Enabled ? "Enabled " : "Disabled ") + mod.Name, mod.Enabled ? Theme.Emerald : Theme.Accent);
                    RefreshAll();
                }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "ThunderDock", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };

            _toastBox = new RoundedBox { Size = new Size(340, 38), FillColor = Theme.BgSidebar, BorderColor = Theme.Emerald, BorderThickness = 1, Radius = 19, Visible = false, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            _toastLabel = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 8.75f, FontStyle.Bold), ForeColor = Color.White, BackColor = Color.Transparent, AutoEllipsis = true };
            _toastBox.Controls.Add(_toastLabel);
            _toastTimer = new System.Windows.Forms.Timer { Interval = 3200 };
            _toastTimer.Tick += delegate { _toastTimer.Stop(); _toastBox.Visible = false; };

            // ---- Steam-Style Downloads Manager Panel ----
            _downloadsView = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgWindow, Padding = new Padding(18, 12, 18, 12), Visible = false };

            _dlHeaderCard = new RoundedBox { Dock = DockStyle.Top, Height = 122, FillColor = Theme.BgSidebar, BorderColor = Theme.BorderSubtle, Radius = 12, Padding = new Padding(16, 12, 16, 12) };
            Panel dlHdrTop = new Panel { Dock = DockStyle.Top, Height = 26, BackColor = Color.Transparent };
            Label lblDlPageHdr = new Label { Text = "⚡ DOWNLOADS MANAGER  •  WT LIVE & BROWSER QUEUE", Dock = DockStyle.Left, Width = 380, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = Theme.EmeraldSoft, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            Panel dlHdrBtns = new Panel { Dock = DockStyle.Right, Width = 330, BackColor = Color.Transparent };
            SmoothButton btnDlOpenDir = new SmoothButton("Open Downloads", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(0, 0), Size = new Size(124, 24), Radius = 6, Font = new Font("Segoe UI", 7.75f, FontStyle.Bold) };
            btnDlOpenDir.Click += delegate
            {
                string d = _engine.ActiveDownloadsDir;
                if (Directory.Exists(d)) { try { Process.Start("explorer.exe", "\"" + d + "\""); } catch { } }
            };
            SmoothButton btnDlRefresh = new SmoothButton("Refresh", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(130, 0), Size = new Size(74, 24), Radius = 6, Font = new Font("Segoe UI", 7.75f, FontStyle.Bold) };
            btnDlRefresh.Click += delegate { RefreshDownloadsFolderCache(true); RefreshDownloadsView(); };
            SmoothButton btnDlClear = new SmoothButton("Clear Completed", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(210, 0), Size = new Size(118, 24), Radius = 6, Font = new Font("Segoe UI", 7.75f, FontStyle.Bold) };
            btnDlClear.Click += delegate { DownloadManager.ClearCompleted(); RefreshDownloadsView(); };
            dlHdrBtns.Controls.Add(btnDlOpenDir);
            dlHdrBtns.Controls.Add(btnDlRefresh);
            dlHdrBtns.Controls.Add(btnDlClear);
            dlHdrTop.Controls.Add(lblDlPageHdr);
            dlHdrTop.Controls.Add(dlHdrBtns);

            Panel dlStatsRow = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(0, 8, 0, 0) };
            Panel dlMetrics = new Panel { Dock = DockStyle.Left, Width = 290, BackColor = Color.Transparent };
            _lblDlCurSpeed = new Label { Text = "CURRENT:  0.0 MB/s", Location = new Point(0, 4), Size = new Size(286, 20), Font = new Font("Consolas", 9.5f, FontStyle.Bold), ForeColor = Theme.EmeraldSoft, BackColor = Color.Transparent };
            _lblDlPeakSpeed = new Label { Text = "PEAK:     0.0 MB/s", Location = new Point(0, 26), Size = new Size(286, 18), Font = new Font("Consolas", 8.5f), ForeColor = Theme.TextPrimary, BackColor = Color.Transparent };
            _lblDlTotalSession = new Label { Text = "SESSION:  0 MB   •   " + BrowserHelper.GetWindowsVersionLabel(), Location = new Point(0, 46), Size = new Size(286, 18), Font = new Font("Consolas", 8f), ForeColor = Theme.TextMuted, BackColor = Color.Transparent };
            dlMetrics.Controls.Add(_lblDlCurSpeed);
            dlMetrics.Controls.Add(_lblDlPeakSpeed);
            dlMetrics.Controls.Add(_lblDlTotalSession);

            _dlGraphBox = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgInput };
            _dlGraphBox.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = _dlGraphBox.ClientRectangle;
                using (Pen borderPen = new Pen(Theme.BorderSubtle, 1))
                    g.DrawRectangle(borderPen, 0, 0, r.Width - 1, r.Height - 1);

                using (Pen gridPen = new Pen(Color.FromArgb(30, 148, 163, 184), 1))
                {
                    g.DrawLine(gridPen, 1, r.Height / 3, r.Width - 2, r.Height / 3);
                    g.DrawLine(gridPen, 1, (r.Height * 2) / 3, r.Width - 2, (r.Height * 2) / 3);
                }

                double curBps, peakBps;
                long totB;
                double[] hist = DownloadManager.GetSpeedHistory(out curBps, out peakBps, out totB);
                double maxScale = Math.Max(1048576.0, peakBps * 1.15);
                int bars = 36;
                float barW = Math.Max(4f, (r.Width - 16f) / bars);
                int startIdx = Math.Max(0, bars - hist.Length);
                for (int i = 0; i < hist.Length; i++)
                {
                    double val = hist[i];
                    float frac = (float)Math.Min(1.0, val / maxScale);
                    int bh = Math.Max(val > 512 ? 4 : 1, (int)((r.Height - 12) * frac));
                    float x = 8f + (startIdx + i) * barW;
                    Color barCol = val > 512 ? Theme.Emerald : Color.FromArgb(45, 100, 116, 139);
                    using (SolidBrush br = new SolidBrush(barCol))
                        g.FillRectangle(br, x, r.Height - 6 - bh, Math.Max(2f, barW - 3f), bh);
                }
            };

            dlStatsRow.Controls.Add(_dlGraphBox);
            dlStatsRow.Controls.Add(dlMetrics);

            _lblDlFolderPath = new Label { Text = "Watching: " + _engine.ActiveDownloadsDir, Dock = DockStyle.Bottom, Height = 18, Font = new Font("Consolas", 7.75f), ForeColor = Theme.TextDim, BackColor = Color.Transparent, AutoEllipsis = true };

            _dlHeaderCard.Controls.Add(dlStatsRow);
            _dlHeaderCard.Controls.Add(_lblDlFolderPath);
            _dlHeaderCard.Controls.Add(dlHdrTop);

            _dlListFlow = new SmoothFlowPanel { Dock = DockStyle.Fill, AutoScroll = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Theme.BgWindow, Padding = new Padding(0, 12, 8, 12) };
            _dlListFlow.Resize += delegate
            {
                int targetW = Math.Max(360, _dlListFlow.ClientSize.Width - 24);
                foreach (Control c in _dlListFlow.Controls) c.Width = targetW;
            };

            _downloadsView.Controls.Add(_dlListFlow);
            _downloadsView.Controls.Add(_dlHeaderCard);

            _centerWrap.Controls.Add(_toastBox);
            _centerWrap.Controls.Add(_downloadsView);
            _centerWrap.Controls.Add(_cardFlow);
            _centerWrap.Controls.Add(_dlBanner);
            _centerWrap.Controls.Add(_updBanner);
            _centerWrap.Controls.Add(_filterBar);
            _centerWrap.Controls.Add(_soundDeckWrap);
            _centerWrap.Controls.Add(_topBar);
            _centerWrap.Resize += delegate { _toastBox.Location = new Point(_centerWrap.Width - _toastBox.Width - 22, _centerWrap.Height - _toastBox.Height - 16); };

            _footer = new Panel { Dock = DockStyle.Bottom, Height = 30, BackColor = Theme.BgSidebar, Padding = new Padding(16, 0, 16, 0) };
            _footer.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.BorderSubtle, 1)) e.Graphics.DrawLine(p, 0, 0, _footer.Width, 0);
            };
            _lblStatus = new Label { Text = "Ready — switch between USER SKINS and USER MODS in the top-left sidebar.", Dock = DockStyle.Fill, ForeColor = Theme.TextMuted, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 8.5f) };
            _lblFooterDownloads = new LinkLabel { Text = "↓ Downloads", Dock = DockStyle.Right, Width = 210, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold), LinkColor = Theme.TextPrimary, ActiveLinkColor = Color.White, VisitedLinkColor = Theme.TextPrimary, LinkBehavior = LinkBehavior.HoverUnderline };
            _lblFooterDownloads.Click += delegate { ToggleDownloadsView(!_downloadsOpen); };
            LinkLabel lblVerLink = new LinkLabel { Text = "ThunderDock " + SelfUpdater.CurrentVersion + " • Check Updates", Dock = DockStyle.Right, Width = 190, TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold), LinkColor = Theme.EmeraldSoft, ActiveLinkColor = Color.White, VisitedLinkColor = Theme.EmeraldSoft, LinkBehavior = LinkBehavior.HoverUnderline };
            lblVerLink.Click += delegate { OpenSettings("updates"); };
            _footer.Controls.Add(_lblStatus);
            _footer.Controls.Add(_lblFooterDownloads);
            _footer.Controls.Add(lblVerLink);

            _dlUiTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _dlUiTimer.Tick += delegate { OnDownloadsTimerTick(); };
            _dlUiTimer.Start();
            _dlChangedHandler = delegate
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    try { BeginInvoke((Action)delegate { UpdateDownloadsBadges(); if (_downloadsOpen) RefreshDownloadsView(); }); }
                    catch { }
                }
            };
            DownloadManager.Changed += _dlChangedHandler;

            Controls.Add(_centerWrap);
            Controls.Add(_inspector);
            Controls.Add(_sidebar);
            Controls.Add(_footer);
            Controls.Add(_topStripe);

            DragEnter += delegate(object s, DragEventArgs e) { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            DragDrop += delegate(object s, DragEventArgs e)
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files == null) return;
                // Security: Never execute ThunderDock update binaries dropped into the window; use Settings -> Updates (SHA-256 verified GitHub Releases).
                RunInstallFilesAsync(files, false);
            };

            System.Windows.Forms.Timer dlTimer = new System.Windows.Forms.Timer { Interval = 2500 };
            dlTimer.Tick += delegate
            {
                if (!_engine.Data.Settings.WatchDownloads) return;
                string dlDir = _engine.ActiveDownloadsDir;
                if (!Directory.Exists(dlDir)) return;
                try
                {
                    foreach (string f in Directory.GetFiles(dlDir))
                    {
                        string ext = Path.GetExtension(f).ToLowerInvariant();
                        string name = Path.GetFileName(f);
                        if ((ext == ".zip" || ext == ".cs" || ext == ".7z" || ext == ".rar" || ext == ".blk" || ext == ".bank" || ext == ".csv") && !_seenDownloads.Contains(name))
                        {
                            if (!ModEngine.IsFileReady(f)) continue;
                            _seenDownloads.Add(name);

                            // Security: Never auto-run or auto-update ThunderDock from the Downloads folder
                            if (name.IndexOf("ThunderDock", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                            if (ext == ".cs") continue;
                            _pendingDownload = f;
                            if (_engine.Data.Settings.AutoInstallDownloads)
                            {
                                InstallPendingDownload();
                            }
                            else
                            {
                                string kindLabel = ext == ".bank" ? "Sound Mod" : (ext == ".csv" ? "Localization Mod" : (ext == ".blk" ? "Sight / Mission / Hangar" : "Mod / Skin"));
                                _lblDlBanner.Text = "New " + kindLabel + " in Downloads: " + name;
                                _dlBanner.Visible = true;
                            }
                        }
                    }
                }
                catch { }
            };
            dlTimer.Start();

            Shown += delegate
            {
                if (!string.IsNullOrEmpty(_engine.ActiveWtDir) && Directory.Exists(_engine.ActiveWtDir))
                    AppendSoundLog("✓ Game folder loaded: " + Path.GetFileName(_engine.ActiveWtDir.TrimEnd('\\', '/')));
                else
                    AppendSoundLog("! Select your War Thunder folder to manage sound\\mod & config.blk.");
                AppendSoundLog("ThunderDock Sound Control Deck Ready.");

                if (_engine.Data.Settings.AutoScanOnStart) RunScanAsync(true);
                CheckForUpdatesOnStartupAsync();
            };

            FormClosed += delegate
            {
                dlTimer.Stop();
                _dlUiTimer.Stop();
                if (_dlChangedHandler != null) DownloadManager.Changed -= _dlChangedHandler;
                _toastTimer.Stop();
                                _cardFlow.ClearBitmapCache();
                _inspPic.ClearImage();
            };

            ApplyThemeAndLanguage();
            SwitchWorkspaceMode("skins");
        }

        private void AppendSoundLog(string line)
        {
            if (_txtSoundLog == null || _txtSoundLog.IsDisposed) return;
            string stamp = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + line;
            if (_txtSoundLog.TextLength > 0) _txtSoundLog.AppendText("\r\n");
            _txtSoundLog.AppendText(stamp);
            _txtSoundLog.SelectionStart = _txtSoundLog.TextLength;
            _txtSoundLog.ScrollToCaret();
        }

        private void SwitchServer(string server)
        {
            if (_isBusy) return;
            _engine.SetActiveServer(server);
            _selectedModId = null;
            string srvLabel = _engine.IsDevServer ? "DEV SERVER" : "LIVE SERVER";
            AppendSoundLog("✓ Switched to " + srvLabel + (string.IsNullOrEmpty(_engine.ActiveWtDir) ? " (select Dev folder)" : (": " + _engine.ActiveWtDir)));
            ShowToast("Switched to War Thunder " + srvLabel, _engine.IsDevServer ? Theme.Amber : Theme.Emerald);
            if (!string.IsNullOrEmpty(_engine.ActiveWtDir) && Directory.Exists(_engine.ActiveWtDir))
            {
                try
                {
                    int foundOnSwitch = _engine.ScanExistingMods();
                    if (foundOnSwitch > 0)
                        AppendSoundLog("✓ Auto-detected " + foundOnSwitch + " mod(s) in " + srvLabel);
                }
                catch { }
            }
            UpdateModeUI();
            RefreshAll();
            if (_engine.IsDevServer && (string.IsNullOrEmpty(_engine.ActiveWtDir) || !Directory.Exists(_engine.ActiveWtDir)))
            {
                if (MessageBox.Show(this, "War Thunder DEV Server folder was not auto-detected. Select your WarThunderDev folder now?", "Dev Server Folder", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    ChooseFolder();
            }
        }

        private void SwitchWorkspaceMode(string mode)
        {
            _downloadsOpen = false;
            _selectedFolderFilter = "ALL";
            _workspaceMode = (mode == "mods") ? "mods" : "skins";
            _activeFilter = (_workspaceMode == "skins") ? "userskin" : "sound";
            _stateFilter = "all";
            UpdateModeUI();
            RefreshAll();
        }

        private void FocusModeForMod(ModRecord rec)
        {
            if (rec == null) return;
            if (rec.Type == "userskin")
            {
                _workspaceMode = "skins";
                _activeFilter = "userskin";
            }
            else
            {
                _workspaceMode = "mods";
                _activeFilter = _navBtns.ContainsKey(rec.Type) ? rec.Type : "sound";
            }
            UpdateModeUI();
        }

        private string GetLiveTabForCurrentMode()
        {
            if (_workspaceMode == "skins") return "camouflage";
            if (_activeFilter == "sound") return "sound";
            if (_activeFilter == "usersight") return "sight";
            if (_activeFilter == "usermission") return "mission";
            if (_activeFilter == "hangar") return "location";
            return "sound";
        }

        private void UpdateModeUI()
        {
            bool isSkins = _workspaceMode == "skins";

            _btnModeSkins.NormalBg = isSkins ? Theme.Accent : Color.Transparent;
            _btnModeSkins.HoverBg = isSkins ? Theme.AccentHover : Theme.BgSurface;
            _btnModeSkins.BorderCol = isSkins ? Theme.AccentSoft : Color.Transparent;
            _btnModeSkins.ForeColor = isSkins ? Color.White : Theme.TextMuted;
            _btnModeSkins.Invalidate();

            _btnModeMods.NormalBg = !isSkins ? Theme.Emerald : Color.Transparent;
            _btnModeMods.HoverBg = !isSkins ? Theme.EmeraldHover : Theme.BgSurface;
            _btnModeMods.BorderCol = !isSkins ? Theme.EmeraldSoft : Color.Transparent;
            _btnModeMods.ForeColor = !isSkins ? Color.White : Theme.TextMuted;
            _btnModeMods.Invalidate();

            _lblNavHdr.Text = isSkins ? "USER SKINS MODE" : "USER MODS MODE";
            string srvTag = _engine.IsDevServer ? "[DEV SERVER]" : "[LIVE SERVER]";
            _lblModePill.Text = (isSkins ? "● " + srvTag + "  USER SKINS" : "● " + srvTag + "  USER MODS");
            _lblModePill.ForeColor = _engine.IsDevServer ? Theme.AmberSoft : (isSkins ? Theme.AccentSoft : Theme.EmeraldSoft);

            string[] visibleKeys = isSkins
                ? new string[] { "userskin" }
                : new string[] { "sound", "usersight", "localization", "usermission", "hangar", "all_mods_only" };

            int ny = 30;
            foreach (KeyValuePair<string, SmoothButton> kv in _navBtns)
            {
                bool show = visibleKeys.Contains(kv.Key);
                kv.Value.Visible = show;
                if (show)
                {
                    kv.Value.Location = new Point(0, ny);
                    ny += 37;
                }
            }

            _btnQuickFolder.Text = isSkins ? "Open UserSkins Folder" : "Open / Create sound\\mod";
            _btnQuickFolder.Location = new Point(0, ny + 6);
            _btnDownloads.Location = new Point(0, ny + 46);
            _btnSettings.Location = new Point(0, ny + 86);

            _btnLive.Text = isSkins ? "WT Live Skins" : "WT Live Mods";
            _btnImport.Text = isSkins ? "+ Add Skin" : (_activeFilter == "sound" ? "+ Add Sound" : "+ Add Mod");
            _btnScan.Text = isSkins ? "Scan Skins" : "Scan Mods";

            UpdateSoundDeckLayout();
            UpdateStatePills();
        }

        private void UpdateSoundDeckLayout()
        {
            bool isLoc = (_workspaceMode == "mods" && _activeFilter == "localization");
            bool showDeck = (_workspaceMode == "mods" && (_activeFilter == "sound" || isLoc));
            _soundDeckWrap.Visible = showDeck;
            if (!showDeck) return;
            _soundDeckBody.Visible = _soundDeckExpanded;
            _soundDeckWrap.Height = _soundDeckExpanded ? 236 : 58;
            _btnDeckToggle.Text = _soundDeckExpanded ? "▲ Hide" : "▼ Expand";

            if (isLoc)
            {
                _lblDeckTitle.Text = "⚡ LOCALIZATION CONTROL DECK  •  lang\\ + config.blk";
                _btnSndInstall.Text = "+ Select Localization (.zip / .csv)";
                _btnSndOpenModDir.Text = "Open / Create lang Folder";
                _btnSndOpenSightsDir.Text = "Open UserMissions Folder";
                _btnSndToggleFlag.Text = "Add / Remove testLocalization:b=yes";
                _btnSndVerify.Text = "Verify Localization Ready";
                _btnSndPurge.Text = "Disable testLocalization + Reset";
            }
            else
            {
                _lblDeckTitle.Text = "⚡ SOUND MOD CONTROL DECK  •  sound\\mod + config.blk";
                _btnSndInstall.Text = "+ Select Sound Mod (.zip / .bank)";
                _btnSndOpenModDir.Text = "Open / Create sound\\mod";
                _btnSndOpenSightsDir.Text = "Open UserSights Folder";
                _btnSndToggleFlag.Text = "Add / Remove enable_mod:b=yes";
                _btnSndVerify.Text = "Verify Sound System Ready";
                _btnSndPurge.Text = "Delete All Sound Mods + Reset Config";
            }
        }

        private void OpenGameSubfolder(string relSubfolder)
        {
            try
            {
                string dir = _engine.EnsureSubfolder(relSubfolder);
                Process.Start("explorer.exe", "\"" + dir + "\"");
                AppendSoundLog("✓ Opened folder: " + relSubfolder);
                ShowToast("Opened " + relSubfolder, Theme.Emerald);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "ThunderDock");
            }
        }

        private void ImportSoundModDirect()
        {
            if (string.IsNullOrEmpty(_engine.ActiveWtDir) || !Directory.Exists(_engine.ActiveWtDir))
            {
                MessageBox.Show(this, "Please select your War Thunder folder first.", "ThunderDock");
                ChooseFolder();
                if (string.IsNullOrEmpty(_engine.ActiveWtDir)) return;
            }
            using (OpenFileDialog dlg = new OpenFileDialog
            {
                Title = "Select Sound Mod (.zip, .7z, .rar, or .bank)",
                Multiselect = true,
                Filter = "Sound Mod Files (*.zip;*.7z;*.rar;*.bank)|*.zip;*.7z;*.rar;*.bank|All Files (*.*)|*.*"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                RunInstallFilesAsync(dlg.FileNames, true);
            }
        }

        private void RunCheckConfigBlk()
        {
            if (string.IsNullOrEmpty(_engine.ActiveWtDir) || !Directory.Exists(_engine.ActiveWtDir))
            {
                AppendSoundLog("✗ Game folder not set.");
                return;
            }
            ConfigBlkManager cfg = new ConfigBlkManager(_engine.ActiveWtDir);
            if (!cfg.Exists)
            {
                AppendSoundLog("✗ config.blk not found in " + _engine.ActiveWtDir);
                ShowToast("config.blk not found in War Thunder folder.", Theme.AmberSoft);
                return;
            }
            bool sndOn = cfg.IsSoundEnabled;
            bool locOn = cfg.IsLocalizationEnabled;
            string hgr = cfg.ActiveHangarBlk;
            AppendSoundLog("✓ config.blk (" + (cfg.IsReadOnly ? "Read-Only" : "Writable") + "): sound=" + (sndOn ? "ON" : "OFF") + " | testLocalization=" + (locOn ? "ON" : "OFF") + (string.IsNullOrEmpty(hgr) ? "" : (" | hangar=" + hgr)));
            if (_activeFilter == "localization")
                ShowToast(locOn ? "config.blk: testLocalization:b=yes is ON" : "config.blk: testLocalization:b=yes is OFF", locOn ? Theme.Emerald : Theme.AmberSoft);
            else
                ShowToast(sndOn ? "config.blk: enable_mod:b=yes is ON" : "config.blk: enable_mod:b=yes is OFF", sndOn ? Theme.Emerald : Theme.AmberSoft);
            RefreshAll();
        }

        private void ImportLocalizationDirect()
        {
            if (string.IsNullOrEmpty(_engine.ActiveWtDir) || !Directory.Exists(_engine.ActiveWtDir))
            {
                MessageBox.Show(this, "Please select your War Thunder folder first.", "ThunderDock");
                ChooseFolder();
                if (string.IsNullOrEmpty(_engine.ActiveWtDir)) return;
            }
            using (OpenFileDialog dlg = new OpenFileDialog
            {
                Title = "Select Localization Mod (.zip, .7z, .rar, or .csv)",
                Multiselect = true,
                Filter = "Localization Files (*.zip;*.7z;*.rar;*.csv)|*.zip;*.7z;*.rar;*.csv|All Files (*.*)|*.*"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                RunInstallFilesAsync(dlg.FileNames, false);
            }
        }

        private void RunToggleLocalizationConfigFlag()
        {
            if (string.IsNullOrEmpty(_engine.ActiveWtDir) || !Directory.Exists(_engine.ActiveWtDir))
            {
                AppendSoundLog("✗ Game folder not set.");
                return;
            }
            ConfigBlkManager cfg = new ConfigBlkManager(_engine.ActiveWtDir);
            if (!cfg.Exists)
            {
                AppendSoundLog("✗ config.blk not found.");
                MessageBox.Show(this, "config.blk was not found in your War Thunder folder.", "ThunderDock");
                return;
            }
            bool nowOn = cfg.ToggleLocalizationEnabled();
            AppendSoundLog(nowOn ? "✓ Set debug{ testLocalization:b=yes } in config.blk." : "○ Set debug{ testLocalization:b=no } in config.blk.");
            ShowToast(nowOn ? "Enabled testLocalization:b=yes in config.blk!" : "Disabled testLocalization in config.blk.", nowOn ? Theme.Emerald : Theme.Accent);
            RefreshAll();
        }

        private void RunVerifyLocalizationSystem()
        {
            if (_isBusy) return;
            _isBusy = true;
            _lblStatus.Text = "Verifying localization system...";
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ready = false;
                List<string> report;
                try { report = _engine.VerifyLocalizationSystem(out ready); }
                catch (Exception ex) { report = new List<string> { "✗ Error: " + ex.Message }; }
                if (IsDisposed) { _isBusy = false; return; }
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        _isBusy = false;
                        foreach (string line in report) AppendSoundLog(line);
                        ShowToast(ready ? "Localization system READY!" : "Localization needs attention — see Activity Log.", ready ? Theme.Emerald : Theme.AmberSoft);
                        RefreshAll();
                    });
                }
                catch { _isBusy = false; }
            });
        }

        private void RunResetLocalizationFlag()
        {
            if (string.IsNullOrEmpty(_engine.ActiveWtDir) || !Directory.Exists(_engine.ActiveWtDir)) return;
            ConfigBlkManager cfg = new ConfigBlkManager(_engine.ActiveWtDir);
            if (cfg.Exists) cfg.SetLocalizationEnabled(false);
            AppendSoundLog("○ Reset debug{ testLocalization:b=no } in config.blk.");
            ShowToast("Reset testLocalization:b=no in config.blk.", Theme.Accent);
            RefreshAll();
        }

        private void RunToggleSoundConfigFlag()
        {
            if (string.IsNullOrEmpty(_engine.ActiveWtDir) || !Directory.Exists(_engine.ActiveWtDir))
            {
                AppendSoundLog("✗ Game folder not set.");
                return;
            }
            ConfigBlkManager cfg = new ConfigBlkManager(_engine.ActiveWtDir);
            if (!cfg.Exists)
            {
                AppendSoundLog("✗ config.blk not found.");
                MessageBox.Show(this, "config.blk was not found in your War Thunder folder.", "ThunderDock");
                return;
            }
            bool nowOn = cfg.ToggleSoundEnabled();
            AppendSoundLog(nowOn ? "✓ Added enable_mod:b=yes to sound{} in config.blk." : "○ Removed enable_mod:b=yes from sound{} in config.blk.");
            ShowToast(nowOn ? "Added enable_mod:b=yes to config.blk!" : "Removed enable_mod:b=yes from config.blk.", nowOn ? Theme.Emerald : Theme.Accent);
            RefreshAll();
        }

        private void RunScanAsync(bool silentIfNone)
        {
            if (_isBusy) return;
            _isBusy = true;
            _lblStatus.Text = "Scanning War Thunder folders & fingerprinting mods...";
            ThreadPool.QueueUserWorkItem(delegate
            {
                int n = 0;
                string err = null;
                try { n = _engine.ScanExistingMods(); }
                catch (Exception ex) { err = ex.Message; }
                if (IsDisposed) { _isBusy = false; return; }
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        _isBusy = false;
                        if (err != null)
                        {
                            ShowToast("Scan error: " + err, Theme.AmberSoft);
                            return;
                        }
                        if (n > 0)
                        {
                            AppendSoundLog("✓ Scanned game folders: imported " + n + " item(s).");
                            ShowToast("Imported " + n + " existing item(s)!", Theme.Emerald);
                        }
                        else if (!silentIfNone)
                        {
                            ShowToast("All existing skins, sights, missions, sounds & lang mods are up to date.", Theme.Accent);
                        }
                        RefreshAll();
                    });
                }
                catch { _isBusy = false; }
            });
        }

        private void RunInstallFilesAsync(string[] filePaths, bool ensureSoundFlag)
        {
            if (filePaths == null || filePaths.Length == 0 || _isBusy) return;
            _isBusy = true;
            _lblStatus.Text = "Installing " + filePaths.Length + " mod package(s) — please wait...";
            ThreadPool.QueueUserWorkItem(delegate
            {
                int count = 0;
                ModRecord last = null;
                List<string> logs = new List<string>();
                List<string> errors = new List<string>();
                foreach (string f in filePaths)
                {
                    try
                    {
                        ModRecord rec = _engine.InstallFromSource(f, null, null, "", "");
                        try
                        {
                            string dlDir = _engine.ActiveDownloadsDir;
                            if (!string.IsNullOrEmpty(dlDir) && f.StartsWith(dlDir, StringComparison.OrdinalIgnoreCase) && !IsDisposed && IsHandleCreated)
                            {
                                string installedPath = f;
                                BeginInvoke((Action)delegate { MarkDownloadFileInstalled(installedPath); });
                            }
                        }
                        catch { }
                        last = rec;
                        count++;
                        if (rec.Type == "sound")
                        {
                            logs.Add("✓ Installed '" + rec.Name + "' (" + rec.Files.Count + " files into sound\\mod)");
                            if (ensureSoundFlag && !string.IsNullOrEmpty(_engine.ActiveWtDir))
                            {
                                ConfigBlkManager cfg = new ConfigBlkManager(_engine.ActiveWtDir);
                                if (cfg.Exists) { cfg.SetSoundEnabled(true); logs.Add("✓ Ensured enable_mod:b=yes inside config.blk"); }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        errors.Add(Path.GetFileName(f) + ": " + ex.Message);
                    }
                }
                if (IsDisposed) { _isBusy = false; return; }
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        _isBusy = false;
                        foreach (string l in logs) AppendSoundLog(l);
                        foreach (string e in errors) AppendSoundLog("✗ " + e);
                        if (errors.Count > 0) MessageBox.Show(this, string.Join("\r\n", errors.ToArray()), "ThunderDock");
                        if (count > 0 && last != null)
                        {
                            _selectedModId = last.Id;
                            FocusModeForMod(last);
                            ShowToast("Installed " + count + " mod(s)!", Theme.Emerald);
                        }
                        RefreshAll();
                    });
                }
                catch { _isBusy = false; }
            });
        }

        private void RunVerifySoundSystem()
        {
            if (_isBusy) return;
            _isBusy = true;
            _lblStatus.Text = "Verifying sound system & fingerprinting installed mods...";
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ready = false;
                List<string> report = new List<string>();
                try { report = _engine.VerifySoundSystem(out ready); }
                catch (Exception ex) { report.Add("✗ Verification error: " + ex.Message); }
                if (IsDisposed) { _isBusy = false; return; }
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        _isBusy = false;
                        foreach (string line in report) AppendSoundLog(line);
                        ShowToast(ready ? "Sound Mod System is READY!" : "Sound System check found issues — see log.", ready ? Theme.Emerald : Theme.AmberSoft);
                        RefreshAll();
                    });
                }
                catch { _isBusy = false; }
            });
        }

        private void RunPurgeAllSoundMods()
        {
            if (string.IsNullOrEmpty(_engine.ActiveWtDir) || !Directory.Exists(_engine.ActiveWtDir))
            {
                AppendSoundLog("✗ Game folder not set.");
                return;
            }
            if (MessageBox.Show(this,
                "This will delete ALL files inside sound\\mod, remove all tracked Sound Mods from ThunderDock, and remove enable_mod:b=yes from config.blk.\r\n\r\nYour UserSkins will NOT be touched. Continue?",
                "Delete All Sound Mods & Reset Config",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes) return;

            try
            {
                int count = _engine.PurgeAllSoundModsAndConfig();
                _selectedModId = null;
                AppendSoundLog("✓ Purged " + count + " file(s) from sound\\mod and removed enable_mod:b=yes from config.blk.");
                ShowToast("Cleared all sound mods & reset config.blk!", Theme.Accent);
                RefreshAll();
            }
            catch (Exception ex)
            {
                AppendSoundLog("✗ Purge failed: " + ex.Message);
                MessageBox.Show(this, ex.Message, "ThunderDock");
            }
        }

        private void SeedSeenDownloads()
        {
            _seenDownloads.Clear();
            string dlDir = _engine.ActiveDownloadsDir;
            if (Directory.Exists(dlDir))
            {
                try
                {
                    foreach (string f in Directory.GetFiles(dlDir))
                        _seenDownloads.Add(Path.GetFileName(f));
                }
                catch { }
            }
        }

        private void CheckForUpdatesOnStartupAsync()
        {
            string updateUrl = _engine.Data.Settings.UpdateUrl;
            bool checkOnline = _engine.Data.Settings.AutoCheckUpdates;

            ThreadPool.QueueUserWorkItem(delegate
            {
                // Security: Only check official GitHub Releases (never scan Downloads folder for updates)
                if (checkOnline)
                {
                    SelfUpdater.UpdateInfo onlineUpd = SelfUpdater.CheckOnlineUpdate(updateUrl);
                    if (onlineUpd != null && !IsDisposed)
                        BeginInvoke((Action)delegate { OfferOrAutoApplyUpdate(onlineUpd); });
                }

                // 3. v5.6: Auto-check installed mods for bugged/missing files and WT Live updates
                RunModHealthAndUpdateCheckWorker();
            });
        }

        private void RunModHealthAndUpdateCheckWorker()
        {
            bool checkHealth = _engine.Data.Settings.AutoCheckModHealth;
            bool checkUpdates = _engine.Data.Settings.AutoCheckModUpdates;
            if (!checkHealth && !checkUpdates) return;

            int buggedCount = 0;
            int updatesCount = 0;
            try
            {
                if (checkHealth)
                    buggedCount = _engine.VerifyAllModsHealth();

                if (checkUpdates)
                {
                    List<ModRecord> liveMods = _engine.ActiveMods
                        .Where(m => !string.IsNullOrEmpty(m.WtLiveId) || (!string.IsNullOrEmpty(m.WtLiveUrl) && m.WtLiveUrl.Contains("live.warthunder.com/post/")))
                        .Take(25)
                        .ToList();
                    foreach (ModRecord m in liveMods)
                    {
                        try
                        {
                            string dlUrl;
                            if (WTLiveClient.CheckModPostUpdate(m, out dlUrl))
                                updatesCount++;
                            Thread.Sleep(200);
                        }
                        catch { }
                    }
                    _engine.Save();
                }

                if ((buggedCount > 0 || updatesCount > 0) && !IsDisposed && IsHandleCreated)
                {
                    BeginInvoke((Action)delegate
                    {
                        if (IsDisposed) return;
                        List<string> parts = new List<string>();
                        if (buggedCount > 0) parts.Add(buggedCount + " bugged mod" + (buggedCount == 1 ? "" : "s"));
                        if (updatesCount > 0) parts.Add(updatesCount + " mod update" + (updatesCount == 1 ? "" : "s"));
                        UpdateHealthButtonBadge();
                        ShowToast("Found " + string.Join(" & ", parts.ToArray()) + " — click 'Scan Health' to see exact files", buggedCount > 0 ? Theme.AmberSoft : Theme.Emerald);
                        RefreshGrid();
                        RefreshInspector();
                    });
                }
            }
            catch { }
        }

        private void UpdateHealthButtonBadge()
        {
            int bugged = _engine.ActiveMods.Count(m => string.Equals(m.HealthStatus, "bugged", StringComparison.OrdinalIgnoreCase));
            if (bugged > 0)
            {
                _btnHealth.Text = "Health (" + bugged + ")";
                _btnHealth.BorderCol = Theme.AmberSoft;
                _btnHealth.ForeColor = Theme.AmberSoft;
            }
            else
            {
                _btnHealth.Text = "Scan Health";
                _btnHealth.BorderCol = Theme.BorderSubtle;
                _btnHealth.ForeColor = Theme.TextPrimary;
            }
            _btnHealth.Invalidate();
        }

        private void JumpToMod(ModRecord mod)
        {
            if (mod == null) return;
            _downloadsOpen = false;
            _selectedFolderFilter = "ALL";
            _stateFilter = "all";
            _searchBox.Inner.Text = "";
            _selectedModId = mod.Id;
            FocusModeForMod(mod);
            RefreshAll();
        }

        private void OpenHealthScannerDialog()
        {
            using (ModHealthDialog dlg = new ModHealthDialog(
                _engine,
                delegate(ModRecord target) { JumpToMod(target); },
                delegate(ModRecord target) { JumpToMod(target); ReinstallSelectedMod(); }))
            {
                dlg.ShowDialog(this);
            }
            UpdateHealthButtonBadge();
            RefreshGrid();
            RefreshInspector();
        }

        private void ReinstallSelectedMod()
        {
            if (string.IsNullOrEmpty(_selectedModId)) return;
            ModRecord mod = _engine.ActiveMods.FirstOrDefault(m => m.Id == _selectedModId);
            if (mod == null) return;

            string dlUrl = !string.IsNullOrEmpty(mod.LatestDownloadUrl) ? mod.LatestDownloadUrl : mod.SourceDownloadUrl;
            bool hasWtLive = !string.IsNullOrEmpty(mod.WtLiveId) || (!string.IsNullOrEmpty(mod.WtLiveUrl) && mod.WtLiveUrl.Contains("live.warthunder.com/post/"));

            if (!string.IsNullOrEmpty(dlUrl) || hasWtLive)
            {
                _btnReinstall.Enabled = false;
                _btnReinstall.Text = "Downloading...";
                ShowToast("Downloading fresh copy of " + mod.Name + "...", Theme.Emerald);

                ModRecord targetMod = mod;
                string initialDlUrl = dlUrl;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    DownloadEntry dlEntry = null;
                    try
                    {
                        string resolvedUrl = initialDlUrl;
                        string postUrl = WTLiveClient.NormalizePostUrlForBrowser(targetMod.WtLiveUrl, targetMod.WtLiveId, "", targetMod.Name);
                        if (string.IsNullOrEmpty(resolvedUrl))
                        {
                            LivePost probe = new LivePost { Id = targetMod.WtLiveId ?? "", PostUrl = postUrl };
                            resolvedUrl = WTLiveClient.ResolveDownloadUrl(probe);
                        }

                        if (string.IsNullOrEmpty(resolvedUrl))
                        {
                            if (!IsDisposed && IsHandleCreated)
                            {
                                BeginInvoke((Action)delegate
                                {
                                    _btnReinstall.Enabled = true;
                                    RefreshInspector();
                                    if (MessageBox.Show(this,
                                        "This WT Live mod uses an external download link (like Google Drive/Mega).\r\n\r\nOpen the WT Live post to re-download it, or pick a local archive file?",
                                        "Reinstall Mod", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                                    {
                                        BrowserHelper.OpenUrl(postUrl, _engine.Data.Settings.PreferredBrowser);
                                    }
                                    ReinstallModFromLocalPicker(targetMod);
                                });
                            }
                            return;
                        }

                        string archivePath = Path.Combine(ModEngine.StagingDir, "reinst_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".zip");
                        dlEntry = DownloadManager.StartEntry(targetMod.Name + " (Reinstall)", targetMod.Type, "WT Live", 0, postUrl, archivePath);
                        WTLiveClient.DownloadFileWithProgress(resolvedUrl, postUrl, archivePath, 0, delegate(long recv, long tot, int pct)
                        {
                            DownloadManager.UpdateProgress(dlEntry.Id, "Downloading", recv, tot, pct);
                        });
                        DownloadManager.UpdateProgress(dlEntry.Id, "Installing", 0, 0, 100);

                        ModRecord fresh = _engine.ReinstallModFromSource(targetMod, archivePath, resolvedUrl);
                        DownloadManager.MarkCompleted(dlEntry.Id, fresh);
                        try { if (File.Exists(archivePath)) File.Delete(archivePath); } catch { }

                        if (!IsDisposed && IsHandleCreated)
                        {
                            BeginInvoke((Action)delegate
                            {
                                _selectedModId = fresh.Id;
                                if (fresh.Type == "sound") AppendSoundLog("↻ Reinstalled sound mod: " + fresh.Name);
                                ShowToast("✓ Reinstalled " + fresh.Name + " cleanly!", Theme.Emerald);
                                RefreshAll();
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        if (dlEntry != null) DownloadManager.MarkFailed(dlEntry.Id, ex.Message);
                        if (!IsDisposed && IsHandleCreated)
                        {
                            BeginInvoke((Action)delegate
                            {
                                _btnReinstall.Enabled = true;
                                RefreshInspector();
                                MessageBox.Show(this, "Could not auto-reinstall \'" + targetMod.Name + "\':\r\n\r\n" + ex.Message, "ThunderDock Reinstall", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            });
                        }
                    }
                });
                return;
            }

            if (!string.IsNullOrEmpty(mod.SourceArchivePath) && File.Exists(mod.SourceArchivePath))
            {
                if (MessageBox.Show(this,
                    "Reinstall \'" + mod.Name + "\' from its original archive?\r\n\r\n" + mod.SourceArchivePath,
                    "Reinstall Mod", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    try
                    {
                        ModRecord fresh = _engine.ReinstallModFromSource(mod, mod.SourceArchivePath, "");
                        _selectedModId = fresh.Id;
                        if (fresh.Type == "sound") AppendSoundLog("↻ Reinstalled sound mod: " + fresh.Name);
                        ShowToast("✓ Reinstalled " + fresh.Name + " cleanly!", Theme.Emerald);
                        RefreshAll();
                        return;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, ex.Message, "ThunderDock Reinstall", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }

            ReinstallModFromLocalPicker(mod);
        }

        private void ReinstallModFromLocalPicker(ModRecord mod)
        {
            if (mod == null) return;
            using (OpenFileDialog dlg = new OpenFileDialog
            {
                Title = "Select Archive to Reinstall '" + mod.Name + "'",
                Filter = "Mod Archives (*.zip;*.7z;*.rar;*.blk;*.bank;*.csv)|*.zip;*.7z;*.rar;*.blk;*.bank;*.csv|All Files (*.*)|*.*"
            })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        ModRecord fresh = _engine.ReinstallModFromSource(mod, dlg.FileName, "");
                        _selectedModId = fresh.Id;
                        if (fresh.Type == "sound") AppendSoundLog("↻ Reinstalled sound mod: " + fresh.Name);
                        ShowToast("✓ Reinstalled " + fresh.Name + " cleanly!", Theme.Emerald);
                        RefreshAll();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, ex.Message, "ThunderDock Reinstall", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
        }

        private void OfferOrAutoApplyUpdate(SelfUpdater.UpdateInfo info)
        {
            if (info == null || _updApplying) return;
            if (!string.IsNullOrEmpty(info.Version) && _dismissedUpdates.Contains(info.Version))
                return;

            _pendingUpdate = info;
            _lblUpdBanner.Text = "⚡ Official GitHub Release available: " + info.Version + " (SHA-256 verified • current: " + SelfUpdater.CurrentVersion + ")";
            _btnUpdNow.Text = "Verify & Update";
            _btnUpdCancel.Text = "Later";
            _updBanner.Visible = true;
            ShowToast("ThunderDock " + info.Version + " available on GitHub Releases!", Theme.Emerald);
        }

        private void TriggerPendingUpdateNow()
        {
            if (_pendingUpdate == null || _updApplying) return;
            _updApplying = true;
            _btnUpdNow.Enabled = false;
            _btnUpdCancel.Enabled = false;
            _lblUpdBanner.Text = "⚡ Downloading & verifying SHA-256 for " + _pendingUpdate.Version + "...";
            SelfUpdater.UpdateInfo target = _pendingUpdate;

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
                            _updApplying = false;
                            _btnUpdNow.Enabled = true;
                            _btnUpdCancel.Enabled = true;
                            _updBanner.Visible = false;
                            MessageBox.Show(this, "Auto-update failed: " + ex.Message, "ThunderDock Update");
                        });
                    }
                }
            });
        }

        private void InstallPendingDownload()
        {
            if (string.IsNullOrEmpty(_pendingDownload) || !File.Exists(_pendingDownload)) return;
            if (!ModEngine.IsFileReady(_pendingDownload))
            {
                ShowToast("File is still finishing downloading — try again in a second.", Theme.AmberSoft);
                return;
            }
            string srcFile = _pendingDownload;
            long srcSize = 0;
            try { srcSize = new FileInfo(srcFile).Length; } catch { }
            DownloadEntry dlEntry = DownloadManager.StartEntry(Path.GetFileNameWithoutExtension(srcFile), "userskin", "Browser Download", srcSize, "", srcFile);
            DownloadManager.UpdateProgress(dlEntry.Id, "Installing", srcSize, srcSize, 90);
            try
            {
                ModRecord rec = _engine.InstallFromSource(srcFile, null, null, "", "");
                DownloadManager.MarkCompleted(dlEntry.Id, rec);
                MarkDownloadFileInstalled(srcFile);
                _pendingDownload = null;
                _selectedModId = rec.Id;
                _dlBanner.Visible = false;
                FocusModeForMod(rec);
                if (rec.Type == "sound" || rec.Type == "localization") AppendSoundLog("✓ Installed " + Theme.GetTypeLabel(rec.Type) + " from Downloads: " + rec.Name);
                ShowToast("Installed '" + rec.Name + "' from Downloads!", Theme.Emerald);
                RefreshAll();
            }
            catch (Exception ex)
            {
                DownloadManager.MarkFailed(dlEntry.Id, ex.Message);
                MessageBox.Show(this, ex.Message, "ThunderDock");
            }
        }

        private void OpenSettings(string initialTab)
        {
            using (SettingsDialog dlg = new SettingsDialog(_engine, delegate
            {
                ApplyThemeAndLanguage();
                RefreshAll();
            }, initialTab))
            {
                dlg.ShowDialog(this);
            }
        }

        private void OpenSettings() { OpenSettings(null); }

        private void ApplyThemeAndLanguage()
        {
            NativeWin.ApplyDarkTitleBar(this, Theme.BgSidebar);
            BackColor = Theme.BgWindow;
            _topStripe.Invalidate();
            _sidebar.BackColor = Theme.BgSidebar;
            _brandPanel.BackColor = Theme.BgSidebar;
            _modeSwitchBox.FillColor = Theme.BgInput;
            _modeSwitchBox.BorderColor = Theme.BorderSubtle;
            _navWrap.BackColor = Theme.BgSidebar;
            _inspector.BackColor = Theme.BgSidebar;
            _centerWrap.BackColor = Theme.BgWindow;
            _topBar.BackColor = Theme.BgWindow;
            _soundDeckWrap.BackColor = Theme.BgWindow;
            _soundDeck.FillColor = Theme.BgSidebar;
            _soundDeck.BorderColor = Theme.BorderSubtle;
            _txtSoundLog.BackColor = Theme.BgInput;
            _txtSoundLog.ForeColor = Theme.TextMuted;
            _lblDeckTitle.ForeColor = Theme.AccentSoft;
            _filterBar.BackColor = Theme.BgWindow;
            _cardFlow.BackColor = Theme.BgWindow;
            _footer.BackColor = Theme.BgSidebar;
            _cfgCard.FillColor = Theme.BgInput;
            _cfgCard.BorderColor = Theme.BorderSubtle;
            _picWrap.FillColor = Theme.BgInput;
            _picWrap.BorderColor = Theme.BorderSubtle;
            _inspFiles.BackColor = Theme.BgInput;
            _toastBox.FillColor = Theme.BgSidebar;
            _dlBanner.FillColor = Theme.BgSelected;
            _dlBanner.BorderColor = Theme.Accent;
            _searchBox.RefreshTheme(I18n.T("search_mods"));

            _lblSubtitle.Text = I18n.T("subtitle");
            _lblSubtitle.ForeColor = Theme.AccentSoft;
            _lblCfgHdr.Text = I18n.T("wt_status");
            _lblFilesHdr.Text = I18n.T("installed_files");

            _btnSettings.Text = "⚙  " + I18n.T("settings");
            _btnSettings.NormalBg = Theme.BgSurface; _btnSettings.HoverBg = Theme.BgSurfaceHov; _btnSettings.BorderCol = Theme.BorderSubtle;
            _downloadsView.BackColor = Theme.BgWindow;
            _dlHeaderCard.FillColor = Theme.BgSidebar;
            _dlHeaderCard.BorderColor = Theme.BorderSubtle;
            _dlGraphBox.BackColor = Theme.BgInput;
            _dlListFlow.BackColor = Theme.BgWindow;
            _btnQuickFolder.NormalBg = Theme.BgSurface; _btnQuickFolder.HoverBg = Theme.BgSurfaceHov; _btnQuickFolder.BorderCol = Theme.BorderSubtle;

            _btnFolder.Text = I18n.T("change_folder");
            _btnFolder.NormalBg = Theme.BgSurface; _btnFolder.HoverBg = Theme.BgSurfaceHov; _btnFolder.BorderCol = Theme.BorderSubtle;
            _btnRestore.Text = I18n.T("restore_cfg");
            _btnRestore.NormalBg = Theme.BgSurface; _btnRestore.HoverBg = Theme.BgSurfaceHov; _btnRestore.BorderCol = Theme.BorderSubtle;

            _btnLaunch.Text = I18n.T("play_wt");
            _btnLive.NormalBg = Theme.Accent; _btnLive.HoverBg = Theme.AccentHover; _btnLive.BorderCol = Theme.AccentSoft;
            _btnImport.NormalBg = Theme.BgSurface; _btnImport.HoverBg = Theme.BgSurfaceHov; _btnImport.BorderCol = Theme.BorderSubtle;
            _btnScan.NormalBg = Theme.BgSurface; _btnScan.HoverBg = Theme.BgSurfaceHov; _btnScan.BorderCol = Theme.BorderSubtle;
            _btnHealth.NormalBg = Theme.BgSurface; _btnHealth.HoverBg = Theme.BgSurfaceHov; UpdateHealthButtonBadge();

            _btnSndInstall.NormalBg = Theme.Accent; _btnSndInstall.HoverBg = Theme.AccentHover; _btnSndInstall.BorderCol = Theme.AccentSoft;
            foreach (SmoothButton b in new SmoothButton[] { _btnSndOpenModDir, _btnSndOpenSightsDir, _btnSndCheckCfg, _btnSndToggleFlag, _btnDeckToggle })
            {
                b.NormalBg = Theme.BgSurface; b.HoverBg = Theme.BgSurfaceHov; b.BorderCol = Theme.BorderSubtle;
            }

            _btnStateAll.Text = I18n.T("filter_all");
            _btnStateOn.Text = I18n.T("filter_on");
            _btnStateOff.Text = I18n.T("filter_off");
            _btnVanilla.NormalBg = Theme.BgSurface; _btnVanilla.HoverBg = Theme.BgSurfaceHov; _btnVanilla.BorderCol = Theme.BorderSubtle;

            _btnRename.Text = I18n.T("rename");
            _btnSetImg.Text = I18n.T("set_picture");
            _btnOpenDir.Text = I18n.T("open_folder");
            _btnOpenLive.Text = I18n.T("wt_live_post");
            _btnRemove.Text = I18n.T("remove_mod");
            foreach (SmoothButton b in new SmoothButton[] { _btnRename, _btnSetImg, _btnOpenDir, _btnOpenLive })
            {
                b.NormalBg = Theme.BgSurface; b.HoverBg = Theme.BgSurfaceHov; b.BorderCol = Theme.BorderSubtle;
            }

            _lblFilesHdr.Visible = _engine.Data.Settings.ShowInspectorFiles;
            _inspFiles.Visible = _engine.Data.Settings.ShowInspectorFiles;

            UpdateModeUI();
            Invalidate(true);
        }

        private void ShowToast(string msg, Color borderAccent)
        {
            _lblStatus.Text = msg;
            _toastLabel.Text = msg;
            _toastBox.BorderColor = borderAccent;
            _toastBox.Location = new Point(_toastBox.Parent.Width - _toastBox.Width - 22, _toastBox.Parent.Height - _toastBox.Height - 16);
            _toastBox.BringToFront();
            _toastBox.Visible = true;
            _toastBox.Invalidate();
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        private void UpdateStatePills()
        {
            SetFilterPill(_btnStateAll, _stateFilter == "all");
            SetFilterPill(_btnStateOn,  _stateFilter == "on");
            SetFilterPill(_btnStateOff, _stateFilter == "off");
        }

        private static void SetFilterPill(SmoothButton b, bool active)
        {
            b.NormalBg = active ? Theme.BgSelected : Theme.BgSurface;
            b.BorderCol = active ? Theme.Accent : Theme.BorderSubtle;
            b.ForeColor = active ? Theme.AccentSoft : Theme.TextMuted;
            b.Invalidate();
        }

        private void OpenLiveBrowser(string initialType)
        {
            if (string.IsNullOrEmpty(_engine.ActiveWtDir) || !Directory.Exists(_engine.ActiveWtDir))
            {
                MessageBox.Show(this, "Please select your War Thunder folder first.", "ThunderDock", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ChooseFolder();
                if (string.IsNullOrEmpty(_engine.ActiveWtDir)) return;
            }
            using (WTLiveDialog dlg = new WTLiveDialog(_engine, initialType, delegate(ModRecord rec)
            {
                _selectedModId = rec.Id;
                FocusModeForMod(rec);
                if (rec.Type == "sound") AppendSoundLog("✓ Installed from WT Live: " + rec.Name);
                ShowToast("Installed '" + rec.Name + "' from WT Live!", Theme.Emerald);
                RefreshAll();
            }))
            {
                dlg.ShowDialog(this);
            }
        }

        private void ToggleDownloadsView(bool open)
        {
            _downloadsOpen = open;
            _downloadsView.Visible = open;
            _cardFlow.Visible = !open;
            _filterBar.Visible = !open;
            _soundDeckWrap.Visible = !open && (_workspaceMode == "mods" && (_activeFilter == "sound" || _activeFilter == "localization"));

            _btnDownloads.ShowActiveBar = open;
            _btnDownloads.NormalBg = open ? Theme.BgSelected : Theme.BgSurface;
            _btnDownloads.BorderCol = open ? Theme.Emerald : Theme.BorderSubtle;
            _btnDownloads.ForeColor = open ? Theme.EmeraldSoft : Theme.TextPrimary;
            _btnDownloads.Invalidate();

            if (open)
            {
                _lblHeading.Text = "Downloads";
                _lblSubHeading.Text = "Live WT Live & Browser Download Queue  •  Steam-Style Manager";
                _downloadsView.BringToFront();
                _toastBox.BringToFront();
                RefreshDownloadsView();
            }
            else
            {
                RefreshAll();
            }
        }

        private void RefreshDownloadsFolderCache(bool force)
        {
            if (!force && (DateTime.Now - _lastDlDirScanTime).TotalSeconds < 2.8) return;
            _lastDlDirScanTime = DateTime.Now;
            _cachedBrowserTempFiles.Clear();
            _cachedReadyModFiles.Clear();

            string dlDir = _engine.ActiveDownloadsDir;
            if (string.IsNullOrEmpty(dlDir) || !Directory.Exists(dlDir)) return;
            try
            {
                DateTime cutoff = DateTime.Now.AddDays(-14);
                foreach (string f in Directory.GetFiles(dlDir))
                {
                    string name = Path.GetFileName(f);
                    if (BrowserHelper.IsBrowserTempDownload(name))
                    {
                        try { _cachedBrowserTempFiles.Add(new FileInfo(f)); }
                        catch { }
                        continue;
                    }
                    string ext = Path.GetExtension(f).ToLowerInvariant();
                    if (ext != ".zip" && ext != ".7z" && ext != ".rar" && ext != ".blk" && ext != ".bank" && ext != ".csv") continue;
                    if (name.IndexOf("ThunderDock", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    if (IsDownloadFileAlreadyInstalled(name)) continue;
                    try
                    {
                        FileInfo fi = new FileInfo(f);
                        if (fi.LastWriteTime >= cutoff && fi.Length > 0) _cachedReadyModFiles.Add(fi);
                    }
                    catch { }
                }
                _cachedReadyModFiles.Sort(delegate(FileInfo a, FileInfo b) { return b.LastWriteTime.CompareTo(a.LastWriteTime); });
                if (_cachedReadyModFiles.Count > 12) _cachedReadyModFiles.RemoveRange(12, _cachedReadyModFiles.Count - 12);
            }
            catch { }
        }

        private List<FileInfo> GetBrowserTempDownloadFiles()
        {
            RefreshDownloadsFolderCache(false);
            return new List<FileInfo>(_cachedBrowserTempFiles);
        }

        private bool IsDownloadFileAlreadyInstalled(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return false;
            List<string> done = _engine.Data.Settings.InstalledDownloadFiles;
            if (done == null) return false;
            for (int i = 0; i < done.Count; i++)
            {
                if (string.Equals(done[i], fileName, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private void MarkDownloadFileInstalled(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return;
            string name = Path.GetFileName(filePath);
            if (string.IsNullOrEmpty(name)) return;
            if (_engine.Data.Settings.InstalledDownloadFiles == null)
                _engine.Data.Settings.InstalledDownloadFiles = new List<string>();
            if (!IsDownloadFileAlreadyInstalled(name))
            {
                _engine.Data.Settings.InstalledDownloadFiles.Add(name);
                if (_engine.Data.Settings.InstalledDownloadFiles.Count > 200)
                    _engine.Data.Settings.InstalledDownloadFiles.RemoveRange(0, _engine.Data.Settings.InstalledDownloadFiles.Count - 200);
                _engine.Save();
                _lastDlDirScanTime = DateTime.MinValue;
            }
        }

        private List<FileInfo> GetReadyBrowserModFiles()
        {
            RefreshDownloadsFolderCache(false);
            return new List<FileInfo>(_cachedReadyModFiles);
        }

        private void OnDownloadsTimerTick()
        {
            RefreshDownloadsFolderCache(_downloadsOpen && (_cachedBrowserTempFiles.Count > 0));
            double extraBrowserBps = 0;
            HashSet<string> activeTempPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (FileInfo tf in _cachedBrowserTempFiles)
            {
                activeTempPaths.Add(tf.FullName);
                long curLen = 0;
                try { tf.Refresh(); curLen = tf.Length; } catch { }
                long prev;
                if (_prevBrowserTempSizes.TryGetValue(tf.FullName, out prev) && curLen > prev)
                    extraBrowserBps += (curLen - prev);
                _prevBrowserTempSizes[tf.FullName] = curLen;
            }
            // Prune finished browser temp files from speed tracker
            if (_prevBrowserTempSizes.Count > activeTempPaths.Count)
            {
                List<string> stale = _prevBrowserTempSizes.Keys.Where(k => !activeTempPaths.Contains(k)).ToList();
                foreach (string sk in stale) _prevBrowserTempSizes.Remove(sk);
            }

            DownloadManager.SampleCurrentSpeed(extraBrowserBps);
            UpdateDownloadsBadges();

            if (_downloadsOpen)
            {
                double curBps, peakBps;
                long totB;
                DownloadManager.GetSpeedHistory(out curBps, out peakBps, out totB);
                curBps += extraBrowserBps;
                _lblDlCurSpeed.Text = "CURRENT:  " + DownloadManager.FormatSpeed(curBps);
                _lblDlPeakSpeed.Text = "PEAK:     " + DownloadManager.FormatSpeed(Math.Max(peakBps, curBps));
                _lblDlTotalSession.Text = "SESSION:  " + DownloadManager.FormatBytes(totB) + "   •   " + BrowserHelper.GetWindowsVersionLabel();
                _dlGraphBox.Invalidate();

                if (DownloadManager.GetActiveCount() > 0 || _cachedBrowserTempFiles.Count > 0)
                    RefreshDownloadsView();
            }
        }

        private void UpdateDownloadsBadges()
        {
            RefreshDownloadsFolderCache(false);
            int activeWt = DownloadManager.GetActiveCount();
            int activeBrowser = _cachedBrowserTempFiles.Count;
            int totalActive = activeWt + activeBrowser;
            int readyCount = _cachedReadyModFiles.Count;

            string newBadge = totalActive > 0 ? totalActive.ToString() : readyCount.ToString();
            Color newBorder = _downloadsOpen ? Theme.Emerald : (totalActive > 0 ? Theme.EmeraldSoft : Theme.BorderSubtle);
            if (_btnDownloads.RightBadge != newBadge || _btnDownloads.BorderCol != newBorder)
            {
                _btnDownloads.RightBadge = newBadge;
                _btnDownloads.BorderCol = newBorder;
                _btnDownloads.Invalidate();
            }

            string newFooterTxt;
            Color newFooterCol;
            if (totalActive > 0)
            {
                List<DownloadEntry> snap = DownloadManager.GetSnapshot();
                DownloadEntry firstAct = snap.FirstOrDefault(x => x.IsActive);
                if (firstAct != null)
                    newFooterTxt = "↓ " + firstAct.Percent + "% • " + DownloadManager.FormatSpeed(firstAct.SpeedBps);
                else
                    newFooterTxt = "↓ " + totalActive + " Downloading in Browser";
                newFooterCol = Theme.EmeraldSoft;
            }
            else if (readyCount > 0)
            {
                newFooterTxt = "↓ Downloads (" + readyCount + " ready)";
                newFooterCol = Theme.AmberSoft;
            }
            else
            {
                newFooterTxt = "↓ Downloads";
                newFooterCol = Theme.TextMuted;
            }
            if (_lblFooterDownloads.Text != newFooterTxt) _lblFooterDownloads.Text = newFooterTxt;
            if (_lblFooterDownloads.LinkColor != newFooterCol) _lblFooterDownloads.LinkColor = newFooterCol;
        }

        private void RefreshDownloadsView()
        {
            if (!_downloadsOpen || IsDisposed) return;
            _lblDlFolderPath.Text = "Watching: " + _engine.ActiveDownloadsDir + "  (Chrome, Edge, Firefox, Opera, Opera GX, Brave, Vivaldi)";
            double curBps, peakBps;
            long totB;
            DownloadManager.GetSpeedHistory(out curBps, out peakBps, out totB);
            _lblDlCurSpeed.Text = "CURRENT:  " + DownloadManager.FormatSpeed(curBps);
            _lblDlPeakSpeed.Text = "PEAK:     " + DownloadManager.FormatSpeed(peakBps);
            _lblDlTotalSession.Text = "SESSION:  " + DownloadManager.FormatBytes(totB) + "   •   " + BrowserHelper.GetWindowsVersionLabel();
            _dlGraphBox.Invalidate();

            List<DownloadEntry> allEntries = DownloadManager.GetSnapshot();
            List<DownloadEntry> activeEntries = allEntries.Where(x => x.IsActive).ToList();
            List<DownloadEntry> doneEntries = allEntries.Where(x => !x.IsActive).ToList();
            List<FileInfo> browserTemps = GetBrowserTempDownloadFiles();
            List<FileInfo> readyFiles = GetReadyBrowserModFiles();

            int rowW = Math.Max(360, _dlListFlow.ClientSize.Width - 24);
            _dlListFlow.SuspendLayout();
            Theme.DisposeChildren(_dlListFlow);

            _dlListFlow.Controls.Add(MakeDlSectionHeader("ACTIVE DOWNLOADS (" + (activeEntries.Count + browserTemps.Count) + ")", Theme.EmeraldSoft, rowW));
            if (activeEntries.Count == 0 && browserTemps.Count == 0)
            {
                _dlListFlow.Controls.Add(MakeDlEmptyCard("No active downloads right now. Click WT Live Skins / Mods or download any mod in your browser to watch it here live.", rowW));
            }
            else
            {
                foreach (DownloadEntry e in activeEntries)
                    _dlListFlow.Controls.Add(MakeActiveDownloadRow(e, rowW));
                foreach (FileInfo tf in browserTemps)
                    _dlListFlow.Controls.Add(MakeBrowserTempRow(tf, rowW));
            }

            _dlListFlow.Controls.Add(MakeDlSectionHeader("READY TO INSTALL FROM BROWSER DOWNLOADS (" + readyFiles.Count + ")", Theme.AmberSoft, rowW));
            if (readyFiles.Count == 0)
            {
                _dlListFlow.Controls.Add(MakeDlEmptyCard("No recent .zip / .7z / .rar / .blk / .bank / .csv mod files found in " + _engine.ActiveDownloadsDir, rowW));
            }
            else
            {
                foreach (FileInfo fi in readyFiles)
                    _dlListFlow.Controls.Add(MakeReadyFileRow(fi, rowW));
            }

            if (doneEntries.Count > 0)
            {
                _dlListFlow.Controls.Add(MakeDlSectionHeader("NEEDS ATTENTION (" + doneEntries.Count + ")", Theme.DangerText, rowW));
                foreach (DownloadEntry e in doneEntries)
                    _dlListFlow.Controls.Add(MakeCompletedDownloadRow(e, rowW));
            }

            _dlListFlow.ResumeLayout();
        }

        private Label MakeDlSectionHeader(string text, Color col, int width)
        {
            return new Label
            {
                Text = text,
                Width = width,
                Height = 24,
                Font = _fntDlSec,
                ForeColor = col,
                BackColor = Color.Transparent,
                Margin = new Padding(2, 10, 0, 4),
                TextAlign = ContentAlignment.BottomLeft,
                UseMnemonic = false
            };
        }

        private RoundedBox MakeDlEmptyCard(string text, int width)
        {
            RoundedBox box = new RoundedBox { Size = new Size(width, 46), FillColor = Theme.BgSidebar, BorderColor = Theme.BorderSubtle, Radius = 10, Margin = new Padding(0, 0, 0, 6), Padding = new Padding(14, 0, 14, 0) };
            box.Controls.Add(new Label { Text = text, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.5f), ForeColor = Theme.TextDim, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false });
            return box;
        }

        private RoundedBox MakeActiveDownloadRow(DownloadEntry e, int width)
        {
            RoundedBox row = new RoundedBox { Size = new Size(width, 82), FillColor = Theme.BgSurface, BorderColor = Theme.Emerald, Radius = 10, Margin = new Padding(0, 0, 0, 8), Padding = new Padding(14, 10, 14, 10) };

            Label badge = new Label
            {
                Text = Theme.GetTypeLabel(e.ModType),
                Location = new Point(14, 12),
                Size = new Size(58, 22),
                Font = _fntDlBadge,
                ForeColor = Color.White,
                BackColor = Theme.GetBadgeColors(e.ModType)[0],
                TextAlign = ContentAlignment.MiddleCenter
            };
            Label title = new Label
            {
                Text = e.Title,
                Location = new Point(82, 11),
                Size = new Size(Math.Max(180, width - 220), 22),
                Font = new Font("Segoe UI", 9.75f, FontStyle.Bold),
                ForeColor = Theme.TextPrimary,
                BackColor = Color.Transparent,
                AutoEllipsis = true,
                UseMnemonic = false
            };
            Label statusLbl = new Label
            {
                Text = e.Status.ToUpperInvariant() + "  " + e.Percent + "%",
                Location = new Point(width - 134, 12),
                Size = new Size(120, 20),
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = Theme.EmeraldSoft,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleRight
            };
            ModernProgressBar bar = new ModernProgressBar
            {
                Location = new Point(14, 40),
                Size = new Size(width - 28, 10),
                Value = e.Percent
            };
            string szStr = e.TotalBytes > 0
                ? (DownloadManager.FormatBytes(e.BytesReceived) + " / " + DownloadManager.FormatBytes(e.TotalBytes))
                : DownloadManager.FormatBytes(e.BytesReceived);
            string etaStr = e.EtaSeconds > 0 ? ("  •  ETA " + e.EtaSeconds + "s") : "";
            Label stats = new Label
            {
                Text = e.Source + "  •  " + szStr + "  •  " + DownloadManager.FormatSpeed(e.SpeedBps) + etaStr,
                Location = new Point(14, 56),
                Size = new Size(width - 28, 18),
                Font = _fntDlMono,
                ForeColor = Theme.TextMuted,
                BackColor = Color.Transparent,
                UseMnemonic = false
            };

            row.Controls.Add(badge);
            row.Controls.Add(title);
            row.Controls.Add(statusLbl);
            row.Controls.Add(bar);
            row.Controls.Add(stats);
            return row;
        }

        private RoundedBox MakeBrowserTempRow(FileInfo tf, int width)
        {
            string browserName = BrowserHelper.DetectBrowserNameFromTempExt(tf.Name);
            RoundedBox row = new RoundedBox { Size = new Size(width, 66), FillColor = Theme.BgSurface, BorderColor = Theme.Amber, Radius = 10, Margin = new Padding(0, 0, 0, 8), Padding = new Padding(14, 10, 14, 10) };
            Label badge = new Label { Text = "WEB", Location = new Point(14, 12), Size = new Size(54, 22), Font = _fntDlBadge, ForeColor = Color.Black, BackColor = Theme.AmberSoft, TextAlign = ContentAlignment.MiddleCenter };
            Label title = new Label { Text = tf.Name, Location = new Point(78, 11), Size = new Size(Math.Max(180, width - 220), 22), Font = _fntDlTitle, ForeColor = Theme.TextPrimary, BackColor = Color.Transparent, AutoEllipsis = true, UseMnemonic = false };
            Label sub = new Label { Text = "Downloading via " + browserName + "  •  " + DownloadManager.FormatBytes(tf.Length) + " received so far...", Location = new Point(78, 36), Size = new Size(width - 100, 18), Font = _fntDlMono, ForeColor = Theme.AmberSoft, BackColor = Color.Transparent, UseMnemonic = false };
            row.Controls.Add(badge);
            row.Controls.Add(title);
            row.Controls.Add(sub);
            return row;
        }

        private RoundedBox MakeReadyFileRow(FileInfo fi, int width)
        {
            string ext = fi.Extension.ToLowerInvariant();
            string badgeTxt = ext == ".bank" ? "SOUND" : (ext == ".csv" ? "LOC" : (ext == ".blk" ? "BLK" : "MOD"));
            Color badgeCol = ext == ".bank" ? Theme.Accent : (ext == ".csv" ? Theme.Amber : Theme.Emerald);
            RoundedBox row = new RoundedBox { Size = new Size(width, 58), FillColor = Theme.BgSidebar, BorderColor = Theme.BorderSubtle, Radius = 10, Margin = new Padding(0, 0, 0, 6) };

            Label badge = new Label { Text = badgeTxt, Location = new Point(14, 18), Size = new Size(54, 22), Font = _fntDlBadge, ForeColor = Color.White, BackColor = badgeCol, TextAlign = ContentAlignment.MiddleCenter };
            Label title = new Label { Text = fi.Name, Location = new Point(78, 10), Size = new Size(Math.Max(160, width - 220), 20), Font = _fntDlTitle, ForeColor = Theme.TextPrimary, BackColor = Color.Transparent, AutoEllipsis = true, UseMnemonic = false };
            Label sub = new Label { Text = DownloadManager.FormatBytes(fi.Length) + "  •  Downloaded " + fi.LastWriteTime.ToString("MMM d, h:mm tt"), Location = new Point(78, 32), Size = new Size(Math.Max(160, width - 220), 16), Font = _fntDlSub, ForeColor = Theme.TextMuted, BackColor = Color.Transparent, UseMnemonic = false };

            string fullPath = fi.FullName;
            SmoothButton btnInst = new SmoothButton("Install Now", Theme.Emerald, Theme.EmeraldHover, Theme.EmeraldSoft) { Location = new Point(width - 122, 14), Size = new Size(108, 30), Radius = 7, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) };
            btnInst.Click += delegate
            {
                if (!File.Exists(fullPath)) { RefreshDownloadsView(); return; }
                long sz = 0;
                try { sz = new FileInfo(fullPath).Length; } catch { }
                DownloadEntry de = DownloadManager.StartEntry(Path.GetFileNameWithoutExtension(fullPath), "userskin", "Browser Download", sz, "", fullPath);
                DownloadManager.UpdateProgress(de.Id, "Installing", sz, sz, 90);
                ThreadPool.QueueUserWorkItem(delegate
                {
                    try
                    {
                        ModRecord rec = _engine.InstallFromSource(fullPath, null, null, "", "");
                        DownloadManager.MarkCompleted(de.Id, rec);
                        if (!IsDisposed)
                        {
                            BeginInvoke((Action)delegate
                            {
                                MarkDownloadFileInstalled(fullPath);
                                _selectedModId = rec.Id;
                                ShowToast("Installed '" + rec.Name + "' & removed from Downloads!", Theme.Emerald);
                                RefreshAll();
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        DownloadManager.MarkFailed(de.Id, ex.Message);
                        if (!IsDisposed)
                            BeginInvoke((Action)delegate { MessageBox.Show(this, "Install failed: " + ex.Message, "ThunderDock", MessageBoxButtons.OK, MessageBoxIcon.Warning); });
                    }
                });
            };

            row.Controls.Add(badge);
            row.Controls.Add(title);
            row.Controls.Add(sub);
            row.Controls.Add(btnInst);
            return row;
        }

        private RoundedBox MakeCompletedDownloadRow(DownloadEntry e, int width)
        {
            bool ok = e.Status == "Completed";
            RoundedBox row = new RoundedBox { Size = new Size(width, 58), FillColor = Theme.BgSidebar, BorderColor = ok ? Theme.BorderSubtle : Theme.DangerBorder, Radius = 10, Margin = new Padding(0, 0, 0, 6) };

            Label badge = new Label { Text = ok ? Theme.GetTypeLabel(e.ModType) : "ERR", Location = new Point(14, 18), Size = new Size(54, 22), Font = new Font("Segoe UI", 7.25f, FontStyle.Bold), ForeColor = Color.White, BackColor = ok ? Theme.GetBadgeColors(e.ModType)[0] : Theme.DangerBorder, TextAlign = ContentAlignment.MiddleCenter };
            Label title = new Label { Text = e.Title, Location = new Point(78, 10), Size = new Size(Math.Max(160, width - 245), 20), Font = _fntDlTitle, ForeColor = Theme.TextPrimary, BackColor = Color.Transparent, AutoEllipsis = true, UseMnemonic = false };
            string subTxt = ok
                ? (e.Source + "  •  " + (e.BytesReceived > 0 ? DownloadManager.FormatBytes(e.BytesReceived) + "  •  " : "") + "Installed " + e.FinishedAt.ToString("h:mm tt"))
                : ("Failed: " + e.ErrorText);
            Label sub = new Label { Text = subTxt, Location = new Point(78, 32), Size = new Size(Math.Max(160, width - 245), 16), Font = _fntDlSub, ForeColor = ok ? Theme.EmeraldSoft : Theme.DangerText, BackColor = Color.Transparent, AutoEllipsis = true, UseMnemonic = false };

            if (ok && !string.IsNullOrEmpty(e.InstalledModId))
            {
                string modId = e.InstalledModId;
                SmoothButton btnView = new SmoothButton("View in Library", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(width - 134, 14), Size = new Size(120, 30), Radius = 7, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
                btnView.Click += delegate
                {
                    ModRecord rec = _engine.ActiveMods.FirstOrDefault(m => m.Id == modId);
                    if (rec != null)
                    {
                        _selectedModId = rec.Id;
                        _downloadsOpen = false;
                        FocusModeForMod(rec);
                        ToggleDownloadsView(false);
                    }
                };
                row.Controls.Add(btnView);
            }
            else if (!string.IsNullOrEmpty(e.PostUrl))
            {
                string pUrl = e.PostUrl;
                SmoothButton btnOpen = new SmoothButton("Open Post", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(width - 114, 14), Size = new Size(100, 30), Radius = 7, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
                btnOpen.Click += delegate { BrowserHelper.OpenUrl(pUrl, _engine.Data.Settings.PreferredBrowser); };
                row.Controls.Add(btnOpen);
            }

            row.Controls.Add(badge);
            row.Controls.Add(title);
            row.Controls.Add(sub);
            return row;
        }

        private void ChooseFolder()
        {
            string startDir = (!string.IsNullOrEmpty(_engine.ActiveWtDir) && Directory.Exists(_engine.ActiveWtDir))
                ? _engine.ActiveWtDir
                : (_engine.IsDevServer ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) : "");
            string title = _engine.IsDevServer ? "Select your WarThunderDev installation folder" : "Select your War Thunder installation folder";
            string picked = ModernFolderPicker.PickFolder(this, title, startDir);
            if (!string.IsNullOrEmpty(picked))
            {
                _engine.ActiveWtDir = picked;
                _engine.Save();
                int found = 0;
                try { found = _engine.ScanExistingMods(); } catch { }
                AppendSoundLog("✓ Connected game folder: " + picked + (found > 0 ? (" (" + found + " mods detected)") : ""));
                ShowToast(found > 0 ? ("Connected! Found " + found + " existing mod(s).") : "Connected to War Thunder folder!", Theme.Emerald);
                RefreshAll();
            }
        }

        private void ImportZip()
        {
            if (_workspaceMode == "mods" && _activeFilter == "sound")
            {
                ImportSoundModDirect();
                return;
            }
            if (_workspaceMode == "mods" && _activeFilter == "localization")
            {
                ImportLocalizationDirect();
                return;
            }
            using (OpenFileDialog dlg = new OpenFileDialog { Multiselect = true, Filter = "Mod Archives (*.zip;*.7z;*.rar;*.blk;*.bank;*.csv)|*.zip;*.7z;*.rar;*.blk;*.bank;*.csv|All Files (*.*)|*.*" })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    RunInstallFilesAsync(dlg.FileNames, false);
            }
        }

        private void RenameSelectedMod()
        {
            ModRecord mod = _engine.ActiveMods.FirstOrDefault(m => m.Id == _selectedModId);
            if (mod == null) return;
            using (DarkPromptDialog dlg = new DarkPromptDialog(I18n.T("rename"), "Display name in ThunderDock:", mod.Name))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.InputText))
                {
                    _engine.RenameMod(mod.Id, dlg.InputText);
                    ShowToast("Renamed mod to '" + dlg.InputText + "'", Theme.Accent);
                    RefreshAll();
                }
            }
        }

        private void ChangePreviewImage()
        {
            if (_selectedModId == null) return;
            using (OpenFileDialog dlg = new OpenFileDialog { Title = "Choose Cover Picture", Filter = "Images (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp" })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _engine.SetThumbnail(_selectedModId, dlg.FileName);
                    ShowToast("Updated mod cover picture!", Theme.Emerald);
                    RefreshAll();
                }
            }
        }

        private void LaunchWT()
        {
            string wt = _engine.ActiveWtDir;
            string launcher = !string.IsNullOrEmpty(wt) ? Path.Combine(wt, "launcher.exe") : "";
            try
            {
                if (launcher.Length > 0 && File.Exists(launcher))
                    Process.Start(new ProcessStartInfo(launcher) { WorkingDirectory = wt, UseShellExecute = true });
                else
                    Process.Start("steam://rungameid/236390");
                AppendSoundLog("✓ Launching War Thunder...");
                ShowToast(_engine.IsDevServer ? "Launching War Thunder DEV Server..." : "Launching War Thunder LIVE...", _engine.IsDevServer ? Theme.Amber : Theme.Emerald);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not launch War Thunder: " + ex.Message, "ThunderDock");
            }
        }

        private void RefreshAll()
        {
            string wt = _engine.ActiveWtDir;
            bool soundOn = false;
            bool isDev = _engine.IsDevServer;
            _btnSrvLive.NormalBg = !isDev ? Theme.Emerald : Theme.BgSurface;
            _btnSrvLive.HoverBg = !isDev ? Theme.EmeraldHover : Theme.BgSurfaceHov;
            _btnSrvLive.BorderCol = !isDev ? Theme.EmeraldSoft : Theme.BorderSubtle;
            _btnSrvLive.ForeColor = !isDev ? Color.White : Theme.TextMuted;
            _btnSrvLive.Invalidate();

            _btnSrvDev.NormalBg = isDev ? Theme.Amber : Theme.BgSurface;
            _btnSrvDev.HoverBg = isDev ? Theme.AmberSoft : Theme.BgSurfaceHov;
            _btnSrvDev.BorderCol = isDev ? Theme.AmberSoft : Theme.BorderSubtle;
            _btnSrvDev.ForeColor = isDev ? Color.Black : Theme.TextMuted;
            _btnSrvDev.Invalidate();

            if (string.IsNullOrEmpty(wt) || !Directory.Exists(wt))
            {
                _lblWtStatus.Text = isDev ? "● DEV Not Connected" : "● LIVE Not Connected";
                _lblWtStatus.ForeColor = Theme.AmberSoft;
                _lblCfgStatus.Text = I18n.T("change_folder");
                _lblDeckCfgBadge.Text = (isDev ? "DEV " : "LIVE ") + "Folder Not Set";
                _lblDeckCfgBadge.ForeColor = Theme.AmberSoft;
            }
            else
            {
                _lblWtStatus.Text = (isDev ? "● DEV: " : "● LIVE: ") + Path.GetFileName(wt.TrimEnd('\\', '/'));
                _lblWtStatus.ForeColor = isDev ? Theme.AmberSoft : Theme.EmeraldSoft;
                ConfigBlkManager cfg = new ConfigBlkManager(wt);
                soundOn = cfg.IsSoundEnabled;
                string activeHgr = cfg.ActiveHangarBlk;
                _lblCfgStatus.Text = !string.IsNullOrEmpty(activeHgr)
                    ? ("Snd: " + (soundOn ? "ON" : "OFF") + " • Loc: " + (cfg.IsLocalizationEnabled ? "ON" : "OFF") + " • Hgr: ON")
                    : ("Sound: " + (soundOn ? "ON" : "OFF") + "  •  Loc: " + (cfg.IsLocalizationEnabled ? "ON" : "OFF"));
                bool locOn = cfg.IsLocalizationEnabled;
                if (_activeFilter == "localization")
                {
                    _lblDeckCfgBadge.Text = (isDev ? "[DEV] " : "[LIVE] ") + (locOn ? "testLocalization  ON" : "testLocalization  OFF");
                    _lblDeckCfgBadge.ForeColor = locOn ? Theme.EmeraldSoft : Theme.AmberSoft;
                }
                else
                {
                    _lblDeckCfgBadge.Text = (isDev ? "[DEV] " : "[LIVE] ") + (soundOn ? "enable_mod:b=yes  ON" : "enable_mod:b=yes  OFF");
                    _lblDeckCfgBadge.ForeColor = soundOn ? Theme.EmeraldSoft : Theme.AmberSoft;
                }
            }

            foreach (KeyValuePair<string, SmoothButton> kv in _navBtns)
            {
                int cnt = kv.Key == "all_mods_only"
                    ? _engine.ActiveMods.Count(m => m.Type != "userskin")
                    : _engine.ActiveMods.Count(m => m.Type == kv.Key);
                bool active = kv.Key == _activeFilter;
                kv.Value.Text = kv.Key == "all_mods_only" ? "All User Mods" : I18n.T(_navI18nKeys[kv.Key]);
                kv.Value.RightBadge = cnt.ToString();
                kv.Value.ShowActiveBar = active;
                kv.Value.NormalBg = active ? Theme.BgSelected : Color.Transparent;
                kv.Value.HoverBg = Theme.BgSurface;
                kv.Value.ForeColor = active ? Theme.TextPrimary : Theme.TextMuted;
                kv.Value.Invalidate();
            }

            bool isSkins = _workspaceMode == "skins";
            _lblHeading.Text = _activeFilter == "all_mods_only"
                ? "All User Mods"
                : (_navI18nKeys.ContainsKey(_activeFilter) ? I18n.T(_navI18nKeys[_activeFilter]) : I18n.T("userskins"));

            int modeTotal = _engine.ActiveMods.Count(m => (m.Type == "userskin") == isSkins);
            int modeActive = _engine.ActiveMods.Count(m => (m.Type == "userskin") == isSkins && m.Enabled);
            _lblSubHeading.Text = modeTotal + (isSkins ? " skins" : " mods") + " • " + modeActive + " active • Drop .zip";

            _btnImport.Text = isSkins ? "+ Add Skin" : (_activeFilter == "sound" ? "+ Add Sound" : "+ Add Mod");
            _btnVanilla.Enabled = modeTotal > 0;
            _btnVanilla.Text = modeActive > 0
                ? (isSkins ? "Disable All Skins" : "Disable All Mods")
                : (isSkins ? "Enable All Skins" : "Enable All Mods");
            _btnVanilla.Invalidate();

            UpdateDownloadsBadges();
            if (_downloadsOpen)
            {
                _lblHeading.Text = "Downloads";
                _lblSubHeading.Text = "Live WT Live & Browser Download Queue  •  Steam-Style Manager";
                _soundDeckWrap.Visible = false;
                _filterBar.Visible = false;
                _cardFlow.Visible = false;
                _downloadsView.Visible = true;
                RefreshDownloadsView();
            }
            else
            {
                _downloadsView.Visible = false;
                _filterBar.Visible = true;
                _cardFlow.Visible = true;
                UpdateSoundDeckLayout();
                RefreshGrid();
            }
            RefreshInspector();
        }

        private void SelectModWithoutRebuild(string modId)
        {
            if (_selectedModId == modId) return;
            _selectedModId = modId;
            _cardFlow.SetSelectedId(modId);
            RefreshInspector();
        }

        private static void ApplyCardSelectionStyle(RoundedBox card, bool sel)
        {
            card.FillColor = sel ? Theme.BgSelected : Theme.BgSurface;
            card.BorderColor = sel ? Theme.Accent : Theme.BorderSubtle;
            card.BorderThickness = sel ? 2 : 1;
            foreach (Control c in card.Controls)
            {
                Label lbl = c as Label;
                if (lbl != null && lbl.Tag == null) lbl.BackColor = card.FillColor;
            }
            card.Invalidate();
        }

        private Size GetCardSize()
        {
            string d = (_engine.Data.Settings.CardDensity ?? "standard").ToLowerInvariant();
            if (d == "compact") return new Size(210, 232);
            if (d == "large") return new Size(284, 310);
            return new Size(244, 268);
        }

        private static string GetModFolderGroupKey(ModRecord mod)
        {
            if (mod == null || mod.Files == null || mod.Files.Count == 0) return "(Root)";
            string first = (mod.Files[0] ?? "").Replace('/', '\\').Trim('\\');
            string[] parts = first.Split('\\');
            if (parts.Length >= 2) return parts[0] + "\\" + parts[1];
            if (parts.Length == 1 && parts[0].Length > 0) return parts[0];
            return "(Root)";
        }

        private static string GetSortShortLabel(string sortKey)
        {
            string k = (sortKey ?? "az").ToLowerInvariant();
            if (k == "custom") return "Load Order";
            if (k == "za") return "Z → A";
            if (k == "newest") return "Newest";
            if (k == "oldest") return "Oldest";
            if (k == "active_first") return "Active First";
            if (k == "folder") return "By Folder";
            if (k == "files_desc") return "Most Files";
            return "A → Z";
        }

        private void SyncFilterAndSortCombos(List<ModRecord> categoryMods)
        {
            HashSet<string> folderSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ModRecord m in categoryMods)
                folderSet.Add(GetModFolderGroupKey(m));
            _availableFolderGroups.Clear();
            _availableFolderGroups.AddRange(folderSet.OrderBy(x => x, StringComparer.OrdinalIgnoreCase));

            if (_selectedFolderFilter != "ALL" && !_availableFolderGroups.Any(x => string.Equals(x, _selectedFolderFilter, StringComparison.OrdinalIgnoreCase)))
                _selectedFolderFilter = "ALL";

            bool filtered = _selectedFolderFilter != "ALL";
            string shortFolder = filtered ? _selectedFolderFilter : "All";
            if (shortFolder.Length > 13) shortFolder = shortFolder.Substring(0, 12) + "…";
            _btnFolderFilter.Text = "Folder: " + shortFolder + "  ▾";
            _btnFolderFilter.NormalBg = filtered ? Theme.BgSelected : Theme.BgSurface;
            _btnFolderFilter.BorderCol = filtered ? Theme.Accent : Theme.BorderSubtle;
            _btnFolderFilter.ForeColor = filtered ? Theme.AccentSoft : Theme.TextPrimary;
            _btnFolderFilter.Invalidate();

            string curSort = _engine.Data.Settings.ModSortOrder ?? "az";
            _btnSortOrder.Text = "Sort: " + GetSortShortLabel(curSort) + "  ▾";
            _btnSortOrder.NormalBg = Theme.BgSurface;
            _btnSortOrder.BorderCol = Theme.BorderSubtle;
            _btnSortOrder.ForeColor = Theme.TextPrimary;
            _btnSortOrder.Invalidate();
        }

        private void ShowFolderFilterMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip
            {
                Renderer = new TacticalMenuRenderer(),
                ShowImageMargin = false,
                BackColor = Theme.BgSidebar,
                ForeColor = Theme.TextPrimary,
                Font = _fntMenu,
                Padding = new Padding(4)
            };
            menu.Closed += delegate { if (!IsDisposed && IsHandleCreated) BeginInvoke((Action)delegate { try { menu.Dispose(); } catch { } }); };

            ToolStripMenuItem allItem = new ToolStripMenuItem((_selectedFolderFilter == "ALL" ? "✓  " : "    ") + "All Folders");
            allItem.Click += delegate { _selectedFolderFilter = "ALL"; RefreshGrid(); };
            menu.Items.Add(allItem);

            if (_availableFolderGroups.Count > 0)
            {
                menu.Items.Add(new ToolStripSeparator());
                foreach (string fg in _availableFolderGroups)
                {
                    string folderKey = fg;
                    bool isSel = string.Equals(_selectedFolderFilter, folderKey, StringComparison.OrdinalIgnoreCase);
                    ToolStripMenuItem item = new ToolStripMenuItem((isSel ? "✓  " : "    ") + folderKey);
                    item.Click += delegate { _selectedFolderFilter = folderKey; RefreshGrid(); };
                    menu.Items.Add(item);
                }
            }
            menu.Show(_btnFolderFilter, new Point(0, _btnFolderFilter.Height + 4));
        }

        private void ShowSortOrderMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip
            {
                Renderer = new TacticalMenuRenderer(),
                ShowImageMargin = false,
                BackColor = Theme.BgSidebar,
                ForeColor = Theme.TextPrimary,
                Font = _fntMenu,
                Padding = new Padding(4)
            };
            menu.Closed += delegate { if (!IsDisposed && IsHandleCreated) BeginInvoke((Action)delegate { try { menu.Dispose(); } catch { } }); };

            string curSort = (_engine.Data.Settings.ModSortOrder ?? "az").ToLowerInvariant();
            string[][] opts = new string[][]
            {
                new string[] { "custom",       "Load Order (Priority)" },
                new string[] { "az",           "Name (A → Z)" },
                new string[] { "za",           "Name (Z → A)" },
                new string[] { "newest",       "Newest Installed" },
                new string[] { "oldest",       "Oldest Installed" },
                new string[] { "active_first", "Active First" },
                new string[] { "folder",       "By Folder Path" },
                new string[] { "files_desc",   "Most Files First" }
            };
            foreach (string[] opt in opts)
            {
                string key = opt[0];
                bool isSel = (curSort == key);
                ToolStripMenuItem item = new ToolStripMenuItem((isSel ? "✓  " : "    ") + opt[1]);
                item.Click += delegate
                {
                    _engine.Data.Settings.ModSortOrder = key;
                    _engine.Save();
                    RefreshGrid();
                };
                menu.Items.Add(item);
            }
            menu.Show(_btnSortOrder, new Point(0, _btnSortOrder.Height + 4));
        }

        private static bool ModMatchesSearch(ModRecord mod, string q, bool deepFolderSearch)
        {
            if (string.IsNullOrEmpty(q)) return true;
            if ((mod.Name ?? "").ToLowerInvariant().Contains(q)) return true;
            if (!deepFolderSearch) return false;
            if ((mod.Type ?? "").ToLowerInvariant().Contains(q)) return true;
            if ((mod.DetectionReason ?? "").ToLowerInvariant().Contains(q)) return true;
            if (mod.Files != null)
            {
                for (int i = 0; i < mod.Files.Count && i < 60; i++)
                {
                    if ((mod.Files[i] ?? "").ToLowerInvariant().Contains(q)) return true;
                }
            }
            return false;
        }

        private void RefreshGrid()
        {
            Size cs = GetCardSize();
            bool isSkins = _workspaceMode == "skins";
            string q = _searchBox.Inner.Text.Trim().ToLowerInvariant();
            bool deepSearch = _engine.Data.Settings.SearchMatchFolders;

            List<ModRecord> categoryMods = new List<ModRecord>();
            foreach (ModRecord mod in _engine.ActiveMods)
            {
                if (isSkins && mod.Type != "userskin") continue;
                if (!isSkins && mod.Type == "userskin") continue;
                if (!isSkins && _activeFilter != "all_mods_only" && mod.Type != _activeFilter) continue;
                categoryMods.Add(mod);
            }
            SyncFilterAndSortCombos(categoryMods);

            List<ModRecord> filtered = new List<ModRecord>();
            foreach (ModRecord mod in categoryMods)
            {
                if (_stateFilter == "on" && !mod.Enabled) continue;
                if (_stateFilter == "off" && mod.Enabled) continue;
                if (_selectedFolderFilter != "ALL" && !string.Equals(GetModFolderGroupKey(mod), _selectedFolderFilter, StringComparison.OrdinalIgnoreCase)) continue;
                if (!ModMatchesSearch(mod, q, deepSearch)) continue;
                filtered.Add(mod);
            }

            string sortMode = (_engine.Data.Settings.ModSortOrder ?? "az").ToLowerInvariant();
            bool pinActive = _engine.Data.Settings.PinActiveModsFirst || sortMode == "active_first";
            filtered.Sort(delegate(ModRecord a, ModRecord b)
            {
                if (sortMode == "custom")
                {
                    int oa = a.LoadOrder > 0 ? a.LoadOrder : int.MaxValue;
                    int ob = b.LoadOrder > 0 ? b.LoadOrder : int.MaxValue;
                    if (oa != ob) return oa.CompareTo(ob);
                    return string.Compare(a.Name ?? "", b.Name ?? "", StringComparison.OrdinalIgnoreCase);
                }
                if (pinActive && a.Enabled != b.Enabled)
                    return a.Enabled ? -1 : 1;

                if (sortMode == "za")
                    return string.Compare(b.Name ?? "", a.Name ?? "", StringComparison.OrdinalIgnoreCase);
                if (sortMode == "newest")
                    return string.Compare(b.InstalledAt ?? "", a.InstalledAt ?? "", StringComparison.OrdinalIgnoreCase);
                if (sortMode == "oldest")
                    return string.Compare(a.InstalledAt ?? "", b.InstalledAt ?? "", StringComparison.OrdinalIgnoreCase);
                if (sortMode == "folder")
                {
                    int fc = string.Compare(GetModFolderGroupKey(a), GetModFolderGroupKey(b), StringComparison.OrdinalIgnoreCase);
                    if (fc != 0) return fc;
                    return string.Compare(a.Name ?? "", b.Name ?? "", StringComparison.OrdinalIgnoreCase);
                }
                if (sortMode == "files_desc")
                {
                    int ca = a.Files != null ? a.Files.Count : 0;
                    int cb = b.Files != null ? b.Files.Count : 0;
                    if (cb != ca) return cb.CompareTo(ca);
                    return string.Compare(a.Name ?? "", b.Name ?? "", StringComparison.OrdinalIgnoreCase);
                }
                return string.Compare(a.Name ?? "", b.Name ?? "", StringComparison.OrdinalIgnoreCase);
            });

            _lastGridModIds.Clear();
            foreach (ModRecord fm in filtered) _lastGridModIds.Add(fm.Id);
            _cardFlow.SetData(filtered, cs, _engine.Data.Settings.ShowBrowseCard, isSkins, _selectedModId, _engine.ActiveWtDir);
        }

        private void MoveSelectedModOrder(int delta)
        {
            if (string.IsNullOrEmpty(_selectedModId)) return;
            ModRecord mod = _engine.ActiveMods.FirstOrDefault(m => m.Id == _selectedModId);
            if (mod == null) return;

            bool switchedSort = !string.Equals(_engine.Data.Settings.ModSortOrder, "custom", StringComparison.OrdinalIgnoreCase);
            if (switchedSort)
                _engine.Data.Settings.ModSortOrder = "custom";

            if (_engine.MoveModInVisibleOrder(_selectedModId, delta, new List<string>(_lastGridModIds)))
            {
                if (mod.Type == "sound")
                {
                    AppendSoundLog((delta < 0 ? "▲ Moved up (higher priority): " : "▼ Moved down (lower priority): ") + mod.Name + " — re-applied sound\\mod overrides");
                    ShowToast((delta < 0 ? "▲ Higher priority: " : "▼ Lower priority: ") + mod.Name + " (sound\\mod updated)", Theme.Emerald);
                }
                else
                {
                    ShowToast((delta < 0 ? "▲ Moved up: " : "▼ Moved down: ") + mod.Name, Theme.Emerald);
                }
                RefreshAll();
            }
            else if (switchedSort)
            {
                _engine.Save();
                RefreshGrid();
                RefreshInspector();
            }
        }

        private void RefreshInspector()
        {
            _inspFiles.Items.Clear();
            _inspPic.ClearImage();

            ModRecord mod = _engine.ActiveMods.FirstOrDefault(m => m.Id == _selectedModId);
            if (mod == null)
            {
                _inspTitle.Text = I18n.T("select_mod");
                _inspMeta.Text = I18n.T("select_hint");
                _inspConflict.Visible = false;
                _inspPic.TopLeftBadge = "";
                _inspPic.PlaceholderText = "PREVIEW";
                _inspPic.GradStart = Color.FromArgb(40, 18, 24);
                _inspPic.Invalidate();
                _btnToggle.Enabled = false;
                _btnMoveUp.Enabled = false;
                _btnMoveDown.Enabled = false;
                _btnRename.Enabled = false;
                _btnSetImg.Enabled = false;
                _btnOpenDir.Enabled = false;
                _btnOpenLive.Enabled = false;
                _btnReinstall.Enabled = false;
                _btnReinstall.Text = "↻ Reinstall";
                _btnRemove.Enabled = false;
                return;
            }

            _inspTitle.Text = mod.Name;
            int visIdx = _lastGridModIds.IndexOf(mod.Id);
            string prioTag = (visIdx >= 0 && (mod.Type == "sound" || string.Equals(_engine.Data.Settings.ModSortOrder, "custom", StringComparison.OrdinalIgnoreCase)))
                ? ("  •  Priority #" + (visIdx + 1))
                : "";
            _inspMeta.Text = Theme.GetTypeLabel(mod.Type) + "  •  " + (mod.Enabled ? I18n.T("active") : I18n.T("disabled")) + prioTag +
                "\r\n" + mod.DetectionReason + "  (" + mod.Files.Count + " files)";

            if (_engine.Data.Settings.AutoCheckModHealth)
                _engine.VerifyModHealth(mod);

            List<string> conflicts = _engine.FindConflicts(mod);
            if (string.Equals(mod.HealthStatus, "bugged", StringComparison.OrdinalIgnoreCase))
            {
                _inspConflict.ForeColor = Theme.DangerText;
                _inspConflict.Text = "⚠ Bugged: " + (string.IsNullOrEmpty(mod.HealthIssue) ? "Corrupted or missing files" : mod.HealthIssue);
                _inspConflict.Visible = true;
            }
            else if (mod.UpdateAvailable)
            {
                _inspConflict.ForeColor = Theme.EmeraldSoft;
                _inspConflict.Text = "⬆ Update available on WT Live — click Update Mod";
                _inspConflict.Visible = true;
            }
            else if (conflicts.Count > 0)
            {
                _inspConflict.ForeColor = Theme.AmberSoft;
                _inspConflict.Text = "Conflict with: " + string.Join(", ", conflicts.ToArray());
                _inspConflict.Visible = true;
            }
            else
            {
                List<string> overrides = _engine.FindCompatibleOverrides(mod);
                if (overrides.Count > 0)
                {
                    _inspConflict.ForeColor = Theme.EmeraldSoft;
                    if (overrides.Count == 1 && mod.Files != null && mod.Files.Count <= 6)
                        _inspConflict.Text = "✓ Compatible Add-on for: " + overrides[0];
                    else
                        _inspConflict.Text = "✓ Crew / Add-on Packs (" + overrides.Count + " compatible pack" + (overrides.Count == 1 ? "" : "s") + ")";
                    _inspConflict.Visible = true;
                }
                else _inspConflict.Visible = false;
            }

            Color[] bCols = Theme.GetBadgeColors(mod.Type);
            _inspPic.TopLeftBadge = Theme.GetTypeLabel(mod.Type);
            _inspPic.TopLeftBg = bCols[0];
            _inspPic.TopLeftFg = bCols[1];
            _inspPic.PlaceholderText = Theme.GetTypeLabel(mod.Type);
            _inspPic.GradStart = bCols[0];
            if (!string.IsNullOrEmpty(mod.Thumbnail) && File.Exists(mod.Thumbnail))
            {
                Image raw = WTLiveClient.LoadImageFromPathOrUrl(mod.Thumbnail);
                if (raw != null)
                {
                    Bitmap scaled = mod.Type == "userskin" ? Theme.ResizeContainFull(raw, 286, 188) : Theme.ResizeCover(raw, 286, 188);
                    raw.Dispose();
                    if (scaled != null) _inspPic.SetImage(scaled);
                }
            }
            else if (mod.Type == "userskin" || mod.Type == "usersight")
            {
                _inspPic.Invalidate();
                string targetModId = mod.Id;
                ModRecord modRef = mod;
                string wtDirSnap = _engine.ActiveWtDir;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    Bitmap scaled = null;
                    string livePostUrl;
                    string liveCover = modRef.Type == "userskin" ? VehicleArtResolver.TryFetchWtLiveCover(modRef, wtDirSnap, out livePostUrl) : null;
                    if (!string.IsNullOrEmpty(liveCover) && File.Exists(liveCover))
                    {
                        Image raw = WTLiveClient.LoadImageFromPathOrUrl(liveCover);
                        if (raw != null) { scaled = Theme.ResizeContainFull(raw, 286, 188); raw.Dispose(); }
                    }
                    if (scaled == null)
                    {
                        string vehId;
                        string vehPath = VehicleArtResolver.GetOrFetchVehicleImagePath(modRef, wtDirSnap, out vehId);
                        if (string.IsNullOrEmpty(vehPath) || !File.Exists(vehPath)) return;
                        Image raw = WTLiveClient.LoadImageFromPathOrUrl(vehPath);
                        if (raw == null) return;
                        scaled = Theme.ResizeVehicleStudio(raw, 286, 188);
                        raw.Dispose();
                    }
                    if (scaled == null) return;
                    if (IsDisposed || _inspPic.IsDisposed) { scaled.Dispose(); return; }
                    try
                    {
                        BeginInvoke((Action)delegate
                        {
                            if (IsDisposed || _inspPic.IsDisposed || _selectedModId != targetModId) { scaled.Dispose(); return; }
                            _inspPic.SetImage(scaled);
                            _btnOpenLive.Enabled = !string.IsNullOrEmpty(modRef.WtLiveUrl);
                        });
                    }
                    catch { scaled.Dispose(); }
                });
            }
            else _inspPic.Invalidate();

            // Human-friendly Mod Summary (no confusing raw path spam)
            int texCount = 0, blkCount = 0, bankCount = 0, csvCount = 0, imgCount = 0, otherCount = 0;
            foreach (string f in mod.Files)
            {
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (ext == ".dds" || ext == ".tga") texCount++;
                else if (ext == ".blk") blkCount++;
                else if (ext == ".bank") bankCount++;
                else if (ext == ".csv") csvCount++;
                else if (ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".webp") imgCount++;
                else otherCount++;
            }

            string friendlyVeh = (mod.Type == "userskin" || mod.Type == "usersight")
                ? VehicleArtResolver.GetFriendlyVehicleName(mod, _engine.ActiveWtDir) : "";
            if (!string.IsNullOrEmpty(friendlyVeh))
                _inspFiles.Items.Add("Vehicle:  " + friendlyVeh);
            if (mod.Type == "hangar")
            {
                string primaryBlk = ModEngine.FindPrimaryHangarBlk(mod, _engine.ActiveWtDir);
                if (!string.IsNullOrEmpty(primaryBlk))
                    _inspFiles.Items.Add("Hangar:   " + primaryBlk);
                if (!string.IsNullOrEmpty(_engine.ActiveWtDir))
                {
                    ConfigBlkManager hcfg = new ConfigBlkManager(_engine.ActiveWtDir);
                    string wired = hcfg.ActiveHangarBlk;
                    _inspFiles.Items.Add("config:   " + (!string.IsNullOrEmpty(wired) ? ("hangarBlk=\"" + wired + "\"") : "Not set (toggle ON)"));
                    if (!string.IsNullOrEmpty(primaryBlk))
                    {
                        string pAbs = Path.Combine(_engine.ActiveWtDir, primaryBlk.Replace('/', '\\'));
                        string lvl = ModEngine.ExtractHangarLevelPath(pAbs);
                        if (!string.IsNullOrEmpty(lvl))
                        {
                            bool lvlLocal = File.Exists(Path.Combine(_engine.ActiveWtDir, lvl.Replace('/', '\\')));
                            _inspFiles.Items.Add("Level:    " + Path.GetFileName(lvl) + (lvlLocal ? " (installed)" : " (game stock)"));
                        }
                    }
                    _inspFiles.Items.Add("WT Tip:   Options > Other > Hangar scene: Regular");
                }
            }

            List<string> summaryParts = new List<string>();
            if (texCount > 0) summaryParts.Add(texCount + " Texture" + (texCount == 1 ? "" : "s"));
            if (bankCount > 0) summaryParts.Add(bankCount + " Sound Bank" + (bankCount == 1 ? "" : "s"));
            if (csvCount > 0) summaryParts.Add(csvCount + " Language File" + (csvCount == 1 ? "" : "s"));
            if (blkCount > 0) summaryParts.Add(blkCount + " Config" + (blkCount == 1 ? "" : "s"));
            if (imgCount > 0) summaryParts.Add(imgCount + " Image" + (imgCount == 1 ? "" : "s"));
            if (otherCount > 0) summaryParts.Add(otherCount + " Other");
            _inspFiles.Items.Add("Package:  " + (summaryParts.Count > 0 ? string.Join("  •  ", summaryParts.ToArray()) : mod.Files.Count + " files"));
            _inspFiles.Items.Add("──────────────────────────────────");

            int shown = 0;
            foreach (string f in mod.Files)
            {
                if (shown >= 18) break;
                string fn = Path.GetFileName(f.Replace('/', '\\'));
                string ext = Path.GetExtension(fn).ToLowerInvariant();
                string tag = "[FILE] ";
                if (ext == ".dds" || ext == ".tga") tag = "[TEX]  ";
                else if (ext == ".blk") tag = "[CFG]  ";
                else if (ext == ".bank") tag = "[SND]  ";
                else if (ext == ".csv") tag = "[LOC]  ";
                else if (ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".webp") tag = "[IMG]  ";
                _inspFiles.Items.Add(tag + ModEngine.CleanDisplayName(fn));
                shown++;
            }
            if (mod.Files.Count > shown)
                _inspFiles.Items.Add("... and " + (mod.Files.Count - shown) + " more (click Open Folder)");

            _btnToggle.Enabled = true;
            _btnMoveUp.Enabled = visIdx > 0;
            _btnMoveDown.Enabled = visIdx >= 0 && visIdx < _lastGridModIds.Count - 1;
            _btnRename.Enabled = true;
            _btnSetImg.Enabled = true;
            _btnOpenDir.Enabled = true;
            _btnOpenLive.Enabled = !string.IsNullOrEmpty(mod.WtLiveUrl);
            _btnReinstall.Enabled = true;
            if (string.Equals(mod.HealthStatus, "bugged", StringComparison.OrdinalIgnoreCase))
            {
                _btnReinstall.Text = "↻ Fix / Reinstall";
                _btnReinstall.NormalBg = Theme.BgSelected;
                _btnReinstall.BorderCol = Theme.AmberSoft;
                _btnReinstall.ForeColor = Theme.AmberSoft;
            }
            else if (mod.UpdateAvailable)
            {
                _btnReinstall.Text = "⬆ Update Mod";
                _btnReinstall.NormalBg = Theme.Emerald;
                _btnReinstall.BorderCol = Theme.EmeraldSoft;
                _btnReinstall.ForeColor = Color.White;
            }
            else
            {
                _btnReinstall.Text = "↻ Reinstall";
                _btnReinstall.NormalBg = Theme.BgSurface;
                _btnReinstall.BorderCol = Theme.BorderSubtle;
                _btnReinstall.ForeColor = Theme.TextPrimary;
            }
            _btnReinstall.Invalidate();
            _btnRemove.Enabled = true;
            _btnToggle.Text = mod.Enabled ? I18n.T("disable_mod") : I18n.T("enable_mod");
            _btnToggle.NormalBg = mod.Enabled ? Theme.Accent : Theme.Emerald;
            _btnToggle.HoverBg = mod.Enabled ? Theme.AccentHover : Theme.EmeraldHover;
            _btnToggle.BorderCol = mod.Enabled ? Theme.AccentSoft : Theme.EmeraldSoft;
            _btnToggle.Invalidate();
        }
    }

    // =========================================================================
    // Application Entry Point
    // =========================================================================
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)12288 | (SecurityProtocolType)3072 | (SecurityProtocolType)768; }
            catch { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768; }
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
            {
                MessageBox.Show(
                    "ThunderDock encountered an unexpected error:\r\n\r\n" + e.Exception.Message,
                    "ThunderDock", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                Exception ex = e.ExceptionObject as Exception;
                if (ex != null)
                    MessageBox.Show("ThunderDock error: " + ex.Message, "ThunderDock", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
