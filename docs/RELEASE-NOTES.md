# NUMERA 1.0.0 — Release Notes

**Release date:** 2026-12-29  
**Tag:** `v1.0.0`  
**Platform:** Windows 11, 64-bit (x64)  
**Runtime:** Self-contained .NET 8 LTS + WPF; no separate runtime installation required

NUMERA is a premium, offline desktop calculator with a precise decimal engine, integrated history, persistent
memory, light/dark/system themes and full keyboard support. Version 1.0.0 is the first public release.

---

## Download

| Asset | Size | What it is |
| --- | ---: | --- |
| `NUMERA.exe` | 66,149,164 bytes (63.08 MiB) | Primary download. Self-contained single-file executable. Copy anywhere and run. |
| `NUMERA-Portable-v1.0.0-win-x64.zip` | 60,551,854 bytes (57.75 MiB) | `NUMERA.exe` plus `README.txt` and `THIRD-PARTY-NOTICES.txt` in a top-level folder. |
| `NUMERA-Setup-v1.0.0-win-x64.exe` | 60,016,385 bytes (57.24 MiB) | Optional per-user installer (NSIS 3.09). No administrator rights required. |
| `SHA256SUMS.txt` | — | SHA-256 checksums for the three assets above. |
| `BUILD-MANIFEST.json` | — | Build metadata, signing status and verification flags. |

Release page: <https://github.com/chrisingh0934-cmd/NUMERA/releases/tag/v1.0.0>

Source code: <https://github.com/chrisingh0934-cmd/NUMERA>

### SHA-256 checksums

```
f565f46ec471e21f1fbd942b48b377eb98c4425a631fe2cf92d292aeee54b190  NUMERA.exe
337c584c039cc5bc1fe4526c1a87a480676bd1e20aa2d5f11dadf74c06086435  NUMERA-Portable-v1.0.0-win-x64.zip
c3fc8185b234d03983dd4652db4cd051b88045d3a3393fdae57f36f54623dd76  NUMERA-Setup-v1.0.0-win-x64.exe
```

Verify with PowerShell `Get-FileHash .\NUMERA.exe -Algorithm SHA256` or `sha256sum -c SHA256SUMS.txt`.

> **Unsigned binaries.** Neither `NUMERA.exe` nor the installer is Authenticode code-signed. Windows SmartScreen
> may show "Windows protected your PC" on first launch; choose **More info → Run anyway** after verifying the hash.
> Code signing is planned for a future release.

---

## Installation

### Portable (recommended for a first look)

1. Download `NUMERA.exe` (or the portable ZIP and extract it).
2. Put it in any writable folder and double-click it.
3. No installer, runtime download, account or internet connection is needed.
4. Settings, history and memory are stored under `%LOCALAPPDATA%\NUMERA`.

### Installer (optional)

1. Run `NUMERA-Setup-v1.0.0-win-x64.exe` as a normal user. There is no UAC prompt (`asInvoker`).
2. Choose the install folder (default `%LOCALAPPDATA%\Programs\NUMERA`) and whether to create a Desktop shortcut (off by default).
3. The wizard creates Start Menu shortcuts and an entry in **Settings → Apps** (HKCU).
4. Uninstall from **Settings → Apps**, the Start Menu **Uninstall NUMERA** shortcut, or `Uninstall.exe` in the install folder. The uninstaller asks whether to delete your NUMERA data in `%LOCALAPPDATA%\NUMERA`; silent uninstalls keep it.

The portable executable never requires the installer.

---

## Highlights

- **Standard calculator done right** — addition, subtraction, multiplication, division, percent, sign change, square, square root, reciprocal, backspace, clear entry, clear all, equals and repeated equals, with immediate-execution chaining and decimal arithmetic (`System.Decimal`).
- **Predictable percentage semantics** — `200 + 10% = 220`, `200 − 10% = 180`, `200 × 10% = 20`, `200 ÷ 10% = 2000`.
- **Recoverable errors** — division by zero, square root of a negative number, overflow, underflow and invalid input show clear messages; recover with a digit, decimal, C, CE or Backspace without restarting, and memory is preserved.
- **Memory with indicator** — MC, MR, M+, M−, MS; works with negative, decimal and zero values; optional persistence across sessions; visible badge and clear status feedback.
- **History panel** — every calculation stores its original expression, result and timestamp. Scroll, reuse a result, copy a result or a complete calculation, delete entries, clear all with confirmation, export as CSV, and set a limit (25/50/100/250/500 entries; default 100).
- **Settings panel** — System / Light / Dark theme, always on top, thousands separator, display precision (2, 4, 6, 8, 10 or 12 decimals; default 10), save history and memory toggles, history limit, reset preferences with confirmation, and About NUMERA.
- **Full keyboard control** — digits, decimal, `+ - * /`, Enter, `=`, Backspace, Escape, Delete, Ctrl+C, Ctrl+V, main row and numeric keypad. Pressed keys flash the matching button.
- **Refined window** — custom title bar, native snapping, resizable from 344 × 560 to full screen, remembered position and size clamped safely onto the current monitors, PerMonitorV2 high-DPI support.
- **Two tuned themes** — the NUMERA dark and light palettes, live theme cross-fade, and automatic following of the Windows app theme in System mode.
- **Calm, short motion** — 90–170 ms transitions for hover, press, keyboard flash, panels and theme change; respected reduced-motion setting (Windows "Animation effects" off) snaps states immediately.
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

Unit tests exercise the engine and services on the build host; the actual WPF interface could not be run there.

---

## Precision and rounding

- Calculations use .NET `System.Decimal` (96-bit integer mantissa, base-10 scaling), so common decimal calculations such as `0.1 + 0.2 = 0.3` are exact.
- Results are rounded for display to the selected precision (default 10 decimal places) using **half away from zero**; the full stored decimal remains available for subsequent operations. Internal operations are rounded to at most 28 decimal places.
- Square root starts from a double-precision estimate and runs Newton–Raphson iteration `x ← (x + value / x) / 2` at decimal precision until the value stops changing (maximum 64 iterations). The result is approximate beyond its converged decimal digits and, like every result, is rounded only for display; `√2` displays as `1.4142135624` at default precision and `1.414213562373` at precision 12.
- Scientific notation is used for display when `|x| ≥ 1e15` or `0 < |x| < 10^−precision` (for example `2.5E+15`).
- Division by zero, negative square roots, overflow beyond `±7.9228162514264337593543950335` and underflow below `±1E-28` produce recoverable errors.
- Full rules: [`ARCHITECTURE.md` § 6](ARCHITECTURE.md#6-numeric-precision-rounding-and-formatting).

---

## System requirements

- Windows 11 x64 (Windows 10 x64 is expected to work but was not a target).
- x64 processor and free disk space for the executable plus the .NET single-file extraction cache (actual disk use was not measured on Windows).
- No .NET runtime, administrator privileges, network connection or account.
- Optional fonts: **Segoe UI Variable** (included with Windows 11) with fallback to Segoe UI / Arial.

---

## Verification status and known limitations

**Built and verified on Linux (Ubuntu 24.04.5, .NET SDK 8.0.428):**
- 299/299 automated tests pass, 0 warnings/0 errors Release build.
- Single-file executable, portable ZIP, NSIS installer, icons, version resources, manifest (`asInvoker`) and SHA-256 checksums inspected.
- Installer archive contains the same `NUMERA.exe` hash as the standalone download and a generated `Uninstall.exe`.

**Not verified on this build host (no Windows runtime available):**
- `NUMERA.exe` was never launched on Windows; the WPF interface was not rendered or clicked through in this environment.
- Real application screenshots are therefore not available. Images under `docs/assets/design/` are software-rendered **design references**, not runtime screenshots.
- DPI scaling at 100/125/150/175/200%, window snapping, multi-monitor placement, keyboard/focus behavior, clipboard interop, system-theme following, screen-reader announcements, reduced motion and CSV save dialog were implemented and compile, but not runtime-tested.
- The installer was compiled and statically inspected, but installation, shortcuts, uninstall and the data-retention prompt were not executed on Windows.
- Startup time, input latency, idle CPU and memory consumption were not measured; no runtime performance figures are claimed. Design targets remain ~2 s cold start, <50 ms input feedback, 0% idle CPU and reasonable memory.

**Other limitations:**
- Binaries are unsigned (SmartScreen warning expected).
- The installer uses a 32-bit NSIS stub (normal for NSIS) and checks for x64 Windows before installing the 64-bit app.
- Light-theme secondary text on the fixed `#F2F3F5` background measures 4.48:1 contrast, marginally below WCAG AA 4.5:1 for normal text; the palette is fixed by the product specification.
- A dedicated Windows High Contrast theme is not included.
- Keyboard mapping targets a US keyboard layout for punctuation shortcuts; numpad keys work independently.
- History CSV export uses the Windows Save dialog; no automatic backup/restore or cloud sync exists (by design).
- Calculation history and memory are local only. If "Save history" or "Save memory" is off, the stored file is removed at startup and that data is in-memory only for the session.
- No scientific/trigonometric functions, unit conversion, programmer mode or expression parser in 1.0.0.

See [`TEST-REPORT.md`](TEST-REPORT.md) for the full verification record, defect log and Windows test checklist, and
[`QA-AUDIT.md`](QA-AUDIT.md) for the requirement-by-requirement audit.

---

## Privacy

NUMERA stores only its own settings, optional memory value, optional calculation history and a local crash log under
`%LOCALAPPDATA%\NUMERA`. It contains no networking code, telemetry, analytics or advertising, and never transmits
data. Uninstalling with data deletion removes the folder; portable use leaves it in place until deleted manually.

## Support and feedback

- Issue tracker: <https://github.com/chrisingh0934-cmd/NUMERA/issues>
- Source, build guide and architecture: <https://github.com/chrisingh0934-cmd/NUMERA>

## Development duration

Development took **1 h 32 min 41 s** of wall-clock time, measured from **2026-12-29 00:33:26 UTC** to the final release audit at **2026-12-29 02:06:07 UTC**.
