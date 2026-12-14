# Vitreous 2.0.0

Vitreous 2.0 brings Claude Code and Codex into the Windows 11 Dynamic Island.

## What's new

- **Code tab:** prompt Claude Code or Codex from the island and follow their activity, including file reads, commands and responses.
- **Project and permission controls:** choose a project folder and a permission level (Look only, Can edit or Full access).
- **Live agent status:** see whether an agent is working, needs attention, has finished or encountered a problem.
- **Notch activity:** optionally show an agent icon and timer in the closed notch, with a notification when a run changes state.
- **Terminal session integration:** connect Claude Code hooks or Codex notifications so sessions started in a terminal can report their status in Vitreous.
- **Customization:** configure agent paths, permissions, preferred Code tab and connection settings.

## Requirements

- Windows 11 (64-bit).
- Claude Code and/or Codex installed and signed in to use the Code tab.
- Vitreous launches the local command-line programs; it does not directly authenticate with Anthropic or OpenAI.

## Downloads

- `Vitreous.exe` — standard build (120 FPS).
- `Vitreous-HighFPS.exe` — high-refresh build (144 FPS).
- `Vitreous-LowFPS.exe` — lower-resource build (60 FPS).

Only run one build at a time. Review the permission level before sending prompts; Full access can allow an agent to make broad changes on your computer.
