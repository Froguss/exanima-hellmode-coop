# Building and releasing

## Build

Use a writable folder on 64-bit Windows with .NET Framework 4.8. The build uses the in-box C# compiler and WPF libraries. All icon artwork is generated locally from `src/Ember.xaml`. No package restore or external downloads are needed.

```bat
build.cmd test
```

The player-facing file is `dist\Hellmode-Coop-Setup.exe`. The embedded launcher sets APPDATA only for the UEMM process and passes the generated game folder with --game-dir. The launcher contains no game data.

The test command compiles the same installer sources into a local test runner. It checks file selection, duplicate destination handling, invalid archives and embedded resources. It renders the setup, compact and completion views into `obj` using example paths. To refresh the README preview, copy `obj\setup.png` to `docs\setup.png`.

## Integration tests

Use your own matching game and archive paths. The last argument is a writable parent folder. The full test builds and verifies a new game copy, checks the launcher and leaves the result in that folder. It never starts Steam or the game and creates no desktop shortcut.

```bat
obj\Tests.exe "D:\SteamLibrary\steamapps\common\Exanima" "D:\Mods\base.zip" "E:\Patches\patch.zip" "D:\Coop\uem.zip" "D:\TestBuilds"
```

Append `--failure-checks` to test a same-size corrupted ZIP and a cancellation during packing. The test checks that no unfinished installation is left behind.

## Release

1. Commit the repository contents, including the README and preview. Leave local build products, game files, mod ZIPs, logs and save profiles out of Git.
2. Run the tests above. Check the final installation against the pinned hashes in `src\Installer.cs`.
3. Create a GitHub prerelease tagged `v0.2.0-alpha`. The player download can be the EXE directly or a ZIP containing that one EXE. Copy the release description from [RELEASE.md](RELEASE.md).
4. Hash the exact file you upload with `Get-FileHash -Algorithm SHA256`. Local compiler timestamps can change the hash on rebuild.

The standalone executable is unsigned. Distribute the original installer only. Each player obtains their own licensed game and mod archives.
