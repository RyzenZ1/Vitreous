# Changelog

All notable changes to Vitreous. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [3.0.0] - 2026-12-26

### Added
- **Console player:** a terminal-style music window, opened with the Console button in the Media tab (settings: Customize > Player). Its colours follow the album cover. It shows what Windows is playing (Spotify, YouTube Music in a browser, and so on), or plays a music folder of your own with a queue and search. Colours, font, corners, borders, progress bar, name and each part can be changed.
- The console player lights up each word as it is sung, with a glow on the current one.
- Claude Code and Codex can each connect through **Free Claude Code** or **FreeLLMAPI** (Customize > Code > Connect through).
- Live liquid glass: the glass follows what moves behind the open island (Windows 10 2004 or later). While it is on, the island is left out of screenshots and recordings.
- Flat colours for the notch and for the open island.
- Colourful tab icons, and Claude Code and Codex icons read from the apps or editor extensions on your PC, or from a file you choose.

### Fixed
- Shuffle and repeat in the console player work with Spotify's desktop app (through its own Ctrl+S and Ctrl+R shortcuts, while its window is open) and say so when an app, such as YouTube Music, gives Windows no such control.
- Lyrics stopped working after a few hours: web pages and videos (Instagram, Netflix, long videos, shorts) were looked up and retried every 20 seconds, which wore out the lyrics servers. Now only things that look like songs are looked up, answers are remembered, one lookup runs at a time, retries wait longer each time, each request uses a fresh connection (a kept one goes stale after sleep or a network change), and the log says why a server did not answer (timeout, rate limited, refused).
- Fixed the media refresh being lost when a cover image could not be read ("device is not ready") or Windows returned no media information: the new song, and so its lyrics, are no longer skipped.
- Lyrics: the search no longer throws out the right lyrics when the song's length differs by a few seconds (Windows often reports the previous song's length for a moment after a track change). "No synced lyrics found" is now shown only when every server really answered; otherwise it says so and tries again. Every lookup is written to the error log with what each server said.
- Fixed lyrics reported as "not found" for songs that have them (such as titles like "Often (Kygo Remix)"): the search by track and artist name was missing from the lookup, and is back, with the exact lookup also tried without the song length.
- Lyrics are looked up on three servers (lrclib.net, then NetEase, then Kugou), so one being down or blocked no longer means "no lyrics". The Media tab says "Can't reach the lyrics servers" (and tries again) when none can be reached, instead of "not found".
- In the console player the lyric line has no number, the song comes before the artist, and a long name scrolls.
- **Security alerts** in the notch (Customize > Security, and the island settings): a clipboard guard for copied keys, tokens, private keys and passwords (with an option to clear them after 30 seconds), VPN connected or lost, Wi-Fi changed and offline alerts, and USB drive plugged in or removed.
- New option: show RAM and CPU in the notch while charging, instead of the battery and the bolt (island settings > Pill, and Customize > Pill).
- The charging badge in the notch is a brighter green glass badge with a larger, glowing bolt.
- The Code tab buttons are all one size and one look (the permission button is no longer tinted), and there is an option to remove their thin lit edge (Customize > Code, and the island settings).
- Claude Code and Codex icons are sharper and sit on a soft plate, and the buttons of the Code tab are rounded tiles instead of grey pills (the permission tile is tinted by what it may do).
- The apps using the camera and the microphone are no longer drawn over the island's tabs. While the island is open, a small chip just outside its top right corner, beside the dot, lists them, camera (green) and microphone (orange) on separate lines, with their proper names ("WhatsApp", "Google Chrome") instead of file names such as "WhatsApp.Root".
- A camera or microphone record left behind by a crashed program no longer shows "in use" for ever, and one app is no longer listed twice under two spellings.
- The console player's cover is sharp by default (the blocky pixel look is now an option), and the Lyrics button sits under the Console button in the Media tab when lyrics are found.
- The console player can be made smaller or larger: drag any of its four corners, use Ctrl with the mouse wheel, or choose a size in Customize > Player.
- Lyrics are found for songs from Spotify and YouTube Music whose titles carry extras such as "(Official Video)", "- Topic" or "Artist - Song", and the Media tab says when lyrics are off, being looked up, or not found.
- With several music apps open, Vitreous now follows the one that is playing instead of only the one Windows calls current.
- A long song name was cut off at the edge of the box while scrolling. It now scrolls in full.
- Search results are checked against the song title and artist, so another song of the same length is not shown.
- Lyrics and the progress bar no longer jump ahead after pause and resume.
- A long lyric line now scrolls sideways as a ticker.
- The three lyrics servers are asked at the same time.
- Lyrics whose length matches the song are preferred across all servers, and playback speed is used for timing.
- A slow lrclib.net reply no longer ends the lookup, and it is given 20 seconds instead of 8.
- Kugou falls back to http when its https certificate is rejected.
- NetEase replies with no readable song list are reported as a failure, and two more search addresses are tried.
- A conversation that could no longer be continued, or a changed project folder, left every later prompt failing.
- Claude Code's real error message was replaced by a generic one.
- Codex could treat the project as read-only on Windows when no Windows sandbox was chosen, and could ask for approvals nobody can give.
- A program path pasted with quotes was ignored.
- A shared style can no longer set program paths, permissions or connection settings.
- The closed notch showed through the glass of the open island.
- The glass kept the picture taken when the island opened.
- Turning frosted glass off while the island was open left it see-through.

[3.0.0]: https://github.com/RyzenZ1/Vitreous/releases/tag/v3.0.0

## [2.0.0] - 2026-12-13

### Added
- **The Code tab.** Prompt **Claude Code** or **Codex** from the island and see what they are doing: a status (working, needs you, done, problem), a live list of the files they read, the commands they run and what they say, a project folder chip, a permission level (look only, can edit, full access) and stop. Follow-up prompts continue the same conversation.
- **The notch shows it while an agent works:** a small icon and a timer, with a pop-up when it finishes, needs you or hits a problem (all of it optional).
- **Sessions you run in a terminal show up too.** Customize > Code can connect Claude Code (hooks) and Codex (notify) so the island knows when a session finishes or needs you. A backup of the settings file is kept, and Disconnect removes the entry.
- **Customize > Code** and a Code part in the island's settings.
- **A ninth tab, so the island is a little wider.**

### Changed
- Claude Code and Codex are started with the prompt on standard input, never on a command line.

[2.0.0]: https://github.com/RyzenZ1/Vitreous/releases/tag/v2.0.0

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

[1.0.0]: https://github.com/RyzenZ1/Vitreous/releases/tag/v1.0.0
