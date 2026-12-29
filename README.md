# TrayDeck

[Español](README.es.md)

A lightweight Windows system tray menu that you define yourself: open folders and web links, start applications and run lists of commands. It has no external dependencies and uses .NET Framework 4.8, which Windows 11 already includes.

![TrayDeck menu with a submenu open](docs/images/menu.en.png)

## Menu items

| Type | What it does |
|---|---|
| Open folder | Opens a folder in File Explorer. |
| Run application | Starts a program or document with arguments, working folder, window state (normal, minimized, maximized or custom size and position) and optional administrator rights. |
| Open web link | Opens an `http` or `https` address in the default browser. Without a protocol it uses `https`, or `http` for `localhost` and `127.x`. |
| Run commands | Runs several CMD or PowerShell commands, one per line, in a visible console or hidden with an output log. It can stop at the first error and run as administrator. |
| Submenu / Separator | Organize the menu. Submenus can be nested. |

Items can have their own icon and, if they run something, a global hotkey. The interface is available in Spanish, English and Portuguese.

## Usage

1. Run `Scientia.TrayDeck.exe`. The first time, it opens the settings and registers itself to start with Windows. You can turn that off in the same window.
2. Add items and save. Drag items onto a submenu to move them into it.
3. Click the tray icon to open the menu. If you can't see it, look in the hidden icons area of the taskbar. Running `Scientia.TrayDeck.exe` again opens the settings.

![Settings window editing a list of commands](docs/images/settings.en.png)

## Building

You need Visual Studio 2022 17.14 or later with the **.NET desktop development** workload and the .NET Framework 4.8 targeting pack. Open `src\Scientia.TrayDeck.slnx` and build, or from a Developer Command Prompt:

```
msbuild src\Scientia.TrayDeck.slnx /p:Configuration=Release
```

The result is in `src\Scientia.TrayDeck\bin\Release`.

## Files

| Location | Content |
|---|---|
| `%APPDATA%\TrayDeck\config.json` | Settings. Close the app before editing by hand. |
| `%LOCALAPPDATA%\TrayDeck\logs` | Output of hidden commands (the last 50 runs). |
| `%LOCALAPPDATA%\TrayDeck\scripts` | Temporary scripts, deleted when they finish. |

Example:

```json
{
  "language": "auto",
  "items": [
    { "type": "Folder", "name": "Projects", "path": "D:\\Projects", "hotkey": "Ctrl+Alt+P" },
    { "type": "Link", "name": "Dev server", "path": "localhost:4200" },
    {
      "type": "Submenu",
      "name": "Development",
      "items": [
        {
          "type": "Commands",
          "name": "Build front end",
          "workingDirectory": "D:\\Projects\\web",
          "shell": "Cmd",
          "commands": [ "git pull", "npm install", "npm run build" ],
          "hidden": true,
          "stopOnError": true
        }
      ]
    }
  ]
}
```

## Things to know

- All the commands of an item share one session, so `cd` and variables carry over from one line to the next.
- CMD commands run from a script: in a `for` loop, write `%%i` instead of `%i`.
- "Stop if a command fails" treats any non-zero exit code as a failure. Some programs, such as `robocopy`, return other values on success.
- PowerShell items use Windows PowerShell 5.1 without loading your profile.
- Hidden commands can't ask for input.
- Custom size and position apply to the first window of the process that was started. They have no effect on programs that hand over to an instance that is already open, or on programs run as administrator.
- On keyboards with AltGr, `Ctrl+Alt` is the same as `AltGr`. Avoid combinations you use for typing symbols.
- `config.json` can contain commands that run as administrator. Don't use a file from someone you don't trust.

## Disclaimer

TrayDeck is developed by [Scientia](https://scientia.dev/en/) and provided "as is", without warranty of any kind, express or implied. To the maximum extent permitted by law, Scientia is not liable for any damages, data loss or other harm arising from its use, from the inability to use it, or from the commands, applications and links run with it. Users are responsible for what they configure and run.

## Adding a language

All the texts are in `src/Scientia.TrayDeck/L.cs`. Add the language code and name, and one more column to each entry.

## License

Copyright 2026 Scientia Soluciones Informáticas SRL. Developed by Gustavo Cantero.

TrayDeck is distributed under the [Apache License 2.0](LICENSE).

"Scientia" is a registered trademark in Argentina. The Scientia and TrayDeck names, the logo and the `app.ico` file are not covered by the license. Modified versions that are distributed must use a different name and icon.
