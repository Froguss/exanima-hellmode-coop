// Local, windowed entry point for the UEMM launcher. No changes to global settings.
using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

internal static class StartHellmode {
    [STAThread]
    static void Main() {
        try {
            string root = AppDomain.CurrentDomain.BaseDirectory;
            string game = Path.Combine(root, "Game");
            string profile = Path.Combine(root, "Profile");
            string exe = Path.Combine(root, "UEMM", "Exanima Co-op.exe");
            foreach (string file in new [] {exe, Path.Combine(game,"Exanima.exe"),
                Path.Combine(game,"HellmodeObjlib.rpk"), Path.Combine(game,"HellmodeTex.rpk"),
                Path.Combine(game,"Resource.rpk"), Path.Combine(game,"Exanima.rfp")}) {
                if (!File.Exists(file)) throw new FileNotFoundException("Missing installation file: " + file);
            }
            if (Directory.Exists(Path.Combine(game,"Userdata")))
                throw new InvalidOperationException("UEMM cannot isolate saves while Game\\Userdata exists.");
            if (Process.GetProcessesByName("Exanima").Length != 0 || Process.GetProcessesByName("Exanima Co-op").Length != 0)
                throw new InvalidOperationException("Close other copies of Exanima and UEMM first.");
            Directory.CreateDirectory(profile);
            var start = new ProcessStartInfo(exe, "-m exanima_coop_gui --game-dir \"" + game + "\"");
            start.UseShellExecute = false;
            start.WorkingDirectory = Path.GetDirectoryName(exe);
            start.EnvironmentVariables["APPDATA"] = profile;
            using (var proc = Process.Start(start)) {
                if (proc == null) throw new InvalidOperationException("Could not start UEMM.");
            }
        } catch (Exception ex) {
            MessageBox.Show(ex.Message, "Hell Mode Co-op", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
