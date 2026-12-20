# Hell Mode Co-op Setup

A Windows installer for playing **Exanima Hell Mode with UEMM 0.7.1**. It creates a separate game folder, launcher and save profile. Your Steam files stay in place.

**Alpha 0.2.0** · Windows x64 · 12 GB free space · .NET Framework 4.8

![The setup window with Steam detected, individual ZIP selectors and a choice of destination](docs/setup.png)

## What you need

Get **Hellmode-Coop-Setup.exe** from Releases. If you downloaded a setup ZIP, extract it first. Each player also needs their own Steam game and these three original mod archives.

| Input | Required version | Where to get it |
| --- | --- | --- |
| Exanima | 0.9.5.2g, Steam build 25803178 | Your installed Steam copy |
| Hell Mode | Beta 1.1.0.3 | [Hell Mode release post](https://discord.com/channels/578412217838469123/1084063433651130418/1298172627877367848) |
| Compatibility patch | Patch 3 | [Patch 3 post](https://discord.com/channels/578412217838469123/922146941968715816/1555084132927930459) |
| UEMM | 0.7.1 | [Veliathon’s GitHub release](https://github.com/Veliathon/UnofficialExanimaMPMod/releases/tag/v0.7.1) |

Join the [Council of Conservers Discord](https://discord.com/invite/KWrCfZbskt) to view the Hell Mode posts. Keep all three mod ZIPs **unextracted**. They may have different names and live in different folders or on different drives.

## Install

1. Close Exanima and UEMM. Open **Hellmode-Coop-Setup.exe**. If setup misses your game, click **Browse** beside Exanima and select the original `Exanima.exe` in your Steam library.
2. Drop the ZIPs on the window or browse for them separately. You can also select all three at once. Setup can find matching archives beside the installer or a selected ZIP.
3. Check the destination and click **Install**. Setup checks the input files and builds a separate folder called `Exanima Hell Mode Co-op`. It stops if that folder already exists.
4. When setup finishes, start Steam and click **Open UEMM**. Confirm the UEMM game path ends in `Exanima Hell Mode Co-op\Game`, then click **Install** in UEMM once.
5. For future sessions, use the **Hell Mode Co-op** desktop shortcut or `Start-Hellmode-Coop.exe` in the new folder. The three ZIPs and setup program are no longer needed to play.

The default install location is `%LOCALAPPDATA%\Games\Exanima Hell Mode Co-op`. The setup program is unsigned. It works offline. Only selecting a download link opens a browser. UEMM uses Steam for online play.

## Play together

Use this setup on **both PCs**. Start a fresh campaign. On the host, select **Steam → Host → Invite only** and start hosting. Invite the other player from the in-game **F1** panel. The join code alone is insufficient in Invite only mode.

On the other PC, select **Steam → Join** in the co-op launcher, enter the host’s code and click **Connect**. Wait for both players to appear before the host selects **Begin**. Create both characters on Level 1. On a continued game, use **Possess** for the correct available character.

Set super sampling to **High** as recommended by Hell Mode. Check both players’ equipment and save/rejoin behavior early in the run.

## Saves and troubleshooting

- **Backups.** Close Exanima and UEMM and copy the entire `Profile\ExanimaCoop` folder to a safe location. The host’s campaign lives under `HostSaves\Exanima` inside that folder.
- **First named save.** On a fresh character, open the Esc menu, resume, then reopen it before choosing Save. Confirm the game displays **Saved as**. UEMM can reject a named copy before the first regular save exists.
- **File mismatch.** Check the versions in the table. Use the original ZIPs and clean Steam game files. Renaming a ZIP is fine. Repacking it changes the file check.
- **Existing install.** Use the launcher inside it or select a different parent folder. Keep each copy and its profile together. Older Test-001 copies use their original launcher and `TestProfile` folder. Setup does not migrate saves.
- **Removal.** Back up your profile first. Remove the separate installation folder and any shortcut you created. The folder contains its co-op saves.

## Compatibility

This is a data-only integration. It applies Hell Mode, overlays Patch 3, retains two additional Steam actor templates and keeps the Steam executable unchanged. It omits Hell Mode’s executable changes to body and race limits, spawn placement and portal appearance. It leaves UEMM networking and save logic unchanged.

The reference build passed an invite-only host test with The Unknown, Level 1, a named save and a reload. The first load reported one missing database object, and the title text overlaps. Two-player synchronization, reconnects, combat and later levels still need live testing.

## Building from source

Run `build.cmd` on 64-bit Windows with the .NET Framework 4.8 compiler. The output is `dist\Hellmode-Coop-Setup.exe`. Run `build.cmd test` for local checks and UI previews. [Build and release notes](docs/BUILD.md) cover the optional full installation test.

This independent installer was created with assistance from ChatGPT. Credit belongs to Bare Mettle for Exanima, the Hell Mode creators and patch contributors for their mod, and Veliathon for UEMM. No affiliation or endorsement is implied. The installer contains only the setup tool and its launcher. Game data, third-party mods, profiles and saves are excluded.
