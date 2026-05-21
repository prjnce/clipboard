# Clipboard History

Clipboard History is a Windows desktop clipboard manager built with WPF on .NET 8. It runs from the system tray, captures clipboard changes, and lets users reopen a searchable clipboard history with a global hotkey.

## Features

- Capture text, HTML, and image clipboard content.
- Open clipboard history with a configurable global hotkey.
- Search and filter clipboard items by content type and pinned status.
- Paste selected history items back into the previous active window.
- Pin/unpin items so they are kept above normal history and excluded from cleanup.
- Rename clipboard item titles.
- View item details, including line numbers for text content.
- Export and import encrypted clipboard backups.
- Optional debug logging with the current log path shown in Settings.
- System tray menu with icon actions for history, pause/resume, settings, and exit.
- Multi-language UI strings for Vietnamese, English, and Japanese.

## Technology

- .NET 8 WPF (`net8.0-windows10.0.17763.0`)
- Windows Forms `NotifyIcon` for the tray integration
- SQLite via `Microsoft.Data.Sqlite`
- Windows DPAPI via `System.Security.Cryptography.ProtectedData`
- Native Windows APIs for clipboard listening, global hotkeys, foreground window tracking, and paste automation

## Project Structure

- `App.xaml.cs` - application startup, single-instance handling, tray icon/menu, service wiring, and settings application.
- `MainWindow.xaml(.cs)` - clipboard history list, search/filter toolbar, context menu actions, restore/paste flow, and list shortcuts.
- `SettingsWindow.xaml(.cs)` - settings UI for language, hotkey, retention, paste mode, startup, capture pause, exclusions, and logging.
- `DetailWindow.xaml(.cs)` - detail viewer for text, HTML, and images.
- `TitleInputWindow.xaml(.cs)` - title rename dialog.
- `Models/` - data models and enums.
- `Services/` - clipboard capture/restore, persistence, settings, hotkey registration, logging, startup registration, native interop, and localization.
- `Converters/` - WPF value converters used by the UI.
- `Images/` - application icon and UI/menu icons.
- `publish-self-contained.ps1` - helper script for self-contained single-file publishing.

## Local Data

Application data is stored under:

```text
%AppData%\ClipboardApp
```

Important files:

- `clipboard.db` - SQLite clipboard history database.
- `settings.json` - user settings.
- `logs\clipboard-yyyyMMdd.log` - debug log file when logging is enabled.

Clipboard content and backups are protected with Windows user-level DPAPI, so encrypted data is intended to be readable only by the same Windows user profile.

## Build

Requirements:

- Windows
- .NET 8 SDK

Build the project:

```powershell
dotnet build
```

Run the app:

```powershell
dotnet run
```

If the app is already running, the debug output files may be locked. Exit the tray app before rebuilding to the default `bin` output directory.

## Publish

Create a self-contained single-file Windows build:

```powershell
.\publish-self-contained.ps1
```

By default this publishes a Release `win-x64` build to:

```text
.\publish\win-x64
```

You can override configuration or runtime:

```powershell
.\publish-self-contained.ps1 -Configuration Release -Runtime win-x64
```

For installer packaging options, see [PACKAGING.md](PACKAGING.md).

## Keyboard Shortcuts

Main history window:

- `Enter` or double click - paste selected item.
- `Delete` - delete selected item.
- `1` to `9` - quick paste item by visible index.
- `Esc` - hide the history window.

List context actions:

- `Alt+R` - rename selected item title.
- `Alt+P` - pin selected item.
- `Alt+U` - unpin selected item.
- `Alt+D` - open selected item details.

Dialogs:

- `Esc` closes detail and rename dialogs.
