# Changelog

All notable changes to Vitreous. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added
- Claude Code and Codex can each connect through **Free Claude Code** or **FreeLLMAPI** (Customize > Code > Connect through).

### Fixed
- A conversation that could no longer be continued, or a changed project folder, left every later prompt failing.
- Claude Code's real error message was replaced by a generic one.
- Codex could treat the project as read-only on Windows when no Windows sandbox was chosen, and could ask for approvals nobody can give.
- A program path pasted with quotes was ignored.
- A shared style can no longer set program paths, permissions or connection settings.

### Added (glass and colour)
- Live liquid glass: the glass follows what moves behind the open island (Windows 10 2004 or later). While it is on, the island is left out of screenshots and recordings.
- Flat colours for the notch and for the open island.
- Colourful tab icons, and Claude Code and Codex icons read from the apps or editor extensions on your PC, or from a file you choose.

### Fixed (glass)
- The closed notch showed through the glass of the open island.
- The glass kept the picture taken when the island opened.
- Turning frosted glass off while the island was open left it see-through.

## [2.0.0] - 2026-12-13

### Added
- **The Code tab.** Prompt **Claude Code** or **Codex** from the island and see what they are doing: a status (working, needs you, done, problem), a live list of the files they read, the commands they run and what they say, a project folder chip, a permission level (look only, can edit, full access) and stop. Follow-up prompts continue the same conversation.
- **The notch shows it while an agent works:** a small icon and a timer, with a pop-up when it finishes, needs you or hits a problem (all of it optional).
- **Sessions you run in a terminal show up too.** Customize > Code can connect Claude Code (hooks) and Codex (notify) so the island knows when a session finishes or needs you. A backup of the settings file is kept, and Disconnect removes the entry.
- **Customize > Code** and a Code part in the island's settings.
- **A ninth tab, so the island is a little wider.**

### Changed
- Claude Code and Codex are started with the prompt on standard input, never on a command line.

[2.0.0]: https://github.com/{{GITHUB_USER}}/{{REPO}}/releases/tag/v2.0.0

## [1.0.0] - 2026-12-06

The first release of Vitreous, a fork of [WinUltra](https://github.com/Gxmi2006/WinUltra).

### Added
- **The notch.** The closed island is attached to the top of the screen with a flat top. It shows RAM and CPU (or the time and date, a thin line, or only the eyes), with two glowing eyes that follow the mouse and blink. The eyes stay while music plays or a timer runs. The notch is as narrow as it can be.
- **Pill styles.** Nine ready-made colours and any colour with the wheel. The pill takes a little of the album colour while music plays, and a glint sweeps across it when the mouse touches it.
- **Liquid glass.** A lens along the curved edge, a tint that adapts to the wallpaper, an edge light that turns towards the mouse, glass capsules for the tabs and buttons, and glass sliders that swell under the mouse.
- **Customize window** (tray icon > Customize...): glass, pill, colours with a colour wheel, opening, notifications, timer, tools, lyrics, motion, performance and behaviour. Copy and paste your whole style to share it.
- **Settings inside the island:** a gear button opens the main settings in the island itself.
- **Tools tab:** colour picker, screenshot, text extractor, calculator, notes, voice memo, quick launch, keep awake.
- **Scrolling lyrics** with word-by-word highlighting, in the Media tab.
- **Timer alarm** that rings until the time is up or you click the island, with a choice of Windows sounds.
- **Mouse actions:** roll the wheel on the closed island for volume, middle click for play/pause or next song.
- **Opening options:** hover and click can be turned on or off, delays, the tab it opens on, a shortcut you choose, and `Ctrl+Alt+H` to hide it.
- **Hides itself in full screen and games** (an option), noticing the moment a game comes to the front.
- **Performance:** choose 30 to 144 frames a second, a battery saver, and giving memory back when idle.

### Fixed
- The cover now updates when a browser sends the real artwork after the title.
- Colour changes now show: the pill colours are bright enough to tell apart and the glow no longer washes over them.
- The Customize window shows every section.

[1.0.0]: https://github.com/{{GITHUB_USER}}/{{REPO}}/releases/tag/v1.0.0
