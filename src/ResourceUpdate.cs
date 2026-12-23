using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;

internal sealed partial class Installer {
    internal const string Previous = "456FBBB405960A8DB6EA1EC960E00D46FF7050972764CE9BCE84AAC1979F083F";
    internal const string Backup = "Resource.rpk.0.2.1.bak";
    const string Resource = "Resource.rpk";
    internal static string Current { get { return Targets[Resource]; } }

    // Patch 3 Menu Zombie2 wears local item 0x8000013f in a 48-item menu.
    // Steam's scene has no actor records. Its title also leaves room for UEMM.
    internal static bool KeepSteamMenu(string key) {
        return key == "menuscene.rfc" || key == "maintitle01.rfi";
    }

    void RepairLevels(Index index, bool from021) {
        foreach (string level in LootModels.Files) {
            Entry entry = index[level];
            var data = new byte[checked((int)entry.Size)];
            using (var memory = new MemoryStream(data)) entry.CopyTo(memory, this);
            LootModels.Repair(level, data, from021);
            index[level] = new Entry { Input = new MemoryStream(data, false), Size = data.Length };
        }
    }

    static void RequireClosed() {
        foreach (string name in new [] {"Exanima", "Exanima Co-op", "Start-Hellmode-Coop"}) {
            var open = Process.GetProcessesByName(name);
            foreach (var p in open) p.Dispose();
            if (open.Length > 0) throw new IOException("Close Exanima, UEMM and Party Frames in the system tray, then try again.");
        }
    }

    internal static string InstalledData(string root) {
        root = Absolute(root);
        var game = Path.Combine(root, "Game");
        string path = Path.Combine(game, Resource);
        foreach (string file in new [] {Path.Combine(root, Launcher), Path.Combine(game, "Exanima.exe"),
            Path.Combine(game, "HellmodeObjlib.rpk"), Path.Combine(game, "Exanima.rfp"), path}) {
            if (!File.Exists(file)) throw new IOException("Select the co-op installation containing " + Launcher + ".");
        }
        foreach (string item in new [] {root,game,path})
            if ((File.GetAttributes(item) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Choose the actual installation folder. Linked files cannot be updated.");
        return path;
    }

    internal static string Fingerprint(string file) {
        using (var input = File.OpenRead(file))
        using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(input)).Replace("-", "");
    }

    // This independent check is read-only, so players can compare both PCs before a retest.
    internal string VerifyInstalled(string root) {
        string path = InstalledData(root), game = Path.GetDirectoryName(path);
        done = 0;
        total = 8900000000L;
        Status("Checking the installed data version");
        string hash = Fingerprint(path);
        if (hash != Previous && hash != Current)
            throw new InvalidDataException("Resource.rpk differs from the supported 0.2.1 and 0.2.2 builds.");
        string version = hash == Previous ? "0.2.1" : "0.2.2";
        Advance(new FileInfo(path).Length);
        foreach (var item in Sources)
            if (!Targets.ContainsKey(item.Key)) CheckOutput(game, item);
        foreach (var item in Targets)
            if (item.Key != Resource) CheckOutput(game, item);
        string proxy = Path.Combine(game, "winmm.dll");
        string coop = Path.Combine(game, @"mods\exanima-coop\exanima_coop.dll");
        if (!File.Exists(proxy) && !File.Exists(coop))
            return "Verified Hell Mode " + version + ". Install UEMM in the co-op launcher.";
        Status("Checking UEMM 0.7.1");
        Check(proxy, "8D56C9F56369DCFA71BFAA48F1EB089E2E3EF2F6B7A38D2B583C527331D6E5ED", "The UEMM loader differs from 0.7.1.");
        Check(coop, "BC8DE6C160600855101647DD42720A05A5C827C63769BFAF8381763CE77B2540", "The UEMM mod differs from 0.7.1.");
        return "Verified Hell Mode Co-op " + version + " and UEMM 0.7.1. All 20 files match.";
    }

    // Both paths reproduce exact, pinned archives. No reads or writes under Profile.
    internal void UpdateResource(string root, string steam, bool undo) {
        RequireClosed();
        string path = InstalledData(root), backup = Path.Combine(root, Backup);
        string stage = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        string expected = undo ? Current : Previous;
        if (Directory.Exists(backup) || (File.Exists(backup) &&
            ((File.GetAttributes(backup) & FileAttributes.ReparsePoint) != 0 || Fingerprint(backup) != Previous)))
            throw new IOException("The backup path already contains a different file. It was left alone.");
        if (undo && !File.Exists(backup)) throw new IOException("The original 0.2.1 backup is missing.");
        done = 0;
        total = 2500000000L;
        bool created = false;
        try {
            using (var installed = File.OpenRead(path)) {
                Status("Checking the installed game");
                Check(path, expected, "The installed version changed or is unsupported.");
                if (undo) {
                    Status("Restoring the backed-up data");
                    using (var saved = File.OpenRead(backup))
                    using (var output = new FileStream(stage, FileMode.CreateNew, FileAccess.Write)) {
                        created = true;
                        CopyRange(saved, output, saved.Length);
                        output.Flush(true);
                    }
                } else {
                    string source = Path.Combine(Absolute(steam), Resource);
                    using (var original = File.OpenRead(source)) {
                        Status("Checking Steam game data");
                        Check(source, Sources[Resource], "Select a clean Exanima 0.9.5.2g Steam installation.");
                        var stock = new Index(original);
                        var index = new Index(installed);
                        foreach (var pair in stock)
                            if (KeepSteamMenu(pair.Key)) index[pair.Key] = pair.Value;
                        Status("Preparing menu and loot fixes");
                        RepairLevels(index, true);
                        using (var output = new FileStream(stage, FileMode.CreateNew, FileAccess.Write)) {
                            created = true;
                            index.Write(output, this);
                            output.Flush(true);
                        }
                    }
                }
                Status("Verifying the new data");
                Check(stage, undo ? Previous : Current, "Verification failed. Existing files were left alone.");
            }
            RequireClosed();
            // Use the same volume and let Windows make the backup during the atomic swap.
            File.Replace(stage, path, undo || File.Exists(backup) ? null : backup);
            created = false;
        } finally {
            if (created && File.Exists(stage)) File.Delete(stage);
        }
    }
}
