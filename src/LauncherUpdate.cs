using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

internal sealed partial class Installer {
    internal static bool NeedsDataUpdate(string hash) {
        if (hash == Current) return false;
        if (hash == Previous) return true;
        throw new InvalidDataException("Unsupported game data. Use Setup in a new folder for an older or modified installation.");
    }

    internal string UpdateCoop(string root, Func<string> selectSteam) {
        RequireClosed();
        root = Absolute(root);
        string path = InstalledData(root);
        foreach (string file in new [] {
            Path.Combine(root, "UEMM", "Exanima Co-op.exe"),
            Path.Combine(root, @"UEMM\gui\exanima_coop_gui\app.py"),
            Path.Combine(root, "Game", "HellmodeTex.rpk")
        }) if (!File.Exists(file)) throw new IOException("This co-op installation is incomplete. Missing file\n" + file);

        Status("Checking your co-op installation...");
        if (Fingerprint(Path.Combine(root, "Game", "Exanima.exe")) != Sources["Exanima.exe"])
            throw new InvalidDataException("Choose a Hell Mode Co-op installation using Exanima 0.9.5.2g.");
        bool upgrade = NeedsDataUpdate(Fingerprint(path));
        if (!upgrade) return InstallLauncher(root, null, null);
        // Only the 0.2.1 data upgrade needs the two original Steam menu files.
        string steam = selectSteam();
        if (String.IsNullOrEmpty(steam)) throw new OperationCanceledException();
        return InstallLauncher(root, delegate { UpdateResource(root, steam, false); },
            delegate { UpdateResource(root, null, true); });
    }

    static string LauncherDigest() {
        using (var input = Assembly.GetExecutingAssembly().GetManifestResourceStream(Launcher))
        using (var hash = SHA256.Create()) {
            if (input == null) throw new InvalidDataException("Download a fresh copy of the updater.");
            return BitConverter.ToString(hash.ComputeHash(input)).Replace("-", "");
        }
    }

    static void ValidateLauncher(string file, bool embedded) {
        if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Choose the original co-op launcher. Linked files cannot be updated.");
        var identity = AssemblyName.GetAssemblyName(file);
        var target = Assembly.GetExecutingAssembly().GetName().Version;
        if (!String.Equals(identity.Name, Path.GetFileNameWithoutExtension(Launcher), StringComparison.OrdinalIgnoreCase)
            || (embedded && identity.Version != target))
            throw new InvalidDataException("This file is not the expected Hell Mode Co-op launcher.");
        if (identity.Version > target)
            throw new InvalidDataException("Your launcher is newer than this update.");
    }

    // The same extraction code is used by Setup. Stage beside the installed file
    // so the final replacement and backup can be performed in one filesystem call.
    internal string InstallLauncher(string root, Action updateData, Action restoreData) {
        string live = Path.Combine(root, Launcher);
        ValidateLauncher(live, false);
        string original = Fingerprint(live);
        string expected = LauncherDigest();
        if (original == expected) {
            if (updateData == null) return "Already up to date. Start the game with your usual shortcut.";
            updateData();
            return "Updated to 0.3.2. Start the game with your usual shortcut.";
        }

        string stage = Path.Combine(root, ".hm-" + Guid.NewGuid().ToString("N"));
        string file = Path.Combine(stage, Launcher);
        Directory.CreateDirectory(stage);
        try {
            Status("Preparing the 0.3.2 launcher...");
            ExtractLauncher(stage);
            ValidateLauncher(file, true);
            if (Fingerprint(file) != expected) throw new IOException("Launcher verification failed.");
            if (updateData != null) updateData();
            try {
                RequireClosed();
                Status("Backing up your launcher and installing 0.3.2...");
                ValidateLauncher(live, false);
                if (Fingerprint(live) != original) throw new IOException("The launcher changed. Please try again.");
                string backup = live + ".bak";
                for (int i = 1; File.Exists(backup) || Directory.Exists(backup); i++)
                    backup = live + "." + i + ".bak";
                File.Replace(file, live, backup);
            } catch (Exception failure) {
                if (restoreData != null) {
                    try { restoreData(); }
                    catch (Exception rollback) {
                        throw new IOException(failure.Message + "\nThe launcher update stopped after updating the game data. Close the game and run Update again.\n" + rollback.Message, failure);
                    }
                }
                throw;
            }
            return "Updated to 0.3.2. Start the game with your usual shortcut.";
        } finally {
            if (File.Exists(file)) File.Delete(file);
            Directory.Delete(stage, false);
        }
    }
}
