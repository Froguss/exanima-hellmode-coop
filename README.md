# Hell Mode Co-op Setup

A Windows installer for playing **Exanima Hell Mode with UEMM 0.7.1**. It creates a separate game folder, launcher and save profile. Your Steam files stay in place.

## Launcher 0.3.2 alpha

[Download the launcher update](https://github.com/Froguss/exanima-hellmode-coop/releases/tag/v0.3.2-alpha) · [Extras, controls and rollback](launcher/README.md)

**Already playing on 0.2.2?** Keep your campaign. Close Exanima, UEMM and Party Frames. Back up `Profile\ExanimaCoop` and your old launcher somewhere safe. Replace only `Start-Hellmode-Coop.exe` beside `Game`, `Profile` and `UEMM`, then use your usual shortcut. If you're starting fresh or using an older version, install or update to 0.2.2 below first.

Open **Extras** in the launcher before starting the game.

- **Party frames** start on. In windowed mode, enter combat stance to see your teammates' portraits, stamina, injuries and focus. Each player can turn the display off independently.
- **Extra night vision gear** starts off. The host sets **Max players** to the party size including the host. When enabled, each supported drop gets one extra copy per additional slot at its usual location, even if friends join later. **Only newly generated areas get the extra gear.** Visited areas keep their saved loot.

A host loaded, saved and reopened a copy of a 0.2.2 campaign with the gear option switched on and then off. The item database matched the 0.2.2 comparison run. Remote pickup, rejoining and level changes still need multiplayer testing.

## Base game setup and update

**Alpha 0.2.2** · Windows x64 · 12 GB free space · .NET Framework 4.8

[Download v0.2.2-alpha](https://github.com/Froguss/exanima-hellmode-coop/releases/tag/v0.2.2-alpha)

- **Already on 0.2.1?** Choose **Update** on both PCs. You can continue your campaign.
- **New player or using 0.2.0?** Choose **Setup**. If you have an older installation, select a different parent folder and keep the original folder with its saves. Setup does not migrate campaigns.

![The setup window with Steam detected, individual ZIP selectors and a choice of destination](docs/setup.png)

## Update an existing 0.2.1 game

Both players can keep their campaign. Each PC needs its existing 0.2.1 installation and a clean Steam copy of Exanima 0.9.5.2g. The updater works without the three mod ZIPs.

1. Close Exanima and the UEMM launcher. Copy the entire `Profile\ExanimaCoop` folder somewhere safe before testing.
2. Extract the update ZIP and open **Hellmode-Coop-Update.exe**. Confirm the two folders. For a custom location, browse to `Start-Hellmode-Coop.exe` in the co-op folder and `Exanima.exe` in the original Steam folder.
3. Click **Update to 0.2.2**. Wait for the success message. Select **Verify files** on both PCs. Check for the same 0.2.2 and UEMM 0.7.1 result, then start the game with your usual shortcut.

The updater replaces only `Game\Resource.rpk`. Keep `Resource.rpk.0.2.1.bak` in the co-op folder. To undo the data change, close the game and UEMM and select **Restore 0.2.1** on each PC. This does not undo gameplay or restore saves. The existing launcher still has its original file version. **Verify files** reads the installed data version and checks 18 game files and two UEMM files without changing them.

## What changed in the base installation

**0.2.2** uses the Steam menu scene and title. The Exanima logo is expected. Hell Mode still supplies the campaign. The old menu had an actor wearing a missing item and its title overlapped the multiplayer text. This version also fixes 15 more loot entries, including Level 2 greaves, goblets, tankards and a broom. Two old hammer entries use the available Hammer05 model in place of Hammer03.

**0.2.1** introduced the container fixes included here.

Some Level 1 chests showed **Unable to resolve item** when opened. Setup now corrects outdated model names for padded and layered gambesons, mail shirts and dice in 17 loot entries across Levels 1, 2, 3, 4 and 7. Item stats, drop rates and chest locations stay the same.

Existing saves can retain items generated before these fixes. Neither tool rewrites saved items.

## What you need for a fresh install

Extract the setup ZIP and open **Hellmode-Coop-Setup.exe**. Each player also needs their own Steam game and these three original mod archives.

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

This is a data-only integration. It applies Hell Mode, overlays Patch 3, retains two additional Steam actor templates and keeps the Steam executable unchanged. It omits Hell Mode’s executable changes to body and race limits, spawn placement and portal appearance. It leaves UEMM networking and save logic unchanged.

The Level 1 host test reproduced the old gambeson error. After the fix, a test chest showed both gambesons, a mail shirt and dice on three opens without an item error. The test used guaranteed drops near spawn. The installer keeps the original map and loot rolls.

In 0.2.2, a host loaded copies of Level 2 and Level 1 saves through the menu in one session and exited cleanly. A live client still needs to test repeated Possess, travel in both directions and sustained Level 2 play. The cause of the client crashes and physics stall is unresolved. The earlier first-load database warning also needs a fresh campaign check.

## Building from source

Run `build.cmd` on 64-bit Windows with the .NET Framework 4.8 compiler. It creates both EXEs in `dist`. Run `build.cmd test` for local checks and UI previews. [Build and release notes](docs/BUILD.md) cover installation and rollback tests.

This independent installer was created with assistance from ChatGPT. Credit belongs to Bare Mettle for Exanima, the Hell Mode creators and patch contributors for their mod, and Veliathon for UEMM. No affiliation or endorsement is implied. The installer contains only the setup tool and its launcher. Game data, third-party mods, profiles and saves are excluded.
