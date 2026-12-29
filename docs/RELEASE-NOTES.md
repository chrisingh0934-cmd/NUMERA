# NUMERA 1.0.1 — Release Notes

**Release date:** 2026-12-29  
**Tag:** `v1.0.1` (supersedes `v1.0.0`)  
**Platform:** Windows 11, 64-bit (x64)  
**Runtime:** Self-contained .NET 8 LTS + WPF; no separate runtime installation required

NUMERA is a premium, offline desktop calculator with a precise decimal engine, integrated history, persistent
memory, light/dark/system themes and full keyboard support. Version 1.0.1 is the **startup-crash fix release for
1.0.0**.

> **If you downloaded NUMERA 1.0.0, replace it with 1.0.1.** Version 1.0.0 could not start on Windows 11: it showed
> `NUMERA could not start. Provide value on 'System.Windows.Baml2006.TypeConverterMarkupExtension' threw an
> exception.` and exited. The 1.0.0 release page is kept only for history and is marked superseded.

---

## What was wrong in 1.0.0 and how 1.0.1 fixes it

- **Reported symptom (Windows 11):** a NUMERA error dialog with `Provide value on
  'System.Windows.Baml2006.TypeConverterMarkupExtension' threw an exception.` and the crash-log path
  `%LOCALAPPDATA%\NUMERA\logs\crash.log`. No calculator window appeared.
- **Reproduced on Windows CI:** the new WPF smoke harness reproduced the exact dialog text on a GitHub Actions
  `windows-latest` runner (Windows NT 10.0.26100.0). The inner exception was `System.IO.IOException: Cannot locate
  resource 'views/assets/numera.ico'` thrown from `MainWindow.InitializeComponent()`.
- **Root cause:** `NUMERA.Desktop/Views/MainWindow.xaml` set `Icon="Assets/NUMERA.ico"`. WPF resolves a relative pack
  URI against the folder of the XAML file (`views/`), so it looked for `views/assets/numera.ico`, while the compiled
  resource is embedded at `Assets/NUMERA.ico`. The `ImageSourceConverter` inside `TypeConverterMarkupExtension`
  failed while loading the window.
- **Fix:** `MainWindow.xaml` now uses the explicit absolute pack URI
  `pack://application:,,,/NUMERA;component/Assets/NUMERA.ico` (commit `403e9ee3` in the repository). No calculation,
  layout or behaviour code changed. The same window with the same icon resource was then created, shown and rendered
  successfully by the smoke harness and the packaged executable.
- **Regression guard:** `NUMERA.UiSmoke` (Windows) and the `Windows CI` GitHub Actions workflow run the real
  application resources, `MainWindow`, view model, panels and theme switching on every push, so a XAML/resource
  startup failure now fails CI. `verify-release.yml` launch-checks the packaged executable and installer before
  release.

---

## Download

| Asset | Size | What it is |
| --- | ---: | --- |
| `NUMERA.exe` | 66,149,217 bytes (63.08 MiB) | Primary download. Self-contained single-file executable. Copy anywhere and run. |
| `NUMERA-Portable-v1.0.1-win-x64.zip` | 60,551,671 bytes (57.75 MiB) | `NUMERA.exe` plus `README.txt` and `THIRD-PARTY-NOTICES.txt` in a top-level folder. |
| `NUMERA-Setup-v1.0.1-win-x64.exe` | 60,019,941 bytes (57.24 MiB) | Optional per-user installer (NSIS 3.09). No administrator rights required. |
| `SHA256SUMS.txt` | — | SHA-256 checksums for the three assets above. |
| `BUILD-MANIFEST.json` | — | Build metadata, signing status and verification flags. |

Release page: <https://github.com/chrisingh0934-cmd/NUMERA/releases/tag/v1.0.1>

Source code: <https://github.com/chrisingh0934-cmd/NUMERA>

### SHA-256 checksums

```text
3175b9a65368a6795b063b88bf302893efd6f4f88e0e42066842de2fc7693195  NUMERA.exe
1e1412437d225a9c296c307d9d14fc8f6219b22460dcbd701ba88c5087e9befa  NUMERA-Portable-v1.0.1-win-x64.zip
e2384588bd17c0cdb9bfffa97d00a9dd103cbe1906c49b16a0f251aeccd62324  NUMERA-Setup-v1.0.1-win-x64.exe
```

Verify with PowerShell `Get-FileHash .\NUMERA.exe -Algorithm SHA256` or `sha256sum -c SHA256SUMS.txt`.

> **Unsigned binaries.** Neither `NUMERA.exe` nor the installer is Authenticode code-signed. Windows SmartScreen
> may show "Windows protected your PC" on first launch; choose **More info → Run anyway** after verifying the hash.

---

## Installation

### Portable (recommended for a first look)

1. Download `NUMERA.exe` (or the portable ZIP and extract it).
2. Put it in any writable folder and double-click it.
3. No installer, runtime download, account or internet connection is needed.
4. Settings, history and memory are stored under `%LOCALAPPDATA%\NUMERA`.

### Installer (optional)

1. Run `NUMERA-Setup-v1.0.1-win-x64.exe` as a normal user. There is no UAC prompt (`asInvoker`).
2. Choose the install folder (default `%LOCALAPPDATA%\Programs\NUMERA`) and whether to create a Desktop shortcut (off by default).
3. The wizard creates Start Menu shortcuts and an entry in **Settings → Apps** (HKCU) with version 1.0.1.
4. Uninstall from **Settings → Apps**, the Start Menu **Uninstall NUMERA** shortcut, or `Uninstall.exe` in the install folder.

If a broken 1.0.0 installation exists, uninstall it first (or overwrite its `NUMERA.exe` with the 1.0.1 executable).
The portable executable never requires the installer.

---

## Verification of 1.0.1

**Linux build host (Ubuntu 24.04.5, .NET SDK 8.0.428):**
- Release build: 0 warnings, 0 errors. Automated tests: **299 passed, 0 failed, 0 skipped**.
- Built artifacts: single-file `NUMERA.exe` (66,149,217 bytes), portable ZIP, NSIS 3.09 installer, `SHA256SUMS.txt`, `BUILD-MANIFEST.json`; `sha256sum -c` all OK; PE metadata reports `FileVersion 1.0.1.0` / `ProductVersion 1.0.1`; installer reports ProductVersion 1.0.1; signed = no.

**Windows 11 GitHub Actions runner (`windows-latest`, Windows NT 10.0.26100.0, 64-bit, .NET 8.0.34):**
- `.github/workflows/windows-ci.yml`: solution builds, all 299 xUnit tests pass, and `NUMERA.UiSmoke` **passes**
  (run [`52432790970`](https://github.com/chrisingh0934-cmd/NUMERA/actions/runs/52432790970) was the first green run
  after the fix; later runs on the 1.0.1 pipeline also passed).
- The UI smoke harness loaded the real App resources, constructed `MainWindow` and showed it at 404 × 620, checked
  `2+2=4`, `10−15=−5`, `12×12=144`, `100÷4=25`, `0.1+0.2=0.3`, `200+10%=220`, repeated equals, `√81=9`, memory
  store/recall, division-by-zero error and recovery, applied Dark/Light/System themes, opened History (dark/light),
  Settings (light top and scrolled lower part, dark), a settings ComboBox drop-down and the reset confirmation dialog,
  closed the window and rendered nine 808 × 1240 PNGs of the client area.
- `.github/workflows/verify-release.yml` run [`52433770693`](https://github.com/chrisingh0934-cmd/NUMERA/actions/runs/52433770693)
  (**PASS**) downloaded the exact release assets before publishing and checked on Windows 11:
  - `NUMERA.exe` SHA-256 `3175b9a6…7693195` — started, stayed alive, main window handle present, title `NUMERA`, **no crash log written**; a real desktop capture of the window was saved (`docs/screenshots/packaged-exe-window.png`).
  - Installer SHA-256 `e2384588…d62324` — silent install exit code 0; installed `NUMERA.exe` SHA-256 identical to the standalone asset; Start Menu shortcut present; uninstall registry `DisplayVersion = 1.0.1`; installed executable launched with title `NUMERA` and no crash log; silent uninstall removed the exe, Start Menu shortcut and registry key.
- The full verification log is recorded in [`CI-VERIFICATION.md`](CI-VERIFICATION.md). Real application captures are in
  [`docs/screenshots/`](screenshots/).

**Not verified (remaining limitations):**
- DPI scaling at 100/125/150/175/200%, resizing, maximize/restore, snapping, multi-monitor placement.
- Real keyboard input routing, focus navigation, screen-reader announcements (Narrator/NVDA), reduced-motion behavior.
- Clipboard interop and the CSV save dialog.
- Interactive installer wizard pages, Desktop shortcut option, and the data-retention uninstall prompt (only silent
  install/launch/uninstall were executed).
- Cold startup time, input latency, idle CPU and memory use were not measured; no runtime performance numbers are claimed.
- The binaries are unsigned; SmartScreen may warn.
- Installer uses a 32-bit NSIS stub (normal for NSIS) with an x64 OS check.
- Light-theme secondary text on the fixed `#F2F3F5` background measures 4.48:1 contrast (marginal vs. WCAG AA).
- No dedicated High Contrast theme; US-layout punctuation shortcuts; no scientific/trigonometric functions, unit
  conversion or programmer mode; history/memory are local only.

---

## Highlights (unchanged from 1.0.0)

- **Standard calculator done right** — addition, subtraction, multiplication, division, percent, sign change, square, square root, reciprocal, backspace, clear entry, clear all, equals and repeated equals, with immediate-execution chaining and decimal arithmetic (`System.Decimal`).
- **Predictable percentage semantics** — `200 + 10% = 220`, `200 − 10% = 180`, `200 × 10% = 20`, `200 ÷ 10% = 2000`.
- **Recoverable errors** — division by zero, square root of a negative number, overflow, underflow and invalid input show clear messages; recover with a digit, decimal, C, CE or Backspace without restarting, and memory is preserved.
- **Memory with indicator** — MC, MR, M+, M−, MS; works with negative, decimal and zero values; optional persistence across sessions; visible badge and clear status feedback.
- **History panel** — every calculation stores its original expression, result and timestamp. Scroll, reuse a result, copy a result or a complete calculation, delete entries, clear all with confirmation, export as CSV, and set a limit (25/50/100/250/500 entries; default 100).
- **Settings panel** — System / Light / Dark theme, always on top, thousands separator, display precision (2, 4, 6, 8, 10 or 12 decimals; default 10), save history and memory toggles, history limit, reset preferences with confirmation, and About NUMERA (shows Version 1.0.1).
- **Full keyboard control** — digits, decimal, `+ - * /`, Enter, `=`, Backspace, Escape, Delete, Ctrl+C, Ctrl+V, main row and numeric keypad. Pressed keys flash the matching button.
- **Refined window** — custom title bar, native snapping, resizable from 344 × 560 to full screen, remembered position and size clamped safely onto the current monitors, PerMonitorV2 high-DPI support.
- **Two tuned themes** — the NUMERA dark and light palettes, live theme cross-fade, and automatic following of the Windows app theme in System mode.
- **Calm, short motion** — 90–170 ms transitions for hover, press, keyboard flash, panels and theme change; Windows "Animation effects" off snaps states immediately.
- **Offline and private** — no telemetry, analytics, advertising, accounts, network calls or web views.
- **Accessibility-minded** — accessible names, logical tab order, visible focus rings, live-region display and toast, tooltips, non-color-only state cues, focus-trapped confirmation dialog.

---

## Required examples verified by automated tests

| Input | Result |
| --- | --- |
| `2 + 2 =` | `4` |
| `10 − 15 =` | `−5` |
| `12 × 12 =` | `144` |
| `100 ÷ 4 =` | `25` |
| `0.1 + 0.2 =` | `0.3` |
| `200 + 10%` | `220` |
| `200 − 10%` | `180` |
| `200 × 10%` | `20` |
| `200 ÷ 10%` | `2000` |
| `81 √` | `9` |
| `12 x²` | `144` |
| `4 1/x` | `0.25` |
| `5 + 2 = = =` | `7`, `9`, `11` |

The engine examples are covered by the xUnit suite on Linux and Windows CI; the first, second, third, fourth,
decimal, percentage, square-root, repeated-equals, memory and error-recovery examples are additionally exercised by
`NUMERA.UiSmoke` through the real WPF view model on Windows.

---

## Precision and rounding

- Calculations use .NET `System.Decimal` (96-bit integer mantissa, base-10 scaling), so common decimal calculations such as `0.1 + 0.2 = 0.3` are exact.
- Results are rounded for display to the selected precision (default 10 decimal places) using **half away from zero**; the full stored decimal remains available for subsequent operations. Internal operations are rounded to at most 28 decimal places.
- Square root starts from a double-precision estimate and runs Newton–Raphson iteration `x ← (x + value / x) / 2` at decimal precision until the value stops changing (maximum 64 iterations). `√2` displays as `1.4142135624` at default precision and `1.414213562373` at precision 12.
- Scientific notation is used for display when `|x| ≥ 1e15` or `0 < |x| < 10^−precision` (for example `2.5E+15`).
- Division by zero, negative square roots, overflow beyond `±7.9228162514264337593543950335` and underflow below `±1E-28` produce recoverable errors.
- Full rules: [`ARCHITECTURE.md` § 6](ARCHITECTURE.md#6-numeric-precision-rounding-and-formatting).

---

## System requirements

- Windows 11 x64 (Windows 10 x64 is expected to work but was not a target of runtime verification).
- x64 processor and free disk space for the executable plus the .NET single-file extraction cache (disk use not measured on Windows).
- No .NET runtime, administrator privileges, network connection or account.
- Optional fonts: **Segoe UI Variable** (included with Windows 11) with fallback to Segoe UI / Arial.

---

## Privacy

NUMERA stores only its own settings, optional memory value, optional calculation history and a local crash log under
`%LOCALAPPDATA%\NUMERA`. It contains no networking code, telemetry, analytics or advertising, and never transmits
data. Uninstalling with data deletion removes the folder; portable use leaves it in place until deleted manually.

## Support and feedback

- Issue tracker: <https://github.com/chrisingh0934-cmd/NUMERA/issues>
- Source, build guide and architecture: <https://github.com/chrisingh0934-cmd/NUMERA>

## Development duration

- NUMERA 1.0.0 initial development: **1 h 32 min 41 s** (2026-12-29 00:33:26 → 02:06:07 UTC).
- NUMERA 1.0.1 startup-fix follow-up: about **37 minutes** (2026-12-29 ~02:10 → ~02:47 UTC), including the
  Windows UI smoke harness, fix, rebuild and release-asset verification.
