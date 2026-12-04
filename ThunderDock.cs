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
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ThunderDock
{
    // =========================================================================
    // Native Windows 11 Dark Title Bar, DPI Awareness & Cue Banner Helpers
    // =========================================================================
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
    public class AppSettings
    {
        public string ThemePreset { get; set; }
        public string CardDensity { get; set; }
        public string Language { get; set; }
        public string CustomDownloadsDir { get; set; }
        public string UpdateUrl { get; set; }
        public bool WatchDownloads { get; set; }
        public bool AutoInstallDownloads { get; set; }
        public bool AutoApplyDownloadedUpdates { get; set; }
        public bool AutoCheckUpdates { get; set; }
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
            UpdateUrl = "https://github.com/Jay4DOT/ThunderDock---War-Thunder-Mod-Manager";
            WatchDownloads = true;
            AutoInstallDownloads = false;
            AutoApplyDownloadedUpdates = true;
            AutoCheckUpdates = true;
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
            return true;
        }

        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        private string ReadText()
        {
            return Exists ? File.ReadAllText(_configPath, Utf8NoBom) : "";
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
            Regex keyRx = new Regex(@"(?m)^[ 	]*" + Regex.Escape(key) + @"\s*=\s*[^
]*
?
?");
            if (!keyRx.IsMatch(body)) return false;
            string newBody = keyRx.Replace(body, "");
            WriteText(text.Substring(0, span[1] + 1) + newBody + text.Substring(span[2]));
            return true;
        }

        public bool IsSoundEnabled { get { return GetBlockFlag("sound", "enable_mod:b") == "yes"; } }
        public bool IsLocalizationEnabled { get { return GetBlockFlag("debug", "testLocalization:b") == "yes"; } }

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
                    if (n.Contains("aircraft_gui") || n.Contains("crew") || n.Contains("weapons")) return 2;
                    return 1;
                })
                .Take(8)
                .ToList();

            foreach (string bf in prioritizedBanks)
                corpus.Append(ExtractAsciiSample(bf)).Append(' ');

            string text = corpus.ToString();

            List<string> detected = new List<string>();
            if (Regex.IsMatch(text, @"\b(opex|iwsm)\b") || text.Contains("operation exterieur"))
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
                    DisplayName = "Full Sound Overhaul Pack (RCSM-style)",
                    Summary = "Full Overhaul (" + bankNames.Count + " .bank) • " + subStr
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
    public class ModEngine
    {
        public static readonly string AppDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".thunderdock");
        public static readonly string ManifestPath = Path.Combine(AppDataDir, "manifest.json");
        public static readonly string DisabledDir = Path.Combine(AppDataDir, "disabled_mods");
        public static readonly string DevDisabledDir = Path.Combine(AppDataDir, "disabled_mods_dev");
        public static readonly string ThumbsDir = Path.Combine(AppDataDir, "thumbnails");
        public static readonly string StagingDir = Path.Combine(AppDataDir, "staging");
        public static readonly string CookieJarPath = Path.Combine(AppDataDir, "wtlive_cookies.txt");
        public static readonly string DefaultDownloadsDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 32 * 1024 * 1024 };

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
                    ManifestData m = Json.Deserialize<ManifestData>(File.ReadAllText(ManifestPath, Encoding.UTF8));
                    if (m != null)
                    {
                        if (m.Mods == null) m.Mods = new List<ModRecord>();
                        if (m.DevMods == null) m.DevMods = new List<ModRecord>();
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
            File.WriteAllText(ManifestPath, Json.Serialize(Data), Encoding.UTF8);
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
                @"C:\Program Files (x86)\WinRAR\UnRAR.exe"
            };
            foreach (string tool in extractors)
            {
                if (!File.Exists(tool)) continue;
                bool isUnrar = Path.GetFileName(tool).Equals("UnRAR.exe", StringComparison.OrdinalIgnoreCase);
                string args = isUnrar
                    ? "x -o+ \"" + archivePath + "\" \"" + destDir + "\\\""
                    : "x -y \"-o" + destDir + "\" \"" + archivePath + "\"";
                ProcessStartInfo psi = new ProcessStartInfo(tool, args);
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit();
                    if (p.ExitCode == 0) return;
                }
            }
            throw new InvalidOperationException(
                "Cannot extract '" + Path.GetFileName(archivePath) + "' (" + ext + "). .zip works built-in; install free 7-Zip for .7z/.rar files.");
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

        private static string[] DetectModType(string workDir)
        {
            List<string> files = Directory.GetFiles(workDir, "*", SearchOption.AllDirectories)
                .Where(f => !f.Contains("__MACOSX")).ToList();
            if (files.Count == 0) return new string[] { "userskin", "Empty archive" };

            HashSet<string> exts = new HashSet<string>(files.Select(f => Path.GetExtension(f).ToLowerInvariant()));
            if (exts.Contains(".bank")) return new string[] { "sound", "FMOD .bank sound mod" };
            if (exts.Contains(".csv") && !exts.Contains(".dds") && !exts.Contains(".tga"))
                return new string[] { "localization", "CSV localization files" };
            if (exts.Contains(".dds") || exts.Contains(".tga"))
                return new string[] { "userskin", "DDS / TGA skin textures" };

            foreach (string blk in files.Where(f => f.EndsWith(".blk", StringComparison.OrdinalIgnoreCase)).Take(5))
            {
                string lp = blk.ToLowerInvariant();
                if (lp.Contains("usersights")) return new string[] { "usersight", "UserSights folder" };
                if (lp.Contains("usermissions")) return new string[] { "usermission", "UserMissions folder" };
                string sample = "";
                try { sample = File.ReadAllText(blk); } catch { }
                if (sample.Length > 4096) sample = sample.Substring(0, 4096);
                sample = sample.ToLowerInvariant();
                if (Path.GetFileName(lp).Contains("hangar") || sample.Contains("camerapos"))
                    return new string[] { "hangar", "Custom hangar .blk" };
                if (sample.Contains("crosshairhorvert") || sample.Contains("drawlines") || sample.Contains("drawcircles"))
                    return new string[] { "usersight", "Custom tank sight .blk" };
                if (sample.Contains("mission_settings") || sample.Contains("triggers{"))
                    return new string[] { "usermission", "Custom mission .blk" };
            }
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

        private void PruneEmptyParents(string filePath)
        {
            if (string.IsNullOrEmpty(ActiveWtDir)) return;
            string rootNorm = Path.GetFullPath(ActiveWtDir).TrimEnd('\\', '/').ToLowerInvariant();
            string[] protectedRoots = new string[]
            {
                rootNorm,
                Path.Combine(rootNorm, "userskins"),
                Path.Combine(rootNorm, "usersights"),
                Path.Combine(rootNorm, "usermissions"),
                Path.Combine(rootNorm, "sound"),
                Path.Combine(rootNorm, "sound\\mod"),
                Path.Combine(rootNorm, "lang")
            };
            string dir = Path.GetDirectoryName(filePath);
            while (!string.IsNullOrEmpty(dir))
            {
                string norm = Path.GetFullPath(dir).TrimEnd('\\', '/').ToLowerInvariant();
                if (protectedRoots.Contains(norm) || !norm.StartsWith(rootNorm)) break;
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
                else if (Path.GetExtension(sourcePath).Equals(".bank", StringComparison.OrdinalIgnoreCase))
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
                }

                string modName = CleanDisplayName(string.IsNullOrWhiteSpace(customName) ? defaultName : customName.Trim());
                string[] det = DetectModType(workDir);
                string modType = det[0];
                string reason = det[1];
                string slug = SanitizeName(modName);
                string modId = Guid.NewGuid().ToString("N").Substring(0, 10);

                List<string> files = Directory.GetFiles(workDir, "*", SearchOption.AllDirectories)
                    .Where(f => !f.Contains("__MACOSX")).ToList();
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

                List<string> installedRel = new List<string>();
                List<string> filesToCopy = files;
                if (modType == "sound")
                {
                    List<string> bankFiles = files.Where(f =>
                        f.EndsWith(".bank", StringComparison.OrdinalIgnoreCase) ||
                        f.EndsWith(".fsb", StringComparison.OrdinalIgnoreCase)).ToList();
                    if (bankFiles.Count > 0) filesToCopy = bankFiles;
                }

                foreach (string src in filesToCopy)
                {
                    string rel = src.Substring(workDir.Length).TrimStart('\\', '/');
                    string ext = Path.GetExtension(src).ToLowerInvariant();
                    string destRel;
                    if (modType == "userskin") destRel = Path.Combine("UserSkins", Path.Combine(slug, rel));
                    else if (modType == "sound") destRel = Path.Combine("sound\\mod", Path.GetFileName(src));
                    else if (modType == "localization") destRel = ext == ".csv" ? Path.Combine("lang", Path.GetFileName(src)) : Path.Combine("lang", rel);
                    else if (modType == "usersight") destRel = Path.Combine("UserSights", Path.Combine(slug, rel));
                    else if (modType == "usermission") destRel = Path.Combine("UserMissions", rel);
                    else if (modType == "hangar") destRel = rel;
                    else destRel = Path.Combine("UserSkins", Path.Combine(slug, rel));

                    string destAbs = Path.Combine(ActiveWtDir, destRel);
                    Directory.CreateDirectory(Path.GetDirectoryName(destAbs));
                    File.Copy(src, destAbs, true);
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
                rec.Files = installedRel.Distinct().OrderBy(x => x).ToList();

                ActiveMods.Add(rec);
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
                new string[] { "UserSights", "usersight", "Imported from UserSights" }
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

            if (added > 0 || updatedAny) Save();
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
                    Directory.CreateDirectory(stash);
                    foreach (string rel in mod.Files)
                    {
                        string winRel = rel.Replace('/', '\\');
                        string srcFile = Path.Combine(ActiveWtDir, winRel);
                        if (File.Exists(srcFile))
                        {
                            string dst = Path.Combine(stash, winRel);
                            Directory.CreateDirectory(Path.GetDirectoryName(dst));
                            if (File.Exists(dst)) File.Delete(dst);
                            File.Move(srcFile, dst);
                            PruneEmptyParents(srcFile);
                        }
                    }
                    mod.Enabled = false;
                }
                else
                {
                    foreach (string rel in mod.Files)
                    {
                        string winRel = rel.Replace('/', '\\');
                        string srcFile = Path.Combine(stash, winRel);
                        if (File.Exists(srcFile))
                        {
                            string dst = Path.Combine(ActiveWtDir, winRel);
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
                    string target = Path.Combine(ActiveWtDir, rel.Replace('/', '\\'));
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
            try { if (!string.IsNullOrEmpty(mod.Thumbnail) && File.Exists(mod.Thumbnail)) File.Delete(mod.Thumbnail); } catch { }

            ActiveMods.Remove(mod);
            SyncConfigFlags(mod.Type);
            Save();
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
                string first = Path.Combine(ActiveWtDir, mod.Files[0].Replace('/', '\\'));
                string dir = Path.GetDirectoryName(first);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) return dir;
            }
            return ActiveWtDir;
        }

        public List<string> FindConflicts(ModRecord target)
        {
            List<string> conflicts = new List<string>();
            if (target == null || !target.Enabled || target.Files == null) return conflicts;
            HashSet<string> targetFiles = new HashSet<string>(target.Files, StringComparer.OrdinalIgnoreCase);
            foreach (ModRecord other in ActiveMods)
            {
                if (other.Id == target.Id || !other.Enabled || other.Files == null) continue;
                if (other.Files.Any(f => targetFiles.Contains(f))) conflicts.Add(other.Name);
            }
            return conflicts;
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

            if (types.Contains("sound") || hasSound) cfg.SetSoundEnabled(hasSound);
            if (types.Contains("localization") || hasLoc) cfg.SetLocalizationEnabled(hasLoc);
        }
    }

    // =========================================================================
    // War Thunder Live Client (Windows 11 Built-in curl.exe TLS 1.3 + HTTP/2)
    // =========================================================================
    public static class WTLiveClient
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 32 * 1024 * 1024 };
        private static readonly CookieContainer Cookies = new CookieContainer();
        private const string UA = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

        private static string CurlExePath
        {
            get
            {
                string sys = Path.Combine(Environment.SystemDirectory, "curl.exe");
                return File.Exists(sys) ? sys : "";
            }
        }

        private static string RunCurlText(string url, string postData, string referer, bool isAjax)
        {
            string curl = CurlExePath;
            if (curl.Length == 0) return null;

            StringBuilder args = new StringBuilder();
            args.Append("-s -S -L --compressed --max-time 20 ");
            args.Append("-b \"").Append(ModEngine.CookieJarPath).Append("\" ");
            args.Append("-c \"").Append(ModEngine.CookieJarPath).Append("\" ");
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
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.UTF8;

            using (Process p = Process.Start(psi))
            {
                string stdout = p.StandardOutput.ReadToEnd();
                p.WaitForExit(22000);
                if (p.ExitCode == 0 && !string.IsNullOrEmpty(stdout)) return stdout;
            }
            return null;
        }

        private static bool RunCurlDownload(string url, string referer, string destPath, long expectedBytes, Action<int> onPercent)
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
                    if (onPercent != null)
                    {
                        int pct = 10;
                        try
                        {
                            if (File.Exists(destPath) && expectedBytes > 0)
                            {
                                long cur = new FileInfo(destPath).Length;
                                pct = (int)Math.Max(5, Math.Min(98, (cur * 100L) / expectedBytes));
                            }
                            else
                            {
                                pct = Math.Min(92, 10 + (tick * 4));
                            }
                        }
                        catch { }
                        onPercent(pct);
                    }
                }
                if (p.ExitCode == 0 && File.Exists(destPath) && new FileInfo(destPath).Length > 128)
                    return true;
            }
            return false;
        }

        private static string NormalizeUrl(string u)
        {
            if (string.IsNullOrEmpty(u)) return "";
            u = u.Trim().Replace("\\/", "/");
            if (u.StartsWith("//")) return "https:" + u;
            if (u.StartsWith("/")) return "https://live.warthunder.com" + u;
            return u;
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

                // Primary: Windows 11 built-in curl.exe (modern TLS 1.3 + HTTP/2)
                string jsonText = RunCurlText("https://live.warthunder.com/api/feed/get_regular/", postBody, "https://live.warthunder.com/feed/camouflages/", true);

                // Fallback: HttpWebRequest
                if (string.IsNullOrEmpty(jsonText))
                {
                    byte[] bodyBytes = Encoding.UTF8.GetBytes(postBody);
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create("https://live.warthunder.com/api/feed/get_regular/");
                    req.Method = "POST";
                    req.ContentType = "application/x-www-form-urlencoded; charset=UTF-8";
                    req.UserAgent = UA;
                    req.CookieContainer = Cookies;
                    req.Headers["Origin"] = "https://live.warthunder.com";
                    req.Headers["X-Requested-With"] = "XMLHttpRequest";
                    req.Referer = "https://live.warthunder.com/feed/camouflages/";
                    req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                    req.Timeout = 15000;
                    req.ContentLength = bodyBytes.Length;
                    using (Stream reqStream = req.GetRequestStream()) reqStream.Write(bodyBytes, 0, bodyBytes.Length);
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                        jsonText = sr.ReadToEnd();
                }

                IDictionary<string, object> root = Json.DeserializeObject(jsonText) as IDictionary<string, object>;
                if (root == null) return results;

                IEnumerable rawList = null;
                if (root.ContainsKey("data") && root["data"] is IDictionary<string, object>)
                {
                    IDictionary<string, object> dataDict = (IDictionary<string, object>)root["data"];
                    if (dataDict.ContainsKey("list") && dataDict["list"] is IEnumerable) rawList = (IEnumerable)dataDict["list"];
                }
                else if (root.ContainsKey("list") && root["list"] is IEnumerable) rawList = (IEnumerable)root["list"];

                if (rawList == null) return results;

                foreach (object item in rawList)
                {
                    IDictionary<string, object> p = item as IDictionary<string, object>;
                    if (p == null) continue;

                    LivePost post = new LivePost();
                    post.Id = FirstStr(p, "id", "post_id", "postId", "nid", "item_id");
                    string rawPostUrl = FirstStr(p, "url", "link", "post_url");
                    if (rawPostUrl.Length > 0 && rawPostUrl.Contains("/post/"))
                        post.PostUrl = NormalizeUrl(rawPostUrl);
                    else if (post.Id.Length > 0 && Regex.IsMatch(post.Id, @"^\d+$"))
                        post.PostUrl = "https://live.warthunder.com/post/" + post.Id + "/en/";
                    else
                        post.PostUrl = "https://live.warthunder.com/feed/camouflages/";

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

                    post.DownloadUrl = ExtractDownloadUrlFromObject(p, "");
                    post.ExternalUrl = ExtractExternalHostUrl(post.Description);
                    post.SizeBytes = ExtractSizeFromObject(p);
                    if (post.SizeBytes > 0) post.SizeText = FormatSize(post.SizeBytes);

                    results.Add(post);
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
                        object parsed = Json.DeserializeObject(apiJson);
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

        public static void DownloadFileWithProgress(string url, string referer, string destPath, long expectedBytes, Action<int> onPercent)
        {
            string currentUrl = NormalizeUrl(url);

            // Primary: Windows 11 built-in curl.exe (handles TLS 1.3, HTTP/2, cookies & CDN redirects seamlessly)
            if (RunCurlDownload(currentUrl, referer, destPath, expectedBytes, onPercent))
                return;

            // Fallback: Manual redirect-following HttpWebRequest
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
                        int lastPct = -1;
                        int read;
                        while ((read = inStream.Read(buf, 0, buf.Length)) > 0)
                        {
                            outStream.Write(buf, 0, read);
                            received += read;
                            if (total > 0 && onPercent != null)
                            {
                                int pct = (int)Math.Min(100, (received * 100L) / total);
                                if (pct != lastPct)
                                {
                                    lastPct = pct;
                                    onPercent(pct);
                                }
                            }
                        }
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
                byte[] bytes;
                if (pathOrUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    using (WebClient wc = new WebClient())
                    {
                        wc.Headers["User-Agent"] = UA;
                        bytes = wc.DownloadData(pathOrUrl);
                    }
                }
                else if (File.Exists(pathOrUrl))
                {
                    bytes = File.ReadAllBytes(pathOrUrl);
                }
                else return null;

                using (MemoryStream ms = new MemoryStream(bytes))
                using (Image raw = Image.FromStream(ms))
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
    public class TacticalTopStripe : Control
    {
        public TacticalTopStripe()
        {
            Height = 3;
            Dock = DockStyle.Top;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle r = new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height));
            using (LinearGradientBrush lg = new LinearGradientBrush(r, Theme.Accent, Theme.AccentGlow2, 0f))
                e.Graphics.FillRectangle(lg, r);
        }
    }

    public class RedBoltBadge : Control
    {
        public RedBoltBadge()
        {
            Size = new Size(40, 40);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = Parent != null ? Parent.BackColor : Theme.BgSidebar;
            e.Graphics.Clear(parentBg);

            Rectangle outer = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath gp = Theme.RoundedRect(outer, 11))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(34, 15, 20)))
            using (Pen border = new Pen(Color.FromArgb(230, 57, 70), 1.5f))
            {
                e.Graphics.FillPath(bg, gp);
                e.Graphics.DrawPath(border, gp);
            }

            float w = Width;
            float h = Height;
            PointF[] bolt = new PointF[]
            {
                new PointF(w * 0.57f, h * 0.15f),
                new PointF(w * 0.27f, h * 0.55f),
                new PointF(w * 0.48f, h * 0.55f),
                new PointF(w * 0.41f, h * 0.85f),
                new PointF(w * 0.73f, h * 0.43f),
                new PointF(w * 0.52f, h * 0.43f)
            };
            using (SolidBrush red = new SolidBrush(Color.FromArgb(230, 57, 70)))
                e.Graphics.FillPolygon(red, bolt);

            PointF[] core = new PointF[]
            {
                new PointF(w * 0.55f, h * 0.23f),
                new PointF(w * 0.34f, h * 0.52f),
                new PointF(w * 0.49f, h * 0.52f),
                new PointF(w * 0.45f, h * 0.75f),
                new PointF(w * 0.65f, h * 0.46f),
                new PointF(w * 0.51f, h * 0.46f)
            };
            using (SolidBrush hi = new SolidBrush(Color.FromArgb(255, 118, 126)))
                e.Graphics.FillPolygon(hi, core);
        }
    }

    public class SmoothFlowPanel : FlowLayoutPanel
    {
        public SmoothFlowPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            UpdateStyles();
            MouseEnter += delegate { if (!Focused && FindForm() != null && FindForm().ContainsFocus) Focus(); };
        }
    }
    // =========================================================================
    // Virtual Owner-Drawn Mod Grid (0 child HWNDs per card, 60fps even with 1000+ skins)
    // =========================================================================
    public class VirtualModGrid : Control
    {
        private readonly VScrollBar _vscroll;
        private readonly List<ModRecord> _items = new List<ModRecord>();
        private readonly Dictionary<string, Bitmap> _bmpCache = new Dictionary<string, Bitmap>();
        private readonly LinkedList<string> _lruOrder = new LinkedList<string>();
        private readonly HashSet<string> _loadingKeys = new HashSet<string>();
        private readonly object _cacheLock = new object();
        private const int MaxCachedBitmaps = 64;

        private Size _cardSize = new Size(256, 208);
        private bool _showBrowseCard = true;
        private bool _isSkinsMode = true;
        private string _selectedId = null;
        private string _wtDir = "";
        private int _hoverIndex = -1;
        private int _hoverSwitchIndex = -1;
        private int _dataToken = 0;

        private const int PadLeft = 20;
        private const int PadTop = 10;
        private const int PadRight = 14;
        private const int PadBottom = 20;
        private const int Gap = 14;

        private static readonly Font FontCardTitle = new Font("Segoe UI", 9.75f, FontStyle.Bold);
        private static readonly Font FontCardSub = new Font("Segoe UI", 8f);
        private static readonly Font FontBadge = new Font("Segoe UI", 7.25f, FontStyle.Bold);
        private static readonly Font FontPlaceholder = new Font("Segoe UI", 11.5f, FontStyle.Bold);
        private static readonly Font FontBrowsePlus = new Font("Segoe UI", 24f, FontStyle.Bold);
        private static readonly Font FontBrowseTitle = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        private static readonly Font FontBrowseSub = new Font("Segoe UI", 8.25f);

        public Action<string> OnSelectMod;
        public Action<ModRecord> OnToggleMod;
        public Action OnBrowseClick;

        public VirtualModGrid()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            UpdateStyles();
            BackColor = Theme.BgWindow;

            _vscroll = new VScrollBar { Dock = DockStyle.Right, Width = 16, Visible = false };
            _vscroll.Scroll += delegate { Invalidate(); };
            _vscroll.ValueChanged += delegate { Invalidate(); };
            Controls.Add(_vscroll);
        }

        public void SetData(List<ModRecord> items, Size cardSize, bool showBrowseCard, bool isSkinsMode, string selectedId, string wtDir)
        {
            bool sizeChanged = _cardSize != cardSize || _wtDir != wtDir;
            _items.Clear();
            if (items != null) _items.AddRange(items);
            _cardSize = cardSize;
            _showBrowseCard = showBrowseCard;
            _isSkinsMode = isSkinsMode;
            _selectedId = selectedId;
            _wtDir = wtDir ?? "";
            _hoverIndex = -1;
            _hoverSwitchIndex = -1;

            if (sizeChanged) ClearBitmapCache();
            RecalcScrollBar();
            Invalidate();
        }

        public void SetSelectedId(string modId)
        {
            if (_selectedId == modId) return;
            _selectedId = modId;
            Invalidate();
        }

        public void ClearBitmapCache()
        {
            Interlocked.Increment(ref _dataToken);
            lock (_cacheLock)
            {
                foreach (Bitmap b in _bmpCache.Values)
                {
                    try { if (b != null) b.Dispose(); } catch { }
                }
                _bmpCache.Clear();
                _lruOrder.Clear();
                _loadingKeys.Clear();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ClearBitmapCache();
            base.Dispose(disposing);
        }

        private int TotalSlots { get { return (_showBrowseCard ? 1 : 0) + _items.Count; } }

        private int GetColumns()
        {
            int availW = ClientSize.Width - (_vscroll.Visible ? _vscroll.Width : 0) - PadLeft - PadRight;
            if (availW < _cardSize.Width) return 1;
            return Math.Max(1, (availW + Gap) / (_cardSize.Width + Gap));
        }

        private void RecalcScrollBar()
        {
            int total = TotalSlots;
            if (total == 0)
            {
                _vscroll.Visible = false;
                _vscroll.Value = 0;
                return;
            }
            int availW = ClientSize.Width - PadLeft - PadRight - 16;
            int cols = Math.Max(1, (availW + Gap) / (_cardSize.Width + Gap));
            int rows = (total + cols - 1) / cols;
            int contentH = PadTop + rows * (_cardSize.Height + Gap) + PadBottom;
            int viewH = Math.Max(1, ClientSize.Height);

            if (contentH <= viewH)
            {
                _vscroll.Visible = false;
                _vscroll.Value = 0;
            }
            else
            {
                _vscroll.Visible = true;
                _vscroll.Minimum = 0;
                _vscroll.LargeChange = Math.Max(40, viewH);
                _vscroll.SmallChange = 48;
                _vscroll.Maximum = contentH;
                int maxVal = Math.Max(0, contentH - viewH);
                if (_vscroll.Value > maxVal) _vscroll.Value = maxVal;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            RecalcScrollBar();
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!_vscroll.Visible) return;
            int step = Math.Max(48, (_cardSize.Height + Gap) / 2);
            int delta = -(e.Delta / 120) * step;
            int maxVal = Math.Max(0, _vscroll.Maximum - _vscroll.LargeChange + 1);
            int next = Math.Max(0, Math.Min(maxVal, _vscroll.Value + delta));
            if (next != _vscroll.Value)
            {
                _vscroll.Value = next;
                Invalidate();
            }
        }

        private Rectangle GetSlotRect(int slotIdx, int cols, int scrollY)
        {
            int row = slotIdx / cols;
            int col = slotIdx % cols;
            int x = PadLeft + col * (_cardSize.Width + Gap);
            int y = PadTop + row * (_cardSize.Height + Gap) - scrollY;
            return new Rectangle(x, y, _cardSize.Width, _cardSize.Height);
        }

        private Rectangle GetSwitchRect(Rectangle cardRect)
        {
            int imgH = _cardSize.Height - 78;
            return new Rectangle(cardRect.X + _cardSize.Width - 56, cardRect.Y + imgH + 34, 44, 24);
        }

        private int HitTestSlot(Point pt, out bool hitSwitch)
        {
            hitSwitch = false;
            int total = TotalSlots;
            if (total == 0) return -1;
            int cols = GetColumns();
            int scrollY = _vscroll.Visible ? _vscroll.Value : 0;
            int rowH = _cardSize.Height + Gap;
            int yInContent = pt.Y + scrollY - PadTop;
            if (yInContent < 0) return -1;
            int row = yInContent / rowH;
            int xInContent = pt.X - PadLeft;
            if (xInContent < 0) return -1;
            int col = xInContent / (_cardSize.Width + Gap);
            if (col >= cols) return -1;
            int idx = row * cols + col;
            if (idx < 0 || idx >= total) return -1;

            Rectangle r = GetSlotRect(idx, cols, scrollY);
            if (!r.Contains(pt)) return -1;

            int modIdx = _showBrowseCard ? idx - 1 : idx;
            if (modIdx >= 0 && GetSwitchRect(r).Contains(pt)) hitSwitch = true;
            return idx;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            if (!Focused && FindForm() != null && FindForm().ContainsFocus) Focus();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool hitSw;
            int idx = HitTestSlot(e.Location, out hitSw);
            int swIdx = hitSw ? idx : -1;
            Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
            if (idx != _hoverIndex || swIdx != _hoverSwitchIndex)
            {
                _hoverIndex = idx;
                _hoverSwitchIndex = swIdx;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverIndex != -1 || _hoverSwitchIndex != -1)
            {
                _hoverIndex = -1;
                _hoverSwitchIndex = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            bool hitSw;
            int idx = HitTestSlot(e.Location, out hitSw);
            if (idx < 0) return;

            if (_showBrowseCard && idx == 0)
            {
                if (OnBrowseClick != null) OnBrowseClick();
                return;
            }

            int modIdx = _showBrowseCard ? idx - 1 : idx;
            if (modIdx < 0 || modIdx >= _items.Count) return;
            ModRecord mod = _items[modIdx];

            if (hitSw)
            {
                if (OnToggleMod != null) OnToggleMod(mod);
            }
            else
            {
                _selectedId = mod.Id;
                Invalidate();
                if (OnSelectMod != null) OnSelectMod(mod.Id);
            }
        }

        private Bitmap GetOrRequestBitmap(ModRecord mod, int cw, int ch)
        {
            string cacheKey = mod.Id + "|" + (mod.Thumbnail ?? "") + "|" + cw + "x" + ch;
            lock (_cacheLock)
            {
                Bitmap existing;
                if (_bmpCache.TryGetValue(cacheKey, out existing))
                {
                    return existing;
                }
                if (_loadingKeys.Contains(cacheKey)) return null;
                _loadingKeys.Add(cacheKey);
            }

            int token = _dataToken;
            string wtDirSnap = _wtDir;
            ModRecord modRef = mod;
            string thumbPath = mod.Thumbnail;

            ThreadPool.QueueUserWorkItem(delegate
            {
                Bitmap result = null;
                try
                {
                    if (!string.IsNullOrEmpty(thumbPath) && File.Exists(thumbPath))
                    {
                        Image raw = WTLiveClient.LoadImageFromPathOrUrl(thumbPath);
                        if (raw != null)
                        {
                            result = Theme.ResizeCover(raw, cw, ch);
                            raw.Dispose();
                        }
                    }
                    else if (modRef.Type == "userskin" || modRef.Type == "usersight")
                    {
                        string vehId;
                        string vehPath = VehicleArtResolver.GetOrFetchVehicleImagePath(modRef, wtDirSnap, out vehId);
                        if (!string.IsNullOrEmpty(vehPath) && File.Exists(vehPath))
                        {
                            Image raw = WTLiveClient.LoadImageFromPathOrUrl(vehPath);
                            if (raw != null)
                            {
                                result = Theme.ResizeVehicleStudio(raw, cw, ch);
                                raw.Dispose();
                            }
                        }
                    }
                }
                catch { }

                if (token != _dataToken || IsDisposed)
                {
                    if (result != null) { try { result.Dispose(); } catch { } }
                    return;
                }

                lock (_cacheLock)
                {
                    _loadingKeys.Remove(cacheKey);
                    if (result != null)
                    {
                        if (_bmpCache.ContainsKey(cacheKey))
                        {
                            try { _bmpCache[cacheKey].Dispose(); } catch { }
                            _bmpCache[cacheKey] = result;
                        }
                        else
                        {
                            _bmpCache[cacheKey] = result;
                            _lruOrder.AddLast(cacheKey);
                            while (_lruOrder.Count > MaxCachedBitmaps)
                            {
                                string oldest = _lruOrder.First.Value;
                                _lruOrder.RemoveFirst();
                                Bitmap oldBmp;
                                if (_bmpCache.TryGetValue(oldest, out oldBmp))
                                {
                                    _bmpCache.Remove(oldest);
                                    try { if (oldBmp != null) oldBmp.Dispose(); } catch { }
                                }
                            }
                        }
                    }
                }

                if (result != null && !IsDisposed && IsHandleCreated)
                {
                    try { BeginInvoke((Action)delegate { if (!IsDisposed) Invalidate(); }); } catch { }
                }
            });

            return null;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.BgWindow);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int total = TotalSlots;
            if (total == 0) return;

            int cols = GetColumns();
            int scrollY = _vscroll.Visible ? _vscroll.Value : 0;
            int rowH = _cardSize.Height + Gap;
            int firstRow = Math.Max(0, (scrollY - PadTop) / rowH);
            int lastRow = Math.Min((total - 1) / cols, (scrollY + ClientSize.Height - PadTop) / rowH + 1);

            for (int row = firstRow; row <= lastRow; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    int idx = row * cols + col;
                    if (idx >= total) break;
                    Rectangle r = GetSlotRect(idx, cols, scrollY);
                    if (r.Bottom < 0 || r.Top > ClientSize.Height) continue;

                    if (_showBrowseCard && idx == 0)
                        DrawBrowseCard(g, r, idx == _hoverIndex);
                    else
                    {
                        int modIdx = _showBrowseCard ? idx - 1 : idx;
                        if (modIdx >= 0 && modIdx < _items.Count)
                            DrawModCard(g, r, _items[modIdx], idx == _hoverIndex, idx == _hoverSwitchIndex);
                    }
                }
            }
        }

        private void DrawBrowseCard(Graphics g, Rectangle r, bool hovered)
        {
            Color fill = hovered ? Theme.BgSurfaceHov : Theme.BgSidebar;
            Color border = _isSkinsMode ? Theme.Accent : Theme.Emerald;
            using (GraphicsPath gp = Theme.RoundedRect(r, 12))
            {
                using (SolidBrush br = new SolidBrush(fill)) g.FillPath(br, gp);
                using (Pen p = new Pen(border, 2))
                {
                    p.DashStyle = DashStyle.Dash;
                    g.DrawPath(p, gp);
                }
            }

            int midY = r.Y + r.Height / 2;
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                using (SolidBrush bPlus = new SolidBrush(_isSkinsMode ? Theme.AccentSoft : Theme.EmeraldSoft))
                    g.DrawString("+", FontBrowsePlus, bPlus, new Rectangle(r.X + 10, midY - 58, r.Width - 20, 38), sf);
                using (SolidBrush bTitle = new SolidBrush(Theme.TextPrimary))
                    g.DrawString(_isSkinsMode ? "WT Live Skins" : "WT Live Mods", FontBrowseTitle, bTitle, new Rectangle(r.X + 10, midY - 16, r.Width - 20, 26), sf);
                using (SolidBrush bSub = new SolidBrush(Theme.TextMuted))
                    g.DrawString(_isSkinsMode ? "Browse vehicle camouflages\nwith 1-click install" : "Browse sound mods, sights\n& missions with 1-click install", FontBrowseSub, bSub, new Rectangle(r.X + 10, midY + 14, r.Width - 20, 36), sf);
            }
        }

        private void DrawModCard(Graphics g, Rectangle r, ModRecord mod, bool hovered, bool hoverSwitch)
        {
            bool sel = mod.Id == _selectedId;
            Color fill = sel ? Theme.BgSelected : (hovered ? Theme.BgSurfaceHov : Theme.BgSurface);
            Color border = sel ? Theme.Accent : (hovered ? Theme.BorderHover : Theme.BorderSubtle);
            int bw = sel ? 2 : 1;

            using (GraphicsPath gp = Theme.RoundedRect(r, 12))
            {
                using (SolidBrush br = new SolidBrush(fill)) g.FillPath(br, gp);
                using (Pen p = new Pen(border, bw)) g.DrawPath(p, gp);
            }

            int imgH = _cardSize.Height - 78;
            Rectangle imgRect = new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, imgH);
            Color[] bCols = Theme.GetBadgeColors(mod.Type);
            string typeLbl = Theme.GetTypeLabel(mod.Type);

            Bitmap bmp = GetOrRequestBitmap(mod, imgRect.Width, imgRect.Height);
            GraphicsState st = g.Save();
            using (GraphicsPath imgGp = Theme.TopRoundedRect(imgRect, 10))
            {
                g.SetClip(imgGp);
                if (bmp != null)
                {
                    lock (_cacheLock)
                    {
                        try { g.DrawImage(bmp, imgRect); } catch { }
                    }
                }
                else
                {
                    using (LinearGradientBrush lgb = new LinearGradientBrush(imgRect, bCols[0], Theme.BgInput, 135f))
                        g.FillRectangle(lgb, imgRect);
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(205, 255, 255, 255)))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        g.DrawString(typeLbl, FontPlaceholder, sb, imgRect, sf);
                }
            }
            g.Restore(st);

            // Top-left type badge
            SizeF bsz = g.MeasureString(typeLbl, FontBadge);
            Rectangle badgeR = new Rectangle(imgRect.X + 8, imgRect.Y + 8, (int)bsz.Width + 12, 19);
            using (GraphicsPath bgp = Theme.RoundedRect(badgeR, 5))
            using (SolidBrush bbr = new SolidBrush(Color.FromArgb(228, bCols[0])))
                g.FillPath(bbr, bgp);
            using (SolidBrush fg = new SolidBrush(bCols[1]))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(typeLbl, FontBadge, fg, badgeR, sf);

            // Title & status
            Rectangle titleR = new Rectangle(r.X + 12, r.Y + imgH + 10, r.Width - 24, 22);
            TextRenderer.DrawText(g, mod.Name ?? "", FontCardTitle, titleR, Theme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            string subTxt = (mod.Enabled ? "● " + I18n.T("active") : "○ " + I18n.T("disabled")) + "  •  " + (mod.InstalledAt ?? "");
            Rectangle subR = new Rectangle(r.X + 12, r.Y + imgH + 37, r.Width - 76, 18);
            TextRenderer.DrawText(g, subTxt, FontCardSub, subR, mod.Enabled ? Theme.EmeraldSoft : Theme.TextDim,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            // Pill toggle switch
            Rectangle swR = GetSwitchRect(r);
            Color trackCol = mod.Enabled ? (hoverSwitch ? Theme.EmeraldHover : Theme.Emerald) : (hoverSwitch ? Theme.BorderHover : Theme.BgInput);
            using (GraphicsPath tgp = Theme.RoundedRect(swR, swR.Height / 2))
            {
                using (SolidBrush tbr = new SolidBrush(trackCol)) g.FillPath(tbr, tgp);
                if (!mod.Enabled)
                {
                    using (Pen tp = new Pen(Theme.BorderSubtle, 1)) g.DrawPath(tp, tgp);
                }
            }
            int knobSize = swR.Height - 6;
            int knobX = mod.Enabled ? swR.Right - knobSize - 3 : swR.X + 3;
            using (SolidBrush kbr = new SolidBrush(Color.White))
                g.FillEllipse(kbr, knobX, swR.Y + 3, knobSize, knobSize);
        }
    }


    public class RoundedBox : Panel
    {
        public int Radius = 12;
        public Color FillColor = Theme.BgSurface;
        public Color BorderColor = Theme.BorderSubtle;
        public int BorderThickness = 1;
        public bool DashedBorder = false;

        public RoundedBox()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = Parent != null ? Parent.BackColor : Theme.BgWindow;
            e.Graphics.Clear(parentBg);

            Rectangle rect = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath path = Theme.RoundedRect(rect, Radius))
            using (SolidBrush br = new SolidBrush(FillColor))
            using (Pen pen = new Pen(BorderColor, BorderThickness))
            {
                if (DashedBorder) pen.DashStyle = DashStyle.Dash;
                e.Graphics.FillPath(br, path);
                if (BorderThickness > 0 && BorderColor != Color.Transparent)
                    e.Graphics.DrawPath(pen, path);
            }
        }
    }

    public class CoverImageBox : Control
    {
        private Image _image;
        public int TopRadius = 11;
        public string PlaceholderText = "MOD";
        public Color GradStart = Color.FromArgb(34, 24, 34);
        public Color GradEnd = Theme.BgInput;
        public string TopLeftBadge = "";
        public Color TopLeftBg = Color.FromArgb(20, 54, 90);
        public Color TopLeftFg = Color.FromArgb(125, 211, 252);
        public string CornerTag = "";
        public Color CornerTagBg = Theme.Emerald;

        public CoverImageBox()
        {
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public void SetImage(Image img)
        {
            Image old = _image;
            _image = img;
            if (old != null && old != img) { try { old.Dispose(); } catch { } }
            Invalidate();
        }

        public void ClearImage()
        {
            if (_image != null)
            {
                Image old = _image;
                _image = null;
                try { old.Dispose(); } catch { }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ClearImage();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            Color parentBg = Parent != null ? Parent.BackColor : Theme.BgSurface;
            e.Graphics.Clear(parentBg);

            Rectangle r = new Rectangle(0, 0, Width, Height);
            using (GraphicsPath clip = Theme.TopRoundedRect(r, TopRadius))
            {
                e.Graphics.SetClip(clip);
                if (_image != null)
                {
                    float scale = Math.Max((float)Width / _image.Width, (float)Height / _image.Height);
                    int dw = (int)Math.Ceiling(_image.Width * scale);
                    int dh = (int)Math.Ceiling(_image.Height * scale);
                    e.Graphics.DrawImage(_image, (Width - dw) / 2, (Height - dh) / 2, dw, dh);

                    Rectangle scrim = new Rectangle(0, Height - 36, Width, 36);
                    using (LinearGradientBrush sb = new LinearGradientBrush(scrim, Color.FromArgb(0, 11, 13, 17), Color.FromArgb(165, 11, 13, 17), 90f))
                        e.Graphics.FillRectangle(sb, scrim);
                }
                else
                {
                    using (LinearGradientBrush lg = new LinearGradientBrush(r, GradStart, GradEnd, 135f))
                        e.Graphics.FillRectangle(lg, r);
                    using (Font f = new Font("Segoe UI", 12.5f, FontStyle.Bold))
                        TextRenderer.DrawText(e.Graphics, PlaceholderText, f, r, Color.FromArgb(120, 235, 240, 250),
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }

                if (!string.IsNullOrEmpty(TopLeftBadge))
                {
                    int bw = Math.Max(46, TopLeftBadge.Length * 7 + 16);
                    Rectangle br = new Rectangle(8, 8, bw, 20);
                    using (GraphicsPath bp = Theme.RoundedRect(br, 6))
                    using (SolidBrush bb = new SolidBrush(Color.FromArgb(215, TopLeftBg)))
                        e.Graphics.FillPath(bb, bp);
                    using (Font bf = new Font("Segoe UI", 7.25f, FontStyle.Bold))
                        TextRenderer.DrawText(e.Graphics, TopLeftBadge, bf, br, TopLeftFg,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }

                if (!string.IsNullOrEmpty(CornerTag))
                {
                    Rectangle tr = new Rectangle(Width - 78, 8, 70, 20);
                    using (GraphicsPath tp = Theme.RoundedRect(tr, 6))
                    using (SolidBrush tb = new SolidBrush(Color.FromArgb(225, CornerTagBg)))
                        e.Graphics.FillPath(tb, tp);
                    using (Font tf = new Font("Segoe UI", 7.25f, FontStyle.Bold))
                        TextRenderer.DrawText(e.Graphics, CornerTag, tf, tr, Color.White,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                e.Graphics.ResetClip();
            }
        }
    }

    public class SmoothButton : Control
    {
        public Color NormalBg;
        public Color HoverBg;
        public Color BorderCol;
        public int Radius = 8;
        public bool LeftAlign = false;
        public bool ShowActiveBar = false;
        public string RightBadge = "";
        private bool _hover;
        private bool _pressed;

        public SmoothButton(string text, Color normalBg, Color hoverBg, Color borderCol)
        {
            Text = text;
            NormalBg = normalBg;
            HoverBg = hoverBg;
            BorderCol = borderCol;
            ForeColor = Theme.TextPrimary;
            Font = new Font("Segoe UI", 9.25f, FontStyle.Bold);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            MouseEnter += delegate { _hover = true; Invalidate(); };
            MouseLeave += delegate { _hover = false; _pressed = false; Invalidate(); };
            MouseDown += delegate { _pressed = true; Invalidate(); };
            MouseUp += delegate { _pressed = false; Invalidate(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Color parentBg = Parent != null ? Parent.BackColor : Theme.BgWindow;
            e.Graphics.Clear(parentBg);

            Color fill = !Enabled ? Color.FromArgb(24, 28, 38) : (_pressed ? HoverBg : (_hover ? HoverBg : NormalBg));
            Color border = !Enabled ? Color.FromArgb(36, 42, 54) : (_hover && BorderCol != Color.Transparent ? Theme.AccentSoft : BorderCol);

            Rectangle rect = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath path = Theme.RoundedRect(rect, Radius))
            {
                if (fill != Color.Transparent)
                {
                    using (SolidBrush br = new SolidBrush(fill)) e.Graphics.FillPath(br, path);
                }
                if (border != Color.Transparent)
                {
                    using (Pen pen = new Pen(border, 1)) e.Graphics.DrawPath(pen, path);
                }
            }

            if (ShowActiveBar)
            {
                using (SolidBrush bar = new SolidBrush(Theme.Accent))
                    e.Graphics.FillRectangle(bar, 2, 8, 3, Height - 16);
            }

            Color txtCol = Enabled ? ForeColor : Theme.TextDim;
            if (LeftAlign)
            {
                Rectangle textRect = new Rectangle(14, 0, Width - (string.IsNullOrEmpty(RightBadge) ? 20 : 54), Height);
                TextRenderer.DrawText(e.Graphics, Text, Font, textRect, txtCol,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                if (!string.IsNullOrEmpty(RightBadge))
                {
                    Rectangle badgeRect = new Rectangle(Width - 42, (Height - 20) / 2, 32, 20);
                    using (GraphicsPath bp = Theme.RoundedRect(badgeRect, 10))
                    using (SolidBrush bb = new SolidBrush(ShowActiveBar ? Theme.Accent : Theme.BgInput))
                        e.Graphics.FillPath(bb, bp);
                    using (Font bf = new Font("Segoe UI", 8f, FontStyle.Bold))
                        TextRenderer.DrawText(e.Graphics, RightBadge, bf, badgeRect, ShowActiveBar ? Color.White : Theme.TextMuted,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }
            else
            {
                TextRenderer.DrawText(e.Graphics, Text, Font, rect, txtCol,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }
    }

    public class PillSwitch : Control
    {
        private bool _checked;
        private bool _hover;

        public bool Checked
        {
            get { return _checked; }
            set { _checked = value; Invalidate(); }
        }

        public PillSwitch(bool isChecked)
        {
            _checked = isChecked;
            Size = new Size(44, 22);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            MouseEnter += delegate { _hover = true; Invalidate(); };
            MouseLeave += delegate { _hover = false; Invalidate(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = Parent != null ? Parent.BackColor : Theme.BgSurface;
            e.Graphics.Clear(parentBg);

            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
            Color fill = _checked ? (_hover ? Theme.EmeraldSoft : Theme.Emerald) : (_hover ? Color.FromArgb(48, 54, 70) : Color.FromArgb(34, 39, 52));
            Color border = _checked ? Theme.EmeraldSoft : (_hover ? Theme.BorderHover : Color.FromArgb(54, 62, 82));

            using (GraphicsPath path = Theme.RoundedRect(r, 10))
            using (SolidBrush br = new SolidBrush(fill))
            using (Pen pen = new Pen(border, 1))
            {
                e.Graphics.FillPath(br, path);
                e.Graphics.DrawPath(pen, path);
            }
            int knobX = _checked ? Width - 19 : 3;
            using (SolidBrush kb = new SolidBrush(_checked ? Color.White : Color.FromArgb(176, 186, 204)))
                e.Graphics.FillEllipse(kb, knobX, 3, 16, 16);
        }
    }

    public class RoundedSearchBox : RoundedBox
    {
        public readonly TextBox Inner;

        public RoundedSearchBox(string placeholder)
        {
            Height = 36;
            Radius = 9;
            FillColor = Theme.BgInput;
            BorderColor = Theme.BorderSubtle;
            Padding = new Padding(12, 8, 12, 6);

            Inner = new TextBox
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.BgInput,
                ForeColor = Theme.TextPrimary,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9.5f)
            };
            Inner.GotFocus += delegate { BorderColor = Theme.Accent; Invalidate(); };
            Inner.LostFocus += delegate { BorderColor = Theme.BorderSubtle; Invalidate(); };
            Inner.HandleCreated += delegate { NativeWin.SetPlaceholder(Inner, placeholder); };
            Controls.Add(Inner);
        }

        public void RefreshTheme(string placeholder)
        {
            FillColor = Theme.BgInput;
            BorderColor = Theme.BorderSubtle;
            Inner.BackColor = Theme.BgInput;
            Inner.ForeColor = Theme.TextPrimary;
            NativeWin.SetPlaceholder(Inner, placeholder);
            Invalidate();
        }
    }

    public class ModernProgressBar : Control
    {
        private int _value;
        public int Value
        {
            get { return _value; }
            set { _value = Math.Max(0, Math.Min(100, value)); Invalidate(); }
        }

        public ModernProgressBar()
        {
            Height = 8;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = Parent != null ? Parent.BackColor : Theme.BgSidebar;
            e.Graphics.Clear(parentBg);

            Rectangle track = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath tp = Theme.RoundedRect(track, 4))
            using (SolidBrush tb = new SolidBrush(Theme.BgInput))
                e.Graphics.FillPath(tb, tp);

            if (_value > 0)
            {
                int fw = Math.Max(8, (int)((Width - 1) * (_value / 100.0)));
                Rectangle fill = new Rectangle(0, 0, fw, Height - 1);
                using (GraphicsPath fp = Theme.RoundedRect(fill, 4))
                using (LinearGradientBrush fb = new LinearGradientBrush(fill, Theme.Accent, Theme.AccentGlow2, 0f))
                    e.Graphics.FillPath(fb, fp);
            }
        }
    }

    public class DarkPromptDialog : Form
    {
        public string InputText { get; private set; }

        public DarkPromptDialog(string title, string labelText, string initialValue)
        {
            Text = title;
            Size = new Size(440, 190);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.BgSidebar;
            ForeColor = Theme.TextPrimary;
            Font = new Font("Segoe UI", 9.5f);

            HandleCreated += delegate { NativeWin.ApplyDarkTitleBar(this, Theme.BgSidebar); };

            Label lbl = new Label { Text = labelText, Location = new Point(20, 18), AutoSize = true, ForeColor = Theme.TextMuted };
            RoundedSearchBox box = new RoundedSearchBox("Enter value...") { Location = new Point(20, 44), Width = 384, Height = 36 };
            box.Inner.Text = initialValue ?? "";

            SmoothButton btnCancel = new SmoothButton("Cancel", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(220, 98), Size = new Size(88, 34) };
            btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            SmoothButton btnOk = new SmoothButton("Save", Theme.Accent, Theme.AccentHover, Theme.AccentSoft) { Location = new Point(316, 98), Size = new Size(88, 34) };
            btnOk.Click += delegate { InputText = box.Inner.Text.Trim(); DialogResult = DialogResult.OK; Close(); };

            box.Inner.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; InputText = box.Inner.Text.Trim(); DialogResult = DialogResult.OK; Close(); }
                else if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
            };

            Controls.Add(lbl);
            Controls.Add(box);
            Controls.Add(btnCancel);
            Controls.Add(btnOk);
        }
    }

    // =========================================================================
    // In-Place Self-Updater (Drag-and-Drop .zip/.cs or Online URL)
    // =========================================================================
    internal static class SelfUpdater
    {
        public const string CurrentVersion = "v4.3";
        public const string DefaultRepoUrl = "https://github.com/Jay4DOT/ThunderDock---War-Thunder-Mod-Manager";

        public class UpdateInfo
        {
            public string FilePath;
            public string DownloadUrl;
            public string Version;
            public bool IsOnline;
        }

        public static int CompareVersions(string a, string b)
        {
            int[] pa = ParseVersionParts(a);
            int[] pb = ParseVersionParts(b);
            int len = Math.Max(pa.Length, pb.Length);
            for (int i = 0; i < len; i++)
            {
                int va = i < pa.Length ? pa[i] : 0;
                int vb = i < pb.Length ? pb[i] : 0;
                if (va != vb) return va > vb ? 1 : -1;
            }
            return 0;
        }

        public static bool IsNewerVersion(string candidate, string current)
        {
            if (string.IsNullOrWhiteSpace(candidate)) return false;
            return CompareVersions(candidate, current) > 0;
        }

        private static int[] ParseVersionParts(string v)
        {
            if (string.IsNullOrWhiteSpace(v)) return new int[] { 0 };
            MatchCollection mc = Regex.Matches(v, @"\d+");
            if (mc.Count == 0) return new int[] { 0 };
            int[] parts = new int[mc.Count];
            for (int i = 0; i < mc.Count; i++)
            {
                int n;
                if (!int.TryParse(mc[i].Value, out n)) n = 0;
                parts[i] = n;
            }
            return parts;
        }

        public static string ExtractVersionFromSource(string csContent)
        {
            if (string.IsNullOrEmpty(csContent)) return "";
            Match m = Regex.Match(csContent, @"CurrentVersion\s*=\s*""([^""]+)""");
            return m.Success ? m.Groups[1].Value.Trim() : "";
        }

        public static string TryReadVersionFromFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return "";
            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            try
            {
                if (ext == ".cs")
                {
                    string text = File.ReadAllText(filePath, Encoding.UTF8);
                    if (!text.Contains("namespace ThunderDock")) return "";
                    return ExtractVersionFromSource(text);
                }
                if (ext == ".zip")
                {
                    using (ZipArchive za = ZipFile.OpenRead(filePath))
                    {
                        foreach (ZipArchiveEntry entry in za.Entries)
                        {
                            if (entry.Name.Equals("ThunderDock.cs", StringComparison.OrdinalIgnoreCase))
                            {
                                using (Stream s = entry.Open())
                                using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                                {
                                    string text = sr.ReadToEnd();
                                    if (!text.Contains("namespace ThunderDock")) return "";
                                    return ExtractVersionFromSource(text);
                                }
                            }
                        }
                    }
                }
            }
            catch { }
            return "";
        }

        public static bool IsUpdatePackage(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return false;
            string name = Path.GetFileName(filePath);
            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            if (ext == ".cs" && name.IndexOf("ThunderDock", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if (ext == ".zip")
            {
                try
                {
                    using (ZipArchive za = ZipFile.OpenRead(filePath))
                    {
                        foreach (ZipArchiveEntry entry in za.Entries)
                        {
                            if (entry.Name.Equals("ThunderDock.cs", StringComparison.OrdinalIgnoreCase))
                                return true;
                        }
                    }
                }
                catch { }
            }
            return false;
        }

        public static UpdateInfo FindNewestDownloadedUpdate(string downloadsDir)
        {
            if (string.IsNullOrEmpty(downloadsDir) || !Directory.Exists(downloadsDir)) return null;
            UpdateInfo best = null;
            DateTime bestTime = DateTime.MinValue;
            try
            {
                foreach (string f in Directory.GetFiles(downloadsDir))
                {
                    string ext = Path.GetExtension(f).ToLowerInvariant();
                    if (ext != ".zip" && ext != ".cs") continue;
                    string name = Path.GetFileName(f);
                    if (name.IndexOf("ThunderDock", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (!ModEngine.IsFileReady(f)) continue;
                    string ver = TryReadVersionFromFile(f);
                    if (!IsNewerVersion(ver, CurrentVersion)) continue;
                    DateTime wt = File.GetLastWriteTimeUtc(f);
                    if (best == null || CompareVersions(ver, best.Version) > 0 || (CompareVersions(ver, best.Version) == 0 && wt > bestTime))
                    {
                        best = new UpdateInfo { FilePath = f, Version = ver, IsOnline = false };
                        bestTime = wt;
                    }
                }
            }
            catch { }
            return best;
        }

        private static string FetchTextQuick(string url)
        {
            string curlExe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "curl.exe");
            if (File.Exists(curlExe))
            {
                ProcessStartInfo psi = new ProcessStartInfo(curlExe,
                    "-s -S -L --fail --max-time 15 -A \"ThunderDock-Updater\" \"" + url + "\"");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.StandardOutputEncoding = Encoding.UTF8;
                using (Process p = Process.Start(psi))
                {
                    string output = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(18000);
                    if (p.ExitCode == 0 && !string.IsNullOrEmpty(output)) return output;
                }
            }
            using (WebClient wc = new WebClient())
            {
                wc.Encoding = Encoding.UTF8;
                wc.Headers.Add("User-Agent", "ThunderDock-Updater");
                return wc.DownloadString(url);
            }
        }

        public static UpdateInfo CheckOnlineUpdate(string updateUrl)
        {
            if (string.IsNullOrWhiteSpace(updateUrl)) return null;
            string cleanUrl = updateUrl.Trim();
            try
            {
                // Support GitHub repo URLs (https://github.com/owner/repo) via Releases API + main branch fallback
                Match ghRepo = Regex.Match(cleanUrl, @"^https?://github\.com/([^/\s]+)/([^/\s#?]+?)(?:\.git)?/?$", RegexOptions.IgnoreCase);
                if (ghRepo.Success)
                {
                    string owner = ghRepo.Groups[1].Value;
                    string repo = ghRepo.Groups[2].Value;
                    string rawMainUrl = "https://raw.githubusercontent.com/" + owner + "/" + repo + "/main/ThunderDock.cs";
                    try
                    {
                        string apiUrl = "https://api.github.com/repos/" + owner + "/" + repo + "/releases/latest";
                        string json = FetchTextQuick(apiUrl);
                        JavaScriptSerializer js = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 };
                        Dictionary<string, object> obj = js.DeserializeObject(json) as Dictionary<string, object>;
                        if (obj != null)
                        {
                            string tag = obj.ContainsKey("tag_name") && obj["tag_name"] != null ? obj["tag_name"].ToString().Trim() : "";
                            string assetUrl = "";
                            object[] assets = obj.ContainsKey("assets") ? obj["assets"] as object[] : null;
                            if (assets != null)
                            {
                                foreach (object a in assets)
                                {
                                    Dictionary<string, object> ad = a as Dictionary<string, object>;
                                    if (ad == null) continue;
                                    string aname = ad.ContainsKey("name") && ad["name"] != null ? ad["name"].ToString() : "";
                                    string dl = ad.ContainsKey("browser_download_url") && ad["browser_download_url"] != null ? ad["browser_download_url"].ToString() : "";
                                    if (aname.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(dl))
                                    {
                                        assetUrl = dl;
                                        if (aname.IndexOf("EXE", StringComparison.OrdinalIgnoreCase) >= 0) break;
                                    }
                                }
                            }
                            if (string.IsNullOrEmpty(assetUrl)) assetUrl = rawMainUrl;
                            if (IsNewerVersion(tag, CurrentVersion))
                                return new UpdateInfo { DownloadUrl = assetUrl, Version = tag, IsOnline = true };
                        }
                    }
                    catch { }

                    // Fallback: check raw main/ThunderDock.cs directly
                    try
                    {
                        string rawText = FetchTextQuick(rawMainUrl);
                        string rawVer = ExtractVersionFromSource(rawText);
                        if (IsNewerVersion(rawVer, CurrentVersion))
                            return new UpdateInfo { DownloadUrl = rawMainUrl, Version = rawVer, IsOnline = true };
                    }
                    catch { }
                    return null;
                }

                // Direct ThunderDock.cs / raw GitHub file
                if (cleanUrl.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                {
                    string text = FetchTextQuick(cleanUrl);
                    string ver = ExtractVersionFromSource(text);
                    if (IsNewerVersion(ver, CurrentVersion))
                        return new UpdateInfo { DownloadUrl = cleanUrl, Version = ver, IsOnline = true };
                    return null;
                }

                // Direct .zip URL: download to temp and inspect embedded version
                if (cleanUrl.ToLowerInvariant().Contains(".zip"))
                {
                    string tmpZip = Path.Combine(Path.GetTempPath(), "ThunderDock_Check_" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".zip");
                    try
                    {
                        string curlExe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "curl.exe");
                        if (File.Exists(curlExe))
                        {
                            ProcessStartInfo psi = new ProcessStartInfo(curlExe, "-s -S -L --fail --max-time 25 -o \"" + tmpZip + "\" \"" + cleanUrl + "\"");
                            psi.CreateNoWindow = true; psi.UseShellExecute = false;
                            using (Process p = Process.Start(psi)) { p.WaitForExit(28000); }
                        }
                        else
                        {
                            using (WebClient wc = new WebClient()) { wc.Headers.Add("User-Agent", "ThunderDock-Updater"); wc.DownloadFile(cleanUrl, tmpZip); }
                        }
                        string ver = TryReadVersionFromFile(tmpZip);
                        if (IsNewerVersion(ver, CurrentVersion))
                            return new UpdateInfo { FilePath = tmpZip, DownloadUrl = cleanUrl, Version = ver, IsOnline = true };
                    }
                    catch { }
                    try { if (File.Exists(tmpZip)) File.Delete(tmpZip); } catch { }
                }
            }
            catch { }
            return null;
        }

        public static void ApplyUpdateFromFile(string sourcePath, Form owner)
        {
            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
                throw new FileNotFoundException("Update file not found.", sourcePath);

            string csc = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Microsoft.NET\Framework64\v4.0.30319\csc.exe");
            if (!File.Exists(csc))
                csc = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Microsoft.NET\Framework\v4.0.30319\csc.exe");
            if (!File.Exists(csc))
                throw new InvalidOperationException("Windows built-in C# compiler (csc.exe) was not found.");

            string stageDir = Path.Combine(Path.GetTempPath(), "thunderdock_upd_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(stageDir);

            string ext = Path.GetExtension(sourcePath).ToLowerInvariant();
            string stagedCs = null;
            string stagedIco = null;

            if (ext == ".cs")
            {
                stagedCs = Path.Combine(stageDir, "ThunderDock.cs");
                File.Copy(sourcePath, stagedCs, true);
            }
            else if (ext == ".zip")
            {
                ZipFile.ExtractToDirectory(sourcePath, stageDir);
                foreach (string f in Directory.GetFiles(stageDir, "*", SearchOption.AllDirectories))
                {
                    string fn = Path.GetFileName(f);
                    if (fn.Equals("ThunderDock.cs", StringComparison.OrdinalIgnoreCase)) stagedCs = f;
                    else if (fn.Equals("ThunderDock.ico", StringComparison.OrdinalIgnoreCase)) stagedIco = f;
                }
            }
            else
            {
                throw new InvalidOperationException("Please select a ThunderDock_EXE.zip or ThunderDock.cs update file.");
            }

            if (string.IsNullOrEmpty(stagedCs) || !File.Exists(stagedCs))
                throw new InvalidOperationException("No ThunderDock.cs found inside that update file.");

            string sample = File.ReadAllText(stagedCs, Encoding.UTF8);
            if (!sample.Contains("namespace ThunderDock"))
                throw new InvalidOperationException("That file does not appear to be a valid ThunderDock update.");

            string appDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            string exePath = Application.ExecutablePath;
            string destCs = Path.Combine(appDir, "ThunderDock.cs");
            string destIco = Path.Combine(appDir, "ThunderDock.ico");

            File.Copy(stagedCs, destCs, true);
            if (!string.IsNullOrEmpty(stagedIco) && File.Exists(stagedIco))
                File.Copy(stagedIco, destIco, true);

            string batPath = Path.Combine(stageDir, "apply_update.cmd");
            int pid = Process.GetCurrentProcess().Id;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("title Updating ThunderDock...");
            sb.AppendLine("echo Waiting for ThunderDock to close...");
            sb.AppendLine(":waitloop");
            sb.AppendLine("tasklist /FI \"PID eq " + pid + "\" 2>NUL | find /I \"" + pid + "\" >NUL");
            sb.AppendLine("if not errorlevel 1 (");
            sb.AppendLine("  timeout /t 1 /nobreak >NUL");
            sb.AppendLine("  goto waitloop");
            sb.AppendLine(")");
            sb.AppendLine("cd /d \"" + appDir + "\"");
            sb.AppendLine("set \"ICON_FLAG=\"");
            sb.AppendLine("if exist \"ThunderDock.ico\" set \"ICON_FLAG=/win32icon:ThunderDock.ico\"");
            sb.AppendLine("echo Rebuilding ThunderDock.exe...");
            sb.AppendLine("\"" + csc + "\" /nologo /target:winexe /optimize+ %ICON_FLAG% /out:\"" + exePath + "\" ^");
            sb.AppendLine("  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^");
            sb.AppendLine("  /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Web.Extensions.dll ^");
            sb.AppendLine("  \"ThunderDock.cs\"");
            sb.AppendLine("if errorlevel 1 (");
            sb.AppendLine("  echo.");
            sb.AppendLine("  echo Update build failed. Press any key to close.");
            sb.AppendLine("  pause");
            sb.AppendLine("  exit /b 1");
            sb.AppendLine(")");
            sb.AppendLine("start \"\" \"" + exePath + "\"");
            sb.AppendLine("rmdir /s /q \"" + stageDir + "\" >NUL 2>&1");

            File.WriteAllText(batPath, sb.ToString(), Encoding.ASCII);

            ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"" + batPath + "\"");
            psi.UseShellExecute = true;
            psi.WindowStyle = ProcessWindowStyle.Minimized;
            Process.Start(psi);

            if (owner != null) owner.Close();
            Application.Exit();
        }

        public static void ApplyUpdateFromUrl(string url, Form owner)
        {
            if (string.IsNullOrWhiteSpace(url))
                throw new InvalidOperationException("Please paste a valid update URL first (pointing to ThunderDock.cs or ThunderDock_EXE.zip).");

            string cleanUrl = url.Trim();
            string ext = cleanUrl.ToLowerInvariant().Contains(".zip") ? ".zip" : ".cs";
            string dlPath = Path.Combine(Path.GetTempPath(), "ThunderDock_OnlineUpdate" + ext);
            if (File.Exists(dlPath)) File.Delete(dlPath);

            string curlExe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "curl.exe");
            if (File.Exists(curlExe))
            {
                ProcessStartInfo psi = new ProcessStartInfo(curlExe,
                    "-s -S -L --fail --max-time 30 -o \"" + dlPath + "\" \"" + cleanUrl + "\"");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(35000);
                    if (p.ExitCode != 0 || !File.Exists(dlPath))
                        throw new InvalidOperationException("Could not download update from that URL.");
                }
            }
            else
            {
                using (WebClient wc = new WebClient())
                {
                    wc.Headers.Add("User-Agent", "ThunderDock");
                    wc.DownloadFile(cleanUrl, dlPath);
                }
            }

            ApplyUpdateFromFile(dlPath, owner);
        }
    }

    // =========================================================================
    // Settings Dialog (6 Curated Tactical Themes, 8 Languages, Automation, Data)
    // =========================================================================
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

            _contentHost.Controls.Add(MakeToggleRow("Watch Browser Downloads Folder", "Detect new .zip / .7z / .rar mod files saved by Chrome, Opera, or Edge.", s.WatchDownloads, 62, delegate(bool v) { s.WatchDownloads = v; }));
            _contentHost.Controls.Add(MakeToggleRow("Auto-Install New Mod Downloads", "Automatically install new mod archives the moment your browser finishes downloading them.", s.AutoInstallDownloads, 128, delegate(bool v) { s.AutoInstallDownloads = v; }));
            _contentHost.Controls.Add(MakeToggleRow("Auto-Scan War Thunder on Startup", "Automatically import new UserSkins & UserSights when ThunderDock opens.", s.AutoScanOnStart, 194, delegate(bool v) { s.AutoScanOnStart = v; }));
            _contentHost.Controls.Add(MakeToggleRow("Confirm Before Removing Mods", "Ask for confirmation before permanently deleting a mod's files.", s.ConfirmBeforeDelete, 260, delegate(bool v) { s.ConfirmBeforeDelete = v; }));
            _contentHost.Controls.Add(MakeToggleRow("Auto-Manage config.blk Flags", "Automatically toggle sound (enable_mod) & localization flags safely.", s.AutoManageConfigBlk, 326, delegate(bool v) { s.AutoManageConfigBlk = v; }));
        }

        private void BuildGameDataTab(AppSettings s)
        {
            _contentHost.Controls.Add(MakeSectionTitle("War Thunder LIVE Server Folder", 4));
            RoundedBox wtBox = new RoundedBox { Location = new Point(4, 32), Size = new Size(512, 82), FillColor = Theme.BgSurface, BorderColor = Theme.BorderSubtle, Radius = 10 };
            Label pathLbl = new Label { Text = string.IsNullOrEmpty(_engine.Data.WtDir) ? "Not connected yet" : _engine.Data.WtDir, Location = new Point(14, 10), Size = new Size(484, 22), Font = new Font("Consolas", 8.5f), ForeColor = Theme.TextPrimary, BackColor = Theme.BgSurface, AutoEllipsis = true };

            SmoothButton btnBrowse = new SmoothButton("Change Live Folder...", Theme.Accent, Theme.AccentHover, Theme.AccentSoft) { Location = new Point(14, 38), Size = new Size(156, 32) };
            btnBrowse.Click += delegate
            {
                using (FolderBrowserDialog dlg = new FolderBrowserDialog { Description = "Select your War Thunder LIVE Server folder" })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK) { _engine.Data.WtDir = dlg.SelectedPath; ApplyAndSave(); RenderTab(); }
                }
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
                using (FolderBrowserDialog dlg = new FolderBrowserDialog { Description = "Select your War Thunder DEV Server folder (WarThunderDev)" })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK) { _engine.Data.DevWtDir = dlg.SelectedPath; ApplyAndSave(); RenderTab(); }
                }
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
                using (FolderBrowserDialog dlg = new FolderBrowserDialog { Description = "Select where your browser saves downloaded mods" })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK) { s.CustomDownloadsDir = dlg.SelectedPath; ApplyAndSave(); RenderTab(); }
                }
            };
            dlBox.Controls.Add(dlPathLbl); dlBox.Controls.Add(btnDlPick);
            _contentHost.Controls.Add(dlBox);

            _contentHost.Controls.Add(MakeSectionTitle("Data & Backup Tools", 366));
            SmoothButton btnOpenData = new SmoothButton("Open ThunderDock Data Folder (.thunderdock)", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(4, 394), Size = new Size(340, 34), LeftAlign = true };
            btnOpenData.Click += delegate { Process.Start("explorer.exe", ModEngine.AppDataDir); };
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
                    btnHeroCheck.Text = "DOWNLOADING...";
                    hStatus.Text = "Downloading & rebuilding " + foundOnline.Version + "...";
                    SelfUpdater.UpdateInfo target = foundOnline;
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        try
                        {
                            if (!string.IsNullOrEmpty(target.FilePath) && File.Exists(target.FilePath))
                                SelfUpdater.ApplyUpdateFromFile(target.FilePath, null);
                            else
                                SelfUpdater.ApplyUpdateFromUrl(target.DownloadUrl, null);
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
                hStatus.Text = "Checking GitHub & Downloads folder...";
                hStatus.ForeColor = Theme.TextMuted;
                string repoUrl = string.IsNullOrWhiteSpace(s.UpdateUrl) ? SelfUpdater.DefaultRepoUrl : s.UpdateUrl;
                string dlDir = _engine.ActiveDownloadsDir;

                ThreadPool.QueueUserWorkItem(delegate
                {
                    SelfUpdater.UpdateInfo upd = SelfUpdater.CheckOnlineUpdate(repoUrl);
                    if (upd == null) upd = SelfUpdater.FindNewestDownloadedUpdate(dlDir);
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

            RoundedBox autoBox = new RoundedBox { Location = new Point(4, 148), Size = new Size(512, 82), FillColor = Theme.BgSurface, BorderColor = Theme.BorderSubtle, Radius = 10 };
            CheckBox chkAutoZip = new CheckBox
            {
                Text = "Auto-detect & auto-update when a newer ThunderDock .zip is downloaded",
                Checked = s.AutoApplyDownloadedUpdates,
                Location = new Point(14, 14),
                Size = new Size(484, 24),
                ForeColor = Theme.TextPrimary,
                BackColor = Theme.BgSurface,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold)
            };
            chkAutoZip.CheckedChanged += delegate { s.AutoApplyDownloadedUpdates = chkAutoZip.Checked; ApplyAndSave(); };

            CheckBox chkAutoOnline = new CheckBox
            {
                Text = "Check online Update URL for newer versions on startup",
                Checked = s.AutoCheckUpdates,
                Location = new Point(14, 44),
                Size = new Size(484, 24),
                ForeColor = Theme.TextPrimary,
                BackColor = Theme.BgSurface,
                Font = new Font("Segoe UI", 8.75f)
            };
            chkAutoOnline.CheckedChanged += delegate { s.AutoCheckUpdates = chkAutoOnline.Checked; ApplyAndSave(); };
            autoBox.Controls.Add(chkAutoZip); autoBox.Controls.Add(chkAutoOnline);
            _contentHost.Controls.Add(autoBox);

            RoundedBox localBox = new RoundedBox { Location = new Point(4, 240), Size = new Size(512, 114), FillColor = Theme.BgSurface, BorderColor = Theme.BorderSubtle, Radius = 10 };
            Label l1 = new Label { Text = "Local Update (.zip or .cs)", Location = new Point(14, 10), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = Theme.TextPrimary, BackColor = Theme.BgSurface };
            Label l2 = new Label { Text = "Download ThunderDock_EXE.zip to Downloads (auto-detected!) or pick/drop it manually.", Location = new Point(14, 32), Size = new Size(484, 22), Font = new Font("Segoe UI", 8.25f), ForeColor = Theme.TextMuted, BackColor = Theme.BgSurface };
            SmoothButton btnApplyFile = new SmoothButton("Install Update from File...", Theme.Accent, Theme.AccentHover, Theme.AccentSoft) { Location = new Point(14, 66), Size = new Size(220, 34) };
            btnApplyFile.Click += delegate
            {
                using (OpenFileDialog dlg = new OpenFileDialog { Title = "Select ThunderDock Update (.zip or .cs)", Filter = "ThunderDock Update (*.zip;*.cs)|*.zip;*.cs|All Files (*.*)|*.*" })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        try { SelfUpdater.ApplyUpdateFromFile(dlg.FileName, this); }
                        catch (Exception ex) { MessageBox.Show(this, ex.Message, "ThunderDock Update"); }
                    }
                }
            };
            SmoothButton btnScanDl = new SmoothButton("Scan Downloads for Update", Theme.BgInput, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(246, 66), Size = new Size(216, 34) };
            btnScanDl.Click += delegate
            {
                SelfUpdater.UpdateInfo found = SelfUpdater.FindNewestDownloadedUpdate(_engine.ActiveDownloadsDir);
                if (found != null)
                {
                    if (MessageBox.Show(this, "Found newer ThunderDock " + found.Version + " in Downloads (" + Path.GetFileName(found.FilePath) + ").\r\n\r\nUpdate and relaunch now?", "Update Found", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    {
                        try { SelfUpdater.ApplyUpdateFromFile(found.FilePath, this); }
                        catch (Exception ex) { MessageBox.Show(this, ex.Message, "ThunderDock Update"); }
                    }
                }
                else
                {
                    MessageBox.Show(this, "No newer ThunderDock update zip found in Downloads (current: " + SelfUpdater.CurrentVersion + ").", "ThunderDock Update");
                }
            };
            localBox.Controls.Add(l1); localBox.Controls.Add(l2); localBox.Controls.Add(btnApplyFile); localBox.Controls.Add(btnScanDl);
            _contentHost.Controls.Add(localBox);

            RoundedBox urlBox = new RoundedBox { Location = new Point(4, 364), Size = new Size(512, 132), FillColor = Theme.BgSurface, BorderColor = Theme.BorderSubtle, Radius = 10 };
            Label u1 = new Label { Text = "Online Update URL (GitHub Repo / Raw .cs / Direct .zip)", Location = new Point(14, 10), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = Theme.TextPrimary, BackColor = Theme.BgSurface };
            Label u2 = new Label { Text = "Paste your GitHub repo link (https://github.com/user/repo) or a direct .zip / .cs link.", Location = new Point(14, 30), Size = new Size(484, 18), Font = new Font("Segoe UI", 8.25f), ForeColor = Theme.TextMuted, BackColor = Theme.BgSurface };
            TextBox txtUrl = new TextBox { Location = new Point(14, 54), Size = new Size(484, 24), Text = s.UpdateUrl ?? "", BackColor = Theme.BgInput, ForeColor = Theme.TextPrimary, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Consolas", 8.5f) };
            txtUrl.TextChanged += delegate { s.UpdateUrl = txtUrl.Text.Trim(); };

            SmoothButton btnCheckUrl = new SmoothButton("Check & Install Online Update", Theme.Emerald, Theme.EmeraldHover, Theme.EmeraldSoft) { Location = new Point(14, 88), Size = new Size(256, 34) };
            btnCheckUrl.Click += delegate
            {
                s.UpdateUrl = txtUrl.Text.Trim();
                ApplyAndSave();
                if (string.IsNullOrWhiteSpace(s.UpdateUrl))
                {
                    MessageBox.Show(this, "Please paste a GitHub repo link or direct update URL first.", "ThunderDock Update");
                    return;
                }
                btnCheckUrl.Enabled = false;
                btnCheckUrl.Text = "Checking for updates...";
                string targetUrl = s.UpdateUrl;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    try
                    {
                        SelfUpdater.UpdateInfo info = SelfUpdater.CheckOnlineUpdate(targetUrl);
                        if (info == null)
                        {
                            if (!IsDisposed)
                            {
                                BeginInvoke((Action)delegate
                                {
                                    btnCheckUrl.Enabled = true;
                                    btnCheckUrl.Text = "Check & Install Online Update";
                                    MessageBox.Show(this, "ThunderDock is already up to date (" + SelfUpdater.CurrentVersion + ")!", "ThunderDock Update");
                                });
                            }
                            return;
                        }
                        if (!string.IsNullOrEmpty(info.FilePath) && File.Exists(info.FilePath))
                            SelfUpdater.ApplyUpdateFromFile(info.FilePath, null);
                        else
                            SelfUpdater.ApplyUpdateFromUrl(info.DownloadUrl, null);
                        if (!IsDisposed) BeginInvoke((Action)delegate { Close(); Application.Exit(); });
                    }
                    catch (Exception ex)
                    {
                        if (!IsDisposed)
                        {
                            BeginInvoke((Action)delegate
                            {
                                btnCheckUrl.Enabled = true;
                                btnCheckUrl.Text = "Check & Install Online Update";
                                MessageBox.Show(this, ex.Message, "ThunderDock Update");
                            });
                        }
                    }
                });
            };
            urlBox.Controls.Add(u1); urlBox.Controls.Add(u2); urlBox.Controls.Add(txtUrl); urlBox.Controls.Add(btnCheckUrl);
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
        private LivePost _activePost;
        private SmoothButton _btnLoadMore;
        private Panel _activeThumbWrap;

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
            _lblStatus = new Label { Text = "Loading War Thunder Live...", Dock = DockStyle.Fill, ForeColor = Theme.TextMuted, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 8.5f) };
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
            btnOpenPost.Click += delegate { if (_activePost != null) Process.Start(_activePost.PostUrl); };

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
            Process.Start(url);
        }

        private void LoadFeedAsync(bool reset)
        {
            int token = Interlocked.Increment(ref _feedToken);
            if (reset)
            {
                _page = 0;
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

                    foreach (LivePost p in posts) _cardFlow.Controls.Add(CreateLiveCard(p, token));

                    if (posts.Count >= 12)
                    {
                        _btnLoadMore = new SmoothButton("Load More Results", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Size = new Size(220, 40), Margin = new Padding(8, 12, 8, 24) };
                        _btnLoadMore.Click += delegate { _page++; LoadFeedAsync(false); };
                        _cardFlow.Controls.Add(_btnLoadMore);
                    }

                    _cardFlow.ResumeLayout();
                    _lblStatus.Text = "Loaded " + (_cardFlow.Controls.Count - (_btnLoadMore != null ? 1 : 0)) + " mods from War Thunder Live. Click any card for gallery & 1-click install.";
                });
            });
        }

        private RoundedBox CreateLiveCard(LivePost post, int token)
        {
            bool installed = _engine.IsPostInstalled(post);
            RoundedBox card = new RoundedBox { Size = new Size(354, 274), Margin = new Padding(0, 0, 14, 14), FillColor = Theme.BgSurface, BorderColor = installed ? Theme.Emerald : Theme.BorderSubtle, Radius = 12, Cursor = Cursors.Hand };
            CoverImageBox pic = new CoverImageBox
            {
                Location = new Point(2, 2),
                Size = new Size(350, 184),
                TopRadius = 11,
                PlaceholderText = "WT LIVE",
                CornerTag = installed ? "INSTALLED" : "",
                CornerTagBg = Theme.Emerald
            };
            Label title = new Label { Text = post.Title, Location = new Point(12, 194), Size = new Size(330, 24), Font = new Font("Segoe UI", 9.75f, FontStyle.Bold), ForeColor = Theme.TextPrimary, BackColor = Theme.BgSurface, AutoEllipsis = true, Cursor = Cursors.Hand };
            string metaText = post.Author + (post.SizeText.Length > 0 ? "  •  " + post.SizeText : "") + "  •  ♥ " + post.Likes;
            Label meta = new Label { Text = metaText, Location = new Point(12, 226), Size = new Size(226, 22), Font = new Font("Segoe UI", 8.25f), ForeColor = Theme.TextMuted, BackColor = Theme.BgSurface, AutoEllipsis = true, Cursor = Cursors.Hand };

            SmoothButton dlBtn = new SmoothButton(installed ? "Reinstall" : "Install", installed ? Theme.BgSurfaceHov : Theme.Accent, Theme.AccentHover, installed ? Theme.Emerald : Theme.AccentSoft)
            {
                Location = new Point(248, 222),
                Size = new Size(94, 32),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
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
                    Image raw = WTLiveClient.LoadImageFromPathOrUrl(coverUrl);
                    if (raw == null) return;
                    Bitmap scaled = Theme.ResizeCover(raw, 350, 184);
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
                        string targetUrl = !string.IsNullOrEmpty(post.ExternalUrl) ? post.ExternalUrl : post.PostUrl;
                        BeginInvoke((Action)delegate
                        {
                            _btnInstall.Enabled = true;
                            _btnInstall.Text = "Download & Install";
                            _dlProgress.Visible = false;
                            _lblStatus.Text = "External host detected — download in browser and ThunderDock will auto-detect it!";
                            if (MessageBox.Show(this,
                                "This post doesn't expose a direct WT Live archive (many 8K skins link to Google Drive or Mega).\r\n\r\nOpen " + targetUrl + " in your browser? Once you download the zip, ThunderDock will automatically detect it in your Downloads folder!",
                                "External Host", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                            {
                                Process.Start(targetUrl);
                            }
                        });
                        return;
                    }

                    BeginInvoke((Action)delegate { _btnInstall.Text = "Downloading..."; _lblStatus.Text = "Downloading from " + dlUrl; });

                    archivePath = Path.Combine(ModEngine.StagingDir, ModEngine.SanitizeName(post.Title) + "_" + Guid.NewGuid().ToString("N").Substring(0, 5) + ".pkg");
                    WTLiveClient.DownloadFileWithProgress(dlUrl, post.PostUrl, archivePath, post.SizeBytes, delegate(int pct)
                    {
                        if (!IsDisposed)
                        {
                            BeginInvoke((Action)delegate
                            {
                                _dlProgress.Value = pct;
                                _btnInstall.Text = "Downloading " + pct + "%...";
                            });
                        }
                    });

                    BeginInvoke((Action)delegate { _dlProgress.Value = 100; _btnInstall.Text = "Installing..."; });

                    if (post.CoverUrl.Length > 0)
                    {
                        try
                        {
                            tmpThumb = Path.Combine(ModEngine.StagingDir, "thumb_" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".jpg");
                            WTLiveClient.DownloadFileWithProgress(post.CoverUrl, post.PostUrl, tmpThumb, 0, null);
                        }
                        catch { tmpThumb = null; }
                    }

                    ModRecord rec = _engine.InstallFromSource(archivePath, post.Title, tmpThumb, post.Id, post.PostUrl);

                    BeginInvoke((Action)delegate
                    {
                        _btnInstall.Text = "Installed!";
                        _dlProgress.Visible = false;
                        _lblStatus.Text = "Installed '" + rec.Name + "' directly into War Thunder!";
                        _onInstalled(rec);
                    });
                }
                catch (Exception ex)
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
                            Process.Start(post.PostUrl);
                        }
                    });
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
        private readonly SmoothButton _btnSettings;
        private readonly SmoothButton _btnQuickFolder;
        private readonly SmoothButton _btnFolder;
        private readonly SmoothButton _btnRestore;
        private readonly SmoothButton _btnLaunch;
        private readonly SmoothButton _btnLive;
        private readonly SmoothButton _btnImport;
        private readonly SmoothButton _btnScan;
        private readonly SmoothButton _btnToggle;
        private readonly SmoothButton _btnRename;
        private readonly SmoothButton _btnSetImg;
        private readonly SmoothButton _btnOpenDir;
        private readonly SmoothButton _btnOpenLive;
        private readonly SmoothButton _btnRemove;
        private readonly RoundedBox _dlBanner;
        private readonly Label _lblDlBanner;
        private readonly RoundedBox _updBanner;
        private readonly Label _lblUpdBanner;
        private readonly SmoothButton _btnUpdNow;
        private readonly SmoothButton _btnUpdCancel;
        private readonly System.Windows.Forms.Timer _updCountdownTimer;
        private readonly HashSet<string> _dismissedUpdates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private SelfUpdater.UpdateInfo _pendingUpdate;
        private int _updCountdownSec = 0;
        private bool _updApplying = false;
        private readonly SmoothButton _btnStateAll;
        private readonly SmoothButton _btnStateOn;
        private readonly SmoothButton _btnStateOff;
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
        private readonly Dictionary<string, RoundedBox> _cardMap = new Dictionary<string, RoundedBox>();
        private readonly HashSet<string> _seenDownloads = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Two cleanly separated workspace modes: "skins" (UserSkins) and "mods" (Sound, Sights, Loc, Missions, Hangars)
        private string _workspaceMode = "skins";
        private string _activeFilter = "userskin";
        private string _stateFilter = "all";
        private string _selectedModId;
        private string _pendingDownload;
        private int _gridToken = 0;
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

            _navWrap = new Panel { Dock = DockStyle.Top, Height = 356, BackColor = Theme.BgSidebar, Padding = new Padding(0, 10, 0, 0) };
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
                nb.Click += delegate { _activeFilter = key; RefreshAll(); };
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

            _btnSettings = new SmoothButton("⚙  " + I18n.T("settings"), Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle)
            {
                Location = new Point(0, 118),
                Size = new Size(228, 36),
                LeftAlign = true,
                Radius = 9,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold)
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

            _picWrap = new RoundedBox { Dock = DockStyle.Top, Height = 164, FillColor = Theme.BgInput, BorderColor = Theme.BorderSubtle, Radius = 11, Padding = new Padding(2) };
            _inspPic = new CoverImageBox { Dock = DockStyle.Fill, TopRadius = 10, PlaceholderText = "PREVIEW" };
            _inspPic.Click += delegate { if (_selectedModId != null) ChangePreviewImage(); };
            _picWrap.Controls.Add(_inspPic);

            _inspTitle = new Label { Text = I18n.T("select_mod"), Dock = DockStyle.Top, Height = 34, Font = new Font("Segoe UI", 12f, FontStyle.Bold), ForeColor = Theme.TextPrimary, BackColor = Color.Transparent, Padding = new Padding(0, 8, 0, 0), AutoEllipsis = true };
            _inspMeta = new Label { Text = I18n.T("select_hint"), Dock = DockStyle.Top, Height = 44, ForeColor = Theme.TextMuted, BackColor = Color.Transparent, Font = new Font("Segoe UI", 8.5f) };
            _inspConflict = new Label { Text = "", Dock = DockStyle.Top, Height = 26, ForeColor = Theme.AmberSoft, BackColor = Color.Transparent, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold), Visible = false, AutoEllipsis = true };

            _inspBtns = new Panel { Dock = DockStyle.Bottom, Height = 198, BackColor = Color.Transparent };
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
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) Process.Start("explorer.exe", dir);
            };
            _btnOpenLive = new SmoothButton(I18n.T("wt_live_post"), Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(147, 0), Size = new Size(139, 34), Enabled = false };
            _btnOpenLive.Click += delegate
            {
                ModRecord m = _engine.ActiveMods.FirstOrDefault(x => x.Id == _selectedModId);
                if (m != null && !string.IsNullOrEmpty(m.WtLiveUrl)) Process.Start(m.WtLiveUrl);
            };
            row3.Controls.Add(_btnOpenDir);
            row3.Controls.Add(_btnOpenLive);

            _btnRemove = new SmoothButton(I18n.T("remove_mod"), Theme.DangerBg, Theme.DangerHover, Theme.DangerBorder) { Dock = DockStyle.Top, Height = 34, Enabled = false, ForeColor = Theme.DangerText };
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

            _inspBtns.Controls.Add(_btnRemove);
            _inspBtns.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.Transparent });
            _inspBtns.Controls.Add(row3);
            _inspBtns.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.Transparent });
            _inspBtns.Controls.Add(row2);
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
            _lblSubHeading = new Label { Text = "0 installed • Drag & drop .zip", Location = new Point(1, 41), AutoSize = true, Font = new Font("Segoe UI", 8.25f), ForeColor = Theme.TextMuted };
            titleStack.Controls.Add(_lblModePill);
            titleStack.Controls.Add(_lblHeading);
            titleStack.Controls.Add(_lblSubHeading);

            FlowLayoutPanel actionBtns = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 500, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Padding = new Padding(0, 8, 0, 0), BackColor = Color.Transparent };

            _btnLaunch = new SmoothButton(I18n.T("play_wt"), Theme.Emerald, Theme.EmeraldHover, Theme.EmeraldSoft) { Size = new Size(92, 36), Margin = new Padding(8, 0, 0, 0) };
            _btnLaunch.Click += delegate { LaunchWT(); };

            _btnLive = new SmoothButton("WT Live Skins", Theme.Accent, Theme.AccentHover, Theme.AccentSoft) { Size = new Size(138, 36), Margin = new Padding(8, 0, 0, 0) };
            _btnLive.Click += delegate { OpenLiveBrowser(GetLiveTabForCurrentMode()); };

            _btnImport = new SmoothButton("+ Add Skin", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Size = new Size(106, 36), Margin = new Padding(8, 0, 0, 0) };
            _btnImport.Click += delegate { ImportZip(); };

            _btnScan = new SmoothButton("Scan Skins", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Size = new Size(102, 36), Margin = new Padding(0) };
            _btnScan.Click += delegate { RunScanAsync(false); };

            actionBtns.Controls.Add(_btnLaunch);
            actionBtns.Controls.Add(_btnLive);
            actionBtns.Controls.Add(_btnImport);
            actionBtns.Controls.Add(_btnScan);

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
                Text = "⚡ SOUND MOD CONTROL DECK  •  sound\\mod & config.blk",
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
                Width = 175,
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
            Label col1Hdr = new Label { Text = "INSTALL & FOLDERS", Dock = DockStyle.Top, Height = 18, Font = new Font("Segoe UI", 7.25f, FontStyle.Bold), ForeColor = Theme.TextDim };
            _btnSndInstall = new SmoothButton("+ Select Sound Mod (.zip / .bank)", Theme.Accent, Theme.AccentHover, Theme.AccentSoft) { Dock = DockStyle.Top, Height = 34, Radius = 8, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _btnSndInstall.Click += delegate { ImportSoundModDirect(); };
            _btnSndOpenModDir = new SmoothButton("Open / Create sound\\mod", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Dock = DockStyle.Top, Height = 32, Radius = 8, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) };
            _btnSndOpenModDir.Click += delegate { OpenGameSubfolder("sound\\mod"); };
            _btnSndOpenSightsDir = new SmoothButton("Open UserSights Folder", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Dock = DockStyle.Top, Height = 32, Radius = 8, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) };
            _btnSndOpenSightsDir.Click += delegate { OpenGameSubfolder("UserSights"); };
            col1.Controls.Add(_btnSndOpenSightsDir);
            col1.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 7, BackColor = Color.Transparent });
            col1.Controls.Add(_btnSndOpenModDir);
            col1.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 7, BackColor = Color.Transparent });
            col1.Controls.Add(_btnSndInstall);
            col1.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 4, BackColor = Color.Transparent });
            col1.Controls.Add(col1Hdr);

            // Col 2: config.blk & Sound System
            Panel col2 = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 10, 0), BackColor = Color.Transparent };
            Label col2Hdr = new Label { Text = "CONFIG.BLK & SYSTEM", Dock = DockStyle.Top, Height = 18, Font = new Font("Segoe UI", 7.25f, FontStyle.Bold), ForeColor = Theme.TextDim };
            _btnSndCheckCfg = new SmoothButton("Check config.blk", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Dock = DockStyle.Top, Height = 29, Radius = 8, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) };
            _btnSndCheckCfg.Click += delegate { RunCheckConfigBlk(); };
            _btnSndToggleFlag = new SmoothButton("Add / Remove enable_mod:b=yes", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Dock = DockStyle.Top, Height = 29, Radius = 8, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) };
            _btnSndToggleFlag.Click += delegate { RunToggleSoundConfigFlag(); };
            _btnSndVerify = new SmoothButton("Verify Sound System Ready", Theme.Emerald, Theme.EmeraldHover, Theme.EmeraldSoft) { Dock = DockStyle.Top, Height = 29, Radius = 8, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) };
            _btnSndVerify.Click += delegate { RunVerifySoundSystem(); };
            _btnSndPurge = new SmoothButton("Delete All Sound Mods & Reset Config", Theme.DangerBg, Theme.DangerHover, Theme.DangerBorder) { Dock = DockStyle.Top, Height = 29, Radius = 8, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold), ForeColor = Theme.DangerText };
            _btnSndPurge.Click += delegate { RunPurgeAllSoundMods(); };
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
            Label col3Hdr = new Label { Text = "SOUND ACTIVITY LOG", Dock = DockStyle.Top, Height = 18, Font = new Font("Segoe UI", 7.25f, FontStyle.Bold), ForeColor = Theme.TextDim };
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
                _updCountdownTimer.Stop();
                if (_pendingUpdate != null && !string.IsNullOrEmpty(_pendingUpdate.FilePath))
                    _dismissedUpdates.Add(Path.GetFileName(_pendingUpdate.FilePath));
                _updBanner.Visible = false;
                ShowToast("Auto-update cancelled. You can still update anytime from Settings -> Updates.", Theme.AmberSoft);
            };
            _btnUpdNow = new SmoothButton("Update Now", Theme.Emerald, Theme.EmeraldHover, Theme.EmeraldSoft) { Dock = DockStyle.Right, Width = 124 };
            _btnUpdNow.Click += delegate { TriggerPendingUpdateNow(); };
            _lblUpdBanner = new Label { Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 9.25f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent, AutoEllipsis = true };
            _updBanner.Controls.Add(_lblUpdBanner);
            _updBanner.Controls.Add(_btnUpdNow);
            _updBanner.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8, BackColor = Color.Transparent });
            _updBanner.Controls.Add(_btnUpdCancel);

            _updCountdownTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _updCountdownTimer.Tick += delegate
            {
                if (_pendingUpdate == null || _updApplying) { _updCountdownTimer.Stop(); return; }
                _updCountdownSec--;
                if (_updCountdownSec <= 0)
                {
                    _updCountdownTimer.Stop();
                    TriggerPendingUpdateNow();
                }
                else
                {
                    string srcName = !string.IsNullOrEmpty(_pendingUpdate.FilePath) ? Path.GetFileName(_pendingUpdate.FilePath) : "Online";
                    _lblUpdBanner.Text = "⚡ ThunderDock " + _pendingUpdate.Version + " detected (" + srcName + ") — Auto-updating in " + _updCountdownSec + "s...";
                }
            };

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

            _centerWrap.Controls.Add(_toastBox);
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
            LinkLabel lblVerLink = new LinkLabel { Text = "ThunderDock " + SelfUpdater.CurrentVersion + " • Check Updates", Dock = DockStyle.Right, Width = 190, TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI", 8.25f, FontStyle.Bold), LinkColor = Theme.EmeraldSoft, ActiveLinkColor = Color.White, VisitedLinkColor = Theme.EmeraldSoft, LinkBehavior = LinkBehavior.HoverUnderline };
            lblVerLink.Click += delegate { OpenSettings("updates"); };
            _footer.Controls.Add(_lblStatus);
            _footer.Controls.Add(lblVerLink);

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
                if (files.Length == 1 && SelfUpdater.IsUpdatePackage(files[0]))
                {
                    if (MessageBox.Show(this,
                        "Detected a ThunderDock update file (" + Path.GetFileName(files[0]) + ").\r\n\r\nUpdate ThunderDock in place and relaunch now? Your mods and settings will not be touched.",
                        "Update ThunderDock", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        try { SelfUpdater.ApplyUpdateFromFile(files[0], this); }
                        catch (Exception ex) { MessageBox.Show(this, ex.Message, "ThunderDock Update"); }
                    }
                    return;
                }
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
                        if ((ext == ".zip" || ext == ".cs" || ext == ".7z" || ext == ".rar" || ext == ".blk" || ext == ".bank") && !_seenDownloads.Contains(name))
                        {
                            if (!ModEngine.IsFileReady(f)) continue;
                            _seenDownloads.Add(name);

                            // Detect downloaded ThunderDock update packages first!
                            if ((ext == ".zip" || ext == ".cs") && name.IndexOf("ThunderDock", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                string updFile = f;
                                ThreadPool.QueueUserWorkItem(delegate
                                {
                                    if (!SelfUpdater.IsUpdatePackage(updFile)) return;
                                    string ver = SelfUpdater.TryReadVersionFromFile(updFile);
                                    if (!SelfUpdater.IsNewerVersion(ver, SelfUpdater.CurrentVersion)) return;
                                    SelfUpdater.UpdateInfo info = new SelfUpdater.UpdateInfo { FilePath = updFile, Version = ver, IsOnline = false };
                                    if (!IsDisposed) BeginInvoke((Action)delegate { OfferOrAutoApplyUpdate(info); });
                                });
                                continue;
                            }

                            if (ext == ".cs") continue;
                            _pendingDownload = f;
                            if (_engine.Data.Settings.AutoInstallDownloads)
                            {
                                InstallPendingDownload();
                            }
                            else
                            {
                                _lblDlBanner.Text = "New download ready to install: " + name;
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
                _toastTimer.Stop();
                _updCountdownTimer.Stop();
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
            _lblModePill.Text = (isSkins ? "● " + srvTag + "  USER SKINS MODE  •  Vehicle Camouflages" : "● " + srvTag + "  USER MODS MODE  •  Sounds, Sights & Game Mods");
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
            _btnSettings.Location = new Point(0, ny + 48);

            _btnLive.Text = isSkins ? "WT Live Skins" : "WT Live Mods";
            _btnImport.Text = isSkins ? "+ Add Skin" : (_activeFilter == "sound" ? "+ Add Sound" : "+ Add Mod");
            _btnScan.Text = isSkins ? "Scan Skins" : "Scan Mods";

            UpdateSoundDeckLayout();
            UpdateStatePills();
        }

        private void UpdateSoundDeckLayout()
        {
            bool showDeck = (_workspaceMode == "mods" && _activeFilter == "sound");
            _soundDeckWrap.Visible = showDeck;
            if (!showDeck) return;
            _soundDeckBody.Visible = _soundDeckExpanded;
            _soundDeckWrap.Height = _soundDeckExpanded ? 236 : 58;
            _btnDeckToggle.Text = _soundDeckExpanded ? "▲ Hide" : "▼ Expand";
        }

        private void OpenGameSubfolder(string relSubfolder)
        {
            try
            {
                string dir = _engine.EnsureSubfolder(relSubfolder);
                Process.Start("explorer.exe", dir);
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
            bool on = cfg.IsSoundEnabled;
            AppendSoundLog("✓ config.blk checked: sound{ enable_mod:b=yes } is " + (on ? "ENABLED" : "NOT SET") + (cfg.IsReadOnly ? " (Read-Only)" : " (Writable)"));
            ShowToast(on ? "config.blk: enable_mod:b=yes is ON" : "config.blk: enable_mod:b=yes is OFF", on ? Theme.Emerald : Theme.AmberSoft);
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
                            ShowToast("All existing skins, sights, sounds & lang mods are up to date.", Theme.Accent);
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
            string dlDir = _engine.ActiveDownloadsDir;
            string updateUrl = _engine.Data.Settings.UpdateUrl;
            bool checkOnline = _engine.Data.Settings.AutoCheckUpdates;

            ThreadPool.QueueUserWorkItem(delegate
            {
                // 1. Check Downloads folder for an already-downloaded newer ThunderDock zip/cs
                SelfUpdater.UpdateInfo localUpd = SelfUpdater.FindNewestDownloadedUpdate(dlDir);
                if (localUpd != null)
                {
                    if (!IsDisposed) BeginInvoke((Action)delegate { OfferOrAutoApplyUpdate(localUpd); });
                    return;
                }

                // 2. Check configured online Update URL if enabled
                if (checkOnline && !string.IsNullOrWhiteSpace(updateUrl))
                {
                    SelfUpdater.UpdateInfo onlineUpd = SelfUpdater.CheckOnlineUpdate(updateUrl);
                    if (onlineUpd != null && !IsDisposed)
                        BeginInvoke((Action)delegate { OfferOrAutoApplyUpdate(onlineUpd); });
                }
            });
        }

        private void OfferOrAutoApplyUpdate(SelfUpdater.UpdateInfo info)
        {
            if (info == null || _updApplying) return;
            if (!string.IsNullOrEmpty(info.FilePath) && _dismissedUpdates.Contains(Path.GetFileName(info.FilePath)))
                return;

            _pendingUpdate = info;
            string srcName = !string.IsNullOrEmpty(info.FilePath) ? Path.GetFileName(info.FilePath) : "Online Release";

            if (!info.IsOnline && _engine.Data.Settings.AutoApplyDownloadedUpdates)
            {
                _updCountdownSec = 4;
                _lblUpdBanner.Text = "⚡ ThunderDock " + info.Version + " detected (" + srcName + ") — Auto-updating in " + _updCountdownSec + "s...";
                _btnUpdNow.Text = "Update Now";
                _btnUpdCancel.Text = "Cancel";
                _updBanner.Visible = true;
                ShowToast("ThunderDock " + info.Version + " zip detected! Auto-updating...", Theme.Emerald);
                _updCountdownTimer.Stop();
                _updCountdownTimer.Start();
            }
            else
            {
                _lblUpdBanner.Text = info.IsOnline
                    ? "⚡ New ThunderDock update available: " + info.Version + " (current: " + SelfUpdater.CurrentVersion + ")"
                    : "⚡ ThunderDock " + info.Version + " update ready in Downloads (" + srcName + ")";
                _btnUpdNow.Text = info.IsOnline ? "Download & Update" : "Update Now";
                _btnUpdCancel.Text = "Later";
                _updBanner.Visible = true;
                ShowToast("ThunderDock " + info.Version + " update available!", Theme.Emerald);
            }
        }

        private void TriggerPendingUpdateNow()
        {
            if (_pendingUpdate == null || _updApplying) return;
            _updApplying = true;
            _updCountdownTimer.Stop();
            _btnUpdNow.Enabled = false;
            _btnUpdCancel.Enabled = false;
            _lblUpdBanner.Text = "⚡ Updating ThunderDock to " + _pendingUpdate.Version + "... Rebuilding & relaunching...";
            SelfUpdater.UpdateInfo target = _pendingUpdate;

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (!string.IsNullOrEmpty(target.FilePath) && File.Exists(target.FilePath))
                        SelfUpdater.ApplyUpdateFromFile(target.FilePath, null);
                    else
                        SelfUpdater.ApplyUpdateFromUrl(target.DownloadUrl, null);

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
            try
            {
                ModRecord rec = _engine.InstallFromSource(_pendingDownload, null, null, "", "");
                _selectedModId = rec.Id;
                _dlBanner.Visible = false;
                FocusModeForMod(rec);
                if (rec.Type == "sound") AppendSoundLog("✓ Auto-installed sound mod from Downloads: " + rec.Name);
                ShowToast("Installed '" + rec.Name + "' from Downloads!", Theme.Emerald);
                RefreshAll();
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "ThunderDock"); }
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
            _btnQuickFolder.NormalBg = Theme.BgSurface; _btnQuickFolder.HoverBg = Theme.BgSurfaceHov; _btnQuickFolder.BorderCol = Theme.BorderSubtle;

            _btnFolder.Text = I18n.T("change_folder");
            _btnFolder.NormalBg = Theme.BgSurface; _btnFolder.HoverBg = Theme.BgSurfaceHov; _btnFolder.BorderCol = Theme.BorderSubtle;
            _btnRestore.Text = I18n.T("restore_cfg");
            _btnRestore.NormalBg = Theme.BgSurface; _btnRestore.HoverBg = Theme.BgSurfaceHov; _btnRestore.BorderCol = Theme.BorderSubtle;

            _btnLaunch.Text = I18n.T("play_wt");
            _btnLive.NormalBg = Theme.Accent; _btnLive.HoverBg = Theme.AccentHover; _btnLive.BorderCol = Theme.AccentSoft;
            _btnImport.NormalBg = Theme.BgSurface; _btnImport.HoverBg = Theme.BgSurfaceHov; _btnImport.BorderCol = Theme.BorderSubtle;
            _btnScan.NormalBg = Theme.BgSurface; _btnScan.HoverBg = Theme.BgSurfaceHov; _btnScan.BorderCol = Theme.BorderSubtle;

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

        private void ChooseFolder()
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog { Description = "Select your War Thunder installation folder" })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _engine.ActiveWtDir = dlg.SelectedPath;
                    _engine.Save();
                    AppendSoundLog("✓ Connected game folder: " + dlg.SelectedPath);
                    ShowToast("Connected to War Thunder folder!", Theme.Emerald);
                    RefreshAll();
                }
            }
        }

        private void ImportZip()
        {
            if (_workspaceMode == "mods" && _activeFilter == "sound")
            {
                ImportSoundModDirect();
                return;
            }
            using (OpenFileDialog dlg = new OpenFileDialog { Multiselect = true, Filter = "Mod Archives (*.zip;*.7z;*.rar;*.blk;*.bank)|*.zip;*.7z;*.rar;*.blk;*.bank|All Files (*.*)|*.*" })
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
                _lblCfgStatus.Text = "Sound: " + (soundOn ? "ON" : "OFF") + "  •  Loc: " + (cfg.IsLocalizationEnabled ? "ON" : "OFF");
                _lblDeckCfgBadge.Text = (isDev ? "[DEV] " : "[LIVE] ") + (soundOn ? "enable_mod:b=yes  ON" : "enable_mod:b=yes  OFF");
                _lblDeckCfgBadge.ForeColor = soundOn ? Theme.EmeraldSoft : Theme.AmberSoft;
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
            _lblSubHeading.Text = modeTotal + (isSkins ? " skins" : " user mods") + " installed  •  " + modeActive + " active  •  Drag & drop .zip";

            _btnImport.Text = isSkins ? "+ Add Skin" : (_activeFilter == "sound" ? "+ Add Sound" : "+ Add Mod");
            _btnVanilla.Enabled = modeTotal > 0;
            _btnVanilla.Text = modeActive > 0
                ? (isSkins ? "Disable All Skins" : "Disable All Mods")
                : (isSkins ? "Enable All Skins" : "Enable All Mods");
            _btnVanilla.Invalidate();

            UpdateSoundDeckLayout();
            RefreshGrid();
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
            if (d == "compact") return new Size(206, 200);
            if (d == "large") return new Size(276, 252);
            return new Size(236, 224);
        }

        private void RefreshGrid()
        {
            Size cs = GetCardSize();
            bool isSkins = _workspaceMode == "skins";
            string q = _searchBox.Inner.Text.Trim().ToLowerInvariant();
            List<ModRecord> filtered = new List<ModRecord>();
            foreach (ModRecord mod in _engine.ActiveMods)
            {
                if (isSkins && mod.Type != "userskin") continue;
                if (!isSkins && mod.Type == "userskin") continue;
                if (!isSkins && _activeFilter != "all_mods_only" && mod.Type != _activeFilter) continue;
                if (_stateFilter == "on" && !mod.Enabled) continue;
                if (_stateFilter == "off" && mod.Enabled) continue;
                if (q.Length > 0 && !mod.Name.ToLowerInvariant().Contains(q)) continue;
                filtered.Add(mod);
            }
            _cardFlow.SetData(filtered, cs, _engine.Data.Settings.ShowBrowseCard, isSkins, _selectedModId, _engine.ActiveWtDir);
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
                _btnRename.Enabled = false;
                _btnSetImg.Enabled = false;
                _btnOpenDir.Enabled = false;
                _btnOpenLive.Enabled = false;
                _btnRemove.Enabled = false;
                return;
            }

            _inspTitle.Text = mod.Name;
            _inspMeta.Text = Theme.GetTypeLabel(mod.Type) + "  •  " + (mod.Enabled ? I18n.T("active") : I18n.T("disabled")) +
                "\r\n" + mod.DetectionReason + "  (" + mod.Files.Count + " files)";

            List<string> conflicts = _engine.FindConflicts(mod);
            if (conflicts.Count > 0)
            {
                _inspConflict.Text = "Conflict with: " + string.Join(", ", conflicts.ToArray());
                _inspConflict.Visible = true;
            }
            else _inspConflict.Visible = false;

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
                    Bitmap scaled = Theme.ResizeCover(raw, 286, 160);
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
                    string vehId;
                    string vehPath = VehicleArtResolver.GetOrFetchVehicleImagePath(modRef, wtDirSnap, out vehId);
                    if (string.IsNullOrEmpty(vehPath) || !File.Exists(vehPath)) return;
                    Image raw = WTLiveClient.LoadImageFromPathOrUrl(vehPath);
                    if (raw == null) return;
                    Bitmap scaled = Theme.ResizeVehicleStudio(raw, 286, 160);
                    raw.Dispose();
                    if (scaled == null) return;
                    if (IsDisposed || _inspPic.IsDisposed) { scaled.Dispose(); return; }
                    try
                    {
                        BeginInvoke((Action)delegate
                        {
                            if (IsDisposed || _inspPic.IsDisposed || _selectedModId != targetModId) { scaled.Dispose(); return; }
                            _inspPic.SetImage(scaled);
                        });
                    }
                    catch { scaled.Dispose(); }
                });
            }
            else _inspPic.Invalidate();

            foreach (string f in mod.Files.Take(200)) _inspFiles.Items.Add(f);
            if (mod.Files.Count > 200) _inspFiles.Items.Add("... +" + (mod.Files.Count - 200) + " more files");

            _btnToggle.Enabled = true;
            _btnRename.Enabled = true;
            _btnSetImg.Enabled = true;
            _btnOpenDir.Enabled = true;
            _btnOpenLive.Enabled = !string.IsNullOrEmpty(mod.WtLiveUrl);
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
            NativeWin.EnableDpiAwareness();
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768;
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
