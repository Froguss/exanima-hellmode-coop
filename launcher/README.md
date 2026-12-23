# Hell Mode Co-op launcher 0.3.2 alpha

For an existing Windows x64 Hell Mode Co-op 0.2.2 installation with UEMM 0.7.1 and Steam Exanima 0.9.5.2g.

## Install

1. Exit Exanima, UEMM and Party Frames. Keep a backup of your previous launcher and profile.
2. Extract this ZIP. Replace only `Start-Hellmode-Coop.exe` in the folder containing `Game`, `Profile` and `UEMM`. The source folder is optional. For manual recovery, you can also copy `Client-Frames.cmd` next to the launcher.
3. Open `Start-Hellmode-Coop.exe` and choose **Extras**. Settings save automatically and apply the next time you start a game.
4. Return to **Steam** or **Manual** to host or join. Launching UEMM directly skips the custom options.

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

**Party frames** starts on and shows up to three teammates on the same level. Use windowed mode and enter combat stance (Tab by default).

**Always visible** starts off. To keep frames on outside combat, enable both **Party frames** and **Always visible** in **Extras**. Each player’s settings save locally for the next game. To change visibility for just the current session, right-click the Party Frames tray icon and toggle **Always visible**.

The host may see saved party bodies before their owners join.

- Gold shows current stamina. Dark gold can recover. Red marks injury that limits recovery.
- Blue shows available focus. Purple is reserved focus.
- For a portrait, double-click a teammate outside combat when the game allows it. Leave their inventory open for a second with the cursor away from their head. The portrait refreshes while visible and keeps the last image once closed. It cannot render independently after the inventory closes. A steel helm appears when no portrait is available.

Party frames runs as a separate overlay from this same executable. Its tray icon can hide or close the display. It reads the local simulation and roster data. Portraits stay in memory for the session. Remote values, especially focus, can differ from the other player's screen. Exclusive fullscreen and some recording modes may hide the overlay.

## If the client has no frames

1. Check **Extras → Party frames** on the joining PC. Start from the updated launcher and use windowed mode. After joining, create or possess a character and meet the host on the same level.
2. Look for the Party Frames icon in the Windows tray, including its hidden icons. Check **Show party frames** and **Always visible** to test the display outside combat. If the icon is missing, run `Client-Frames.cmd` next to the new launcher while the client game is open. This starts only the overlay, in combat-only mode.
3. Check the time and message in `PartyFrames-status.txt` beside the launcher. The file records the last foreground status without character names or images. If you need help, share that status and your game display mode. Keep full game logs private.

The overlay waits up to two minutes for the game window. An unavailable focus value leaves health and stamina visible. If health data is still loading, the frame shows **Waiting for vitals**.

## Testing and rollback

The x64 launcher was compiled with Mono. Automated checks covered overlay rendering, simulated game state, UEMM 0.7.1 join routes with mocked game and network calls, and settings persistence. The revised launcher still needs a live Windows host and client test for joining, portraits, travel and rejoining. The original 0.3.2 night vision and profile code is unchanged.

To roll back, exit the game, Party Frames and launcher, then restore the previous launcher. Existing saves retain any gear generated during play.

## Build from source

On Windows with .NET Framework 4.8, run `build.cmd test` in the folder containing `Start.cs`. For the loot and native launcher widget tests, run `build.cmd test "C:\path to your co-op installation"` with the installation root. The tests use a temporary archive and settings directory. The output is `dist\Start-Hellmode-Coop.exe`.

For the client tests, use Python 3 with Tk support. Run `python tests/ClientTests.py` and `python tests/JoinRoutes.py "C:\path to your co-op installation\UEMM\gui"`. JoinRoutes uses the original UEMM 0.7.1 Python files with simulated game and network calls.
