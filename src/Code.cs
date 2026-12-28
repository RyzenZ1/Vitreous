// Vitreous: the Code tab. Prompt Claude Code or Codex from the island and watch what they are doing.
// The programs themselves are started and read in Agents.cs; this file is only the part you see and touch.

using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

partial class Island
{
    Grid codePage;
    int agentIndex;                                 // 0 Claude Code, 1 Codex
    readonly Border[] agentButtons = new Border[2];
    readonly Border[] agentIcons = new Border[2];
    readonly TextBlock[] agentNames = new TextBlock[2];
    Border statusDot, sendButton, modeChip, folderChip;
    const double TileWidth = 104, TileHeight = 32;    // every tile in the top row is the same size
    TextBlock statusText, folderText, modeText, promptHint, sendGlyph;
    StackPanel feed;
    ScrollViewer feedScroll;
    TextBox promptBox;
    DispatcherTimer codeTimer;
    bool typingActive;
    volatile bool agentPending;
    int shownVersion = -1, shownAgent = -1;
    readonly AgentState[] lastAgentState = new AgentState[2];
    readonly bool[] cliFound = new bool[2];

    bool CodeVisible() { return mode == Mode.Expanded && tab == TabCode && !inSettings; }

    // Busy and allowed to show in the notch.
    bool AgentBusyForPill() { return Custom.AgentPill && AgentHub.AnyBusy; }

    // ------------------------------------------------------------------ building the tab

    Grid BuildCode()
    {
        codePage = new Grid();
        codePage.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        codePage.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        codePage.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        agentIndex = Math.Max(0, Math.Min(1, Custom.AgentDefault));

        // the top row: which agent, how it is doing, which folder, how much it may do
        var head = UI.Columns(UI.Auto, UI.Star, UI.Auto, UI.Auto);
        var picker = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        for (int i = 0; i < 2; i++)
        {
            int which = i;
            var inside = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(7, 0, 7, 0) };
            agentIcons[i] = new Border { Width = 22, Height = 22, VerticalAlignment = VerticalAlignment.Center };
            agentNames[i] = UI.Text(AgentHub.Sessions[i].Name.Split(' ')[0], 11.5, UI.Fg, FontWeights.SemiBold);
            agentNames[i].Margin = new Thickness(6, -1, 0, 0);
            inside.Children.Add(agentIcons[i]);
            inside.Children.Add(agentNames[i]);
            agentButtons[i] = UI.Chip(inside, TileWidth, TileHeight, delegate { SelectAgent(which); });
            agentButtons[i].ToolTip = AgentHub.Sessions[i].Name;
        }
        agentButtons[0].Margin = new Thickness(0, 0, 4, 0);
        picker.Children.Add(agentButtons[0]);
        picker.Children.Add(agentButtons[1]);
        head.Children.Add(UI.At(picker, 0));

        var status = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 8, 0) };
        statusDot = new Border { Width = 9, Height = 9, CornerRadius = new CornerRadius(5), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
        statusText = UI.Text("Ready", 12.5, UI.Fg, FontWeights.SemiBold);
        statusText.VerticalAlignment = VerticalAlignment.Center;
        status.Children.Add(statusDot);
        status.Children.Add(statusText);
        head.Children.Add(UI.At(status, 1));

        folderText = UI.Text("Pick folder", 11.5, UI.Fg, FontWeights.SemiBold);
        folderText.MaxWidth = TileWidth - 20;
        folderText.TextTrimming = TextTrimming.CharacterEllipsis;
        folderChip = UI.Chip(folderText, TileWidth, TileHeight, ChooseAgentFolder);
        folderChip.ToolTip = "The project folder it works in";
        folderChip.Margin = new Thickness(0, 0, 4, 0);
        head.Children.Add(UI.At(folderChip, 2));

        modeText = UI.Text("Can edit", 11.5, UI.Fg, FontWeights.SemiBold);
        modeChip = UI.Chip(modeText, TileWidth, TileHeight, CyclePermission);
        modeChip.ToolTip = "What it may do: look only, edit files, or anything";
        head.Children.Add(UI.At(modeChip, 3));
        codePage.Children.Add(head);

        // what is going on
        feed = new StackPanel { Margin = new Thickness(12, 8, 12, 8) };
        feedScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = feed };
        var feedFrame = new Border { Child = feedScroll, CornerRadius = new CornerRadius(16), Background = UI.Card, BorderBrush = UI.Rim, BorderThickness = new Thickness(1), Margin = new Thickness(0, 8, 0, 8), ClipToBounds = true };
        Grid.SetRow(feedFrame, 1);
        codePage.Children.Add(feedFrame);

        // what you want done
        var bottom = UI.Columns(UI.Star, UI.Auto);
        var box = new Grid();
        promptBox = new TextBox
        {
            Background = Brushes.Transparent, Foreground = UI.Fg, CaretBrush = Brushes.White, BorderThickness = new Thickness(0),
            FontSize = 13, FontFamily = UI.TextFont, Padding = new Thickness(14, 8, 14, 8), AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            MinHeight = 36, MaxHeight = 84, VerticalContentAlignment = VerticalAlignment.Center, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden
        };
        promptHint = UI.Text("Ask Claude Code...", 13, UI.Dim, FontWeights.Normal);
        promptHint.Margin = new Thickness(15, 0, 0, 0);
        promptHint.IsHitTestVisible = false;
        promptHint.VerticalAlignment = VerticalAlignment.Center;
        box.Children.Add(promptHint);
        box.Children.Add(promptBox);
        var boxFrame = new Border { Child = box, CornerRadius = new CornerRadius(18), Background = UI.CapsuleFill, BorderBrush = UI.Specular, BorderThickness = new Thickness(1), MinHeight = 38 };
        bottom.Children.Add(UI.At(boxFrame, 0));
        sendGlyph = UI.Icon("\uE724", 16, UI.Fg);
        sendButton = UI.Capsule(sendGlyph, 42, 38, SendOrStop);
        sendButton.Margin = new Thickness(6, 0, 0, 0);
        sendButton.VerticalAlignment = VerticalAlignment.Bottom;
        bottom.Children.Add(UI.At(sendButton, 1));
        Grid.SetRow(bottom, 2);
        codePage.Children.Add(bottom);

        // typing: the island normally never takes the keyboard, so it is allowed to while this box is in use
        promptBox.PreviewMouseLeftButtonDown += delegate { BeginTyping(); };
        promptBox.TextChanged += delegate { promptHint.Visibility = promptBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; };
        promptBox.PreviewKeyDown += delegate(object sender, KeyEventArgs key)
        {
            if (key.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Shift) == 0)
            {
                key.Handled = true;
                SendPrompt();
            }
            else if (key.Key == Key.Escape)
            {
                key.Handled = true;
                EndTyping();
            }
        };
        Deactivated += delegate { EndTyping(); };

        PaintAgentButtons();
        RefreshCode(true);
        return codePage;
    }

    // ------------------------------------------------------------------ the keyboard

    void BeginTyping()
    {
        if (typingActive || hwnd == IntPtr.Zero) return;
        typingActive = true;
        int ex = Native.GetWindowLong(hwnd, -20);
        Native.SetWindowLong(hwnd, -20, ex & ~0x08000000);    // it may take the keyboard now
        Activate();
        Native.SetForegroundWindow(hwnd);
        promptBox.Focus();
        Keyboard.Focus(promptBox);
    }

    void EndTyping()
    {
        if (!typingActive) return;
        typingActive = false;
        if (hwnd != IntPtr.Zero)
        {
            int ex = Native.GetWindowLong(hwnd, -20);
            Native.SetWindowLong(hwnd, -20, ex | 0x08000000 | 0x80);    // back to never taking the keyboard
        }
        Keyboard.ClearFocus();
        leaveTimer.Start();    // it may close now if the mouse is away
    }

    // ------------------------------------------------------------------ the buttons

    void SelectAgent(int index)
    {
        agentIndex = Math.Max(0, Math.Min(1, index));
        Custom.AgentDefault = agentIndex;
        PaintAgentButtons();
        RefreshCode(true);
    }

    void PaintAgentButtons()
    {
        for (int i = 0; i < 2; i++)
        {
            agentButtons[i].Background = i == agentIndex ? UI.GlassFill(Plus.AccentColor, 0x80) : UI.ChipFill;
            agentButtons[i].BorderBrush = i == agentIndex ? UI.ChipEdgeLit : UI.ChipEdge;
            agentIcons[i].Child = AgentIcons.Element((AgentKind)i, 22);
            agentButtons[i].BorderThickness = new Thickness(Custom.TileEdge ? 1 : 0);
        }
        if (folderChip != null && modeChip != null) folderChip.BorderThickness = modeChip.BorderThickness = new Thickness(Custom.TileEdge ? 1 : 0);
        string via = AgentVia.Label(AgentVia.Of(AgentHub.Sessions[agentIndex].Kind));
        promptHint.Text = "Ask " + AgentHub.Sessions[agentIndex].Name + (via.Length > 0 ? " via " + via : "") + "...";
    }

    void ChooseAgentFolder()
    {
        using (var dialog = new System.Windows.Forms.FolderBrowserDialog())
        {
            dialog.Description = "Choose the project folder " + AgentHub.Sessions[agentIndex].Name + " works in";
            dialog.ShowNewFolderButton = false;
            if (!string.IsNullOrEmpty(Custom.AgentFolder) && Directory.Exists(Custom.AgentFolder)) dialog.SelectedPath = Custom.AgentFolder;
            if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
            Custom.AgentFolder = dialog.SelectedPath;
            Custom.Save();
        }
        RefreshCode(true);
    }

    void CyclePermission()
    {
        Custom.AgentPermission = (Custom.AgentPermission + 1) % 3;
        Custom.Save();
        if (Custom.AgentPermission == 2)
            AgentPopup("\uE7BA", UI.Orange, "Full access", "It can run any command", 4500);
        RefreshCode(true);
    }

    void SendOrStop()
    {
        if (AgentHub.Sessions[agentIndex].Busy) { AgentHub.Runners[agentIndex].Stop(); return; }
        SendPrompt();
    }

    void SendPrompt()
    {
        string text = promptBox.Text;
        if (string.IsNullOrWhiteSpace(text)) return;
        string problem = AgentHub.Runners[agentIndex].Start(text, Custom.AgentFolder, Custom.AgentPermission, true);
        if (problem != null)
        {
            AgentHub.Sessions[agentIndex].Add("error", problem);
            RefreshCode(true);
            return;
        }
        promptBox.Clear();
        Custom.Save();
        RefreshCode(true);
        EnsureCodeTimer();
    }

    // ------------------------------------------------------------------ what is shown

    static Brush StateBrush(AgentState state)
    {
        switch (state)
        {
            case AgentState.Working: return Plus.Accent;
            case AgentState.NeedsYou: return UI.Orange;
            case AgentState.Done: return UI.Green;
            case AgentState.Error: return UI.Red;
            default: return UI.Dim;
        }
    }

    string HeaderText(AgentSession s)
    {
        string prefix = s.Source == "terminal" ? "Terminal: " : "";
        switch (s.State)
        {
            case AgentState.Working: return prefix + AgentParser.Short(s.StatusText, 26) + "  " + Format(s.Elapsed);
            case AgentState.NeedsYou: return prefix + "Needs you";
            case AgentState.Done: return prefix + "Done in " + Format(s.Elapsed) + (s.CostUsd > 0 ? "  $" + s.CostUsd.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) : "");
            case AgentState.Error: return prefix + "Problem";
            default: return s.StatusText;
        }
    }

    TextBlock FeedLine(AgentLine line)
    {
        var t = new TextBlock { TextWrapping = TextWrapping.Wrap, FontFamily = UI.TextFont };
        switch (line.Kind)
        {
            case "you":
                t.Text = "\u203A " + line.Text;
                t.Foreground = Plus.Accent;
                t.FontSize = 12.5;
                t.FontWeight = FontWeights.SemiBold;
                t.Margin = new Thickness(0, 8, 0, 3);
                break;
            case "tool":
                t.Text = "\u2022 " + line.Text;
                t.Foreground = UI.Dim;
                t.FontSize = 11.5;
                t.Margin = new Thickness(6, 1, 0, 1);
                break;
            case "error":
                t.Text = line.Text;
                t.Foreground = UI.Red;
                t.FontSize = 12;
                t.Margin = new Thickness(0, 4, 0, 4);
                break;
            case "info":
                t.Text = line.Text;
                t.Foreground = UI.Dim;
                t.FontSize = 11.5;
                t.FontStyle = FontStyles.Italic;
                t.Margin = new Thickness(0, 2, 0, 2);
                break;
            default:
                t.Text = line.Text;
                t.Foreground = UI.Fg;
                t.FontSize = 12.5;
                t.Margin = new Thickness(0, 3, 0, 5);
                break;
        }
        return t;
    }

    // Shows the state of the chosen agent. The activity list is only redone when something new has been said.
    void RefreshCode(bool force)
    {
        if (codePage == null) return;
        var s = AgentHub.Sessions[agentIndex];
        statusDot.Background = StateBrush(s.State);
        statusText.Text = HeaderText(s);
        string folder = Custom.AgentFolder;
        folderText.Text = string.IsNullOrEmpty(folder) ? "Pick folder" : Path.GetFileName(folder.TrimEnd('\\', '/'));
        if (folderText.Text.Length == 0) folderText.Text = folder;
        string[] modes = { "Look only", "Can edit", "Full access" };
        modeText.Text = modes[Math.Max(0, Math.Min(2, Custom.AgentPermission))];
        modeText.Foreground = Custom.AgentPermission == 2 ? UI.Orange : UI.Fg;
        // the tiles look alike; only the text of "Full access" is orange
        folderChip.BorderThickness = modeChip.BorderThickness = new Thickness(Custom.TileEdge ? 1 : 0);
        sendGlyph.Text = s.Busy ? "\uE71A" : "\uE724";    // stop or send
        sendButton.ToolTip = s.Busy ? "Stop" : "Send (Enter)";

        int version;
        lock (s.Sync) version = s.Version;
        if (!force && shownAgent == agentIndex && shownVersion == version) return;
        bool atEnd = feedScroll.ScrollableHeight - feedScroll.VerticalOffset < 14 || shownAgent != agentIndex;
        shownAgent = agentIndex;
        shownVersion = version;
        feed.Children.Clear();
        var lines = s.Snapshot(60);
        if (lines.Count == 0)
        {
            cliFound[agentIndex] = AgentTools.Find(s.Kind) != null && AgentTools.FindLauncher(s.Kind) != null;
            string hint = cliFound[agentIndex]
                ? "Pick a project folder above, then ask " + s.Name + " to work on it. What it does shows up here, and the notch shows it while it works."
                : s.Name + " (or Free Claude Code, if you connect through it) was not found on this PC. Install it, or tell Vitreous where it is in Customize > Code.";
            var t = UI.Text(hint, 12, UI.Dim, FontWeights.Normal);
            t.TextWrapping = TextWrapping.Wrap;
            t.TextTrimming = TextTrimming.None;
            feed.Children.Add(t);
        }
        foreach (var line in lines) feed.Children.Add(FeedLine(line));
        if (atEnd) Dispatcher.BeginInvoke(new Action(feedScroll.ScrollToEnd), DispatcherPriority.Background);
    }

    // The tab was opened.
    void CodeShown()
    {
        PaintAgentButtons();
        RefreshCode(true);
        EnsureCodeTimer();
    }

    // ------------------------------------------------------------------ keeping it up to date

    void EnsureCodeTimer()
    {
        if (codeTimer == null) codeTimer = MakeTimer(250, delegate { CodeTick(); });
        if (!codeTimer.IsEnabled) codeTimer.Start();
    }

    void CodeTick()
    {
        bool visible = CodeVisible();
        if (visible) RefreshCode(false);
        if (!AgentHub.AnyBusy && !visible) codeTimer.Stop();
    }

    // Called once when the island starts: listen to both agents, and to terminal sessions.
    void HookAgents()
    {
        foreach (var s in AgentHub.Sessions)
            s.Changed += delegate
            {
                if (agentPending) return;
                agentPending = true;
                Dispatcher.BeginInvoke(new Action(delegate { agentPending = false; AgentChanged(); }), DispatcherPriority.Background);
            };
        AgentHub.StartWatching(null);
        AgentIcons.Changed += delegate
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (codePage != null) PaintAgentButtons();
                if (AgentHub.AnyBusy) UpdateCollapsed();
            }));
        };
    }

    void AgentChanged()
    {
        for (int i = 0; i < 2; i++)
        {
            AgentState now = AgentHub.Sessions[i].State, was = lastAgentState[i];
            if (now == was) continue;
            lastAgentState[i] = now;
            OnAgentState(i, was, now);
        }
        if (CodeVisible() || AgentHub.AnyBusy) EnsureCodeTimer();
        if (CodeVisible()) RefreshCode(false);
    }

    void OnAgentState(int index, AgentState was, AgentState now)
    {
        var s = AgentHub.Sessions[index];
        UpdateCollapsed();
        UpdateTickRate();
        bool lookingAtIt = CodeVisible() && agentIndex == index;
        if (!Custom.AgentNotify || lookingAtIt) return;
        if (now == AgentState.Done && was == AgentState.Working) AgentPopup("\uE73E", UI.Green, s.Name + " finished", Format(s.Elapsed), 4500);
        else if (now == AgentState.Done) AgentPopup("\uE73E", UI.Green, s.Name + " finished", "", 4500);
        else if (now == AgentState.NeedsYou) AgentPopup("\uE7BA", UI.Orange, s.Name + " needs you", AgentParser.Short(s.StatusText, 36), 6500);
        else if (now == AgentState.Error) AgentPopup("\uE783", UI.Red, s.Name + " hit a problem", "", 5000);
        else return;
        if (Custom.AgentSound) { try { SystemSounds.Asterisk.Play(); } catch (Exception) { } }
    }

    // A short pop-up. It stays out of the way of full-screen apps.
    void AgentPopup(string glyph, Brush color, string text, string value, int ms)
    {
        var p = MakePopup(glyph, color, text, false);
        p.Value.Text = value;
        ShowPopup(p.Root, 330, PopH, ms, false);
    }
}
