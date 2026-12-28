# Guide: every option

Open **Customize** from the tray icon (right-click > Customize...), or press the **gear** in the island for the most used ones. Changes show straight away unless a note says otherwise. Your choices are saved in `%LOCALAPPDATA%\Vitreous\style.txt`, and you can reset all of them with **Reset everything**.

## Glass

| Option | What it does |
| --- | --- |
| Glass tint | How dark the glass is. Low is crystal clear. |
| Adapt to my wallpaper | Clearer over a dark wallpaper, denser over a bright one. |
| Blur | How much the screen behind the island is blurred. |
| Lens | How much the curved edge bends what is behind it. 0 turns it off. |
| Edge shine | How bright the light along the edge is. |
| Colour boost | How much the colours behind the glass are boosted. |
| Brightness | How much lighter the glass is than what is behind it. |
| Coloured glow | The soft coloured light inside the open island. |
| Glow takes the colour of the album cover | Turn off to use your accent colour (or the Glow colour). |
| Corner roundness | From squarer to very round. |
| Frosted glass | Blurs a copy of the screen behind the island. Off gives a plain dark island. |
| Looks | Liquid Glass, Crystal clear, Frosted, Dark glass, Vivid colour. They set the glass options only. |

## Pill

| Option | What it does |
| --- | --- |
| Colour | Nine ready-made colours. Use the wheel on the Colours page for any other. |
| Take a little of the album colour | While music plays the pill glows in the colours of the cover. |
| A glint of light when the mouse touches it | A short sweep of light across the pill. |
| Notch | Attached to the top of the screen, flat on top. Off gives a floating pill. |
| When nothing else is going on | RAM and CPU, the time and date, a thin glowing line, or only the eyes (the narrowest). |
| Eyes | Two eyes that follow the mouse, how far they look, blinking, colour. |
| Time format | As Windows shows it, 12 hour or 24 hour. |

## Colours

Choose what to colour (Accent, Glass tint, Text, Resting pill, Pill edge, Glow, Eyes), then pick any colour on the wheel, type a colour code such as `#FF8800`, change the brightness, or press a quick colour. **Use the original colour** resets that one. The **Accent** and **Text** colours show after you press **Restart Vitreous**.

## Opening

| Option | What it does |
| --- | --- |
| Open when I rest the mouse on it / Hover delay | Hover opens the island after the delay you choose. |
| Open when I click it | Click opens it. |
| Close delay | How long after the mouse leaves before it closes. |
| Scroll on the island to change the volume | The mouse wheel over the closed island. |
| Middle click | Do nothing, play or pause, or next song. |
| Tab it opens on | The one you used last, or a tab you choose. |
| Keyboard shortcut | Pick at least one of Ctrl, Alt, Shift and Win, and a key. If another program already uses it, `Ctrl+Alt+Space` is used instead. |

## Notifications

| Option | What it does |
| --- | --- |
| How long a notification stays | 1 to 15 seconds. |
| Show the message text | Off shows only the app and the title. |
| Play a sound | A soft system sound. |
| Apps to leave out | Names separated by commas, for example `Discord, Slack`. Part of a name is enough. |
| Other pop-ups | How long volume, brightness and other pop-ups stay. |

## Timer

How long the alarm rings (3 to 120 seconds, or until you stop it, at most 5 minutes), and which Windows sound it uses. Click the island to stop the alarm.

## Tools

Screenshots are always copied; you can also have them saved in `Pictures\Vitreous`. The quick launch list can be edited here (add an app, remove one, go back to the standard apps).

| Tool | How it works |
| --- | --- |
| Colour picker | A magnifier follows the mouse. Click to copy the colour code. `Esc` cancels. |
| Screenshot | Drag an area. It is copied, and saved if you left that on. |
| Text extractor | Drag an area around text. The text is copied. |
| Calculator | `+ - × ÷ % ^ ( )`, `sqrt sin cos tan ln log abs pi e`. |
| Notes | A small notepad window that saves by itself (`%LOCALAPPDATA%\Vitreous\notes.txt`). |
| Voice memo | Press once to record, again to stop. Saved in `Documents\Vitreous\Voice memos`. |
| Quick launch | Your apps, one click each. |
| Keep awake | Stops the PC from going to sleep. |

## Code (Claude Code and Codex)

| Option | What it does |
| --- | --- |
| Program location | Where `claude` and `codex` are. Leave empty to find them on the PATH and in the usual places. **Check it** runs the program's `--version`. |
| What they may do | **Look only**, **Can edit** or **Full access**. The same as the chip in the Code tab. |
| The Code tab opens on | Claude Code or Codex. |
| Pop up when one finishes, needs me or hits a problem | Not shown while you look at the Code tab, or in front of a full-screen app. |
| Play a sound too | A soft system sound with the pop-up. |
| Show it in the notch while one is working | A small icon and a timer in the closed notch. |
| Connect / Disconnect (terminal sessions) | Adds or removes one entry in `~\.claude\settings.json` (hooks) or `~\.codex\config.toml` (`notify`). A backup is kept beside the file. |

How the Code tab works: your prompt is sent to `claude -p --output-format stream-json --verbose` or `codex exec --json` in the project folder, through standard input. Each step they report becomes one line in the list. Your next prompt resumes the same session (`--resume`, or `codex exec resume`). Pressing stop ends the program and everything it started.

## Lyrics

Show lyrics, show them first, light up the words as they are sung, and the text size. Lyrics come from lrclib.net, NetEase and Kugou; turning them off stops the lookup. Long lines scroll sideways.

## Player (console)

Colours, font, corners, borders, progress bar, name, size and which parts are shown.

## Security

Clipboard guard, network alerts and USB drive alerts.

## Motion and Performance

| Option | What it does |
| --- | --- |
| Animation speed | 40% to 250%. |
| Smoothness | 30 to 144 frames a second, or what the file you run was made for. |
| Battery saver | 30 frames a second while on battery. |
| Give memory back when idle | Frees memory a few seconds after the island closes. |

## Behaviour

| Option | What it does |
| --- | --- |
| Hide in full screen and games | The island disappears while a game, video or other full-screen app is in front. |
| Hide the island | Keeps it hidden. `Ctrl+Alt+H` or the tray icon brings it back. |
| Distance from the top of the screen | Only used when the notch shape is off. |
| Start Vitreous when I sign in | Starts with Windows. |
| Clipboard history | Remembers what you copy, on this PC only. |
| Copy my style / Paste a style | Share all your customization as text. |

## Files it creates

| Where | What |
| --- | --- |
| `%LOCALAPPDATA%\Vitreous\style.txt` | Your customization |
| `%LOCALAPPDATA%\Vitreous\settings.txt` | The options from the tray menu |
| `%LOCALAPPDATA%\Vitreous\launch.txt` | Your quick launch apps |
| `%LOCALAPPDATA%\Vitreous\notes.txt` | Your notes |
| `%LOCALAPPDATA%\Vitreous\error.log` | Errors, if any |
| `%LOCALAPPDATA%\Vitreous\agents\events` | Short-lived files from connected terminal sessions (deleted as they are read) |
| `Pictures\Vitreous` | Saved screenshots |
| `Documents\Vitreous\Voice memos` | Voice memos |

## Free providers for the Code tab

Install Claude Code and/or Codex first. Then pick a connection in **Customize > Code > Connect through**.

- **Free Claude Code (FCC):** install [free-claude-code](https://github.com/Alishahryar1/free-claude-code), add a provider in its admin page, and choose *Free Claude Code (FCC)*.
- **FreeLLMAPI:** start [freellmapi](https://github.com/tashfeenahmed/freellmapi), add provider keys there, then choose *FreeLLMAPI* and enter its address and unified key. The desktop app uses `http://127.0.0.1:31415`, a server install `http://localhost:3001`.

Press **Check it** to test the setup. Free providers may log or train on what they receive, so keep private code and secrets away from them.
