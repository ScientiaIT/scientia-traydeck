# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

TrayDeck is a Windows system tray menu defined by the user (folders, apps, web links, CMD/PowerShell command lists, nested submenus). WinForms, .NET Framework 4.8, a single project, no NuGet packages. Having no external dependencies is a stated feature in the README.

## Build

Old-style (non-SDK) csproj, so build with Visual Studio's MSBuild. It is not on PATH outside a Developer Command Prompt; from PowerShell:

```powershell
$msbuild = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -prerelease -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe'
& $msbuild src\Scientia.TrayDeck.slnx /p:Configuration=Release /v:minimal
```

Output: `src\Scientia.TrayDeck\bin\<Configuration>\Scientia.TrayDeck.exe`. There are no tests and no linter.

- New `.cs` files must be added to `Scientia.TrayDeck.csproj` as `<Compile Include>`; there is no globbing.
- `LangVersion` is 7.3: no newer C# syntax.
- The root namespace and the assembly are `Scientia.TrayDeck`, but the product name (`AppPaths.AppName`: data folders, `Run` value, UI) is `TrayDeck`. The icon is loaded with `new Icon(typeof(TrayContext), "app.ico")`, so its `LogicalName` in the csproj must keep the namespace as prefix.

Running the app touches the real user profile: it reads and writes `%APPDATA%\TrayDeck\config.json`, and when that file doesn't exist it registers the running exe under `HKCU\...\Run`. It is single-instance: launching it while another copy is running only opens that copy's settings window, so a new build isn't exercised until the old one exits.

## Architecture

`Program` enforces the single instance with a named `EventWaitHandle` and runs `TrayContext`, an `ApplicationContext` with no main window that owns everything else: tray icon, menu, `HotkeyManager`, `Launcher`, the live `AppConfig` and the on-demand `SettingsForm` and `AboutForm`.

**Config flow.** `SettingsForm` edits a clone of the config (`ConfigStore.Clone`, a JSON round trip). On save it raises `Saved`; `TrayContext` persists the clone, swaps it in as the live config and calls `ApplyConfig`, which rebuilds the whole menu and re-registers all hotkeys. The live config is never mutated in place.

**Execution.** Menu clicks, hotkeys and the settings "Test" button all go through `Launcher.Run`, which starts a background STA thread per run. Failures come back through the `onFailure` callback on that thread, and `TrayContext` marshals them to the UI with `_ui.BeginInvoke`. A declined UAC prompt (Win32 error 1223) is deliberately silent.

**Commands entries.** `ScriptBuilder` turns the list into one temporary `.cmd`/`.ps1` so all lines share a session. Hidden runs go through `cmd /c ... >>log`, because .NET can't capture the output of an elevated process. Details that are easy to break:
- `.cmd` files are written without BOM (cmd doesn't tolerate it), `.ps1` with BOM (PowerShell 5.1 needs it to detect UTF-8).
- Batch programs (`npm`, `ng`...) get `call` prepended; without it the remaining lines never run.
- In PowerShell, only stop-on-error mode wraps the commands in `try`; otherwise an error would skip the remaining ones.
- `L.T("script.*")` texts are embedded in the scripts, so they can't contain quotes, `%`, `&` or other special characters.

**Hotkeys.** While the hotkey box in `EntryEditor` has focus, the global hotkeys are unregistered (`HotkeyFocus` → `HotkeyCapture` → `TrayContext`), since Windows would otherwise swallow the combination.

## Changing the model

`MenuEntry` (`Models.cs`) is a single flat class for all entry types, serialized with `DataContractJsonSerializer`. Default values are omitted from the JSON, and enums are stored as text through private `*Text` properties. The serializer doesn't run constructors or property initializers, so defaults for missing fields belong in `ConfigStore.Deserialize`/`Normalize`; defaults for newly created entries go in `MenuEntry.Create`.

A new per-entry field usually needs: the `DataMember`, a row in the `EntryEditor` constructor with its visibility predicate, its change event wiring, both `Edit` (load) and `Store` (save), and validation in `SettingsForm.Validate` if required.

`EntryEditor` maps combo box indexes directly to enum values, and `L` keys are built from enum names (`type.<EntryType>`, `window.<WindowMode>`). Renaming, reordering or adding enum members affects both, and renaming also breaks existing config files.

## Conventions

- All UI text goes through `L.T(key)`, with one column per language (`es`, `en`, `pt`) in `L.cs`. A missing key throws at runtime.
- Code comments are in Spanish; identifiers are in English. `.cs` files are UTF-8 with BOM.
- `README.md` and `README.es.md` are translations of each other: update both.
