using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

internal static class WindowsShell {
    // Use the native folder chooser so drives, path entry and recent folders work normally.
    [ComImport, Guid("42F85136-DB7E-439C-85F1-E4075D135FC8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileDialog {
        [PreserveSig] int Show(IntPtr owner);
        void SetFileTypes();
        void SetFileTypeIndex();
        void GetFileTypeIndex();
        void Advise();
        void Unadvise();
        void SetOptions(uint options);
        void GetOptions(out uint options);
        void SetDefaultFolder();
        void SetFolder();
        void GetFolder();
        void GetCurrentSelection();
        void SetFileName();
        void GetFileName();
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
        void SetFileNameLabel();
        void GetResult(out IShellItem result);
    }

    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem {
        void BindToHandler();
        void GetParent();
        void GetDisplayName(uint type, [MarshalAs(UnmanagedType.LPWStr)] out string path);
    }

    internal static string PickParent(IntPtr owner) {
        var dialog = (IFileDialog)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")));
        IShellItem item = null;
        try {
            uint options;
            dialog.GetOptions(out options);
            dialog.SetOptions(options | 0x20u | 0x40u | 0x800u);
            dialog.SetTitle("Choose where to create the " + Installer.Folder + " folder");
            dialog.SetOkButtonLabel("Use this folder");
            int result = dialog.Show(owner);
            if (result == unchecked((int)0x800704C7)) return null;
            Marshal.ThrowExceptionForHR(result);
            dialog.GetResult(out item);
            string path;
            item.GetDisplayName(0x80058000, out path);
            return path;
        } finally {
            if (item != null) Marshal.ReleaseComObject(item);
            Marshal.ReleaseComObject(dialog);
        }
    }

    internal static void CreateShortcut(string installed) {
        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (String.IsNullOrWhiteSpace(desktop) || !Directory.Exists(desktop))
            throw new IOException("Desktop folder unavailable.");
        string path = Path.Combine(desktop, "Hell Mode Co-op.lnk");
        if (File.Exists(path) || Directory.Exists(path)) throw new IOException("An existing desktop shortcut was left in place.");
        string temp = Path.Combine(desktop, "Hell Mode Co-op-" + Guid.NewGuid().ToString("N") + ".lnk");
        object shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
        object link = null;
        try {
            link = shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] {temp});
            link.GetType().InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] {Path.Combine(installed, Installer.Launcher)});
            link.GetType().InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] {installed});
            link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
            File.Move(temp, path);
        } finally {
            if (link != null) Marshal.ReleaseComObject(link);
            Marshal.ReleaseComObject(shell);
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}
