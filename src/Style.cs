// Vitreous: everything about how it looks and behaves, in one place the person can change.
// The values live in %LOCALAPPDATA%\Vitreous\style.txt, one "key=value" per line. The Customize window
// (tray icon > Customize...) edits them, and most changes show up straight away.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

static class Custom
{
    // ---- the glass (0..100, 50 is the default look; Corner is in pixels)
    public static int Density = 50;     // how dark the tint over the glass is: 0 crystal clear .. 100 dark
    public static int Blur = 50;        // how much the screen behind is blurred
    public static int Boost = 50;       // how much the colours behind are boosted
    public static int Lift = 50;        // how much brighter the glass is than what is behind it
    public static int Lens = 50;        // how much the curved edge bends what is behind it
    public static int Shine = 50;       // how bright the edge light is
    public static int Glow = 50;        // how strong the coloured glow inside the island is
    public static int Corner = 34;      // how round the corners are
    public static bool Adaptive = true; // clearer over a dark wallpaper, denser over a bright one
    public static bool AlbumGlow = true;// the glow takes its colour from the album cover
    public static int TintRgb = 0x0E0E15;
    public static int AccentRgb = -1;   // -1: from the theme (gold or blue)
    public static int TextRgb = 0xF5F5F7;   // text and icons (needs a restart)
    public static int BaseRgb = 0x2A2D38;   // the resting pill and the base under the glass
    public static int EdgeRgb = 0xFFFFFF;   // the light along the edge of the pill and the glass
    public static int GlowRgb = -1;         // the colour of the glow inside the island: -1 follows the album cover or the accent
    public static int PillStyle = 0;        // which of the ready-made pill colours
    public static int NotchSolid = -1;      // a flat colour for the closed notch, or -1 for the pill style
    public static int MenuSolid = -1;       // a flat colour for the open island, or -1 for liquid glass
    public static bool LiveGlass = true;    // redraw the glass as things move behind it

    public static readonly string[] SolidNames = { "Black", "Charcoal", "Graphite", "Navy", "Teal", "Forest", "Plum", "Wine" };
    public static readonly int[] SolidColours = { 0x000000, 0x161619, 0x2A2D34, 0x0B1A3A, 0x062A2E, 0x0C2A1E, 0x26103C, 0x34101B };

    // The text is light, so a colour picked by hand is darkened until it can be read on.
    public static int Readable(int rgb)
    {
        double r = (rgb >> 16) & 255, g = (rgb >> 8) & 255, b = rgb & 255, luma = 0.299 * r + 0.587 * g + 0.114 * b;
        if (luma <= 110) return rgb;
        double k = 110 / luma;
        return ((int)(r * k) << 16) | ((int)(g * k) << 8) | (int)(b * k);
    }
    public static bool PillAlbum = true;    // the pill takes a touch of the album colour while music plays
    public static bool PillGlint = true;    // a glint of light sweeps across the pill when the mouse touches it
    public static bool GuardClip = true, GuardClear = false, NetAlerts = true, UsbAlerts = true;    // the security alerts
    public static bool TileEdge = true;        // the thin lit edge on the Code tab buttons
    public static bool ChargeStats = false;    // while charging, show RAM and CPU in the notch instead of the battery
    public static int IdleLook = 0;         // what the closed notch shows when nothing else is going on: 0 RAM and CPU, 1 the time, 2 only a thin line, 3 only the eyes
    public static bool Eyes = true;         // the two eyes in the middle of the notch
    public static bool EyeBlink = true;
    public static int EyeFollow = 70;       // how far the eyes look towards the mouse
    public static int EyeRgb = 0xC8FFB4;
    public static bool Notch = true;        // attached to the top of the screen with a flat top, like a notch
    public static int Clock24 = 0;          // 0 as Windows does it, 1 twelve hour, 2 twenty-four hour
    public static bool SaveShots = true;    // screenshots are also saved in Pictures
    public static int Version = 0;
    public static int SpeedPercent = 100;   // animation speed
    public static int TopGap = 5;           // distance from the top of the screen
    public static int Fps = 0;              // animation smoothness: 0 is the number this build was made with
    public static bool BatterySaver = true; // 30 frames a second while on battery
    public static bool TrimMemory = true;   // give memory back while it is idle

    // ---- lyrics
    public static bool Lyrics = true, LyricsFirst = true, WordFill = true;
    public static int LyricSize = 17;

    // ---- opening it
    public static bool OpenOnHover = true, OpenOnClick = true, ScrollVolume;
    public static int MiddleClick;          // 0 nothing, 1 play or pause, 2 next song
    public static int HoverDelay = 120;     // ms the mouse rests on the island before it opens
    public static int LeaveDelay = 380;     // ms after the mouse leaves before it closes
    public static int StartTab = -1;        // -1: the tab used last
    public static int HotMods = 3;          // 1 Alt, 2 Ctrl, 4 Shift, 8 Win
    public static int HotKey = 0x20;        // Space

    // ---- notifications and pop-ups
    public static int NoteTenths = 42;      // seconds a notification stays, in tenths
    public static int PopupPercent = 100;   // how long volume, brightness and other pop-ups stay
    public static bool NoteBody = true, NoteSound;
    public static string NoteBlock = "";    // apps whose notifications are not shown, separated by commas

    // ---- Claude Code and Codex
    public static int AgentDefault = 0;     // which one the Code tab opens on: 0 Claude Code, 1 Codex
    public static int AgentPermission = 1;  // 0 read only, 1 may edit files, 2 may do anything
    public static string AgentFolder = "";  // the project folder last used
    public static string ClaudePath = "", CodexPath = "";    // where the programs are, if they are not found by themselves
    public static int ClaudeVia = 0, CodexVia = 0;           // 0 own account, 1 Free Claude Code, 2 FreeLLMAPI
    public static string FreeLlmUrl = "http://localhost:3001", FreeLlmModel = "";
    public static string FreeLlmKey = "";                    // encrypted for this Windows user (see Secrets)
    public static bool AgentNotify = true, AgentSound, AgentPill = true;

    // ---- the timer's alarm
    public static int RingSeconds = 15;
    public static bool RingForever;         // keeps ringing until it is stopped (at most 5 minutes)
    public static string RingSound = "Alarm01.wav";

    // The dimmer text colour: the text colour mixed towards the dark base.
    public static int DimRgb()
    {
        int r = (TextRgb >> 16) & 255, g = (TextRgb >> 8) & 255, b = TextRgb & 255;
        r = (int)(r * 0.63 + 0x1C * 0.37); g = (int)(g * 0.63 + 0x1C * 0.37); b = (int)(b * 0.63 + 0x24 * 0.37);
        return (r << 16) | (g << 8) | b;
    }

    public static double NoteSeconds { get { return NoteTenths / 10.0; } }
    public static double PopupScale { get { return PopupPercent / 100.0; } }

    public static System.Windows.Media.Color Wpf(int rgb)
    {
        return System.Windows.Media.Color.FromRgb((byte)((rgb >> 16) & 255), (byte)((rgb >> 8) & 255), (byte)(rgb & 255));
    }

    public static bool Blocked(string app)
    {
        if (string.IsNullOrWhiteSpace(NoteBlock) || string.IsNullOrEmpty(app)) return false;
        foreach (string part in NoteBlock.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string p = part.Trim();
            if (p.Length > 0 && app.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        }
        return false;
    }

    // ---------------------------------------------------------------- saving and loading

    // The same folder the rest of Vitreous uses. If the app is still starting up, work it out here.
    public static string DataFolder()
    {
        string d = null;
        try { d = Vitreous.App.DataDir; } catch (Exception) { }
        if (string.IsNullOrEmpty(d))
            d = Environment.GetEnvironmentVariable("VITREOUS_DATA") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Vitreous");
        return d;
    }

    static string FilePath { get { return Path.Combine(DataFolder(), "style.txt"); } }

    static Custom() { Load(); }

    static int I(string v, int def, int lo, int hi)
    {
        int n;
        if (!int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return def;
        return Math.Max(lo, Math.Min(hi, n));
    }

    static bool B(string v, bool def)
    {
        v = v.ToLowerInvariant();
        if (v == "1" || v == "true" || v == "on") return true;
        if (v == "0" || v == "false" || v == "off") return false;
        return def;
    }

    static int Hex(string v, int def)
    {
        v = v.Trim().TrimStart('#');
        int n;
        if (v.Length == 6 && int.TryParse(v, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out n)) return n;
        return def;
    }

    public static string HexText(int rgb) { return "#" + (rgb & 0xFFFFFF).ToString("X6"); }

    public static void Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            foreach (string line in File.ReadAllLines(FilePath))
            {
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                Set(line.Substring(0, eq).Trim().ToLowerInvariant(), line.Substring(eq + 1).Trim());
            }
        }
        catch (Exception) { }
        // The pill got a new look in version 2: earlier saved colours are replaced by it.
        // The pill colours were redone in version 4 (they were too dark to tell apart): earlier saved ones are replaced.
        if (Version < 4) { BaseRgb = PillBase[0]; EdgeRgb = PillEdge[0]; PillStyle = 0; }
        // Version 3: the notch with the stats and the eyes.
        if (Version < 3) { IdleLook = 0; Eyes = true; Notch = true; }
    }

    static void Set(string key, string v)
    {
        switch (key)
        {
            case "density": Density = I(v, Density, 0, 100); break;
            case "blur": Blur = I(v, Blur, 0, 100); break;
            case "boost": Boost = I(v, Boost, 0, 100); break;
            case "lift": Lift = I(v, Lift, 0, 100); break;
            case "lens": Lens = I(v, Lens, 0, 100); break;
            case "shine": Shine = I(v, Shine, 0, 100); break;
            case "glow": Glow = I(v, Glow, 0, 100); break;
            case "corner": Corner = I(v, Corner, 14, 48); break;
            case "adaptive": Adaptive = B(v, Adaptive); break;
            case "albumglow": AlbumGlow = B(v, AlbumGlow); break;
            case "tint": TintRgb = Hex(v, TintRgb); break;
            case "text": TextRgb = Hex(v, TextRgb); break;
            case "base": BaseRgb = Hex(v, BaseRgb); break;
            case "edge": EdgeRgb = Hex(v, EdgeRgb); break;
            case "notchsolid": NotchSolid = v == "off" ? -1 : Hex(v, NotchSolid); break;
            case "menusolid": MenuSolid = v == "off" ? -1 : Hex(v, MenuSolid); break;
            case "liveglass": LiveGlass = B(v, LiveGlass); break;
            case "pillstyle": PillStyle = I(v, PillStyle, 0, 20); break;
            case "pillalbum": PillAlbum = B(v, PillAlbum); break;
            case "pillglint": PillGlint = B(v, PillGlint); break;
            case "idlelook": IdleLook = I(v, IdleLook, 0, 3); break;
            case "chargestats": ChargeStats = B(v, ChargeStats); break;
            case "tileedge": TileEdge = B(v, TileEdge); break;
            case "guardclip": GuardClip = B(v, GuardClip); break;
            case "guardclear": GuardClear = B(v, GuardClear); break;
            case "netalerts": NetAlerts = B(v, NetAlerts); break;
            case "usbalerts": UsbAlerts = B(v, UsbAlerts); break;
            case "glowrgb": GlowRgb = v.ToLowerInvariant() == "auto" ? -1 : Hex(v, GlowRgb); break;
            case "eyes": Eyes = B(v, Eyes); break;
            case "eyeblink": EyeBlink = B(v, EyeBlink); break;
            case "eyefollow": EyeFollow = I(v, EyeFollow, 0, 100); break;
            case "eyergb": EyeRgb = Hex(v, EyeRgb); break;
            case "notch": Notch = B(v, Notch); break;
            case "clock24": Clock24 = I(v, Clock24, 0, 2); break;
            case "saveshots": SaveShots = B(v, SaveShots); break;
            case "v": Version = I(v, Version, 0, 99); break;
            case "speed": SpeedPercent = I(v, SpeedPercent, 40, 250); break;
            case "lyrics": Lyrics = B(v, Lyrics); break;
            case "lyricsfirst": LyricsFirst = B(v, LyricsFirst); break;
            case "lyricsize": LyricSize = I(v, LyricSize, 12, 28); break;
            case "wordfill": WordFill = B(v, WordFill); break;
            case "topgap": TopGap = I(v, TopGap, 0, 30); break;
            case "fps": Fps = I(v, Fps, 0, 240); break;
            case "batterysaver": BatterySaver = B(v, BatterySaver); break;
            case "trimmemory": TrimMemory = B(v, TrimMemory); break;
            case "scrollvolume": ScrollVolume = B(v, ScrollVolume); break;
            case "middleclick": MiddleClick = I(v, MiddleClick, 0, 2); break;
            case "ringseconds": RingSeconds = I(v, RingSeconds, 3, 120); break;
            case "ringforever": RingForever = B(v, RingForever); break;
            case "ringsound": if (v.Length > 0 && v.IndexOfAny(new[] { '\\', '/', ':' }) < 0) RingSound = v; break;
            case "accent": AccentRgb = v.ToLowerInvariant() == "auto" ? -1 : Hex(v, AccentRgb); break;
            case "openonhover": OpenOnHover = B(v, OpenOnHover); break;
            case "openonclick": OpenOnClick = B(v, OpenOnClick); break;
            case "hoverdelay": HoverDelay = I(v, HoverDelay, 0, 1500); break;
            case "leavedelay": LeaveDelay = I(v, LeaveDelay, 50, 8000); break;
            case "starttab": StartTab = I(v, StartTab, -1, 8); break;
            case "agentdefault": AgentDefault = I(v, AgentDefault, 0, 1); break;
            case "agentpermission": AgentPermission = I(v, AgentPermission, 0, 2); break;
            case "agentfolder": AgentFolder = v; break;
            case "claudepath": ClaudePath = v; break;
            case "codexpath": CodexPath = v; break;
            case "claudevia": ClaudeVia = I(v, ClaudeVia, 0, 2); break;
            case "codexvia": CodexVia = I(v, CodexVia, 0, 2); break;
            case "freellmurl": FreeLlmUrl = v; break;
            case "freellmmodel": FreeLlmModel = v; break;
            case "freellmkey": FreeLlmKey = v; break;
            case "agentnotify": AgentNotify = B(v, AgentNotify); break;
            case "agentsound": AgentSound = B(v, AgentSound); break;
            case "agentpill": AgentPill = B(v, AgentPill); break;
            case "hotmods": HotMods = I(v, HotMods, 0, 15); break;
            case "hotkey": HotKey = I(v, HotKey, 1, 255); break;
            case "notetenths": NoteTenths = I(v, NoteTenths, 10, 200); break;
            case "popuppercent": PopupPercent = I(v, PopupPercent, 30, 400); break;
            case "notebody": NoteBody = B(v, NoteBody); break;
            case "notesound": NoteSound = B(v, NoteSound); break;
            case "noteblock": NoteBlock = v; break;
            default: PlayerLook.Set(key, v); break;    // the player settings keep their own list
        }
    }

    static List<string> Lines()
    {
        var l = new List<string>();
        l.Add("density=" + Density);
        l.Add("blur=" + Blur);
        l.Add("boost=" + Boost);
        l.Add("lift=" + Lift);
        l.Add("lens=" + Lens);
        l.Add("shine=" + Shine);
        l.Add("glow=" + Glow);
        l.Add("corner=" + Corner);
        l.Add("adaptive=" + (Adaptive ? 1 : 0));
        l.Add("albumglow=" + (AlbumGlow ? 1 : 0));
        l.Add("tint=" + HexText(TintRgb));
        l.Add("accent=" + (AccentRgb < 0 ? "auto" : HexText(AccentRgb)));
        l.Add("text=" + HexText(TextRgb));
        l.Add("v=4");
        l.Add("glowrgb=" + (GlowRgb < 0 ? "auto" : HexText(GlowRgb)));
        l.Add("base=" + HexText(BaseRgb));
        l.Add("edge=" + HexText(EdgeRgb));
        l.Add("pillstyle=" + PillStyle);
        l.Add("notchsolid=" + (NotchSolid < 0 ? "off" : HexText(NotchSolid)));
        l.Add("menusolid=" + (MenuSolid < 0 ? "off" : HexText(MenuSolid)));
        l.Add("liveglass=" + (LiveGlass ? 1 : 0));
        l.AddRange(PlayerLook.Lines());
        l.Add("pillalbum=" + (PillAlbum ? 1 : 0));
        l.Add("pillglint=" + (PillGlint ? 1 : 0));
        l.Add("idlelook=" + IdleLook);
        l.Add("chargestats=" + (ChargeStats ? 1 : 0));
        l.Add("tileedge=" + (TileEdge ? 1 : 0));
        l.Add("guardclip=" + (GuardClip ? 1 : 0));
        l.Add("guardclear=" + (GuardClear ? 1 : 0));
        l.Add("netalerts=" + (NetAlerts ? 1 : 0));
        l.Add("usbalerts=" + (UsbAlerts ? 1 : 0));
        l.Add("eyes=" + (Eyes ? 1 : 0));
        l.Add("eyeblink=" + (EyeBlink ? 1 : 0));
        l.Add("eyefollow=" + EyeFollow);
        l.Add("eyergb=" + HexText(EyeRgb));
        l.Add("notch=" + (Notch ? 1 : 0));
        l.Add("clock24=" + Clock24);
        l.Add("saveshots=" + (SaveShots ? 1 : 0));
        l.Add("speed=" + SpeedPercent);
        l.Add("topgap=" + TopGap);
        l.Add("fps=" + Fps);
        l.Add("batterysaver=" + (BatterySaver ? 1 : 0));
        l.Add("trimmemory=" + (TrimMemory ? 1 : 0));
        l.Add("scrollvolume=" + (ScrollVolume ? 1 : 0));
        l.Add("middleclick=" + MiddleClick);
        l.Add("ringseconds=" + RingSeconds);
        l.Add("ringforever=" + (RingForever ? 1 : 0));
        l.Add("ringsound=" + RingSound);
        l.Add("lyrics=" + (Lyrics ? 1 : 0));
        l.Add("lyricsfirst=" + (LyricsFirst ? 1 : 0));
        l.Add("lyricsize=" + LyricSize);
        l.Add("wordfill=" + (WordFill ? 1 : 0));
        l.Add("openonhover=" + (OpenOnHover ? 1 : 0));
        l.Add("openonclick=" + (OpenOnClick ? 1 : 0));
        l.Add("hoverdelay=" + HoverDelay);
        l.Add("leavedelay=" + LeaveDelay);
        l.Add("starttab=" + StartTab);
        l.Add("hotmods=" + HotMods);
        l.Add("hotkey=" + HotKey);
        l.Add("notetenths=" + NoteTenths);
        l.Add("popuppercent=" + PopupPercent);
        l.Add("notebody=" + (NoteBody ? 1 : 0));
        l.Add("notesound=" + (NoteSound ? 1 : 0));
        l.Add("noteblock=" + NoteBlock);
        l.Add("agentdefault=" + AgentDefault);
        l.Add("agentpermission=" + AgentPermission);
        l.Add("agentfolder=" + AgentFolder);
        l.Add("claudepath=" + ClaudePath);
        l.Add("codexpath=" + CodexPath);
        l.Add("claudevia=" + ClaudeVia);
        l.Add("codexvia=" + CodexVia);
        l.Add("freellmurl=" + FreeLlmUrl);
        l.Add("freellmmodel=" + FreeLlmModel);
        l.Add("freellmkey=" + FreeLlmKey);
        l.Add("agentnotify=" + (AgentNotify ? 1 : 0));
        l.Add("agentsound=" + (AgentSound ? 1 : 0));
        l.Add("agentpill=" + (AgentPill ? 1 : 0));
        return l;
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(DataFolder());
            File.WriteAllLines(FilePath, Lines().ToArray());
        }
        catch (Exception) { }
    }

    // The whole style as text, to share with a friend.
    public static string Export()
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Vitreous style");
        foreach (string line in Lines())
        {
            if (IsPrivate(line.Substring(0, line.IndexOf('=')))) continue;
            sb.AppendLine(line);
        }
        return sb.ToString();
    }

    // What the agents run, where, with what rights and through which server is about this PC only. It is not
    // shared, and a style from someone else must not be able to set it.
    static bool IsPrivate(string key)
    {
        switch (key)
        {
            case "agentfolder": case "agentpermission": case "claudepath": case "codexpath": case "claudevia": case "codexvia":
            case "playerfolder": case "freellmurl": case "freellmmodel": case "freellmkey": return true;
            default: return false;
        }
    }

    // Reads a style someone shared. Returns how many settings it found.
    public static int Import(string text)
    {
        int n = 0;
        if (text == null) return 0;
        foreach (string raw in text.Split('\n'))
        {
            string line = raw.Trim();
            int eq = line.IndexOf('=');
            if (eq <= 0 || line.StartsWith("#")) continue;
            string name = line.Substring(0, eq).Trim().ToLowerInvariant();
            if (IsPrivate(name)) continue;
            Set(name, line.Substring(eq + 1).Trim());
            n++;
        }
        return n;
    }

    // Saves, and tells the running island to use the new values.
    public static void Apply()
    {
        Save();
#if FRIENDS
        Vitreous.App.StyleChanged();
#endif
    }

    // ---------------------------------------------------------------- presets

    // The ready-made colours for the resting pill: its colour, and the light along its edge.
    public static readonly string[] PillNames = { "Obsidian", "Midnight", "Titanium", "Champagne", "Rose", "Emerald", "Violet", "Crimson", "Pure black" };
    public static readonly int[] PillBase = { 0x2A2D38, 0x1E3A8A, 0x6B6F7A, 0xA8884A, 0xB04A72, 0x1F8A5F, 0x6D45C9, 0xB02A3C, 0x000000 };
    public static readonly int[] PillEdge = { 0xFFFFFF, 0x9DB8FF, 0xF2F2F8, 0xFFE3A3, 0xFFB3D1, 0x8DF0C6, 0xCDB3FF, 0xFF9AA8, 0x9A9A9A };

    public static void ApplyPillStyle(int i)
    {
        if (i < 0 || i >= PillNames.Length) return;
        PillStyle = i;
        NotchSolid = -1;
        BaseRgb = PillBase[i];
        EdgeRgb = PillEdge[i];
    }

    public static readonly string[] PresetNames = { "Liquid Glass (default)", "Crystal clear", "Frosted (older iOS)", "Dark glass", "Vivid colour" };

    // A preset sets the glass only; where and how the island opens stays as it is.
    public static void ApplyPreset(int i)
    {
        Density = 50; Blur = 50; Boost = 50; Lift = 50; Lens = 50; Shine = 50; Glow = 50; Corner = 34;
        Adaptive = true; AlbumGlow = true; TintRgb = 0x0E0E15; MenuSolid = -1;
        switch (i)
        {
            case 1: Density = 12; Blur = 30; Boost = 65; Lens = 85; Shine = 75; Corner = 38; break;
            case 2: Density = 82; Blur = 88; Boost = 35; Lens = 0; Shine = 25; Glow = 35; Corner = 26; break;
            case 3: Density = 92; Blur = 55; Boost = 25; Lens = 40; Shine = 40; Glow = 20; Adaptive = false; break;
            case 4: Density = 32; Blur = 55; Boost = 100; Lens = 60; Shine = 70; Glow = 100; break;
        }
    }

    public static void ResetAll()
    {
        ApplyPreset(0);
        AccentRgb = -1; TextRgb = 0xF5F5F7; ApplyPillStyle(0); SpeedPercent = 100;
        GlowRgb = -1; PillAlbum = true; PillGlint = true; IdleLook = 0; ChargeStats = false; TileEdge = true; GuardClip = true; GuardClear = false; NetAlerts = true; UsbAlerts = true; Eyes = true; EyeBlink = true; EyeFollow = 70; EyeRgb = 0xC8FFB4; Notch = true; Clock24 = 0; SaveShots = true;
        TopGap = 5; Fps = 0; BatterySaver = true; TrimMemory = true; ScrollVolume = false; MiddleClick = 0;
        RingSeconds = 15; RingForever = false; RingSound = "Alarm01.wav";
        Lyrics = true; LyricsFirst = true; WordFill = true; LyricSize = 17;
        OpenOnHover = true; OpenOnClick = true; HoverDelay = 120; LeaveDelay = 380; StartTab = -1; HotMods = 3; HotKey = 0x20;
        NoteTenths = 42; PopupPercent = 100; NoteBody = true; NoteSound = false; NoteBlock = "";
        AgentDefault = 0; AgentPermission = 1; AgentFolder = ""; ClaudePath = ""; CodexPath = ""; ClaudeVia = 0; CodexVia = 0; LiveGlass = true; PlayerLook.Reset(); FreeLlmUrl = "http://localhost:3001"; FreeLlmModel = ""; FreeLlmKey = ""; AgentNotify = true; AgentSound = false; AgentPill = true;
    }
}

#if FRIENDS
namespace Vitreous
{
    // ======================================================================== controls

    static class Draw
    {
        public static GraphicsPath Round(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    // A slider with a thin track, a bright fill and a round handle. With GradFrom and GradTo the track shows a colour ramp instead.
    class DarkSlider : Control
    {
        int min, max = 100, val;
        bool dragging;
        public Color Accent = Color.FromArgb(0xFF, 0xC9, 0x4A);
        public bool UseRamp;
        public Color GradFrom = Color.Black, GradTo = Color.White;
        public event EventHandler ValueChanged;

        public DarkSlider()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Height = 28;
            TabStop = true;
            Cursor = Cursors.Hand;
            BackColor = CustomizeForm.Bg;
        }

        public int Minimum { get { return min; } set { min = value; Invalidate(); } }
        public int Maximum { get { return max; } set { max = value; Invalidate(); } }

        public int Value
        {
            get { return val; }
            set
            {
                int v = Math.Max(min, Math.Min(max, value));
                if (v == val) return;
                val = v;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        const float Pad = 10;

        void FromX(int x)
        {
            double f = (x - Pad) / Math.Max(1.0, Width - Pad * 2);
            Value = min + (int)Math.Round(Math.Max(0, Math.Min(1, f)) * (max - min));
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Focus(); dragging = true; FromX(e.X); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (dragging) FromX(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); dragging = false; }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override bool IsInputKey(Keys keyData) { return keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int step = Math.Max(1, (max - min) / 50);
            if (e.KeyCode == Keys.Left) { Value -= step; e.Handled = true; }
            else if (e.KeyCode == Keys.Right) { Value += step; e.Handled = true; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cy = Height / 2f, trackH = 6, w = Width - Pad * 2;
            if (w < 4) return;
            var track = new RectangleF(Pad, cy - trackH / 2, w, trackH);
            float frac = max > min ? (val - min) / (float)(max - min) : 0;
            float x = Pad + frac * w;
            using (var path = Draw.Round(track, trackH / 2))
            {
                if (UseRamp)
                {
                    using (var br = new LinearGradientBrush(track, GradFrom, GradTo, 0f)) g.FillPath(br, path);
                }
                else
                {
                    using (var br = new SolidBrush(Color.FromArgb(0x3C, 0x3C, 0x4A))) g.FillPath(br, path);
                }
            }
            if (!UseRamp && x - Pad > 1)
            {
                using (var path = Draw.Round(new RectangleF(Pad, track.Y, x - Pad, trackH), trackH / 2))
                using (var br = new SolidBrush(Accent)) g.FillPath(br, path);
            }
            using (var sb = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillEllipse(sb, x - 9, cy - 9 + 1.5f, 18, 18);
            using (var br = new SolidBrush(Color.White)) g.FillEllipse(br, x - 9, cy - 9, 18, 18);
            if (Focused)
                using (var pen = new Pen(Accent, 2f)) g.DrawEllipse(pen, x - 10, cy - 10, 20, 20);
        }
    }

    // An on/off switch with its label.
    class ToggleSwitch : Control
    {
        bool on;
        public Color Accent = Color.FromArgb(0xFF, 0xC9, 0x4A);
        public event EventHandler CheckedChanged;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Height = 30;
            TabStop = true;
            Cursor = Cursors.Hand;
            BackColor = CustomizeForm.Bg;
            ForeColor = CustomizeForm.Ink;
            Font = new Font("Segoe UI", 10f);
        }

        public bool Checked
        {
            get { return on; }
            set
            {
                if (on == value) return;
                on = value;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location)) Checked = !Checked; }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Space) { Checked = !Checked; e.Handled = true; } }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var body = new RectangleF(1, (Height - 24) / 2f, 44, 24);
            using (var path = Draw.Round(body, 12))
            using (var br = new SolidBrush(on ? Accent : Color.FromArgb(0x48, 0x48, 0x56))) g.FillPath(br, path);
            float kx = on ? body.Right - 22 : body.X + 2;
            using (var br = new SolidBrush(on ? Color.FromArgb(0x20, 0x1A, 0x08) : Color.White)) g.FillEllipse(br, kx, body.Y + 2, 20, 20);
            if (on)
                using (var br = new SolidBrush(Color.White)) g.FillEllipse(br, kx + 1, body.Y + 3, 18, 18);
            if (Focused)
                using (var pen = new Pen(Accent, 1.5f)) g.DrawRectangle(pen, 0, 1, Width - 1, Height - 3);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(56, 0, Math.Max(10, Width - 56), Height), ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    // The colour wheel: the angle is the hue, the distance from the middle is the strength of the colour.
    class ColorWheel : Control
    {
        double hue, sat, val = 1;
        Bitmap disc;
        int discSize;
        double discVal = -1;
        bool dragging;
        public event EventHandler ColorChanged;

        public ColorWheel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(250, 250);
            Cursor = Cursors.Cross;
            BackColor = CustomizeForm.Bg;
        }

        public double Hue { get { return hue; } }
        public double Sat { get { return sat; } }
        public double Brightness
        {
            get { return val; }
            set { value = Math.Max(0, Math.Min(1, value)); if (Math.Abs(value - val) < 1e-6) return; val = value; Invalidate(); Raise(); }
        }
        public Color Color { get { return FromHsv(hue, sat, val); } }

        void Raise() { if (ColorChanged != null) ColorChanged(this, EventArgs.Empty); }

        public void SetColor(Color c, bool raise)
        {
            double h, s, v;
            ToHsv(c, out h, out s, out v);
            if (v > 0.001) { if (s > 0.001) hue = h; sat = s; }
            val = v;
            Invalidate();
            if (raise) Raise();
        }

        public static Color FromHsv(double h, double s, double v)
        {
            h = ((h % 360) + 360) % 360;
            double c = v * s, x = c * (1 - Math.Abs((h / 60) % 2 - 1)), m = v - c, r = 0, g = 0, b = 0;
            if (h < 60) { r = c; g = x; }
            else if (h < 120) { r = x; g = c; }
            else if (h < 180) { g = c; b = x; }
            else if (h < 240) { g = x; b = c; }
            else if (h < 300) { r = x; b = c; }
            else { r = c; b = x; }
            return Color.FromArgb((int)Math.Round((r + m) * 255), (int)Math.Round((g + m) * 255), (int)Math.Round((b + m) * 255));
        }

        public static void ToHsv(Color c, out double h, out double s, out double v)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
            v = max;
            s = max <= 0 ? 0 : d / max;
            if (d <= 0) h = 0;
            else if (max == r) h = 60 * (((g - b) / d) % 6);
            else if (max == g) h = 60 * ((b - r) / d + 2);
            else h = 60 * ((r - g) / d + 4);
            if (h < 0) h += 360;
        }

        int DiscSize { get { return Math.Max(40, Math.Min(Width, Height) - 14); } }

        void BuildDisc(int size, double v)
        {
            if (disc != null) disc.Dispose();
            disc = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            var data = disc.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            var buf = new byte[Math.Abs(data.Stride) * size];
            double r = size / 2.0, rr = r - 1;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    double dx = x + 0.5 - r, dy = y + 0.5 - r, dist = Math.Sqrt(dx * dx + dy * dy);
                    if (dist > r) continue;
                    double h = Math.Atan2(dy, dx) * 180 / Math.PI;
                    Color c = FromHsv(h, Math.Min(1, dist / rr), v);
                    double edge = Math.Min(1, Math.Max(0, (r - dist) / 1.2));
                    int i = y * data.Stride + x * 4;
                    buf[i] = c.B; buf[i + 1] = c.G; buf[i + 2] = c.R; buf[i + 3] = (byte)(255 * edge);
                }
            System.Runtime.InteropServices.Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            disc.UnlockBits(data);
            discSize = size;
            discVal = v;
        }

        void Pick(int mx, int my)
        {
            int size = DiscSize;
            double cx = Width / 2.0, cy = Height / 2.0, rr = size / 2.0 - 1;
            double dx = mx - cx, dy = my - cy, dist = Math.Sqrt(dx * dx + dy * dy);
            hue = Math.Atan2(dy, dx) * 180 / Math.PI;
            if (hue < 0) hue += 360;
            sat = Math.Min(1, dist / rr);
            Invalidate();
            Raise();
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); dragging = true; Pick(e.X, e.Y); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (dragging) Pick(e.X, e.Y); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); dragging = false; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int size = DiscSize;
            if (disc == null || discSize != size || Math.Abs(discVal - val) > 0.004) BuildDisc(size, val);
            float left = (Width - size) / 2f, top = (Height - size) / 2f;
            g.DrawImage(disc, left, top, size, size);
            using (var pen = new Pen(Color.FromArgb(70, 255, 255, 255), 1f)) g.DrawEllipse(pen, left, top, size - 1, size - 1);
            double rr = size / 2.0 - 1, a = hue * Math.PI / 180;
            float px = (float)(Width / 2.0 + Math.Cos(a) * sat * rr), py = (float)(Height / 2.0 + Math.Sin(a) * sat * rr);
            using (var br = new SolidBrush(Color)) g.FillEllipse(br, px - 9, py - 9, 18, 18);
            using (var pen = new Pen(Color.White, 2.5f)) g.DrawEllipse(pen, px - 9, py - 9, 18, 18);
            using (var pen = new Pen(Color.FromArgb(120, 0, 0, 0), 1f)) g.DrawEllipse(pen, px - 11, py - 11, 22, 22);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && disc != null) { disc.Dispose(); disc = null; }
            base.Dispose(disposing);
        }
    }

    // A small round colour dot: the palette and the "what am I colouring" buttons.
    class Dot : Control
    {
        public Color Fill = Color.White;
        public bool Selected;
        public string Caption;
        public bool Wide;

        public Dot(bool wide)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Wide = wide;
            Cursor = Cursors.Hand;
            BackColor = CustomizeForm.Bg;
            ForeColor = CustomizeForm.Ink;
            Font = new Font("Segoe UI", 9.5f);
            Size = wide ? new Size(122, 44) : new Size(26, 26);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Wide)
            {
                using (var path = Draw.Round(new RectangleF(1, 1, Width - 3, Height - 3), 12))
                {
                    using (var br = new SolidBrush(CustomizeForm.Card)) g.FillPath(br, path);
                    using (var pen = new Pen(Selected ? Color.White : CustomizeForm.Line, Selected ? 2f : 1f)) g.DrawPath(pen, path);
                }
                using (var br = new SolidBrush(Fill)) g.FillEllipse(br, 11, (Height - 22) / 2f, 22, 22);
                using (var pen = new Pen(Color.FromArgb(110, 255, 255, 255), 1.5f)) g.DrawEllipse(pen, 11, (Height - 22) / 2f, 22, 22);
                TextRenderer.DrawText(g, Caption ?? "", Font, new Rectangle(40, 0, Width - 44, Height), ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
            else
            {
                using (var br = new SolidBrush(Fill)) g.FillEllipse(br, 2, 2, Width - 5, Height - 5);
                using (var pen = new Pen(Color.FromArgb(110, 255, 255, 255), 1.5f)) g.DrawEllipse(pen, 2, 2, Width - 5, Height - 5);
            }
        }
    }

    // One entry in the list on the left.
    class NavItem : Control
    {
        public bool Selected;
        bool hover;
        public Color Accent = Color.FromArgb(0xFF, 0xC9, 0x4A);

        public NavItem(string text)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Text = text;
            Height = 32;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 10.5f);
            BackColor = CustomizeForm.Side;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Selected || hover)
                using (var path = Draw.Round(new RectangleF(10, 2, Width - 20, Height - 4), 10))
                using (var br = new SolidBrush(Color.FromArgb(Selected ? 0x2C : 0x16, 255, 255, 255))) g.FillPath(br, path);
            if (Selected)
                using (var path = Draw.Round(new RectangleF(10, (Height - 18) / 2f, 3.5f, 18), 2))
                using (var br = new SolidBrush(Accent)) g.FillPath(br, path);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(26, 0, Width - 30, Height), Selected ? Color.White : CustomizeForm.Dim, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        }
    }

    // What a colour is used for, and how to read and write it.
    class ColorRole
    {
        public string Name, Description;
        public Func<int> Get;
        public Action<int> Set;
        public Action Reset;
        public bool NeedsRestart;
        public Dot Chip;
    }

    // ======================================================================== the window

    class CustomizeForm : Form
    {
        public static readonly Color Bg = Color.FromArgb(0x14, 0x14, 0x1A), Side = Color.FromArgb(0x1B, 0x1B, 0x23), Card = Color.FromArgb(0x27, 0x27, 0x32),
            Line = Color.FromArgb(0x3A, 0x3A, 0x48), Ink = Color.FromArgb(0xF2, 0xF2, 0xF5), Dim = Color.FromArgb(0x9A, 0x9A, 0xA8);
        const int RowW = 520;

        [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        readonly Color brand;
        readonly Panel host = new Panel { Dock = DockStyle.Fill, BackColor = Bg };
        readonly FlowLayoutPanel nav = new FlowLayoutPanel { Dock = DockStyle.Top, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, BackColor = Side, Padding = new Padding(0, 6, 0, 0) };
        readonly List<FlowLayoutPanel> pages = new List<FlowLayoutPanel>();
        readonly List<NavItem> navItems = new List<NavItem>();
        readonly List<Action> refreshers = new List<Action>();
        readonly Timer applyTimer = new Timer { Interval = 90 };
        bool loading, pending, syncing;

        // the colour page
        readonly List<ColorRole> roles = new List<ColorRole>();
        int roleIndex;
        ColorWheel wheel;
        DarkSlider bright;
        TextBox hex;
        Label rgbText, roleNote, restartHint;

        static readonly string[] KeyNames = { "Space", "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Q", "R", "S", "T", "U", "V", "W", "X", "Y", "Z", "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12", "Tab", "Enter", "Home", "End" };
        static readonly int[] KeyCodes = { 0x20, 0x41, 0x42, 0x43, 0x44, 0x45, 0x46, 0x47, 0x48, 0x49, 0x4A, 0x4B, 0x4C, 0x4D, 0x4E, 0x4F, 0x50, 0x51, 0x52, 0x53, 0x54, 0x55, 0x56, 0x57, 0x58, 0x59, 0x5A, 0x70, 0x71, 0x72, 0x73, 0x74, 0x75, 0x76, 0x77, 0x78, 0x79, 0x7A, 0x7B, 0x09, 0x0D, 0x24, 0x23 };

        static int ThemeAccent { get { return Plus.Gold ? 0xFFC94A : 0x3D7BFF; } }

        static Color Rgb(int v) { return Color.FromArgb((v >> 16) & 255, (v >> 8) & 255, v & 255); }
        static int ToInt(Color c) { return (c.R << 16) | (c.G << 8) | c.B; }

        public CustomizeForm()
        {
            Text = "Vitreous  -  Customize";
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Segoe UI", 9.5f);
            ClientSize = new Size(820, 680);
            MinimumSize = new Size(760, 600);
            BackColor = Bg;
            ForeColor = Ink;
            DoubleBuffered = true;
            try
            {
                using (var s = typeof(CustomizeForm).Assembly.GetManifestResourceStream("Vitreous.ico")) Icon = new Icon(s);
            }
            catch (Exception) { }
            brand = Rgb(Custom.AccentRgb >= 0 ? Custom.AccentRgb : ThemeAccent);

            applyTimer.Tick += delegate { applyTimer.Stop(); pending = false; Custom.Apply(); };
            FormClosing += delegate { if (pending) { applyTimer.Stop(); pending = false; Custom.Apply(); } };

            // the left side: the name, the sections, and the buttons
            var side = new Panel { Dock = DockStyle.Left, Width = 196, BackColor = Side };
            var title = new Label { Text = "Vitreous", ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 15f), AutoSize = true, Location = new Point(22, 20), BackColor = Side };
            var sub = new Label { Text = "Make it yours", ForeColor = Dim, AutoSize = true, Location = new Point(24, 52), BackColor = Side };
            var navHolder = new Panel { Dock = DockStyle.Fill, BackColor = Side, Padding = new Padding(0, 78, 0, 0) };
            nav.Width = 196;
            navHolder.Controls.Add(nav);
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 134, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(14, 8, 14, 10), BackColor = Side };
            buttons.Controls.Add(Btn("Open the island", 168, delegate { FlushNow(); Vitreous.App.OpenIsland(); }, true));
            buttons.Controls.Add(Btn("Restart Vitreous", 168, delegate { FlushNow(); Vitreous.App.Restart(); }, false));
            buttons.Controls.Add(Btn("Reset everything", 168, delegate
            {
                if (MessageBox.Show(this, "Put every customization back to how it started?", "Reset", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                Custom.ResetAll();
                Reload();
                Touched();
            }, false));
            side.Controls.Add(navHolder);
            side.Controls.Add(buttons);
            side.Controls.Add(sub);
            side.Controls.Add(title);
            title.BringToFront();
            sub.BringToFront();

            Controls.Add(host);
            Controls.Add(side);

            BuildGlass();
            BuildPlayer();
            BuildSecurity();
            BuildPill();
            BuildColours();
            BuildOpening();
            BuildNotifications();
            BuildTimerPage();
            BuildToolsPage();
            BuildAgents();
            BuildLyrics();
            BuildMotion();
            BuildPerformance();
            BuildBehaviour();
            Reload();
            ShowPage(0);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int on = 1;
                DwmSetWindowAttribute(Handle, 20, ref on, 4);    // dark title bar
                DwmSetWindowAttribute(Handle, 19, ref on, 4);
            }
            catch (Exception) { }
        }

        void FlushNow()
        {
            if (!pending) return;
            applyTimer.Stop();
            pending = false;
            Custom.Apply();
        }

        void Touched()
        {
            if (loading) return;
            pending = true;
            if (!applyTimer.Enabled) applyTimer.Start();    // while a slider is dragged, the island updates about 10 times a second
        }

        void Reload()
        {
            loading = true;
            foreach (var r in refreshers) { try { r(); } catch (Exception) { } }
            loading = false;
        }

        // ---------------------------------------------------------------- pages

        FlowLayoutPanel Page(string name, string title, string subtitle)
        {
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(30, 22, 10, 24), BackColor = Bg, Visible = false };
            host.Controls.Add(flow);
            pages.Add(flow);
            var item = new NavItem(name) { Width = 196, Accent = brand };
            int index = pages.Count - 1;
            item.Click += delegate { ShowPage(index); };
            nav.Controls.Add(item);
            navItems.Add(item);
            flow.Controls.Add(new Label { Text = title, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 18f), AutoSize = true, BackColor = Bg });
            if (subtitle != null) flow.Controls.Add(new Label { Text = subtitle, ForeColor = Dim, AutoSize = true, MaximumSize = new Size(RowW, 0), Margin = new Padding(0, 2, 0, 6), BackColor = Bg });
            return flow;
        }

        void ShowPage(int index)
        {
            for (int i = 0; i < pages.Count; i++)
            {
                pages[i].Visible = i == index;
                navItems[i].Selected = i == index;
                navItems[i].Invalidate();
            }
        }

        void BuildGlass()
        {
            var f = Page("Glass", "Liquid Glass", "How clear, bright and round the island's glass is. Press \"Open the island\" on the left to watch it change while you move the sliders.");
            Section(f, "Solid menu colour");
            SolidRow(f, "Off (glass)", delegate { return Custom.MenuSolid; }, delegate(int v) { Custom.MenuSolid = v; });
            Section(f, "Looks");
            var chips = new FlowLayoutPanel { Width = RowW, AutoSize = true, WrapContents = true, BackColor = Bg, Margin = new Padding(0, 4, 0, 0) };
            for (int i = 0; i < Custom.PresetNames.Length; i++)
            {
                int which = i;
                chips.Controls.Add(Btn(Custom.PresetNames[i], 0, delegate { Custom.ApplyPreset(which); Reload(); Touched(); }, false));
            }
            f.Controls.Add(chips);
            Section(f, "Glass");
            SliderRow(f, "Glass tint", "How dark the glass is. Low is crystal clear, high is dark.", 0, 100, delegate { return Custom.Density; }, delegate(int v) { Custom.Density = v; }, null);
            ToggleRow(f, "Adapt to my wallpaper", "Clearer over a dark wallpaper, denser over a bright one so the text stays easy to read.", delegate { return Custom.Adaptive; }, delegate(bool v) { Custom.Adaptive = v; });
            SliderRow(f, "Blur", "How much the screen behind the island is blurred.", 0, 100, delegate { return Custom.Blur; }, delegate(int v) { Custom.Blur = v; }, null);
            SliderRow(f, "Lens", "How much the curved edge bends what is behind it. 0 turns it off.", 0, 100, delegate { return Custom.Lens; }, delegate(int v) { Custom.Lens = v; }, null);
            SliderRow(f, "Edge shine", "How bright the light along the edge is.", 0, 100, delegate { return Custom.Shine; }, delegate(int v) { Custom.Shine = v; }, null);
            SliderRow(f, "Colour boost", "How much the colours behind the glass are boosted.", 0, 100, delegate { return Custom.Boost; }, delegate(int v) { Custom.Boost = v; }, null);
            SliderRow(f, "Brightness", "How much lighter the glass is than what is behind it.", 0, 100, delegate { return Custom.Lift; }, delegate(int v) { Custom.Lift = v; }, null);
            ToggleRow(f, "Live liquid glass", "The glass follows what moves behind it. While this is on, the island does not appear in screenshots or screen recordings. Needs Windows 10 version 2004 or later.", delegate { return Custom.LiveGlass; }, delegate(bool v) { Custom.LiveGlass = v; });
            Section(f, "Glow and shape");
            SliderRow(f, "Coloured glow", "The soft coloured light inside the island.", 0, 100, delegate { return Custom.Glow; }, delegate(int v) { Custom.Glow = v; }, null);
            ToggleRow(f, "Glow takes the colour of the album cover", "Turn off to use your accent colour all the time.", delegate { return Custom.AlbumGlow; }, delegate(bool v) { Custom.AlbumGlow = v; });
            SliderRow(f, "Corner roundness", "From squarer to very round.", 14, 48, delegate { return Custom.Corner; }, delegate(int v) { Custom.Corner = v; }, delegate(int v) { return v + " px"; });
            ToggleRow(f, "Frosted glass", "Blurs the bit of screen behind the island. Turn off for a plain dark island.", delegate { return Vitreous.App.Options.FrostedGlass; }, delegate(bool v) { if (v != Vitreous.App.Options.FrostedGlass) Vitreous.App.SetFrostedGlass(v); });
        }

        // One row of flat colours: "none" turns it off, "Other..." opens the Windows colour picker.
        void SolidRow(FlowLayoutPanel f, string none, Func<int> get, Action<int> set)
        {
            var chips = new FlowLayoutPanel { Width = RowW, AutoSize = true, WrapContents = true, BackColor = Bg, Margin = new Padding(0, 4, 0, 0) };
            var dots = new List<Dot>();
            chips.Controls.Add(Btn(none, 0, delegate { set(-1); Reload(); Touched(); }, false));
            for (int i = 0; i < Custom.SolidNames.Length; i++)
            {
                int which = i;
                var d = new Dot(true) { Caption = Custom.SolidNames[i], Fill = Rgb(Custom.SolidColours[i]), Margin = new Padding(0, 0, 6, 6) };
                d.Click += delegate { set(Custom.SolidColours[which]); Reload(); Touched(); };
                dots.Add(d);
                chips.Controls.Add(d);
            }
            chips.Controls.Add(Btn("Other...", 0, delegate
            {
                using (var dialog = new ColorDialog { FullOpen = true })
                {
                    if (get() >= 0) dialog.Color = Rgb(get());
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    set(Custom.Readable((dialog.Color.R << 16) | (dialog.Color.G << 8) | dialog.Color.B));
                    Reload();
                    Touched();
                }
            }, false));
            f.Controls.Add(chips);
            refreshers.Add(delegate { for (int i = 0; i < dots.Count; i++) { dots[i].Selected = get() == Custom.SolidColours[i]; dots[i].Invalidate(); } });
        }

        void BuildSecurity()
        {
            var f = Page("Security", "Security alerts", "Vitreous only watches this PC and tells you in the notch. Nothing is sent anywhere.");
            ToggleRow(f, "Clipboard guard", "Warns when you copy something that looks like a key, token, private key or password.", delegate { return Custom.GuardClip; }, delegate(bool v) { Custom.GuardClip = v; });
            ToggleRow(f, "Clear it after 30 seconds", "The copy is removed from the clipboard, if nothing else was copied since.", delegate { return Custom.GuardClear; }, delegate(bool v) { Custom.GuardClear = v; });
            ToggleRow(f, "Network alerts", "VPN connected or lost, Wi-Fi changed, offline.", delegate { return Custom.NetAlerts; }, delegate(bool v) { Custom.NetAlerts = v; });
            ToggleRow(f, "USB drive alerts", "A USB drive was plugged in or removed.", delegate { return Custom.UsbAlerts; }, delegate(bool v) { Custom.UsbAlerts = v; });
        }

        void BuildPlayer()
        {
            var f = Page("Player", "Console player", "A terminal-style music window with a slider, cover art, lyrics and a queue. Change every part of it here.");
            f.Controls.Add(Btn("Open the console player", 0, delegate { Vitreous.App.ShowConsole(); }, false));
            ToggleRow(f, "Keep it on top of other windows (stops it from going behind them)", "", delegate { return PlayerLook.On("ontop"); }, delegate(bool v) { PlayerLook.Put("ontop", v ? "1" : "0"); });
            Hint(f, "The console player is a window of its own, opened with the Console button in the Media tab. It works with Spotify, YouTube Music in a browser and any other app that shows in the Windows media controls, or plays a music folder of your own.");
            Section(f, "Album cover");
            foreach (string pair in new[] { "cover:Background follows the album cover", "coveraccent:Accent and text follow it too" })
            {
                string key = pair.Split(':')[0];
                ToggleRow(f, pair.Split(':')[1], "", delegate { return PlayerLook.On(key); }, delegate(bool v) { PlayerLook.Put(key, v ? "1" : "0"); });
            }
            Section(f, "Theme (used when there is no cover, or the cover colours are off)");
            var themes = new FlowLayoutPanel { Width = RowW, AutoSize = true, BackColor = Bg };
            for (int i = 0; i < PlayerLook.Themes.Length; i++) { int which = i; themes.Controls.Add(Btn(PlayerLook.Themes[i], 0, delegate { PlayerLook.Theme(which); Reload(); Touched(); }, false)); }
            f.Controls.Add(themes);
            Section(f, "Your own colours");
            var colours = new FlowLayoutPanel { Width = RowW, AutoSize = true, BackColor = Bg };
            foreach (string pair in new[] { "bg:Background", "accent:Accent", "text:Text", "dim:Faded text" })
            {
                string key = pair.Split(':')[0];
                colours.Controls.Add(Btn(pair.Split(':')[1] + "...", 0, delegate
                {
                    using (var dialog = new ColorDialog { FullOpen = true })
                    {
                        var c = PlayerLook.Colour(key);
                        dialog.Color = System.Drawing.Color.FromArgb(c.R, c.G, c.B);
                        if (dialog.ShowDialog(this) != DialogResult.OK) return;
                        PlayerLook.Put(key, (dialog.Color.ToArgb() & 0xFFFFFF).ToString("X6"));
                        Touched();
                    }
                }, false));
            }
            f.Controls.Add(colours);
            Section(f, "Shape and type");
            PlayerChoice(f, "size", "Size in percent of normal (in the window, Ctrl and the mouse wheel, or Ctrl + and -, also work)", new[] { "50", "60", "70", "80", "90", "100", "120", "150" });
            PlayerChoice(f, "font", "Font", new[] { "Consolas", "Cascadia Mono", "Courier New", "Lucida Console", "Segoe UI" });
            PlayerChoice(f, "radius", "Corner radius", new[] { "0", "2", "6", "10", "12" });
            PlayerChoice(f, "border", "Border thickness", new[] { "0", "1", "2", "3" });
            PlayerChoice(f, "progress", "Progress bar", new[] { "Slider", "Blocks", "Line" });
            Hint(f, "Player name");
            var name = new TextBox { Width = 220, MaxLength = 24, BackColor = Card, ForeColor = Ink, BorderStyle = BorderStyle.FixedSingle };
            name.TextChanged += delegate { if (loading) return; PlayerLook.Put("name", name.Text.Trim()); Touched(); };
            f.Controls.Add(name);
            refreshers.Add(delegate { name.Text = PlayerLook.Get("name"); });
            Section(f, "Show");
            foreach (string pair in new[] { "art:Cover art", "pixelart:Pixelated cover (blocky on purpose)", "lyrics:Lyric line", "volume:Volume", "modes:Shuffle and repeat", "counter:Song counter", "tabs:Tab row", "hints:Key hints" })
            {
                string key = pair.Split(':')[0];
                ToggleRow(f, pair.Split(':')[1], "", delegate { return PlayerLook.On(key); }, delegate(bool v) { PlayerLook.Put(key, v ? "1" : "0"); });
            }
        }

        // "style" and "bar" are saved as the position in the list, the others as the word itself.
        void PlayerChoice(FlowLayoutPanel f, string key, string title, string[] items)
        {
            Hint(f, title);
            var box = Combo(f, items, 220);
            bool byIndex = key == "progress";
            box.SelectedIndexChanged += delegate { if (loading) return; PlayerLook.Put(key, byIndex ? box.SelectedIndex.ToString() : items[box.SelectedIndex]); Touched(); };
            refreshers.Add(delegate { box.SelectedIndex = Math.Max(0, byIndex ? PlayerLook.Number(key, items.Length - 1) : Array.IndexOf(items, PlayerLook.Get(key))); });
        }

        void BuildPill()
        {
            var f = Page("Pill", "The pill", "How the closed island looks. It is the part you see all day, so make it yours.");
            Section(f, "Solid pill colour");
            SolidRow(f, "Off", delegate { return Custom.NotchSolid; }, delegate(int v) { Custom.NotchSolid = v; });
            Section(f, "Or a shaded pill style");
            var chips = new FlowLayoutPanel { Width = RowW, AutoSize = true, WrapContents = true, BackColor = Bg, Margin = new Padding(0, 4, 0, 0) };
            var dots = new List<Dot>();
            for (int i = 0; i < Custom.PillNames.Length; i++)
            {
                int which = i;
                var d = new Dot(true) { Caption = Custom.PillNames[i], Fill = Rgb(Custom.PillBase[i]), Margin = new Padding(0, 0, 6, 6) };
                d.Click += delegate { Custom.ApplyPillStyle(which); Reload(); Touched(); };
                dots.Add(d);
                chips.Controls.Add(d);
            }
            f.Controls.Add(chips);
            refreshers.Add(delegate
            {
                for (int i = 0; i < dots.Count; i++) { dots[i].Selected = Custom.NotchSolid < 0 && Custom.BaseRgb == Custom.PillBase[i] && Custom.EdgeRgb == Custom.PillEdge[i]; dots[i].Invalidate(); }
            });
            Hint(f, "Want a colour that is not here? Open the Colours page and use the wheel for \"Resting pill\" and \"Pill edge\". Any colour works.");
            Section(f, "Life");
            ToggleRow(f, "Take a little of the album colour while music plays", "The pill glows softly in the colours of the cover.", delegate { return Custom.PillAlbum; }, delegate(bool v) { Custom.PillAlbum = v; });
            ToggleRow(f, "A glint of light when the mouse touches it", null, delegate { return Custom.PillGlint; }, delegate(bool v) { Custom.PillGlint = v; });
            Section(f, "Shape");
            ToggleRow(f, "Notch: attached to the top of the screen, flat on top", "Turn off for a floating pill with round corners all round.", delegate { return Custom.Notch; }, delegate(bool v) { Custom.Notch = v; });
            Section(f, "When nothing else is going on");
            var idle = Combo(f, new object[] { "Show RAM and CPU", "Show the time and date", "Only a thin glowing line", "Only the eyes (the narrowest)" }, 260);
            idle.SelectedIndexChanged += delegate { if (loading) return; Custom.IdleLook = idle.SelectedIndex; Touched(); };
            refreshers.Add(delegate { idle.SelectedIndex = Math.Max(0, Math.Min(3, Custom.IdleLook)); });
            ToggleRow(f, "Show RAM and CPU while charging", "Instead of the battery and the bolt.", delegate { return Custom.ChargeStats; }, delegate(bool v) { Custom.ChargeStats = v; });
            Section(f, "Eyes");
            ToggleRow(f, "Two eyes in the middle that follow the mouse", "Pick their colour on the Colours page.", delegate { return Custom.Eyes; }, delegate(bool v) { Custom.Eyes = v; });
            SliderRow(f, "How far they look towards the mouse", null, 0, 100, delegate { return Custom.EyeFollow; }, delegate(int v) { Custom.EyeFollow = v; }, null);
            ToggleRow(f, "Blink now and then", null, delegate { return Custom.EyeBlink; }, delegate(bool v) { Custom.EyeBlink = v; });
            Section(f, "Time format");
            var clock = Combo(f, new object[] { "As Windows shows the time", "12 hour", "24 hour" }, 260);
            clock.SelectedIndexChanged += delegate { if (loading) return; Custom.Clock24 = clock.SelectedIndex; Touched(); };
            refreshers.Add(delegate { clock.SelectedIndex = Math.Max(0, Math.Min(2, Custom.Clock24)); });
        }

        void BuildAgents()
        {
            var f = Page("Code", "Claude Code and Codex", "Prompt them from the Code tab in the island, and see when they finish. Vitreous starts their own command-line programs, directly or connected to a free provider.");
            Section(f, "The programs");
            AgentProgram(f, AgentKind.Claude, "Claude Code");
            AgentProgram(f, AgentKind.Codex, "Codex");

            ToggleRow(f, "Lit edge on the buttons", "The thin bright outline around the agent, folder and permission buttons.", delegate { return Custom.TileEdge; }, delegate(bool v) { Custom.TileEdge = v; });
            Section(f, "Connect through");
            AgentConnection(f, AgentKind.Claude, "Claude Code");
            AgentConnection(f, AgentKind.Codex, "Codex");
            Hint(f, "Free Claude Code (FCC): install it and add a provider in its admin page. Vitreous then starts fcc-claude or fcc-codex. FreeLLMAPI: start its server or desktop app and fill in the fields below. Your own settings files are not changed.");
            FreeLlmBox(f, "FreeLLMAPI address (server: http://localhost:3001, desktop app: http://127.0.0.1:31415)", false, delegate { return Custom.FreeLlmUrl; }, delegate(string v) { Custom.FreeLlmUrl = v; });
            FreeLlmBox(f, "FreeLLMAPI key (stored encrypted)", true, delegate { return Secrets.Unprotect(Custom.FreeLlmKey); }, delegate(string v) { Custom.FreeLlmKey = Secrets.Protect(v); });
            FreeLlmBox(f, "Model (leave empty for automatic)", false, delegate { return Custom.FreeLlmModel; }, delegate(string v) { Custom.FreeLlmModel = v; });

            Section(f, "What they may do");
            var perm = Combo(f, new object[] { "Look only: they can read the project but change nothing", "Can edit: they may change files in the project folder", "Full access: they may run any command (only for projects you trust)" }, 480);
            perm.SelectedIndexChanged += delegate { if (loading) return; Custom.AgentPermission = perm.SelectedIndex; Touched(); };
            refreshers.Add(delegate { perm.SelectedIndex = Math.Max(0, Math.Min(2, Custom.AgentPermission)); });
            Hint(f, "This is the setting behind the chip in the Code tab. Prompts run without anyone to approve each step, so what is not allowed here is simply refused. Full access means a wrong prompt can do real damage.");

            Section(f, "The Code tab opens on");
            var which = Combo(f, new object[] { "Claude Code", "Codex" }, 220);
            which.SelectedIndexChanged += delegate { if (loading) return; Custom.AgentDefault = which.SelectedIndex; Touched(); };
            refreshers.Add(delegate { which.SelectedIndex = Math.Max(0, Math.Min(1, Custom.AgentDefault)); });

            Section(f, "Let me know");
            ToggleRow(f, "Pop up when one finishes, needs me or hits a problem", "Not shown while you are looking at the Code tab, or while a full-screen app is in front.", delegate { return Custom.AgentNotify; }, delegate(bool v) { Custom.AgentNotify = v; });
            ToggleRow(f, "Play a sound too", null, delegate { return Custom.AgentSound; }, delegate(bool v) { Custom.AgentSound = v; });
            ToggleRow(f, "Show it in the notch while one is working", "The notch shows a small icon and how long it has been working.", delegate { return Custom.AgentPill; }, delegate(bool v) { Custom.AgentPill = v; });

            Section(f, "Sessions you run in a terminal");
            Hint(f, "Connect them and the island shows when a session you started yourself finishes or needs you. This adds a small entry to the program's own settings file (a backup is kept next to it) and does nothing else. Connect again if you move the Vitreous program file.");
            AgentConnect(f, AgentKind.Claude, "Claude Code");
            AgentConnect(f, AgentKind.Codex, "Codex");

            Section(f, "Good to know");
            Hint(f, "Prompts go to Claude Code or Codex, which send them to Anthropic or OpenAI, or to the free providers you set up in FCC or FreeLLMAPI. Free providers may log or train on what they receive, so keep private code and secrets away from them. Both programs run with the folder you choose as their working folder, and read that folder's own settings, so only pick folders you trust.");
        }

        void AgentProgram(FlowLayoutPanel f, AgentKind kind, string name)
        {
            f.Controls.Add(new Label { Text = name, ForeColor = Ink, Font = new Font("Segoe UI Semibold", 10f), AutoSize = true, Margin = new Padding(0, 12, 0, 0), BackColor = Bg });
            var status = new Label { Text = "Looking...", ForeColor = Dim, AutoSize = true, MaximumSize = new Size(RowW, 0), BackColor = Bg, Margin = new Padding(0, 2, 0, 0) };
            f.Controls.Add(status);
            var path = new TextBox { Width = RowW, BackColor = Card, ForeColor = Ink, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 6, 0, 0) };
            path.TextChanged += delegate
            {
                if (loading) return;
                if (kind == AgentKind.Claude) Custom.ClaudePath = path.Text.Trim(); else Custom.CodexPath = path.Text.Trim();
                Touched();
            };
            f.Controls.Add(path);
            Hint(f, "Where the program is. Leave this empty to find it by itself.");
            Action check = delegate
            {
                status.Text = "Looking...";
                System.Threading.ThreadPool.QueueUserWorkItem(delegate
                {
                    string result = AgentTools.Check(kind);
                    string where = AgentTools.FindLauncher(kind) ?? "";
                    try { BeginInvoke(new Action(delegate { status.Text = result + (where.Length > 0 ? "   (" + where + ")" : ""); })); }
                    catch (Exception) { }
                });
            };
            f.Controls.Add(Btn("Check it", 0, check, false));
            var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Bg, Margin = new Padding(0, 0, 0, 0) };
            buttons.Controls.Add(Btn("Choose icon...", 0, delegate
            {
                using (var dialog = new OpenFileDialog { Filter = "Pictures (*.png;*.ico)|*.png;*.ico", Title = "Icon for " + name })
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    string error = AgentIcons.Choose(kind, dialog.FileName);
                    if (error != null) MessageBox.Show(this, error, name);
                }
            }, false));
            buttons.Controls.Add(Btn("Automatic icon", 0, delegate { AgentIcons.Forget(kind); }, false));
            f.Controls.Add(buttons);
            refreshers.Add(delegate { path.Text = kind == AgentKind.Claude ? Custom.ClaudePath : Custom.CodexPath; });
            Load += delegate { check(); };    // once the window exists, so the answer can be shown in it
        }

        void AgentConnection(FlowLayoutPanel f, AgentKind kind, string name)
        {
            f.Controls.Add(new Label { Text = name, ForeColor = Ink, AutoSize = true, Margin = new Padding(0, 8, 0, 0), BackColor = Bg });
            var box = Combo(f, new object[] { kind == AgentKind.Claude ? "Its own account (Anthropic)" : "Its own account (OpenAI)", "Free Claude Code (FCC)", "FreeLLMAPI" }, 320);
            box.SelectedIndexChanged += delegate
            {
                if (loading) return;
                if (kind == AgentKind.Claude) Custom.ClaudeVia = box.SelectedIndex; else Custom.CodexVia = box.SelectedIndex;
                Touched();
            };
            refreshers.Add(delegate { box.SelectedIndex = Math.Max(0, Math.Min(2, AgentVia.Of(kind))); });
        }

        void FreeLlmBox(FlowLayoutPanel f, string title, bool secret, Func<string> get, Action<string> set)
        {
            Hint(f, title);
            var box = new TextBox { Width = RowW, BackColor = Card, ForeColor = Ink, BorderStyle = BorderStyle.FixedSingle, UseSystemPasswordChar = secret };
            box.TextChanged += delegate { if (loading) return; set(box.Text.Trim()); Touched(); };
            f.Controls.Add(box);
            refreshers.Add(delegate { box.Text = get(); });
        }

        void AgentConnect(FlowLayoutPanel f, AgentKind kind, string name)
        {
            var status = new Label { ForeColor = Dim, AutoSize = true, MaximumSize = new Size(RowW, 0), BackColor = Bg, Margin = new Padding(0, 10, 0, 0) };
            Action refresh = delegate
            {
                bool on = kind == AgentKind.Claude ? AgentSetup.ClaudeConnected() : AgentSetup.CodexConnected();
                status.Text = name + " in a terminal: " + (on ? "connected" : "not connected");
                status.ForeColor = on ? brand : Dim;
            };
            refresh();
            f.Controls.Add(status);
            var row = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Bg, Margin = new Padding(0, 6, 0, 0) };
            row.Controls.Add(Btn("Connect", 0, delegate
            {
                string error = kind == AgentKind.Claude ? AgentSetup.ConnectClaude(App.ExePath) : AgentSetup.ConnectCodex(App.ExePath);
                if (error != null) MessageBox.Show(this, error, name);
                refresh();
            }, false));
            row.Controls.Add(Btn("Disconnect", 0, delegate
            {
                string error = kind == AgentKind.Claude ? AgentSetup.DisconnectClaude() : AgentSetup.DisconnectCodex();
                if (error != null) MessageBox.Show(this, error, name);
                refresh();
            }, false));
            f.Controls.Add(row);
            refreshers.Add(refresh);
        }

        void BuildToolsPage()
        {
            var f = Page("Tools", "Tools", "The Tools tab: colour picker, screenshot, text extractor, calculator, notes, voice memo and quick launch.");
            Section(f, "Screenshots");
            ToggleRow(f, "Also save screenshots in my Pictures folder", "They are always copied. Saved ones go in Pictures, in a Vitreous folder.", delegate { return Custom.SaveShots; }, delegate(bool v) { Custom.SaveShots = v; });
            Section(f, "Quick launch");
            Hint(f, "The apps in the Quick launch part of the Tools tab.");
            var list = new ListBox { Width = RowW, Height = 170, BackColor = Card, ForeColor = Ink, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 6, 0, 0) };
            f.Controls.Add(list);
            Action fill = delegate
            {
                list.Items.Clear();
                foreach (var it in Launcher.Items) list.Items.Add(it.Name + "     " + it.Target);
            };
            Launcher.Load();
            fill();
            var row = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Bg, Margin = new Padding(0, 8, 0, 0) };
            row.Controls.Add(Btn("Add an app...", 0, delegate
            {
                using (var dlg = new OpenFileDialog { Filter = "Programs and shortcuts|*.exe;*.lnk;*.bat;*.cmd|All files|*.*", Title = "Choose an app" })
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    Launcher.Load();
                    Launcher.Items.Add(new LaunchItem { Name = Path.GetFileNameWithoutExtension(dlg.FileName), Target = dlg.FileName, Args = "" });
                    Launcher.Save();
                    fill();
                }
            }, false));
            row.Controls.Add(Btn("Remove the selected one", 0, delegate
            {
                int i = list.SelectedIndex;
                if (i < 0 || i >= Launcher.Items.Count) return;
                Launcher.Items.RemoveAt(i);
                Launcher.Save();
                fill();
            }, false));
            row.Controls.Add(Btn("Back to the standard apps", 0, delegate { Launcher.Items = Launcher.Defaults(); Launcher.Save(); fill(); }, false));
            f.Controls.Add(row);
            refreshers.Add(delegate { Launcher.Load(); fill(); });
        }

        void BuildColours()
        {
            var f = Page("Colours", "Colours", "Choose what to colour, then pick any colour on the wheel.");
            Section(f, "What to colour");
            var chips = new FlowLayoutPanel { Width = RowW, Height = 108, WrapContents = true, BackColor = Bg, Margin = new Padding(0, 4, 0, 0) };
            f.Controls.Add(chips);
            AddRole(chips, "Accent", "Progress bars, the selected tab and the glow. Changes when you press \"Restart Vitreous\".", true,
                delegate { return Custom.AccentRgb >= 0 ? Custom.AccentRgb : ThemeAccent; }, delegate(int v) { Custom.AccentRgb = v; }, delegate { Custom.AccentRgb = -1; });
            AddRole(chips, "Glass tint", "The colour of the tint over the glass. Dark colours keep the text easy to read.", false,
                delegate { return Custom.TintRgb; }, delegate(int v) { Custom.TintRgb = v; }, delegate { Custom.TintRgb = 0x0E0E15; });
            AddRole(chips, "Text", "Text and icons. Changes when you press \"Restart Vitreous\".", true,
                delegate { return Custom.TextRgb; }, delegate(int v) { Custom.TextRgb = v; }, delegate { Custom.TextRgb = 0xF5F5F7; });
            AddRole(chips, "Resting pill", "The dark pill the island shrinks to, and the base under the glass.", false,
                delegate { return Custom.BaseRgb; }, delegate(int v) { Custom.BaseRgb = v; Custom.NotchSolid = -1; }, delegate { Custom.BaseRgb = Custom.PillBase[0]; });
            AddRole(chips, "Pill edge", "The light along the edge of the pill and the glass.", false,
                delegate { return Custom.EdgeRgb; }, delegate(int v) { Custom.EdgeRgb = v; }, delegate { Custom.EdgeRgb = 0xFFFFFF; });
            AddRole(chips, "Glow", "The soft coloured light inside the open island. Pick a colour to stop it following the album cover.", false,
                delegate { return Custom.GlowRgb >= 0 ? Custom.GlowRgb : ThemeAccent; }, delegate(int v) { Custom.GlowRgb = v; }, delegate { Custom.GlowRgb = -1; });
            AddRole(chips, "Eyes", "The colour of the two eyes in the notch.", false,
                delegate { return Custom.EyeRgb; }, delegate(int v) { Custom.EyeRgb = v; }, delegate { Custom.EyeRgb = 0xC8FFB4; });
            roleNote = new Label { ForeColor = Dim, AutoSize = true, MaximumSize = new Size(RowW, 0), Margin = new Padding(0, 6, 0, 8), BackColor = Bg };
            f.Controls.Add(roleNote);

            var studio = new Panel { Width = RowW, Height = 330, BackColor = Bg };
            f.Controls.Add(studio);
            wheel = new ColorWheel { Location = new Point(0, 0), Size = new Size(250, 250) };
            studio.Controls.Add(wheel);

            studio.Controls.Add(new Label { Text = "Colour code", ForeColor = Dim, AutoSize = true, Location = new Point(272, 4), BackColor = Bg });
            hex = new TextBox { Location = new Point(272, 24), Width = 120, BackColor = Card, ForeColor = Ink, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Consolas", 11f), MaxLength = 7 };
            studio.Controls.Add(hex);
            rgbText = new Label { ForeColor = Dim, AutoSize = true, Location = new Point(272, 58), BackColor = Bg };
            studio.Controls.Add(rgbText);
            studio.Controls.Add(new Label { Text = "Brightness", ForeColor = Dim, AutoSize = true, Location = new Point(272, 88), BackColor = Bg });
            bright = new DarkSlider { Location = new Point(262, 106), Width = 258, Accent = brand, UseRamp = true };
            studio.Controls.Add(bright);
            studio.Controls.Add(new Label { Text = "Quick colours", ForeColor = Dim, AutoSize = true, Location = new Point(272, 148), BackColor = Bg });
            int[] palette = { 0xFFC94A, 0xFF9F0A, 0xFF453A, 0xFF375F, 0xBF5AF2, 0x7D5CFF, 0x0A84FF, 0x64D2FF, 0x30D5C8, 0x32D74B, 0xA8E05F, 0xFFFFFF, 0x8E8E93, 0x000000 };
            for (int i = 0; i < palette.Length; i++)
            {
                var dot = new Dot(false) { Fill = Rgb(palette[i]), Location = new Point(270 + (i % 7) * 34, 170 + (i / 7) * 34) };
                Color pick = dot.Fill;
                dot.Click += delegate { wheel.SetColor(pick, true); };
                studio.Controls.Add(dot);
            }
            var reset = Btn("Use the original colour", 0, delegate
            {
                roles[roleIndex].Reset();
                SelectRole(roleIndex);
                RefreshChips();
                if (roles[roleIndex].NeedsRestart) restartHint.Visible = true;
                Touched();
            }, false);
            reset.Location = new Point(272, 246);
            studio.Controls.Add(reset);
            restartHint = new Label { Text = "Press \"Restart Vitreous\" on the left to see this colour.", ForeColor = brand, AutoSize = true, MaximumSize = new Size(RowW, 0), Location = new Point(0, 264), BackColor = Bg, Visible = false };
            studio.Controls.Add(restartHint);

            wheel.ColorChanged += delegate { if (!syncing) PushColor(wheel.Color, true); };
            bright.ValueChanged += delegate { if (!syncing) wheel.Brightness = bright.Value / 100.0; };
            hex.TextChanged += delegate
            {
                if (syncing) return;
                string t = hex.Text.Trim().TrimStart('#');
                int n;
                if (t.Length == 6 && int.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out n))
                {
                    syncing = true;
                    wheel.SetColor(Rgb(n), false);
                    syncing = false;
                    PushColor(wheel.Color, false);
                }
            };
            refreshers.Add(delegate { RefreshChips(); SelectRole(roleIndex); });
            SelectRole(0);
        }

        void AddRole(FlowLayoutPanel chips, string name, string description, bool needsRestart, Func<int> get, Action<int> set, Action reset)
        {
            var role = new ColorRole { Name = name, Description = description, NeedsRestart = needsRestart, Get = get, Set = set, Reset = reset };
            role.Chip = new Dot(true) { Caption = name, Fill = Rgb(get()), Margin = new Padding(0, 0, 6, 6) };
            int index = roles.Count;
            role.Chip.Click += delegate { SelectRole(index); };
            roles.Add(role);
            chips.Controls.Add(role.Chip);
        }

        void RefreshChips()
        {
            foreach (var r in roles) { r.Chip.Fill = Rgb(r.Get()); r.Chip.Invalidate(); }
        }

        void SelectRole(int index)
        {
            if (index < 0 || index >= roles.Count) return;
            roleIndex = index;
            for (int i = 0; i < roles.Count; i++) { roles[i].Chip.Selected = i == index; roles[i].Chip.Invalidate(); }
            roleNote.Text = roles[index].Description;
            restartHint.Visible = false;
            syncing = true;
            wheel.SetColor(Rgb(roles[index].Get()), false);
            syncing = false;
            Sync(wheel.Color, true);
        }

        // The wheel (or the brightness bar, the code box or a quick colour) gave a new colour.
        void PushColor(Color c, bool updateHex)
        {
            var role = roles[roleIndex];
            role.Set(ToInt(c));
            role.Chip.Fill = c;
            role.Chip.Invalidate();
            Sync(c, updateHex);
            if (role.NeedsRestart) restartHint.Visible = true;
            Touched();
        }

        void Sync(Color c, bool updateHex)
        {
            bool was = syncing;
            syncing = true;
            if (updateHex) hex.Text = Custom.HexText(ToInt(c));
            rgbText.Text = "R " + c.R + "     G " + c.G + "     B " + c.B;
            bright.GradFrom = Color.Black;
            bright.GradTo = ColorWheel.FromHsv(wheel.Hue, wheel.Sat, 1);
            bright.Value = (int)Math.Round(wheel.Brightness * 100);
            bright.Invalidate();
            syncing = was;
        }

        void BuildOpening()
        {
            var f = Page("Opening", "Opening", "How the island opens and closes.");
            Section(f, "Mouse");
            ToggleRow(f, "Open when I rest the mouse on it", null, delegate { return Custom.OpenOnHover; }, delegate(bool v) { Custom.OpenOnHover = v; });
            SliderRow(f, "Hover delay", "How long the mouse rests on it before it opens.", 0, 1000, delegate { return Custom.HoverDelay; }, delegate(int v) { Custom.HoverDelay = v; }, delegate(int v) { return v + " ms"; });
            ToggleRow(f, "Open when I click it", null, delegate { return Custom.OpenOnClick; }, delegate(bool v) { Custom.OpenOnClick = v; });
            SliderRow(f, "Close delay", "How long after the mouse leaves before it closes.", 100, 5000, delegate { return Custom.LeaveDelay; }, delegate(int v) { Custom.LeaveDelay = v; }, delegate(int v) { return v + " ms"; });

            ToggleRow(f, "Scroll on the island to change the volume", "Roll the mouse wheel over the closed island.", delegate { return Custom.ScrollVolume; }, delegate(bool v) { Custom.ScrollVolume = v; });
            Section(f, "Middle click on the island");
            var middle = Combo(f, new object[] { "Do nothing", "Play or pause the song", "Next song" }, 260);
            middle.SelectedIndexChanged += delegate { if (loading) return; Custom.MiddleClick = middle.SelectedIndex; Touched(); };
            refreshers.Add(delegate { middle.SelectedIndex = Math.Max(0, Math.Min(2, Custom.MiddleClick)); });

            Section(f, "Tab it opens on");
            var tab = Combo(f, new object[] { "The one I used last", "Media", "Controls", "Stats", "Clipboard", "Shelf", "Timer", "Calendar", "Tools", "Code" }, 260);
            tab.SelectedIndexChanged += delegate { if (loading) return; Custom.StartTab = tab.SelectedIndex - 1; Touched(); };
            refreshers.Add(delegate { tab.SelectedIndex = Math.Max(0, Math.Min(9, Custom.StartTab + 1)); });

            Section(f, "Keyboard shortcut that opens and closes it");
            var row = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Bg, Margin = new Padding(0, 6, 0, 0) };
            var ctrl = Check("Ctrl"); var alt = Check("Alt"); var shift = Check("Shift"); var win = Check("Win");
            var key = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Card, ForeColor = Ink, Width = 90 };
            key.Items.AddRange(KeyNames);
            EventHandler hot = delegate
            {
                if (loading) return;
                int mods = (alt.Checked ? 1 : 0) | (ctrl.Checked ? 2 : 0) | (shift.Checked ? 4 : 0) | (win.Checked ? 8 : 0);
                if (mods == 0) return;    // with none of Ctrl, Alt, Shift and Win it would take over a normal key
                Custom.HotMods = mods;
                Custom.HotKey = KeyCodes[Math.Max(0, key.SelectedIndex)];
                Touched();
            };
            ctrl.CheckedChanged += hot; alt.CheckedChanged += hot; shift.CheckedChanged += hot; win.CheckedChanged += hot; key.SelectedIndexChanged += hot;
            row.Controls.Add(ctrl); row.Controls.Add(alt); row.Controls.Add(shift); row.Controls.Add(win); row.Controls.Add(key);
            f.Controls.Add(row);
            Hint(f, "Pick at least one of Ctrl, Alt, Shift and Win. If another program already uses the shortcut it will not work, and Ctrl+Alt+Space is used instead. Ctrl+Alt+H hides or shows the island.");
            refreshers.Add(delegate
            {
                ctrl.Checked = (Custom.HotMods & 2) != 0; alt.Checked = (Custom.HotMods & 1) != 0;
                shift.Checked = (Custom.HotMods & 4) != 0; win.Checked = (Custom.HotMods & 8) != 0;
                int idx = Array.IndexOf(KeyCodes, Custom.HotKey);
                key.SelectedIndex = idx < 0 ? 0 : idx;
            });
        }

        void BuildNotifications()
        {
            var f = Page("Notifications", "Notifications", "What a notification looks like and which ones appear.");
            Section(f, "Pop-ups");
            ToggleRow(f, "Show Windows notifications in the island", null, delegate { return Vitreous.App.Options.Notifications; }, delegate(bool v) { if (v != Vitreous.App.Options.Notifications) Vitreous.App.SetNotifications(v); });
            SliderRow(f, "How long a notification stays", null, 10, 150, delegate { return Custom.NoteTenths; }, delegate(int v) { Custom.NoteTenths = v; }, delegate(int v) { return (v / 10.0).ToString("0.0", CultureInfo.InvariantCulture) + " seconds"; });
            ToggleRow(f, "Show the message text", "Turn off to show only the app and the title.", delegate { return Custom.NoteBody; }, delegate(bool v) { Custom.NoteBody = v; });
            ToggleRow(f, "Play a sound", "A soft system sound when a notification arrives.", delegate { return Custom.NoteSound; }, delegate(bool v) { Custom.NoteSound = v; });
            Section(f, "Apps to leave out");
            var block = new TextBox { Width = RowW, BackColor = Card, ForeColor = Ink, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 6, 0, 0) };
            block.TextChanged += delegate { if (loading) return; Custom.NoteBlock = block.Text; Touched(); };
            f.Controls.Add(block);
            Hint(f, "Type app names separated by commas, for example: Discord, Slack. Part of a name is enough.");
            refreshers.Add(delegate { block.Text = Custom.NoteBlock; });
            var test = Btn("Show a test notification", 0, delegate { FlushNow(); Vitreous.App.TestNotification(); }, false);
            test.Margin = new Padding(0, 12, 0, 0);
            f.Controls.Add(test);
            Section(f, "Other pop-ups");
            SliderRow(f, "Volume, brightness and other pop-ups", "How long they stay.", 30, 400, delegate { return Custom.PopupPercent; }, delegate(int v) { Custom.PopupPercent = v; }, delegate(int v) { return v + "% of normal"; });
            ToggleRow(f, "Caps Lock pop-up", "Shows when Caps Lock turns on or off.", delegate { return Vitreous.App.Options.CapsLock; }, delegate(bool v) { if (v != Vitreous.App.Options.CapsLock) Vitreous.App.SetCapsLock(v); });
        }

        void BuildTimerPage()
        {
            var f = Page("Timer", "Timer alarm", "What happens when the timer or a focus session ends.");
            SliderRow(f, "Ring for", "How long the alarm rings. Click the island to stop it sooner.", 3, 120, delegate { return Custom.RingSeconds; }, delegate(int v) { Custom.RingSeconds = v; }, delegate(int v) { return v + " seconds"; });
            ToggleRow(f, "Keep ringing until I stop it", "It still stops by itself after 5 minutes.", delegate { return Custom.RingForever; }, delegate(bool v) { Custom.RingForever = v; });
            Section(f, "Sound");
            var sound = Combo(f, new object[0], 320);
            var names = new List<string>();
            try
            {
                string media = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Media");
                foreach (string file in Directory.GetFiles(media, "*.wav")) names.Add(Path.GetFileName(file));
            }
            catch (Exception) { }
            names.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string n in names) sound.Items.Add(n);
            sound.SelectedIndexChanged += delegate { if (loading || sound.SelectedItem == null) return; Custom.RingSound = (string)sound.SelectedItem; Touched(); };
            refreshers.Add(delegate { sound.SelectedIndex = sound.Items.IndexOf(Custom.RingSound); });
            Hint(f, "The sounds that come with Windows.");
            var play = Btn("Play it", 0, delegate { FlushNow(); Vitreous.App.TestRing(); }, false);
            play.Margin = new Padding(0, 10, 0, 0);
            f.Controls.Add(play);
        }

        void BuildPerformance()
        {
            var f = Page("Performance", "Performance", "Make Vitreous lighter on your PC and your battery.");
            Section(f, "Smoothness");
            var fps = Combo(f, new object[] { "Automatic (what this version was made for)", "30 frames a second", "60 frames a second", "90 frames a second", "120 frames a second", "144 frames a second" }, 330);
            int[] values = { 0, 30, 60, 90, 120, 144 };
            fps.SelectedIndexChanged += delegate { if (loading) return; Custom.Fps = values[Math.Max(0, fps.SelectedIndex)]; Touched(); };
            refreshers.Add(delegate { int i = Array.IndexOf(values, Custom.Fps); fps.SelectedIndex = i < 0 ? 0 : i; });
            Hint(f, "Lower uses less power and CPU. Animations already moving finish at the old speed.");
            ToggleRow(f, "Battery saver", "Uses 30 frames a second while your laptop is running on battery.", delegate { return Custom.BatterySaver; }, delegate(bool v) { Custom.BatterySaver = v; });
            Section(f, "Memory");
            ToggleRow(f, "Give memory back when idle", "Frees memory a few seconds after the island closes.", delegate { return Custom.TrimMemory; }, delegate(bool v) { Custom.TrimMemory = v; });
        }

        void BuildLyrics()
        {
            var f = Page("Lyrics", "Lyrics", "The scrolling lyrics in the Media tab.");
            ToggleRow(f, "Show lyrics", "Looks them up for the song that is playing. Turn off to never look them up.", delegate { return Custom.Lyrics; }, delegate(bool v) { Custom.Lyrics = v; });
            ToggleRow(f, "Show the lyrics first", "When a song has lyrics, open the Media tab on them instead of the player.", delegate { return Custom.LyricsFirst; }, delegate(bool v) { Custom.LyricsFirst = v; });
            ToggleRow(f, "Light up the words as they are sung", "Turn off to show the whole line at once.", delegate { return Custom.WordFill; }, delegate(bool v) { Custom.WordFill = v; });
            SliderRow(f, "Text size", null, 12, 28, delegate { return Custom.LyricSize; }, delegate(int v) { Custom.LyricSize = v; }, delegate(int v) { return v + " pt"; });
        }

        void BuildMotion()
        {
            var f = Page("Motion", "Motion", "How fast the island moves.");
            SliderRow(f, "Animation speed", "Opening, closing, tabs and fades. 100% is normal.", 40, 250, delegate { return Custom.SpeedPercent; }, delegate(int v) { Custom.SpeedPercent = v; }, delegate(int v) { return v + "%"; });
        }

        void BuildBehaviour()
        {
            var f = Page("Behaviour", "Behaviour", "When it shows, what it remembers, and sharing your style.");
            Section(f, "Position");
            SliderRow(f, "Distance from the top of the screen", "Float it away from the edge, or push it right up to it.", 0, 30, delegate { return Custom.TopGap; }, delegate(int v) { Custom.TopGap = v; }, delegate(int v) { return v + " px"; });
            Section(f, "Showing and hiding");
            ToggleRow(f, "Hide in full screen and games", "The island disappears while a game, video or other full-screen app is in front.", delegate { return Vitreous.App.Options.HideInFullScreen; }, delegate(bool v) { if (v != Vitreous.App.Options.HideInFullScreen) Vitreous.App.SetHideInFullScreen(v); });
            ToggleRow(f, "Hide the island", "Keeps it hidden all the time. Ctrl+Alt+H or the tray icon bring it back.", delegate { return Vitreous.App.Options.HideIsland; }, delegate(bool v) { if (v != Vitreous.App.Options.HideIsland) Vitreous.App.SetHideIsland(v); });
            ToggleRow(f, "Start Vitreous when I sign in", null, delegate { return Vitreous.App.StartsWithWindows; }, delegate(bool v) { if (v != Vitreous.App.StartsWithWindows) Vitreous.App.SetStartup(v); });
            Section(f, "Memory");
            ToggleRow(f, "Clipboard history", "Remembers the text and images you copy, on this PC only.", delegate { return Vitreous.App.Options.ClipboardHistory; }, delegate(bool v) { if (v != Vitreous.App.Options.ClipboardHistory) Vitreous.App.SetClipboardHistory(v); });
            Section(f, "Share your style");
            Hint(f, "Copy all your customization as text and send it to a friend. They press \"Paste a style\" to get the same look.");
            var row = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Bg, Margin = new Padding(0, 8, 0, 0) };
            row.Controls.Add(Btn("Copy my style", 0, delegate
            {
                try { Clipboard.SetText(Custom.Export()); MessageBox.Show(this, "Your style is on the clipboard.", "Copied"); }
                catch (Exception) { MessageBox.Show(this, "Could not reach the clipboard. Try again.", "Copy my style"); }
            }, false));
            row.Controls.Add(Btn("Paste a style", 0, delegate
            {
                int n = 0;
                try { n = Custom.Import(Clipboard.GetText()); } catch (Exception) { }
                if (n == 0) { MessageBox.Show(this, "There is no style on the clipboard.", "Paste a style"); return; }
                Reload();
                Touched();
            }, false));
            f.Controls.Add(row);
        }

        // ---------------------------------------------------------------- building blocks

        void Section(FlowLayoutPanel f, string text)
        {
            f.Controls.Add(new Label { Text = text.ToUpperInvariant(), ForeColor = Color.FromArgb(0x7A, 0x7A, 0x8A), Font = new Font("Segoe UI Semibold", 8.5f), AutoSize = true, Margin = new Padding(0, 18, 0, 0), BackColor = Bg });
        }

        void Hint(FlowLayoutPanel f, string text)
        {
            f.Controls.Add(new Label { Text = text, ForeColor = Dim, Font = new Font("Segoe UI", 8.75f), AutoSize = true, MaximumSize = new Size(RowW, 0), Margin = new Padding(0, 1, 0, 2), BackColor = Bg });
        }

        Button Btn(string text, int width, Action click, bool primary)
        {
            var b = new Button { Text = text, FlatStyle = FlatStyle.Flat, ForeColor = primary ? Color.FromArgb(0x1A, 0x14, 0x04) : Ink, BackColor = primary ? brand : Card, Cursor = Cursors.Hand, Margin = new Padding(0, 0, 8, 8), Height = 34, UseVisualStyleBackColor = false };
            if (width > 0) b.Width = width; else { b.AutoSize = true; b.Padding = new Padding(10, 2, 10, 2); }
            b.FlatAppearance.BorderColor = primary ? brand : Line;
            b.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(Math.Min(255, brand.R + 22), Math.Min(255, brand.G + 22), Math.Min(255, brand.B + 22)) : Color.FromArgb(0x34, 0x34, 0x42);
            b.Click += delegate { click(); };
            return b;
        }

        CheckBox Check(string text)
        {
            return new CheckBox { Text = text, AutoSize = true, ForeColor = Ink, BackColor = Bg, FlatStyle = FlatStyle.Flat, Margin = new Padding(0, 4, 12, 0) };
        }

        ComboBox Combo(FlowLayoutPanel f, object[] items, int width)
        {
            var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Card, ForeColor = Ink, Width = width, Margin = new Padding(0, 6, 0, 0) };
            c.Items.AddRange(items);
            f.Controls.Add(c);
            return c;
        }

        void SliderRow(FlowLayoutPanel f, string title, string detail, int min, int max, Func<int> get, Action<int> set, Func<int, string> format)
        {
            if (format == null) format = delegate(int v) { return v.ToString(CultureInfo.InvariantCulture); };
            var head = new Panel { Width = RowW, Height = 24, Margin = new Padding(0, 14, 0, 0), BackColor = Bg };
            head.Controls.Add(new Label { Text = title, ForeColor = Ink, Font = new Font("Segoe UI Semibold", 10f), AutoSize = true, Location = new Point(0, 1), BackColor = Bg });
            var value = new Label { ForeColor = brand, AutoSize = false, TextAlign = ContentAlignment.MiddleRight, Size = new Size(220, 22), Location = new Point(RowW - 220, 1), BackColor = Bg };
            head.Controls.Add(value);
            f.Controls.Add(head);
            if (detail != null) Hint(f, detail);
            var slider = new DarkSlider { Minimum = min, Maximum = max, Width = RowW + 8, Accent = brand, Margin = new Padding(-8, 2, 0, 0) };
            slider.Value = Math.Max(min, Math.Min(max, get()));
            Action show = delegate { value.Text = format(slider.Value); };
            show();
            slider.ValueChanged += delegate { show(); if (loading) return; set(slider.Value); Touched(); };
            f.Controls.Add(slider);
            refreshers.Add(delegate { slider.Value = Math.Max(min, Math.Min(max, get())); show(); });
        }

        void ToggleRow(FlowLayoutPanel f, string text, string detail, Func<bool> get, Action<bool> set)
        {
            var t = new ToggleSwitch { Text = text, Width = RowW, Accent = brand, Checked = get(), Margin = new Padding(0, 12, 0, 0) };
            t.CheckedChanged += delegate { if (loading) return; set(t.Checked); Touched(); };
            f.Controls.Add(t);
            if (detail != null)
            {
                var n = new Label { Text = detail, ForeColor = Dim, Font = new Font("Segoe UI", 8.75f), AutoSize = true, MaximumSize = new Size(RowW - 56, 0), Margin = new Padding(56, 0, 0, 2), BackColor = Bg };
                f.Controls.Add(n);
            }
            refreshers.Add(delegate { t.Checked = get(); });
        }
    }
}
#endif
