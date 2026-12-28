// Vitreous: the icons of Claude Code and Codex.
//
// No brand artwork is shipped here. The real icons are read from what is already on this PC, in this order:
//  1. a picture you chose in Customize > Code (kept in %LOCALAPPDATA%\Vitreous\icons),
//  2. the installed Claude or Codex desktop app,
//  3. the Claude Code or Codex extension of VS Code or Cursor.
// When there is none of these, a plain coloured letter badge is shown.

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

static class AgentIcons
{
    static readonly ImageSource[] icons = new ImageSource[2];
    static readonly object sync = new object();
    static int generation;
    static bool started;

    // Raised on a background thread when an icon has been found or changed.
    public static event Action Changed;

    static string Folder { get { return Path.Combine(Custom.DataFolder(), "icons"); } }
    static string Name(AgentKind kind) { return kind == AgentKind.Claude ? "claude" : "codex"; }

    // The icon, or null while it is being looked for or when there is none.
    public static ImageSource Picture(AgentKind kind)
    {
        lock (sync)
        {
            if (!started) { started = true; Load(); }
            return icons[(int)kind];
        }
    }

    // Something to put on a button: the icon, or the letter badge.
    public static FrameworkElement Element(AgentKind kind, double size)
    {
        ImageSource picture = Picture(kind);
        if (picture != null)
        {
            // a soft plate behind the picture, so that a dark icon does not look like a hole
            var image = new Image { Source = picture, Stretch = Stretch.Uniform, Margin = new Thickness(size * 0.1) };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.Fant);
            return new Border { Width = size, Height = size, CornerRadius = new CornerRadius(size * 0.3), Background = UI.ChipFill, BorderBrush = UI.ChipEdge, BorderThickness = new Thickness(1), Child = image };
        }
        var fill = kind == AgentKind.Claude
            ? new LinearGradientBrush(Color.FromRgb(0xFF, 0x9F, 0x5A), Color.FromRgb(0xE0, 0x4F, 0x5F), 45)
            : new LinearGradientBrush(Color.FromRgb(0x3D, 0xD6, 0xC6), Color.FromRgb(0x3B, 0x6C, 0xF6), 45);
        var letter = new TextBlock
        {
            Text = kind == AgentKind.Claude ? "C" : "Cx", Foreground = Brushes.White, FontWeight = FontWeights.Bold,
            FontSize = size * (kind == AgentKind.Claude ? 0.68 : 0.52), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        };
        return new Border { Width = size, Height = size, CornerRadius = new CornerRadius(size * 0.3), Background = fill, Child = letter };
    }

    // Uses a picture of your choice. Returns null, or why it could not.
    public static string Choose(AgentKind kind, string file)
    {
        try
        {
            if (FromFile(file) == null) return "That file could not be read as a picture. Use a PNG or ICO file.";
            Directory.CreateDirectory(Folder);
            Forget(kind);
            string extension = Path.GetExtension(file).ToLowerInvariant();
            File.Copy(file, Path.Combine(Folder, Name(kind) + (extension == ".ico" ? ".ico" : ".png")), true);
            Load();
            return null;
        }
        catch (Exception ex) { return "Could not use that picture: " + ex.Message; }
    }

    public static void Forget(AgentKind kind)
    {
        foreach (string extension in new[] { ".png", ".ico" })
        {
            try { File.Delete(Path.Combine(Folder, Name(kind) + extension)); } catch (Exception) { }
        }
        Load();
    }

    // Looking through installed apps takes a moment, so it is done away from the island.
    static void Load()
    {
        int mine = Interlocked.Increment(ref generation);
        var thread = new Thread(delegate()
        {
            foreach (AgentKind kind in new[] { AgentKind.Claude, AgentKind.Codex })
            {
                ImageSource found = null;
                try { found = Chosen(kind) ?? InstalledApp(kind) ?? Extension(kind); }
                catch (Exception) { }
                lock (sync) { if (mine != generation) return; icons[(int)kind] = found; }
                var changed = Changed;
                if (changed != null) changed();
            }
        });
        thread.IsBackground = true;
        thread.SetApartmentState(ApartmentState.STA);    // the Windows shell wants this
        thread.Start();
    }

    static ImageSource FromFile(string file)
    {
        try
        {
            if (!File.Exists(file) || new FileInfo(file).Length > 4 * 1024 * 1024) return null;
            using (var stream = new MemoryStream(File.ReadAllBytes(file)))
            {
                var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                BitmapFrame best = null;
                foreach (BitmapFrame frame in decoder.Frames)    // an .ico holds several sizes
                    if (best == null || frame.PixelWidth > best.PixelWidth) best = frame;
                if (best == null) return null;
                best.Freeze();
                return best;
            }
        }
        catch (Exception) { return null; }
    }

    static ImageSource Chosen(AgentKind kind)
    {
        return FromFile(Path.Combine(Folder, Name(kind) + ".png")) ?? FromFile(Path.Combine(Folder, Name(kind) + ".ico"));
    }

    // ---- the installed desktop app, as the Start menu knows it

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(ShellSize size, int flags, out IntPtr bitmap);
    }

    [StructLayout(LayoutKind.Sequential)] struct ShellSize { public int Width, Height; }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string path, IntPtr bind, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory item);

    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);

    static object Call(object target, string member, BindingFlags how, params object[] args)
    {
        return target.GetType().InvokeMember(member, how, null, target, args);
    }

    static ImageSource InstalledApp(AgentKind kind)
    {
        Type type = Type.GetTypeFromProgID("Shell.Application");
        if (type == null) return null;
        object apps = Call(Activator.CreateInstance(type), "NameSpace", BindingFlags.InvokeMethod, "shell:AppsFolder");
        if (apps == null) return null;
        object items = Call(apps, "Items", BindingFlags.InvokeMethod);
        int count = Convert.ToInt32(Call(items, "Count", BindingFlags.GetProperty));
        string wanted = Name(kind);
        for (int i = 0; i < count; i++)
        {
            object item = Call(items, "Item", BindingFlags.InvokeMethod, i);
            string title = item == null ? null : Call(item, "Name", BindingFlags.GetProperty) as string;
            if (title == null || !string.Equals(title.Trim(), wanted, StringComparison.OrdinalIgnoreCase)) continue;
            var iid = typeof(IShellItemImageFactory).GUID;
            IShellItemImageFactory factory;
            SHCreateItemFromParsingName("shell:AppsFolder\\" + (string)Call(item, "Path", BindingFlags.GetProperty), IntPtr.Zero, ref iid, out factory);
            IntPtr bitmap;
            if (factory.GetImage(new ShellSize { Width = 128, Height = 128 }, 0x4, out bitmap) != 0 || bitmap == IntPtr.Zero) continue;    // SIIGBF_ICONONLY
            try
            {
                var picture = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(bitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                picture.Freeze();
                return picture;
            }
            finally { DeleteObject(bitmap); }
        }
        return null;
    }

    // ---- the icon that the editor extension shows for itself

    static ImageSource Extension(AgentKind kind)
    {
        string prefix = kind == AgentKind.Claude ? "anthropic.claude-code-" : "openai.chatgpt-";
        foreach (string editor in new[] { ".vscode", ".cursor", ".vscode-insiders" })
        {
            string root = Path.Combine(AgentTools.Home(), editor, "extensions");
            if (!Directory.Exists(root)) continue;
            string[] folders = Directory.GetDirectories(root, prefix + "*");
            Array.Sort(folders, delegate(string a, string b) { return Directory.GetLastWriteTimeUtc(b).CompareTo(Directory.GetLastWriteTimeUtc(a)); });
            foreach (string folder in folders)
            {
                string manifest = Path.Combine(folder, "package.json");
                if (!File.Exists(manifest)) continue;
                var d = Json.Parse(File.ReadAllText(manifest)) as Dictionary<string, object>;
                string icon = Json.Str(d, "icon");
                if (string.IsNullOrEmpty(icon)) continue;
                string file = Path.GetFullPath(Path.Combine(folder, icon.Replace('/', Path.DirectorySeparatorChar)));
                if (!file.StartsWith(Path.GetFullPath(folder) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
                ImageSource picture = FromFile(file);
                if (picture != null) return picture;
            }
        }
        return null;
    }
}
