using System;
using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Microsoft.Win32;

// Prefill paths only. Every archive and game file is verified by the installer.
internal sealed class Selection {
    internal string Game;
    internal readonly string[] Zips = new string[3];
    internal string Parent = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Games");

    internal static string LocateSteamGame() {
        var roots = new List<string>();
        try {
            var path = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
            if (!String.IsNullOrEmpty(path)) roots.Add(path.Replace('/', '\\'));
        } catch (System.Security.SecurityException) { }
          catch (UnauthorizedAccessException) { }
          catch (IOException) { }
        roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"));
        var libraries = new List<string>(roots);
        foreach (string root in roots) {
            string file = Path.Combine(root, @"steamapps\libraryfolders.vdf");
            try {
                if (!File.Exists(file)) continue;
                foreach (string line in File.ReadLines(file)) {
                    var match = Regex.Match(line, "^\\s*\"path\"\\s+\"([^\"]+)\"");
                    if (match.Success) libraries.Add(match.Groups[1].Value.Replace(@"\\", @"\"));
                }
            } catch (IOException) { }
              catch (UnauthorizedAccessException) { }
        }
        foreach (var root in libraries) {
            if (root.StartsWith(@"\\", StringComparison.Ordinal)) continue;
            string candidate = Path.Combine(root, @"steamapps\common\Exanima");
            if (File.Exists(Path.Combine(candidate, "Exanima.exe"))) return candidate;
        }
        return null;
    }

    internal bool AddFile(string path, bool replace) {
        if (!File.Exists(path)) return false;
        if (Path.GetFileName(path).Equals("Exanima.exe", StringComparison.OrdinalIgnoreCase)) {
            if (replace || String.IsNullOrEmpty(Game)) Game = Path.GetDirectoryName(path);
            return true;
        }
        if (!Path.GetExtension(path).Equals(".zip", StringComparison.OrdinalIgnoreCase)) return false;
        int n = Array.IndexOf(Installer.ZipSizes, new FileInfo(path).Length);
        if (n < 0) return false;
        if (replace || String.IsNullOrEmpty(Zips[n])) Zips[n] = path;
        return true;
    }

    internal bool Scan(string folder) {
        bool found = false;
        if (!Directory.Exists(folder)) return false;
        try {
            // Limit folder discovery to the selected directory and ZIP metadata.
            int count = 0;
            foreach (string file in Directory.EnumerateFiles(folder, "*.zip")) {
                if (++count > 500) break;
                found |= AddFile(file, false);
                if (CompleteArchives) break;
            }
        } catch (IOException) { }
          catch (UnauthorizedAccessException) { }
        return found;
    }

    internal bool CompleteArchives { get { return !Array.Exists(Zips, String.IsNullOrEmpty); } }

    internal bool Select(string[] paths) {
        bool found = false;
        foreach (var path in paths) {
            if (Directory.Exists(path)) {
                found |= AddFile(Path.Combine(path, "Exanima.exe"), true);
                found |= Scan(path);
            } else found |= AddFile(path, true);
        }
        if (found && !CompleteArchives) {
            foreach (var path in paths)
                if (File.Exists(path) && Path.GetExtension(path).Equals(".zip", StringComparison.OrdinalIgnoreCase))
                    Scan(Path.GetDirectoryName(path));
        }
        return found;
    }
}
