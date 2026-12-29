# NUMERA Per-User Installer

`NUMERA.nsi` is the NSIS 3.x source for `NUMERA-Setup-v1.0.1-win-x64.exe`.

## What the installer does

- Installs only for the current user into `%LOCALAPPDATA%\Programs\NUMERA` (no administrator rights).
- Copies `NUMERA.exe` and generates `Uninstall.exe`.
- Creates a Start Menu shortcut under **NUMERA** and adds a per-user entry in **Settings → Apps**
  (registry key `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\NUMERA`).
- Offers an optional Desktop shortcut (not selected by default).
- The uninstaller removes the app, shortcuts, and registry entry, and asks whether saved NUMERA
  data in `%LOCALAPPDATA%\NUMERA` should also be deleted. Silent uninstall (`/S`) keeps user data.
- The installer manifest requests `asInvoker`; it never triggers a UAC prompt.

## Build

From this directory with NSIS 3.x (`makensis`) installed:

```bash
makensis -V2 NUMERA.nsi
```

Or from the repository root:

```bash
MAKENSIS=/path/to/makensis NUMERA.Packaging/installer/build-installer.sh
```

Inputs: `../../dist/NUMERA.exe`, `../../NUMERA.Desktop/Assets/NUMERA.ico`, `assets/header.bmp`,
`assets/welcome.bmp`. Output: `../../dist/NUMERA-Setup-v1.0.1-win-x64.exe`.

The installer is compiled with NSIS 3.09 on Linux and its PE metadata, manifest, embedded
`NUMERA.exe` hash, and generated `Uninstall.exe` are inspected. The 1.0.1 release pipeline
also runs the installer on a Windows 11 GitHub Actions runner (silent install, launch of
the installed executable, silent uninstall); see `docs/CI-VERIFICATION.md` and
`docs/TEST-REPORT.md` for results.
