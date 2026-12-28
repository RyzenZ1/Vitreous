// Vitreous: what the notch and the open island are made of (liquid glass or a solid colour), and keeping
// the glass alive while things move behind it.
//
// The glass is a blurred copy of the screen. To copy the screen again while the island is on it, Windows has to
// leave the island out of the copy (SetWindowDisplayAffinity, Windows 10 version 2004 or later). A side effect:
// while "live glass" is on, the island is also missing from your screenshots and screen recordings.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using System.Windows.Controls;
using System.Windows.Interop;

partial class Island
{
    [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint affinity);

    System.Windows.Controls.Border sheenTop, sheenLow;
    bool excludedFromCapture;
    DispatcherTimer liveTimer;
    Thread liveThread;
    readonly AutoResetEvent liveAsk = new AutoResetEvent(false);
    volatile bool liveBusy;
    volatile int liveGeneration;
    int liveX, liveY, liveW, liveH;
    double liveRadius, liveBevel;
    long liveHash;

    static bool GlassWanted()
    {
#if FRIENDS
        return Vitreous.App.Options.FrostedGlass;
#else
        return true;
#endif
    }

    // Which apps are using the camera and the microphone: a small chip in the top left corner of the screen, outside
    // the island, so that it never covers the island's tabs. The camera is green and the microphone orange, each on
    // its own line. It cannot be clicked and does not take focus.
    Window privacyChip;
    double islandHalf = 20;

    // Just outside the island's top right corner, wherever the island is and however wide it is now.
    void PlaceChip()
    {
        if (privacyChip == null) return;
        double centre = Left + Width / 2;
        double chipWidth = privacyChip.ActualWidth > 0 ? privacyChip.ActualWidth : 160;
        privacyChip.Left = Math.Max(4, Math.Min(SystemParameters.PrimaryScreenWidth - chipWidth - 4, centre + islandHalf + 6));    // right against the island; the dot beside it is only there when the island is closed
        privacyChip.Top = Top + Gap;
    }
    TextBlock cameraNames, microphoneNames;
    StackPanel cameraRow, microphoneRow;

    StackPanel ChipRow(string glyph, Brush colour, out TextBlock names)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 1, 0, 1) };
        var icon = UI.Text(glyph, 13, colour, FontWeights.Normal);
        icon.FontFamily = new FontFamily("Segoe MDL2 Assets");
        icon.Margin = new Thickness(0, 1, 8, 0);
        names = UI.Text("", 12, colour, FontWeights.SemiBold);
        names.MaxWidth = 300;
        names.TextTrimming = TextTrimming.CharacterEllipsis;
        row.Children.Add(icon);
        row.Children.Add(names);
        return row;
    }

    void ShowPrivacyChip(List<string> camera, List<string> microphone)
    {
        // only while the island is open; closed, it is just the dot beside it
        if ((camera.Count == 0 && microphone.Count == 0) || hidden || mode != Mode.Expanded)
        {
            if (privacyChip != null && privacyChip.IsVisible) privacyChip.Hide();
            return;
        }
        if (privacyChip == null)
        {
            var rows = new StackPanel();
            cameraRow = ChipRow("\uE722", UI.Green, out cameraNames);
            microphoneRow = ChipRow("\uE720", UI.Orange, out microphoneNames);
            rows.Children.Add(cameraRow);
            rows.Children.Add(microphoneRow);
            var box = new Border { Background = UI.B("#E6101014"), BorderBrush = UI.B("#33FFFFFF"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(12, 5, 14, 5), Child = rows };
            privacyChip = new Window
            {
                WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false, Topmost = true, ResizeMode = ResizeMode.NoResize,
                SizeToContent = SizeToContent.WidthAndHeight, ShowActivated = false, Focusable = false, Content = box, Title = "Vitreous camera and microphone indicator"
            };
            privacyChip.SizeChanged += delegate { PlaceChip(); };    // the width depends on the names
            privacyChip.SourceInitialized += delegate
            {
                IntPtr h = new WindowInteropHelper(privacyChip).Handle;
                Native.SetWindowLong(h, -20, Native.GetWindowLong(h, -20) | 0x08000000 | 0x80 | 0x20);    // no focus, no taskbar button, mouse goes through
            };
        }
        cameraRow.Visibility = camera.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        microphoneRow.Visibility = microphone.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        cameraNames.Text = string.Join(", ", camera.ToArray());
        microphoneNames.Text = string.Join(", ", microphone.ToArray());
        PlaceChip();
        if (!privacyChip.IsVisible) privacyChip.Show();
        PlaceChip();
    }

    bool SolidNow() { return (mode == Mode.Collapsed ? Custom.NotchSolid : Custom.MenuSolid) >= 0; }

    bool LiquidNow() { return mode != Mode.Collapsed && Custom.MenuSolid < 0 && GlassWanted() && glassBrush.ImageSource != null; }

    double AuroraLevel(double v) { return SolidNow() ? 0 : GlowLevel(v); }

    static int WindowsBuild()
    {
        try { return Convert.ToInt32(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber", "0")); }
        catch (Exception) { return 0; }
    }

    void ApplyCaptureExclusion()
    {
        if (hwnd == IntPtr.Zero) return;
        // Older Windows would paint a black box in place of the island, so it is not asked there
        bool want = Custom.LiveGlass && Custom.MenuSolid < 0 && GlassWanted() && WindowsBuild() >= 19041;
        bool done = SetWindowDisplayAffinity(hwnd, want ? 0x11u : 0u);
        excludedFromCapture = want && done;
        if (want && !done) Store.Log("live glass is not available: Windows would not leave the island out of the screen copy");
    }

    // Shows the right material for what the island is doing now.
    void ApplySurface(double ms)
    {
        bool solid = SolidNow(), liquid = LiquidNow();
        var look = solid ? Visibility.Hidden : Visibility.Visible;
        if (sheenTop != null) { sheenTop.Visibility = look; sheenLow.Visibility = look; }
        if (fringe != null) fringe.Visibility = look;    // no coloured fringe on a flat colour
        FadeTo(glass, liquid ? 1 : 0, ms);
        FadeTo(baseLayer, liquid ? 0 : 1, ms);
        ApplyBase(true);
        UpdateLiveGlass();
        ShowPrivacyChip(camApps, micApps);    // the island opened or closed
    }

    // The settings changed while the island is on screen.
    void RefreshSurface()
    {
        ApplyCaptureExclusion();
        // switched to glass while open: a picture can only be taken now if the island is left out of it
        if (mode != Mode.Collapsed && excludedFromCapture && glassBrush.ImageSource == null) CaptureBackdrop();
        liveHash = 0;
        ApplySurface(250);
        if (mode != Mode.Collapsed) FadeTo(aurora, AuroraLevel(mode == Mode.Expanded ? 0.38 : 0.16), 250);
    }

    // ---------------------------------------------------------------- live glass

    void UpdateLiveGlass()
    {
        bool run = excludedFromCapture && LiquidNow() && !hidden;
        if (!run)
        {
            liveGeneration++;    // whatever is being worked on is out of date
            if (liveTimer != null) liveTimer.Stop();
            return;
        }
        if (liveThread == null)
        {
            liveThread = new Thread(LiveWorker) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
            liveThread.Start();
            liveTimer = MakeTimer(100, delegate { LiveTick(); });
        }
        liveTimer.Interval = TimeSpan.FromMilliseconds(powerSaver ? 300 : 100);
        if (!liveTimer.IsEnabled) { liveHash = 0; liveTimer.Start(); }
    }

    void LiveTick()
    {
        if (!LiquidNow() || hidden) { UpdateLiveGlass(); return; }
        if (liveBusy || captureScale <= 0) return;
        double s = captureScale;
        liveX = (int)Math.Round((SystemParameters.PrimaryScreenWidth - ExpW) / 2 * s);
        liveY = (int)Math.Round((Top + Gap) * s);
        liveW = (int)Math.Round(ExpW * s);
        liveH = (int)Math.Round(ExpH * s);
        liveRadius = ExpR * s;
        liveBevel = Bevel * s;
        liveBusy = true;
        liveAsk.Set();
    }

    void LiveWorker()
    {
        while (true)
        {
            liveAsk.WaitOne();
            int generation = liveGeneration;
            try
            {
                long hash;
                BitmapSource raw = Backdrop.Grab(liveX, liveY, liveW, liveH, liveHash, out hash);
                if (raw != null)    // null when nothing behind has changed
                {
                    BitmapSource picture = Backdrop.Process(raw, liveRadius, liveBevel);
                    double luma = Backdrop.Luma;
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        if (generation != liveGeneration) return;
                        liveHash = hash;
                        Backdrop.Raw = raw;
                        glassBrush.ImageSource = picture;
                        AdaptTint(luma);
                    }));
                }
            }
            catch (Exception ex) { Store.Log("live glass: " + ex.Message); Thread.Sleep(2000); }
            liveBusy = false;
        }
    }
}
