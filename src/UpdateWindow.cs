using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class UpdateWindow : Form {
    readonly TextBox installed = new TextBox();
    readonly Label status = new Label();
    readonly Button browse = new Button(), apply = new Button();
    readonly ProgressBar progress = new ProgressBar();
    bool busy, complete;

    [STAThread] static void Main() {
        using (var guard = new Mutex(false, @"Local\HellModeCoopUpdate")) {
            try {
                if (!guard.WaitOne(0)) {
                    MessageBox.Show("The Hell Mode Co-op updater is already open.");
                    return;
                }
            } catch (AbandonedMutexException) { }
            try {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new UpdateWindow());
            } catch (Exception ex) {
                MessageBox.Show(ex.GetBaseException().Message, "Hell Mode Co-op Update",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            } finally { guard.ReleaseMutex(); }
        }
    }

    UpdateWindow() {
        Text = "Hell Mode Co-op   |   Update 0.3.2 Alpha";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(660, 302);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(23,24,29);
        ForeColor = Color.FromArgb(246,243,239);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var title = new Label {Text = "Hell Mode Co-op", Font = new Font("Segoe UI", 17, FontStyle.Bold),
            ForeColor = Color.FromArgb(255,177,125), AutoSize = true, Left = 21, Top = 14};
        var hint = new Label {Text = "Close Exanima, UEMM and Party Frames. This update backs up your launcher and leaves your saves and settings in place.",
            Left = 25, Top = 57, Width = 610, Height = 45};
        var label = new Label { Text = "Co-op folder", Left = 25, Top = 110, AutoSize = true };
        installed.SetBounds(25, 140, 500, 28);
        installed.ReadOnly = true;
        installed.AccessibleName = label.Text;
        installed.BackColor = Color.FromArgb(48,49,57);
        installed.ForeColor = ForeColor;
        Style(browse, "Browse...", 535, 134, 100);
        browse.Click += delegate { ChooseRoot(); };
        status.SetBounds(25, 184, 610, 28);
        progress.SetBounds(25, 213, 610, 5);
        Style(apply, "Update to 0.3.2", 452, 239, 183);
        apply.BackColor = Color.FromArgb(255,171,115);
        apply.ForeColor = Color.Black;
        apply.Click += delegate { RunUpdate(); };
        AcceptButton = apply;
        FormClosing += delegate(object sender, FormClosingEventArgs e) { e.Cancel = busy; };
        Controls.AddRange(new Control[] {title,hint,label,installed,browse,status,progress,apply});
        foreach (string root in new [] { AppDomain.CurrentDomain.BaseDirectory,
            Path.Combine(new Selection().Parent, Installer.Folder) }) {
            if (File.Exists(Path.Combine(root, Installer.Launcher)) &&
                File.Exists(Path.Combine(root, "Game", "Resource.rpk"))) {
                installed.Text = root.TrimEnd(new char[] { '\\' });
                break;
            }
        }
        Ready();
    }

    static void Style(Button b, string text, int x, int y, int w) {
        b.Text = text;
        b.SetBounds(x,y,w,39);
        b.FlatStyle = FlatStyle.Flat;
        b.BackColor = Color.FromArgb(48,49,57);
        b.ForeColor = Color.White;
        b.FlatAppearance.BorderSize = 0;
    }

    void Ready() {
        apply.Enabled = installed.Text.Length > 0;
        status.Text = apply.Enabled ? "Ready to update." : "Browse to Start-Hellmode-Coop.exe in your co-op folder.";
    }

    string Choose(string title, string file, string initial) {
        using (var dialog = new OpenFileDialog {Title = title, Filter = file + "|" + file,
            CheckFileExists = true, RestoreDirectory = true, InitialDirectory = initial ?? ""}) {
            return dialog.ShowDialog(this) == DialogResult.OK ? Path.GetDirectoryName(dialog.FileName) : null;
        }
    }

    void ChooseRoot() {
        var root = Choose("Select your co-op launcher", Installer.Launcher, installed.Text);
        if (root == null) return;
        installed.Text = root;
        Ready();
    }

    string ChooseSteam() {
        return (string)Invoke((Func<string>)delegate {
            return Choose("0.2.1 detected. Select Exanima.exe in your original Steam folder",
                "Exanima.exe", Selection.LocateSteamGame());
        });
    }

    async void RunUpdate() {
        if (busy) return;
        if (complete) { Close(); return; }
        string root = installed.Text;
        busy = true;
        apply.Enabled = browse.Enabled = false;
        progress.Style = ProgressBarStyle.Marquee;
        status.Text = "Checking your co-op installation...";
        try {
            var job = new Installer(delegate(int pct, string msg) {
                BeginInvoke((Action)delegate { status.Text = msg; });
            }, CancellationToken.None);
            status.Text = await Task.Run(() => job.UpdateCoop(root, ChooseSteam));
            complete = true;
            apply.Text = "Close";
        } catch (OperationCanceledException) {
            status.Text = "Update cancelled. Your files are unchanged.";
        } catch (Exception ex) {
            status.Text = "Update stopped.";
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        } finally {
            progress.Style = ProgressBarStyle.Continuous;
            progress.Value = complete ? 100 : 0;
            busy = false;
            apply.Enabled = true;
            browse.Enabled = !complete;
        }
    }
}
