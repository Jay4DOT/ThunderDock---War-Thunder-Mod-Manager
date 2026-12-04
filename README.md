# ⚡ ThunderDock (v4.3) — Tactical War Thunder Mod Manager

A fast, standalone native Windows mod manager for **War Thunder** with separated **USER SKINS** and **USER MODS** modes, full **LIVE Server & DEV Server** separation, an integrated **Sound Mod Control Deck**, automatic **Sound & Localization Mod recognition**, official **War Thunder 3D vehicle renders**, built-in **WT Live** 1-click installs, and an **automatic in-place Self-Updater**.

## Features

- **LIVE Server & DEV Server (`WarThunderDev`) Profiles** — Switch between your LIVE and DEV installations with one click in the bottom-left **GAME LINK** card. Each server keeps its own game folder, mod list, disabled stash, `config.blk`, and launcher target.
- **Separated `USER SKINS` & `USER MODS` Modes** — Keep vehicle camouflages cleanly separated from Sound Mods, UserSights, Localization, UserMissions, and Custom Hangars.
- **Sound Mod Control Deck & Auto-Recognition** — Direct `.zip`/`.bank` extraction into `sound\mod`, `config.blk` (`enable_mod:b=yes`) verification & toggle, 5-point system check, clean purge, and automatic fingerprinting of popular packs (**OPEX / IWSM**, **RCSM**, **IASM**, **Epic Thunder**, **Fury Thunder**, **KAGSM**, crew voices, realistic/historical localizations, and translations).
- **Automatic 3D Vehicle Cover Art** — UserSkins and UserSights without preview images automatically pull official War Thunder 3D vehicle renders on a dark studio backdrop and cache them locally.
- **Built-in WT Live Browser** — Browse and 1-click install directly inside ThunderDock (powered by Windows 11 `curl.exe` TLS 1.3 / HTTP/2), plus **Paste Link** and optional **Auto-Install Downloads**.
- **Smart Auto-Updater** — Automatically detects newer `ThunderDock_EXE.zip` downloads in your Downloads folder (with a 4-second countdown banner & Cancel option) and supports automatic startup checks against your GitHub Releases page.
- **Customizable Tactical UI** — 6 curated dark palettes (Afterburner Crimson, Night Vision, F-16 HUD Cyan, Desert Storm, Stealth Violet, Cobalt Strike) and 8 interface languages.

## Download & Install

### Option 1 — Download Pre-Built Release (Recommended)
1. Open the **[Releases](../../releases)** page on the right.
2. Download **`ThunderDock_EXE.zip`** (or **`ThunderDock.exe`**) from the latest release.
3. Extract and run **`ThunderDock.exe`**.

### Option 2 — Build Locally on Windows 10/11 (Zero Downloads Needed)
1. Click **Code → Download ZIP** and extract the folder.
2. Double-click **`Make_ThunderDock_EXE.bat`** — it compiles `ThunderDock.exe` using Windows' built-in `.NET Framework 4.x` compiler and launches it automatically.

## Updating ThunderDock

- **Automatic Zip Update**: Just download the latest `ThunderDock_EXE.zip` to your Downloads folder — ThunderDock v4.3+ detects it automatically and updates itself in place without touching your mods or settings.
- **Automatic GitHub Update Checks**: Paste this repository URL (`https://github.com/Jay4DOT/ThunderDock---War-Thunder-Mod-Manager`) into **Settings → Updates** so ThunderDock checks GitHub Releases on startup and updates in 1 click.

## License

MIT License — see [LICENSE](LICENSE).
