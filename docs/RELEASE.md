# Hell Mode Co-op Setup v0.2.2-alpha

Install Hell Mode 1.1.0.3 + Patch 3 alongside UEMM 0.7.1 on a separate Steam copy of Exanima 0.9.5.2g.

## Existing 0.2.1 players

Back up `Profile\ExanimaCoop` first. On both PCs, close the game and UEMM, extract the update ZIP and run **Hellmode-Coop-Update.exe**. Check the co-op and Steam folders, then click **Update to 0.2.2**. Use your usual shortcut and campaign. You can keep the three mod ZIPs in storage.

The updater backs up the old resource file in the co-op folder. Keep that backup for **Restore 0.2.1**. Restoring data leaves save progress as it is. Items already generated in an old save may keep their original models.

## Changes

- The Steam menu scene removes a broken outfit reference and the title no longer overlaps UEMM. The campaign still uses Hell Mode.
- Fixed 15 more loot entries for greaves, cups, a broom and two hammers. The hammers use Hammer05 as a visual substitute for the missing Hammer03.
- Includes the 17 previous gambeson, mail and dice fixes. Drop rates, stats and level layouts stay the same.

## New installations

- Open **Hellmode-Coop-Setup.exe**. If you downloaded the setup ZIP, extract it first.
- Browse for the three original ZIPs, drag them into the window or choose them together. They can be renamed and stored on different drives.
- Choose an install location, keep or skip the desktop shortcut and click **Install**.
- Start Steam and select **Open UEMM**. Check that the path ends in `Exanima Hell Mode Co-op\Game` before clicking **Install** in UEMM.

You can move or remove the three ZIPs after setup. Existing installations and saves stay separate.

**Requirements** — Windows x64, .NET Framework 4.8, 12 GB free, Steam build 25803178 and the three original ZIPs linked in the README. The installer is unsigned.

## Test status

The upgrade and fresh installation produced identical resource files. Rollback restored the previous file exactly. A host loaded both Level 2 and Level 1 saves in one session. The client crashes on rejoining and changing levels, a Level 2 physics stall and the earlier first-load warning still need live testing. Hell Mode's executable-only changes are excluded.
