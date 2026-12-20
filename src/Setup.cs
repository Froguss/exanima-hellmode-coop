using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;

internal sealed class Setup {
    internal readonly Window View;
    internal readonly Selection Files = new Selection();
    static readonly string[] Names = {"Game", "Base", "Patch", "Coop"};
    readonly TextBlock status;
    readonly Button action, secondary;
    readonly ProgressBar progress;
    CancellationTokenSource job;
    string installed;

    [STAThread]
    static void Main() {
        try {
            var app = new Application();
            var setup = new Setup(true);
            app.Run(setup.View);
        } catch (Exception ex) {
            MessageBox.Show(ex.GetBaseException().Message, "Hell Mode Co-op Setup", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    static object Markup(string name) {
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            return XamlReader.Load(stream);
    }

    internal T Control<T>(string name) where T : FrameworkElement {
        return (T)View.FindName(name);
    }

    internal Setup(bool discover) {
        View = (Window)Markup("Setup.xaml");
        View.MaxHeight = Math.Max(380, SystemParameters.WorkArea.Height - 24);
        View.MinHeight = Math.Min(490, View.MaxHeight);
        Control<ContentControl>("Logo").Content = Markup("Ember.xaml");
        status = Control<TextBlock>("Status");
        progress = Control<ProgressBar>("Progress");
        action = Control<Button>("Action");
        secondary = Control<Button>("Secondary");
        for (int i = 0; i < Names.Length; ++i) {
            int row = i;
            Control<Button>(Names[i] + "Button").Click += delegate { Browse(row); };
        }
        Control<Button>("Links").Click += delegate { Links(); };
        Control<Button>("ChooseTarget").Click += delegate {
            try {
                string folder = WindowsShell.PickParent(new WindowInteropHelper(View).Handle);
                if (!String.IsNullOrEmpty(folder)) { Files.Parent = folder; Refresh(); }
            } catch (Exception ex) { Error(ex); }
        };
        View.PreviewDragOver += delegate(object sender, DragEventArgs e) {
            bool ok = job == null && installed == null && e.Data.GetDataPresent(DataFormats.FileDrop);
            e.Effects = ok ? DragDropEffects.Copy : DragDropEffects.None;
            Control<Border>("DropHint").Visibility = ok ? Visibility.Visible : Visibility.Collapsed;
            e.Handled = true;
        };
        View.DragLeave += delegate { Control<Border>("DropHint").Visibility = Visibility.Collapsed; };
        View.PreviewDrop += delegate(object sender, DragEventArgs e) {
            Control<Border>("DropHint").Visibility = Visibility.Collapsed;
            if (job == null && installed == null && e.Data.GetDataPresent(DataFormats.FileDrop))
                SelectFiles((string[])e.Data.GetData(DataFormats.FileDrop));
            e.Handled = true;
        };
        action.Click += delegate {
            if (installed == null) { Start(); return; }
            try {
                Process.Start(new ProcessStartInfo(Path.Combine(installed, Installer.Launcher)) {
                    WorkingDirectory = installed, UseShellExecute = true
                });
                View.Close();
            }
            catch (Exception ex) { Error(ex); }
        };
        secondary.Click += delegate {
            if (job != null) { Cancel(); return; }
            if (installed == null) { View.Close(); return; }
            try { Process.Start(new ProcessStartInfo(installed) { UseShellExecute = true }); }
            catch (Exception ex) { Error(ex); }
        };
        View.Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e) {
            if (job != null) { e.Cancel = true; Cancel(); }
        };
        if (discover) {
            Files.Game = Selection.LocateSteamGame();
            Files.Scan(AppDomain.CurrentDomain.BaseDirectory);
        }
        Refresh();
    }

    void Links() {
        var menu = new ContextMenu { PlacementTarget = Control<Button>("Links"), Placement = PlacementMode.Bottom };
        Action<string,string> add = delegate(string title, string url) {
            var item = new MenuItem { Header = title, ToolTip = url };
            item.Click += delegate {
                try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
                catch (Exception ex) { Error(ex); }
            };
            menu.Items.Add(item);
        };
        add("Council of Conservers  ·  Join Discord", "https://discord.com/invite/KWrCfZbskt");
        add("Hell Mode 1.1.0.3  ·  Discord", "https://discord.com/channels/578412217838469123/1084063433651130418/1298172627877367848");
        add("Compatibility Patch 3  ·  Discord", "https://discord.com/channels/578412217838469123/922146941968715816/1555084132927930459");
        add("UEMM 0.7.1  ·  GitHub", "https://github.com/Veliathon/UnofficialExanimaMPMod/releases/tag/v0.7.1");
        menu.IsOpen = true;
    }

    void Browse(int row) {
        try {
            bool game = row == 0;
            var dialog = new OpenFileDialog {
                Title = game ? "Choose Exanima.exe in the Steam installation" : "Choose " + Installer.Labels[row - 1] + " or select all three ZIPs",
                Filter = game ? "Exanima application|Exanima.exe" : "Mod archives (*.zip)|*.zip",
                Multiselect = !game,
                CheckFileExists = true, RestoreDirectory = true
            };
            string current = game ? Files.Game : Files.Zips[row - 1];
            if (!String.IsNullOrEmpty(current)) dialog.InitialDirectory = game ? current : Path.GetDirectoryName(current);
            if (dialog.ShowDialog(View) == true) SelectFiles(dialog.FileNames);
        } catch (Exception ex) { Error(ex); }
    }

    internal void SelectFiles(string[] paths) {
        try {
            bool found = Files.Select(paths);
            Refresh();
            if (!found) status.Text = "Unrecognized file. Choose the original, unextracted ZIPs or Exanima.exe.";
        } catch (Exception ex) { Error(ex); }
    }

    internal void Refresh() {
        int count = 0;
        for (int i = 0; i < Names.Length; ++i) {
            string path = i == 0 ? Files.Game : Files.Zips[i - 1];
            if (String.IsNullOrEmpty(path)) continue;
            ++count;
            var field = Control<TextBlock>(Names[i] + "Path");
            var tick = Control<TextBlock>(Names[i] + "Tick");
            tick.Text = "✓  ";
            field.Text = i == 0 ? path : Path.GetFileName(path);
            field.Foreground = Brushes.WhiteSmoke;
            field.ToolTip = path;
        }
        var output = Control<TextBlock>("TargetPath");
        string dest = Installer.Destination(Files.Parent);
        output.Text = dest;
        output.ToolTip = dest;
        action.IsEnabled = false;
        if (Directory.Exists(dest) || File.Exists(dest)) {
            status.Text = "This location already has a build. Choose another folder.";
            return;
        }
        if (count < 4) {
            status.Text = count + " of 4 selected. Choose the remaining files.";
            return;
        }
        try {
            Installer.Validate(Files.Game, Files.Zips, Files.Parent);
            status.Text = "Ready to install. Setup will verify every input first.";
            action.IsEnabled = true;
        } catch (Exception ex) { status.Text = ex.Message; }
    }

    void Error(Exception ex) {
        MessageBox.Show(View, ex.Message, "Hell Mode Co-op Setup", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    void Cancel() {
        if (job.IsCancellationRequested) return;
        job.Cancel();
        secondary.IsEnabled = false;
        status.Text = "Cancelling and clearing temporary files…";
    }

    async void Start() {
        if (job != null || !action.IsEnabled) return;
        var form = Control<StackPanel>("Form");
        var shortcut = Control<CheckBox>("Shortcut").IsChecked == true;
        action.IsEnabled = false;
        form.IsEnabled = false;
        form.Opacity = 0.65;
        progress.Value = 0;
        progress.Visibility = Visibility.Visible;
        string message = null;
        job = new CancellationTokenSource();
        var current = job;
        try {
            var engine = new Installer(delegate(int percent, string text) {
                View.Dispatcher.BeginInvoke(new Action(delegate {
                    if (job != current || current.IsCancellationRequested) return;
                    status.Text = text + "   ·   " + percent + "%";
                    progress.Value = percent;
                }));
            }, job.Token);
            installed = await Task.Run(() => engine.Install(Files.Game, Files.Zips, Files.Parent));
        } catch (OperationCanceledException) {
            message = "Setup cancelled. No copy was installed.";
        } catch (Exception ex) {
            message = "Installation stopped. Check the files and try again.";
            Error(ex);
        } finally {
            job = null;
            current.Dispose();
            form.IsEnabled = true;
            form.Opacity = 1;
            secondary.IsEnabled = true;
            progress.Visibility = Visibility.Collapsed;
        }
        if (installed == null) {
            Refresh();
            status.Text = message;
            return;
        }
        string note = "Use Start-Hellmode-Coop.exe each time you play.";
        if (shortcut) {
            try {
                WindowsShell.CreateShortcut(installed);
                note = "The Hell Mode Co-op shortcut is on your desktop.";
            } catch (Exception ex) {
                note = "The copy is ready, but setup could not add the desktop shortcut. " + ex.GetBaseException().Message;
            }
        }
        Finish(installed, note);
    }

    internal void Finish(string destination, string note) {
        installed = destination;
        Control<StackPanel>("Form").Visibility = Visibility.Collapsed;
        Control<StackPanel>("Finish").Visibility = Visibility.Visible;
        Control<TextBlock>("InstalledPath").Text = destination;
        Control<TextBlock>("GameDestination").Text = Path.Combine(destination, "Game");
        Control<TextBlock>("ShortcutNote").Text = note;
        secondary.Content = "Open folder";
        action.IsDefault = false;
        action.Content = "Open UEMM";
        action.IsEnabled = true;
        status.Text = "All 18 required game files verified.";
    }
}
