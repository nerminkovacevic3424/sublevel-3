// SUBLEVEL 3 GPT setup. One program with two jobs:
//  - with the game packed onto its end it installs it (for this user only, no administrator needed);
//  - without it (the copy left in the game folder as Uninstall.exe) it removes exactly the files it installed.
// Saves and settings are kept by Unity elsewhere and are never touched.
// Quiet use, for testing: Setup.exe /S /D=C:\folder /LINKS=C:\folder2   and   Uninstall.exe /S
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("SUBLEVEL 3 GPT Setup")]
[assembly: AssemblyProduct("SUBLEVEL 3 GPT")]
[assembly: AssemblyVersion("3.0.0.0")]
[assembly: AssemblyFileVersion("3.0.0.0")]

static class Program
{
    public const string Name = "SUBLEVEL 3 GPT", Exe = "SUBLEVEL3.exe", FolderName = "Sublevel 3 GPT", ListName = "installed-files.txt";
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Sublevel3GPTGame";
    static readonly byte[] Mark = Encoding.ASCII.GetBytes("SUBLVL3PACK");

    [STAThread]
    static int Main(string[] args)
    {
        bool quiet = false; string dir = null, links = null;
        foreach (string a in args)
        {
            if (a.Equals("/S", StringComparison.OrdinalIgnoreCase)) quiet = true;
            else if (a.StartsWith("/D=")) dir = a.Substring(3);
            else if (a.StartsWith("/LINKS=")) links = a.Substring(7);
        }
        long start, length;
        bool setup = FindPack(out start, out length);
        if (Array.IndexOf(args, "/verify") >= 0)
        {
            if (!setup) return 2;
            try
            {
                bool hasGame = false;
                using (ZipArchive zip = Open())
                foreach (ZipArchiveEntry item in zip.Entries)
                {
                    if (item.FullName == Exe) hasGame = true;
                    using (Stream stream = item.Open()) stream.CopyTo(Stream.Null);
                }
                return hasGame ? 0 : 3;
            }
            catch { return 4; }
        }
        if (quiet)
        {
            try
            {
                if (setup) Install(dir, true, links, null); else Uninstall();
                return 0;
            }
            catch (Exception e) { File.WriteAllText(Path.Combine(Path.GetTempPath(), "sublevel3-setup-error.txt"), e.ToString()); return 1; }
        }
        Application.EnableVisualStyles();
        if (setup) { Application.Run(new SetupForm()); return 0; }
        if (MessageBox.Show("Remove " + Name + " from this computer?\n\nYour saved games are kept.", Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return 0;
        try { Uninstall(); MessageBox.Show(Name + " has been removed.", Name); }
        catch (Exception e) { MessageBox.Show(Explain(e), Name, MessageBoxButtons.OK, MessageBoxIcon.Error); return 1; }
        return 0;
    }

    public static string DefaultFolder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", FolderName); } }

    public static string Explain(Exception e)
    {
        if (e is IOException || e is UnauthorizedAccessException) return "A file could not be written or removed. Close the game if it is running, check the free space, or choose another folder.\n\n" + e.Message;
        return e.Message;
    }

    /// <summary>The pack is: program, zip, length of the zip (8 bytes), mark.</summary>
    static bool FindPack(out long start, out long length)
    {
        start = length = 0;
        using (FileStream f = File.OpenRead(Application.ExecutablePath))
        {
            int tail = 8 + Mark.Length;
            if (f.Length < tail) return false;
            f.Position = f.Length - tail;
            var b = new byte[tail];
            for (int n = 0; n < tail; ) n += f.Read(b, n, tail - n);
            for (int i = 0; i < Mark.Length; i++) if (b[8 + i] != Mark[i]) return false;
            length = BitConverter.ToInt64(b, 0);
            start = f.Length - tail - length;
            return start > 0;
        }
    }

    /// <summary>Bytes the game needs once unpacked.</summary>
    public static long NeededBytes()
    {
        long sum = 0;
        using (ZipArchive zip = Open()) foreach (ZipArchiveEntry e in zip.Entries) sum += e.Length;
        return sum;
    }

    static ZipArchive Open()
    {
        long start, length;
        FindPack(out start, out length);
        return new ZipArchive(new Part(File.OpenRead(Application.ExecutablePath), start, length), ZipArchiveMode.Read);
    }

    public static void Install(string dir, bool desktop, string links, Action<int> progress)
    {
        if (string.IsNullOrEmpty(dir)) dir = DefaultFolder;
        dir = Path.GetFullPath(dir);
        string root = dir.TrimEnd('\\') + "\\", list = Path.Combine(dir, ListName);
        Directory.CreateDirectory(dir);
        var files = new List<string>();
        if (File.Exists(list)) files.AddRange(File.ReadAllLines(list)); // installing over an older version
        using (ZipArchive zip = Open())
        {
            long total = 0, done = 0;
            foreach (ZipArchiveEntry e in zip.Entries) total += e.Length;
            long free = new DriveInfo(Path.GetPathRoot(dir)).AvailableFreeSpace;
            if (!File.Exists(Path.Combine(dir, Exe)) && free < total + (100L << 20))
                throw new IOException("The game needs " + (total >> 20) + " MB, but only " + (free >> 20) + " MB is free.");
            var buffer = new byte[1 << 20];
            foreach (ZipArchiveEntry e in zip.Entries)
            {
                if (e.FullName.EndsWith("/")) continue;
                string path = Path.GetFullPath(Path.Combine(dir, e.FullName));
                if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Bad file name in the pack: " + e.FullName);
                string name = path.Substring(root.Length);
                if (!files.Contains(name)) { files.Add(name); File.AppendAllText(list, name + "\r\n"); }
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (Stream from = e.Open())
                using (FileStream to = File.Create(path))
                    for (int n; (n = from.Read(buffer, 0, buffer.Length)) > 0; )
                    {
                        to.Write(buffer, 0, n);
                        done += n;
                        if (progress != null) progress((int)(done * 100 / Math.Max(1, total)));
                    }
            }
            files.Clear();
        }

        // The uninstaller is this program without the pack.
        long start, length;
        FindPack(out start, out length);
        string remover = Path.Combine(dir, "Uninstall.exe");
        using (FileStream from = File.OpenRead(Application.ExecutablePath))
        using (FileStream to = File.Create(remover))
        {
            var b = new byte[(int)start];
            for (int n = 0; n < b.Length; ) n += from.Read(b, n, b.Length - n);
            to.Write(b, 0, b.Length);
        }

        string exe = Path.Combine(dir, Exe);
        var made = new List<string>();
        made.Add(Path.Combine(links ?? Environment.GetFolderPath(Environment.SpecialFolder.Programs), Name + ".lnk"));
        if (desktop) made.Add(Path.Combine(links ?? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Name + (links != null ? " desktop" : "") + ".lnk"));
        foreach (string link in made) Shortcut(link, exe, dir);
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Key))
        {
            k.SetValue("DisplayName", Name);
            k.SetValue("DisplayVersion", "3.0.0");
            k.SetValue("DisplayIcon", exe);
            k.SetValue("InstallLocation", dir);
            k.SetValue("UninstallString", "\"" + remover + "\"");
            k.SetValue("QuietUninstallString", "\"" + remover + "\" /S");
            k.SetValue("Shortcuts", string.Join("|", made.ToArray()));
            k.SetValue("NoModify", 1);
            k.SetValue("NoRepair", 1);
        }
    }

    static void Shortcut(string link, string exe, string dir)
    {
        Type type = Type.GetTypeFromProgID("WScript.Shell");
        dynamic shell = Activator.CreateInstance(type);
        dynamic s = shell.CreateShortcut(link);
        s.TargetPath = exe;
        s.WorkingDirectory = dir;
        s.IconLocation = exe + ",0";
        s.Save();
    }

    static void Uninstall()
    {
        string dir = Path.GetDirectoryName(Application.ExecutablePath), root = dir.TrimEnd('\\') + "\\", list = Path.Combine(dir, ListName);
        if (!File.Exists(list)) throw new InvalidOperationException("The list of installed files is missing, so nothing was removed. Delete the folder yourself:\n" + dir);
        // The game program goes first: if it is running this fails before anything else is gone.
        string game = Path.Combine(dir, Exe);
        if (File.Exists(game)) File.Delete(game);
        var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string name in File.ReadAllLines(list))
        {
            if (name.Trim().Length == 0) continue;
            string path = Path.GetFullPath(Path.Combine(dir, name));
            if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase)) continue;
            if (File.Exists(path)) File.Delete(path);
            for (string d = Path.GetDirectoryName(path); d.Length > root.Length; d = Path.GetDirectoryName(d)) folders.Add(d);
        }
        var deepest = new List<string>(folders);
        deepest.Sort(delegate(string a, string b) { return b.Length.CompareTo(a.Length); });
        foreach (string d in deepest) if (Directory.Exists(d) && Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d);
        File.Delete(list);
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Key))
            if (k != null && string.Equals((string)k.GetValue("InstallLocation"), dir, StringComparison.OrdinalIgnoreCase))
            {
                foreach (string link in ((string)k.GetValue("Shortcuts", "")).Split('|')) if (link.EndsWith(".lnk") && File.Exists(link)) File.Delete(link);
                k.Close();
                Registry.CurrentUser.DeleteSubKeyTree(Key, false);
            }
        // A running program can't delete itself: a moment later the command line removes it and the folder, if that is empty.
        Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & del \"" + Application.ExecutablePath + "\" & rmdir \"" + dir + "\"")
            { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
    }
}

/// <summary>A window onto part of a file, so the zip at the end can be read in place.</summary>
class Part : Stream
{
    readonly Stream inner; readonly long start, length; long at;
    public Part(Stream inner, long start, long length) { this.inner = inner; this.start = start; this.length = length; }
    public override int Read(byte[] b, int offset, int count)
    {
        count = (int)Math.Min(count, length - at);
        if (count <= 0) return 0;
        inner.Position = start + at;
        int n = inner.Read(b, offset, count);
        at += n;
        return n;
    }
    public override long Seek(long o, SeekOrigin from) { return at = from == SeekOrigin.Begin ? o : from == SeekOrigin.Current ? at + o : length + o; }
    public override bool CanRead { get { return true; } }
    public override bool CanSeek { get { return true; } }
    public override bool CanWrite { get { return false; } }
    public override long Length { get { return length; } }
    public override long Position { get { return at; } set { at = value; } }
    public override void Flush() { }
    public override void SetLength(long v) { throw new NotSupportedException(); }
    public override void Write(byte[] b, int o, int c) { throw new NotSupportedException(); }
    protected override void Dispose(bool d) { if (d) inner.Dispose(); base.Dispose(d); }
}

class SetupForm : Form
{
    readonly TextBox folder; readonly CheckBox desktop; readonly Button go, browse; readonly ProgressBar bar; readonly Label status;
    bool finished, busy;

    public SetupForm()
    {
        Text = "SUBLEVEL 3 GPT Setup";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        AutoScaleMode = AutoScaleMode.Font;
        Font = new Font("Segoe UI", 9.5f);
        ClientSize = new Size(520, 262);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(9, 23, 25);
        ForeColor = Color.FromArgb(225, 220, 210);

        Add(new Label { Text = "SUBLEVEL 3 GPT", Font = new Font("Segoe UI", 24f, FontStyle.Bold), ForeColor = Color.FromArgb(255, 172, 67), AutoSize = true }, 18, 10, 0, 0);
        Add(new Label { Text = "Install to this folder:", AutoSize = true }, 24, 72, 0, 0);
        folder = new TextBox { Text = Program.DefaultFolder };
        Add(folder, 24, 96, 372, 26);
        browse = Dark("Browse...");
        Add(browse, 404, 94, 92, 30);
        desktop = new CheckBox { Text = "Put a shortcut on the desktop", Checked = true, AutoSize = true };
        Add(desktop, 24, 132, 0, 0);
        bar = new ProgressBar();
        Add(bar, 24, 166, 472, 10);
        status = new Label { Text = "Needs about " + (Program.NeededBytes() >> 20) + " MB of space." };
        Add(status, 24, 184, 472, 22);
        go = Dark("Install");
        go.BackColor = Color.FromArgb(25, 93, 89);
        Add(go, 376, 214, 120, 34);
        AcceptButton = go;

        browse.Click += delegate
        {
            using (var d = new FolderBrowserDialog { Description = "Choose where the \"Sublevel 3 GPT\" folder goes" })
                if (d.ShowDialog(this) == DialogResult.OK) folder.Text = Path.Combine(d.SelectedPath, Program.FolderName);
        };
        go.Click += delegate { if (finished) { Play(); Close(); } else Begin(); };
        FormClosing += delegate(object s, FormClosingEventArgs e) { if (busy) e.Cancel = true; };
    }

    void Add(Control c, int x, int y, int w, int h) { c.Location = new Point(x, y); if (w > 0) c.Size = new Size(w, h); Controls.Add(c); }
    static Button Dark(string text) { return new Button { Text = text, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(26, 51, 52) }; }
    void Play() { Process.Start(new ProcessStartInfo(Path.Combine(folder.Text, Program.Exe)) { WorkingDirectory = folder.Text }); }

    void Begin()
    {
        busy = true;
        go.Enabled = browse.Enabled = folder.Enabled = desktop.Enabled = false;
        status.Text = "Installing...";
        string dir = folder.Text; bool icon = desktop.Checked;
        var work = new BackgroundWorker { WorkerReportsProgress = true };
        int last = -1;
        work.DoWork += delegate { Program.Install(dir, icon, null, delegate(int p) { if (p != last) { last = p; work.ReportProgress(p); } }); };
        work.ProgressChanged += delegate(object s, ProgressChangedEventArgs e) { bar.Value = Math.Min(100, e.ProgressPercentage); };
        work.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs e)
        {
            busy = false;
            go.Enabled = true;
            if (e.Error == null) { finished = true; bar.Value = 100; status.Text = "Done. Have fun, and use headphones."; go.Text = "Play"; return; }
            browse.Enabled = folder.Enabled = desktop.Enabled = true;
            status.Text = "Not installed.";
            MessageBox.Show(this, Program.Explain(e.Error), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        };
        work.RunWorkerAsync();
    }
}
