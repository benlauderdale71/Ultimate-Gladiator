using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Gladiators: Bloodlines of War • Setup")]
[assembly: AssemblyProduct("Gladiators: Bloodlines of War")]
[assembly: AssemblyVersion("0.10.0.0")]
static class Setup {
    const string Name = "Gladiators: Bloodlines of War";
    const string Folder = "Gladiators - Bloodlines of War";
    const string Play = Folder + ".exe";
    const string SetupFile = "Install.exe";
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\GladiatorsBloodlinesOfWar";
    const string Marker = "GameFiles.list";
    static readonly string Source = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
    static readonly string Target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Folder);
    static readonly string Link = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Folder + ".lnk");
    static readonly string Exe = Path.Combine(Target, Play);
    static readonly string SetupExe = Path.Combine(Target, SetupFile);
    static readonly string Inventory = Path.Combine(Target, Marker);
    static readonly string[] Docs = { "README.txt", "Credits.txt", "Notices.txt", "Windows.txt", "LICENSE.txt" };
    static readonly string[] Ext = { ".webp", ".jpg", ".jpeg", ".png" };
    static bool Same(string a, string b) { return String.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
    static bool Ask(string text) {
        return MessageBox.Show(text, Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    }
    static void Info(string text) { MessageBox.Show(text, Name, MessageBoxButtons.OK, MessageBoxIcon.Information); }
    static bool Ordinary(string path) { return (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0; }
    static bool SafeItem(string item) {
        return item == Play || item == SetupFile || item == @"Game\index.html" || Array.IndexOf(Docs, item) >= 0 ||
            System.Text.RegularExpressions.Regex.IsMatch(item, @"^Game\\assets\\(?:[0-9]|1[0-9])[anr]\.(?:webp|png|jpe?g)\z");
    }
    static List<string> Files(string source) {
        var items = new List<string> { Play, SetupFile, @"Game\index.html" };
        foreach (string file in Docs) if (File.Exists(Path.Combine(source, file))) items.Add(file);
        for (int i = 0; i < 20; i++) foreach (char m in "anr") {
            string stem = @"Game\assets\" + i + m;
            int before = items.Count;
            foreach (string ext in Ext) if (File.Exists(Path.Combine(source, stem + ext))) items.Add(stem + ext);
            if (items.Count == before) throw new IOException("Missing texture " + stem + ". Extract the entire game ZIP and try again.");
        }
        foreach (string item in items) {
            var file = new FileInfo(Path.Combine(source, item));
            if (!SafeItem(item) || !file.Exists || file.Length == 0 || !Ordinary(file.FullName))
                throw new IOException("Missing or invalid file " + item + ". Extract the whole ZIP first.");
        }
        return items;
    }
    static bool Shortcut(bool add) {
        try {
            if (File.Exists(Link) == add || !Path.IsPathRooted(Link)) return false;
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            dynamic shortcut = shell.CreateShortcut(Link);
            if (add) {
                shortcut.TargetPath = Exe;
                shortcut.WorkingDirectory = Target;
                shortcut.Description = Name;
                shortcut.IconLocation = Exe + ",0";
                shortcut.Save();
            } else if (Same((string)shortcut.TargetPath, Exe)) File.Delete(Link);
            return true;
        } catch (Exception) { return false; }
    }
    static void Install() {
        var items = Files(Source);
        long total = 0;
        foreach (string item in items) total += new FileInfo(Path.Combine(Source, item)).Length;
        if (!Ask("Install for this Windows account and add a desktop shortcut?\n\n" + Target +
            "\n\nAbout " + (1 + total / (1024 * 1024)) + " MB. You can uninstall from Windows Settings. To play without installing, choose No and open " + Play + ".")) return;
        string staging = Target + "-" + Guid.NewGuid().ToString("N");
        bool moved = false;
        try {
            Directory.CreateDirectory(Path.Combine(staging, @"Game\assets"));
            using (var window = new Form()) {
                window.Text = "Installing " + Name;
                window.StartPosition = FormStartPosition.CenterScreen;
                window.FormBorderStyle = FormBorderStyle.FixedDialog;
                window.ControlBox = false;
                window.ClientSize = new System.Drawing.Size(420, 30);
                var progress = new ProgressBar { Dock = DockStyle.Fill, Maximum = items.Count };
                window.Controls.Add(progress);
                window.Show();
                foreach (string item in items) {
                    File.Copy(Path.Combine(Source, item), Path.Combine(staging, item));
                    File.SetAttributes(Path.Combine(staging, item), FileAttributes.Normal);
                    progress.Value++;
                    Application.DoEvents();
                }
            }
            File.WriteAllLines(Path.Combine(staging, Marker), items);
            Directory.Move(staging, Target);
            moved = true;
            using (var key = Registry.CurrentUser.CreateSubKey(Key)) {
                key.SetValue("DisplayName", Name);
                key.SetValue("DisplayIcon", Exe);
                key.SetValue("DisplayVersion", "0.10");
                key.SetValue("InstallLocation", Target);
                key.SetValue("UninstallString", "\"" + SetupExe + "\" /remove");
                key.SetValue("EstimatedSize", (int)(total / 1024), RegistryValueKind.DWord);
                key.SetValue("NoModify", 1);
                key.SetValue("NoRepair", 1);
            }
            bool shortcut = Shortcut(true);
            Info(shortcut ? "Installed. Open the new desktop shortcut to play." :
                "Installed. The desktop shortcut was unavailable or already exists. Open\n\n" + Exe);
        } finally {
            if (!moved && Directory.Exists(staging)) {
                foreach (string item in items) File.Delete(Path.Combine(staging, item));
                File.Delete(Path.Combine(staging, Marker));
                EmptyFolders(staging);
            }
        }
    }
    static void EmptyFolders(string root) {
        foreach (string dir in new [] { Path.Combine(root, @"Game\assets"), Path.Combine(root, "Game"), root })
            if (Directory.Exists(dir) && Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir);
    }
    static void Remove() {
        if (!File.Exists(Inventory) || !Ordinary(Target) || !Ordinary(Inventory))
            throw new IOException("Could not verify the installed game folder. No files were removed.");
        foreach (string sub in new [] {"Game", @"Game\assets"}) {
            string dir = Path.Combine(Target, sub);
            if (Directory.Exists(dir) && !Ordinary(dir)) throw new IOException("The game folder was redirected. No files were removed.");
        }
        var items = File.ReadAllLines(Inventory);
        foreach (string item in items) if (!SafeItem(item)) throw new IOException("The game file list has changed. No files were removed.");
        if (!Ask("Uninstall " + Name + " from this account?\n\nClose the game first. Only the installed game files and shortcut will be removed. Browser settings and the original download will stay on this PC.")) return;
        foreach (string item in items) {
            string file = Path.Combine(Target, item);
            if (File.Exists(file)) using (File.Open(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {}
        }
        foreach (string item in items) if (item != SetupFile) File.Delete(Path.Combine(Target, item));
        File.Delete(SetupExe);
        File.Delete(Inventory);
        EmptyFolders(Target);
        Shortcut(false);
        Registry.CurrentUser.DeleteSubKey(Key, false);
        Info("The installed game has been removed.");
    }
    [STAThread]
    static int Main(string[] args) {
        Application.EnableVisualStyles();
        try {
            if (Same(Source, Target)) {
                // Windows locks executing images. Run removal from a disposable copy.
                string helper = Path.Combine(Path.GetTempPath(), "GladiatorsBloodlinesOfWar-Remove-" + Guid.NewGuid().ToString("N") + ".exe");
                File.Copy(SetupExe, helper);
                var start = new ProcessStartInfo(helper, "/remove") { WorkingDirectory = Path.GetTempPath(), UseShellExecute = false };
                using (Process.Start(start)) {}
            } else if (File.Exists(Inventory) || (args.Length > 0 && args[0] == "/remove")) Remove();
            else if (Directory.Exists(Target)) Info("The installation folder is already in use. No files were changed.\n\n" + Target);
            else Install();
            return 0;
        } catch (Exception ex) {
            MessageBox.Show("Setup could not finish. Close the game and try again.\n\n" + ex.Message, Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return 1;
        }
    }
}
