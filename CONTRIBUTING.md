# Contributing

Thank you for helping. Bug reports, ideas and pull requests are all welcome.

## Before you start

- Look at the [open issues](../../issues) to see whether it is already there.
- For a bigger change, open an issue first so we can agree on it before you spend time.

## Reporting a bug

Open an issue with the **Bug report** form. The most useful things are what you did, what you expected, what happened, your Windows version, and the last lines of `%LOCALAPPDATA%\Vitreous\error.log`.

## Building

```powershell
winget install Microsoft.WindowsSDK.10.0.26100   # once
.\Build.cmd
```

Close any running copy first (`taskkill /f /im Vitreous.exe`), or the build cannot overwrite the file.

## Rules for the code

- **C# 5 only.** The program is built with the compiler that ships with Windows (`csc.exe` 4.x). Do not use newer features: no `$"..."` strings, no `?.`, no `=>` members or properties, no `nameof`, no `out var`, no auto-property initializers. Lambdas and `async`/`await` are fine.
- **No NuGet packages and no extra files to download.** Everything needed ships with Windows 11 plus the Windows SDK metadata file.
- **Keep it light.** The program sits in the background all day. Avoid timers that run when nothing is on screen, and give resources back (see how the idle timers stop themselves).
- **Brushes and pens that never change should be frozen** (`Freeze()`), as in the existing code.
- **Be kind to the user's PC and privacy.** No network code except what is documented in the README, and nothing that reads the keyboard.
- Keep the copyright notices in the files, and do not remove the credit to the original WinUltra.

## Pull requests

1. Fork the repository and make a branch.
2. Make your change and build it with `Build.cmd`. Try it for real: open the island, use the part you changed.
3. Update the [CHANGELOG](CHANGELOG.md) and, if you added or changed an option, the [guide](docs/GUIDE.md).
4. Open the pull request and fill in the form.

By contributing you agree that your contribution is released under the [MIT License](LICENSE) like the rest of the project.

## Being kind

Be respectful and patient with everyone. People here have different experience. Harassment or insults are not welcome and will get you removed from the project.
