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
    internal static class NativeWin
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_CAPTION_COLOR = 35;
        private const int EM_SETCUEBANNER = 0x1501;

        public static void EnableDpiAwareness()
        {
            try { SetProcessDPIAware(); } catch { }
        }

        public static void ApplyDarkTitleBar(Form form, Color captionColor)
        {
            if (form == null || !form.IsHandleCreated) return;
            try
            {
                int dark = 1;
                if (DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int)) != 0)
                    DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref dark, sizeof(int));

                int colorRef = captionColor.R | (captionColor.G << 8) | (captionColor.B << 16);
                DwmSetWindowAttribute(form.Handle, DWMWA_CAPTION_COLOR, ref colorRef, sizeof(int));
            }
            catch { }
        }

        public static void ApplyAppIcon(Form form)
        {
            try
            {
                Icon ic = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (ic != null) form.Icon = ic;
            }
            catch { }
        }

        public static void SetPlaceholder(TextBox tb, string text)
        {
            if (tb == null || !tb.IsHandleCreated) return;
            try { SendMessage(tb.Handle, EM_SETCUEBANNER, (IntPtr)1, text); } catch { }
        }
    }

    // =========================================================================
    // Multi-Language Localization (8 Languages)
    // =========================================================================
    internal static class I18n
    {
        public static string Lang = "en";
        private static readonly Dictionary<string, Dictionary<string, string>> Dict = BuildDict();

        private static Dictionary<string, Dictionary<string, string>> BuildDict()
        {
            Dictionary<string, Dictionary<string, string>> d = new Dictionary<string, Dictionary<string, string>>();

            d["en"] = new Dictionary<string, string>
            {
                {"subtitle", "TACTICAL MOD LOADER"}, {"search_mods", "Search installed mods..."},
                {"library", "HANGAR LIBRARY"}, {"all_mods", "All Mods"}, {"userskins", "UserSkins"},
                {"sounds", "Sound Mods"}, {"localization", "Localization"}, {"usersights", "UserSights"},
                {"usermissions", "UserMissions"}, {"hangars", "Hangars"}, {"settings", "Settings"},
                {"wt_status", "GAME LINK"}, {"change_folder", "Game Folder"}, {"restore_cfg", "Restore config.blk"},
                {"play_wt", "Play WT"}, {"browse_live", "WT Live Store"}, {"add_zip", "+ Add Zip"},
                {"scan_folder", "Scan Folder"}, {"filter_all", "All"}, {"filter_on", "Active"},
                {"filter_off", "Disabled"}, {"disable_all", "Disable All"}, {"enable_all", "Enable All"},
                {"select_mod", "Select a Mod"}, {"select_hint", "Click any card to inspect, rename, change cover art, or switch ON/OFF."},
                {"disable_mod", "Disable Mod"}, {"enable_mod", "Enable Mod"}, {"rename", "Rename"},
                {"set_picture", "Set Cover"}, {"open_folder", "Open Folder"}, {"wt_live_post", "WT Live Post"},
                {"remove_mod", "Remove Mod"}, {"installed_files", "TRACKED FILES"},
                {"browse_card_sub", "Browse skins, sounds & sights\r\nwith 1-click install"},
                {"active", "Active"}, {"disabled", "Disabled"}, {"appearance", "Themes & UI"},
                {"language", "Language"}, {"automation", "Automation"}, {"game_data", "Game & Data"},
                {"save_close", "Save & Close"}, {"reset_defaults", "Reset Defaults"}
            };

            d["es"] = new Dictionary<string, string>
            {
                {"subtitle", "GESTOR TÁCTICO DE MODS"}, {"search_mods", "Buscar mods instalados..."},
                {"library", "BIBLIOTECA"}, {"all_mods", "Todos los Mods"}, {"userskins", "UserSkins"},
                {"sounds", "Sonidos"}, {"localization", "Localización"}, {"usersights", "Miras"},
                {"usermissions", "Misiones"}, {"hangars", "Hangares"}, {"settings", "Configuración"},
                {"wt_status", "ESTADO DEL JUEGO"}, {"change_folder", "Carpeta del Juego"}, {"restore_cfg", "Restaurar config.blk"},
                {"play_wt", "Jugar WT"}, {"browse_live", "Tienda WT Live"}, {"add_zip", "+ Añadir Zip"},
                {"scan_folder", "Escanear"}, {"filter_all", "Todos"}, {"filter_on", "Activos"},
                {"filter_off", "Inactivos"}, {"disable_all", "Desactivar Todo"}, {"enable_all", "Activar Todo"},
                {"select_mod", "Selecciona un Mod"}, {"select_hint", "Haz clic en una tarjeta para inspeccionar, renombrar o activar/desactivar."},
                {"disable_mod", "Desactivar Mod"}, {"enable_mod", "Activar Mod"}, {"rename", "Renombrar"},
                {"set_picture", "Portada"}, {"open_folder", "Abrir Carpeta"}, {"wt_live_post", "Ver en WT Live"},
                {"remove_mod", "Eliminar Mod"}, {"installed_files", "ARCHIVOS"},
                {"browse_card_sub", "Explora skins, sonidos y miras\r\ne instala en 1 clic"},
                {"active", "Activo"}, {"disabled", "Inactivo"}, {"appearance", "Temas y UI"},
                {"language", "Idioma"}, {"automation", "Automatización"}, {"game_data", "Juego y Datos"},
                {"save_close", "Guardar"}, {"reset_defaults", "Restablecer"}
            };

            d["de"] = new Dictionary<string, string>
            {
                {"subtitle", "TAKTISCHER MOD-LOADER"}, {"search_mods", "Installierte Mods suchen..."},
                {"library", "BIBLIOTHEK"}, {"all_mods", "Alle Mods"}, {"userskins", "UserSkins"},
                {"sounds", "Sound-Mods"}, {"localization", "Lokalisierung"}, {"usersights", "Visiere"},
                {"usermissions", "Missionen"}, {"hangars", "Hangars"}, {"settings", "Einstellungen"},
                {"wt_status", "SPIELVERBINDUNG"}, {"change_folder", "Spielordner"}, {"restore_cfg", "config.blk sichern"},
                {"play_wt", "WT Starten"}, {"browse_live", "WT Live Store"}, {"add_zip", "+ Zip"},
                {"scan_folder", "Scannen"}, {"filter_all", "Alle"}, {"filter_on", "Aktiv"},
                {"filter_off", "Aus"}, {"disable_all", "Alle aus"}, {"enable_all", "Alle an"},
                {"select_mod", "Mod auswählen"}, {"select_hint", "Klicke auf eine Karte zum Ansehen, Umbenennen oder Umschalten."},
                {"disable_mod", "Deaktivieren"}, {"enable_mod", "Aktivieren"}, {"rename", "Umbenennen"},
                {"set_picture", "Cover"}, {"open_folder", "Ordner"}, {"wt_live_post", "WT Live"},
                {"remove_mod", "Entfernen"}, {"installed_files", "DATEIEN"},
                {"browse_card_sub", "Skins, Sounds & Visiere\r\nmit 1 Klick installieren"},
                {"active", "Aktiv"}, {"disabled", "Aus"}, {"appearance", "Design & UI"},
                {"language", "Sprache"}, {"automation", "Automatik"}, {"game_data", "Spiel & Daten"},
                {"save_close", "Speichern"}, {"reset_defaults", "Standard"}
            };

            d["fr"] = new Dictionary<string, string>
            {
                {"subtitle", "CHARGEUR DE MODS WT"}, {"search_mods", "Rechercher des mods..."},
                {"library", "BIBLIOTHÈQUE"}, {"all_mods", "Tous les Mods"}, {"userskins", "UserSkins"},
                {"sounds", "Audio"}, {"localization", "Localisation"}, {"usersights", "Viseurs"},
                {"usermissions", "Missions"}, {"hangars", "Hangars"}, {"settings", "Paramètres"},
                {"wt_status", "LIEN DU JEU"}, {"change_folder", "Dossier du Jeu"}, {"restore_cfg", "Restaurer config.blk"},
                {"play_wt", "Jouer WT"}, {"browse_live", "WT Live"}, {"add_zip", "+ Zip"},
                {"scan_folder", "Scanner"}, {"filter_all", "Tous"}, {"filter_on", "Actifs"},
                {"filter_off", "Inactifs"}, {"disable_all", "Tout désactiver"}, {"enable_all", "Tout activer"},
                {"select_mod", "Sélectionner"}, {"select_hint", "Cliquez sur une carte pour inspecter, renommer ou basculer ON/OFF."},
                {"disable_mod", "Désactiver"}, {"enable_mod", "Activer"}, {"rename", "Renommer"},
                {"set_picture", "Image"}, {"open_folder", "Dossier"}, {"wt_live_post", "Post WT Live"},
                {"remove_mod", "Supprimer"}, {"installed_files", "FICHIERS"},
                {"browse_card_sub", "Skins, sons & viseurs\r\ninstallation en 1 clic"},
                {"active", "Actif"}, {"disabled", "Inactif"}, {"appearance", "Thèmes & UI"},
                {"language", "Langue"}, {"automation", "Automatisation"}, {"game_data", "Jeu & Données"},
                {"save_close", "Enregistrer"}, {"reset_defaults", "Réinitialiser"}
            };

            d["ru"] = new Dictionary<string, string>
            {
                {"subtitle", "МЕНЕДЖЕР МОДОВ WT"}, {"search_mods", "Поиск модов..."},
                {"library", "БИБЛИОТЕКА"}, {"all_mods", "Все моды"}, {"userskins", "Камуфляжи"},
                {"sounds", "Звуки"}, {"localization", "Локализация"}, {"usersights", "Прицелы"},
                {"usermissions", "Миссии"}, {"hangars", "Ангары"}, {"settings", "Настройки"},
                {"wt_status", "ИГРА"}, {"change_folder", "Папка игры"}, {"restore_cfg", "Сброс config.blk"},
                {"play_wt", "Играть WT"}, {"browse_live", "Каталог WT Live"}, {"add_zip", "+ Архив"},
                {"scan_folder", "Сканировать"}, {"filter_all", "Все"}, {"filter_on", "Вкл"},
                {"filter_off", "Выкл"}, {"disable_all", "Выкл. все"}, {"enable_all", "Вкл. все"},
                {"select_mod", "Выберите мод"}, {"select_hint", "Нажмите на карточку мода для просмотра, переименования или включения."},
                {"disable_mod", "Выключить"}, {"enable_mod", "Включить"}, {"rename", "Имя"},
                {"set_picture", "Обложка"}, {"open_folder", "Папка"}, {"wt_live_post", "WT Live"},
                {"remove_mod", "Удалить"}, {"installed_files", "ФАЙЛЫ"},
                {"browse_card_sub", "Камуфляжи, звуки и прицелы\r\nустановка в 1 клик"},
                {"active", "Активен"}, {"disabled", "Откл"}, {"appearance", "Темы и UI"},
                {"language", "Язык"}, {"automation", "Автоматика"}, {"game_data", "Игра и данные"},
                {"save_close", "Сохранить"}, {"reset_defaults", "Сбросить"}
            };

            d["zh"] = new Dictionary<string, string>
            {
                {"subtitle", "战术模组管理器"}, {"search_mods", "搜索已安装的模组..."},
                {"library", "机库模组"}, {"all_mods", "全部模组"}, {"userskins", "涂装"},
                {"sounds", "音效包"}, {"localization", "本地化"}, {"usersights", "瞄具"},
                {"usermissions", "任务"}, {"hangars", "机库"}, {"settings", "设置"},
                {"wt_status", "游戏状态"}, {"change_folder", "游戏目录"}, {"restore_cfg", "还原 config.blk"},
                {"play_wt", "启动游戏"}, {"browse_live", "WT Live 商店"}, {"add_zip", "+ 压缩包"},
                {"scan_folder", "扫描目录"}, {"filter_all", "全部"}, {"filter_on", "已启用"},
                {"filter_off", "已禁用"}, {"disable_all", "全部禁用"}, {"enable_all", "全部启用"},
                {"select_mod", "选择模组"}, {"select_hint", "点击任意模组卡片以预览、重命名、更换封面或开关。"},
                {"disable_mod", "禁用模组"}, {"enable_mod", "启用模组"}, {"rename", "重命名"},
                {"set_picture", "更换封面"}, {"open_folder", "打开目录"}, {"wt_live_post", "WT Live"},
                {"remove_mod", "删除模组"}, {"installed_files", "已跟踪文件"},
                {"browse_card_sub", "一键搜索并安装\r\n涂装、语音和瞄具"},
                {"active", "已启用"}, {"disabled", "已禁用"}, {"appearance", "主题与界面"},
                {"language", "语言"}, {"automation", "自动化"}, {"game_data", "游戏与数据"},
                {"save_close", "保存关闭"}, {"reset_defaults", "恢复默认"}
            };

            d["ja"] = new Dictionary<string, string>
            {
                {"subtitle", "タクティカルMOD管理"}, {"search_mods", "Modを検索..."},
                {"library", "ライブラリ"}, {"all_mods", "すべて"}, {"userskins", "スキン"},
                {"sounds", "サウンド"}, {"localization", "言語Mod"}, {"usersights", "照準器"},
                {"usermissions", "ミッション"}, {"hangars", "ハンガー"}, {"settings", "設定"},
                {"wt_status", "ゲーム連携"}, {"change_folder", "ゲームフォルダ"}, {"restore_cfg", "config.blk復元"},
                {"play_wt", "WT起動"}, {"browse_live", "WT Liveストア"}, {"add_zip", "+ Zip"},
                {"scan_folder", "スキャン"}, {"filter_all", "すべて"}, {"filter_on", "有効"},
                {"filter_off", "無効"}, {"disable_all", "すべて無効"}, {"enable_all", "すべて有効"},
                {"select_mod", "Modを選択"}, {"select_hint", "カードをクリックして確認・名前変更・ON/OFF切替ができます。"},
                {"disable_mod", "無効化"}, {"enable_mod", "有効化"}, {"rename", "名前変更"},
                {"set_picture", "カバー画像"}, {"open_folder", "フォルダ"}, {"wt_live_post", "WT Live"},
                {"remove_mod", "削除"}, {"installed_files", "管理ファイル"},
                {"browse_card_sub", "スキン・サウンド・照準器を\r\nワンクリックで導入"},
                {"active", "有効"}, {"disabled", "無効"}, {"appearance", "テーマとUI"},
                {"language", "言語"}, {"automation", "自動化"}, {"game_data", "ゲームとデータ"},
                {"save_close", "保存"}, {"reset_defaults", "初期化"}
            };

            d["pt"] = new Dictionary<string, string>
            {
                {"subtitle", "GERENCIADOR TÁTICO WT"}, {"search_mods", "Pesquisar mods..."},
                {"library", "BIBLIOTECA"}, {"all_mods", "Todos os Mods"}, {"userskins", "UserSkins"},
                {"sounds", "Sons"}, {"localization", "Localização"}, {"usersights", "Miras"},
                {"usermissions", "Missões"}, {"hangars", "Hangares"}, {"settings", "Configurações"},
                {"wt_status", "STATUS DO JOGO"}, {"change_folder", "Pasta do Jogo"}, {"restore_cfg", "Restaurar config.blk"},
                {"play_wt", "Jogar WT"}, {"browse_live", "Loja WT Live"}, {"add_zip", "+ Zip"},
                {"scan_folder", "Escanear"}, {"filter_all", "Todos"}, {"filter_on", "Ativos"},
                {"filter_off", "Inativos"}, {"disable_all", "Desativar Tudo"}, {"enable_all", "Ativar Tudo"},
                {"select_mod", "Selecione um Mod"}, {"select_hint", "Clique em um card para visualizar, renomear ou ativar/desativar."},
                {"disable_mod", "Desativar"}, {"enable_mod", "Ativar"}, {"rename", "Renomear"},
                {"set_picture", "Capa"}, {"open_folder", "Abrir Pasta"}, {"wt_live_post", "WT Live"},
                {"remove_mod", "Remover"}, {"installed_files", "ARQUIVOS"},
                {"browse_card_sub", "Skins, sons e miras\r\ninstale em 1 clique"},
                {"active", "Ativo"}, {"disabled", "Inativo"}, {"appearance", "Temas e UI"},
                {"language", "Idioma"}, {"automation", "Automação"}, {"game_data", "Jogo e Dados"},
                {"save_close", "Salvar"}, {"reset_defaults", "Padrões"}
            };

            return d;
        }

        public static string T(string key)
        {
            Dictionary<string, string> table;
            if (Dict.TryGetValue(Lang, out table) && table.ContainsKey(key)) return table[key];
            if (Dict["en"].ContainsKey(key)) return Dict["en"][key];
            return key;
        }
    }

    // =========================================================================
    // Signature Tactical Theme Engine ("Afterburner Crimson & Gunmetal" Default)
    // =========================================================================
    // =========================================================================
    // Modern Windows File Explorer Folder Picker (IFileDialog + FOS_PICKFOLDERS)
    // =========================================================================
    internal static class ModernFolderPicker
    {
        private const uint FOS_NOCHANGEDIR = 0x00000008;
        private const uint FOS_PICKFOLDERS = 0x00000020;
        private const uint FOS_FORCEFILESYSTEM = 0x00000040;
        private const uint SIGDN_FILESYSPATH = 0x80058000;

        [ComImport]
        [Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")]
        private class FileOpenDialogRCW { }

        [ComImport]
        [Guid("42f85136-db7e-439c-85f1-e4075d135fc8")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileDialog
        {
            [PreserveSig] int Show(IntPtr parent);
            void SetFileTypes(uint cFileTypes, IntPtr rgFilterSpec);
            void SetFileTypeIndex(uint iFileType);
            void GetFileTypeIndex(out uint piFileType);
            void Advise(IntPtr pfde, out uint pdwCookie);
            void Unadvise(uint dwCookie);
            void SetOptions(uint fos);
            void GetOptions(out uint pfos);
            void SetDefaultFolder(IShellItem psi);
            void SetFolder(IShellItem psi);
            void GetFolder(out IShellItem ppsi);
            void GetCurrentSelection(out IShellItem ppsi);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string pszName);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string pszTitle);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string pszText);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string pszLabel);
            void GetResult(out IShellItem ppsi);
        }

        [ComImport]
        [Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem
        {
            void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
            void GetParent(out IShellItem ppsi);
            void GetDisplayName(uint sigdnName, [MarshalAs(UnmanagedType.LPWStr)] out string ppszName);
            void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
            void Compare(IShellItem psi, uint hint, out int piOrder);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        private static extern int SHCreateItemFromParsingName(string pszPath, IntPtr pbc, ref Guid riid, out IShellItem ppv);

        public static string PickFolder(IWin32Window owner, string title, string initialDir)
        {
            IFileDialog dialog = null;
            IShellItem initItem = null;
            IShellItem resultItem = null;
            try
            {
                dialog = (IFileDialog)new FileOpenDialogRCW();
                uint opts;
                dialog.GetOptions(out opts);
                dialog.SetOptions(opts | FOS_PICKFOLDERS | FOS_FORCEFILESYSTEM | FOS_NOCHANGEDIR);
                if (!string.IsNullOrEmpty(title)) dialog.SetTitle(title);

                if (!string.IsNullOrEmpty(initialDir) && Directory.Exists(initialDir))
                {
                    Guid shellItemGuid = new Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe");
                    if (SHCreateItemFromParsingName(initialDir, IntPtr.Zero, ref shellItemGuid, out initItem) == 0 && initItem != null)
                        dialog.SetFolder(initItem);
                }

                IntPtr hwnd = owner != null ? owner.Handle : IntPtr.Zero;
                int hr = dialog.Show(hwnd);
                if (hr != 0) return null;

                dialog.GetResult(out resultItem);
                if (resultItem != null)
                {
                    string path;
                    resultItem.GetDisplayName(SIGDN_FILESYSPATH, out path);
                    return path;
                }
                return null;
            }
            catch
            {
                using (FolderBrowserDialog fbd = new FolderBrowserDialog { Description = title ?? "Select folder", SelectedPath = initialDir ?? "" })
                {
                    return fbd.ShowDialog(owner) == DialogResult.OK ? fbd.SelectedPath : null;
                }
            }
            finally
            {
                if (resultItem != null) try { Marshal.FinalReleaseComObject(resultItem); } catch { }
                if (initItem != null) try { Marshal.FinalReleaseComObject(initItem); } catch { }
                if (dialog != null) try { Marshal.FinalReleaseComObject(dialog); } catch { }
            }
        }
    }

    internal static class Theme
    {
        public static Color BgWindow     = Color.FromArgb(11, 13, 17);   // #0B0D11 Gunmetal Obsidian
        public static Color BgSidebar    = Color.FromArgb(18, 21, 28);   // #12151C Cockpit Carbon
        public static Color BgSurface    = Color.FromArgb(24, 28, 38);   // #181C26 Armor Plate
        public static Color BgSurfaceHov = Color.FromArgb(32, 38, 52);   // #202634
        public static Color BgInput      = Color.FromArgb(13, 16, 22);   // #0D1016
        public static Color BgSelected   = Color.FromArgb(46, 20, 26);   // #2E141A Deep Crimson Tint

        public static Color BorderSubtle = Color.FromArgb(38, 44, 58);   // #262C3A
        public static Color BorderHover  = Color.FromArgb(84, 52, 62);
        public static Color BorderAccent = Color.FromArgb(230, 57, 70);  // #E63946 Afterburner Crimson

        public static Color Accent       = Color.FromArgb(230, 57, 70);  // #E63946
        public static Color AccentHover  = Color.FromArgb(204, 41, 54);
        public static Color AccentSoft   = Color.FromArgb(255, 107, 118);
        public static Color AccentGlow2  = Color.FromArgb(245, 158, 11); // HUD Amber Secondary

        public static readonly Color Emerald      = Color.FromArgb(16, 185, 129);
        public static readonly Color EmeraldHover = Color.FromArgb(5, 150, 105);
        public static readonly Color EmeraldSoft  = Color.FromArgb(52, 211, 153);
        public static readonly Color AmberSoft    = Color.FromArgb(251, 191, 36);
        public static Color Amber = Color.FromArgb(217, 119, 6);

        public static readonly Color DangerBg     = Color.FromArgb(56, 18, 28);
        public static readonly Color DangerHover  = Color.FromArgb(153, 27, 56);
        public static readonly Color DangerBorder = Color.FromArgb(136, 36, 58);
        public static readonly Color DangerText   = Color.FromArgb(253, 164, 175);

        public static readonly Color TextPrimary  = Color.FromArgb(242, 245, 250);
        public static readonly Color TextMuted    = Color.FromArgb(148, 158, 178);
        public static readonly Color TextDim      = Color.FromArgb(96, 106, 126);

        public static void ApplySettings(AppSettings s)
        {
            if (s == null) return;
            I18n.Lang = string.IsNullOrEmpty(s.Language) ? "en" : s.Language;

            switch ((s.ThemePreset ?? "afterburner").ToLowerInvariant())
            {
                case "nightvision":
                    BgWindow     = Color.FromArgb(8, 12, 10);
                    BgSidebar    = Color.FromArgb(13, 19, 16);
                    BgSurface    = Color.FromArgb(19, 28, 24);
                    BgSurfaceHov = Color.FromArgb(26, 39, 33);
                    BgInput      = Color.FromArgb(10, 15, 12);
                    BgSelected   = Color.FromArgb(16, 46, 36);
                    BorderSubtle = Color.FromArgb(30, 48, 40);
                    BorderHover  = Color.FromArgb(46, 86, 68);
                    Accent       = Color.FromArgb(16, 185, 129);
                    AccentHover  = Color.FromArgb(5, 150, 105);
                    AccentSoft   = Color.FromArgb(52, 211, 153);
                    AccentGlow2  = Color.FromArgb(6, 182, 212);
                    break;
                case "hudcyan":
                    BgWindow     = Color.FromArgb(9, 14, 20);
                    BgSidebar    = Color.FromArgb(14, 21, 30);
                    BgSurface    = Color.FromArgb(20, 30, 42);
                    BgSurfaceHov = Color.FromArgb(28, 42, 58);
                    BgInput      = Color.FromArgb(11, 17, 24);
                    BgSelected   = Color.FromArgb(14, 44, 58);
                    BorderSubtle = Color.FromArgb(32, 48, 66);
                    BorderHover  = Color.FromArgb(44, 88, 114);
                    Accent       = Color.FromArgb(6, 182, 212);
                    AccentHover  = Color.FromArgb(8, 145, 178);
                    AccentSoft   = Color.FromArgb(56, 218, 244);
                    AccentGlow2  = Color.FromArgb(59, 130, 246);
                    break;
                case "desert":
                    BgWindow     = Color.FromArgb(15, 13, 11);
                    BgSidebar    = Color.FromArgb(23, 20, 17);
                    BgSurface    = Color.FromArgb(32, 28, 23);
                    BgSurfaceHov = Color.FromArgb(44, 38, 31);
                    BgInput      = Color.FromArgb(18, 16, 13);
                    BgSelected   = Color.FromArgb(54, 38, 18);
                    BorderSubtle = Color.FromArgb(52, 45, 36);
                    BorderHover  = Color.FromArgb(104, 78, 42);
                    Accent       = Color.FromArgb(245, 158, 11);
                    AccentHover  = Color.FromArgb(217, 119, 6);
                    AccentSoft   = Color.FromArgb(252, 200, 72);
                    AccentGlow2  = Color.FromArgb(230, 57, 70);
                    break;
                case "stealth":
                    BgWindow     = Color.FromArgb(12, 10, 18);
                    BgSidebar    = Color.FromArgb(19, 16, 28);
                    BgSurface    = Color.FromArgb(27, 23, 40);
                    BgSurfaceHov = Color.FromArgb(38, 32, 56);
                    BgInput      = Color.FromArgb(15, 13, 22);
                    BgSelected   = Color.FromArgb(44, 28, 76);
                    BorderSubtle = Color.FromArgb(46, 39, 68);
                    BorderHover  = Color.FromArgb(86, 66, 132);
                    Accent       = Color.FromArgb(139, 92, 246);
                    AccentHover  = Color.FromArgb(124, 58, 237);
                    AccentSoft   = Color.FromArgb(178, 148, 252);
                    AccentGlow2  = Color.FromArgb(236, 72, 153);
                    break;
                case "cobalt":
                    BgWindow     = Color.FromArgb(10, 14, 24);
                    BgSidebar    = Color.FromArgb(15, 21, 35);
                    BgSurface    = Color.FromArgb(21, 29, 47);
                    BgSurfaceHov = Color.FromArgb(28, 40, 64);
                    BgInput      = Color.FromArgb(12, 17, 29);
                    BgSelected   = Color.FromArgb(24, 42, 76);
                    BorderSubtle = Color.FromArgb(34, 48, 76);
                    BorderHover  = Color.FromArgb(62, 92, 146);
                    Accent       = Color.FromArgb(59, 130, 246);
                    AccentHover  = Color.FromArgb(37, 99, 235);
                    AccentSoft   = Color.FromArgb(96, 165, 250);
                    AccentGlow2  = Color.FromArgb(6, 182, 212);
                    break;
                default: // afterburner (Signature Gunmetal + Afterburner Crimson + HUD Amber)
                    BgWindow     = Color.FromArgb(11, 13, 17);
                    BgSidebar    = Color.FromArgb(18, 21, 28);
                    BgSurface    = Color.FromArgb(24, 28, 38);
                    BgSurfaceHov = Color.FromArgb(32, 38, 52);
                    BgInput      = Color.FromArgb(13, 16, 22);
                    BgSelected   = Color.FromArgb(48, 20, 26);
                    BorderSubtle = Color.FromArgb(38, 44, 58);
                    BorderHover  = Color.FromArgb(96, 50, 60);
                    Accent       = Color.FromArgb(230, 57, 70);
                    AccentHover  = Color.FromArgb(204, 41, 54);
                    AccentSoft   = Color.FromArgb(255, 112, 122);
                    AccentGlow2  = Color.FromArgb(245, 158, 11);
                    break;
            }
            BorderAccent = Accent;
        }

        public static Color[] GetBadgeColors(string modType)
        {
            switch ((modType ?? "").ToLowerInvariant())
            {
                case "userskin":     return new Color[] { Color.FromArgb(20, 54, 90),  Color.FromArgb(125, 211, 252) };
                case "sound":        return new Color[] { Color.FromArgb(56, 24, 96),  Color.FromArgb(216, 180, 254) };
                case "localization": return new Color[] { Color.FromArgb(72, 42, 12),  Color.FromArgb(252, 211, 77)  };
                case "usersight":    return new Color[] { Color.FromArgb(12, 62, 62),  Color.FromArgb(94, 234, 212)  };
                case "usermission":  return new Color[] { Color.FromArgb(78, 20, 44),  Color.FromArgb(253, 164, 175) };
                case "hangar":       return new Color[] { Color.FromArgb(38, 34, 92),  Color.FromArgb(165, 180, 252) };
                default:             return new Color[] { Color.FromArgb(34, 40, 54),  Color.FromArgb(203, 213, 225) };
            }
        }

        public static string GetTypeLabel(string modType)
        {
            switch ((modType ?? "").ToLowerInvariant())
            {
                case "userskin":     return "SKIN";
                case "sound":        return "SOUND";
                case "localization": return "LOC";
                case "usersight":    return "SIGHT";
                case "usermission":  return "MISSION";
                case "hangar":       return "HANGAR";
                default:             return "MOD";
            }
        }

        public static GraphicsPath RoundedRect(Rectangle r, int rad)
        {
            GraphicsPath gp = new GraphicsPath();
            if (rad <= 0 || r.Width <= 0 || r.Height <= 0)
            {
                gp.AddRectangle(r);
                return gp;
            }
            int d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            gp.AddArc(r.X, r.Y, d, d, 180, 90);
            gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            gp.CloseFigure();
            return gp;
        }

        public static GraphicsPath TopRoundedRect(Rectangle r, int rad)
        {
            GraphicsPath gp = new GraphicsPath();
            if (rad <= 0 || r.Width <= 0 || r.Height <= 0)
            {
                gp.AddRectangle(r);
                return gp;
            }
            int d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            gp.AddArc(r.X, r.Y, d, d, 180, 90);
            gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            gp.AddLine(r.Right, r.Y + rad, r.Right, r.Bottom);
            gp.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            gp.CloseFigure();
            return gp;
        }

        public static Bitmap ResizeCover(Image src, int targetW, int targetH)
        {
            if (src == null || targetW <= 0 || targetH <= 0) return null;
            float scale = Math.Max((float)targetW / src.Width, (float)targetH / src.Height);
            int drawW = (int)Math.Ceiling(src.Width * scale);
            int drawH = (int)Math.Ceiling(src.Height * scale);
            int drawX = (targetW - drawW) / 2;
            int drawY = (targetH - drawH) / 2;

            Bitmap bmp = new Bitmap(targetW, targetH, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(src, drawX, drawY, drawW, drawH);
            }
            return bmp;
        }

        public static Bitmap ResizeContainFull(Image src, int targetW, int targetH)
        {
            if (src == null || targetW <= 0 || targetH <= 0) return null;
            Bitmap bmp = new Bitmap(targetW, targetH, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.FromArgb(16, 19, 26));

                // Soft dimmed ambient backdrop from the skin itself so vertical/wide margins blend cleanly
                float coverScale = Math.Max((float)targetW / src.Width, (float)targetH / src.Height);
                int bgW = Math.Max(1, (int)Math.Ceiling(src.Width * coverScale));
                int bgH = Math.Max(1, (int)Math.Ceiling(src.Height * coverScale));
                int bgX = (targetW - bgW) / 2;
                int bgY = (targetH - bgH) / 2;
                using (ImageAttributes ia = new ImageAttributes())
                {
                    ColorMatrix cm = new ColorMatrix();
                    cm.Matrix33 = 0.24f;
                    ia.SetColorMatrix(cm, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                    g.DrawImage(src, new Rectangle(bgX, bgY, bgW, bgH), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, ia);
                }
                using (SolidBrush dim = new SolidBrush(Color.FromArgb(88, 10, 12, 18)))
                    g.FillRectangle(dim, 0, 0, targetW, targetH);

                // Draw 100% of the full uncropped image centered inside the frame
                float containScale = Math.Min((float)targetW / src.Width, (float)targetH / src.Height);
                int drawW = Math.Max(1, (int)Math.Round(src.Width * containScale));
                int drawH = Math.Max(1, (int)Math.Round(src.Height * containScale));
                int drawX = (targetW - drawW) / 2;
                int drawY = (targetH - drawH) / 2;
                g.DrawImage(src, drawX, drawY, drawW, drawH);
            }
            return bmp;
        }

        private static Rectangle FindAlphaBounds(Bitmap bmp)
        {
            int w = bmp.Width;
            int h = bmp.Height;
            int minX = w, minY = h, maxX = -1, maxY = -1;
            int step = Math.Max(1, Math.Min(w, h) / 120);
            for (int y = 0; y < h; y += step)
            {
                for (int x = 0; x < w; x += step)
                {
                    if (bmp.GetPixel(x, y).A > 18)
                    {
                        if (x < minX) minX = x;
                        if (y < minY) minY = y;
                        if (x > maxX) maxX = x;
                        if (y > maxY) maxY = y;
                    }
                }
            }
            if (maxX <= minX || maxY <= minY) return new Rectangle(0, 0, w, h);
            int pad = step * 2;
            minX = Math.Max(0, minX - pad);
            minY = Math.Max(0, minY - pad);
            maxX = Math.Min(w - 1, maxX + pad);
            maxY = Math.Min(h - 1, maxY + pad);
            return new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        public static Bitmap ResizeVehicleStudio(Image src, int targetW, int targetH)
        {
            if (src == null || targetW <= 0 || targetH <= 0) return null;
            Bitmap bmp = new Bitmap(targetW, targetH, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                // Sleek dark hangar studio backdrop matching Ask3lad Test Drive
                Rectangle bgRect = new Rectangle(0, 0, targetW, targetH);
                using (LinearGradientBrush bg = new LinearGradientBrush(bgRect, Color.FromArgb(30, 37, 48), Color.FromArgb(15, 19, 26), 90f))
                    g.FillRectangle(bg, bgRect);

                // Subtle soft spotlight behind the vehicle
                using (GraphicsPath gp = new GraphicsPath())
                {
                    gp.AddEllipse(targetW * 0.08f, targetH * 0.05f, targetW * 0.84f, targetH * 0.88f);
                    using (PathGradientBrush pgb = new PathGradientBrush(gp))
                    {
                        pgb.CenterColor = Color.FromArgb(38, 120, 148, 185);
                        pgb.SurroundColors = new Color[] { Color.FromArgb(0, 15, 19, 26) };
                        g.FillPath(pgb, gp);
                    }
                }

                // Soft dark ground shadow under the vehicle
                using (SolidBrush shadow = new SolidBrush(Color.FromArgb(65, 0, 0, 0)))
                    g.FillEllipse(shadow, targetW * 0.14f, targetH * 0.72f, targetW * 0.72f, targetH * 0.18f);

                Bitmap srcBmp = src as Bitmap;
                Rectangle crop = srcBmp != null ? FindAlphaBounds(srcBmp) : new Rectangle(0, 0, src.Width, src.Height);
                float availW = Math.Max(10f, targetW - 16f);
                float availH = Math.Max(10f, targetH - 14f);
                float scale = Math.Min(availW / crop.Width, availH / crop.Height);
                int drawW = Math.Max(1, (int)Math.Round(crop.Width * scale));
                int drawH = Math.Max(1, (int)Math.Round(crop.Height * scale));
                int drawX = (targetW - drawW) / 2;
                int drawY = (targetH - drawH) / 2 + 2;

                g.DrawImage(src, new Rectangle(drawX, drawY, drawW, drawH), crop, GraphicsUnit.Pixel);
            }
            return bmp;
        }

        public static void DisposeChildren(Control parent)
        {
            if (parent == null) return;
            while (parent.Controls.Count > 0)
            {
                Control c = parent.Controls[0];
                parent.Controls.RemoveAt(0);
                DisposeControlTree(c);
            }
        }

        public static void DisposeControlTree(Control c)
        {
            if (c == null) return;
            PictureBox pb = c as PictureBox;
            if (pb != null && pb.Image != null)
            {
                Image img = pb.Image;
                pb.Image = null;
                try { img.Dispose(); } catch { }
            }
            CoverImageBox cib = c as CoverImageBox;
            if (cib != null) cib.ClearImage();

            while (c.Controls.Count > 0)
            {
                Control child = c.Controls[0];
                c.Controls.RemoveAt(0);
                DisposeControlTree(child);
            }
            try { c.Dispose(); } catch { }
        }
    }

    // =========================================================================
    // Data Models & Settings
    // =========================================================================
}
