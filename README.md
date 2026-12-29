<p align="center"><img src="docs/assets/numera-icon-512.png" width="112" height="112" alt="NUMERA application icon: a mint sigma and decimal point on a deep ink tile"></p>

<h1 align="center">NUMERA — Premium Desktop Calculator</h1>

<p align="center">A precise, minimalist, offline calculator for Windows 11. Native C# / .NET 8 / WPF. Version 1.0.1.</p>

NUMERA is a self-contained native Windows desktop calculator: a decimal-accurate immediate-execution engine, a
calm two-theme interface with its own vector icon set, persistent memory and history, CSV export, full keyboard
control and thoughtful accessibility. It needs no installer, runtime download, account, browser, server or network.

> **NUMERA 1.0.1 fixes the startup crash of 1.0.0.** Version 1.0.0 closed immediately with a "NUMERA could not start."
> dialog (`Provide value on 'System.Windows.Baml2006.TypeConverterMarkupExtension' threw an exception.`). The cause
> was the relative window-icon path `Assets/NUMERA.ico` in `Views/MainWindow.xaml`, which WPF resolved to the
> non-existent `views/assets/numera.ico`. The icon now uses the absolute pack URI
> `pack://application:,,,/NUMERA;component/Assets/NUMERA.ico`. Download **1.0.1** below; the 1.0.0 release is kept
> only for history and is marked superseded.

## Download NUMERA 1.0.1

Release page: **<https://github.com/chrisingh0934-cmd/NUMERA/releases/tag/v1.0.1>**

| Download | Size | Description |
| --- | ---: | --- |
| **[NUMERA.exe](https://github.com/chrisingh0934-cmd/NUMERA/releases/download/v1.0.1/NUMERA.exe)** | 66,149,217 bytes (63.08 MiB) | Primary download. Self-contained single-file Windows x64 executable. Save it anywhere and run. |
| [NUMERA-Portable-v1.0.1-win-x64.zip](https://github.com/chrisingh0934-cmd/NUMERA/releases/download/v1.0.1/NUMERA-Portable-v1.0.1-win-x64.zip) | 60,551,671 bytes (57.75 MiB) | Portable ZIP with `NUMERA.exe`, `README.txt` and `THIRD-PARTY-NOTICES.txt`. |
| [NUMERA-Setup-v1.0.1-win-x64.exe](https://github.com/chrisingh0934-cmd/NUMERA/releases/download/v1.0.1/NUMERA-Setup-v1.0.1-win-x64.exe) | 60,019,941 bytes (57.24 MiB) | Optional per-user installer (NSIS 3.09); no administrator rights required. |
| [SHA256SUMS.txt](https://github.com/chrisingh0934-cmd/NUMERA/releases/download/v1.0.1/SHA256SUMS.txt) | — | Checksums for all release files. |
| [BUILD-MANIFEST.json](https://github.com/chrisingh0934-cmd/NUMERA/releases/download/v1.0.1/BUILD-MANIFEST.json) | — | Build metadata, signing status and verification flags. |

```text
3175b9a65368a6795b063b88bf302893efd6f4f88e0e42066842de2fc7693195  NUMERA.exe
1e1412437d225a9c296c307d9d14fc8f6219b22460dcbd701ba88c5087e9befa  NUMERA-Portable-v1.0.1-win-x64.zip
e2384588bd17c0cdb9bfffa97d00a9dd103cbe1906c49b16a0f251aeccd62324  NUMERA-Setup-v1.0.1-win-x64.exe
```

> **Verification status — please read.** NUMERA 1.0.1 was built and cross-compiled on Linux (Ubuntu 24.04.5) with
> .NET SDK 8.0.428. **299/299 automated tests pass**, the Release solution builds with 0 warnings/0 errors, and the
> same source was built and tested on a **Windows 11 GitHub Actions runner** (`windows-latest`,
> `Microsoft Windows NT 10.0.26100.0`, .NET 8.0.34). On that runner the **NUMERA.UiSmoke** harness loaded the real
> WPF application, created and showed `MainWindow`, drove calculations and memory through the real view model,
> switched themes, opened the History, Settings and confirmation views, opened a Settings drop-down, and rendered the
> client area to PNG — run `52432790970` (**pass**; later re-runs on the same UI passed as well). The packaged
> **release assets** were then checked on a Windows 11 runner before publishing (run `52433770693`, **pass**):
> `NUMERA.exe` started with a visible window titled `NUMERA`, no crash log was written, the installer performed a
> silent per-user install (installed exe SHA-256 identical, Start Menu shortcut present, `DisplayVersion 1.0.1`), the
> installed executable started the same way, and the silent uninstall removed the exe, shortcut and registry entry.
>
> **Not verified:** DPI scaling at 100–200%, window snapping/multi-monitor, real keyboard/focus/screen-reader
> behavior, clipboard interoperability, the CSV save dialog, the interactive installer wizard and its data-retention
> prompt, or runtime performance numbers were not tested on a physical PC. The binaries are **not code-signed**;
> Windows SmartScreen may show an unknown-publisher warning. Verify the SHA-256 checksum before running. See
> [TEST-REPORT.md](docs/TEST-REPORT.md) and [CI-VERIFICATION.md](docs/CI-VERIFICATION.md) for the exact record.

## Real application captures (NUMERA 1.0.1 verification)

These images were produced by the running application, not by a mockup tool. The first seven are client-area renders
from the WPF window made by `NUMERA.UiSmoke` on the GitHub Actions Windows 11 runner (run `52432790970`); the last is
a real desktop capture of the packaged `NUMERA.exe` window taken by the release verification workflow (run
`52433770693`).

| Calculator — Dark | Calculator — Light |
| :---: | :---: |
| ![NUMERA calculator, dark theme, running in WPF](docs/screenshots/calculator-dark.png) | ![NUMERA calculator, light theme, running in WPF](docs/screenshots/calculator-light.png) |

| History — Dark | History — Light |
| :---: | :---: |
| ![NUMERA history panel, dark theme](docs/screenshots/history-dark.png) | ![NUMERA history panel, light theme](docs/screenshots/history-light.png) |

| Settings — Light | Settings — Dark |
| :---: | :---: |
| ![NUMERA settings panel, light theme](docs/screenshots/settings-light.png) | ![NUMERA settings panel, dark theme](docs/screenshots/settings-dark.png) |

| Confirmation dialog — Light | Packaged NUMERA.exe window (Windows 11 runner) |
| :---: | :---: |
| ![NUMERA reset preferences confirmation dialog](docs/screenshots/confirmation-light.png) | ![The packaged NUMERA.exe running with its window visible](docs/screenshots/packaged-exe-window.png) |

## Design references (not runtime screenshots)

These earlier images were rendered from the palette, spacing and typography specifications with Selawik standing in
for Segoe UI Variable. They are **design references**, kept for comparison with the real captures above.

| Calculator — Dark | Calculator — Light |
| :---: | :---: |
| ![Design reference: NUMERA calculator in dark theme](docs/assets/design/design-ref-calculator-dark.png) | ![Design reference: NUMERA calculator in light theme](docs/assets/design/design-ref-calculator-light.png) |

| History — Dark | Settings — Light |
| :---: | :---: |
| ![Design reference: NUMERA history panel in dark theme](docs/assets/design/design-ref-history-dark.png) | ![Design reference: NUMERA settings panel in light theme](docs/assets/design/design-ref-settings-light-top.png) |

The original application icon (sigma and decimal point on a deep ink tile) is generated as a multi-resolution
`NUMERA.ico` (16–256 px) by [`scripts/generate_icon.py`](scripts/generate_icon.py); see
[`docs/assets/icon-preview-sheet.png`](docs/assets/icon-preview-sheet.png).

## Features

- **Standard calculator, immediate execution** — `+`, `−`, `×`, `÷`, `%`, `±`, `x²`, `√`, `1/x`, Backspace (delete last digit), CE (clear entry), C (clear all), `=` and repeated `=`. Chained operations evaluate left to right as shown on the expression line.
- **Accurate decimal arithmetic** — `System.Decimal` throughout; `0.1 + 0.2 = 0.3`; display rounded half away from zero to 2/4/6/8/10/12 places without changing the stored value; scientific notation for very large or very small results.
- **Deliberate edge-case handling** — division by zero, square root of a negative number, overflow, underflow, invalid input, repeated operators, multiple decimal points, negative zero and rapid input are handled predictably. Errors are readable, screen-reader-announced and recoverable with a digit, decimal, C, CE or Backspace; memory survives.
- **Memory** — `MC`, `MR`, `M+`, `M−`, `MS` with an always-clear `M` indicator; correct for zero, negative and fractional values; optional persistence between sessions.
- **History panel** — expression, result and local timestamp for every completed calculation; scroll, reuse a result, copy a result, copy the full calculation, delete one entry, clear all with confirmation, export CSV, persistent with configurable limit (25/50/100/250/500; default 100).
- **Settings panel** — System / Light / Dark theme, always on top, thousands separator, display precision, save history, save memory, history limit, reset preferences with confirmation, About NUMERA. Settings apply immediately and persist under `%LOCALAPPDATA%\NUMERA`.
- **Full keyboard control** — digits, `.`, `+ - * /`, `Enter`, `=`, `Backspace`, `Escape`, `Delete`, `Ctrl+C`, `Ctrl+V`, main row and numeric keypad. Matching keys flash on screen.
- **Refined native window** — custom title bar with functional Windows controls, native dragging, snapping and shadow via `WindowChrome`; default 404 × 620 DIPs, resizable down to 344 × 560, PerMonitorV2 high-DPI support; remembers size, position and maximized state and clamps off-screen positions back onto a visible monitor.
- **Two tuned themes** — fixed NUMERA palettes (below), live cross-fade, System mode follows the Windows app theme.
- **Quiet, fast motion** — 90–170 ms hover, press, keyboard flash, panel, toast and theme transitions; Windows "Animation effects" off makes them snap immediately.
- **Accessibility-minded** — accessible names on every control, logical tab order, visible focus rings, polite live regions for results/errors/toasts, tooltips, non-color-only state cues, focus-trapped confirmation dialog, 28 px+ action targets and keypad keys of at least 72 × 44 DIPs at minimum window size.
- **Private and secure by design** — fully offline, no telemetry/analytics/ads/accounts/network code, no dynamic code evaluation, validated clipboard input and persisted files, corrupt storage quarantined, local crash log only, `asInvoker` manifest, per-user install.

### Theme palettes

| Token | Dark | Light |
| --- | --- | --- |
| Main background | `#101318` | `#F2F3F5` |
| Secondary surfaces / keys | `#20252D` | `#FFFFFF` |
| Operator surfaces | `#263B3B` | `#DBE9E5` |
| Primary accent | `#64E2BA` | `#107D64` |
| Primary text | `#F6FAFC` | `#19212B` |
| Secondary text | `#89949F` | `#667085` |

## Quick start

### Portable

1. Download `NUMERA.exe` to any writable folder and double-click it.
2. That is all — no installer, no .NET runtime download, no internet connection, no account.
3. Optional data (settings, `history.json`, `memory.json`, `logs\crash.log`) lives in `%LOCALAPPDATA%\NUMERA`.

### Installer (optional)

1. Run `NUMERA-Setup-v1.0.1-win-x64.exe` as a normal user (no UAC prompt).
2. Accept the default folder `%LOCALAPPDATA%\Programs\NUMERA` and choose whether to add a Desktop shortcut (off by default).
3. The wizard adds Start Menu shortcuts (NUMERA and Uninstall NUMERA) and an HKCU entry under **Settings → Apps**.
4. Uninstall from Settings → Apps or the Start Menu. The uninstaller asks whether to delete `%LOCALAPPDATA%\NUMERA`; silent uninstalls keep your data.

The portable executable never requires the installer. Close NUMERA before installing or uninstalling. If you used
1.0.0, uninstall it (or replace its `NUMERA.exe`) before installing 1.0.1.

## Using NUMERA

### Keyboard shortcuts

| Keys | Action |
| --- | --- |
| `0`–`9`, numpad `0`–`9` | Enter digits |
| `.`, numpad `.` | Decimal point |
| `+`, numpad `+`, `Shift` + `=` | Add |
| `-`, numpad `-` | Subtract |
| `*`, `Shift` + `8`, numpad `*` | Multiply |
| `/`, numpad `/` | Divide |
| `Enter`, numpad `Enter`, `=` | Equals |
| `Backspace` | Delete last digit |
| `Escape` | Close an open panel; otherwise Clear all (`C`) |
| `Delete` | Clear entry (`CE`) |
| `Ctrl+C` | Copy current result |
| `Ctrl+V` | Validate and paste a number |

Digits and Backspace auto-repeat; operators, equals, unary and memory keys ignore repeated key-down events so a held key cannot trigger accidental repeated operations. Calculator shortcuts are paused while a panel or confirmation dialog is open; the confirmation dialog traps focus and supports `Escape` (cancel) and `Enter` (confirm).

### Required examples

| Input | Result |
| --- | --- |
| `2 + 2 =` | `4` |
| `10 − 15 =` | `−5` |
| `12 × 12 =` / `12 x²` | `144` |
| `100 ÷ 4 =` | `25` |
| `0.1 + 0.2 =` | `0.3` |
| `200 + 10%` | `220` |
| `200 − 10%` | `180` |
| `200 × 10%` | `20` |
| `200 ÷ 10%` | `2000` |
| `81 √` | `9` |
| `4 1/x` | `0.25` |
| `5 + 2 = = =` | `7`, then `9`, then `11` |

Unit tests verify these against the actual engine on Linux and Windows CI; the Windows UI smoke harness also drives
`2 + 2 = 4`, `10 − 15 = −5`, `12 × 12 = 144`, `100 ÷ 4 = 25`, `0.1 + 0.2 = 0.3`, `200 + 10% = 220`, repeated equals,
`√81 = 9`, memory store/recall, division-by-zero error and recovery through the real view model. Paste accepts
plain, signed, grouped and scientific numbers; malformed text or out-of-range values are rejected with a friendly
status message and no state change.

### Precision and rounding

- Arithmetic uses `System.Decimal` (96-bit mantissa, base-10 scale 0–28) — exact for `0.1 + 0.2` and typical financial calculations when the result fits.
- Display rounds to the selected precision (default **10** decimal places, choices 2/4/6/8/10/12) with **half away from zero** and strips trailing zeros. Stored values are never rounded to display precision; consecutive operations use the full decimal.
- Scientific notation is shown when `|x| ≥ 1e15` or `0 < |x| < 10^−precision` (e.g. `2.5E+15`, `1E-27`), mantissa rounded half away from zero.
- Square root uses decimal Newton–Raphson iteration from a double-precision estimate until convergence (maximum 64 steps); results are approximate beyond the converged digits and rounded only for display. `√81 = 9` exactly; `√2 = 1.4142135624` at default precision.
- Division by zero, negative square roots, overflow beyond the decimal range and non-zero underflow produce recoverable error states instead of crashes.

Exact rules and state transitions: [ARCHITECTURE.md § 5–6](docs/ARCHITECTURE.md#5-calculation-engine).

### Memory

- `MS` stores the displayed value (including zero); `M+`/`M−` add or subtract it (starting from zero when memory is empty); `MR` recalls it (as the second operand if an operator is pending); `MC` clears it.
- An `M` badge appears whenever memory holds a value, including zero. Memory overflow reports `Overflow` and keeps the previous memory value. Memory operations never create history entries.
- "Save memory between sessions" controls persistence; turning it off removes `memory.json` at startup.

### History and CSV export

Every completed binary, percent or unary calculation records its original expression, result and timestamp. Open the
History panel from the title bar to scroll (newest first), **Use** a result, **Copy result**, **Copy calculation**,
delete a single entry, **Clear all** (with confirmation) or **Export CSV**. The configurable limit is 25, 50, 100
(default), 250 or 500 entries; oldest entries are trimmed first. CSV files are UTF-8 with BOM, header
`Timestamp (UTC),Expression,Result`, ISO-8601 UTC timestamps, and RFC-4180 quoting.

### Settings

Theme (System/Light/Dark), Always on top, Thousands separator, Display precision, Save calculation history, Save
memory between sessions, History storage limit, Reset preferences, About NUMERA. Changes apply immediately (theme,
always-on-top, grouping, precision, history limit and save toggles) and are saved to `settings.json`.

### Local data and recovery

| Path under `%LOCALAPPDATA%\NUMERA` | Contents |
| --- | --- |
| `settings.json` | Preferences and last window placement |
| `history.json` | Calculation history (when saving is enabled) |
| `memory.json` | Memory register (when saving is enabled) |
| `logs\crash.log` | Local-only crash log (rotated at 128 KB) |

Writes are atomic (temp file + replace). Corrupt files are quarantined as `<name>.corrupt-<UTC timestamp>` and the
app falls back to safe defaults; malformed individual history records are skipped; unreadable or unwritable folders
produce a non-fatal status message. Nothing is ever uploaded.

## Architecture

```
NUMERA.Core      net8.0          Decimal engine, formatting, clipboard parser, settings/history/memory/window placement services
NUMERA.Desktop   net8.0-windows  WPF views, MVVM view models, controls, themes, platform adapters (clipboard, dialogs, theme, motion)
NUMERA.Tests     net8.0          xUnit tests (299 cases)
NUMERA.UiSmoke   net8.0-windows  Windows-only WPF smoke harness used by GitHub Actions (window, commands, panels, screenshots)
NUMERA.Packaging scripts, NSIS installer source, portable extras, release metadata
docs/            architecture, progress log, build guide, test report, release notes, QA audit, screenshots, design references
scripts/         icon generator (Pillow, development only)
```

- `NUMERA.Core` has **zero NuGet dependencies**; `NUMERA.Desktop` has no third-party dependencies beyond the .NET 8 Windows Desktop framework.
- MVVM is enforced with small local primitives (`ObservableObject`, `RelayCommand`); no MVVM framework is bundled. Calculation logic lives only in `CalculatorEngine`, never in click handlers.
- Centralized error containment logs unexpected exceptions locally and shows a one-time recovery dialog for UI-thread faults.
- Full details: [ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Build from source

Prerequisites: **.NET 8 SDK** (LTS), Git; optional **NSIS 3.x** for the installer, Python 3 for metadata on Linux/macOS.
The first restore needs NuGet access to download `win-x64` runtime packs; the app itself never uses the network.

```bash
dotnet build NUMERA.sln -c Release --nologo -v minimal
dotnet test NUMERA.Tests/NUMERA.Tests.csproj -c Release --nologo -v minimal
```

Expected: build 0 warnings / 0 errors; tests **299 passed, 0 failed, 0 skipped**.

Windows UI smoke harness (runs on Windows 11 only):

```powershell
dotnet build NUMERA.UiSmoke\NUMERA.UiSmoke.csproj -c Release --nologo -v minimal
.\NUMERA.UiSmoke\bin\Release\net8.0-windows\NUMERA.UiSmoke.exe --out ui-smoke-output
# result.txt ends with "RESULT: PASS"; PNG renders are written next to it
```

Full release pipeline (tests → single-file publish → portable ZIP → NSIS installer → checksums + manifest):

```bash
# Linux / macOS
MAKENSIS=/path/to/makensis NUMERA.Packaging/publish-release.sh

# Windows PowerShell (NSIS on PATH or -MakeNsisPath "...\makensis.exe")
powershell -ExecutionPolicy Bypass -File .\NUMERA.Packaging\publish-release.ps1
```

The Linux script produced the delivered artifacts; release verification of the packaged exe and installer runs on
Windows in GitHub Actions. Step-by-step instructions, publish flags, verification commands and the remaining manual
Windows test checklist are in [BUILD.md](docs/BUILD.md).

## Automated tests and Windows verification

Linux build host (Ubuntu 24.04.5, .NET SDK 8.0.428): **299 passed, 0 failed, 0 skipped**. Windows 11 GitHub Actions
runner (.NET 8.0.34): same **299 passed**, plus the WPF UI smoke harness **PASS** and the release-asset verification
**PASS**.

| Suite | Cases |
| --- | ---: |
| `CalculatorEngineTests` | 80 |
| `CalculatorMemoryTests` | 14 |
| `ClipboardNumberParserTests` | 58 |
| `HistoryServiceTests` | 22 |
| `MemoryServiceTests` | 16 |
| `NumberFormatterTests` | 44 |
| `RobustnessTests` (6 seeded 500-step key walks, error-recovery matrix, long chains, repeated equals, clipboard stability) | 25 |
| `SettingsServiceTests` | 23 |
| `WindowPlacementHelperTests` | 17 |
| **Total** | **299** |

Two real engine/formatter defects were found by tests during development (scientific exponent off by one below 1;
clipboard parser accepting internal spaces) and fixed with regression tests. The startup crash reported on Windows 11
after the 1.0.0 release was reproduced on the Windows CI runner, fixed with an absolute icon pack URI, and guarded by
the `NUMERA.UiSmoke` harness. Other defects found during desktop review and their fixes are listed in
[TEST-REPORT.md](docs/TEST-REPORT.md#5-defects-found-and-corrected).

## Verification, limitations and performance

**Verified (release 1.0.1):** Linux Release build (0 warnings/0 errors), 299 automated tests, single-file publish
(66,149,217 bytes), PE32+ x86-64 GUI executable with 9 icon sizes, manifest, version metadata `1.0.1.0` and embedded
WPF native libraries; portable ZIP contents and hash; NSIS 3.09 installer archive containing `NUMERA.exe` (hash
matches) and generated `Uninstall.exe`; `asInvoker` manifest on both; unsigned status; `sha256sum -c` all OK; theme
contrast ratios calculated. On a Windows 11 GitHub Actions runner: solution build and 299 tests pass; `NUMERA.UiSmoke`
shows the real WPF window, drives arithmetic/memory/error recovery through the real view model, switches themes,
opens History/Settings/confirmation views and a ComboBox drop-down, and renders 9 PNGs; the packaged `NUMERA.exe`
launches with a visible `NUMERA` window and no crash log; the installer silently installs, writes the shortcut and
registry entry (`DisplayVersion 1.0.1`), the installed exe launches identically, and silent uninstall removes the
files, shortcut and registry key.

**Not verified:** DPI scaling at 100–200%; resizing, snapping, full-screen and multi-monitor restore; real
keyboard/focus/screen-reader behavior; clipboard interop; system-theme live updates; CSV save dialog; interactive
installer wizard and data-retention prompt; cold startup, input latency, idle CPU and memory use. No runtime
performance numbers are claimed. Design targets remain ≤ ~2 s cold start and <50 ms input feedback.

**Known limitations:** unsigned binaries (SmartScreen warning expected); 32-bit NSIS installer stub with x64 OS
check; light secondary text on the fixed `#F2F3F5` window background is 4.48:1 (marginal vs. WCAG AA 4.5:1); no
dedicated High Contrast theme; keyboard punctuation shortcuts target a US layout; no scientific/trigonometric
functions, unit conversion or programmer mode; local-only history with no backup/sync.

See [TEST-REPORT.md](docs/TEST-REPORT.md) for the full verification record, [CI-VERIFICATION.md](docs/CI-VERIFICATION.md)
for the Windows Actions runs, and [QA-AUDIT.md](docs/QA-AUDIT.md) for the requirement-by-requirement audit.

## Documentation

| Document | Contents |
| --- | --- |
| [ARCHITECTURE.md](docs/ARCHITECTURE.md) | System design, calculation semantics, precision, persistence, themes, keyboard, accessibility, packaging |
| [PROGRESS.md](docs/PROGRESS.md) | Checkpoint-by-checkpoint development log, including the 1.0.1 startup-fix follow-up |
| [CHANGELOG.md](docs/CHANGELOG.md) | Release change history |
| [BUILD.md](docs/BUILD.md) | Build, publish, installer and manual Windows verification checklist |
| [TEST-REPORT.md](docs/TEST-REPORT.md) | Executed tests, Windows CI runtime results, artifact inspection, defect log, unverified items |
| [CI-VERIFICATION.md](docs/CI-VERIFICATION.md) | GitHub Actions runs: Windows build/tests, UI smoke harness, release-asset launch/install checks |
| [RELEASE-NOTES.md](docs/RELEASE-NOTES.md) | 1.0.1 release notes, the 1.0.0 startup fix, installation, limitations |
| [QA-AUDIT.md](docs/QA-AUDIT.md) | Requirement-by-requirement quality audit with 1.0.1 addendum |

## Privacy and security

NUMERA has no network client, telemetry, analytics, advertising, accounts, web views, auto-update or dynamic code
evaluation. It runs as the invoking user, stores only its own files under `%LOCALAPPDATA%\NUMERA`, validates
clipboard and persisted input, and never transmits data. Release builds are unsigned; no signing is claimed.

## Development duration

Initial 1.0.0 development took **1 h 32 min 41 s** of wall-clock time, from **2026-12-29 00:33:26 UTC** to the
initial release audit at **2026-12-29 02:06:07 UTC**. The 1.0.1 follow-up (diagnosis of the reported startup crash,
Windows UI smoke harness, fix, rebuild and release verification) took about **37 minutes**, from roughly
**02:10 UTC** to **02:47 UTC** on the same day; see [PROGRESS.md](docs/PROGRESS.md).

## Third-party notices

The application itself bundles only the .NET 8 runtime and WPF; NuGet test dependencies (xUnit, Microsoft.NET.Test.Sdk,
xunit.runner.visualstudio) are used for testing only. NSIS is used only to build the installer. See
[`NUMERA.Packaging/portable/THIRD-PARTY-NOTICES.txt`](NUMERA.Packaging/portable/THIRD-PARTY-NOTICES.txt) for details.
