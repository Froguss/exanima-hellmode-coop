using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class Tests {
    static void Assert(bool ok, string label) {
        if (!ok) throw new Exception("Failed: " + label);
        Console.WriteLine("PASS " + label);
    }
    static void Reject(Action attempt, string label) {
        try { attempt(); }
        catch (IOException) { Assert(true, label); return; }
        catch (InvalidDataException) { Assert(true, label); return; }
        throw new Exception("Expected rejection: " + label);
    }
    // Minimal synthetic Level 1 records, independent of the player's game files.
    const int Db = 0x80e78, TableBytes = 0x42a * 16, Records = Db + 8 + TableBytes;
    static void Put(byte[] data, int at, int value) {
        BitConverter.GetBytes(value).CopyTo(data, at);
    }
    static byte[] LootFixture(bool corrected) {
        int[] ids = {0x33b, 0x360, 0x38b, 0x429};
        string[] labels = {"Gambeson Pad A", "Gambeson Layer A", "Dice 01", "Mail Shirt SS A"};
        string[] keys = corrected
            ? new [] {"GambesonBA", "GambesonAB", "Dice01", "MailShirtA_SS"}
            : new [] {"GambesonA", "GambesonA", "Dice", "ChnShirtSS_A"};
        byte[] data = new byte[Records + 636 * ids.Length];
        Put(data, Db - 8, 0xdbdb);
        Put(data, Db - 4, data.Length - Db);
        Put(data, Db, unchecked((int)0xdbac0d08));
        Put(data, Db + 4, TableBytes);
        for (int i = 0; i < ids.Length; ++i) {
            bool armor = i != 2;
            int index = Db + 8 + (ids[i] - 1) * 16;
            int row = Records + 636 * i;
            Put(data, index, ids[i]);
            Put(data, index + 4, armor ? 0x10101000 : 0x10100000);
            Put(data, index + 8, row - Records);
            Put(data, index + 12, armor ? 636 : 80);
            Encoding.ASCII.GetBytes(labels[i]).CopyTo(data, row + 8);
            Encoding.ASCII.GetBytes(keys[i]).CopyTo(data, row + 40);
            if (armor) Encoding.ASCII.GetBytes(keys[i]).CopyTo(data, row + 88);
            // Same text outside the model fields must survive.
            Encoding.ASCII.GetBytes("GambesonA").CopyTo(data, row + 60);
        }
        return data;
    }
    static void TestLoot() {
        const string level = "exanima01.rfc";
        byte[] data = LootFixture(false);
        Assert(LootModels.Repair(level, data) == 4 && data.SequenceEqual(LootFixture(true)),
               "only the seven expected Level 1 model fields change");
        Reject(delegate { LootModels.Repair(level, data); }, "reject a repeated repair");
        LootModels.Repair(level, data, true);
        Assert(data.SequenceEqual(LootFixture(true)), "updater preserves existing Level 1 fixes");
        Reject(delegate { LootModels.Repair(level, LootFixture(false), true); }, "block mismatched upgrade input");
        Assert(Installer.KeepSteamMenu("menuscene.rfc") && Installer.KeepSteamMenu("maintitle01.rfi") &&
               !Installer.KeepSteamMenu("exanima01.rfc"), "Steam menu only, campaign stays modded");
        Reject(delegate { LootModels.Repair(level, new byte[Db + 4]); }, "reject a truncated level");
        data = LootFixture(false);
        Put(data, Records + 28, 0x118);
        Reject(delegate { LootModels.Repair(level, data); }, "do not rewrite base-linked loot");
        data = LootFixture(false);
        Put(data, Db + 8 + (0x429 - 1) * 16 + 8, int.MaxValue);
        Reject(delegate { LootModels.Repair(level, data); }, "reject an out-of-range record");
        data = LootFixture(false);
        data[Records + 3 * 636 + 88] = 0;
        byte[] before = (byte[])data.Clone();
        Reject(delegate { LootModels.Repair(level, data); }, "reject unexpected equipped model");
        Assert(before.SequenceEqual(data), "failed validation leaves all records untouched");
    }

    static void Preview(Setup app, string name, int width) {
        FrameworkElement element = (FrameworkElement)app.View.Content;
        element.Width = width;
        element.Measure(new Size(width, double.PositiveInfinity));
        int height = (int)Math.Ceiling(element.DesiredSize.Height);
        element.Arrange(new Rect(0,0,width,height));
        element.UpdateLayout();
        var canvas = new DrawingVisual();
        using (var dc = canvas.RenderOpen()) {
            dc.DrawRectangle(app.View.Background, null, new Rect(0,0,width,height));
            dc.DrawRectangle(new VisualBrush(element), null, new Rect(0,0,width,height));
        }
        var bitmap = new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        bitmap.Render(canvas);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using (var stream = File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name + ".png"))) png.Save(stream);
    }

    [STAThread]
    static int Main(string[] args) {
        try {
            TestLoot();
            var app = new Application();
            var view = new Setup(false);
            string folder = Path.Combine(Path.GetTempPath(), "HM-test-" + Guid.NewGuid().ToString("N"));
            view.Files.Parent = folder;
            view.Refresh();
            Assert(!view.Control<Button>("Action").IsEnabled, "install requires game and archives");
            string game = Path.Combine(folder, "Steam copy");
            Directory.CreateDirectory(game);
            string exe = Path.Combine(game, "Exanima.exe");
            File.WriteAllBytes(exe, new byte[0]);
            string invalid = Path.Combine(folder, "wrong.zip");
            File.WriteAllText(invalid, "incorrect file");
            var files = new Selection();
            Assert(!files.AddFile(invalid, true), "reject unsupported archive");
            string[] z = new string[3];
            for (int i = 0; i < 3; ++i) {
                string dir = Path.Combine(folder, "Different folder " + i);
                Directory.CreateDirectory(dir);
                z[i] = Path.Combine(dir, "Renamed (" + i + ").zip");
                using (var file = File.Create(z[i])) file.SetLength(Installer.ZipSizes[i]);
            }
            files.Select(new [] {z[2], game, z[0], z[1]});
            Assert(files.Game == game && files.Zips[0] == z[0] && files.Zips[1] == z[1] && files.Zips[2] == z[2],
                   "match renamed ZIPs in mixed order and separate folders");
            var neighbor = new Selection();
            Assert(neighbor.Scan(Path.GetDirectoryName(z[0])) && neighbor.Zips[0] == z[0], "discover nearby archive");
            Reject(delegate { Installer.Validate(game, z, game); }, "block output inside Steam");
            string target = Installer.Destination(folder);
            Directory.CreateDirectory(target);
            Reject(delegate { Installer.Validate(game, z, folder); }, "preserve an existing build");
            Directory.Delete(target);
            foreach (string zip in z) {
                File.Delete(zip);
                Directory.Delete(Path.GetDirectoryName(zip));
            }
            File.Delete(invalid);
            File.Delete(exe);
            Directory.Delete(game);
            Directory.Delete(folder);
            Assert(typeof(Installer).Assembly.GetManifestResourceInfo(Installer.Launcher) != null, "embedded launcher");
            // A progress cancellation during hashing must leave the source and output untouched.
            // Full tests below also cancel after the installer creates a staging directory.
            // Use synthetic paths in the visual fixture. No account details are rendered.
            view.Files.Game = @"D:\SteamLibrary\steamapps\common\Exanima";
            view.Files.Parent = @"D:\Games";
            view.Refresh();
            Preview(view, "setup", 736);
            Preview(view, "compact", 624);
            view.Finish(@"D:\Games\Exanima Hell Mode Co-op", "The Hell Mode Co-op shortcut is on your desktop.");
            Preview(view, "ready", 736);
            if (args.Length == 2 && args[1] == "--verify") {
                var job = new Installer(delegate { }, CancellationToken.None);
                Console.WriteLine(job.VerifyInstalled(args[0]));
            } else if (args.Length == 3 && args[2] == "--upgrade-test") {
                string root = Path.GetFullPath(args[1]);
                if (!File.Exists(Path.Combine(root, ".disposable-upgrade-fixture")))
                    throw new IOException("Select a disposable test copy with a test marker.");
                string data = Installer.InstalledData(root), backup = Path.Combine(root, Installer.Backup);
                var job = new Installer(delegate { }, CancellationToken.None);
                Reject(delegate { job.UpdateResource(root, root, false); }, "reject missing Steam file");
                Assert(Installer.Fingerprint(data) == Installer.Previous, "bad input preserves current data");
                job.UpdateResource(root, args[0], false);
                Assert(Installer.Fingerprint(data) == Installer.Current && Installer.Fingerprint(backup) == Installer.Previous,
                       "upgrade yields exact current data and backup");
                Reject(delegate { job.UpdateResource(root, args[0], false); }, "prevent accidental double update");
                job.UpdateResource(root, null, true);
                Assert(Installer.Fingerprint(data) == Installer.Previous, "rollback exactly restores previous data");
                job.UpdateResource(root, args[0], false);
                Assert(Installer.Fingerprint(data) == Installer.Current && Installer.Fingerprint(backup) == Installer.Previous,
                       "upgrade after rollback leaves verified backup");
            } else if (args.Length == 6 && args[5] == "--failure-checks") {
                string root = Path.Combine(args[4], "Negative " + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(root);
                string bad = Path.Combine(root, "bad.zip");
                using (var stream = File.Create(bad)) stream.SetLength(Installer.ZipSizes[1]);
                var isolated = new Installer(delegate { }, CancellationToken.None);
                Reject(delegate {
                    isolated.Install(args[0], new [] {args[1], bad, args[3]}, root);
                }, "reject same-size ZIP with the wrong contents");
                File.Delete(bad);
                Assert(Directory.GetFileSystemEntries(root).Length == 0, "hash mismatch leaves no build");
                bool cancelled = false;
                using (var stop = new CancellationTokenSource()) {
                    var engine = new Installer(delegate(int percent, string text) {
                        if (text == "Building Resource.rpk") stop.Cancel();
                    }, stop.Token);
                    try { engine.Install(args[0], new [] {args[1],args[2],args[3]}, root); }
                    catch (OperationCanceledException) { cancelled = true; }
                }
                Assert(cancelled && Directory.GetFileSystemEntries(root).Length == 0, "cancel during packing and clear staging");
                Directory.Delete(root);
            } else if (args.Length == 5) {
                var full = new Setup(false);
                full.Files.Parent = args[4];
                full.SelectFiles(new [] {args[0], args[2], args[3], args[1]});
                Assert(full.Control<Button>("Action").IsEnabled, "ready for real inputs");
                int last = -1;
                var test = new Installer(delegate(int percent, string text) {
                    if (percent < last) throw new Exception("Progress reversed");
                    if (percent / 10 != last / 10 || last < 0) Console.WriteLine("{0}% {1}", percent, text);
                    last = percent;
                }, CancellationToken.None);
                string dest = test.Install(full.Files.Game, full.Files.Zips, full.Files.Parent);
                Assert(File.Exists(Path.Combine(dest, Installer.Launcher)), "complete installation");
            } else if (args.Length != 0) throw new Exception("Expected game, base ZIP, patch ZIP, UEMM ZIP and destination parent.");
            GC.KeepAlive(app);
            return 0;
        } catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
