#if LEGACY_LAUNCHER
[assembly: System.Reflection.AssemblyVersion("0.2.2.0")]
#else
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;

internal static class LauncherUpdateTests {
    static void Assert(bool ok, string name) {
        if (!ok) throw new Exception(name);
        Console.WriteLine("PASS " + name);
    }

    static void VerifyPackage(string path, byte[] expected) {
        var package = Assembly.LoadFile(Path.GetFullPath(path));
        Assert(package.GetName().Version == new Version("0.3.2.0"), path + " version");
        using (var resource = package.GetManifestResourceStream(Installer.Launcher))
        using (var data = new MemoryStream()) {
            resource.CopyTo(data);
            Assert(expected.SequenceEqual(data.ToArray()), path + " embeds the correct launcher");
        }
        if (path.EndsWith("Setup.exe")) {
            using (var reader = new StreamReader(package.GetManifestResourceStream("Setup.xaml")))
                Assert(reader.ReadToEnd().Contains("v0.3.2"), "Setup displays 0.3.2");
        }
    }

    static void Main(string[] args) {
        string expected = Path.Combine("obj", Installer.Launcher);
        var payload = File.ReadAllBytes(expected);
        VerifyPackage(Path.Combine("dist","Hellmode-Coop-Setup.exe"), payload);
        VerifyPackage(Path.Combine("dist","Hellmode-Coop-Update.exe"), payload);
        Assert(!Installer.NeedsDataUpdate(Installer.Current), "current game data skips Steam");
        Assert(Installer.NeedsDataUpdate(Installer.Previous), "0.2.1 uses the existing data upgrade");
        try { Installer.NeedsDataUpdate("unsupported"); throw new Exception("unexpected data accepted"); }
        catch (InvalidDataException) { Console.WriteLine("PASS unsupported data blocked"); }
        var job = new Installer(delegate {}, CancellationToken.None);
        var root = Path.Combine(Path.GetTempPath(), "Co-op test " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var live = Path.Combine(root, Installer.Launcher);
            var game = Directory.CreateDirectory(Path.Combine(root,"Game")).FullName;
            var profile = Directory.CreateDirectory(Path.Combine(root,"Profile","ExanimaCoop")).FullName;
            var save = Path.Combine(profile,"campaign.sav");
            var settings = Path.Combine(profile,"settings.json");
            var resource = Path.Combine(game,"Resource.rpk");
            File.WriteAllText(save, "original campaign");
            File.WriteAllText(settings, "original settings");
            File.WriteAllText(resource, "original data");
            var old = File.ReadAllBytes(Path.Combine("obj","legacy",Installer.Launcher));
            File.WriteAllBytes(live, old);
            job.InstallLauncher(root, null, null);
            Assert(File.ReadAllBytes(live).SequenceEqual(payload), "0.2.2 upgrades directly");
            Assert(File.ReadAllBytes(live+".bak").SequenceEqual(old), "original launcher backed up");
            Assert(job.InstallLauncher(root, null, null).StartsWith("Already") &&
                Directory.GetFiles(root, "*.bak").Length == 1, "no extra backup on repeat");
            byte[] previous = args.Length == 0 ? old : File.ReadAllBytes(args[0]);
            File.WriteAllBytes(live, previous);
            job.InstallLauncher(root, null, null);
            Assert(File.ReadAllBytes(live+".bak").SequenceEqual(old) &&
                File.ReadAllBytes(live+".1.bak").SequenceEqual(previous) &&
                File.ReadAllBytes(live).SequenceEqual(payload), "earlier backups preserved");
            File.WriteAllBytes(live, old);
            bool reverted = false;
            try {
                job.InstallLauncher(root, delegate { File.AppendAllText(live, "interrupted"); },
                    delegate { reverted = true; });
                throw new Exception("unexpected concurrent replacement");
            } catch (IOException) { Assert(reverted, "rollback requested when launcher changes during upgrade"); }
            File.WriteAllBytes(live, old);
            try {
                job.InstallLauncher(root, delegate { throw new IOException("data preflight"); }, null);
                throw new Exception("data upgrade failure ignored");
            } catch (IOException) { Assert(File.ReadAllBytes(live).SequenceEqual(old), "data failure leaves launcher intact"); }
            File.Copy(Assembly.GetExecutingAssembly().Location, live, true);
            try {
                job.InstallLauncher(root, null, null);
                throw new Exception("foreign launcher accepted");
            } catch (InvalidDataException) { Console.WriteLine("PASS unrelated launcher blocked"); }
            Assert(Directory.GetDirectories(root, ".hm-*").Length == 0, "temporary files removed");
            Assert(File.ReadAllText(save) == "original campaign" &&
                File.ReadAllText(settings) == "original settings" &&
                File.ReadAllText(resource) == "original data", "save, settings and current data unchanged");
        } finally { Directory.Delete(root, true); }
    }
}
#endif
