# Building and releasing

## Build

Use a writable folder on 64-bit Windows with .NET Framework 4.8. The build uses the in-box C# compiler and WPF libraries. All icon artwork is generated locally from `src/Ember.xaml`. No package restore or external downloads are needed.

```bat
build.cmd test
```

The outputs are `dist\Hellmode-Coop-Setup.exe` for new installations and `dist\Hellmode-Coop-Update.exe` for players on 0.2.1, 0.2.2 or a previous 0.3.2 build. The embedded launcher sets APPDATA only for the UEMM process and passes the generated game folder with --game-dir. The launcher contains no game data.

Both tools embed the same executable built by `launcher\build.cmd`. The test command checks both embedded launchers and exercises backup, rollback and repeat updates in a throwaway folder. It also compiles the same installer sources into a local test runner. It checks file selection, duplicate destination handling, invalid archives and embedded resources. It renders the setup, compact and completion views into `obj` using example paths. To refresh the README preview, copy `obj\setup.png` to `docs\setup.png`.

## Integration tests

The local tests use synthetic Level 1 records to check both model fields on the armor and the single model field on the dice. They check that an unexpected model, base link, incomplete database or invalid offset stops the repair. The full installation test verifies the resulting Resource.rpk against the expected hash for all five levels.

Use your own matching game and archive paths. The last argument is a writable parent folder. The full test builds and verifies a new game copy, checks the launcher and leaves the result in that folder. It never starts Steam or the game and creates no desktop shortcut.

```bat
obj\Tests.exe "D:\SteamLibrary\steamapps\common\Exanima" "D:\Mods\base.zip" "E:\Patches\patch.zip" "D:\Coop\uem.zip" "D:\TestBuilds"
```

Append `--failure-checks` to test a same-size corrupted ZIP and a cancellation during packing. The test checks that no unfinished installation is left behind.

## Upgrade and rollback

Use `obj\Tests.exe "D:\TestBuilds\Copy021" --verify` to check a co-op installation without writing to it. This checks the data version and the two installed UEMM files. A fresh installation with neither UEMM file reports that the launcher still needs to install the mod.

Use a disposable copy of a 0.2.1 installation. Omit the profile and put a blank file named `.disposable-upgrade-fixture` beside the copied launcher. Close Exanima and UEMM before running this test.

```bat
obj\Tests.exe "D:\SteamLibrary\steamapps\common\Exanima" "D:\TestBuilds\Copy021" --upgrade-test
```

The test upgrades the copy, rejects a repeated upgrade, rolls back and upgrades again. It verifies the installed data and backup against their expected SHA-256 values. The updated file should match the fresh installation byte for byte.

## Client reload and travel

With separate Steam accounts on two PCs, back up the campaign and record the version on each side. Test joining from a clean launch, then repeat Possess after returning to the menu several times in one running client. Compare that result with restarting the client between attempts. Test Level 1 to Level 2 and back with both players present. Check character identity, equipment and movement on both sides after every load. Keep a named checkpoint before each crossing. If a load fails, preserve both sides’ logs before relaunching. Share them privately.

## Level 1 co-op check

Use a fresh campaign with matching builds on both PCs. Check chests near the locked door to the left of spawn. Loot varies, so record which items actually appeared. Have the host and client take turns opening, closing and reopening each chest. Check both logs for `Unable to resolve item`. The hexadecimal number identifies an item in one campaign and can change across runs. Verify each gambeson can be taken, equipped and seen by both players after a rejoin.

## Release

1. Commit the repository contents, including the README and preview. Leave local build products, game files, mod ZIPs, logs and save profiles out of Git.
2. Run the tests above. Check the final installation against the pinned hashes in `src\Installer.cs`.
3. For an approved prerelease, attach the two EXEs directly to `v0.3.2-alpha`. Keep local ZIPs and build folders out of the assets. Copy the release description from [RELEASE.md](RELEASE.md).
4. Hash the exact file you upload with `Get-FileHash -Algorithm SHA256`. Local compiler timestamps can change the hash on rebuild.

Both executables are unsigned. Each player obtains their own licensed game and mod archives.
