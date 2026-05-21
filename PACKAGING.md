# Packaging Guide

This guide explains how to package Clipboard History into a distributable single `.exe`, installer `.exe`, or `.msi`.

## Option 1: Single Portable EXE

Use this option when you want one executable file that can run without installing the app.

The project already includes:

```powershell
.\publish-self-contained.ps1
```

Run:

```powershell
.\publish-self-contained.ps1
```

Default output:

```text
.\publish\win-x64
```

Important output file:

```text
.\publish\win-x64\ClipboardHistory.exe
```

This build is:

- Self-contained
- Single-file
- Compressed
- Runtime-specific for `win-x64`

Use this if users are comfortable running the app directly.

## Option 2: Installer EXE With Inno Setup

Use this option when you want a normal Windows installer `.exe`.

Recommended tool:

```text
Inno Setup
```

Suggested workflow:

1. Publish the app first:

   ```powershell
   .\publish-self-contained.ps1
   ```

2. Install Inno Setup.

3. Create an Inno Setup script, for example:

   ```text
   installer\ClipboardHistory.iss
   ```

4. Basic `.iss` example:

   ```ini
   [Setup]
   AppName=Clipboard History
   AppVersion=1.0.0
   DefaultDirName={autopf}\Clipboard History
   DefaultGroupName=Clipboard History
   OutputDir=..\publish\installer
   OutputBaseFilename=ClipboardHistorySetup
   Compression=lzma
   SolidCompression=yes
   SetupIconFile=..\Images\icon.ico

   [Files]
   Source: "..\publish\win-x64\ClipboardHistory.exe"; DestDir: "{app}"; Flags: ignoreversion

   [Icons]
   Name: "{group}\Clipboard History"; Filename: "{app}\ClipboardHistory.exe"
   Name: "{autodesktop}\Clipboard History"; Filename: "{app}\ClipboardHistory.exe"; Tasks: desktopicon

   [Tasks]
   Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"

   [Run]
   Filename: "{app}\ClipboardHistory.exe"; Description: "Launch Clipboard History"; Flags: nowait postinstall skipifsilent
   ```

5. Compile the `.iss` file with Inno Setup Compiler.

Expected output:

```text
publish\installer\ClipboardHistorySetup.exe
```

Choose this option for a simple installer experience.

## Option 3: MSI With WiX Toolset

Use this option when you specifically need an `.msi`, for example for enterprise deployment.

Recommended tool:

```text
WiX Toolset v4
```

Suggested workflow:

1. Publish the app first:

   ```powershell
   .\publish-self-contained.ps1
   ```

2. Install WiX Toolset:

   ```powershell
   dotnet tool install --global wix
   ```

3. Create a WiX project:

   ```powershell
   mkdir installer-msi
   cd installer-msi
   wix new project
   ```

4. Add the published executable as a packaged file.

5. Configure:

   - Product name: `Clipboard History`
   - Manufacturer: `Home Alone`
   - Install directory: `Program Files\Clipboard History`
   - Main executable: `ClipboardHistory.exe`
   - Icon: `Images\icon.ico`

6. Build the MSI:

   ```powershell
   wix build
   ```

Expected output:

```text
installer-msi\bin\ClipboardHistory.msi
```

Choose this option if your deployment process requires MSI packages.

## Recommended Release Flow

For this project, the simplest release flow is:

1. Update version metadata in `ClipboardHistory.csproj`.
2. Publish the single-file app:

   ```powershell
   .\publish-self-contained.ps1
   ```

3. Test:

   ```text
   publish\win-x64\ClipboardHistory.exe
   ```

4. Package with Inno Setup if a friendly installer is needed.
5. Package with WiX only if MSI is required.

## Notes

- Exit the running tray app before publishing or packaging, otherwise build outputs may be locked.
- The app stores user data under `%AppData%\ClipboardApp`.
- The app already supports Windows startup registration from Settings, so the installer does not need to force startup registration.
- Keep `Images\icon.ico` as the installer and executable icon source.
