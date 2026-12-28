// Vitreous: a glass Dynamic Island for Windows 11, in one exe.
//
// Vitreous.exe runs from wherever it is kept and never copies itself anywhere. On first run a setup
// window (Setup.cs) explains each part and lets the person choose: start when they sign in (a normal
// Start-up folder shortcut), a desktop shortcut, clipboard history, notification pop-ups, frosted glass
// and the Caps Lock pop-up. The tray icon switches any of these later, reopens the setup window, quits,
// or removes Vitreous. No admin rights are needed. Settings, clipboard pins and the shelf live in
// %LOCALAPPDATA%\Vitreous.
//
// Build.cmd compiles with /define:FRIENDS, which selects this opt-in behaviour. The code outside
// FRIENDS is the older self-installing variant and is not part of the published build.
//
// Extra command lines:
//   Vitreous.exe --open N                opens island tab N (0 Media, 1 Controls, 2 Stats, 3 Clipboard, 4 Shelf, 5 Timer)
//   Vitreous.exe --selftest out.txt      checks media, volume, brightness, radios, sensors and notifications

using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

[assembly: AssemblyTitle("Vitreous")]
[assembly: AssemblyProduct("Vitreous")]
[assembly: AssemblyDescription("A glass notch for the top of your Windows 11 screen")]
[assembly: AssemblyVersion("3.0.0.0")]
[assembly: AssemblyFileVersion("3.0.0.0")]
#if FRIENDS
[assembly: AssemblyCompany("Vitreous")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Gamindu Sasmitha (WinUltra); Copyright (c) 2026 Aryan Baid (Vitreous). MIT License.")]
#endif

namespace Vitreous
{
    // What the tray menu switches on and off, saved in %LOCALAPPDATA%\Vitreous\settings.txt.
    class Options
    {
        public bool ShortcutsMade;
        public bool HideInFullScreen = true, HideIsland;    // hide in full screen and games; hide it by hand
#if FRIENDS
        public bool ClipboardHistory = true, Notifications = true, FrostedGlass = true, CapsLock = false, SetupDone;
#endif

        static string FilePath { get { return Path.Combine(App.DataDir, "settings.txt"); } }

        public static Options Load()
        {
            var o = new Options();
            try
            {
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    var parts = line.Split('=');
                    if (parts.Length != 2) continue;
                    bool on = parts[1].Trim() == "1";
                    if (parts[0] == "shortcuts") o.ShortcutsMade = on;
#if FRIENDS
                    if (parts[0] == "clipboard") o.ClipboardHistory = on;
                    if (parts[0] == "notifications") o.Notifications = on;
                    if (parts[0] == "glass") o.FrostedGlass = on;
                    if (parts[0] == "capslock") o.CapsLock = on;
                    if (parts[0] == "setup") o.SetupDone = on;
                    if (parts[0] == "hidefull") o.HideInFullScreen = on;
                    if (parts[0] == "hide") o.HideIsland = on;
#endif
                }
            }
            catch (Exception) { }
            return o;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(App.DataDir);
#if FRIENDS
                File.WriteAllLines(FilePath, new[] { "clipboard=" + (ClipboardHistory ? 1 : 0), "notifications=" + (Notifications ? 1 : 0),
                    "glass=" + (FrostedGlass ? 1 : 0), "capslock=" + (CapsLock ? 1 : 0), "setup=" + (SetupDone ? 1 : 0),
                    "hidefull=" + (HideInFullScreen ? 1 : 0), "hide=" + (HideIsland ? 1 : 0) });
#else
                File.WriteAllLines(FilePath, new[] { "shortcuts=" + (ShortcutsMade ? 1 : 0) });
#endif
            }
            catch (Exception) { }
        }
    }

    static class App
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        public const string IslandTitle = "Vitreous Island";
#if FRIENDS
        const string MutexName = @"Local\VitreousApp", QuitEventName = @"Local\VitreousQuit";
#else
        const string MutexName = @"Local\VitreousApp", QuitEventName = @"Local\VitreousQuit";
#endif
#if !FRIENDS
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
#endif
        static readonly string LocalAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
#if FRIENDS
        // VITREOUS_DATA can point Vitreous at another data folder (handy for testing).
        public static readonly string DataDir = MakeDataDir();

        // Vitreous keeps its things in its own folder. The first time it runs it copies what an earlier version
        // kept in the WinUltra folder, so nobody starts from nothing. The old folder is left alone.
        static string MakeDataDir()
        {
            string chosen = Environment.GetEnvironmentVariable("VITREOUS_DATA");
            string dir = chosen ?? Path.Combine(LocalAppData, "Vitreous");
            try
            {
                string old = Path.Combine(LocalAppData, "WinUltra");
                if (chosen == null && !Directory.Exists(dir) && Directory.Exists(old)) CopyFolder(old, dir);
            }
            catch (Exception) { }
            return dir;
        }

        static void CopyFolder(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (string file in Directory.GetFiles(from))
            {
                string name = Path.GetFileName(file);
                if (string.Equals(name, "error.log", StringComparison.OrdinalIgnoreCase)) continue;
                File.Copy(file, Path.Combine(to, name), false);
            }
            foreach (string sub in Directory.GetDirectories(from)) CopyFolder(sub, Path.Combine(to, Path.GetFileName(sub)));
        }
        public static string ExePath { get { return ThisExe; } }
        static bool removeData;
#else
        public static readonly string DataDir = Path.Combine(LocalAppData, "Vitreous");
#endif
        public static readonly string InstallDir = Path.Combine(LocalAppData, "Programs", "Vitreous");
        public static string InstalledExe { get { return Path.Combine(InstallDir, "Vitreous.exe"); } }
        static string ThisExe { get { return Process.GetCurrentProcess().MainModule.FileName; } }

        public static Options Options = new Options();
        static Island island;
        static Tray tray;
        static SynchronizationContext trayThread;

        [STAThread]
        static void Main(string[] args)
        {
            // Claude Code's hooks and Codex's notify call us like this. Write one small file and go, with no window.
            if (args.Length >= 2 && args[0] == "--agent-event")
            {
                string[] rest = new string[args.Length - 2];
                Array.Copy(args, 2, rest, 0, rest.Length);
                AgentEvents.WriteFromHook(args[1], rest, Console.In);
                return;
            }

            SetProcessDPIAware();

            if (args.Length >= 2 && args[0] == "--selftest") { SelfTest.Run(args[1]); return; }
            if (args.Length == 2 && args[0] == "--open")
            {
                int n;
                if (int.TryParse(args[1], out n)) OpenRunning(n);
                return;
            }

#if FRIENDS
            bool created;
            using (var mutex = new Mutex(true, MutexName, out created))
            {
                if (!created) { OpenRunning(-1); return; }    // already running: just open the island
                Options = Options.Load();
                bool firstRun = !Options.SetupDone;
                if (firstRun)
                {
                    System.Windows.Forms.Application.EnableVisualStyles();
                    if (!SetupForm.Run(Options, true)) return;    // cancelled: nothing was changed
                }
                Run(firstRun);
            }
            if (removeData) FinishUninstall();
#else
            bool portable = args.Contains("--portable");
            if (!portable && !string.Equals(Path.GetFullPath(ThisExe), Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase))
            {
                Install();
                return;
            }

            bool created;
            using (var mutex = new Mutex(true, MutexName, out created))
            {
                if (!created) { OpenRunning(-1); return; }    // already running: just open the island
                Run(args.Contains("--welcome"));
            }
#endif
        }

        static void Run(bool welcome)
        {
            Options = Options.Load();

            // The tray icon runs on its own thread with a WinForms message loop;
            // the island runs on this one with WPF.
            var ready = new ManualResetEvent(false);
            var thread = new Thread(TrayThread) { IsBackground = true, Name = "Vitreous tray" };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start(ready);
            ready.WaitOne(5000);

            var app = new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnMainWindowClose };
            app.DispatcherUnhandledException += (s, e) => { Store.Log(e.Exception.ToString()); e.Handled = true; };
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Store.Log(e.ExceptionObject.ToString());
            island = new Island();

            // A newer copy being installed asks this one to close.
            var quit = new EventWaitHandle(false, EventResetMode.AutoReset, QuitEventName);
            ThreadPool.RegisterWaitForSingleObject(quit, delegate { Quit(); }, null, -1, true);

            if (welcome)
            {
                island.Loaded += delegate
                {
                    var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
                    t.Tick += delegate { t.Stop(); island.ShowWelcome(); };
                    t.Start();
                };
            }

            app.Run(island);

            // Take the tray icon away before the process ends, or a dead icon stays in the tray.
            if (trayThread != null) trayThread.Send(delegate { if (tray != null) tray.Dispose(); }, null);
        }

        static void TrayThread(object ready)
        {
            System.Windows.Forms.Application.EnableVisualStyles();
            trayThread = new System.Windows.Forms.WindowsFormsSynchronizationContext();
            SynchronizationContext.SetSynchronizationContext(trayThread);
            try { tray = new Tray(); }
            catch (Exception ex) { Store.Log("tray thread: " + ex); }
            ((ManualResetEvent)ready).Set();
            System.Windows.Forms.Application.Run();
        }

        public static void OnIsland(Action a) { if (island != null) island.Dispatcher.BeginInvoke(a); }

        // ---------------------------------------------------------------- tray menu actions

        public static void OpenIsland() { OnIsland(delegate { island.OpenFromTray(); }); }

#if FRIENDS
        public static bool StartsWithWindows { get { return File.Exists(Shortcut.StartupLink); } }

        public static void SetStartup(bool on)
        {
            if (on) Shortcut.Make(Shortcut.StartupLink, ThisExe); else Shortcut.Remove(Shortcut.StartupLink);
        }

        public static void SetClipboardHistory(bool on) { Options.ClipboardHistory = on; Options.Save(); OnIsland(delegate { island.SetClipboardHistory(on); }); }
        public static void SetNotifications(bool on) { Options.Notifications = on; Options.Save(); OnIsland(delegate { island.SetNotifications(on); }); }
        public static void SetFrostedGlass(bool on) { Options.FrostedGlass = on; Options.Save(); OnIsland(delegate { island.SetFrostedGlass(on); }); }
        public static void SetCapsLock(bool on) { Options.CapsLock = on; Options.Save(); OnIsland(delegate { island.SetCapsLockPopup(on); }); }
        // Customize window (tray thread), live updates and restart.
        static CustomizeForm customize;
        public static void ShowCustomize() { OpenCustomize(); }
        public static void ShowConsole() { OnIsland(delegate { island.ShowConsole(); }); }
        // The Customize window runs on a thread of its own, so it can be opened from the tray icon or from the island.
        public static void OpenCustomize()
        {
            var open = customize;
            if (open != null && !open.IsDisposed)
            {
                try { open.BeginInvoke(new Action(delegate { open.WindowState = System.Windows.Forms.FormWindowState.Normal; open.Activate(); })); }
                catch (Exception) { }
                return;
            }
            var t = new Thread(delegate()
            {
                try
                {
                    var form = new CustomizeForm();
                    customize = form;
                    System.Windows.Forms.Application.Run(form);
                }
                catch (Exception) { }
                customize = null;
            });
            t.SetApartmentState(ApartmentState.STA);
            t.IsBackground = true;
            t.Start();
        }
        public static void StyleChanged() { OnIsland(delegate { island.StyleChanged(); }); }
        public static void TestRing() { OnIsland(delegate { island.PreviewRing(); }); }
        public static void TestNotification() { OnIsland(delegate { island.ShowTestNotification(); }); }
        public static void Restart()
        {
            try
            {
                Process.Start(new ProcessStartInfo("cmd.exe", "/c ping 127.0.0.1 -n 3 >nul & start \"\" \"" + ExePath + "\"") { CreateNoWindow = true, UseShellExecute = false });
            }
            catch (Exception) { }
            Quit();
        }
        public static void SetHideInFullScreen(bool on) { Options.HideInFullScreen = on; Options.Save(); OnIsland(delegate { island.ApplyVisibility(); }); }
        public static void SetHideIsland(bool on) { Options.HideIsland = on; Options.Save(); OnIsland(delegate { island.ApplyVisibility(); }); }

        // The settings window again, from the tray. Applies whatever changed.
        public static void ShowSettings()
        {
            var before = new[] { Options.ClipboardHistory, Options.Notifications, Options.FrostedGlass, Options.CapsLock, Options.HideInFullScreen, Options.HideIsland };
            if (!SetupForm.Run(Options, false)) return;
            if (before[0] != Options.ClipboardHistory) SetClipboardHistory(Options.ClipboardHistory);
            if (before[1] != Options.Notifications) SetNotifications(Options.Notifications);
            if (before[2] != Options.FrostedGlass) SetFrostedGlass(Options.FrostedGlass);
            if (before[3] != Options.CapsLock) SetCapsLock(Options.CapsLock);
            if (before[4] != Options.HideInFullScreen) SetHideInFullScreen(Options.HideInFullScreen);
            if (before[5] != Options.HideIsland) SetHideIsland(Options.HideIsland);
        }

        public static void OpenDataFolder()
        {
            Directory.CreateDirectory(DataDir);
            Process.Start("explorer.exe", "\"" + DataDir + "\"");
        }

        public static void Uninstall()
        {
            var answer = System.Windows.Forms.MessageBox.Show(
                "Remove Vitreous?\n\nIt will stop starting when you sign in, remove its desktop shortcut, and delete its settings, clipboard pins and shelf list. "
                + "Then you can delete Vitreous.exe yourself.",
                "Vitreous", System.Windows.Forms.MessageBoxButtons.YesNo, System.Windows.Forms.MessageBoxIcon.Question);
            if (answer != System.Windows.Forms.DialogResult.Yes) return;
            SetStartup(false);
            Shortcut.Remove(Shortcut.DesktopLink);
            removeData = true;
            Quit();
        }

        // After the island has closed: delete the data folder and show the exe so it can be deleted.
        static void FinishUninstall()
        {
            try { if (Directory.Exists(DataDir)) Directory.Delete(DataDir, true); } catch (Exception) { }
            System.Windows.Forms.MessageBox.Show("Vitreous has been removed. You can now delete Vitreous.exe.", "Vitreous",
                System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Information);
            try { Process.Start("explorer.exe", "/select,\"" + ThisExe + "\""); } catch (Exception) { }
        }
#else
        public static bool StartsWithWindows
        {
            get
            {
                try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("Vitreous") != null; }
                catch (Exception) { return false; }
            }
        }

        public static void SetStartup(bool on)
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (on) k.SetValue("Vitreous", "\"" + ThisExeOrInstalled() + "\"");
                    else if (k.GetValue("Vitreous") != null) k.DeleteValue("Vitreous");
                }
            }
            catch (Exception ex) { Store.Log("startup: " + ex.Message); }
        }

        static string ThisExeOrInstalled() { return File.Exists(InstalledExe) ? InstalledExe : ThisExe; }
#endif

        public static void Quit() { OnIsland(delegate { island.Close(); }); }

#if !FRIENDS
        public static void Uninstall()
        {
            var answer = System.Windows.Forms.MessageBox.Show(
                "Uninstall Vitreous?\n\nIt will stop starting with Windows, remove its shortcuts, and delete its settings, clipboard pins and shelf list.",
                "Vitreous", System.Windows.Forms.MessageBoxButtons.YesNo, System.Windows.Forms.MessageBoxIcon.Question);
            if (answer != System.Windows.Forms.DialogResult.Yes) return;
            SetStartup(false);
            foreach (var link in new[] { DesktopShortcut, StartMenuShortcut })
                try { if (File.Exists(link)) File.Delete(link); } catch (Exception) { }
            try
            {
                // Remove the files a few seconds after this process has gone.
                var cmd = "/c timeout /t 3 /nobreak >nul & rmdir /s /q \"" + InstallDir + "\" & rmdir /s /q \"" + DataDir + "\"";
                Process.Start(new ProcessStartInfo("cmd.exe", cmd) { CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden });
            }
            catch (Exception) { }
            Quit();
        }

        // ---------------------------------------------------------------- install and update

        static void Install()
        {
            try
            {
                bool firstInstall = !File.Exists(InstalledExe);

                // Close a copy that is already running, so its file can be replaced.
                try { using (var ev = EventWaitHandle.OpenExisting(QuitEventName)) ev.Set(); } catch (Exception) { }
                try
                {
                    using (var m = Mutex.OpenExisting(MutexName))
                    {
                        try { if (m.WaitOne(8000)) m.ReleaseMutex(); }
                        catch (AbandonedMutexException) { m.ReleaseMutex(); }
                    }
                }
                catch (Exception) { }

                Directory.CreateDirectory(InstallDir);
                for (int attempt = 0; ; attempt++)
                {
                    try { File.Copy(ThisExe, InstalledExe, true); break; }
                    catch (IOException) { if (attempt >= 15) throw; Thread.Sleep(300); }
                }
                if (firstInstall || StartsWithWindows) SetStartup(true);

                // A desktop shortcut and a Start menu entry, made once: if you delete them they stay deleted.
                var options = Options.Load();
                if (!options.ShortcutsMade)
                {
                    MakeShortcut(DesktopShortcut);
                    MakeShortcut(StartMenuShortcut);
                    options.ShortcutsMade = true;
                    options.Save();
                }
                Process.Start(new ProcessStartInfo(InstalledExe, "--welcome") { UseShellExecute = false });
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show("Vitreous couldn't install itself:\n\n" + ex.Message, "Vitreous",
                    System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Warning);
            }
        }

        static string DesktopShortcut { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Vitreous.lnk"); } }
        static string StartMenuShortcut { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Vitreous.lnk"); } }

        // Uses Windows Script Host's shortcut maker, which every Windows 11 PC has.
        static void MakeShortcut(string path)
        {
            try
            {
                var shellType = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(shellType);
                object link = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { path });
                var linkType = link.GetType();
                linkType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { InstalledExe });
                linkType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { InstallDir });
                linkType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, link, new object[] { InstalledExe + ",0" });
                linkType.InvokeMember("Description", BindingFlags.SetProperty, null, link, new object[] { "Open Vitreous" });
                linkType.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
                Marshal.FinalReleaseComObject(link);
                Marshal.FinalReleaseComObject(shell);
            }
            catch (Exception ex) { Store.Log("shortcut: " + ex.Message); }
        }
#endif

        static void OpenRunning(int tab)
        {
            IntPtr h = Native.FindWindow(null, IslandTitle);
            if (h != IntPtr.Zero) Native.PostMessage(h, Native.RegisterWindowMessage("DynamicIslandOpenTab"), new IntPtr(tab), IntPtr.Zero);
        }
    }

    // The tray icon and its menu. Lives on the tray thread.
    class Tray : IDisposable
    {
        readonly System.Windows.Forms.NotifyIcon icon = new System.Windows.Forms.NotifyIcon();

        public Tray()
        {
            using (var s = typeof(Tray).Assembly.GetManifestResourceStream("Vitreous.ico"))
                icon.Icon = new System.Drawing.Icon(s, System.Windows.Forms.SystemInformation.SmallIconSize);
            icon.Text = "Vitreous";

#if FRIENDS
            BuildMenu();
            icon.MouseClick += (s, e) => { if (e.Button == System.Windows.Forms.MouseButtons.Left) App.OpenIsland(); };
            icon.Visible = true;
        }

        void BuildMenu()
        {
            var menu = new System.Windows.Forms.ContextMenuStrip();
            var open = new System.Windows.Forms.ToolStripMenuItem("Open island", null, delegate { App.OpenIsland(); }) { ShortcutKeyDisplayString = "Ctrl+Alt+Space" };
            var clip =new System.Windows.Forms.ToolStripMenuItem("Clipboard history", null, delegate { App.SetClipboardHistory(!App.Options.ClipboardHistory); });
            var notes = new System.Windows.Forms.ToolStripMenuItem("Notification pop-ups", null, delegate { App.SetNotifications(!App.Options.Notifications); });
            var glass = new System.Windows.Forms.ToolStripMenuItem("Frosted glass", null, delegate { App.SetFrostedGlass(!App.Options.FrostedGlass); });
            var caps = new System.Windows.Forms.ToolStripMenuItem("Caps Lock pop-up", null, delegate { App.SetCapsLock(!App.Options.CapsLock); });
            var hideFull = new System.Windows.Forms.ToolStripMenuItem("Hide in full screen and games", null, delegate { App.SetHideInFullScreen(!App.Options.HideInFullScreen); });
            var hideNow = new System.Windows.Forms.ToolStripMenuItem("Hide island", null, delegate { App.SetHideIsland(!App.Options.HideIsland); }) { ShortcutKeyDisplayString = "Ctrl+Alt+H" };
            var startup = new System.Windows.Forms.ToolStripMenuItem("Start when I sign in", null, delegate { App.SetStartup(!App.StartsWithWindows); });
            menu.Items.Add(open);
            menu.Items.Add(new System.Windows.Forms.ToolStripMenuItem("Console player", null, delegate { App.ShowConsole(); }));
            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            menu.Items.Add(clip);
            menu.Items.Add(notes);
            menu.Items.Add(glass);
            menu.Items.Add(caps);
            menu.Items.Add(hideFull);
            menu.Items.Add(hideNow);
            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            menu.Items.Add(startup);
            menu.Items.Add("Customize...", null, delegate { App.ShowCustomize(); });
            menu.Items.Add("Settings...", null, delegate { App.ShowSettings(); });
            menu.Items.Add("Open data folder", null, delegate { App.OpenDataFolder(); });
            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            menu.Items.Add("Quit Vitreous", null, delegate { App.Quit(); });
            menu.Items.Add("Remove Vitreous...", null, delegate { App.Uninstall(); });
            menu.Opening += delegate
            {
                clip.Checked = App.Options.ClipboardHistory;
                notes.Checked = App.Options.Notifications;
                glass.Checked = App.Options.FrostedGlass;
                caps.Checked = App.Options.CapsLock;
                hideFull.Checked = App.Options.HideInFullScreen;
                hideNow.Checked = App.Options.HideIsland;
                startup.Checked = App.StartsWithWindows;
            };
            icon.ContextMenuStrip = menu;
#else
            var menu = new System.Windows.Forms.ContextMenuStrip();
            var open = new System.Windows.Forms.ToolStripMenuItem("Open island", null, delegate { App.OpenIsland(); }) { ShortcutKeyDisplayString = "Ctrl+Alt+Space" };
            var startup = new System.Windows.Forms.ToolStripMenuItem("Start with Windows", null, delegate { App.SetStartup(!App.StartsWithWindows); });
            menu.Items.Add(open);
            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            menu.Items.Add(startup);
            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            menu.Items.Add("Quit Vitreous", null, delegate { App.Quit(); });
            menu.Items.Add("Uninstall...", null, delegate { App.Uninstall(); });
            menu.Opening += delegate { startup.Checked = App.StartsWithWindows; };
            icon.ContextMenuStrip = menu;
            icon.MouseClick += (s, e) => { if (e.Button == System.Windows.Forms.MouseButtons.Left) App.OpenIsland(); };
            icon.Visible = true;
#endif
        }

        public void Dispose()
        {
            icon.Visible = false;
            icon.Dispose();
        }
    }
}
