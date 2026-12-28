using System.Windows.Threading;
// Vitreous: the console player. A terminal-style music window that follows the colours of the album cover.
// It shows whatever Windows is playing (Spotify, YouTube Music in a browser, and so on), and can play a music
// folder of your own with a queue and search. Opened from the Media tab or from Customize > Player.
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Diagnostics;
using System.Runtime.InteropServices;

// Spotify's desktop app does not offer shuffle and repeat to Windows, but it has keyboard shortcuts for them
// (Ctrl+S and Ctrl+R) that only work while its window is in front. So its window is brought forward for a
// moment, the shortcut is pressed, and the window that was in front is brought back.
static class AppKeys
{
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left, Top, Right, Bottom; }
    delegate bool EnumProc(IntPtr h, IntPtr p);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr p);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Rect r);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool AttachThreadInput(uint from, uint to, bool attach);
    [DllImport("user32.dll")] static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();

    // Spotify's main window, if it is on screen and not minimized.
    static IntPtr FindSpotify()
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows(delegate(IntPtr h, IntPtr p)
        {
            if (!IsWindowVisible(h) || IsIconic(h) || GetWindowTextLength(h) == 0) return true;
            Rect r;
            if (!GetWindowRect(h, out r) || r.Right - r.Left < 400 || r.Bottom - r.Top < 300) return true;
            uint pid;
            GetWindowThreadProcessId(h, out pid);
            try { using (var process = Process.GetProcessById((int)pid)) if (process.ProcessName.Equals("Spotify", StringComparison.OrdinalIgnoreCase)) { found = h; return false; } }
            catch (Exception) { }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    static void Front(IntPtr window)
    {
        uint pid, mine = GetCurrentThreadId(), theirs = GetWindowThreadProcessId(window, out pid);
        bool joined = AttachThreadInput(mine, theirs, true);    // Windows only lets the active program bring a window forward
        SetForegroundWindow(window);
        if (joined) AttachThreadInput(mine, theirs, false);
    }

    // Presses Ctrl and the letter in Spotify. Returns false when Spotify's window is not there to receive it.
    public static bool PressInSpotify(byte letter)
    {
        IntPtr spotify = FindSpotify(), before = GetForegroundWindow();
        if (spotify == IntPtr.Zero) return false;
        Front(spotify);
        System.Threading.Thread.Sleep(90);
        keybd_event(0x11, 0, 0, UIntPtr.Zero); keybd_event(letter, 0, 0, UIntPtr.Zero);
        keybd_event(letter, 0, 2, UIntPtr.Zero); keybd_event(0x11, 0, 2, UIntPtr.Zero);
        System.Threading.Thread.Sleep(60);
        if (before != IntPtr.Zero && before != spotify) Front(before);
        return true;
    }
}

static class PlayerLook
{
    public static readonly string[] Keys = { "ontop", "bg", "accent", "text", "dim", "font", "name", "radius", "border", "progress", "art", "pixelart", "lyrics", "volume", "modes", "counter", "tabs", "hints", "cover", "coveraccent", "size" };
    static readonly string[] defaults = { "1", "07130D", "1CF28C", "F2FFF8", "4E8C6C", "Consolas", "traytune", "2", "1", "0", "1", "0", "1", "1", "1", "1", "1", "1", "1", "1", "100" };
    static readonly Dictionary<string, string> values = new Dictionary<string, string>();
    public static string Folder = "";
    public static readonly string[] Themes = { "Phosphor", "Amber", "Ice", "Paper white", "Rose" };
    static readonly string[][] themeColours = {
        new[] { "07130D", "1CF28C", "F2FFF8", "4E8C6C" }, new[] { "160F04", "FFB62E", "FFF1D6", "96753F" },
        new[] { "07111C", "4CC9FF", "EAF7FF", "5B7F99" }, new[] { "101010", "F2F2F2", "FFFFFF", "808080" },
        new[] { "1A0A12", "FF5C93", "FFE8F0", "9A5A70" } };

    public static string Get(string key) { string v; return values.TryGetValue(key, out v) ? v : defaults[Array.IndexOf(Keys, key)]; }
    public static bool On(string key) { return Get(key) == "1"; }
    public static int Number(string key, int max) { int n; return int.TryParse(Get(key), out n) ? Math.Max(0, Math.Min(max, n)) : 0; }
    public static void Put(string key, string value) { values[key] = value; }
    public static void Theme(int i) { for (int c = 0; c < 4; c++) values[Keys[c + 1]] = themeColours[i][c]; }
    public static Color Colour(string key)
    {
        int rgb;
        if (!int.TryParse(Get(key), System.Globalization.NumberStyles.HexNumber, null, out rgb)) rgb = 0x808080;
        return Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
    }
    public static bool Set(string key, string v)
    {
        if (key == "playerfolder") { Folder = v; return true; }
        if (!key.StartsWith("player.") || Array.IndexOf(Keys, key.Substring(7)) < 0) return false;
        values[key.Substring(7)] = v;
        return true;
    }
    public static IEnumerable<string> Lines()
    {
        foreach (string k in Keys) yield return "player." + k + "=" + Get(k);
        yield return "playerfolder=" + Folder;
    }
    public static void Reset() { values.Clear(); }
}

partial class Island
{
    Window consoleWin;
    Grid consoleRoot;
    System.Windows.Threading.DispatcherTimer consoleTimer;
    readonly SolidColorBrush bBg = new SolidColorBrush(), bAccent = new SolidColorBrush(), bText = new SolidColorBrush(), bDim = new SolidColorBrush(), bPanel = new SolidColorBrush(), bSoft = new SolidColorBrush();
    readonly MediaPlayer local = new MediaPlayer();
    readonly List<string> tracks = new List<string>();
    readonly Random dice = new Random();
    int track = -1, consoleView;
    bool localOn, localPlaying, localShuffle, localRepeat, localHooked, scanned, haveCover;
    Color coverColour;
    ImageSource coverShown;
    string search = "";
    List<LyricLine> localLyrics = new List<LyricLine>();
    Border pArt, pPlay, pShuffle, pRepeat;
    TextBlock pState, pTitle, pArtist, pTime, pBar;
    WrapPanel pLyric;
    string pLyricShown;    // the line and panel the words were built for
    WrapPanel pLyricBuilt;
    DispatcherTimer wordTimer;
    MarqueeBox pTitleBox;
    ImageSource pArtShown;
    string consoleNote = "";
    DateTime consoleNoteUntil;
    StackPanel pList;

    // ---------------------------------------------------------------- the window

    public void ShowConsole()
    {
        if (consoleWin == null)
        {
            consoleRoot = new Grid { Margin = new Thickness(14) };
            consoleWin = new Window
            {
                ShowInTaskbar = true, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ResizeMode = ResizeMode.NoResize,
                SizeToContent = SizeToContent.Height, Width = 620, Title = "Vitreous console player", Content = consoleRoot,
                WindowStartupLocation = WindowStartupLocation.Manual, Left = (SystemParameters.PrimaryScreenWidth - 620) / 2, Top = 140
            };
            consoleWin.PreviewKeyDown += ConsoleKey;
            consoleWin.PreviewMouseWheel += delegate(object s, MouseWheelEventArgs e)
            {
                if ((Keyboard.Modifiers & ModifierKeys.Control) == 0) return;
                e.Handled = true;
                ResizeConsole(e.Delta > 0 ? 10 : -10);
            };
            // another window must not push it behind: asking again puts it back on top
            consoleWin.Deactivated += delegate { if (consoleWin != null && PlayerLook.On("ontop")) { consoleWin.Topmost = false; consoleWin.Topmost = true; } };
            consoleWin.Closed += delegate
            {
                consoleTimer.Stop();
                if (localOn) { local.Stop(); localOn = localPlaying = false; }    // nothing left to control it
                consoleWin = null;
            };
            consoleTimer = MakeTimer(400, delegate { ConsoleTick(); });
            if (!localHooked) { localHooked = true; local.MediaEnded += delegate { if (localRepeat) { local.Position = TimeSpan.Zero; local.Play(); } else Step(1); }; }
        }
        consoleWin.Topmost = PlayerLook.On("ontop");
        ApplyConsoleSize();
        BuildConsole();
        consoleWin.Show();
        consoleWin.Activate();
        consoleTimer.Start();
    }

    // The settings changed.
    void ConsoleStyleChanged()
    {
        if (consoleWin == null) return;
        consoleWin.Topmost = PlayerLook.On("ontop");
        ApplyConsoleSize();
        BuildConsole();
    }

    // The whole window is drawn smaller or larger, from half size to one and a half.
    void ApplyConsoleSize()
    {
        double scale = Math.Max(50, Math.Min(150, PlayerLook.Number("size", 150))) / 100.0;
        consoleRoot.LayoutTransform = new ScaleTransform(scale, scale);
        consoleWin.Width = 620 * scale;
    }

    // Corners: drag any of the four like a Windows window. The player keeps its shape and is drawn larger or
    // smaller (half size to one and a half), and the corner opposite the one you drag stays where it is.
    FrameworkElement MakeGrip(HorizontalAlignment across, VerticalAlignment down)
    {
        bool right = across == HorizontalAlignment.Right, bottom = down == VerticalAlignment.Bottom;
        var grip = new Border { Width = 26, Height = 26, Background = Brushes.Transparent, HorizontalAlignment = across, VerticalAlignment = down, ToolTip = "Drag to resize",
            Cursor = right == bottom ? Cursors.SizeNWSE : Cursors.SizeNESW };
        grip.Child = new TextBlock { Text = right ? (bottom ? "◢" : "◥") : (bottom ? "◣" : "◤"), Foreground = bDim, Opacity = 0.7, FontSize = 12, IsHitTestVisible = false,
            HorizontalAlignment = across, VerticalAlignment = down, Margin = new Thickness(right ? 0 : 3, bottom ? 0 : 1, right ? 3 : 0, bottom ? 1 : 0) };
        Rect start = Rect.Empty;
        grip.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
        {
            e.Handled = true;
            start = new Rect(consoleWin.Left, consoleWin.Top, consoleWin.ActualWidth, consoleWin.ActualHeight);
            grip.CaptureMouse();
        };
        grip.MouseMove += delegate(object s, MouseEventArgs e)
        {
            if (!grip.IsMouseCaptured || consoleWin == null || start.IsEmpty) return;
            var source = PresentationSource.FromVisual(consoleWin);
            if (source == null) return;
            Point mouse = source.CompositionTarget.TransformFromDevice.Transform(consoleWin.PointToScreen(e.GetPosition(consoleWin)));
            double anchorX = right ? start.Left : start.Right;    // the opposite corner stays put
            double anchorY = bottom ? start.Top : start.Bottom;
            double width = right ? mouse.X - anchorX : anchorX - mouse.X;
            int percent = Math.Max(50, Math.Min(150, (int)Math.Round(width / 620.0 * 100)));
            PlayerLook.Put("size", percent.ToString());
            ApplyConsoleSize();
            double newWidth = 620.0 * percent / 100, newHeight = start.Height * newWidth / start.Width;
            consoleWin.Left = right ? anchorX : anchorX - newWidth;
            consoleWin.Top = bottom ? anchorY : anchorY - newHeight;
        };
        grip.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; grip.ReleaseMouseCapture(); Custom.Save(); };
        return grip;
    }

    void ResizeConsole(int by)
    {
        PlayerLook.Put("size", Math.Max(50, Math.Min(150, PlayerLook.Number("size", 150) + by)).ToString());
        Custom.Save();
        ApplyConsoleSize();
    }

    void ConsoleKey(object sender, KeyEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)    // Ctrl and + or - change the size
        {
            if (e.Key == Key.OemMinus || e.Key == Key.Subtract) { e.Handled = true; ResizeConsole(-10); return; }
            if (e.Key == Key.OemPlus || e.Key == Key.Add) { e.Handled = true; ResizeConsole(10); return; }
        }
        bool typing = Keyboard.FocusedElement is TextBox;
        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        bool alt = (Keyboard.Modifiers & ModifierKeys.Alt) != 0;
        if (key == Key.Escape) { e.Handled = true; if (typing) OpenView(0); else consoleWin.Close(); return; }
        if (typing && !alt) return;
        e.Handled = true;
        if (key == Key.Space && !alt) PlayPause();
        else if (key == Key.N) Skip(1);
        else if (key == Key.B) Skip(-1);
        else if (key == Key.D1 && !alt) OpenView(0);
        else if (key == Key.D2 && !alt) OpenView(1);
        else if ((key == Key.D3 || key == Key.Oem2) && !alt) OpenView(2);
        else e.Handled = false;
    }

    // ---------------------------------------------------------------- colours that follow the cover

    Brush Ink(string key) { return key == "bg" ? bBg : key == "accent" ? bAccent : key == "dim" ? bDim : bText; }

    static void ToHsv(Color c, out double h, out double s, out double v)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, max = Math.Max(r, Math.Max(g, b)), d = max - Math.Min(r, Math.Min(g, b));
        v = max; s = max <= 0 ? 0 : d / max;
        h = d <= 0 ? 0 : max == r ? ((g - b) / d + 6) % 6 : max == g ? (b - r) / d + 2 : (r - g) / d + 4;
    }

    static Color FromHsv(double h, double s, double v)
    {
        double f = h - Math.Floor(h), p = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f));
        double[] rgb = { v, q, p, p, t, v }, g = { t, v, v, q, p, p }, b = { p, p, t, v, v, q };
        int i = ((int)Math.Floor(h)) % 6;
        return Color.FromRgb((byte)(rgb[i] * 255), (byte)(g[i] * 255), (byte)(b[i] * 255));
    }

    static Color Blend(Color a, Color b, double t)
    {
        return Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
    }

    static void Fade(SolidColorBrush brush, Color to, bool animate)
    {
        Color from = brush.Color;
        brush.BeginAnimation(SolidColorBrush.ColorProperty, null);
        brush.Color = to;
        if (animate) brush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(from, to, TimeSpan.FromMilliseconds(600)));
    }

    void ApplyConsoleColours(bool animate)
    {
        Color bg = PlayerLook.Colour("bg"), accent = PlayerLook.Colour("accent"), text = PlayerLook.Colour("text"), dim = PlayerLook.Colour("dim");
        if (haveCover && PlayerLook.On("cover"))
        {
            double h, s, v;
            ToHsv(coverColour, out h, out s, out v);
            bg = FromHsv(h, Math.Min(1, s * 1.1), Math.Min(v, 0.30));    // dark enough for light text
            if (PlayerLook.On("coveraccent"))
            {
                accent = FromHsv(h, s < 0.12 ? 0 : Math.Max(0.35, Math.Min(1, s * 1.2)), 1);
                dim = Blend(bg, accent, 0.5);
                text = Blend(Colors.White, accent, 0.12);
            }
        }
        Fade(bBg, bg, animate); Fade(bAccent, accent, animate); Fade(bText, text, animate); Fade(bDim, dim, animate);
        Fade(bPanel, Blend(bg, accent, 0.07), animate); Fade(bSoft, Blend(bg, accent, 0.22), animate);
    }

    // ---------------------------------------------------------------- building the window

    TextBlock Mono(string text, double size, string colour)
    {
        var t = UI.Text(text, size, Ink(colour), FontWeights.SemiBold);
        t.FontFamily = new FontFamily(PlayerLook.Get("font"));
        t.TextTrimming = TextTrimming.CharacterEllipsis;
        t.VerticalAlignment = VerticalAlignment.Center;
        return t;
    }

    // A square button. "bright" gives it the accent outline, "lit" fills it.
    Border PKey(string label, bool lit, Action click) { return PKey(label, lit, click, 38, 24, lit, 12); }

    Border PKey(string label, bool lit, Action click, double width, double height, bool bright, double size)
    {
        var t = Mono(label, size, lit ? "bg" : "accent");
        t.HorizontalAlignment = HorizontalAlignment.Center;
        var b = new Border { Child = t, MinWidth = width, Height = height, Padding = new Thickness(6, 0, 6, 0), Margin = new Thickness(0, 0, 8, 0), Cursor = Cursors.Hand,
            CornerRadius = new CornerRadius(PlayerLook.Number("radius", 12)), BorderThickness = new Thickness(PlayerLook.Number("border", 3)), BorderBrush = bright ? bAccent : bDim,
            Background = lit ? bAccent : bPanel };
        b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; click(); };
        return b;
    }

    static void Light(Border b, bool lit, Brush accent, Brush dim)
    {
        b.BorderBrush = lit ? accent : dim;    // on: the bright outline
        ((TextBlock)b.Child).Foreground = accent;
    }

    // A tab at the top: "[1] play".
    Border Tab(string label, bool active, Action click)
    {
        var t = Mono(label, 12, "accent");
        var b = new Border { Child = t, Height = 30, Padding = new Thickness(12, 0, 12, 0), Margin = new Thickness(6, 0, 0, 0), Cursor = Cursors.Hand,
            CornerRadius = new CornerRadius(PlayerLook.Number("radius", 12)), BorderThickness = new Thickness(PlayerLook.Number("border", 3)), BorderBrush = active ? bAccent : Brushes.Transparent, Background = active ? bSoft : bPanel };
        b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; click(); };
        return b;
    }

    class SliderParts { public Grid Root; public Border Fill, Handle; }

    // A track with a filled part and a square handle; click or drag to choose a position.
    SliderParts MakeSlider(Action<double> pick)
    {
        var parts = new SliderParts { Root = new Grid { Height = 18, Background = Brushes.Transparent, Cursor = Cursors.Hand } };
        var track = new Border { Height = 4, Background = bDim, Opacity = 0.55, VerticalAlignment = VerticalAlignment.Center };
        parts.Fill = new Border { Height = 4, Background = bAccent, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
        parts.Handle = new Border { Width = 10, Height = 14, Background = bAccent, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, CornerRadius = new CornerRadius(Math.Min(2, PlayerLook.Number("radius", 12))) };
        parts.Root.Children.Add(track); parts.Root.Children.Add(parts.Fill); parts.Root.Children.Add(parts.Handle);
        var root = parts.Root;
        Action<MouseEventArgs> choose = delegate(MouseEventArgs e) { if (root.ActualWidth > 0) pick(Math.Max(0, Math.Min(1, e.GetPosition(root).X / root.ActualWidth))); };
        root.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; root.CaptureMouse(); choose(e); };
        root.MouseMove += delegate(object s, MouseEventArgs e) { if (root.IsMouseCaptured) choose(e); };
        root.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; root.ReleaseMouseCapture(); };
        return parts;
    }

    static void SetSlider(SliderParts p, double part)
    {
        double w = p.Root.ActualWidth;
        part = Math.Max(0, Math.Min(1, part));
        p.Fill.Width = w * part;
        p.Handle.Margin = new Thickness(Math.Max(0, Math.Min(Math.Max(0, w - 10), w * part - 5)), 0, 0, 0);
    }

    SliderParts pSlider, vSlider;
    TextBlock pCount;

    void BuildConsole()
    {
        consoleRoot.Children.Clear();
        pArtShown = null; coverShown = null; pBar = null; pSlider = null; vSlider = null;
        ApplyConsoleColours(false);
        var all = new StackPanel();
        int border = PlayerLook.Number("border", 3), radius = PlayerLook.Number("radius", 12);
        var frame = new Border { Background = bBg, BorderBrush = bDim, BorderThickness = new Thickness(border), CornerRadius = new CornerRadius(radius + 2), Padding = new Thickness(14, 12, 14, 8), Child = all,
            Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 2, Opacity = 0.5 } };
        frame.PreviewMouseLeftButtonDown += DragWindow;
        consoleRoot.Children.Add(frame);
        foreach (var across in new[] { HorizontalAlignment.Left, HorizontalAlignment.Right })
            foreach (var down in new[] { VerticalAlignment.Top, VerticalAlignment.Bottom })
                consoleRoot.Children.Add(MakeGrip(across, down));

        // header: logo and name on the left, the three views, then minimize and close
        var head = UI.Columns(UI.Auto, UI.Star, UI.Auto);
        var logo = new Border { Width = 30, Height = 30, Background = bAccent, CornerRadius = new CornerRadius(Math.Min(4, radius)), Child = Mono("⋮", 16, "bg") };
        ((TextBlock)logo.Child).HorizontalAlignment = HorizontalAlignment.Center;
        var brand = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        brand.Children.Add(logo);
        var name = Mono(PlayerLook.Get("name").ToUpperInvariant(), 13, "text");
        name.Margin = new Thickness(8, 0, 0, 0);
        brand.Children.Add(name);
        head.Children.Add(UI.At(brand, 0));
        var tabs = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        if (PlayerLook.On("tabs") || consoleView != 0)    // always a way back from the queue and search
        {
            tabs.Children.Add(Tab("▶ [1] play", consoleView == 0, delegate { OpenView(0); }));
            tabs.Children.Add(Tab("≡ [2] queue", consoleView == 1, delegate { OpenView(1); }));
            tabs.Children.Add(Tab("⌕ [3] search", consoleView == 2, delegate { OpenView(2); }));
        }
        head.Children.Add(UI.At(tabs, 1));
        var window = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 0, 0, 0) };
        var minimize = PKey("–", false, delegate { consoleWin.WindowState = WindowState.Minimized; }, 28, 26, false, 13);
        minimize.ToolTip = "Minimize";
        minimize.Margin = new Thickness(0, 0, 4, 0);
        var close = PKey("x", false, delegate { consoleWin.Close(); }, 28, 26, false, 12);
        close.ToolTip = "Close";
        close.Margin = new Thickness(0);
        window.Children.Add(minimize); window.Children.Add(close);
        head.Children.Add(UI.At(window, 2));
        all.Children.Add(head);

        var panel = new StackPanel();
        all.Children.Add(new Border { Background = bPanel, BorderBrush = bDim, BorderThickness = new Thickness(border), CornerRadius = new CornerRadius(radius), Padding = new Thickness(14, 12, 14, 12), Margin = new Thickness(0, 10, 0, 0), Child = panel });

        if (consoleView == 0)
        {
            var top = UI.Columns(UI.Auto, UI.Star);
            pArt = new Border { Width = 84, Height = 84, BorderBrush = bDim, BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 14, 0), Visibility = PlayerLook.On("art") ? Visibility.Visible : Visibility.Collapsed };
            top.Children.Add(UI.At(pArt, 0));
            var words = UI.Columns(UI.Star, UI.Auto);
            pState = Mono("", 12, "accent");
            pCount = Mono("", 12, "accent");
            pCount.Margin = new Thickness(0, 0, 20, 0);
            pTitle = Mono("", 21, "text");
            pTitle.TextTrimming = TextTrimming.CharacterEllipsis;
            pArtist = Mono("", 12, "dim");
            var column = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var stateRow = UI.Columns(UI.Star, UI.Auto);
            stateRow.Children.Add(UI.At(pState, 0)); stateRow.Children.Add(UI.At(pCount, 1));
            pTitleBox = new MarqueeBox(pTitle);    // a long name scrolls instead of being cut off
            column.Children.Add(stateRow); column.Children.Add(pTitleBox); column.Children.Add(pArtist);
            top.Children.Add(UI.At(column, 1));
            panel.Children.Add(top);

            if (PlayerLook.On("lyrics"))
            {
                pLyric = new WrapPanel();    // one block per word, so that each can light up and glow
                if (wordTimer == null) { wordTimer = MakeTimer(100, delegate { try { PaintLyric(); } catch (Exception ex) { Store.Log("player lyric: " + ex.Message); wordTimer.Stop(); } }); wordTimer.Start(); }
                var strip = UI.Columns(UI.Auto, UI.Star);
                strip.Children.Add(UI.At(new Border { Width = 3, Background = bAccent, Margin = new Thickness(0, 0, 10, 0) }, 0));
                strip.Children.Add(UI.At(pLyric, 1));
                panel.Children.Add(new Border { Background = bBg, Padding = new Thickness(8, 7, 8, 7), Margin = new Thickness(0, 12, 0, 0), Child = strip, CornerRadius = new CornerRadius(Math.Min(radius, 3)) });
            }
            else pLyric = null;

            pTime = Mono("", 11, "text");
            pTime.HorizontalAlignment = HorizontalAlignment.Right;
            pTime.Margin = new Thickness(0, 8, 0, 0);
            panel.Children.Add(pTime);
            if (PlayerLook.Get("progress") == "0")
            {
                pSlider = MakeSlider(Seek);
                panel.Children.Add(pSlider.Root);
            }
            else
            {
                pBar = Mono("", 13, "accent");
                pBar.Cursor = Cursors.Hand;
                pBar.TextTrimming = TextTrimming.None;
                pBar.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; if (pBar.ActualWidth > 0) Seek(e.GetPosition(pBar).X / pBar.ActualWidth); };
                panel.Children.Add(pBar);
            }

            var keys = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
            pShuffle = PKey("⇄", false, ToggleShuffle, 46, 46, false, 16);
            pPlay = PKey("▶", true, PlayPause, 62, 54, true, 20);
            pRepeat = PKey("↻", false, ToggleRepeat, 46, 46, false, 16);
            if (PlayerLook.On("modes")) keys.Children.Add(pShuffle);
            keys.Children.Add(PKey("|◀", false, delegate { Skip(-1); }, 46, 46, false, 14));
            keys.Children.Add(pPlay);
            keys.Children.Add(PKey("▶|", false, delegate { Skip(1); }, 46, 46, false, 14));
            if (PlayerLook.On("modes")) keys.Children.Add(pRepeat);
            foreach (var key in keys.Children) ((Border)key).VerticalAlignment = VerticalAlignment.Center;
            if (PlayerLook.On("volume"))
            {
                var level = new TextBlock { Text = "🔊", Foreground = bAccent, FontSize = 15, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 8, 0) };
                vSlider = MakeSlider(delegate(double part) { if (volume.Available) volume.Level = (float)part; ConsoleTick(); });
                vSlider.Root.Width = 150;
                vSlider.Root.VerticalAlignment = VerticalAlignment.Center;
                vSlider.Root.MouseWheel += delegate(object s, MouseWheelEventArgs e) { if (volume.Available) volume.Level = Math.Max(0f, Math.Min(1f, volume.Level + (e.Delta > 0 ? 0.05f : -0.05f))); ConsoleTick(); };
                keys.Children.Add(level); keys.Children.Add(vSlider.Root);
            }
            panel.Children.Add(keys);
        }
        else BuildList(panel);

        // the bottom line: key hints, then the music folder and search
        var foot = UI.Columns(UI.Star, UI.Auto);
        foot.Margin = new Thickness(2, 8, 2, 0);
        if (PlayerLook.On("hints")) foot.Children.Add(UI.At(Mono("Alt+N next · Alt+B back · space play", 11, "text"), 0));
        var right = new StackPanel { Orientation = Orientation.Horizontal };
        var folder = Mono("folder", 11, "dim");
        folder.Cursor = Cursors.Hand; folder.Background = Brushes.Transparent; folder.Margin = new Thickness(0, 0, 14, 0);
        folder.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; PickFolder(); };
        right.Children.Add(folder);
        var find = Mono("/ Search", 11, "text");
        find.Cursor = Cursors.Hand; find.Background = Brushes.Transparent;
        find.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; OpenView(2); };
        right.Children.Add(find);
        foot.Children.Add(UI.At(right, 1));
        all.Children.Add(foot);
        ConsoleTick();
    }

    // Dragging the empty parts of the window moves it.
    void DragWindow(object sender, MouseButtonEventArgs e)
    {
        for (DependencyObject d = e.OriginalSource as DependencyObject; d != null && d != sender; d = VisualTreeHelper.GetParent(d))
        {
            var element = d as FrameworkElement;
            if (element != null && (element.Cursor == Cursors.Hand || element is TextBox || element is ScrollViewer)) return;
        }
        try { consoleWin.DragMove(); } catch (InvalidOperationException) { }
    }

    void OpenView(int view)
    {
        consoleView = view;
        if (view != 0 && !scanned) Scan();
        BuildConsole();
    }

    void BuildList(StackPanel rows)
    {
        if (consoleView == 2)
        {
            var box = new TextBox { Text = search, Background = Brushes.Transparent, Foreground = bText, CaretBrush = bAccent, BorderBrush = bAccent, FontFamily = new FontFamily(PlayerLook.Get("font")), Margin = new Thickness(0, 0, 0, 4) };
            box.Loaded += delegate { box.Focus(); Keyboard.Focus(box); box.CaretIndex = box.Text.Length; };
            box.TextChanged += delegate { search = box.Text; FillList(); };
            box.PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key != Key.Enter) return;
                e.Handled = true;
                var found = Matches();
                if (found.Count > 0) { PlayTrack(found[0]); OpenView(0); }
            };
            rows.Children.Add(box);
        }
        pList = new StackPanel();
        rows.Children.Add(new ScrollViewer { Height = consoleView == 2 ? 104 : 128, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = pList });
        FillList();
    }

    List<int> Matches()
    {
        var found = new List<int>();
        for (int i = 0; i < tracks.Count && found.Count < 200; i++)
            if (consoleView != 2 || Path.GetFileNameWithoutExtension(tracks[i]).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0) found.Add(i);
        return found;
    }

    void FillList()
    {
        pList.Children.Clear();
        foreach (int i in Matches())
        {
            int which = i;
            var row = Mono((i == track ? "> " : "  ") + (i + 1).ToString("000") + "  " + Path.GetFileNameWithoutExtension(tracks[i]), 12, i == track ? "accent" : "text");
            row.Cursor = Cursors.Hand;
            row.Background = Brushes.Transparent;
            row.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; PlayTrack(which); OpenView(0); };
            pList.Children.Add(row);
        }
        if (pList.Children.Count == 0) pList.Children.Add(Mono(tracks.Count == 0 ? "No songs yet. Press \"folder\" to pick your music." : "Nothing matches.", 12, "dim"));
    }

    // ---------------------------------------------------------------- your own music

    void PickFolder()
    {
        using (var dialog = new System.Windows.Forms.FolderBrowserDialog { Description = "Your music folder", SelectedPath = PlayerLook.Folder })
        {
            if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
            PlayerLook.Folder = dialog.SelectedPath;
            Custom.Save();
            Scan();
            consoleView = 1;
            BuildConsole();
        }
    }

    void Scan()
    {
        scanned = true;
        if (localOn) { local.Stop(); localOn = localPlaying = false; }    // its song is about to leave the list
        tracks.Clear();
        track = -1;
        var open = new Stack<string>();
        if (Directory.Exists(PlayerLook.Folder)) open.Push(PlayerLook.Folder);
        for (int visited = 0; open.Count > 0 && tracks.Count < 3000 && visited < 2000; visited++)
        {
            string dir = open.Pop();
            try
            {
                foreach (string f in Directory.GetFiles(dir))
                {
                    string x = Path.GetExtension(f).ToLowerInvariant();
                    if (x == ".mp3" || x == ".m4a" || x == ".wav" || x == ".wma" || x == ".flac" || x == ".aac") tracks.Add(f);
                }
                foreach (string d in Directory.GetDirectories(dir)) open.Push(d);
            }
            catch (Exception) { }    // folders Windows will not let us into
        }
        tracks.Sort(StringComparer.OrdinalIgnoreCase);
    }

    void PlayTrack(int i)
    {
        if (i < 0 || i >= tracks.Count) return;
        track = i;
        localOn = localPlaying = true;
        try { if (session != null && playing) { var pause = session.TryPauseAsync(); } } catch (Exception) { }
        local.Open(new Uri(tracks[i]));
        local.Play();
        localLyrics = new List<LyricLine>();
        try
        {
            string lrc = Path.ChangeExtension(tracks[i], ".lrc");
            if (File.Exists(lrc)) localLyrics = Lyrics.Parse(File.ReadAllText(lrc));
        }
        catch (Exception) { }
    }

    void Step(int by)
    {
        if (tracks.Count == 0) return;
        PlayTrack(localShuffle ? dice.Next(tracks.Count) : (track + by + tracks.Count) % tracks.Count);
    }

    // ---------------------------------------------------------------- controls (your folder, or the app that is playing)

    bool Can(Func<Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackControls, bool> ask)
    {
        try { return session != null && ask(session.GetPlaybackInfo().Controls); } catch (Exception) { return false; }
    }

    void Skip(int by) { if (localOn) Step(by); else MediaCommand(by < 0 ? 0 : 2); }

    void PlayPause()
    {
        if (!localOn) { MediaCommand(1); return; }
        localPlaying = !localPlaying;
        if (localPlaying) local.Play(); else local.Pause();
        ConsoleTick();
    }

    // Not every app can do everything: Spotify has shuffle and repeat, a browser tab with YouTube Music may not.
    bool IsSpotify() { try { return session != null && session.SourceAppUserModelId.IndexOf("spotify", StringComparison.OrdinalIgnoreCase) >= 0; } catch (Exception) { return false; } }

    void Note(string text) { consoleNote = text; consoleNoteUntil = DateTime.Now.AddSeconds(5); }

    // The app's own way, when Windows is not offered one.
    void OtherWay(byte letter, string what)
    {
        if (IsSpotify())
        {
            if (!AppKeys.PressInSpotify(letter)) Note("Open Spotify's window (not minimized) to change " + what);
            else Note("Sent " + what + " to Spotify; its window shows the state");
        }
        else Note("This app gives Windows no " + what + " control");
    }

    void ToggleShuffle()
    {
        if (localOn) localShuffle = !localShuffle;
        else if (Can(c => c.IsShuffleEnabled)) { var x = session.TryChangeShuffleActiveAsync(!(session.GetPlaybackInfo().IsShuffleActive ?? false)); }
        else OtherWay(0x53, "shuffle");    // Ctrl+S
        ConsoleTick();
    }

    void ToggleRepeat()
    {
        if (localOn) localRepeat = !localRepeat;
        else if (Can(c => c.IsRepeatEnabled))
        {
            bool on = (session.GetPlaybackInfo().AutoRepeatMode ?? Windows.Media.MediaPlaybackAutoRepeatMode.None) != Windows.Media.MediaPlaybackAutoRepeatMode.None;
            var x = session.TryChangeAutoRepeatModeAsync(on ? Windows.Media.MediaPlaybackAutoRepeatMode.None : Windows.Media.MediaPlaybackAutoRepeatMode.List);
        }
        else OtherWay(0x52, "repeat");    // Ctrl+R
        ConsoleTick();
    }

    void Seek(double part)
    {
        part = Math.Max(0, Math.Min(1, part));
        if (localOn) { if (local.NaturalDuration.HasTimeSpan) local.Position = TimeSpan.FromTicks((long)(local.NaturalDuration.TimeSpan.Ticks * part)); return; }
        TimeSpan pos, len;
        try { if (Can(c => c.IsPlaybackPositionEnabled) && SongPosition(out pos, out len)) { var x = session.TryChangePlaybackPositionAsync(session.GetTimelineProperties().StartTime.Ticks + (long)(len.Ticks * part)); } }
        catch (Exception) { }
    }

    // ---------------------------------------------------------------- refreshing

    // The line being sung, word by word. The lyrics only say when a line starts, so its words are spread over the
    // time until the next one, as in the notch. The word being sung glows.
    void PaintLyric()
    {
        if (pLyric == null || consoleView != 0) return;
        TimeSpan pos = TimeSpan.Zero, len;
        if (localOn) pos = local.Position;
        else SongPosition(out pos, out len);
        var lines = localOn ? localLyrics : lyricLines;
        int index = -1;
        while (index + 1 < lines.Count && lines[index + 1].Time <= pos.TotalSeconds + 0.2) index++;
        string line = index < 0 || lines[index].Text.Length == 0 ? "–" : lines[index].Text;
        string shown = index + "|" + line;
        if (shown != pLyricShown || pLyric != pLyricBuilt)
        {
            pLyricShown = shown; pLyricBuilt = pLyric;
            pLyric.Children.Clear();
            foreach (string word in line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var block = Mono(word, 12, "text");
                block.Margin = new Thickness(0, 1, 7, 1);
                pLyric.Children.Add(block);
            }
        }
        double duration = index >= 0 && index + 1 < lines.Count ? lines[index + 1].Time - lines[index].Time : 5;
        duration = Math.Max(1.0, Math.Min(9.0, duration)) * 0.85;
        double elapsed = index < 0 ? 0 : pos.TotalSeconds - lines[index].Time;
        double total = 0, before = 0;
        foreach (TextBlock block in pLyric.Children) total += block.Text.Length + 1;
        int current = -1;
        for (int k = 0; k < pLyric.Children.Count; k++)
        {
            if (before / total * duration <= elapsed) current = k;
            before += ((TextBlock)pLyric.Children[k]).Text.Length + 1;
        }
        for (int k = 0; k < pLyric.Children.Count; k++)
        {
            var block = (TextBlock)pLyric.Children[k];
            bool fill = Custom.WordFill && index >= 0;
            bool singing = fill && k == current;
            block.Foreground = singing ? bAccent : bText;
            block.Opacity = !fill || k <= current ? 1 : 0.4;
            if (!singing) block.Effect = null;
            else if (block.Effect == null) block.Effect = new DropShadowEffect { BlurRadius = 12, ShadowDepth = 0, Opacity = 1, Color = bAccent.Color };
        }
    }

    void ConsoleTick()
    {
        try { ConsoleTickCore(); } catch (Exception ex) { Store.Log("player: " + ex.Message); }
    }

    void ConsoleTickCore()
    {
        if (consoleWin == null || !consoleWin.IsVisible) return;
        // another app started playing while our song was paused: show that one again
        if (localOn && !localPlaying && playing) { local.Stop(); localOn = false; }

        ImageSource art = localOn ? null : artwork;
        if (art != coverShown)
        {
            coverShown = art;
            var bitmap = art as BitmapSource;
            haveCover = bitmap != null;
            if (haveCover) try { coverColour = AverageColor(bitmap); } catch (Exception) { haveCover = false; }
            ApplyConsoleColours(true);
        }
        if (consoleView != 0 || pTitle == null) return;

        bool on = localOn ? localPlaying : playing;
        pState.Text = on ? "▶ NOW PLAYING" : "■ STOPPED";
        pCount.Text = localOn ? (PlayerLook.On("counter") ? (track + 1).ToString("00") + "/" + tracks.Count : "") : string.IsNullOrEmpty(appName) ? "" : appName.ToLowerInvariant();
        string song = localOn ? Path.GetFileNameWithoutExtension(tracks[track]) : title;
        pTitle.Text = song == null ? "Nothing playing" : (localOn || string.IsNullOrEmpty(artist) ? song : song + " - " + artist);    // the song first, then the artist
        pTitleBox.Refresh();
        pArtist.Text = localOn ? "your music folder" : DateTime.Now < consoleNoteUntil ? consoleNote : "";
        pArtist.Visibility = pArtist.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        ((TextBlock)pPlay.Child).Text = on ? "||" : "▶";

        TimeSpan pos = TimeSpan.Zero, len = TimeSpan.Zero;
        if (localOn) { pos = local.Position; if (local.NaturalDuration.HasTimeSpan) len = local.NaturalDuration.TimeSpan; }
        else SongPosition(out pos, out len);
        double done = len.TotalSeconds >= 1 ? Math.Max(0, Math.Min(1, pos.TotalSeconds / len.TotalSeconds)) : 0;
        if (pSlider != null) SetSlider(pSlider, done);
        if (pBar != null)
        {
            const int cells = 48;
            int filled = (int)Math.Round(done * cells);
            bool blocks = PlayerLook.Get("progress") == "1";
            pBar.Text = new string(blocks ? '■' : '━', filled) + new string(blocks ? '□' : '─', cells - filled);
        }
        pTime.Text = len.TotalSeconds >= 1 ? Format(pos) + " / " + Format(len) : "";

        PaintLyric();

        bool shuffle = localShuffle, repeat = localRepeat, canShuffle = true, canRepeat = true;
        if (!localOn && session != null)
            try
            {
                var info = session.GetPlaybackInfo();
                shuffle = info.IsShuffleActive ?? false;
                repeat = (info.AutoRepeatMode ?? Windows.Media.MediaPlaybackAutoRepeatMode.None) != Windows.Media.MediaPlaybackAutoRepeatMode.None;
                canShuffle = info.Controls.IsShuffleEnabled;
                canRepeat = info.Controls.IsRepeatEnabled;
            }
            catch (Exception) { }
        Light(pShuffle, shuffle, bAccent, bDim);
        Light(pRepeat, repeat, bAccent, bDim);
        bool spotify = !localOn && IsSpotify();    // it has its own way: see OtherWay
        pShuffle.Opacity = canShuffle || spotify ? 1 : 0.3;    // otherwise this app does not offer it
        pRepeat.Opacity = canRepeat || spotify ? 1 : 0.3;
        if (volume.Available && vSlider != null) SetSlider(vSlider, volume.Level);

        if (art != pArtShown || pArt.Background == null)
        {
            pArtShown = art;
            var bitmap = art as BitmapSource;
            if (bitmap != null && PlayerLook.On("pixelart")) bitmap = new TransformedBitmap(bitmap, new ScaleTransform(24.0 / bitmap.PixelWidth, 24.0 / bitmap.PixelHeight));
            RenderOptions.SetBitmapScalingMode(pArt, PlayerLook.On("pixelart") ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
            pArt.Background = bitmap != null ? (Brush)new ImageBrush(bitmap) { Stretch = Stretch.UniformToFill } : bPanel;
            var note = Mono("♪", 30, "dim");
            note.HorizontalAlignment = HorizontalAlignment.Center;
            pArt.Child = bitmap != null ? null : note;
        }
    }
}
