# NUMERA 1.0.1 — Build and Release Guide

## 1. Build environment used for this release

- Ubuntu 24.04.5 LTS x86_64 (Linux), no Windows desktop, no Wine.
- .NET SDK **8.0.428** (LTS), C# 12.
- NSIS **3.09** (Unicode) for the optional installer.
- Python 3 (standard library only) for `generate_release_metadata.py`.
- Pillow and Selawik were used only to render documentation design-reference images and installer artwork; neither is required to build NUMERA.
- GitHub Actions (`windows-latest`, Windows NT 10.0.26100.0, .NET 8.0.34) for Windows build/tests, the
  `NUMERA.UiSmoke` WPF harness and release-asset verification.

The WPF project targets `net8.0-windows` and is cross-compiled on Linux with `EnableWindowsTargeting=true`.
That produces a real Windows executable, but the UI cannot execute on Linux; it is exercised on the Windows CI
runner instead. See [`TEST-REPORT.md`](TEST-REPORT.md) and [`CI-VERIFICATION.md`](CI-VERIFICATION.md) for the exact
record of what was and was not verified.

## 2. Prerequisites

| Tool | Version | Needed for |
| --- | --- | --- |
| .NET SDK | 8.0.x (LTS) | Building, testing, publishing |
| Git | any recent | Source control |
| NSIS | 3.x (`makensis`) | Optional installer (`NUMERA-Setup-v1.0.1-win-x64.exe`) |
| Python | 3.8+ | Only for `NUMERA.Packaging/generate_release_metadata.py` in the Linux/macOS release script |
| PowerShell | 5.1+ or 7+ | Windows release script (`publish-release.ps1`) |
| Windows 11 x64 | — | Running `NUMERA.UiSmoke`, the application, and the installer |

The first restore/publish needs access to NuGet to download the `win-x64` .NET runtime and WPF targeting/runtime
packs if they are not already cached. The published application itself never uses the network.

> Linux note for this release: NSIS was not installed system-wide on the build host. The official Ubuntu 24.04
> `nsis` 3.09 and `nsis-common` 3.09 packages were extracted to a temporary prefix and invoked with
> `MAKENSIS=/path/to/makensis` and `NSISDIR=/path/to/share/nsis`.

## 3. Repository layout

```
NUMERA.Core/         Calculation engine, formatting, persistence, window placement (net8.0)
NUMERA.Desktop/      WPF app, views, view models, controls, themes, services (net8.0-windows)
NUMERA.Tests/        xUnit test suite (net8.0)
NUMERA.UiSmoke/      Windows-only WPF smoke harness (net8.0-windows, console exe, used by CI)
NUMERA.Packaging/    Release scripts, NSIS installer source, portable extras, metadata generator
.github/workflows/   windows-ci.yml (build/tests/UI smoke) and verify-release.yml (release-asset checks)
docs/                Architecture, progress log, test report, build guide, release notes, QA audit, CI verification, screenshots, design references
scripts/             Icon generator and design-reference rendering helpers (development only)
dist/                Generated release artifacts (ignored by Git except .gitkeep)
```

## 4. Build and test from source

```bash
export DOTNET_ROOT="$HOME/.dotnet"          # if the SDK is installed there
export PATH="$DOTNET_ROOT:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

# Restore and compile every project (NUMERA.UiSmoke compiles on Linux with EnableWindowsTargeting)
dotnet build NUMERA.sln -c Release --nologo -v minimal

# Run the automated test suite
dotnet test NUMERA.Tests/NUMERA.Tests.csproj -c Release --nologo -v minimal
```

Expected result: build succeeds with 0 warnings / 0 errors; tests report **299 passed, 0 failed, 0 skipped**.

### Run the WPF UI smoke harness (Windows 11 only)

```powershell
dotnet build NUMERA.UiSmoke\NUMERA.UiSmoke.csproj -c Release --nologo -v minimal
.\NUMERA.UiSmoke\bin\Release\net8.0-windows\NUMERA.UiSmoke.exe --out ui-smoke-output
Get-Content .\ui-smoke-output\result.txt   # last line: RESULT: PASS
```

The harness loads the real application resources, constructs the same services/`MainViewModel`/`MainWindow` as
`App.ComposeAndShowMainWindow`, shows the window, drives arithmetic/memory/error recovery through the view model,
switches themes, opens History, Settings (including scroll and ComboBox drop-down) and the confirmation dialog,
closes the window and writes PNG renders of the client area to `ui-smoke-output`. Exit code 0 = PASS, 1 = FAIL.
It is the regression guard for the 1.0.0 startup crash (`Icon` relative URI) that was fixed in 1.0.1.

### Run the desktop app during development

On Windows 11 x64 with the .NET 8 SDK:

```powershell
dotnet run --project NUMERA.Desktop\NUMERA.Desktop.csproj -c Release
```

This development launch requires the .NET Desktop Runtime because it is not a published single-file build.
The released `NUMERA.exe` does not.

## 5. Publish the single-file executable

```bash
dotnet publish NUMERA.Desktop/NUMERA.Desktop.csproj \
  -c Release -r win-x64 --self-contained true \
  -o artifacts/publish/win-x64 \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true \
  -p:DebugType=None \
  -p:DebugSymbols=false
```

Important publish properties:

| Property | Value | Reason |
| --- | --- | --- |
| `SelfContained` | `true` | Bundles the .NET 8 runtime; no separate runtime install |
| `RuntimeIdentifier` | `win-x64` | Windows 11 64-bit target |
| `PublishSingleFile` | `true` | One `NUMERA.exe` |
| `IncludeNativeLibrariesForSelfExtract` | `true` | Bundles WPF native DLLs (`wpfgfx_cor3.dll`, `PresentationNative_cor3.dll`, `D3DCompiler_47_cor3.dll`, `vcruntime140_cor3.dll`, …) into the single file |
| `EnableCompressionInSingleFile` | `true` | Compresses the bundle to keep the self-contained WPF executable compact (63.08 MiB for this release) |
| `DebugType` / `DebugSymbols` | `None` / `false` | No PDB alongside the portable executable |
| `PublishReadyToRun` | not enabled | Keeps cross-compilation simple; startup remains unmeasured |

The output folder must contain exactly one file: `NUMERA.exe` (66,149,217 bytes in this release).

## 6. Full release pipeline

### Linux / macOS

```bash
chmod +x NUMERA.Packaging/publish-release.sh NUMERA.Packaging/installer/build-installer.sh
MAKENSIS=/path/to/makensis NSISDIR=/path/to/nsis/share \
  NUMERA.Packaging/publish-release.sh
```

The script:

1. Runs the automated tests.
2. Publishes the single-file `win-x64` executable into `artifacts/publish/win-x64` and copies it to `dist/NUMERA.exe`.
3. Creates `dist/NUMERA-Portable-v1.0.1-win-x64.zip` from `NUMERA.exe`, `README.txt` and `THIRD-PARTY-NOTICES.txt`.
4. Runs `makensis -V2 NUMERA.nsi` in `NUMERA.Packaging/installer` when `makensis` is available (via `MAKENSIS` or `PATH`); otherwise it warns and continues without an installer.
5. Writes `dist/SHA256SUMS.txt` and `dist/BUILD-MANIFEST.json` using Python 3.

### Windows

```powershell
# NSIS must be on PATH (or pass -MakeNsisPath "C:\Program Files (x86)\NSIS\makensis.exe")
powershell -ExecutionPolicy Bypass -File .\NUMERA.Packaging\publish-release.ps1
# PowerShell 7+: pwsh .\NUMERA.Packaging\publish-release.ps1 -MakeNsisPath "C:\Program Files (x86)\NSIS\makensis.exe"
```

`publish-release.ps1` performs the same steps and writes checksums/manifest natively with PowerShell. It was authored
for the release but has not been executed on Linux; the bash script produced the delivered artifacts.

### Release verification before publishing (`verify-release.yml`)

The Windows workflow `.github/workflows/verify-release.yml` is dispatched manually with either staging URLs
(`version`, `exe_url`, `installer_url`) or a published release tag (`release_tag`). It downloads the assets, launches
`NUMERA.exe` on Windows 11 (checks process alive after 10 s, window title `NUMERA`, non-zero window handle, no
`crash.log`; attempts a desktop capture), silently installs the setup, compares the installed exe SHA-256, checks the
Start Menu shortcut and `DisplayVersion`, launches the installed exe, silently uninstalls and confirms cleanup, then
pushes the log/captures to branch `ci-verify`. See [`CI-VERIFICATION.md`](CI-VERIFICATION.md) for run `52433770693`
(PASS) and the captured log.

### Installer only

```bash
# Make sure dist/NUMERA.exe exists first.
MAKENSIS=/path/to/makensis NUMERA.Packaging/installer/build-installer.sh
# or: cd NUMERA.Packaging/installer && makensis -V2 NUMERA.nsi
```

NSIS 3.x can be obtained from <https://nsis.sourceforge.io/>; on Ubuntu 24.04 the distribution package is
`nsis` 3.09. The installer script is ASCII/Unicode-safe and uses forward-slash paths so it compiles on both Linux
and Windows. It includes `assets/header.bmp` and `assets/welcome.bmp`.

## 7. Expected release artifacts

| File | Bytes | SHA-256 |
| --- | ---: | --- |
| `dist/NUMERA.exe` | 66,149,217 | `3175b9a65368a6795b063b88bf302893efd6f4f88e0e42066842de2fc7693195` |
| `dist/NUMERA-Portable-v1.0.1-win-x64.zip` | 60,551,671 | `1e1412437d225a9c296c307d9d14fc8f6219b22460dcbd701ba88c5087e9befa` |
| `dist/NUMERA-Setup-v1.0.1-win-x64.exe` | 60,019,941 | `e2384588bd17c0cdb9bfffa97d00a9dd103cbe1906c49b16a0f251aeccd62324` |
| `dist/SHA256SUMS.txt` | — | Checksum list for the three files above |
| `dist/BUILD-MANIFEST.json` | — | Build metadata, signing status and verification flags |

Re-running the release scripts regenerates timestamps and hashes; the hashes above match the delivered release
assets built on 2026-12-29 UTC and verified in `verify-release.yml` run `52433770693`.

Verify downloads on Windows:

```powershell
Get-FileHash .\NUMERA.exe -Algorithm SHA256
Get-FileHash .\NUMERA-Portable-v1.0.1-win-x64.zip -Algorithm SHA256
Get-FileHash .\NUMERA-Setup-v1.0.1-win-x64.exe -Algorithm SHA256
```

or on Linux/macOS: `cd dist && sha256sum -c SHA256SUMS.txt`.

## 8. Manual Windows verification checklist

**Already verified on the Windows 11 GitHub Actions runner (see `CI-VERIFICATION.md`):** startup window (no crash
log), 404 × 620 window size, arithmetic/memory/error recovery via the view model, theme switching, History/Settings/
confirmation views, ComboBox drop-down, client-area rendering, packaged exe launch, silent installer install,
installed exe hash/shortcut/registry version, installed launch, silent uninstall cleanup.

**Still to run on a physical Windows 11 PC (ideally a clean profile):**

### Portable application

- [ ] Copy `NUMERA.exe` to an empty folder and launch it from Explorer. Confirm it opens at about 404 × 620 without a SmartScreen/Runtime prompt and that the title-bar/taskbar icon and **Properties → Details** show NUMERA, version 1.0.1.
- [ ] Check the required examples with mouse and keyboard: `2 + 2 = 4`, `10 − 15 = −5`, `12 × 12 = 144`, `100 ÷ 4 = 25`, `0.1 + 0.2 = 0.3`, `200 + 10% = 220`, `200 − 10% = 180`, `200 × 10% = 20`, `200 ÷ 10% = 2000`, `√81 = 9`, `12² = 144`, `1/4 = 0.25`, and `5 + 2 = = =` → 7, 9, 11.
- [ ] Check error states: `8 ÷ 0 =`, `√` of a negative number, overflow (`10000000000000000 x²`), underflow. Confirm readable messages, screen-reader announcement, and recovery by digit, C, CE and Backspace.
- [ ] Exercise every visible key with the mouse: digits, `.`, `±`, `%`, `1/x`, `x²`, `√`, `÷`, `×`, `−`, `+`, `=`, CE, C, Backspace, MC, MR, M+, M−, MS.
- [ ] Exercise main keyboard and numpad: digits, `.`, `+ - * /`, Enter, `=`, Backspace, Escape, Delete, Ctrl+C, Ctrl+V. Confirm valid paste, invalid-clipboard message and button flash feedback.
- [ ] Memory: store 0, a negative and a decimal; confirm the badge, MR into a pending operation, MC, and persistence across restart when enabled.
- [ ] History: complete calculations, open History, scroll, Use a result, copy result, copy calculation, delete one entry, clear all with confirmation and cancel, export CSV and open it in a spreadsheet, restart and confirm persistence.
- [ ] Settings: System/Light/Dark themes, live title-bar state, fades; always on top; thousands separator; precision 2/4/6/8/10/12; history limit; save history/memory toggles; reset preferences confirmation; About block shows Version 1.0.1.
- [ ] Resize from minimum (344 × 560) to maximized: layout stays balanced, display never clips, history scrolls smoothly.
- [ ] Window chrome: drag by title bar, double-click title bar, snap left/right, minimize, maximize/restore, close; reopen and confirm restored size/position; move to a second monitor, close, disconnect it, reopen and confirm on-screen placement.
- [ ] DPI: test 100%, 125%, 150%, 175% and 200% scaling; confirm crisp vector icons/text and correct hit targets.
- [ ] System theme: switch Windows Light ↔ Dark while NUMERA is open in System mode; confirm it follows.
- [ ] Accessibility: Tab through all controls, confirm visible focus rings; test Space/Enter activation; test Narrator/NVDA for display results, memory badge, buttons, history summary, dialog focus trapping, Escape/Enter in dialogs; check High Contrast behavior.
- [ ] Reduced motion: disable "Animation effects" in Windows Settings → Accessibility → Visual effects; confirm transitions snap or complete immediately.
- [ ] Offline check: disconnect network; confirm all features work and no connections are attempted.
- [ ] Measure cold startup (first and subsequent launches), input latency, idle CPU and private memory. Record actual values separately from design targets.

### Installer

- [ ] Run `NUMERA-Setup-v1.0.1-win-x64.exe` from a normal user account. Confirm **no UAC prompt**.
- [ ] Walk Welcome → Directory → Components (Desktop shortcut unchecked by default) → Install → Finish; confirm installed files exist under `%LOCALAPPDATA%\Programs\NUMERA`.
- [ ] Confirm Start Menu → NUMERA → NUMERA launches the app; confirm Start Menu → NUMERA → Uninstall NUMERA exists.
- [ ] Repeat with Desktop shortcut checked; confirm the Desktop shortcut appears and opens NUMERA.
- [ ] Confirm Settings → Apps shows NUMERA 1.0.1 with the app icon and publisher NUMERA; confirm Uninstall works from there.
- [ ] Uninstaller: confirm prompt about deleting `%LOCALAPPDATA%\NUMERA`, test both Yes and No; confirm shortcuts, install folder and HKCU uninstall key are removed.
- [ ] Install over an existing 1.0.0 installation (or uninstall 1.0.0 first) and confirm 1.0.1 replaces it cleanly.

## 9. Troubleshooting

- **`NUMERA could not start.` dialog** — check `%LOCALAPPDATA%\NUMERA\logs\crash.log`, which contains the full
  exception chain. 1.0.0 fails at startup with `Cannot locate resource 'views/assets/numera.ico'`; use 1.0.1.
- **`dotnet` not found** — install the .NET 8 SDK and add it to `PATH` (or set `DOTNET_ROOT`).
- **Running WPF on Linux** — not supported; use Windows 11 for UI runtime testing or the GitHub Actions Windows CI
  workflow (`.github/workflows/windows-ci.yml`), which builds, runs tests and executes `NUMERA.UiSmoke`.
- **Cross-compile restore errors** — ensure network access to NuGet on first restore so `Microsoft.WindowsDesktop.App.Runtime.win-x64` and `Microsoft.NETCore.App.Runtime.win-x64` packs can be downloaded.
- **`makensis` not found on Linux** — install NSIS 3.x or extract the `nsis`/`nsis-common` packages, then set `MAKENSIS` and `NSISDIR` as shown above.
- **SmartScreen warning** — `NUMERA.exe` and the installer are not Authenticode-signed. Verify the SHA-256 hash before running; code signing is listed as a future improvement.
- **Installer cannot replace a running app** — close NUMERA before installing or uninstalling.
- **Settings/history seem reset** — check that `%LOCALAPPDATA%\NUMERA` is writable; look for `*.corrupt-*` files quarantined by the recovery logic and for `logs\crash.log`.
