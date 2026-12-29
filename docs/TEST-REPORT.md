# NUMERA 1.0.1 — Test and Verification Report

Report date: **2026-12-29 (UTC)**  
Build host: **Ubuntu 24.04.5 LTS, x86_64** (Linux; .NET SDK 8.0.428).  
Windows verification runner: **GitHub Actions `windows-latest`** — Microsoft Windows NT 10.0.26100.0 (Windows 11 24H2), 64-bit, .NET 8.0.34, GitHub-hosted VM.  
Test framework: **xUnit 2.9.2**, `Microsoft.NET.Test.Sdk` 17.11.1, `xunit.runner.visualstudio` 2.8.2

> **Scope of verification.** NUMERA 1.0.1 was compiled and packaged on Linux. The WPF user interface, the packaged
> release executable and the installer were exercised on a **Windows 11 GitHub Actions runner** (see §3 and
> [`CI-VERIFICATION.md`](CI-VERIFICATION.md)). They were **not** exercised on a physical PC: DPI scaling, window
> snapping/multi-monitor behavior, real keyboard/focus/screen-reader interaction, clipboard interop, the CSV save
> dialog, interactive installer pages and performance measurements remain unverified and are listed in §7. Version
> 1.0.0 shipped with a startup crash (defect #10); 1.0.1 fixes it and adds the Windows UI smoke harness that caught it.

## 1. Automated test results

Final command (Linux build host and Windows CI):

```bash
dotnet test NUMERA.Tests/NUMERA.Tests.csproj -c Release --no-build --nologo -v minimal
```

Result on both hosts: **299 passed, 0 failed, 0 skipped**. Linux Release-script run VSTest duration: **344 ms**;
Windows CI run: passed. No test project changes were needed for 1.0.1.

| Test class | Tests executed | Passed | Failed |
| --- | ---: | ---: | ---: |
| `CalculatorEngineTests` | 80 | 80 | 0 |
| `CalculatorMemoryTests` | 14 | 14 | 0 |
| `ClipboardNumberParserTests` | 58 | 58 | 0 |
| `HistoryServiceTests` | 22 | 22 | 0 |
| `MemoryServiceTests` | 16 | 16 | 0 |
| `NumberFormatterTests` | 44 | 44 | 0 |
| `RobustnessTests` | 25 | 25 | 0 |
| `SettingsServiceTests` | 23 | 23 | 0 |
| `WindowPlacementHelperTests` | 17 | 17 | 0 |
| **Total** | **299** | **299** | **0** |

### 1.1 Requirement coverage

| Requirement area | Primary automated coverage |
| --- | --- |
| Addition, subtraction, multiplication, division | `CalculatorEngineTests` required examples: `2 + 2 = 4`, `10 − 15 = −5`, `12 × 12 = 144`, `100 ÷ 4 = 25` |
| Decimal precision | `0.1 + 0.2 = 0.3`; display rounding without changing stored value; long exact chains in `RobustnessTests` |
| Percentage semantics | `200 + 10% = 220`, `200 − 10% = 180`, `200 × 10% = 20`, `200 ÷ 10% = 2000`; negative, chained and large-base cases |
| Repeated equals / chaining | `5 + 2 = 7`, `= 9`, `= 11`; division/subtraction repetition; immediate execution; repeated operators |
| Square, square root, reciprocal | `12² = 144`, `√81 = 9`, `1/4 = 0.25`, `√2` precision cases, invalid inputs |
| Memory functions | Store/recall into pending operation, M+/M− with negative/decimal/zero, overflow preserves old memory, MC during error, no history entries |
| Error handling and recovery | Division by zero, negative square root, overflow, underflow, reciprocal of zero; recovery by digit, decimal, C, CE, Backspace; memory preserved |
| Input state transitions | Leading zeros, 28-digit limit, decimal point handling, sign toggle, negative zero, repeated operators, equals without operand, CE/C, expression tokens |
| Numeric formatting | Trailing-zero trimming, half-away-from-zero rounding, thousands grouping, typographic/ASCII minus, scientific notation thresholds, culture invariance |
| Clipboard validation | 21 valid forms, 35 invalid/out-of-range forms, malformed grouping, internal spaces, scientific overflow/underflow, length limit, copy→paste round trips |
| Settings / history / memory persistence | Round trips, normalization, corrupt-file quarantine, limits, CSV BOM/escaping, inaccessible-directory failures, atomic writes, concurrent edge cases |
| Window placement protection | 17 tests: off-screen/multi-monitor restore, overlap thresholds, clamping, invalid sizes/positions, minimized placeholder, maximized state |
| Randomized robustness | Six seeded 500-step key sequences (3,000 steps) with invariant checks; all recover to a valid calculator |

## 2. Build results

| Check | Linux build host | Windows CI runner |
| --- | --- | --- |
| `dotnet build NUMERA.sln -c Release` | **Succeeded — 0 warnings, 0 errors** | **Succeeded** |
| `dotnet test NUMERA.Tests` (299 cases) | **299 passed** | **299 passed** |
| `dotnet build NUMERA.UiSmoke -c Release` | Compiles (cannot run on Linux) | **Succeeded** |
| `NUMERA.UiSmoke.exe` | not executable on Linux | **PASS** — see §3.1 |
| Publish `NUMERA.Desktop` win-x64 self-contained single file | **Succeeded**, exactly 1 file (`NUMERA.exe`) | not rebuilt in CI (CI verifies source build; release asset verified by `verify-release.yml`) |

## 3. Windows runtime verification (GitHub Actions)

### 3.1 `NUMERA.UiSmoke` WPF harness — PASS

Workflow `.github/workflows/windows-ci.yml` runs the smoke harness after build and tests. The harness:
loads the real `App.xaml` application resources; constructs `SettingsService`, `HistoryService`, `MemoryService`,
`ThemeManager`, `CalculatorEngine`, clipboard/dialog services, `MainViewModel` and `MainWindow` exactly as the
production startup path does; calls `Window.Show()`; pumps the WPF dispatcher; and fails on any unhandled dispatcher
exception or failed check.

Checks executed and passed in run [`52432790970`](https://github.com/chrisingh0934-cmd/NUMERA/actions/runs/52432790970)
(2026-12-29 02:24:21–02:25:32 UTC, commit `31d614d1`; same harness passed again in later runs):

- `MainWindow` XAML loaded and shown at **404 × 620**; initial display `0`; initial theme preference System →
  effective Light on the runner.
- Dark and Light theme selection both applied; System theme resolved to the Windows app theme.
- Arithmetic through the real view model: `2 + 2 = 4`, `10 − 15 = −5` (display uses U+2212), `12 × 12 = 144`,
  `100 ÷ 4 = 25`, `0.1 + 0.2 = 0.3`, `200 + 10% = 220`, `5 + 2 = = =` → `11`, `√81 = 9`.
- Memory: `MS` set the `M` badge; `MR` recalled `4`; `8 ÷ 0` entered an error state and a digit recovered from it.
- History panel opened (dark and light); Settings panel opened and scrolled 392/392 DIPs to its lower content in light
  theme; the first Settings drop-down opened (6 items) and closed; reset-preferences confirmation opened and was
  cancelled; window closed and placement persisted.
- Nine 808 × 1240 PNG renders of the client area saved (calculator dark/light, history dark/light, settings light
  top and lower, settings dark, confirmation light, error dark). Copies are committed under
  [`docs/screenshots/`](screenshots/).

Run history (`windows-ci.yml`):

| Run | Commit | Result |
| --- | --- | --- |
| `52430740918` | `c5ddec83` | Build + 299 tests pass (before smoke harness existed) |
| `52432023046` | `7f14bc5c` | **Failed — reproduced the 1.0.0 startup crash**: `XamlParseException` (`TypeConverterMarkupExtension`) → `IOException: Cannot locate resource 'views/assets/numera.ico'` at `MainWindow.InitializeComponent()` |
| `52432328600` | `403e9ee3` | Window loaded, panels opened, 9 renders; one harness expectation bug (`-5` vs `−5`) |
| `52432790970` | `31d614d1` | **Success** — build, 299 tests, UI smoke PASS |
| `52433766680` | `b8a83f0b` | **Success** — build, 299 tests, UI smoke PASS |

### 3.2 Release-asset verification — PASS

Workflow `.github/workflows/verify-release.yml` run
[`52433770693`](https://github.com/chrisingh0934-cmd/NUMERA/actions/runs/52433770693) (2026-12-29 02:31:47–02:32:48 UTC)
checked the exact staged 1.0.1 binaries before publishing:

```text
OS: Microsoft Windows NT 10.0.26100.0 | 64-bit: True
asset[standalone]: NUMERA.exe bytes=66149217 sha256=3175b9a65368a6795b063b88bf302893efd6f4f88e0e42066842de2fc7693195
launch[standalone]: exited=False title='NUMERA' windowHandle=196790 crashLog=False
screenshot[standalone]: saved real-window.png (404x620 px)
asset[installer]: setup.exe bytes=60019941 sha256=e2384588bd17c0cdb9bfffa97d00a9dd103cbe1906c49b16a0f251aeccd62324
installer: silent install exit code=0
installer: installed exe bytes=66149217 sha256=3175b9a65368a6795b063b88bf302893efd6f4f88e0e42066842de2fc7693195
installer: Start Menu shortcut present
installer: uninstall registry DisplayVersion='1.0.1'
launch[installed]: exited=False title='NUMERA' windowHandle=655382 crashLog=False
screenshot[installed]: saved installed-window.png (404x620 px)
uninstaller: exeStillPresent=False shortcutStillPresent=False registryKeyStillPresent=False
RESULT: PASS
```

- The standalone `NUMERA.exe` stayed alive for 10 s, exposed a main window titled `NUMERA`, wrote **no**
  `%LOCALAPPDATA%\NUMERA\logs\crash.log`, and its window was captured from the desktop (`docs/screenshots/packaged-exe-window.png`).
- The NSIS installer installed silently per user with exit code 0; the installed `NUMERA.exe` hash equals the standalone
  asset; the Start Menu shortcut and HKCU uninstall entry (DisplayVersion `1.0.1`) existed; the installed executable
  launched with title `NUMERA` and no crash log; silent uninstall removed the exe, Start Menu shortcut and registry key.
- Full log and captures: branch `ci-verify` in the repository. The first verification dispatch (`52433635245`) failed
  in the workflow's download step (workflow bug); the download was rewritten to use `curl` with error logging and the
  rerun passed.

## 4. Packaging and artifact inspection (statically verified on Linux)

All inspections below ran on the final 1.0.1 artifacts produced by `NUMERA.Packaging/publish-release.sh`
(299 tests → publish → portable ZIP → NSIS 3.09 → checksums/manifest).

### 4.1 Final artifacts and SHA-256

| Artifact | Bytes | Size | SHA-256 |
| --- | ---: | ---: | --- |
| `NUMERA.exe` | 66,149,217 | 63.08 MiB | `3175b9a65368a6795b063b88bf302893efd6f4f88e0e42066842de2fc7693195` |
| `NUMERA-Portable-v1.0.1-win-x64.zip` | 60,551,671 | 57.75 MiB | `1e1412437d225a9c296c307d9d14fc8f6219b22460dcbd701ba88c5087e9befa` |
| `NUMERA-Setup-v1.0.1-win-x64.exe` | 60,019,941 | 57.24 MiB | `e2384588bd17c0cdb9bfffa97d00a9dd103cbe1906c49b16a0f251aeccd62324` |

`sha256sum -c dist/SHA256SUMS.txt` → **all three OK**. The hashes above are identical to the files verified in §3.2.

### 4.2 `NUMERA.exe` inspection

- PE header: **PE32+ (x86-64)**, machine `0x8664`, GUI subsystem (2), single-file bundle (one publish file).
- Resources/version: 9 `RT_ICON` images, group icon, manifest, version resource; `FileVersion 1.0.1.0`,
  `ProductVersion 1.0.1`, `ProductName NUMERA`, `FileDescription NUMERA — Premium Desktop Calculator`.
- Authenticode: **not signed** (security directory size 0). No certificate is claimed.
- Manifest: `asInvoker`, PerMonitorV2 DPI awareness, Windows 10/11 compatibility.
- The compiled `MainWindow.baml` now carries the absolute pack URI
  `pack://application:,,,/NUMERA;component/Assets/NUMERA.ico`; the resource `Assets/NUMERA.ico` exists in
  `NUMERA.g.resources`.

### 4.3 Portable ZIP inspection

```text
NUMERA-Portable-v1.0.1-win-x64/
NUMERA-Portable-v1.0.1-win-x64/NUMERA.exe
NUMERA-Portable-v1.0.1-win-x64/README.txt
NUMERA-Portable-v1.0.1-win-x64/THIRD-PARTY-NOTICES.txt
```

The extracted `NUMERA.exe` SHA-256 equals the standalone executable hash above. `README.txt` and notices carry
version 1.0.1 and the updated verification status.

### 4.4 Installer inspection

- Built with **NSIS 3.09** (Unicode, MUI2, solid LZMA) from `NUMERA.Packaging/installer/NUMERA.nsi`.
- PE32 GUI Intel 80386 stub (standard for NSIS; checks for x64 Windows), `asInvoker` manifest, unsigned.
- Version strings inspected: `NUMERA 1.0.1 Setup`, `1.0.1.0`, `NUMERA-Setup-v1.0.1-win-x64.exe`, `1.0.1`.
- Runtime install/launch/uninstall on a Windows 11 runner: **PASS** (§3.2). Interactive wizard pages and the
  data-retention prompt were not exercised.

### 4.5 Build manifest

`dist/BUILD-MANIFEST.json` (version 1.0.1) records `authenticodeSigned=false` and, after release verification:
`windowsReleaseExecutableLaunchTested=true`, `installerInstallUninstallTestedOnWindows=true`,
`releaseVerification.result="PASS"` with the run URL and timestamp.

## 5. Contrast spot-check (calculated)

| Theme | Pair | Ratio | AA normal text (4.5:1) |
| --- | --- | ---: | --- |
| Dark | Primary `#F6FAFC` on window `#101318` | 17.72 | Pass |
| Dark | Primary `#F6FAFC` on key `#20252D` | 14.66 | Pass |
| Dark | Secondary `#89949F` on window `#101318` | 6.03 | Pass |
| Dark | Secondary `#89949F` on key `#20252D` | 4.99 | Pass |
| Dark | Secondary `#89949F` on history card `#191E25` | 5.42 | Pass |
| Dark | Accent text `#64E2BA` on accent-soft `#1D3A34` | 7.69 | Pass |
| Dark | Equals text `#0B1B17` on accent `#64E2BA` | 11.09 | Pass |
| Dark | Danger `#FF8A8A` on surface `#20252D` | 6.79 | Pass |
| Dark | Accent text `#64E2BA` on surface `#20252D` | 9.63 | Pass |
| Light | Primary `#19212B` on window `#F2F3F5` | 14.62 | Pass |
| Light | Primary `#19212B` on white key/card `#FFFFFF` | 16.23 | Pass |
| Light | Secondary `#667085` on window `#F2F3F5` | **4.48** | **Marginal miss (−0.02)** |
| Light | Secondary `#667085` on white key `#FFFFFF` | 4.97 | Pass |
| Light | Secondary `#667085` on card `#F7F8FA` | 4.68 | Pass |
| Light | Accent text `#0B5E4B` on accent-soft `#E1F0EB` | 6.58 | Pass |
| Light | Equals text `#FFFFFF` on accent `#107D64` | 5.07 | Pass |
| Light | Danger `#B42318` on surface `#FFFFFF` | 6.57 | Pass |
| Light | Accent text `#0B5E4B` on surface `#FFFFFF` | 7.73 | Pass |

Summary: **17 of 18 pairs pass 4.5:1**. The single marginal pair (light secondary text on the fixed `#F2F3F5` window
background, 4.48:1) comes directly from the mandated palette and is documented as a minor limitation. Ratios were
calculated, not measured from rendered pixels.

## 6. Defects found and corrected

| # | Defect | How found | Resolution |
| --- | --- | --- | --- |
| 1 | Scientific-notation exponent off by one below 1 (`0.004` → `4E-2`; `1E-27` → `0.1E-26`) | Automated tests | Fixed formatter exponent logic; regression tests retained |
| 2 | Clipboard parser accepted internal whitespace such as `1 234` | Automated tests | Parser tightened; invalid-input theory rows retained |
| 3 | Theme manager force-refresh path would swap the dictionary and start a fade on every window activation | Desktop code review | `ThemeManager.Apply` exits when preference and effective theme are unchanged |
| 4 | Toggle switch reserved 10 px for an empty content presenter | XAML review + design reference | Content host collapses when `Content` is null |
| 5 | Keypad clear-all was labelled "AC" while the specification lists "C" | Requirement audit | Relabelled "C" |
| 6 | Very long results could clip at minimum window width | Layout review | Display wrapped in `Viewbox StretchDirection=DownOnly` |
| 7 | Mouse wheel over a closed ComboBox could change its value while scrolling Settings | WPF behavior review | `PreviewMouseWheel` forwards wheel events to the settings scroller |
| 8 | History action buttons and memory badge lacked specific accessible names; toast lacked a live setting | Accessibility audit | Bound item-specific names and polite live settings |
| 9 | `AutomationProperties.AccessibilityView` is not available in WPF XAML | Desktop compile | Attribute removed |
| 10 | **1.0.0 startup crash: `XamlParseException` / `TypeConverterMarkupExtension` ("NUMERA could not start."); inner `IOException: Cannot locate resource 'views/assets/numera.ico'`** | **User report on Windows 11; reproduced in Windows CI run `52432023046` via `NUMERA.UiSmoke`** | **`Views/MainWindow.xaml` `Icon` changed from relative `Assets/NUMERA.ico` to absolute `pack://application:,,,/NUMERA;component/Assets/NUMERA.ico` (commit `403e9ee3`); Windows UI smoke run `52432790970` PASS; packaged exe/installer verified in run `52433770693`** |
| 11 | Smoke harness expected ASCII `-5` while the UI displays `−5` (U+2212), and looked up the Settings scroller in the whole window (found the hidden History scroller) | Windows CI run `52432328600` | Harness corrected (also forces Dark for dark renders and exercises the ComboBox drop-down); run `52432790970` PASS |
| 12 | Release verification workflow failed its first download step (PowerShell `Invoke-WebRequest` against tmpfiles) | Verification run `52433635245` | Download step rewritten with link resolution + `curl` + failure logging; run `52433770693` PASS |

## 7. Not executed / not verified

The following were **not** run on a physical Windows 11 desktop and remain unverified:

- DPI scaling at 100/125/150/175/200%, resizing, maximize/restore, window dragging, native snapping, multi-monitor
  placement restore.
- Real keyboard input routing (`PreviewKeyDown`), tab/focus navigation, focus rings, Narrator/NVDA announcements,
  reduced-motion behavior and system-theme live updates through `SystemEvents`.
- Windows clipboard copy/paste interoperability and clipboard-busy retries; CSV save dialog and opening the export in
  a spreadsheet.
- Interactive installer wizard pages, optional Desktop shortcut creation, the data-retention uninstall prompt, and
  installation over an existing 1.0.0 installation.
- Cold startup time, input latency, idle CPU, memory use and resize smoothness. **No runtime performance numbers are
  claimed.** Design targets remain ~2 s cold start and <50 ms input feedback; these are unmeasured.
- Screen-reader semantics, High Contrast mode and non-US keyboard layouts.

A manual Windows checklist for these items is in [`docs/BUILD.md`](BUILD.md#8-manual-windows-verification-checklist).

## 8. Reproduce these checks

```bash
export PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet"
dotnet build NUMERA.sln -c Release --nologo -v minimal
dotnet test NUMERA.Tests/NUMERA.Tests.csproj -c Release --nologo -v minimal
MAKENSIS=/path/to/makensis NSISDIR=/path/to/nsis/share NUMERA.Packaging/publish-release.sh
cd dist && sha256sum -c SHA256SUMS.txt && cd ..
file dist/NUMERA.exe dist/NUMERA-Setup-v1.0.1-win-x64.exe
unzip -l dist/NUMERA-Portable-v1.0.1-win-x64.zip
```

On Windows 11:

```powershell
dotnet build NUMERA.UiSmoke\NUMERA.UiSmoke.csproj -c Release --nologo -v minimal
.\NUMERA.UiSmoke\bin\Release\net8.0-windows\NUMERA.UiSmoke.exe --out ui-smoke-output
Get-Content .\ui-smoke-output\result.txt
```

GitHub Actions (repository `chrisingh0934-cmd/NUMERA`):
- `Windows CI` (`.github/workflows/windows-ci.yml`): build, 299 tests, `NUMERA.UiSmoke`, publish output to `ci-logs`.
- `Verify release assets (Windows)` (`.github/workflows/verify-release.yml`): launch/install/uninstall verification of
  the packaged release assets, publishing output to `ci-verify`.
