# Vitreous

**A glass notch for the top of your Windows 11 screen. It shows your music with lyrics, system stats, a clipboard, a file shelf, timers and a toolbox, and it is built to be changed: colours, glass, eyes, shortcuts, everything.**

![Windows 11](https://img.shields.io/badge/Windows-11%20(64--bit)-0A84FF?style=flat-square)
![No admin needed](https://img.shields.io/badge/Admin-not%20required-22C55E?style=flat-square)
![MIT License](https://img.shields.io/badge/License-MIT-6B7280?style=flat-square)
![Made with C#](https://img.shields.io/badge/C%23-WPF-512BD4?style=flat-square)

> **Vitreous is a fork of [WinUltra](https://github.com/Gxmi2006/WinUltra) by Gamindu Sasmitha**, released under the MIT License. The original program and its idea are his; this fork adds the notch, the customization, the Tools tab and more. See [Credits](#credits) and [NOTICE.md](NOTICE.md). It is not the original and is not endorsed by its author.

<!-- Add your own screenshots to docs/images and show them here, for example:
<p align="center"><img src="docs/images/notch.png" alt="The closed notch" width="420"></p>
-->

## What it looks like

- **Closed**, it is a small notch attached to the top edge of the screen. By default it shows your **RAM and CPU** on the two sides, and **two glowing eyes** in the middle that follow your mouse and blink now and then. When music plays, a timer runs or you record a voice memo, it shows that instead.
- **Open** (hover it, click it, or press `Ctrl+Alt+Space`), it grows into a **liquid glass** panel with eight tabs.
- Everything is yours to change: nine pill colours, any colour with a wheel, how clear and round the glass is, what the notch shows, the shortcut, the sounds.

## Get started

You need **Windows 11 (64-bit)**. No administrator rights are needed.

1. **Download** the newest `Vitreous.exe` from the [Releases page](https://github.com/RyzenZ1/Vitreous/releases). If your PC is slow, or your screen is 144 Hz or faster, see [Which file?](#which-file-should-i-download).
2. **Put it in a folder you will keep** (for example Documents). It runs from where it is and never copies itself anywhere.
3. **Double-click it.** If Windows shows **"Windows protected your PC"**, click **More info**, then **Run anyway**. It appears because the program is not signed with a paid certificate (see the [FAQ](#faq)). Or [build it yourself](#build-from-source).
4. **Choose what you want** in the setup window. You can change any of it later.
5. **Move the mouse to the notch** at the top of your screen, or press `Ctrl+Alt+Space`.

### Which file should I download?

| File | Animations | Pick it if |
| --- | --- | --- |
| `Vitreous.exe` | 120 frames a second | You are not sure. |
| `Vitreous-HighFPS.exe` | 144 frames a second | Your screen is 144 Hz or faster and your PC is fast. |
| `Vitreous-LowFPS.exe` | 60 frames a second | Your PC is slow or you want the lightest option. |

They are the same program. Only run one at a time. You can also change the smoothness later in **Customize > Performance**, and a **battery saver** drops it to 30 frames a second on battery.

## The tabs

| Tab | What it does |
| --- | --- |
| **Media** | What is playing in Spotify, YouTube, a browser or any player: the cover, pause and skip, and **synced lyrics** that scroll and light up word by word. |
| **Controls** | Wi-Fi, Bluetooth, Night light and Mute tiles, and tall glass sliders for brightness and volume. |
| **Stats** | CPU and graphics load, internet speed and battery. |
| **Clipboard** | Your recent copies. Click one to copy it again. |
| **Shelf** | Drop files on the island to park them, drag them out later, or pin files, folders and apps. |
| **Timer** | Timers, a stopwatch and a 25 minute Focus session with no pop-ups. When a timer ends, an **alarm rings** until you click the island. |
| **Calendar** | A month view. |
| **Tools** | **Colour picker**, **screenshot**, **text extractor** (reads text from any part of the screen), **calculator**, **notes**, **voice memo**, **quick launch** and a **keep awake** switch. |

The **gear** button in the top bar opens the **settings inside the island**, so you can change most things without leaving it.

## The notch and the eyes

| Setting | Choices |
| --- | --- |
| **Colour** | Obsidian, Midnight, Titanium, Champagne, Rose, Emerald, Violet, Crimson, Pure black, or any colour with the wheel. |
| **When nothing is going on** | RAM and CPU, the time and date, a thin glowing line, or only the eyes (the narrowest). |
| **Eyes** | On or off, how far they look towards the mouse, blinking, and their colour. |
| **Shape** | Notch (flat on top, attached to the screen) or a floating pill with round corners. |
| **Life** | The pill takes a little of the album colour while music plays, and a glint of light sweeps across it when the mouse touches it. |

## Customize

Right-click the tray icon and choose **Customize...** for the full window. Most changes show as you make them.

| Page | What you can change |
| --- | --- |
| **Glass** | Five ready-made looks (Liquid Glass, Crystal clear, Frosted, Dark glass, Vivid colour), glass tint, blur, lens, edge shine, colour boost, brightness, glow, corner roundness. |
| **Pill** | The pill colour, the idle look, the eyes, the notch shape, the time format. |
| **Colours** | A colour wheel for the accent, glass tint, text, resting pill, pill edge, glow and eyes. |
| **Opening** | Open on hover and/or click, hover and close delays, scroll for volume, middle click, the tab it opens on, and the keyboard shortcut. |
| **Notifications** | How long they stay, message text, sound, apps to leave out, a test button. |
| **Timer** | How long the alarm rings and which Windows sound it uses. |
| **Tools** | Where screenshots go and your quick launch apps. |
| **Lyrics** | On or off, show them first, word-by-word light, text size. |
| **Motion** | Animation speed. |
| **Performance** | Smoothness, battery saver, giving memory back when idle. |
| **Behaviour** | Hide in full screen and games, start with Windows, clipboard history, **copy and paste your whole style** to share with a friend. |

Your choices are saved in `%LOCALAPPDATA%\Vitreous\style.txt`. See the [guide](docs/GUIDE.md) for every option.

## Keyboard shortcuts and mouse

| Shortcut | Action |
| --- | --- |
| `Ctrl+Alt+Space` | Open or close the island (you can change it in Customize > Opening) |
| `Ctrl+Alt+H` | Hide or show the island |
| `Win+Shift+V` | Clipboard picker (`Ctrl+Alt+Shift+V` if that one is taken) |
| Mouse wheel on the closed island | Volume (turn on in Customize > Opening) |
| Middle click on the closed island | Play/pause or next song (choose in Customize > Opening) |

## Privacy

- **Lyrics** are looked up on [lrclib.net](https://lrclib.net) using the song title, artist and length. That is the only thing Vitreous sends over the internet, and you can turn lyrics off in Customize > Lyrics.
- **Screenshot, colour picker and text extractor** take a picture of your screen on your PC. The picture is not saved unless you take a screenshot and leave "also save screenshots" on, and it is never uploaded. Text is read by the text recogniser that comes with Windows.
- **Voice memo** uses your microphone only while you record, and saves a `.wav` in `Documents\Vitreous\Voice memos`.
- **Clipboard history** skips copies from password managers; only items you pin are saved to disk.
- Frosted glass blurs a copy of the bit of screen behind the island. The copy stays in memory.
- It does not read your keyboard. The Caps Lock pop-up only checks the Caps Lock light.
- No administrator rights are requested.
- Settings and notes are in `%LOCALAPPDATA%\Vitreous`. Errors are written to `error.log` there. The first time Vitreous runs it copies what an earlier WinUltra kept in `%LOCALAPPDATA%\WinUltra` (and leaves that folder alone).

## FAQ

**Windows or my antivirus warned me about it. Is it safe?**
The program is not signed with a paid certificate, so SmartScreen does not know it yet. The full source is in this repository and you can build it yourself.

**Can I run it next to the original WinUltra?**
They use different names and settings, but both want `Ctrl+Alt+Space`, so close the other one first.

**The island disappeared.**
It hides while a full-screen app is in front (games, videos) and comes back after. Press `Ctrl+Alt+H` if you hid it by hand, or `Ctrl+Alt+Space` to open it.

**Nothing happens when I start it, or it crashes.**
Close any running copy first (see below), then start it again. If it still fails, open `%LOCALAPPDATA%\Vitreous\error.log` and include its last lines in an [issue](https://github.com/RyzenZ1/Vitreous/issues).

**How do I close it from the command line?**

```text
taskkill /f /im Vitreous.exe
```

(`Vitreous-HighFPS.exe` and `Vitreous-LowFPS.exe` for the other two.)

**The timer does not ring.**
The alarm is played by Windows from the sounds that come with it. Check that the Windows volume mixer is not muting Vitreous, pick another sound in Customize > Timer and press **Play it**.

## Build from source

You need only what ships with Windows 11 (the .NET Framework compiler `csc.exe`) plus the Windows SDK metadata file `Windows.winmd`. No Visual Studio or NuGet packages.

```powershell
winget install Microsoft.WindowsSDK.10.0.26100   # once
.\Build.cmd                                       # builds the three .exe files
```

`Build.cmd` finds `Windows.winmd` by itself. To check media, volume, brightness and notifications on your PC, run `Vitreous.exe --selftest report.txt`.

The code is written for the C# 5 compiler that ships with Windows, so it uses no newer language features. See [CONTRIBUTING.md](CONTRIBUTING.md).

## What is in the repository

```text
src/
  Vitreous.cs   start-up, tray icon, options, removing the program
  Island.cs     the island: glass, tabs, pop-ups, clipboard, shelf, timers, media, lyrics
  Setup.cs      the first-run window and the shortcuts
  Style.cs      the customization settings and the Customize window
  Tools.cs      the Tools tab, the notch's eyes and RAM/CPU, the settings inside the island
docs/           guide and images
scripts/        Personalize.ps1 (puts your name in the files)
.github/        issue forms, pull request form and build/release workflows
Build.cmd       builds the three .exe files
MakeIcon.ps1    draws the icon
Vitreous.manifest   asks Windows for normal user rights only
LICENSE         MIT License (both copyright holders)
NOTICE.md       who made what, and third-party notices
CHANGELOG.md    what changed in each version
```

## Contributing

Bug reports, ideas and pull requests are welcome. Please read [CONTRIBUTING.md](CONTRIBUTING.md) first. To report a security problem, see [SECURITY.md](SECURITY.md).

## Credits

- **[WinUltra](https://github.com/Gxmi2006/WinUltra) by Gamindu Sasmitha** is the original program this fork is built on, under the MIT License.
- **Lyrics** come from [LRCLIB](https://lrclib.net).
- The icons in the program are Segoe Fluent Icons and Segoe UI, which come with Windows and are not included here.

## License

Vitreous is released under the [MIT License](LICENSE). It includes code from WinUltra, copyright (c) 2026 Gamindu Sasmitha, under the same license; his copyright notice must stay in every copy.
