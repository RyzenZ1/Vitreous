# Security

## Reporting a problem

If you find a security problem, please **do not open a public issue**. Use GitHub's private reporting instead: open the **Security** tab of this repository and choose **Report a vulnerability**. Please include what you did, what happened, and your Windows version.

I will answer as soon as I can.

## What Vitreous does and does not do

- It runs with normal user rights and never asks for administrator rights.
- It does not read your keyboard.
- With lyrics on, it sends the song title and artist (and the length, for lrclib) to [lrclib.net](https://lrclib.net), NetEase (music.163.com) and Kugou. Kugou falls back to unencrypted `http` if its certificate is rejected.
- If you choose FreeLLMAPI, it contacts the address you set to check your key.
- Screenshots, the colour picker and the text extractor work on your PC and are not uploaded.
- It opens the microphone only while you record a voice memo.

## Claude Code and Codex (since version 2)

The Code tab starts the `claude` and `codex` programs on your PC and runs them in the project folder you choose. Please keep in mind:

- A prompt sent from the island runs with nobody to approve each step. The permission level (look only, can edit, full access) decides what is allowed. **Full access lets a prompt run any command.** The default is "can edit".
- Both programs read the settings of the folder they run in (for example project hooks and instructions). Only choose folders you trust.
- The prompt goes to the program through standard input, so nothing you type can end up inside a command line.
- **Connect** edits `~\.claude\settings.json` or `~\.codex\config.toml` by adding one entry (a backup is kept beside the file, and **Disconnect** removes it). Vitreous never changes anything else in those files, and it leaves a file alone if it cannot read it.
- Vitreous sends nothing to Anthropic or OpenAI itself.

## Supported versions

Only the newest release gets fixes.
