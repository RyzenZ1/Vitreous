// Vitreous: the Tools tab (colour picker, screenshot, text extractor, calculator, notes, voice memo, quick launch)
// and the small programs behind it.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

// ============================================================================ calculator

static class Calc
{
    // Works out things like 12+3*(4-1)^2, sqrt(16) or 200*15%. Returns false while the text is not a sum yet.
    public static bool TryEval(string text, out double result)
    {
        result = 0;
        try
        {
            var p = new Parser(text.Replace('\u00D7', '*').Replace('\u00F7', '/').Replace('\u2212', '-'));
            result = p.Parse();
            return !double.IsNaN(result) && !double.IsInfinity(result);
        }
        catch (Exception) { return false; }
    }

    public static string Format(double v)
    {
        if (Math.Abs(v - Math.Round(v)) < 1e-9 && Math.Abs(v) < 1e15) return Math.Round(v).ToString("0", CultureInfo.InvariantCulture);
        string t = v.ToString("0.##########", CultureInfo.InvariantCulture);
        if (t.Length > 14) t = v.ToString("G10", CultureInfo.InvariantCulture);
        return t;
    }

    class Parser
    {
        readonly string s;
        int i;

        public Parser(string text) { s = text; }

        public double Parse()
        {
            double v = Expr();
            Skip();
            if (i < s.Length) throw new FormatException();
            return v;
        }

        void Skip() { while (i < s.Length && s[i] == ' ') i++; }

        bool Eat(char c)
        {
            Skip();
            if (i < s.Length && s[i] == c) { i++; return true; }
            return false;
        }

        double Expr()
        {
            double v = Term();
            while (true)
            {
                if (Eat('+')) v += Term();
                else if (Eat('-')) v -= Term();
                else return v;
            }
        }

        double Term()
        {
            double v = Power();
            while (true)
            {
                if (Eat('*')) v *= Power();
                else if (Eat('/')) v /= Power();
                else return v;
            }
        }

        double Power()
        {
            double b = Unary();
            if (Eat('^')) return Math.Pow(b, Power());
            return b;
        }

        double Unary()
        {
            if (Eat('-')) return -Unary();
            if (Eat('+')) return Unary();
            double v = Primary();
            while (Eat('%')) v /= 100;
            return v;
        }

        double Primary()
        {
            Skip();
            if (Eat('('))
            {
                double inner = Expr();
                Eat(')');    // a bracket left open is fine while typing
                return inner;
            }
            if (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.'))
            {
                int st = i;
                while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++;
                return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
            }
            if (i < s.Length && char.IsLetter(s[i]))
            {
                int st = i;
                while (i < s.Length && char.IsLetter(s[i])) i++;
                string name = s.Substring(st, i - st).ToLowerInvariant();
                if (name == "pi") return Math.PI;
                if (name == "e") return Math.E;
                if (!Eat('(')) throw new FormatException();
                double a = Expr();
                Eat(')');
                switch (name)
                {
                    case "sqrt": return Math.Sqrt(a);
                    case "sin": return Math.Sin(a * Math.PI / 180);
                    case "cos": return Math.Cos(a * Math.PI / 180);
                    case "tan": return Math.Tan(a * Math.PI / 180);
                    case "ln": return Math.Log(a);
                    case "log": return Math.Log10(a);
                    case "abs": return Math.Abs(a);
                }
            }
            throw new FormatException();
        }
    }
}

// ============================================================================ text from a picture

static class Ocr
{
    // Reads the text in a picture with the text recogniser that comes with Windows. Returns null if there is none to use.
    public static async Task<string> Read(BitmapSource image)
    {
        var engine = Windows.Media.Ocr.OcrEngine.TryCreateFromUserProfileLanguages();
        if (engine == null) return null;
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        var ms = new MemoryStream();
        encoder.Save(ms);
        ms.Position = 0;
        using (var stream = ms.AsRandomAccessStream())
        {
            var decoder = await Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(stream);
            using (var bitmap = await decoder.GetSoftwareBitmapAsync())
            {
                var result = await engine.RecognizeAsync(bitmap);
                return result.Text;
            }
        }
    }
}

// ============================================================================ voice memos

static class Memo
{
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    static extern int mciSendString(string command, StringBuilder ret, int retLength, IntPtr callback);

    public static bool Recording;
    static DateTime started;

    public static TimeSpan Elapsed { get { return Recording ? DateTime.Now - started : TimeSpan.Zero; } }

    public static string Folder
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Vitreous", "Voice memos"); }
    }

    static int Mci(string command) { return mciSendString(command, null, 0, IntPtr.Zero); }

    public static bool Start()
    {
        if (Recording) return true;
        Mci("close winultramemo");
        if (Mci("open new type waveaudio alias winultramemo") != 0) return false;
        Mci("set winultramemo time format ms");
        Mci("set winultramemo bitspersample 16");
        Mci("set winultramemo channels 1");
        Mci("set winultramemo samplespersec 44100");
        if (Mci("record winultramemo") != 0) { Mci("close winultramemo"); return false; }
        Recording = true;
        started = DateTime.Now;
        return true;
    }

    // Stops and saves. Returns the file, or null if it could not be saved.
    public static string Stop()
    {
        if (!Recording) return null;
        Recording = false;
        Mci("stop winultramemo");
        string file = null;
        try
        {
            Directory.CreateDirectory(Folder);
            file = Path.Combine(Folder, "memo-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".wav");
            if (Mci("save winultramemo \"" + file + "\"") != 0) file = null;
        }
        catch (Exception) { file = null; }
        Mci("close winultramemo");
        return file;
    }
}

// ============================================================================ quick launch

class LaunchItem { public string Name, Target, Args; }

static class Launcher
{
    public static List<LaunchItem> Items = Defaults();

    static string FilePath { get { return Path.Combine(Custom.DataFolder(), "launch.txt"); } }

    static string Sys(string file) { return Path.Combine(Environment.SystemDirectory, file); }

    public static List<LaunchItem> Defaults()
    {
        var l = new List<LaunchItem>();
        l.Add(new LaunchItem { Name = "Notepad", Target = Sys("notepad.exe"), Args = "" });
        l.Add(new LaunchItem { Name = "Calculator", Target = Sys("calc.exe"), Args = "" });
        l.Add(new LaunchItem { Name = "Paint", Target = Sys("mspaint.exe"), Args = "" });
        l.Add(new LaunchItem { Name = "Files", Target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), Args = "" });
        l.Add(new LaunchItem { Name = "Task Manager", Target = Sys("taskmgr.exe"), Args = "" });
        l.Add(new LaunchItem { Name = "Terminal", Target = Sys("cmd.exe"), Args = "" });
        l.Add(new LaunchItem { Name = "Settings", Target = "ms-settings:", Args = "" });
        l.Add(new LaunchItem { Name = "Snipping", Target = Sys("snippingtool.exe"), Args = "" });
        return l;
    }

    public static void Load()
    {
        var l = new List<LaunchItem>();
        try
        {
            if (File.Exists(FilePath))
            {
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    string[] p = line.Split('|');
                    if (p.Length >= 2 && p[0].Trim().Length > 0 && p[1].Trim().Length > 0)
                        l.Add(new LaunchItem { Name = p[0].Trim(), Target = p[1].Trim(), Args = p.Length > 2 ? p[2].Trim() : "" });
                }
            }
        }
        catch (Exception) { }
        Items = l.Count > 0 ? l : Defaults();
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Custom.DataFolder());
            var lines = new List<string>();
            foreach (var it in Items) lines.Add(it.Name.Replace('|', ' ') + "|" + it.Target + "|" + (it.Args ?? ""));
            File.WriteAllLines(FilePath, lines.ToArray());
        }
        catch (Exception) { }
    }

    public static void Start(LaunchItem it)
    {
        try { Process.Start(new ProcessStartInfo(it.Target, it.Args ?? "") { UseShellExecute = true }); }
        catch (Exception) { }
    }
}

// ============================================================================ taking a picture of the screen

static class Gdi
{
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hwnd);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleBitmap(IntPtr dc, int w, int h);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, int rop);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);

    // The whole desktop, all screens, as one picture. vx and vy are where its top left corner is on the desktop.
    public static BitmapSource Snapshot(out int vx, out int vy)
    {
        vx = GetSystemMetrics(76);
        vy = GetSystemMetrics(77);
        int w = GetSystemMetrics(78), h = GetSystemMetrics(79);
        IntPtr screen = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(screen), bmp = CreateCompatibleBitmap(screen, w, h);
        IntPtr old = SelectObject(mem, bmp);
        try
        {
            BitBlt(mem, 0, 0, w, h, screen, vx, vy, 0x00CC0020 | 0x40000000);    // SRCCOPY | CAPTUREBLT
            SelectObject(mem, old);
            var src = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(bmp, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            var conv = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0);
            int cw = conv.PixelWidth, ch = conv.PixelHeight;
            var buf = new byte[cw * 4 * ch];
            conv.CopyPixels(buf, cw * 4, 0);
            for (int i = 3; i < buf.Length; i += 4) buf[i] = 255;
            var shot = BitmapSource.Create(cw, ch, 96, 96, PixelFormats.Bgra32, null, buf, cw * 4);
            shot.Freeze();
            return shot;
        }
        finally { DeleteObject(bmp); DeleteDC(mem); ReleaseDC(IntPtr.Zero, screen); }
    }
}

// A full-screen picture of the desktop to choose from: drag out an area (screenshot, text extractor) or point at one spot (colour picker).
class ScreenOverlay : Window
{
    public enum Kind { Region, Point }

    public class Result
    {
        public bool Cancelled;
        public BitmapSource Image;
        public Color Color;
    }

    readonly Kind kind;
    readonly Action<Result> done;
    readonly BitmapSource snap;
    readonly byte[] pixels;
    readonly int snapW, snapH;
    readonly double sw, sh;
    readonly Canvas canvas = new Canvas();
    readonly Border dimTop = DimBox(), dimBottom = DimBox(), dimLeft = DimBox(), dimRight = DimBox();
    readonly Border box = new Border { BorderBrush = Brushes.White, BorderThickness = new Thickness(1.5), IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    readonly Border sizeTag = new Border { Background = new SolidColorBrush(Color.FromArgb(0xE0, 0x14, 0x14, 0x1A)), CornerRadius = new CornerRadius(8), Padding = new Thickness(8, 3, 8, 3), IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    readonly TextBlock sizeText = new TextBlock { Foreground = Brushes.White, FontSize = 12, FontWeight = FontWeights.SemiBold };
    StackPanel loupeHost;
    ImageBrush loupeBrush;
    TextBlock hexText;
    Border swatch;
    Point start;
    bool dragging, finished;

    static Border DimBox() { return new Border { Background = new SolidColorBrush(Color.FromArgb(0x90, 0, 0, 0)), IsHitTestVisible = false }; }

    public static void Run(Kind kind, double scale, Action<Result> done)
    {
        BitmapSource shot;
        int vx, vy;
        try { shot = Gdi.Snapshot(out vx, out vy); }
        catch (Exception) { done(new Result { Cancelled = true }); return; }
        var w = new ScreenOverlay(kind, scale, done, shot, vx, vy);
        w.Show();
        w.Activate();
        w.Focus();
    }

    ScreenOverlay(Kind kind, double scale, Action<Result> done, BitmapSource shot, int vx, int vy)
    {
        this.kind = kind;
        this.done = done;
        snap = shot;
        snapW = shot.PixelWidth;
        snapH = shot.PixelHeight;
        pixels = new byte[snapW * snapH * 4];
        shot.CopyPixels(pixels, snapW * 4, 0);

        // Sized in device-independent units (the scale is the island's, on the main screen).
        if (scale <= 0) scale = 1;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = vx / scale;
        Top = vy / scale;
        Width = snapW / scale;
        Height = snapH / scale;
        sw = Width;
        sh = Height;
        Background = Brushes.Black;
        Cursor = Cursors.Cross;

        var root = new Grid();
        root.Children.Add(new Image { Source = snap, Stretch = Stretch.Fill });
        root.Children.Add(canvas);
        Content = root;
        if (kind == Kind.Region) BuildRegion(); else BuildPoint();

        MouseMove += delegate(object s1, MouseEventArgs m) { Moved(m.GetPosition(this)); };
        MouseLeftButtonDown += delegate(object s2, MouseButtonEventArgs m) { Pressed(m.GetPosition(this)); };
        MouseLeftButtonUp += delegate(object s3, MouseButtonEventArgs m) { Released(m.GetPosition(this)); };
        MouseRightButtonDown += delegate { Finish(null, null); };
        KeyDown += delegate(object s4, KeyEventArgs k) { if (k.Key == Key.Escape) Finish(null, null); };
    }

    static void Place(FrameworkElement e, double x, double y, double w, double h)
    {
        Canvas.SetLeft(e, x);
        Canvas.SetTop(e, y);
        e.Width = Math.Max(0, w);
        e.Height = Math.Max(0, h);
    }

    void AddHint(string text)
    {
        var tag = new Border { Width = 330, Padding = new Thickness(12, 7, 12, 7), CornerRadius = new CornerRadius(14), Background = new SolidColorBrush(Color.FromArgb(0xE6, 0x14, 0x14, 0x1A)), IsHitTestVisible = false };
        tag.Child = new TextBlock { Text = text, Foreground = Brushes.White, FontSize = 13, FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Center };
        Canvas.SetLeft(tag, (sw - 330) / 2);
        Canvas.SetTop(tag, 28);
        canvas.Children.Add(tag);
    }

    void BuildRegion()
    {
        canvas.Children.Add(dimTop);
        canvas.Children.Add(dimBottom);
        canvas.Children.Add(dimLeft);
        canvas.Children.Add(dimRight);
        Place(dimTop, 0, 0, sw, sh);
        Place(dimBottom, 0, 0, 0, 0);
        Place(dimLeft, 0, 0, 0, 0);
        Place(dimRight, 0, 0, 0, 0);
        canvas.Children.Add(box);
        sizeTag.Child = sizeText;
        canvas.Children.Add(sizeTag);
        AddHint("Drag to choose an area.  Esc to cancel.");
    }

    void BuildPoint()
    {
        loupeBrush = new ImageBrush(snap) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, 15, 15), Stretch = Stretch.Fill };
        var lens = new Border { Width = 124, Height = 124, CornerRadius = new CornerRadius(62), Background = loupeBrush, BorderBrush = Brushes.White, BorderThickness = new Thickness(3) };
        RenderOptions.SetBitmapScalingMode(lens, BitmapScalingMode.NearestNeighbor);
        var centre = new Border { Width = 16, Height = 16, BorderBrush = Brushes.White, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(2), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
        var lensHost = new Grid { Width = 124, Height = 124 };
        lensHost.Children.Add(lens);
        lensHost.Children.Add(centre);
        swatch = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(8), BorderBrush = Brushes.White, BorderThickness = new Thickness(1.5), Margin = new Thickness(0, 0, 8, 0) };
        hexText = new TextBlock { Foreground = Brushes.White, FontSize = 13, FontWeight = FontWeights.SemiBold, FontFamily = new FontFamily("Consolas"), VerticalAlignment = VerticalAlignment.Center };
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(swatch);
        row.Children.Add(hexText);
        var tag = new Border { Child = row, Padding = new Thickness(10, 5, 12, 5), CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(Color.FromArgb(0xE6, 0x14, 0x14, 0x1A)), Margin = new Thickness(0, 6, 0, 0), HorizontalAlignment = HorizontalAlignment.Center };
        loupeHost = new StackPanel { IsHitTestVisible = false };
        loupeHost.Children.Add(lensHost);
        loupeHost.Children.Add(tag);
        canvas.Children.Add(loupeHost);
        AddHint("Click to pick a colour.  Esc to cancel.");
        Moved(new Point(sw / 2, sh / 2));
    }

    Color PixelAt(int px, int py)
    {
        px = Math.Max(0, Math.Min(snapW - 1, px));
        py = Math.Max(0, Math.Min(snapH - 1, py));
        int i = (py * snapW + px) * 4;
        return Color.FromRgb(pixels[i + 2], pixels[i + 1], pixels[i]);
    }

    int PxX(double x) { return (int)Math.Round(x * snapW / sw); }
    int PxY(double y) { return (int)Math.Round(y * snapH / sh); }

    void Moved(Point p)
    {
        if (kind == Kind.Point)
        {
            int px = Math.Max(0, Math.Min(snapW - 1, PxX(p.X))), py = Math.Max(0, Math.Min(snapH - 1, PxY(p.Y)));
            Color c = PixelAt(px, py);
            loupeBrush.Viewbox = new Rect(px - 7, py - 7, 15, 15);
            hexText.Text = "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
            swatch.Background = new SolidColorBrush(c);
            double x = p.X + 28, y = p.Y + 28;
            if (x + 140 > sw) x = p.X - 158;
            if (y + 170 > sh) y = p.Y - 200;
            Canvas.SetLeft(loupeHost, x);
            Canvas.SetTop(loupeHost, y);
        }
        else if (dragging)
        {
            ShowSelection(Selection(p));
        }
    }

    Rect Selection(Point p)
    {
        double x1 = Math.Max(0, Math.Min(sw, Math.Min(start.X, p.X))), y1 = Math.Max(0, Math.Min(sh, Math.Min(start.Y, p.Y)));
        double x2 = Math.Max(0, Math.Min(sw, Math.Max(start.X, p.X))), y2 = Math.Max(0, Math.Min(sh, Math.Max(start.Y, p.Y)));
        return new Rect(x1, y1, x2 - x1, y2 - y1);
    }

    void ShowSelection(Rect r)
    {
        Place(dimTop, 0, 0, sw, r.Top);
        Place(dimBottom, 0, r.Bottom, sw, sh - r.Bottom);
        Place(dimLeft, 0, r.Top, r.Left, r.Height);
        Place(dimRight, r.Right, r.Top, sw - r.Right, r.Height);
        Place(box, r.Left, r.Top, r.Width, r.Height);
        box.Visibility = Visibility.Visible;
        sizeText.Text = PxX(r.Width) + " x " + PxY(r.Height);
        sizeTag.Visibility = Visibility.Visible;
        Canvas.SetLeft(sizeTag, r.Left);
        Canvas.SetTop(sizeTag, r.Bottom + 8 > sh - 30 ? Math.Max(0, r.Top - 32) : r.Bottom + 8);
    }

    void Pressed(Point p)
    {
        if (kind == Kind.Point)
        {
            int px = Math.Max(0, Math.Min(snapW - 1, PxX(p.X))), py = Math.Max(0, Math.Min(snapH - 1, PxY(p.Y)));
            Finish(null, PixelAt(px, py));
            return;
        }
        start = p;
        dragging = true;
        CaptureMouse();
    }

    void Released(Point p)
    {
        if (kind != Kind.Region || !dragging) return;
        dragging = false;
        ReleaseMouseCapture();
        Rect r = Selection(p);
        int x = PxX(r.X), y = PxY(r.Y), w = PxX(r.Width), h = PxY(r.Height);
        x = Math.Max(0, Math.Min(snapW - 1, x));
        y = Math.Max(0, Math.Min(snapH - 1, y));
        w = Math.Min(w, snapW - x);
        h = Math.Min(h, snapH - y);
        if (w < 6 || h < 6) { Finish(null, null); return; }
        var cropped = new CroppedBitmap(snap, new Int32Rect(x, y, w, h));
        cropped.Freeze();
        Finish(cropped, null);
    }

    void Finish(BitmapSource image, Color? color)
    {
        if (finished) return;
        finished = true;
        var result = new Result { Cancelled = image == null && !color.HasValue, Image = image };
        if (color.HasValue) result.Color = color.Value;
        Close();
        Dispatcher.BeginInvoke(new Action(delegate { done(result); }));
    }
}

// ============================================================================ notes

class NoteWindow : Window
{
    static NoteWindow current;
    readonly TextBox box = new TextBox();
    readonly DispatcherTimer saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
    readonly TextBlock footer = new TextBlock();

    static string FilePath { get { return Path.Combine(Custom.DataFolder(), "notes.txt"); } }

    public static void Open()
    {
        if (current != null) { current.Activate(); current.box.Focus(); return; }
        current = new NoteWindow();
        current.Show();
        current.Activate();
        current.box.Focus();
        current.box.CaretIndex = current.box.Text.Length;
    }

    NoteWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        Topmost = true;
        Width = 400;
        Height = 340;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = (SystemParameters.PrimaryScreenWidth - Width) / 2;
        Top = 64;
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");

        var frame = new Border { Margin = new Thickness(8), CornerRadius = new CornerRadius(22), Background = new SolidColorBrush(Color.FromArgb(0xF4, 0x1A, 0x1A, 0x22)), BorderBrush = new SolidColorBrush(Color.FromArgb(0x40, 255, 255, 255)), BorderThickness = new Thickness(1) };
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var head = new Grid { Background = Brushes.Transparent, Margin = new Thickness(18, 14, 12, 4) };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.Children.Add(new TextBlock { Text = "Notes", Foreground = Brushes.White, FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        var close = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = new SolidColorBrush(Color.FromArgb(0x22, 255, 255, 255)), Cursor = Cursors.Hand, Child = new TextBlock { Text = "\u2715", Foreground = Brushes.White, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        close.MouseLeftButtonUp += delegate { Close(); };
        Grid.SetColumn(close, 1);
        head.Children.Add(close);
        head.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (e.OriginalSource != close && e.ButtonState == MouseButtonState.Pressed) { try { DragMove(); } catch (Exception) { } } };
        Grid.SetRow(head, 0);
        grid.Children.Add(head);

        box.AcceptsReturn = true;
        box.AcceptsTab = true;
        box.TextWrapping = TextWrapping.Wrap;
        box.Background = Brushes.Transparent;
        box.Foreground = new SolidColorBrush(Color.FromRgb(0xF2, 0xF2, 0xF5));
        box.CaretBrush = Brushes.White;
        box.BorderThickness = new Thickness(0);
        box.FontSize = 14;
        box.Padding = new Thickness(16, 6, 12, 6);
        box.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        try { if (File.Exists(FilePath)) box.Text = File.ReadAllText(FilePath); } catch (Exception) { }
        Grid.SetRow(box, 1);
        grid.Children.Add(box);

        footer.Foreground = new SolidColorBrush(Color.FromRgb(0x9A, 0x9A, 0xA8));
        footer.FontSize = 11;
        footer.Margin = new Thickness(18, 4, 18, 12);
        Grid.SetRow(footer, 2);
        grid.Children.Add(footer);
        frame.Child = grid;
        Content = frame;
        UpdateFooter(false);

        saveTimer.Tick += delegate { saveTimer.Stop(); Save(); UpdateFooter(true); };
        box.TextChanged += delegate { UpdateFooter(false); saveTimer.Stop(); saveTimer.Start(); };
        KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) Close(); };
        Closed += delegate { saveTimer.Stop(); Save(); current = null; };
    }

    void UpdateFooter(bool saved)
    {
        footer.Text = box.Text.Length + " characters" + (saved ? "   Saved" : "   Saves by itself");
    }

    void Save()
    {
        try
        {
            Directory.CreateDirectory(Custom.DataFolder());
            File.WriteAllText(FilePath, box.Text);
        }
        catch (Exception) { }
    }
}

// ============================================================================ the Tools tab

partial class Island
{
    Grid toolsGrid, calcPanel, launchPanel;
    TextBlock memoLabel, awakeLabel, calcExprText, calcResultText;
    WrapPanel launchWrap;
    string calcExpr = "";

    Border ToolTile(string glyph, string label, Action click, out TextBlock labelBlock)
    {
        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        var icon = UI.Icon(glyph, 22, UI.Fg);
        icon.HorizontalAlignment = HorizontalAlignment.Center;
        labelBlock = UI.Text(label, 11.5, UI.Fg, FontWeights.SemiBold);
        labelBlock.HorizontalAlignment = HorizontalAlignment.Center;
        labelBlock.TextAlignment = TextAlignment.Center;
        labelBlock.Margin = new Thickness(0, 8, 0, 0);
        col.Children.Add(icon);
        col.Children.Add(labelBlock);
        var b = UI.Button(col, 0, 0, 18, UI.Card, click);
        b.Margin = new Thickness(4);
        b.BorderBrush = UI.Rim;
        b.BorderThickness = new Thickness(1);
        return b;
    }

    Grid BuildTools()
    {
        var page = new Grid();
        toolsGrid = new Grid();
        var tiles = new System.Windows.Controls.Primitives.UniformGrid { Columns = 4, Rows = 2 };
        TextBlock unused;
        tiles.Children.Add(ToolTile("\uEF3C", "Colour picker", delegate { RunColourPicker(); }, out unused));
        tiles.Children.Add(ToolTile("\uE722", "Screenshot", delegate { RunScreenshot(); }, out unused));
        tiles.Children.Add(ToolTile("\uE8D2", "Text extractor", delegate { RunTextExtractor(); }, out unused));
        tiles.Children.Add(ToolTile("\uE8EF", "Calculator", delegate { ShowToolsView(1); }, out unused));
        tiles.Children.Add(ToolTile("\uE70F", "Notes", delegate { NoteWindow.Open(); Collapse(); }, out unused));
        tiles.Children.Add(ToolTile("\uE720", "Voice memo", delegate { ToggleMemo(); }, out memoLabel));
        tiles.Children.Add(ToolTile("\uE945", "Quick launch", delegate { ShowToolsView(2); }, out unused));
        tiles.Children.Add(ToolTile("\u2615", "Keep awake", delegate { ToggleAwake(); RefreshToolLabels(); }, out awakeLabel));
        toolsGrid.Children.Add(tiles);
        page.Children.Add(toolsGrid);
        page.Children.Add(BuildCalc());
        page.Children.Add(BuildLaunch());
        ShowToolsView(0);
        return page;
    }

    void ShowToolsView(int view)
    {
        if (toolsGrid == null) return;
        toolsGrid.Visibility = view == 0 ? Visibility.Visible : Visibility.Collapsed;
        calcPanel.Visibility = view == 1 ? Visibility.Visible : Visibility.Collapsed;
        launchPanel.Visibility = view == 2 ? Visibility.Visible : Visibility.Collapsed;
        if (view == 0) RefreshToolLabels();
        if (view == 2) RebuildLaunch();
        if (view == 1) CalcShow();
    }

    void RefreshToolLabels()
    {
        if (awakeLabel != null) awakeLabel.Text = awake ? "Awake: on" : "Keep awake";
        if (memoLabel != null) memoLabel.Text = Memo.Recording ? Format(Memo.Elapsed) + "  Stop" : "Voice memo";
    }

    // A short pop-up from the island for the result of a tool.
    void ToolPopup(string glyph, Brush color, string text, string value, int ms)
    {
        var p = MakePopup(glyph, color, text, false);
        p.Value.Text = value;
        ShowPopupExact(p.Root, 320, PopH, ms, true);
    }

    // Hides the island, takes a picture of the screen, lets the person choose from it, and brings the island back.
    void RunPicker(ScreenOverlay.Kind kind, Action<ScreenOverlay.Result> done)
    {
        if (mode == Mode.Expanded) Collapse();
        var source = PresentationSource.FromVisual(this);
        double scale = source != null ? source.CompositionTarget.TransformToDevice.M11 : 1.0;
        Hide();
        Later(220, delegate
        {
            ScreenOverlay.Run(kind, scale, delegate(ScreenOverlay.Result r)
            {
                Show();
                done(r);
            });
        });
    }

    void RunColourPicker()
    {
        RunPicker(ScreenOverlay.Kind.Point, delegate(ScreenOverlay.Result r)
        {
            if (r.Cancelled) return;
            string hex = "#" + r.Color.R.ToString("X2") + r.Color.G.ToString("X2") + r.Color.B.ToString("X2");
            try { Clipboard.SetText(hex); } catch (Exception) { }
            ToolPopup("\uEF3C", new SolidColorBrush(r.Color), "Colour copied", hex, 3500);
        });
    }

    void RunScreenshot()
    {
        RunPicker(ScreenOverlay.Kind.Region, delegate(ScreenOverlay.Result r)
        {
            if (r.Cancelled) return;
            try { Clipboard.SetImage(r.Image); } catch (Exception) { }
            bool saved = false;
            if (Custom.SaveShots)
            {
                try
                {
                    string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Vitreous");
                    Directory.CreateDirectory(dir);
                    string file = Path.Combine(dir, "screenshot-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".png");
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(r.Image));
                    using (var fs = File.Create(file)) encoder.Save(fs);
                    saved = true;
                }
                catch (Exception) { }
            }
            ToolPopup("\uE722", UI.Fg, saved ? "Screenshot saved and copied" : "Screenshot copied", "", 3500);
        });
    }

    void RunTextExtractor()
    {
        RunPicker(ScreenOverlay.Kind.Region, delegate(ScreenOverlay.Result r)
        {
            if (r.Cancelled) return;
            ReadText(r.Image);
        });
    }

    async void ReadText(BitmapSource image)
    {
        ToolPopup("\uE8D2", UI.Fg, "Reading the text...", "", 4000);
        string text = null;
        try { text = await Ocr.Read(image); }
        catch (Exception) { text = null; }
        if (string.IsNullOrWhiteSpace(text))
        {
            ToolPopup("\uE8D2", UI.Orange, "No text found", "", 3000);
            return;
        }
        text = text.Trim();
        try { Clipboard.SetText(text); } catch (Exception) { }
        int words = text.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length;
        ToolPopup("\uE8D2", UI.Green, "Text copied", words + (words == 1 ? " word" : " words"), 3500);
    }

    void ToggleMemo()
    {
        if (Memo.Recording)
        {
            TimeSpan length = Memo.Elapsed;
            string file = Memo.Stop();
            UpdateCollapsed();
            RefreshToolLabels();
            UpdateTickRate();
            ToolPopup("\uE720", file != null ? UI.Green : UI.Orange, file != null ? "Voice memo saved" : "Could not save it", file != null ? Format(length) : "", 3500);
            return;
        }
        if (!Memo.Start())
        {
            ToolPopup("\uE720", UI.Orange, "No microphone found", "", 3500);
            return;
        }
        UpdateCollapsed();
        RefreshToolLabels();
        UpdateTickRate();
    }

    // ---- calculator

    Grid BuildCalc()
    {
        calcPanel = new Grid { Visibility = Visibility.Collapsed };
        calcPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(168) });
        calcPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 12, 0) };
        left.Children.Add(UI.CapsuleText("Tools", 64, 26, delegate { ShowToolsView(0); }));
        ((FrameworkElement)left.Children[0]).HorizontalAlignment = HorizontalAlignment.Left;
        calcExprText = UI.Text(" ", 13, UI.Dim, FontWeights.Normal);
        calcExprText.HorizontalAlignment = HorizontalAlignment.Right;
        calcExprText.TextAlignment = TextAlignment.Right;
        calcExprText.Margin = new Thickness(0, 22, 0, 0);
        calcResultText = UI.Text("0", 30, UI.Fg, FontWeights.SemiBold);
        calcResultText.HorizontalAlignment = HorizontalAlignment.Right;
        calcResultText.TextAlignment = TextAlignment.Right;
        left.Children.Add(calcExprText);
        left.Children.Add(calcResultText);
        calcPanel.Children.Add(left);

        var pad = new System.Windows.Controls.Primitives.UniformGrid { Columns = 4, Rows = 5 };
        string[] keys = { "C", "\u232B", "%", "\u00F7", "7", "8", "9", "\u00D7", "4", "5", "6", "\u2212", "1", "2", "3", "+", "(", "0", ".", "=" };
        foreach (string key in keys)
        {
            string k = key;
            bool op = k == "\u00F7" || k == "\u00D7" || k == "\u2212" || k == "+" || k == "=";
            var label = UI.Text(k, 16, op && k == "=" ? Brushes.Black : UI.Fg, FontWeights.SemiBold);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            var b = UI.Button(label, 0, 0, 12, k == "=" ? Plus.Accent : (op ? UI.CapsuleFill : UI.Card), delegate { CalcPress(k); });
            b.Margin = new Thickness(3);
            b.BorderBrush = UI.Rim;
            b.BorderThickness = new Thickness(1);
            pad.Children.Add(b);
        }
        Grid.SetColumn(pad, 1);
        calcPanel.Children.Add(pad);
        return calcPanel;
    }

    void CalcPress(string key)
    {
        switch (key)
        {
            case "C": calcExpr = ""; break;
            case "\u232B": if (calcExpr.Length > 0) calcExpr = calcExpr.Substring(0, calcExpr.Length - 1); break;
            case "=":
                double v;
                if (Calc.TryEval(calcExpr, out v)) calcExpr = Calc.Format(v);
                break;
            default:
                if (calcExpr.Length < 40) calcExpr += key;
                break;
        }
        CalcShow();
    }

    void CalcShow()
    {
        if (calcExprText == null) return;
        calcExprText.Text = calcExpr.Length == 0 ? " " : calcExpr;
        double v;
        calcResultText.Text = calcExpr.Length > 0 && Calc.TryEval(calcExpr, out v) ? Calc.Format(v) : (calcExpr.Length == 0 ? "0" : "...");
    }

    // ---- quick launch

    Grid BuildLaunch()
    {
        launchPanel = new Grid { Visibility = Visibility.Collapsed };
        launchPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        launchPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(4, 0, 0, 6) };
        head.Children.Add(UI.CapsuleText("Tools", 64, 26, delegate { ShowToolsView(0); }));
        var hint = UI.Text("Quick launch. Add your own apps in Customize > Tools.", 12, UI.Dim, FontWeights.Normal);
        hint.Margin = new Thickness(12, 0, 0, 0);
        head.Children.Add(hint);
        launchPanel.Children.Add(head);
        launchWrap = new WrapPanel { Margin = new Thickness(0, 4, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        Grid.SetRow(launchWrap, 1);
        launchPanel.Children.Add(launchWrap);
        return launchPanel;
    }

    void RebuildLaunch()
    {
        if (launchWrap == null) return;
        Launcher.Load();
        launchWrap.Children.Clear();
        int shown = 0;
        foreach (var item in Launcher.Items)
        {
            if (shown++ >= 16) break;
            LaunchItem it = item;
            var col = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            ImageSource icon = null;
            try { if (File.Exists(it.Target)) icon = FileIcon(it.Target); } catch (Exception) { }
            if (icon != null) col.Children.Add(new Image { Source = icon, Width = 28, Height = 28 });
            else
            {
                var letter = UI.Text(it.Name.Substring(0, 1).ToUpperInvariant(), 15, UI.Fg, FontWeights.Bold);
                letter.HorizontalAlignment = HorizontalAlignment.Center;
                col.Children.Add(new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(8), Background = UI.CapsuleFill, Child = letter });
            }
            var name = UI.Text(it.Name, 10.5, UI.Fg, FontWeights.SemiBold);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            name.Margin = new Thickness(0, 6, 0, 0);
            col.Children.Add(name);
            var b = UI.Button(col, 108, 74, 16, UI.Card, delegate { Launcher.Start(it); Collapse(); });
            b.Margin = new Thickness(3);
            b.BorderBrush = UI.Rim;
            b.BorderThickness = new Thickness(1);
            launchWrap.Children.Add(b);
        }
    }
}

// ============================================================================ settings inside the island

// A small on/off switch for the settings in the island.
class GlassToggle : Grid
{
    readonly Border track = new Border { Width = 42, Height = 24, CornerRadius = new CornerRadius(12) };
    readonly Border knob = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(10), Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 0, 0) };
    readonly TranslateTransform shift = new TranslateTransform();
    bool on;
    public event Action<bool> Changed;

    public GlassToggle(bool value)
    {
        Width = 42;
        Height = 24;
        Cursor = Cursors.Hand;
        Background = Brushes.Transparent;
        knob.RenderTransform = shift;
        Children.Add(track);
        Children.Add(knob);
        on = value;
        Paint(false);
        MouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs args) { Checked = !on; args.Handled = true; };
    }

    public bool Checked
    {
        get { return on; }
        set
        {
            if (on == value) return;
            on = value;
            Paint(true);
            if (Changed != null) Changed(on);
        }
    }

    void Paint(bool animate)
    {
        track.Background = on ? Plus.Accent : UI.B("#4DFFFFFF");
        double x = on ? 18 : 0;
        if (animate)
            shift.BeginAnimation(TranslateTransform.XProperty, new System.Windows.Media.Animation.DoubleAnimation(x, TimeSpan.FromMilliseconds(220)) { EasingFunction = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut } });
        else
        {
            shift.BeginAnimation(TranslateTransform.XProperty, null);
            shift.X = x;
        }
    }
}

// A slider for the settings in the island: drag anywhere along it.
class GlassSlider : Grid
{
    readonly double min, max;
    readonly Border track = new Border { Height = 5, CornerRadius = new CornerRadius(2.5), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 8, 0) };
    readonly Border fill = new Border { Height = 5, CornerRadius = new CornerRadius(2.5), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
    readonly Border thumb = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(8), Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
    readonly TranslateTransform move = new TranslateTransform();
    double val;
    bool dragging;
    public event Action<double> Changed;

    public GlassSlider(double min, double max, double value)
    {
        this.min = min;
        this.max = max;
        val = Math.Max(min, Math.Min(max, value));
        Height = 22;
        Cursor = Cursors.Hand;
        Background = Brushes.Transparent;
        track.Background = UI.B("#33FFFFFF");
        fill.Background = Plus.Accent;
        thumb.RenderTransform = move;
        Children.Add(track);
        Children.Add(fill);
        Children.Add(thumb);
        SizeChanged += delegate { Place(); };
        MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs args) { CaptureMouse(); dragging = true; From(args.GetPosition(this).X); args.Handled = true; };
        MouseMove += delegate(object sender, MouseEventArgs args) { if (dragging) From(args.GetPosition(this).X); };
        MouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs args) { dragging = false; ReleaseMouseCapture(); args.Handled = true; };
    }

    void From(double x)
    {
        double f = (x - 8) / Math.Max(1, ActualWidth - 16);
        double v = Math.Round(min + Math.Max(0, Math.Min(1, f)) * (max - min));
        if (v == val) return;
        val = v;
        Place();
        if (Changed != null) Changed(val);
    }

    void Place()
    {
        double w = Math.Max(0, ActualWidth - 16);
        double x = max > min ? (val - min) / (max - min) * w : 0;
        fill.Width = x + 8;
        move.X = x;
    }
}

partial class Island
{
    Grid settingsPage;
    StackPanel settingsStack;
    Border gearBtn;
    bool inSettings;
    DispatcherTimer settingsApply;
    readonly List<Border> pillDots = new List<Border>();

    Grid BuildSettingsPage()
    {
        settingsPage = new Grid { Visibility = Visibility.Collapsed };
        settingsPage.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        settingsPage.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var head = UI.Columns(UI.Star, UI.Auto);
        head.Margin = new Thickness(2, 0, 0, 0);
        head.Children.Add(UI.At(UI.Text("Settings", 15, UI.Fg, FontWeights.SemiBold), 0));
        head.Children.Add(UI.At(UI.CapsuleText("More options", 96, 26, delegate { Collapse(); Vitreous.App.OpenCustomize(); }), 1));
        settingsPage.Children.Add(head);

        settingsStack = new StackPanel { Margin = new Thickness(2, 0, 16, 18) };
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = settingsStack, Margin = new Thickness(0, 6, 0, 0) };
        var fade = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        fade.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 0));
        fade.GradientStops.Add(new GradientStop(Color.FromArgb(255, 0, 0, 0), 0.05));
        fade.GradientStops.Add(new GradientStop(Color.FromArgb(255, 0, 0, 0), 0.9));
        fade.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 1));
        fade.Freeze();
        scroll.OpacityMask = fade;
        Grid.SetRow(scroll, 1);
        settingsPage.Children.Add(scroll);
        return settingsPage;
    }

    void ToggleSettingsView()
    {
        if (inSettings) { SelectTab(tab); return; }
        if (settingsPage == null) return;
        inSettings = true;
        foreach (var p in pages) p.Visibility = Visibility.Collapsed;
        try { BuildSettingsRows(); }
        catch (Exception ex)
        {
            Store.Log("settings page: " + ex.Message);
            settingsStack.Children.Clear();
            settingsStack.Children.Add(UI.Text("The settings could not be built: " + ex.Message, 12, UI.Dim, FontWeights.Normal));
        }
        settingsPage.Visibility = Visibility.Visible;
        settingsPage.Opacity = 0;
        settingsPage.BeginAnimation(OpacityProperty, Anim(1, 220, new CubicEase { EasingMode = EasingMode.EaseOut }, 0));
        tabPill.BeginAnimation(OpacityProperty, Anim(0, 160, new CubicEase { EasingMode = EasingMode.EaseOut }, 0));
        gearBtn.Background = UI.GlassFill(Plus.AccentColor, 0x90);
    }

    // Back from the settings to the tabs.
    void LeaveSettings()
    {
        if (!inSettings) return;
        inSettings = false;
        settingsPage.Visibility = Visibility.Collapsed;
        tabPill.BeginAnimation(OpacityProperty, Anim(1, 200, new CubicEase { EasingMode = EasingMode.EaseOut }, 0));
        gearBtn.Background = UI.CapsuleFill;
    }

    // Changes made here are used straight away and saved a moment later.
    void SettingsTouched()
    {
        if (settingsApply == null) settingsApply = MakeTimer(100, delegate { settingsApply.Stop(); Custom.Save(); StyleChanged(); });
        if (!settingsApply.IsEnabled) settingsApply.Start();
    }

    void SSection(string text)
    {
        var t = UI.Text(text.ToUpperInvariant(), 10.5, UI.Dim, FontWeights.SemiBold);
        t.Margin = new Thickness(0, settingsStack.Children.Count == 0 ? 2 : 18, 0, 0);
        settingsStack.Children.Add(t);
    }

    void SToggle(string text, Func<bool> get, Action<bool> set)
    {
        var row = UI.Columns(UI.Star, UI.Auto);
        row.Margin = new Thickness(0, 9, 0, 0);
        var label = UI.Text(text, 12.5, UI.Fg, FontWeights.Normal);
        label.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(UI.At(label, 0));
        var toggle = new GlassToggle(get());
        toggle.Changed += delegate(bool v) { set(v); SettingsTouched(); };
        row.Children.Add(UI.At(toggle, 1));
        settingsStack.Children.Add(row);
    }

    void SSlider(string text, int min, int max, Func<int> get, Action<int> set, Func<int, string> format)
    {
        var head = UI.Columns(UI.Star, UI.Auto);
        head.Margin = new Thickness(0, 11, 0, 0);
        head.Children.Add(UI.At(UI.Text(text, 12.5, UI.Fg, FontWeights.Normal), 0));
        var value = UI.Text(format(get()), 11.5, UI.Dim, FontWeights.Normal);
        head.Children.Add(UI.At(value, 1));
        settingsStack.Children.Add(head);
        var slider = new GlassSlider(min, max, get());
        slider.Margin = new Thickness(-8, 2, -8, 0);
        slider.Changed += delegate(double v) { int i = (int)Math.Round(v); set(i); value.Text = format(i); SettingsTouched(); };
        settingsStack.Children.Add(slider);
    }

    void PaintPillDots()
    {
        for (int i = 0; i < pillDots.Count; i++)
        {
            bool selected = Custom.NotchSolid < 0 && Custom.BaseRgb == Custom.PillBase[i] && Custom.EdgeRgb == Custom.PillEdge[i];
            pillDots[i].BorderBrush = new SolidColorBrush(selected ? Colors.White : Color.FromArgb(0x90, Custom.Wpf(Custom.PillEdge[i]).R, Custom.Wpf(Custom.PillEdge[i]).G, Custom.Wpf(Custom.PillEdge[i]).B));
            pillDots[i].BorderThickness = new Thickness(selected ? 2.5 : 1.5);
        }
    }

    // A label and a row of flat colours; the first chip turns the flat colour off.
    void SolidChips(string title, string none, Func<int> get, Action<int> set)
    {
        var label = UI.Text(title, 12.5, UI.Fg, FontWeights.Normal);
        label.Margin = new Thickness(0, 10, 0, 6);
        settingsStack.Children.Add(label);
        var wrap = new WrapPanel();
        var chip = UI.CapsuleText(none, 86, 26, delegate { set(-1); SettingsTouched(); BuildSettingsRows(); });
        chip.Margin = new Thickness(0, 0, 9, 6);
        wrap.Children.Add(chip);
        for (int i = 0; i < Custom.SolidNames.Length; i++)
        {
            int which = i;
            bool selected = get() == Custom.SolidColours[i];
            var dot = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Margin = new Thickness(0, 0, 7, 6), Cursor = Cursors.Hand, ToolTip = Custom.SolidNames[i], Background = new SolidColorBrush(Custom.Wpf(Custom.SolidColours[i])), BorderBrush = new SolidColorBrush(selected ? Colors.White : Color.FromArgb(0x60, 255, 255, 255)), BorderThickness = new Thickness(selected ? 2.5 : 1) };
            dot.MouseLeftButtonUp += delegate { set(Custom.SolidColours[which]); SettingsTouched(); BuildSettingsRows(); };
            wrap.Children.Add(dot);
        }
        settingsStack.Children.Add(wrap);
    }

    void BuildSettingsRows()
    {
        settingsStack.Children.Clear();
        pillDots.Clear();

        SSection("Pill");
        SolidChips("Solid pill colour (shows when the island is closed)", "Off", () => Custom.NotchSolid, v => Custom.NotchSolid = v);
        var styles = UI.Text("Or a shaded pill style", 12.5, UI.Fg, FontWeights.Normal);
        styles.Margin = new Thickness(0, 6, 0, 0);
        settingsStack.Children.Add(styles);
        var wrap = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        for (int i = 0; i < Custom.PillNames.Length; i++)
        {
            int which = i;
            var dot = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Margin = new Thickness(0, 0, 9, 6), Background = new SolidColorBrush(Custom.Wpf(Custom.PillBase[i])), Cursor = Cursors.Hand, ToolTip = Custom.PillNames[i] };
            dot.MouseLeftButtonUp += delegate { Custom.ApplyPillStyle(which); SettingsTouched(); BuildSettingsRows(); };
            pillDots.Add(dot);
            wrap.Children.Add(dot);
        }
        settingsStack.Children.Add(wrap);
        PaintPillDots();
        SToggle("Album colour while music plays", () => Custom.PillAlbum, v => Custom.PillAlbum = v);
        SToggle("Glint when the mouse touches it", () => Custom.PillGlint, v => Custom.PillGlint = v);
        SToggle("Notch: flat on top, attached to the screen", () => Custom.Notch, v => Custom.Notch = v);
        var idleChips = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        string[] idleNames = { "RAM and CPU", "Time", "Thin line", "Eyes only" };
        for (int i = 0; i < idleNames.Length; i++)
        {
            int which = i;
            var chip = UI.CapsuleText(idleNames[i], 86, 26, delegate { Custom.IdleLook = which; SettingsTouched(); });
            chip.Margin = new Thickness(0, 0, 6, 6);
            idleChips.Children.Add(chip);
        }
        settingsStack.Children.Add(idleChips);
        SToggle("Show RAM and CPU while charging (not the battery)", () => Custom.ChargeStats, v => Custom.ChargeStats = v);
        SToggle("Eyes that follow the mouse", () => Custom.Eyes, v => Custom.Eyes = v);
        SSlider("How far they look", 0, 100, () => Custom.EyeFollow, v => Custom.EyeFollow = v, v => v + "");
        SToggle("Eyes blink", () => Custom.EyeBlink, v => Custom.EyeBlink = v);

        SSection("Glass");
        SolidChips("Solid menu colour", "Off (glass)", () => Custom.MenuSolid, v => Custom.MenuSolid = v);
        var looks = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        string[] names = { "Default", "Clear", "Frosted", "Dark", "Vivid" };
        for (int i = 0; i < names.Length; i++)
        {
            int which = i;
            var chip = UI.CapsuleText(names[i], 62, 26, delegate { Custom.ApplyPreset(which); SettingsTouched(); BuildSettingsRows(); });
            chip.Margin = new Thickness(0, 0, 6, 6);
            looks.Children.Add(chip);
        }
        settingsStack.Children.Add(looks);
        SSlider("Glass tint", 0, 100, () => Custom.Density, v => Custom.Density = v, v => v + "");
        SSlider("Blur", 0, 100, () => Custom.Blur, v => Custom.Blur = v, v => v + "");
        SSlider("Lens", 0, 100, () => Custom.Lens, v => Custom.Lens = v, v => v + "");
        SSlider("Edge shine", 0, 100, () => Custom.Shine, v => Custom.Shine = v, v => v + "");
        SSlider("Coloured glow", 0, 100, () => Custom.Glow, v => Custom.Glow = v, v => v + "");
        SSlider("Corner roundness", 14, 48, () => Custom.Corner, v => Custom.Corner = v, v => v + " px");
        SToggle("Adapt to my wallpaper", () => Custom.Adaptive, v => Custom.Adaptive = v);
        SToggle("Frosted glass", () => Vitreous.App.Options.FrostedGlass, v => Vitreous.App.SetFrostedGlass(v));
        SToggle("Lit edge on the Code tab buttons", () => Custom.TileEdge, v => Custom.TileEdge = v);

        SSection("Security alerts");
        SToggle("Clipboard guard (keys, tokens, passwords)", () => Custom.GuardClip, v => Custom.GuardClip = v);
        SToggle("Clear a guarded copy after 30 seconds", () => Custom.GuardClear, v => Custom.GuardClear = v);
        SToggle("Network alerts (VPN, Wi-Fi, offline)", () => Custom.NetAlerts, v => Custom.NetAlerts = v);
        SToggle("USB drive alerts", () => Custom.UsbAlerts, v => Custom.UsbAlerts = v);
        SToggle("Live glass (hides island from screenshots)", () => Custom.LiveGlass, v => Custom.LiveGlass = v);

        SSection("Opening");
        SToggle("Open when the mouse rests on it", () => Custom.OpenOnHover, v => Custom.OpenOnHover = v);
        SSlider("Hover delay", 0, 1000, () => Custom.HoverDelay, v => Custom.HoverDelay = v, v => v + " ms");
        SToggle("Open when I click it", () => Custom.OpenOnClick, v => Custom.OpenOnClick = v);
        SSlider("Close delay", 100, 5000, () => Custom.LeaveDelay, v => Custom.LeaveDelay = v, v => v + " ms");
        SToggle("Scroll on it to change the volume", () => Custom.ScrollVolume, v => Custom.ScrollVolume = v);

        SSection("Notifications");
        SToggle("Show Windows notifications", () => Vitreous.App.Options.Notifications, v => Vitreous.App.SetNotifications(v));
        SSlider("How long they stay", 10, 150, () => Custom.NoteTenths, v => Custom.NoteTenths = v, v => (v / 10.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s");
        SToggle("Show the message text", () => Custom.NoteBody, v => Custom.NoteBody = v);
        SToggle("Play a sound", () => Custom.NoteSound, v => Custom.NoteSound = v);
        SToggle("Caps Lock pop-up", () => Vitreous.App.Options.CapsLock, v => Vitreous.App.SetCapsLock(v));

        SSection("Timer alarm");
        SSlider("Ring for", 3, 120, () => Custom.RingSeconds, v => Custom.RingSeconds = v, v => v + " s");
        SToggle("Keep ringing until I stop it", () => Custom.RingForever, v => Custom.RingForever = v);

        SSection("Lyrics");
        SToggle("Show lyrics", () => Custom.Lyrics, v => Custom.Lyrics = v);
        SToggle("Show them first", () => Custom.LyricsFirst, v => Custom.LyricsFirst = v);
        SToggle("Light up the words as they are sung", () => Custom.WordFill, v => Custom.WordFill = v);
        SSlider("Text size", 12, 28, () => Custom.LyricSize, v => Custom.LyricSize = v, v => v + " pt");

        SSection("Motion and battery");
        SSlider("Animation speed", 40, 250, () => Custom.SpeedPercent, v => Custom.SpeedPercent = v, v => v + "%");
        SToggle("Battery saver", () => Custom.BatterySaver, v => Custom.BatterySaver = v);
        SToggle("Give memory back when idle", () => Custom.TrimMemory, v => Custom.TrimMemory = v);

        SSection("Claude Code and Codex");
        var permChips = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        string[] permNames = { "Look only", "Can edit", "Full access" };
        for (int i = 0; i < permNames.Length; i++)
        {
            int which = i;
            var chip = UI.CapsuleText(permNames[i], 88, 26, delegate { Custom.AgentPermission = which; SettingsTouched(); });
            chip.Margin = new Thickness(0, 0, 6, 6);
            permChips.Children.Add(chip);
        }
        settingsStack.Children.Add(permChips);
        SToggle("Pop up when one finishes or needs me", () => Custom.AgentNotify, v => Custom.AgentNotify = v);
        SToggle("Show it in the notch while working", () => Custom.AgentPill, v => Custom.AgentPill = v);

        SSection("Behaviour");
        SToggle("Hide in full screen and games", () => Vitreous.App.Options.HideInFullScreen, v => Vitreous.App.SetHideInFullScreen(v));
        SToggle("Clipboard history", () => Vitreous.App.Options.ClipboardHistory, v => Vitreous.App.SetClipboardHistory(v));
        SToggle("Screenshots also saved in Pictures", () => Custom.SaveShots, v => Custom.SaveShots = v);
    }
}

// ============================================================================ RAM and CPU for the notch

static class SysLoad
{
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);

    [StructLayout(LayoutKind.Sequential)]
    struct MemoryStatus
    {
        public uint dwLength, dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

    static long lastIdle, lastKernel, lastUser;
    static bool have;

    // How full the memory is, in percent. A few microseconds of work.
    public static int Ram()
    {
        var m = new MemoryStatus();
        m.dwLength = (uint)Marshal.SizeOf(typeof(MemoryStatus));
        return GlobalMemoryStatusEx(ref m) ? (int)m.dwMemoryLoad : -1;
    }

    // How busy the processor has been since the last call, in percent (-1 on the very first call).
    public static int Cpu()
    {
        long idle, kernel, user;
        if (!GetSystemTimes(out idle, out kernel, out user)) return -1;
        int result = -1;
        if (have)
        {
            long total = (kernel - lastKernel) + (user - lastUser), spare = idle - lastIdle;
            if (total > 0) result = (int)Math.Max(0, Math.Min(100, Math.Round(100.0 * (total - spare) / total)));
        }
        lastIdle = idle;
        lastKernel = kernel;
        lastUser = user;
        have = true;
        return result;
    }
}

// ============================================================================ the notch: the idle text and the eyes

partial class Island
{
    TextBlock statLeft, statRight;
    Grid pillGrid, eyesHost;
    bool statsMode;
    DispatcherTimer eyeTimer, blinkTimer;
    readonly TranslateTransform eyesMove = new TranslateTransform();
    readonly List<Border> eyeCores = new List<Border>();
    readonly List<Border> eyeGlows = new List<Border>();
    readonly List<ScaleTransform> eyeBlink = new List<ScaleTransform>();
    readonly Random eyeRandom = new Random();
    double eyeX, eyeY;
    int eyeStill;

    // The idle notch is as narrow as it can be: the two side texts at their widest, the eyes, and the edges.
    double sideProbe;

    double SideTextWidth()
    {
        if (sideProbe <= 0)
        {
            var probe = UI.Text("CPU 100%", 12, UI.Fg, FontWeights.SemiBold);
            probe.Measure(new Size(1000, 100));
            sideProbe = Math.Ceiling(probe.DesiredSize.Width);
        }
        return sideProbe;
    }

    double PillWidth()
    {
        if (!clockMode) return PillW;
        if (IdleLookNow == 3) return 92;    // only the eyes
        return 2 * SideTextWidth() + 36 + 28 + 8;
    }

    // The two sides of the idle notch: RAM and CPU, or the time and the date.
    void UpdateIdleText()
    {
        if (statLeft == null || !clockMode || mode != Mode.Collapsed || hidden) return;
        if (statsMode)
        {
            int ram = SysLoad.Ram(), cpu = SysLoad.Cpu();
            statLeft.Text = "RAM " + (ram >= 0 ? ram + "%" : "--");
            statRight.Text = "CPU " + (cpu >= 0 ? cpu + "%" : "--");
        }
        else if (IdleLookNow == 1)
        {
            statLeft.Text = ClockText();
            statRight.Text = DateTime.Now.ToString("ddd d");
        }
        else
        {
            statLeft.Text = "";
            statRight.Text = "";
        }
    }

    void BuildEyes()
    {
        eyesHost = new Grid { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false, RenderTransform = eyesMove };
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        for (int i = 0; i < 2; i++)
        {
            var eye = new Grid { Width = 18, Height = 26 };
            var glow = new Border { CornerRadius = new CornerRadius(9) };
            var core = new Border { Width = 7, Height = 12, CornerRadius = new CornerRadius(4), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransformOrigin = new Point(0.5, 0.5) };
            var blink = new ScaleTransform(1, 1);
            core.RenderTransform = blink;
            eye.Children.Add(glow);
            eye.Children.Add(core);
            eyeGlows.Add(glow);
            eyeCores.Add(core);
            eyeBlink.Add(blink);
            row.Children.Add(eye);
        }
        eyesHost.Children.Add(row);
        ApplyEyes();
    }

    // The eyes' colour, and whether they are there at all.
    void ApplyEyes()
    {
        if (eyesHost == null) return;
        Color c = Custom.Wpf(Custom.EyeRgb);
        var core = new SolidColorBrush(Mix(c, Colors.White, 0.35));
        core.Freeze();
        var glow = new RadialGradientBrush();
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(0xA0, c.R, c.G, c.B), 0));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(0x38, c.R, c.G, c.B), 0.55));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), 1));
        glow.Freeze();
        foreach (var b in eyeCores) b.Background = core;
        foreach (var b in eyeGlows) b.Background = glow;
        eyesHost.Visibility = Custom.Eyes ? Visibility.Visible : Visibility.Collapsed;
    }

    // The eyes only run while the notch is closed and showing.
    void UpdateEyes()
    {
        if (eyeTimer == null) return;
        bool want = Custom.Eyes && IsLoaded && mode == Mode.Collapsed && !hidden && eyesHost != null;
        if (want)
        {
            if (!eyeTimer.IsEnabled) { eyeTimer.Interval = TimeSpan.FromMilliseconds(33); eyeTimer.Start(); }
            if (!blinkTimer.IsEnabled) blinkTimer.Start();
        }
        else
        {
            if (eyeTimer.IsEnabled) eyeTimer.Stop();
            if (blinkTimer.IsEnabled) blinkTimer.Stop();
        }
    }

    // The eyes look towards the mouse: a small step each time, so they glide.
    void EyeTick()
    {
        if (!(Custom.Eyes && mode == Mode.Collapsed && !hidden && eyesHost != null && eyesHost.IsVisible)) { UpdateEyes(); return; }
        try
        {
            Native.POINT p;
            var source = PresentationSource.FromVisual(island);
            if (source == null || !Native.GetCursorPos(out p)) return;
            double s = source.CompositionTarget.TransformToDevice.M11;
            Point centre = island.PointToScreen(new Point(island.ActualWidth / 2, island.ActualHeight / 2));
            double dx = (p.X - centre.X) / s, dy = (p.Y - centre.Y) / s;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            double k = Custom.EyeFollow / 100.0;
            double reach = dist < 0.5 ? 0 : 1 - Math.Exp(-dist / 160.0);
            double tx = dist < 0.5 ? 0 : dx / dist * reach * 7 * k, ty = dist < 0.5 ? 0 : dy / dist * reach * 4 * k;
            double nx = eyeX + (tx - eyeX) * 0.35, ny = eyeY + (ty - eyeY) * 0.35;
            if (Math.Abs(nx - eyeX) < 0.01 && Math.Abs(ny - eyeY) < 0.01)
            {
                // Nothing moves: look less often until the mouse moves again.
                if (++eyeStill > 30 && eyeTimer.Interval.TotalMilliseconds < 100) eyeTimer.Interval = TimeSpan.FromMilliseconds(120);
                return;
            }
            eyeStill = 0;
            if (eyeTimer.Interval.TotalMilliseconds > 40) eyeTimer.Interval = TimeSpan.FromMilliseconds(33);
            eyeX = nx;
            eyeY = ny;
            eyesMove.X = eyeX;
            eyesMove.Y = eyeY;
        }
        catch (Exception) { }
    }

    // A blink now and then.
    void BlinkTick()
    {
        blinkTimer.Interval = TimeSpan.FromMilliseconds(2500 + eyeRandom.Next(4500));
        if (!Custom.EyeBlink || !Custom.Eyes || mode != Mode.Collapsed || hidden || eyesHost == null || !eyesHost.IsVisible) return;
        var blink = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(180) };
        blink.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        blink.KeyFrames.Add(new LinearDoubleKeyFrame(0.08, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(70))));
        blink.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(180))));
        foreach (var b in eyeBlink) b.BeginAnimation(ScaleTransform.ScaleYProperty, blink);
    }
}
