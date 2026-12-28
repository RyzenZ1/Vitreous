// Vitreous: security helpers in the island. They only watch things on this PC and tell you in the notch.
//  - Clipboard guard: warns when you copy something that looks like a key, token or password.
//  - Network alerts: VPN connected or lost, Wi-Fi changed, offline.
//  - USB drive alerts: a drive was plugged in or removed.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

static class Guard
{
    static readonly KeyValuePair<string, Regex>[] rules = MakeRules();

    static KeyValuePair<string, Regex> Rule(string what, string pattern)
    {
        return new KeyValuePair<string, Regex>(what, new Regex(pattern, RegexOptions.Compiled | RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(250)));
    }

    // The patterns are the ones that real keys follow, so ordinary text hardly ever matches.
    static KeyValuePair<string, Regex>[] MakeRules()
    {
        return new[]
        {
            Rule("a private key", @"-----BEGIN (?:RSA |EC |OPENSSH |DSA |PGP |ENCRYPTED )?PRIVATE KEY(?: BLOCK)?-----"),
            Rule("an AWS key", @"\b(?:AKIA|ASIA)[0-9A-Z]{16}\b"),
            Rule("a GitHub token", @"\b(?:gh[pousr]_[A-Za-z0-9]{36,}|github_pat_[A-Za-z0-9_]{50,})\b"),
            Rule("an API key", @"\bsk-(?:ant-|proj-)?[A-Za-z0-9_\-]{20,}"),
            Rule("a Slack token", @"\bxox[baprs]-[A-Za-z0-9\-]{10,}"),
            Rule("a Google API key", @"\bAIza[0-9A-Za-z_\-]{35}\b"),
            Rule("a Stripe key", @"\b[sr]k_(?:live|test)_[0-9A-Za-z]{16,}"),
            Rule("a login token (JWT)", @"\beyJ[A-Za-z0-9_\-]{8,}\.eyJ[A-Za-z0-9_\-]{8,}\.[A-Za-z0-9_\-]{8,}"),
            Rule("a link with a password in it", @"\b[a-z][a-z0-9+.\-]*://[^/\s:@]+:[^/\s@]+@"),
            Rule("a password or secret", @"(?:password|passwd|secret|api[_\-]?key|access[_\-]?token|auth[_\-]?token)[""']?\s*[:=]\s*[""']?[^\s""']{6,}")
        };
    }

    // What the text looks like ("an AWS key"), or null when it looks ordinary.
    public static string Looks(string text)
    {
        if (string.IsNullOrEmpty(text) || text.Length < 12) return null;
        if (text.Length > 20000) text = text.Substring(0, 20000);
        foreach (var rule in rules)
        {
            try { if (rule.Value.IsMatch(text)) return rule.Key; }
            catch (RegexMatchTimeoutException) { }
        }
        return null;
    }
}

static class NetWatch
{
    static readonly Regex vpnName = new Regex(@"vpn|wireguard|wintun|openvpn|tap-windows|tailscale|nordlynx|warp|proton|mullvad|anyconnect|globalprotect|fortinet|forticlient|pangp|expressvpn|surfshark|windscribe|cyberghost|private internet", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    static readonly Regex notVpn = new Regex(@"teredo|isatap|6to4|hyper-v|vmware|virtualbox|vethernet|loopback|bluetooth|wi-fi direct", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public sealed class State { public bool Online, Vpn; public string VpnName = "", Wifi = ""; }

    // A network adapter that is a VPN: by its name, or by being a tunnel or dial-up type, but not Windows' own IPv6 tunnels.
    public static bool IsVpn(bool up, string name, string description, bool tunnelOrDialUp)
    {
        if (!up) return false;
        string both = (name ?? "") + " " + (description ?? "");
        if (notVpn.IsMatch(both)) return false;
        return tunnelOrDialUp || vpnName.IsMatch(both);
    }

    public static string ParseSsid(string output)
    {
        var m = Regex.Match(output ?? "", @"^\s*SSID\s*:\s*(.+?)\s*$", RegexOptions.Multiline);
        return m.Success ? m.Groups[1].Value : "";
    }

    static string Netsh()
    {
        try
        {
            var psi = new ProcessStartInfo("netsh", "wlan show interfaces") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
            using (var p = Process.Start(psi))
            {
                string text = p.StandardOutput.ReadToEnd();
                if (!p.WaitForExit(3000)) { try { p.Kill(); } catch (Exception) { } }
                return text;
            }
        }
        catch (Exception) { return ""; }
    }

    public static State Snapshot()
    {
        var s = new State();
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            bool up = nic.OperationalStatus == OperationalStatus.Up;
            bool tunnel = nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel || nic.NetworkInterfaceType == NetworkInterfaceType.Ppp;
            if (IsVpn(up, nic.Name, nic.Description, tunnel)) { s.Vpn = true; if (s.VpnName.Length == 0) s.VpnName = nic.Name; continue; }
            if (!up || tunnel) continue;
            try
            {
                foreach (var gateway in nic.GetIPProperties().GatewayAddresses)
                {
                    string a = gateway.Address.ToString();
                    if (a != "0.0.0.0" && a != "::") s.Online = true;
                }
            }
            catch (Exception) { }
        }
        s.Wifi = ParseSsid(Netsh());
        return s;
    }

    // What changed, most important first: { kind, title, detail }.
    public static List<string[]> Changes(State before, State now)
    {
        var list = new List<string[]>();
        if (before.Vpn && !now.Vpn) list.Add(new[] { "vpnoff", "VPN disconnected", "Your traffic no longer goes through it" });
        if (before.Online && !now.Online) list.Add(new[] { "offline", "You are offline", "" });
        if (!before.Vpn && now.Vpn) list.Add(new[] { "vpnon", "VPN connected", now.VpnName });
        if (now.Wifi.Length > 0 && before.Wifi != now.Wifi) list.Add(new[] { "wifi", "Wi-Fi changed", now.Wifi });
        if (!before.Online && now.Online) list.Add(new[] { "online", "Back online", now.Wifi });
        return list;
    }
}

partial class Island
{
    string guardLast = "";
    DateTime guardLastAt = DateTime.MinValue;
    NetWatch.State netState;
    DispatcherTimer netDebounce, usbTimer;
    Dictionary<string, string> usbSeen;
    bool usbBusy;

#if FRIENDS
    static bool HistoryOn() { return Vitreous.App.Options.ClipboardHistory; }
#else
    static bool HistoryOn() { return true; }
#endif

    void Alert(string glyph, Brush colour, string title, string detail)
    {
        var p = MakePopup(glyph, colour, title, false);
        p.Value.Text = detail;
        p.Value.Foreground = UI.Dim;
        ShowPopup(p.Root, 380, PopH, 4500, true);
    }

    // ---- clipboard guard

    void GuardClipboard(string text)
    {
        if (!Custom.GuardClip) return;
        string what = Guard.Looks(text);
        if (what == null) return;
        string key = text.Length + ":" + text.GetHashCode();
        if (key == guardLast && (DateTime.Now - guardLastAt).TotalSeconds < 15) return;    // the same copy, seen again
        guardLast = key;
        guardLastAt = DateTime.Now;
        Alert("\uE72E", UI.Orange, "Copied " + what, Custom.GuardClear ? "The clipboard clears in 30 seconds" : "Be careful where you paste it");
        if (Custom.GuardClear) Later(30000, delegate { ClearClipboardIf(text); });
    }

    // Only if it still holds what was copied, so that something copied since is left alone.
    void ClearClipboardIf(string text)
    {
        try
        {
            if (!Clipboard.ContainsText() || Clipboard.GetText() != text) return;
            ignoreClipUntil = DateTime.Now.AddSeconds(2);
            Clipboard.Clear();
        }
        catch (Exception) { }
    }

    // ---- network and USB

    void InitGuard()
    {
        netDebounce = MakeTimer(1500, delegate { netDebounce.Stop(); CheckNetwork(false); });
        NetworkChange.NetworkAddressChanged += delegate { Ui(delegate { netDebounce.Stop(); netDebounce.Start(); }); };
        NetworkChange.NetworkAvailabilityChanged += delegate { Ui(delegate { netDebounce.Stop(); netDebounce.Start(); }); };
        CheckNetwork(true);
        usbTimer = MakeTimer(2500, delegate { CheckUsb(); });
        usbTimer.Start();
    }

    void CheckNetwork(bool baseline)
    {
        ThreadPool.QueueUserWorkItem(delegate
        {
            NetWatch.State now = null;
            try { now = NetWatch.Snapshot(); } catch (Exception ex) { Store.Log("network check: " + ex.Message); }
            if (now == null) return;
            Ui(delegate
            {
                var before = netState;
                netState = now;
                if (baseline || before == null || !Custom.NetAlerts) return;
                var changes = NetWatch.Changes(before, now);
                if (changes.Count == 0) return;
                string kind = changes[0][0];
                bool bad = kind == "vpnoff" || kind == "offline";
                Alert(kind.StartsWith("vpn") ? "\uE72E" : "\uE774", bad ? UI.Orange : kind == "wifi" ? UI.Fg : UI.Green, changes[0][1], changes[0][2]);
            });
        });
    }

    static string Describe(DriveInfo d)
    {
        string label = string.IsNullOrEmpty(d.VolumeLabel) ? "USB drive" : d.VolumeLabel;
        return d.Name + "  " + label + ", " + (d.TotalSize / 1073741824.0).ToString("0.#") + " GB";
    }

    void CheckUsb()
    {
        if (usbBusy) return;
        usbBusy = true;
        ThreadPool.QueueUserWorkItem(delegate
        {
            var now = new Dictionary<string, string>();
            try
            {
                foreach (var d in DriveInfo.GetDrives())
                {
                    try { if (d.DriveType == DriveType.Removable && d.IsReady) now[d.Name] = Describe(d); }
                    catch (Exception) { }
                }
            }
            catch (Exception) { }
            Ui(delegate
            {
                usbBusy = false;
                var before = usbSeen;
                usbSeen = now;
                if (before == null || !Custom.UsbAlerts) return;
                foreach (var pair in now) if (!before.ContainsKey(pair.Key)) { Alert("\uE88E", UI.Orange, "USB drive connected", pair.Value); return; }
                foreach (var pair in before) if (!now.ContainsKey(pair.Key)) { Alert("\uE88E", UI.Fg, "USB drive removed", pair.Key); return; }
            });
        });
    }
}
