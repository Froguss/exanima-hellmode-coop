using System;
using System.IO;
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
            if (args.Length == 6 && args[5] == "--failure-checks") {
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
