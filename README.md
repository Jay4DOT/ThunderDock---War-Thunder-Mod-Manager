# ThunderDock — War Thunder Mod Manager

[[https://img.shields.io/github/v/release/Jay4DOT/ThunderDock---War-Thunder-Mod-Manager?style=for-the-badge&color=e63946]](https://github.com/Jay4DOT/ThunderDock---War-Thunder-Mod-Manager/releases/latest)
[[https://img.shields.io/badge/Windows-10%20%2F%2011-0078D6?style=for-the-badge]](https://github.com/Jay4DOT/ThunderDock---War-Thunder-Mod-Manager/releases/latest)
[[https://img.shields.io/github/license/Jay4DOT/ThunderDock---War-Thunder-Mod-Manager?style=for-the-badge]](LICENSE)

A fast, standalone, 100% open-source Windows mod manager for **War Thunder** with a dark Tactical Avionics HUD. Install, organize, toggle, and verify UserSkins, UserSights, Sound Mods, Custom Hangars, Localizations, and Missions in one click.

> **[Download Latest Release (ThunderDock.exe)](https://github.com/Jay4DOT/ThunderDock---War-Thunder-Mod-Manager/releases/latest)** — 1-click standalone `.exe`, no `.NET` install or setup required.

---

## Screenshots

| Hangar & UserSkins Grid | Built-In WT Live Store |
| :---: | :---: |
| [<img width="2559" height="1385" alt="Screenshot 2026-12-08 210609" src="https://github.com/user-attachments/assets/d675768f-849d-488d-97c9-0c2a7a2a71a1" />] | [<img width="2559" height="1390" alt="Screenshot 2026-12-08 210647" src="https://github.com/user-attachments/assets/3bf83e7e-fb77-42b4-83fd-87499ded9d0e" />] |

[screenshots/tools.png]

---

## Key Features
- **1-Click Built-In WT Live Store:** Browse Camouflages, Sound Mods, User Sights, Missions, and Hangars with full uncropped poster previews and 1-click install.
- **Smart Folder Routing:** Automatically installs UserSights into War Thunder's `Documents\My Games\WarThunder\Saves\<account_id>\production\UserSights` folder (including OneDrive-redirected Documents) and routes loose `.blk` sights into `all_tanks`.
- **Sound Mod Control Deck & Load Order:** Manage `sound\mod` priority overrides (e.g., crew voices over main sound overhauls) and automatically toggle `enable_mod:b=yes` in `config.blk`.
- **Mod Health Scanner:** Detects missing or 0-byte corrupted mod files, flags broken cards with `! BUGGED`, and lets you inspect exact broken file paths or reinstall in 1 click.
- **LIVE & DEV Server Profiles:** Switch cleanly between War Thunder Live and Dev Server installs.
- **Open-Source & SHA-256 Verified:** Full `.NET 8` C# source code in `src/` with automated GitHub Actions builds and mandatory SHA-256 verification on updates.

## How to Install (No Prerequisites)
1. Go to the **[Releases](https://github.com/Jay4DOT/ThunderDock---War-Thunder-Mod-Manager/releases/latest)** page.
2. Download **`ThunderDock.exe`**.
3. Double-click **`ThunderDock.exe`** to launch. Your mods and settings are stored safely in `%AppData%\ThunderDock`.
4. *(Optional)* Verify your download against `SHA256SUMS.txt`.

## FAQ

**Will this get me banned in War Thunder?**  
No. ThunderDock does not inject into the game or modify game binaries. It only manages War Thunder's official user-content folders (`UserSkins`, `UserSights`, `UserMissions`, `lang`, `sound\mod`, custom hangars) and standard `config.blk` flags.

**Why does Windows SmartScreen show a warning on first launch?**  
Independent open-source apps don't pay for expensive EV code-signing certificates, so Windows flags new `.exe` releases until enough people run them. You can read every line of code in `src/`, build it yourself with `Build_DotNet8.bat`, or verify the release against `SHA256SUMS.txt`.
