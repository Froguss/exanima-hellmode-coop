# Exanima Hell Mode Co-op

**0.3.2 Alpha** · Windows x64 · .NET Framework 4.8 · UEMM 0.7.1

| Choose one download per PC | What to do |
| --- | --- |
| [**Setup.exe**](https://github.com/Froguss/exanima-hellmode-coop/releases/download/v0.3.2-alpha/Hellmode-Coop-Setup.exe) | New installation. Have your [game and three mod ZIPs](#what-you-need-for-a-fresh-install) ready. |
| [**Update.exe**](https://github.com/Froguss/exanima-hellmode-coop/releases/download/v0.3.2-alpha/Hellmode-Coop-Update.exe) | Already playing on 0.2.1, 0.2.2 or an earlier 0.3.2 build. Keep your co-op folder and saves. |

## Update an existing copy

1. Close Exanima, UEMM and Party Frames on both PCs. Back up `Profile\ExanimaCoop` before playing an alpha build.
2. Run **Hellmode-Coop-Update.exe** on each PC. If your installation is in a custom folder, browse to `Start-Hellmode-Coop.exe`.
3. Click **Update to 0.3.2**. When it finishes, play using your usual shortcut.

On 0.2.2 and the earlier 0.3.2 build, Update replaces only the launcher. It keeps your previous copy as `Start-Hellmode-Coop.exe.bak` or a numbered backup. Running Update again skips an identical launcher. To undo the launcher change, close the game and both launchers, move the new launcher aside and rename the appropriate backup to `Start-Hellmode-Coop.exe`.

On 0.2.1, select the original Steam `Exanima.exe` when prompted. The updater also applies the menu and loot fixes and keeps `Resource.rpk.0.2.1.bak`. Older or modified installations need Setup in a separate folder.

## What changed in 0.3.2

- **Party frames** appear in combat by default. In windowed mode, press **Tab** near a teammate on the same level. Each player can turn on **Extras → Always visible**.
- **Joining players** get an updated startup check for their own game session. The overlay can display health and stamina while focus is unavailable.
- **Portraits** refresh while a teammate’s inventory is open and keep the last view when it closes.
- **Extra night vision gear** is optional for the host. Set **Max players** to your party size. Extras appear at the original loot sites in newly generated areas. Previously visited areas keep their saved contents.

See [launcher options and troubleshooting](launcher/README.md) for details. These tools are unsigned. The new packaging and client changes still need testing in a live Windows co-op session.

## What you need for a fresh install

Allow 12 GB of free space. Each player needs their own copy of Exanima and the following files.

| Input | Required version | Where to get it |
| --- | --- | --- |
| Exanima | 0.9.5.2g, Steam build 25803178 | Your installed Steam copy |
| Hell Mode | Beta 1.1.0.3 | [Hell Mode release post](https://discord.com/channels/578412217838469123/1084063433651130418/1298172627877367848) |
| Compatibility patch | Patch 3 | [Patch 3 post](https://discord.com/channels/578412217838469123/922146941968715816/1555084132927930459) |
| UEMM | 0.7.1 | [Veliathon’s GitHub release](https://github.com/Veliathon/UnofficialExanimaMPMod/releases/tag/v0.7.1) |

Join the [Council of Conservers Discord](https://discord.com/invite/KWrCfZbskt) to view the Hell Mode posts. Keep all three mod ZIPs **unextracted**. They may have different names and live in different folders or on different drives.

## Install a new copy

1. Close Exanima and UEMM. Open **Hellmode-Coop-Setup.exe**. If setup misses your game, click **Browse** beside Exanima and select the original `Exanima.exe` in your Steam library.
2. Drop the ZIPs on the window or browse for them separately. You can also select all three at once. Setup can find matching archives beside the installer or a selected ZIP.
3. Check the destination and click **Install**. Setup checks the input files and builds a separate folder called `Exanima Hell Mode Co-op`. It stops if that folder already exists.
4. When setup finishes, start Steam and click **Open UEMM**. Confirm the UEMM game path ends in `Exanima Hell Mode Co-op\Game`, then click **Install** in UEMM once.
5. For future sessions, use the **Hell Mode Co-op** desktop shortcut or `Start-Hellmode-Coop.exe` in the new folder. The three ZIPs and setup program are no longer needed to play.

The default install location is `%LOCALAPPDATA%\Games\Exanima Hell Mode Co-op`. The setup program is unsigned. It works offline. Only selecting a download link opens a browser. UEMM uses Steam for online play.

## Play together

Use the same data version on **both PCs**. On the host, select **Steam → Host → Invite only** and start hosting. Invite the other player from the in-game **F1** panel. The join code alone is insufficient in Invite only mode.

On the other PC, select **Steam → Join** in the co-op launcher, enter the host’s code and click **Connect**. For a new campaign, wait for both players to appear before the host selects **Begin**. Create both characters on Level 1. For an existing campaign, have the host select **Continue**, then use **Possess** for the correct available character.

Set super sampling to **High** as recommended by Hell Mode. Check both players’ equipment and save/rejoin behavior early in the run.

## Saves and troubleshooting

- **Backups.** Close Exanima and UEMM and copy the entire `Profile\ExanimaCoop` folder to a safe location. The host’s campaign lives under `HostSaves\Exanima` inside that folder.
- **First named save.** On a fresh character, open the Esc menu, resume, then reopen it before choosing Save. Confirm the game displays **Saved as**. UEMM can reject a named copy before the first regular save exists.
- **Rejoining or traveling.** Make a named checkpoint before changing levels. If a load shows an error, close the client completely before joining again. Preserve both sets of logs before another launch. Use default logging for long sessions. Detailed logs can fill up before the failure.
- **File mismatch.** Check the versions in the table. Use the original ZIPs and clean Steam game files. Renaming a ZIP is fine. Repacking it changes the file check.
- **Existing install.** Use the launcher inside it or select a different parent folder. Keep each copy and its profile together. Older Test-001 copies use their original launcher and `TestProfile` folder. Setup does not migrate saves.
- **Removal.** Back up your profile first. Remove the separate installation folder and any shortcut you created. The folder contains its co-op saves.

## Compatibility

Setup uses the original Steam executable. It applies Hell Mode, overlays Patch 3, retains two additional Steam actor templates and keeps the Steam executable unchanged. It omits Hell Mode’s executable changes to body and race limits, spawn placement and portal appearance. It leaves UEMM networking and save logic unchanged.

The Level 1 host test reproduced the old gambeson error. After the fix, a test chest showed both gambesons, a mail shirt and dice on three opens without an item error. The test used guaranteed drops near spawn. The installer keeps the original map and loot rolls.

In 0.2.2, a host loaded copies of Level 2 and Level 1 saves through the menu in one session and exited cleanly. A live client still needs to test repeated Possess, travel in both directions and sustained Level 2 play. The cause of the client crashes and physics stall is unresolved. The earlier first-load database warning also needs a fresh campaign check.

## Building from source

Run `build.cmd` on 64-bit Windows with the .NET Framework 4.8 compiler. It creates both EXEs in `dist`. Run `build.cmd test` for local checks and UI previews. [Build and release notes](docs/BUILD.md) cover installation and rollback tests.

This independent installer was created with assistance from ChatGPT. Credit belongs to Bare Mettle for Exanima, the Hell Mode creators and patch contributors for their mod, and Veliathon for UEMM. No affiliation or endorsement is implied. Both tools include the 0.3.2 launcher. Game data, third-party mods, profiles and saves are excluded.
