# GBACartBackup

**NOTE: THIS PROJECT WAS "VIBE-CODED"**

This repository contains a personal utility written quickly to solve a specific need. The code was developed for convenience and rapid iteration rather than to be a polished, production-ready library. Expect rough edges, pragmatic shortcuts, and decisions made to fit a personal workflow.

Overview
--------
This app was made to help manage and protect save game data from all my flashcarts and modded devices. Nothing is worse than a corrupted SD card when all your eggs are in one basket. I started this project just for backing up my SuperFW cart, but it expanded to support many of my flashcarts. The application scans removable media, identifies the platform (via rules or manual assignment), and copies detected save files into an organized destination. Backups are archived and logged to help recover from media failures.

Planned features
----------------
- Add support for dumping and backing up additional platforms (PS2, GameCube and more).
- Improve detection heuristics and add more robust logging and UI polish.

How it works
------------
- Settings are persisted in `%LOCALAPPDATA%\GBACartBackup\settings.json` using `SettingsManager`.
- Backups are stored in a configured destination (default `~/HandheldSaves`) and include a `backupLog.json` for recent backup timestamps.
- `SaveFileLocator` contains system-specific logic and supports user-configured relative save paths (e.g. `roms\\nds\\saves`).
- The Settings UI exposes auto-assign rules (volume label and marker files), assignments, and default paths.

Building
--------
Requires: .NET 10 SDK

From repository root:

```bash
dotnet build
```

Running
-------
Run from your IDE or:

```bash
dotnet run --project GBACartBackup.csproj
```

Usage notes
-----------
- Configure default save locations and assignment rules in Settings.
- Insert removable media and allow the app to detect and/or assign the system. The Backup button will enable when saves are found.
- Use "Open Backups Folder" in Settings to open the destination folder.

License & contribution
----------------------
This was developed as a personal tool. Contributions are welcome but expect code to favor pragmatic fixes. Review code and tests before reuse in critical scenarios.