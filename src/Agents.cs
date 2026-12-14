// Vitreous: talking to Claude Code and Codex.
//
// Two things happen here, and neither one needs anything but the two programs' own command lines:
//  1. Prompting. A prompt typed in the island is handed to "claude -p" or "codex exec" (the programs' own
//     non-interactive modes) in the project folder you chose. They print what they are doing as one line of
//     JSON per step, and that is turned into the status and activity shown in the island.
//  2. Watching. Claude Code hooks and Codex's notify setting can tell Vitreous when a session you run yourself in
//     a terminal finishes or needs you. They call "Vitreous.exe --agent-event claude|codex", which drops a small
//     file in %LOCALAPPDATA%\Vitreous\agents\events, and the island picks it up.
//
// Each program can use its own account, or be connected through Free Claude Code (its fcc-claude / fcc-codex
// launchers) or through a FreeLLMAPI server (environment variables and -c overrides for that one run only;
// no settings file is changed). Vitreous itself only talks to the FreeLLMAPI address you set, to check it.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

enum AgentKind { Claude = 0, Codex = 1 }

// What a program is connected through. The numbers are saved in the settings file.
static class AgentVia
{
    public const int Own = 0, Fcc = 1, FreeLlm = 2;
    public static int Of(AgentKind kind) { return kind == AgentKind.Claude ? Custom.ClaudeVia : Custom.CodexVia; }
    public static string Label(int via) { return via == Fcc ? "FCC" : via == FreeLlm ? "FreeLLMAPI" : ""; }
}

// The FreeLLMAPI key is kept encrypted for this Windows user, so the settings file never holds it in the clear.
static class Secrets
{
    public static string Protect(string plain)
    {
        if (string.IsNullOrEmpty(plain)) return "";
        try { return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(plain), null, DataProtectionScope.CurrentUser)); }
        catch (Exception) { return ""; }
    }

    public static string Unprotect(string stored)
    {
        if (string.IsNullOrEmpty(stored)) return "";
        try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(stored), null, DataProtectionScope.CurrentUser)); }
        catch (Exception) { return ""; }
    }
}

enum AgentState { Idle, Working, NeedsYou, Done, Error }

class AgentLine
{
    public DateTime Time;
    public string Kind;    // "you", "tool", "text", "info", "error"
    public string Text;
}

// ============================================================================ the state of one agent

class AgentSession
{
    public readonly AgentKind Kind;
    public readonly object Sync = new object();
    public AgentState State = AgentState.Idle;
    public string StatusText = "Ready";
    public string SessionId;
    public string Folder;
    public string RunKey = "";          // connection and folder of the conversation that can be continued
    public string LastError = "";
    public bool ShowCost = true;        // the price Claude Code works out means nothing for a free provider
    public string LastMessage = "";
    public string Source = "island";    // "island" for prompts typed here, "terminal" for sessions seen through hooks
    public DateTime Started;
    public DateTime Finished;
    public double CostUsd;
    public int Version;
    public readonly List<AgentLine> Lines = new List<AgentLine>();
    public readonly HashSet<string> Seen = new HashSet<string>();
    public event Action Changed;

    public AgentSession(AgentKind kind) { Kind = kind; }

    public string Name { get { return Kind == AgentKind.Claude ? "Claude Code" : "Codex"; } }

    public bool Busy { get { return State == AgentState.Working; } }

    public TimeSpan Elapsed
    {
        get
        {
            if (Started == DateTime.MinValue) return TimeSpan.Zero;
            DateTime end = State == AgentState.Working || Finished == DateTime.MinValue ? DateTime.Now : Finished;
            return end > Started ? end - Started : TimeSpan.Zero;
        }
    }

    void Raise()
    {
        var h = Changed;
        if (h != null) h();
    }

    public void Add(string kind, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        lock (Sync)
        {
            Lines.Add(new AgentLine { Time = DateTime.Now, Kind = kind, Text = text.Trim() });
            if (Lines.Count > 400) Lines.RemoveRange(0, Lines.Count - 300);
            Version++;
        }
        Raise();
    }

    public void Set(AgentState state, string text)
    {
        lock (Sync)
        {
            State = state;
            if (text != null) StatusText = text;
            Version++;
        }
        Raise();
    }

    // A new prompt. Continuing keeps what was said before.
    public void Begin(string prompt, string folder, bool fresh)
    {
        lock (Sync)
        {
            if (fresh) { Lines.Clear(); SessionId = null; Seen.Clear(); CostUsd = 0; LastMessage = ""; }
            Folder = folder;
            LastError = "";
            Started = DateTime.Now;
            Finished = DateTime.MinValue;
            State = AgentState.Working;
            StatusText = "Starting...";
            Source = "island";
            Version++;
        }
        Add("you", prompt);
    }

    public void Finish(string message)
    {
        lock (Sync)
        {
            if (!string.IsNullOrWhiteSpace(message))
            {
                if (message.Trim() != LastMessage) Lines.Add(new AgentLine { Time = DateTime.Now, Kind = "text", Text = message.Trim() });
                LastMessage = message.Trim();
            }
            State = AgentState.Done;
            StatusText = "Done";
            Finished = DateTime.Now;
            Version++;
        }
        Raise();
    }

    public void Fail(string message)
    {
        lock (Sync)
        {
            State = AgentState.Error;
            StatusText = "Problem";
            LastError = message ?? "";
            Finished = DateTime.Now;
            Version++;
        }
        Add("error", string.IsNullOrWhiteSpace(message) ? "Something went wrong." : message);
    }

    public List<AgentLine> Snapshot(int last)
    {
        lock (Sync)
        {
            int from = Math.Max(0, Lines.Count - last);
            return Lines.GetRange(from, Lines.Count - from);
        }
    }
}

// ============================================================================ reading JSON the easy way

static class Json
{
    static JavaScriptSerializer Make() { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 200 }; }

    public static object Parse(string text)
    {
        try { return Make().DeserializeObject(text); }
        catch (Exception) { return null; }
    }

    public static string Write(object value) { return Make().Serialize(value); }

    public static Dictionary<string, object> Dict(object o, string key)
    {
        var d = o as Dictionary<string, object>;
        object v;
        return d != null && d.TryGetValue(key, out v) ? v as Dictionary<string, object> : null;
    }

    public static object[] Arr(object o, string key)
    {
        var d = o as Dictionary<string, object>;
        object v;
        if (d == null || !d.TryGetValue(key, out v)) return new object[0];
        var a = v as object[];
        if (a != null) return a;
        var l = v as ArrayList;
        return l != null ? l.ToArray() : new object[0];
    }

    public static string Str(object o, string key)
    {
        var d = o as Dictionary<string, object>;
        object v;
        if (d == null || !d.TryGetValue(key, out v) || v == null) return null;
        return v as string ?? Convert.ToString(v, CultureInfo.InvariantCulture);
    }

    public static bool Bool(object o, string key)
    {
        var d = o as Dictionary<string, object>;
        object v;
        if (d == null || !d.TryGetValue(key, out v) || v == null) return false;
        if (v is bool) return (bool)v;
        return string.Equals(Convert.ToString(v, CultureInfo.InvariantCulture), "true", StringComparison.OrdinalIgnoreCase);
    }

    public static double Num(object o, string key)
    {
        var d = o as Dictionary<string, object>;
        object v;
        if (d == null || !d.TryGetValue(key, out v) || v == null) return 0;
        try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); }
        catch (Exception) { return 0; }
    }

    // The same JSON, laid out over several lines so a person can read it (for the settings files we edit).
    public static string Pretty(string json)
    {
        var sb = new StringBuilder();
        int indent = 0;
        bool inString = false;
        for (int i = 0; i < json.Length; i++)
        {
            char c = json[i];
            if (inString)
            {
                sb.Append(c);
                if (c == '\\' && i + 1 < json.Length) { sb.Append(json[++i]); }
                else if (c == '"') inString = false;
                continue;
            }
            switch (c)
            {
                case '"': inString = true; sb.Append(c); break;
                case '{':
                case '[':
                    sb.Append(c);
                    int next = i + 1;
                    while (next < json.Length && char.IsWhiteSpace(json[next])) next++;
                    if (next < json.Length && (json[next] == '}' || json[next] == ']')) { sb.Append(json[next]); i = next; break; }
                    indent++;
                    sb.Append('\n').Append(' ', indent * 2);
                    break;
                case '}':
                case ']':
                    indent = Math.Max(0, indent - 1);
                    sb.Append('\n').Append(' ', indent * 2).Append(c);
                    break;
                case ',': sb.Append(c).Append('\n').Append(' ', indent * 2); break;
                case ':': sb.Append(": "); break;
                default: if (!char.IsWhiteSpace(c)) sb.Append(c); break;
            }
        }
        return sb.ToString();
    }
}

// ============================================================================ what the two programs print

static class AgentParser
{
    public static string Short(string s, int max)
    {
        if (s == null) return "";
        s = Regex.Replace(s.Trim(), @"\s+", " ");
        return s.Length <= max ? s : s.Substring(0, max - 1) + "...";
    }

    static string FileName(string path)
    {
        if (string.IsNullOrEmpty(path)) return "a file";
        int cut = Math.Max(path.LastIndexOf('\\'), path.LastIndexOf('/'));
        return cut >= 0 && cut < path.Length - 1 ? path.Substring(cut + 1) : path;
    }

    // What a Claude Code tool call is doing, in plain words.
    public static string ToolSummary(string name, Dictionary<string, object> input)
    {
        string file = Json.Str(input, "file_path") ?? Json.Str(input, "path") ?? Json.Str(input, "notebook_path");
        switch (name)
        {
            case "Read": return "Reading " + FileName(file);
            case "Edit":
            case "MultiEdit":
            case "NotebookEdit": return "Editing " + FileName(file);
            case "Write": return "Writing " + FileName(file);
            case "Bash": return "Running: " + Short(Json.Str(input, "command"), 70);
            case "Grep": return "Searching for " + Short(Json.Str(input, "pattern"), 40);
            case "Glob": return "Finding files: " + Short(Json.Str(input, "pattern"), 40);
            case "LS": return "Looking in " + FileName(Json.Str(input, "path"));
            case "WebFetch": return "Reading " + Short(Json.Str(input, "url"), 50);
            case "WebSearch": return "Searching the web: " + Short(Json.Str(input, "query"), 50);
            case "Task":
            case "Agent": return "Asking a helper: " + Short(Json.Str(input, "description"), 50);
            case "TodoWrite": return "Planning the work";
            default: return string.IsNullOrEmpty(name) ? "Working" : "Using " + name;
        }
    }

    // One line of "claude -p --output-format stream-json --verbose".
    public static void Claude(AgentSession s, string line)
    {
        var o = Json.Parse(line) as Dictionary<string, object>;
        if (o == null) return;
        switch (Json.Str(o, "type"))
        {
            case "system":
                string sub = Json.Str(o, "subtype");
                if (sub == "init")
                {
                    string id = Json.Str(o, "session_id");
                    if (id != null) s.SessionId = id;
                    s.Set(AgentState.Working, "Thinking...");
                }
                else if (sub == "api_retry") s.Add("info", "Trying again in a moment...");
                break;

            case "assistant":
                var message = Json.Dict(o, "message");
                foreach (object block in Json.Arr(message, "content"))
                {
                    string type = Json.Str(block, "type");
                    if (type == "text")
                    {
                        string text = Json.Str(block, "text");
                        if (!string.IsNullOrWhiteSpace(text))
                        {
                            s.LastMessage = text.Trim();
                            s.Add("text", text);
                            s.Set(AgentState.Working, "Writing...");
                        }
                    }
                    else if (type == "tool_use")
                    {
                        string what = ToolSummary(Json.Str(block, "name"), Json.Dict(block, "input"));
                        s.Add("tool", what);
                        s.Set(AgentState.Working, what);
                    }
                    else if (type == "thinking") s.Set(AgentState.Working, "Thinking...");
                }
                break;

            case "result":
                string sid = Json.Str(o, "session_id");
                if (sid != null) s.SessionId = sid;
                double cost = Json.Num(o, "total_cost_usd");
                if (cost > 0 && s.ShowCost) s.CostUsd = cost;
                int denied = Json.Arr(o, "permission_denials").Length;
                if (denied > 0) s.Add("info", denied + (denied == 1 ? " action was" : " actions were") + " blocked because it needs permission. Pick a wider permission level to allow it.");
                string result = Json.Str(o, "result");
                string subtype = Json.Str(o, "subtype");
                bool failed = Json.Bool(o, "is_error") || (subtype != null && subtype != "success");
                if (failed)
                {
                    var errors = new List<string>();
                    foreach (object error in Json.Arr(o, "errors")) if (error != null) errors.Add(Convert.ToString(error, CultureInfo.InvariantCulture));
                    string why = !string.IsNullOrWhiteSpace(result) ? result : errors.Count > 0 ? string.Join(" ", errors.ToArray()) : "Claude Code stopped with a problem (" + subtype + ").";
                    if (IsLostConversation(why)) { s.SessionId = null; why += " Send your message again to start a new conversation."; }
                    s.Fail(why);
                }
                else s.Finish(result);
                break;
        }
    }

    // The saved conversation can no longer be continued (deleted, or made with another folder or connection).
    public static bool IsLostConversation(string error)
    {
        return error != null && (error.IndexOf("No conversation found", StringComparison.OrdinalIgnoreCase) >= 0
            || error.IndexOf("no rollout found", StringComparison.OrdinalIgnoreCase) >= 0);
    }

    static string Unwrap(string command)
    {
        if (command == null) return "";
        // "bash -lc 'npm test'" and "powershell.exe -Command ..." are just wrappers
        var m = Regex.Match(command, @"^\s*(?:""?[^""\s]*(?:bash|sh|zsh|powershell|pwsh|cmd)(?:\.exe)?""?)\s+(?:-l?c|-Command|/c)\s+(.*)$", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        string inner = m.Success ? m.Groups[1].Value : command;
        return inner.Trim().Trim('\'', '"');
    }

    // One line of "codex exec --json".
    public static void Codex(AgentSession s, string line)
    {
        var o = Json.Parse(line) as Dictionary<string, object>;
        if (o == null) return;
        string type = Json.Str(o, "type");
        switch (type)
        {
            case "thread.started":
                string id = Json.Str(o, "thread_id");
                if (id != null) s.SessionId = id;
                s.Set(AgentState.Working, "Starting...");
                break;

            case "turn.started":
                s.Set(AgentState.Working, "Thinking...");
                break;

            case "item.started":
            case "item.updated":
            case "item.completed":
                CodexItem(s, type, Json.Dict(o, "item"));
                break;

            case "turn.completed":
                s.Finish(s.LastMessage);
                break;

            case "turn.failed":
                var err = Json.Dict(o, "error");
                s.Fail(Json.Str(err, "message") ?? Json.Str(o, "message"));
                break;

            case "error":
                string msg = Json.Str(o, "message");
                if (!string.IsNullOrWhiteSpace(msg)) { s.LastError = msg; s.Add("info", Short(msg, 160)); }
                break;
        }
    }

    static void CodexItem(AgentSession s, string eventType, Dictionary<string, object> item)
    {
        if (item == null) return;
        string kind = Json.Str(item, "type") ?? Json.Str(item, "item_type");
        string id = Json.Str(item, "id") ?? "";
        bool completed = eventType == "item.completed";
        bool first;
        lock (s.Sync) first = s.Seen.Add(kind + ":" + id + (completed ? ":done" : ":start"));
        if (!first) return;
        switch (kind)
        {
            case "agent_message":
                if (completed)
                {
                    string text = Json.Str(item, "text");
                    if (!string.IsNullOrWhiteSpace(text)) { s.LastMessage = text.Trim(); s.Add("text", text); }
                }
                break;
            case "error":
                string warning = Json.Str(item, "message");
                // Codex says this about every model name it does not ship with, which is every free provider's
                if (completed && !string.IsNullOrWhiteSpace(warning) && !warning.StartsWith("Model metadata", StringComparison.Ordinal)) s.Add("info", Short(warning, 160));
                break;
            case "reasoning":
                if (completed)
                {
                    string thought = Json.Str(item, "text");
                    if (!string.IsNullOrWhiteSpace(thought)) s.Add("info", "Thinking: " + Short(thought.Replace("**", ""), 90));
                    s.Set(AgentState.Working, "Thinking...");
                }
                break;
            case "command_execution":
                if (!completed)
                {
                    string what = "Running: " + Short(Unwrap(Json.Str(item, "command")), 70);
                    s.Add("tool", what);
                    s.Set(AgentState.Working, what);
                }
                else
                {
                    double code = Json.Num(item, "exit_code");
                    if (Json.Str(item, "exit_code") != null && code != 0) s.Add("info", "A command ended with an error (code " + (int)code + ").");
                }
                break;
            case "file_change":
                if (completed)
                {
                    var names = new List<string>();
                    foreach (object change in Json.Arr(item, "changes")) names.Add(FileName(Json.Str(change, "path")));
                    string what = "Editing " + (names.Count > 0 ? string.Join(", ", names.ToArray()) : "files");
                    s.Add("tool", what);
                    s.Set(AgentState.Working, what);
                }
                break;
            case "mcp_tool_call":
                if (!completed)
                {
                    string what = "Using " + (Json.Str(item, "tool") ?? "a tool");
                    s.Add("tool", what);
                    s.Set(AgentState.Working, what);
                }
                break;
            case "web_search":
                if (!completed)
                {
                    string what = "Searching the web: " + Short(Json.Str(item, "query"), 50);
                    s.Add("tool", what);
                    s.Set(AgentState.Working, what);
                }
                break;
        }
    }
}

// ============================================================================ finding and starting the programs

static class AgentTools
{
    public static bool IsWindows { get { return Path.DirectorySeparatorChar == '\\'; } }

    public static string Home()
    {
        string h = Environment.GetEnvironmentVariable("VITREOUS_HOME");
        if (!string.IsNullOrEmpty(h)) return h;
        h = Environment.GetEnvironmentVariable("USERPROFILE");
        if (string.IsNullOrEmpty(h)) h = Environment.GetEnvironmentVariable("HOME");
        return h ?? "";
    }

    static string Env(string name) { return Environment.GetEnvironmentVariable(name) ?? ""; }

    // Where the program is: the path set in Customize, or the first match on the PATH, or the usual install places.
    public static string Find(AgentKind kind)
    {
        string custom = kind == AgentKind.Claude ? Custom.ClaudePath : Custom.CodexPath;
        if (!string.IsNullOrWhiteSpace(custom))
        {
            string path = custom.Trim().Trim('"');    // "Copy as path" in Explorer adds quotes
            if (File.Exists(path)) return path;
        }
        return Search(kind == AgentKind.Claude ? "claude" : "codex");
    }

    // What is actually started: the program itself, or Free Claude Code's launcher for it.
    public static string FindLauncher(AgentKind kind)
    {
        if (AgentVia.Of(kind) != AgentVia.Fcc) return Find(kind);
        return Search(kind == AgentKind.Claude ? "fcc-claude" : "fcc-codex");
    }

    static string Search(string name)
    {
        var dirs = new List<string>();
        foreach (string d in Env("PATH").Split(Path.PathSeparator)) if (d.Trim().Length > 0) dirs.Add(d.Trim().Trim('"'));
        // Vitreous may have been started before the program was installed, with an older PATH
        if (Env("UV_TOOL_BIN_DIR").Length > 0) dirs.Add(Env("UV_TOOL_BIN_DIR"));
        dirs.Add(Path.Combine(Home(), ".local", "bin"));
        if (IsWindows)
        {
            dirs.Add(Path.Combine(Env("APPDATA"), "npm"));
            dirs.Add(Path.Combine(Env("LOCALAPPDATA"), "Programs", name));
        }
        string[] extensions = IsWindows ? new[] { ".exe", ".cmd", ".bat" } : new[] { "" };
        foreach (string dir in dirs)
            foreach (string ext in extensions)
            {
                try
                {
                    string candidate = Path.Combine(dir, name + ext);
                    if (File.Exists(candidate)) return candidate;
                }
                catch (Exception) { }
            }
        return null;
    }

    static bool SafeId(string id) { return !string.IsNullOrEmpty(id) && Regex.IsMatch(id, @"^[A-Za-z0-9_\-]{1,100}$"); }

    // The address and model go onto Codex's command line (through cmd.exe for npm installs), so only plain characters pass.
    public static string FreeLlmUrl()
    {
        string url = (Custom.FreeLlmUrl ?? "").Trim().TrimEnd('/');
        if (url.EndsWith("/v1", StringComparison.OrdinalIgnoreCase)) url = url.Substring(0, url.Length - 3);
        return Regex.IsMatch(url, @"^https?://([A-Za-z0-9.\-]+|\[[0-9A-Fa-f:]+\])(:[0-9]{1,5})?(/[A-Za-z0-9._\-/]*)?$") ? url : null;
    }

    static bool SafeModel(string model) { return Regex.IsMatch(model, @"^[A-Za-z0-9._:/@\-]{0,150}$"); }

    static string FreeLlmKey()
    {
        string key = Secrets.Unprotect(Custom.FreeLlmKey);
        return key.Length > 0 ? key : Env("FREELLMAPI_API_KEY").Trim();
    }

    public static string CodexHome()
    {
        string h = Env("CODEX_HOME");
        return h.Length > 0 ? h : Path.Combine(Home(), ".codex");
    }

    // Whether the person has chosen a Windows sandbox themselves, so that their choice is left alone.
    public static bool HasWindowsSandboxSetting()
    {
        try
        {
            string file = Path.Combine(CodexHome(), "config.toml");
            if (!File.Exists(file)) return false;
            string text = File.ReadAllText(file);
            return Regex.IsMatch(text, @"(?m)^[ \t]*windows[ \t]*\.[ \t]*sandbox[ \t]*=")
                || Regex.IsMatch(text, @"(?m)^[ \t]*\[windows\][^\n]*\n(?:(?![ \t]*\[)[^\n]*\n)*?[ \t]*sandbox[ \t]*=");
        }
        catch (Exception) { return false; }
    }

    // The command line. Only fixed words, checked settings and a session id are in it: the prompt itself goes in
    // through standard input, so nothing a person types can reach a command line. The folder is the working folder.
    public static string Arguments(AgentKind kind, int permission, string resumeId)
    {
        permission = Math.Max(0, Math.Min(2, permission));
        if (!SafeId(resumeId)) resumeId = null;
        if (kind == AgentKind.Claude)
        {
            string mode = permission == 0 ? "plan" : permission == 1 ? "acceptEdits" : "bypassPermissions";
            return "-p --output-format stream-json --verbose --permission-mode " + mode + (resumeId != null ? " --resume " + resumeId : "");
        }
        var a = new StringBuilder();
        a.Append("-c approval_policy=never ");    // there is nobody to ask; the sandbox below is the limit
        // Without a sandbox chosen, Codex on Windows treats the project as read-only. This one needs no administrator.
        if (IsWindows && permission < 2 && !HasWindowsSandboxSetting()) a.Append("-c windows.sandbox=unelevated ");
        if (AgentVia.Of(kind) == AgentVia.FreeLlm)
        {
            string model = (Custom.FreeLlmModel ?? "").Trim();
            if (model.Length == 0 || !SafeModel(model)) model = "auto";
            const string p = "-c model_providers.freellmapi.";
            a.Append("-c model_provider=freellmapi -c model=").Append(model).Append(' ');
            a.Append(p).Append("name=FreeLLMAPI ");
            a.Append(p).Append("base_url=").Append(FreeLlmUrl()).Append("/v1 ");
            a.Append(p).Append("wire_api=responses ");
            a.Append(p).Append("env_key=FREELLMAPI_API_KEY ");
            a.Append(p).Append("requires_openai_auth=false ");
        }
        string sandbox = permission == 0 ? "read-only" : permission == 1 ? "workspace-write" : "danger-full-access";
        a.Append("exec --sandbox ").Append(sandbox).Append(" --json --skip-git-repo-check");
        if (resumeId != null) a.Append(" resume ").Append(resumeId);
        return a.Append(" -").ToString();
    }

    // Claude Code lets the "env" block of its settings files win over what it is started with.
    static string SettingsOverride(string folder)
    {
        string config = Env("CLAUDE_CONFIG_DIR");
        if (config.Length == 0) config = Path.Combine(Home(), ".claude");
        var files = new List<string> { Path.Combine(config, "settings.json") };
        if (!string.IsNullOrEmpty(folder))
        {
            files.Add(Path.Combine(folder, ".claude", "settings.json"));
            files.Add(Path.Combine(folder, ".claude", "settings.local.json"));
        }
        foreach (string file in files)
        {
            try
            {
                if (!File.Exists(file)) continue;
                var env = Json.Dict(Json.Parse(File.ReadAllText(file, Encoding.UTF8)), "env");
                string url = Json.Str(env, "ANTHROPIC_BASE_URL");
                if (url != null && !string.Equals(url.TrimEnd('/'), FreeLlmUrl(), StringComparison.OrdinalIgnoreCase))
                    return file + " sets ANTHROPIC_BASE_URL, which would send this somewhere other than your FreeLLMAPI address. Remove it from the \"env\" block there.";
            }
            catch (Exception) { }
        }
        return null;
    }

    static bool Reachable(string url)
    {
        try
        {
            var uri = new Uri(url);
            using (var client = new TcpClient(uri.HostNameType == UriHostNameType.IPv6 ? AddressFamily.InterNetworkV6 : AddressFamily.InterNetwork))
            {
                var wait = client.BeginConnect(uri.DnsSafeHost, uri.Port, null, null);
                if (!wait.AsyncWaitHandle.WaitOne(3000)) return false;
                client.EndConnect(wait);
                return true;
            }
        }
        catch (Exception) { return false; }
    }

    static string Name(AgentKind kind) { return kind == AgentKind.Claude ? "Claude Code" : "Codex"; }

    // What is missing before a prompt can be sent, or null when nothing is.
    public static string Problem(AgentKind kind, string folder)
    {
        int via = AgentVia.Of(kind);
        if (Find(kind) == null) return Name(kind) + " was not found on this PC. Install it, or set where it is in Customize > Code.";
        if (via == AgentVia.Fcc && FindLauncher(kind) == null)
            return "Free Claude Code was not found (no fcc-" + (kind == AgentKind.Claude ? "claude" : "codex") + " command). Install it, then try again.";
        if (via != AgentVia.FreeLlm) return null;
        if (FreeLlmUrl() == null) return "The FreeLLMAPI address in Customize > Code is not a plain http:// or https:// address.";
        if (!SafeModel((Custom.FreeLlmModel ?? "").Trim())) return "The FreeLLMAPI model name has characters that are not allowed.";
        if (FreeLlmKey().Length == 0) return "Enter your FreeLLMAPI key in Customize > Code.";
        if (kind == AgentKind.Claude) return SettingsOverride(folder);
        return null;
    }

    // Test hook: lets the tests start a stand-in program instead of the real one.
    public static Func<AgentKind, string, ProcessStartInfo> Launcher;

    public static ProcessStartInfo StartInfo(AgentKind kind, string exe, string arguments, string folder)
    {
        ProcessStartInfo psi;
        if (Launcher != null) psi = Launcher(kind, arguments);
        else if (IsWindows && (exe.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase) || exe.EndsWith(".bat", StringComparison.OrdinalIgnoreCase)))
        {
            // npm installs a .cmd file; it has to be started through the command interpreter
            psi = new ProcessStartInfo(Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe", "/d /s /c \"\"" + exe + "\" " + arguments + "\"");
        }
        else psi = new ProcessStartInfo(exe, arguments);
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        psi.RedirectStandardInput = true;
        psi.RedirectStandardOutput = true;
        psi.RedirectStandardError = true;
        psi.StandardOutputEncoding = Encoding.UTF8;
        psi.StandardErrorEncoding = Encoding.UTF8;
        psi.WorkingDirectory = folder;
        psi.EnvironmentVariables["NO_COLOR"] = "1";
        psi.EnvironmentVariables["VITREOUS_AGENT_RUN"] = "1";    // so the hooks and notify settings do not report this run twice
        if (Launcher == null) Connect(psi, kind, exe);
        return psi;
    }

    static void Connect(ProcessStartInfo psi, AgentKind kind, string exe)
    {
        int via = AgentVia.Of(kind);
        // The launchers, and npm's .cmd files, look for other programs (claude, codex, node) on the PATH
        var first = new List<string>();
        foreach (string program in new[] { exe, Find(kind) })
        {
            string dir = string.IsNullOrEmpty(program) ? null : Path.GetDirectoryName(program);
            if (!string.IsNullOrEmpty(dir) && !first.Contains(dir)) first.Add(dir);
        }
        first.Add(Env("PATH"));
        psi.EnvironmentVariables["PATH"] = string.Join(Path.PathSeparator.ToString(), first.ToArray());

        if (via != AgentVia.FreeLlm) return;
        if (kind == AgentKind.Codex) { psi.EnvironmentVariables["FREELLMAPI_API_KEY"] = FreeLlmKey(); return; }

        // your own Anthropic key or cloud provider must not travel to, or go round, the gateway
        foreach (string name in new[] { "ANTHROPIC_API_KEY", "ANTHROPIC_MODEL", "ANTHROPIC_DEFAULT_OPUS_MODEL", "ANTHROPIC_DEFAULT_SONNET_MODEL",
            "ANTHROPIC_DEFAULT_HAIKU_MODEL", "CLAUDE_CODE_USE_BEDROCK", "CLAUDE_CODE_USE_VERTEX", "CLAUDE_CODE_USE_FOUNDRY" })
            psi.EnvironmentVariables.Remove(name);
        psi.EnvironmentVariables["ANTHROPIC_BASE_URL"] = FreeLlmUrl();
        psi.EnvironmentVariables["ANTHROPIC_AUTH_TOKEN"] = FreeLlmKey();
        psi.EnvironmentVariables["CLAUDE_CODE_ENABLE_GATEWAY_MODEL_DISCOVERY"] = "1";
        psi.EnvironmentVariables["CLAUDE_CODE_AUTO_MODE_SERVER"] = "0";
        string model = (Custom.FreeLlmModel ?? "").Trim();
        if (model.Length == 0) return;    // FreeLLMAPI then maps Claude's model names by itself
        foreach (string name in new[] { "ANTHROPIC_MODEL", "ANTHROPIC_DEFAULT_OPUS_MODEL", "ANTHROPIC_DEFAULT_SONNET_MODEL", "ANTHROPIC_DEFAULT_HAIKU_MODEL" })
            psi.EnvironmentVariables[name] = model;
    }

    // Runs "--version" the same way a prompt would be run, and for FreeLLMAPI also asks the server with your key.
    public static string Check(AgentKind kind)
    {
        string problem = Problem(kind, null);
        if (problem != null) return problem;
        string exe = FindLauncher(kind);
        try
        {
            var psi = StartInfo(kind, exe, "--version", Home().Length > 0 ? Home() : Environment.CurrentDirectory);
            var output = new StringBuilder();
            var errors = new StringBuilder();
            string result;
            using (var p = new Process { StartInfo = psi })
            {
                p.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e) { if (e.Data != null) lock (output) output.AppendLine(e.Data); };
                p.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e) { if (e.Data != null) lock (errors) errors.AppendLine(e.Data); };
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                p.StandardInput.Close();
                if (!p.WaitForExit(45000)) { KillTree(p); return "Did not answer"; }    // FCC may need to start its server first
                Thread.Sleep(200);
                string text;
                lock (output) text = output.ToString().Trim();
                if (p.ExitCode != 0) { lock (errors) return "Problem: " + AgentParser.Short(errors.ToString(), 200); }
                result = text.Length > 0 ? AgentParser.Short(text, 60) : "Found, but gave no version";
            }
            if (AgentVia.Of(kind) == AgentVia.FreeLlm) result += ". " + CheckFreeLlm();
            return result;
        }
        catch (Exception ex) { return "Could not start: " + AgentParser.Short(ex.Message, 60); }
    }

    public static string CheckFreeLlm()
    {
        try
        {
            var request = (HttpWebRequest)WebRequest.Create(FreeLlmUrl() + "/v1/models");
            request.Proxy = null;
            request.Timeout = 8000;
            request.AllowAutoRedirect = false;    // the key goes to this address only
            request.Headers["Authorization"] = "Bearer " + FreeLlmKey();
            using (var response = (HttpWebResponse)request.GetResponse())
                return response.StatusCode == HttpStatusCode.OK ? "FreeLLMAPI accepted the key" : "FreeLLMAPI answered " + (int)response.StatusCode;
        }
        catch (WebException ex)
        {
            var response = ex.Response as HttpWebResponse;
            return response == null ? "FreeLLMAPI is not answering" : "FreeLLMAPI refused the request (" + (int)response.StatusCode + ")";
        }
        catch (Exception ex) { return "FreeLLMAPI check failed: " + AgentParser.Short(ex.Message, 60); }
    }

    // Asked just before a prompt, so a server that is not running is said at once instead of retried for minutes.
    public static string NotAnswering(AgentKind kind)
    {
        if (AgentVia.Of(kind) != AgentVia.FreeLlm) return null;
        if (!Reachable(FreeLlmUrl()))
            return "FreeLLMAPI is not answering at " + FreeLlmUrl() + ". Start it, or fix the address in Customize > Code (the desktop app uses port 31415).";
        // Claude Code retries a refused key for minutes, so it is found out here
        string check = CheckFreeLlm();
        return check.EndsWith("(401)", StringComparison.Ordinal) || check.EndsWith("(403)", StringComparison.Ordinal) ? check + ". Check the key in Customize > Code." : null;
    }

    public static void KillTree(Process p)
    {
        try
        {
            if (IsWindows) Process.Start(new ProcessStartInfo("taskkill", "/PID " + p.Id + " /T /F") { CreateNoWindow = true, UseShellExecute = false });
            else
            {
                try { Process.Start(new ProcessStartInfo("pkill", "-P " + p.Id) { UseShellExecute = false, CreateNoWindow = true }).WaitForExit(2000); } catch (Exception) { }
                p.Kill();
            }
        }
        catch (Exception) { try { p.Kill(); } catch (Exception) { } }
    }
}

// ============================================================================ one prompt, start to finish

class AgentRunner
{
    // One prompt's process. Each run has its own, so a run that is ending can never disturb the one that has just started.
    class Run
    {
        public Process P;
        public volatile bool Stopping;
        public readonly List<string> ErrorTail = new List<string>();
        public readonly List<string> OutputTail = new List<string>();    // lines that were not JSON: launchers' own messages
    }

    static void Keep(List<string> tail, string line)
    {
        lock (tail) { tail.Add(line.Trim()); if (tail.Count > 6) tail.RemoveAt(0); }
    }

    readonly AgentSession session;
    volatile Run current;

    public AgentRunner(AgentSession session) { this.session = session; }

    public bool Running { get { return session.Busy && current != null; } }

    // Starts a prompt. Returns null when it has started, or a sentence saying why it could not.
    public string Start(string prompt, string folder, int permission, bool continueSession)
    {
        if (Running) return "It is already working on something.";
        if (string.IsNullOrWhiteSpace(prompt)) return "Type what you want done first.";
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder)) return "Choose a project folder first (the folder chip above).";
        int via = AgentVia.Of(session.Kind);
        string exe = null;
        if (AgentTools.Launcher == null)
        {
            string problem = AgentTools.Problem(session.Kind, folder) ?? AgentTools.NotAnswering(session.Kind);
            if (problem != null) return problem;
            exe = AgentTools.FindLauncher(session.Kind);
        }

        // a conversation belongs to one folder and one connection; continuing it anywhere else fails
        string key = via + "|" + folder.TrimEnd('\\', '/').ToLowerInvariant() + (via == AgentVia.FreeLlm ? "|" + AgentTools.FreeLlmUrl() : "");
        bool fresh = !continueSession || string.IsNullOrEmpty(session.SessionId) || session.RunKey != key;
        bool changed = continueSession && !string.IsNullOrEmpty(session.SessionId) && session.RunKey != key;
        string arguments = AgentTools.Arguments(session.Kind, permission, fresh ? null : session.SessionId);
        ProcessStartInfo psi = AgentTools.StartInfo(session.Kind, exe, arguments, folder);

        session.Begin(prompt.Trim(), folder, fresh);
        session.RunKey = key;
        session.ShowCost = via == AgentVia.Own;
        if (changed) session.Add("info", "New conversation, because the folder or the connection changed.");
        var run = new Run();
        Process p;
        try { p = Process.Start(psi); }
        catch (Exception ex)
        {
            session.Fail("Could not start " + session.Name + ": " + ex.Message);
            return null;
        }
        run.P = p;
        current = run;
        p.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.Data) || current != run) return;
            if (!e.Data.TrimStart().StartsWith("{")) { Keep(run.OutputTail, e.Data); return; }
            try
            {
                if (session.Kind == AgentKind.Claude) AgentParser.Claude(session, e.Data);
                else AgentParser.Codex(session, e.Data);
            }
            catch (Exception) { }
        };
        p.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(e.Data)) return;
            Keep(run.ErrorTail, e.Data);
        };
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();
        try
        {
            byte[] bytes = new UTF8Encoding(false).GetBytes(prompt);    // the prompt goes in through standard input, never on the command line
            p.StandardInput.BaseStream.Write(bytes, 0, bytes.Length);
            p.StandardInput.BaseStream.Flush();
            p.StandardInput.Close();
        }
        catch (Exception) { }

        var watcher = new Thread(delegate()
        {
            int code = 0;
            try
            {
                // The run is over when the program has gone and its last output has been read. If something it started
                // (a dev server, say) keeps the pipe open, give up on the output after three seconds: that must never
                // leave the island stuck on "working".
                var drained = new ManualResetEvent(false);
                var drain = new Thread(delegate() { try { p.WaitForExit(); } catch (Exception) { } drained.Set(); });
                drain.IsBackground = true;
                drain.Start();
                while (!p.WaitForExit(200)) { }
                drained.WaitOne(3000);
                code = p.ExitCode;
            }
            catch (Exception) { code = -1; }
            if (current != run) return;    // another prompt has taken over
            current = null;
            string errorText, outputText;
            lock (run.ErrorTail) errorText = string.Join(" ", run.ErrorTail.ToArray());
            lock (run.OutputTail) outputText = string.Join(" ", run.OutputTail.ToArray());
            bool lost = code != 0 && AgentParser.IsLostConversation(errorText);
            if (lost) session.SessionId = null;    // so that the next message starts again instead of failing for ever
            if (!session.Busy) return;     // it already said how it ended
            if (run.Stopping) { session.Set(AgentState.Idle, "Stopped"); session.Add("info", "Stopped."); return; }
            if (code != 0)
            {
                // what the program itself reported is clearer than the end of its error output
                string tail = !lost && session.LastError.Length > 0 ? session.LastError : errorText.Length > 0 ? errorText : outputText;
                if (lost) tail += " Send your message again to start a new conversation.";
                session.Fail(tail.Length > 0 ? AgentParser.Short(tail, 300) : session.Name + " stopped with code " + code + ".");
            }
            else session.Finish(session.LastMessage);
        });
        watcher.IsBackground = true;
        watcher.Start();
        return null;
    }

    public void Stop()
    {
        var run = current;
        if (run == null || run.P == null) return;
        run.Stopping = true;
        AgentTools.KillTree(run.P);
    }
}

// ============================================================================ sessions you run yourself, seen through hooks

class AgentEvent
{
    public AgentKind Kind;
    public string Name;       // what happened
    public string Session;
    public string Folder;
    public string Message;
}

static class AgentEvents
{
    public static string Folder { get { return Path.Combine(Custom.DataFolder(), "agents", "events"); } }

    // Called by "Vitreous.exe --agent-event claude" (the hook) or "... --agent-event codex <json>" (Codex's notify).
    // It must be quick and must never get in the way: it writes one small file and leaves.
    public static void WriteFromHook(string agent, string[] rest, TextReader stdin)
    {
        try
        {
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("VITREOUS_AGENT_RUN"))) return;    // a run Vitreous started itself
            string payload = null;
            if (rest != null && rest.Length > 0) payload = rest[rest.Length - 1];
            if (string.IsNullOrWhiteSpace(payload) || payload.TrimStart()[0] != '{')
            {
                try { payload = stdin != null ? stdin.ReadToEnd() : null; } catch (Exception) { payload = null; }
            }
            if (string.IsNullOrWhiteSpace(payload)) return;
            object parsed = Json.Parse(payload);
            if (parsed == null) return;
            var wrapper = new Dictionary<string, object>();
            wrapper["agent"] = agent == "codex" ? "codex" : "claude";
            wrapper["received"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
            wrapper["payload"] = parsed;
            Directory.CreateDirectory(Folder);
            string name = DateTime.UtcNow.Ticks + "-" + wrapper["agent"] + "-" + Guid.NewGuid().ToString("N").Substring(0, 6);
            string temp = Path.Combine(Folder, name + ".tmp");
            File.WriteAllText(temp, Json.Write(wrapper), new UTF8Encoding(false));
            File.Move(temp, Path.Combine(Folder, name + ".json"));
        }
        catch (Exception) { }
    }

    public static AgentEvent Read(string file)
    {
        try
        {
            var wrapper = Json.Parse(File.ReadAllText(file, Encoding.UTF8)) as Dictionary<string, object>;
            if (wrapper == null) return null;
            var p = Json.Dict(wrapper, "payload");
            if (p == null) return null;
            var e = new AgentEvent { Kind = Json.Str(wrapper, "agent") == "codex" ? AgentKind.Codex : AgentKind.Claude };
            e.Name = Json.Str(p, "hook_event_name") ?? Json.Str(p, "type") ?? Json.Str(p, "event");
            e.Session = Json.Str(p, "session_id") ?? Json.Str(p, "thread-id") ?? Json.Str(p, "thread_id");
            e.Folder = Json.Str(p, "cwd");
            e.Message = Json.Str(p, "message") ?? Json.Str(p, "prompt") ?? Json.Str(p, "last_assistant_message") ?? Json.Str(p, "last-assistant-message");
            return e.Name == null ? null : e;
        }
        catch (Exception) { return null; }
    }

    // What an event means for the status shown. Returns false for events that change nothing.
    public static bool Apply(AgentSession s, AgentEvent e)
    {
        string text = AgentParser.Short(e.Message, 200);
        string project = string.IsNullOrEmpty(e.Folder) ? "" : " in " + Path.GetFileName(e.Folder.TrimEnd('\\', '/'));
        switch (e.Name)
        {
            case "UserPromptSubmit":
                s.Begin(text.Length > 0 ? text : "A prompt from your terminal", e.Folder, false);
                s.Source = "terminal";
                s.Set(AgentState.Working, "Working" + project);
                return true;
            case "Notification":
            case "approval-requested":
                s.Source = "terminal";
                s.Set(AgentState.NeedsYou, text.Length > 0 ? text : "Waiting for you");
                s.Add("info", text.Length > 0 ? text : "Waiting for you" + project);
                return true;
            case "Stop":
            case "agent-turn-complete":
                s.Source = "terminal";
                if (s.Started == DateTime.MinValue) s.Started = DateTime.Now;
                s.Finish(text);
                return true;
            case "StopFailure":
                s.Source = "terminal";
                s.Fail(text.Length > 0 ? text : "The session stopped with a problem.");
                return true;
            case "SessionStart":
                s.Source = "terminal";
                s.Folder = e.Folder;
                s.Set(AgentState.Idle, "Session started" + project);
                return true;
            case "SessionEnd":
                s.Set(AgentState.Idle, "Ready");
                return true;
        }
        return false;
    }
}

// ============================================================================ connecting the hooks

static class AgentSetup
{
    static readonly string[] ClaudeEvents = { "SessionStart", "UserPromptSubmit", "Notification", "Stop", "StopFailure", "SessionEnd" };

    public static string ClaudeSettings { get { return Path.Combine(AgentTools.Home(), ".claude", "settings.json"); } }
    public static string CodexConfig { get { return Path.Combine(AgentTools.Home(), ".codex", "config.toml"); } }

    static bool IsOurs(object hookEntry)
    {
        // an entry looks like { "hooks": [ { "type": "command", "command": "...", "args": ["--agent-event", "claude"] } ] }
        foreach (object h in Json.Arr(hookEntry, "hooks"))
            foreach (object a in Json.Arr(h, "args"))
                if (a as string == "--agent-event") return true;
        return false;
    }

    static Dictionary<string, object> ReadSettings(out string error)
    {
        error = null;
        string path = ClaudeSettings;
        if (!File.Exists(path)) return new Dictionary<string, object>();
        string text = File.ReadAllText(path, Encoding.UTF8).Trim();
        if (text.Length == 0) return new Dictionary<string, object>();
        var d = Json.Parse(text) as Dictionary<string, object>;
        if (d == null) error = "Claude Code's settings file could not be read, so it was left alone.";
        return d;
    }

    public static bool ClaudeConnected()
    {
        try
        {
            string err;
            var d = ReadSettings(out err);
            if (d == null) return false;
            foreach (object entry in Json.Arr(Json.Dict(d, "hooks"), "Stop")) if (IsOurs(entry)) return true;
        }
        catch (Exception) { }
        return false;
    }

    // Adds Vitreous to Claude Code's hooks. Everything else in the file stays as it was, and the first time a copy is kept.
    public static string ConnectClaude(string exePath)
    {
        try
        {
            string err;
            var d = ReadSettings(out err);
            if (d == null) return err;
            Backup(ClaudeSettings);
            var hooks = Json.Dict(d, "hooks");
            if (hooks == null) { hooks = new Dictionary<string, object>(); d["hooks"] = hooks; }
            foreach (string name in ClaudeEvents)
            {
                var list = new List<object>();
                foreach (object entry in Json.Arr(hooks, name)) if (!IsOurs(entry)) list.Add(entry);
                var command = new Dictionary<string, object>();
                command["type"] = "command";
                command["command"] = exePath;
                command["args"] = new object[] { "--agent-event", "claude" };
                command["async"] = true;
                command["timeout"] = 10;
                var entryOurs = new Dictionary<string, object>();
                entryOurs["hooks"] = new object[] { command };
                list.Add(entryOurs);
                hooks[name] = list.ToArray();
            }
            Directory.CreateDirectory(Path.GetDirectoryName(ClaudeSettings));
            File.WriteAllText(ClaudeSettings, Json.Pretty(Json.Write(d)) + "\n", new UTF8Encoding(false));
            return null;
        }
        catch (Exception ex) { return "Could not change Claude Code's settings: " + ex.Message; }
    }

    public static string DisconnectClaude()
    {
        try
        {
            string err;
            var d = ReadSettings(out err);
            if (d == null) return err;
            var hooks = Json.Dict(d, "hooks");
            if (hooks == null) return null;
            var names = new List<string>(hooks.Keys);
            foreach (string name in names)
            {
                var keep = new List<object>();
                foreach (object entry in Json.Arr(hooks, name)) if (!IsOurs(entry)) keep.Add(entry);
                if (keep.Count == 0) hooks.Remove(name); else hooks[name] = keep.ToArray();
            }
            if (hooks.Count == 0) d.Remove("hooks");
            File.WriteAllText(ClaudeSettings, Json.Pretty(Json.Write(d)) + "\n", new UTF8Encoding(false));
            return null;
        }
        catch (Exception ex) { return "Could not change Claude Code's settings: " + ex.Message; }
    }

    static void Backup(string path)
    {
        if (!File.Exists(path)) return;
        string copy = path + ".vitreous-backup";
        if (!File.Exists(copy)) File.Copy(path, copy);
    }

    static string Toml(string s)
    {
        return s.IndexOf('\'') < 0 ? "'" + s + "'" : "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }

    static readonly Regex NotifyLine = new Regex(@"^\s*notify\s*=", RegexOptions.Multiline);

    public static bool CodexConnected()
    {
        try { return File.Exists(CodexConfig) && File.ReadAllText(CodexConfig).Contains("--agent-event"); }
        catch (Exception) { return false; }
    }

    // Codex has one notify setting only. If somebody else already uses it, it is left alone.
    public static string ConnectCodex(string exePath)
    {
        try
        {
            string text = File.Exists(CodexConfig) ? File.ReadAllText(CodexConfig, Encoding.UTF8) : "";
            if (text.Contains("--agent-event")) return null;
            if (NotifyLine.IsMatch(text)) return "Codex already has a notify program set up, and Codex only allows one. Vitreous did not change it.";
            Backup(CodexConfig);
            string newline = text.Contains("\r\n") ? "\r\n" : "\n";
            string line = "notify = [" + Toml(exePath) + ", '--agent-event', 'codex']" + newline;    // top-level keys must come before any [table]
            Directory.CreateDirectory(Path.GetDirectoryName(CodexConfig));
            File.WriteAllText(CodexConfig, line + text, new UTF8Encoding(false));
            return null;
        }
        catch (Exception ex) { return "Could not change Codex's settings: " + ex.Message; }
    }

    public static string DisconnectCodex()
    {
        try
        {
            if (!File.Exists(CodexConfig)) return null;
            string text = File.ReadAllText(CodexConfig, Encoding.UTF8);
            var kept = new List<string>();
            foreach (string line in Regex.Split(text, @"(?<=\n)"))
                if (!(NotifyLine.IsMatch(line) && line.Contains("--agent-event"))) kept.Add(line);
            File.WriteAllText(CodexConfig, string.Concat(kept.ToArray()), new UTF8Encoding(false));
            return null;
        }
        catch (Exception ex) { return "Could not change Codex's settings: " + ex.Message; }
    }
}

// ============================================================================ the two agents, and the folder of events

static class AgentHub
{
    public static readonly AgentSession[] Sessions = { new AgentSession(AgentKind.Claude), new AgentSession(AgentKind.Codex) };
    public static readonly AgentRunner[] Runners = { new AgentRunner(Sessions[0]), new AgentRunner(Sessions[1]) };

    public static bool AnyBusy { get { return Sessions[0].Busy || Sessions[1].Busy; } }

    // The agent that is busiest right now (for the notch), or null.
    public static AgentSession Busiest()
    {
        AgentSession best = null;
        foreach (var s in Sessions) if (s.Busy && (best == null || s.Started < best.Started)) best = s;
        return best;
    }

    static FileSystemWatcher watcher;

    // Starts watching for events from terminal sessions. onEvent runs for each one (on another thread).
    public static void StartWatching(Action<AgentSession, AgentState> onEvent)
    {
        try
        {
            Directory.CreateDirectory(AgentEvents.Folder);
            Action sweep = delegate
            {
                string[] files = Directory.GetFiles(AgentEvents.Folder, "*.json");
                Array.Sort(files, StringComparer.Ordinal);    // the names start with the time, so this is the order things happened in
                foreach (string file in files)
                {
                    try
                    {
                        var e = AgentEvents.Read(file);
                        bool old = (DateTime.UtcNow - File.GetCreationTimeUtc(file)).TotalMinutes > 30;
                        try { File.Delete(file); } catch (Exception) { }
                        if (e == null || old) continue;
                        var s = Sessions[(int)e.Kind];
                        if (s.Busy && s.Source == "island") continue;    // Vitreous is running this one itself
                        if (AgentEvents.Apply(s, e) && onEvent != null) onEvent(s, s.State);
                    }
                    catch (Exception) { }
                }
            };
            sweep();
            watcher = new FileSystemWatcher(AgentEvents.Folder, "*.json");
            watcher.Created += delegate { Thread.Sleep(60); sweep(); };
            watcher.Renamed += delegate { Thread.Sleep(60); sweep(); };
            watcher.EnableRaisingEvents = true;
        }
        catch (Exception) { }
    }
}
