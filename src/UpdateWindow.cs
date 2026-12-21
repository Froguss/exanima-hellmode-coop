using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class UpdateWindow : Form {
    readonly TextBox installed = new TextBox(), steam = new TextBox();
    readonly Label status = new Label();
    readonly Button apply = new Button(), undo = new Button(), verify = new Button();
    readonly ProgressBar progress = new ProgressBar();
    readonly Panel paths = new Panel();
    bool busy;

    [STAThread] static void Main() {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new UpdateWindow());
    }

    UpdateWindow() {
        Text = "Hell Mode Co-op   |   Update 0.2.1 to 0.2.2-alpha";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(660, 376);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(28,26,25);
        ForeColor = Color.FromArgb(240,233,219);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var title = new Label {Text = "Hell Mode Co-op", Font = new Font("Segoe UI", 17, FontStyle.Bold),
            ForeColor = Color.FromArgb(238,186,118), AutoSize = true, Left = 21, Top = 14};
        var hint = new Label {Text = "Close Exanima and UEMM on this PC. The update backs up Resource.rpk and leaves your saves and Steam files alone.", Left = 25, Top = 59, Width = 610, Height = 46};
        paths.SetBounds(25, 111, 610, 143);
        string local = Path.Combine(new Selection().Parent, Installer.Folder);
        string beside = AppDomain.CurrentDomain.BaseDirectory;
        installed.Text = File.Exists(Path.Combine(beside, Installer.Launcher)) ? beside.TrimEnd('\\') :
            File.Exists(Path.Combine(local, Installer.Launcher)) ? local : "";
        steam.Text = Selection.LocateSteamGame() ?? "";
        Row("Co-op folder", installed, Installer.Launcher, 0);
        Row("Steam game folder", steam, "Exanima.exe", 70);
        status.SetBounds(25, 253, 610, 26);
        status.Text = "For a custom install, browse to your co-op launcher.";
        progress.SetBounds(25, 283, 610, 6);
        Style(undo, "Restore 0.2.1", 25, 308, 160);
        Style(verify, "Verify files", 200, 308, 150);
        Style(apply, "Update to 0.2.2", 452, 308, 183);
        apply.BackColor = Color.FromArgb(238,186,118);
        apply.ForeColor = Color.Black;
        apply.Click += delegate { RunUpdate(false); };
        undo.Click += delegate { RunUpdate(true); };
        verify.Click += delegate { RunUpdate(false, true); };
        FormClosing += delegate(object sender, FormClosingEventArgs e) { e.Cancel = busy; };
        Controls.AddRange(new Control[] { title,hint,paths,status,progress,undo,verify,apply });
    }

    static void Style(Button b, string text, int x, int y, int w) {
        b.Text = text;
        b.SetBounds(x,y,w,39);
        b.FlatStyle = FlatStyle.Flat;
        b.BackColor = Color.FromArgb(57,51,48);
        b.ForeColor = Color.White;
        b.FlatAppearance.BorderSize = 0;
    }

    void Row(string label, TextBox box, string file, int top) {
        box.SetBounds(0,top+27,500,28);
        box.ReadOnly = true;
        box.AccessibleName = label;
        box.BackColor = Color.FromArgb(48,44,42);
        box.ForeColor = ForeColor;
        var browse = new Button();
        Style(browse, "Browse...", 510, top+22, 100);
        browse.Click += delegate {
            using (var dialog = new OpenFileDialog {Title = "Select " + file, Filter = file + "|" + file,
                CheckFileExists = true, RestoreDirectory = true, InitialDirectory = box.Text}) {
                if (dialog.ShowDialog(this) == DialogResult.OK) box.Text = Path.GetDirectoryName(dialog.FileName);
            }
        };
        paths.Controls.AddRange(new Control[] {new Label {Text = label, AutoSize = true, Left = 0, Top = top},box,browse});
    }

    void RunUpdate(bool restore, bool checkOnly = false) {
        string root = installed.Text, source = steam.Text;
        if (busy) return;
        if (root.Length == 0 || (!restore && !checkOnly && source.Length == 0)) {
            status.Text = "Choose the required folders first.";
            return;
        }
        if (!checkOnly && MessageBox.Show(this, (restore ? "Restore the original 0.2.1 data in this folder?" :
            "Back up and update the 0.2.1 game data in this folder?") + "\n\n" + root, Text,
            MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
        busy = true;
        apply.Enabled = undo.Enabled = verify.Enabled = paths.Enabled = false;
        progress.Value = 0;
        status.Text = "Checking the selected installation";
        Task.Factory.StartNew(delegate {
            try {
                var job = new Installer(delegate(int pct, string msg) {
                    BeginInvoke((Action)delegate { status.Text = msg; progress.Value = pct; });
                }, CancellationToken.None);
                if (checkOnly) {
                    Finish(job.VerifyInstalled(root), null);
                    return;
                }
                string hash = Installer.Fingerprint(Installer.InstalledData(root));
                if (hash == (restore ? Installer.Previous : Installer.Current)) {
                    Finish(restore ? "Already on 0.2.1." : "Already on 0.2.2.", null);
                    return;
                }
                if (hash != (restore ? Installer.Current : Installer.Previous))
                    throw new IOException("This updater only supports original 0.2.1 and 0.2.2 data.");
                job.UpdateResource(root, source, restore);
                Finish(restore ? "Restored 0.2.1. Use your usual launcher." : "Updated to 0.2.2. Select Verify files to check this PC.", null);
            } catch (Exception ex) { Finish(checkOnly ? "Verification stopped." : "Update stopped.", ex.Message); }
        });
    }

    void Finish(string message, string error) {
        BeginInvoke((Action)delegate {
            busy = false;
            apply.Enabled = undo.Enabled = verify.Enabled = paths.Enabled = true;
            status.Text = message;
            progress.Value = error == null ? 100 : 0;
            if (error != null) MessageBox.Show(this, error, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        });
    }
}
