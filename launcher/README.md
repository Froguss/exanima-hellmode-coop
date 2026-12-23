# Hell Mode Co-op launcher 0.3.2 alpha

For an existing Windows x64 Hell Mode Co-op 0.2.2 installation with UEMM 0.7.1 and Steam Exanima 0.9.5.2g.

## Install

1. Exit Exanima, UEMM and Party Frames. Keep a backup of your previous launcher and profile.
2. Extract this ZIP. Replace only `Start-Hellmode-Coop.exe` in the folder containing `Game`, `Profile` and `UEMM`. The source folder is optional.
3. Open `Start-Hellmode-Coop.exe` and choose **Extras**. Both settings save automatically and apply the next time you start a game.
4. Return to **Steam** or **Manual** to host or join. Launching UEMM directly skips both custom options.

## Extra night vision gear

This option starts **off**. The host turns it on and sets **Max players** before starting the game. Set the limit to your intended party size, including yourself. Friends can join after the level loads.

| Max players | Extra copies per eligible item | Total including the original |
| --- | --- | --- |
| 1 | 0 | 1 |
| 2 | 1 | 2 |
| 3 | 2 | 3 |
| 4 | 3 | 4 |

The five supported night vision items include helmets and an arming cap. Look in the original container or in a strongbox beside the original item or its wearer's starting spot. The original loose helmet and equipped helmet stay in place. The randomized sewer reward keeps its original roll and holds the set together in a strongbox.

**Only newly generated areas use the new setting.** A previously visited level keeps its saved contents. Rejoining, changing the limit or turning the option off will not refill a chest or remove saved items. Start a new campaign with the option on to see the Level 1 extras. You can keep an existing campaign for later, unvisited areas.

The host launcher prepares a local `NightVision\Game` folder before starting UEMM. The original game files stay in place. Allow about 1 GB free on NTFS for preparation. On drives without hard links, allow about 10 GB for copies. Other large game archives may share disk data with the originals, so avoid manually editing files in this folder. The same co-op profile is used either way. If preparation fails, hosting stops. Check free space, close any running game and verify the supported installation before trying again.

## Party frames

This independent setting starts **on**. Each player can choose it separately when hosting or joining. Use windowed mode and enter combat stance (Tab by default) to see up to three teammates on the same level. The host may see saved party bodies before their owners join.

- Gold shows current stamina. Dark gold can recover. Red marks injury that limits recovery.
- Blue shows available focus. Purple is reserved focus.
- For a portrait, double-click a teammate outside combat when the game allows it. Leave their inventory open for a second with the cursor away from their head. Reopen it to refresh. A steel helm appears when no portrait is available.

Party frames runs as a separate overlay from this same executable. Its tray icon can hide or close the display. It reads the local simulation and roster data. Portraits stay in memory for the session. Remote values, especially focus, can differ from the other player's screen. Exclusive fullscreen and some recording modes may hide the overlay.

## Testing and rollback

The alpha was checked on an invite-only host using temporary containers near spawn. Reloading with fewer slots preserved the saved gear. The distributed launcher omits those test containers. Client pickup and traversal to every original spot still need multiplayer playtesting.

To roll back, exit the game and launcher and restore the previous launcher. Existing saves retain any gear generated during play.

## Build from source

On Windows with .NET Framework 4.8, run `build.cmd test` in `source`. For the loot and native launcher widget tests, run `build.cmd test "C:\path to your co-op installation"` with the installation root. The tests use a temporary archive and settings directory. The output is `dist\Start-Hellmode-Coop.exe`.
