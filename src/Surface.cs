// Vitreous: what the notch and the open island are made of (liquid glass or a solid colour), and keeping
// the glass alive while things move behind it.
//
// The glass is a blurred copy of the screen. To copy the screen again while the island is on it, Windows has to
// leave the island out of the copy (SetWindowDisplayAffinity, Windows 10 version 2004 or later). A side effect:
// while "live glass" is on, the island is also missing from your screenshots and screen recordings.

using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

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
