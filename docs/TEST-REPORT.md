# NUMERA 1.0.0 — Test and Verification Report

Report date: **2026-12-29 (UTC)**  
Build host: **Ubuntu 24.04.5 LTS, x86_64** (Linux; no Windows or Wine runtime available)  
SDK: **.NET SDK 8.0.428** · C# 12 · WPF (`net8.0-windows`) cross-compiled with `EnableWindowsTargeting`  
Test framework: **xUnit 2.9.2**, `Microsoft.NET.Test.Sdk` 17.11.1, `xunit.runner.visualstudio` 2.8.2

> **Scope of verification.** Everything below marked "passed" was actually executed on the Linux build host.
> The WPF user interface was compiled into a Windows executable but **could not be launched, rendered, clicked, or
> screen-read visually** here. Installer execution on Windows was not possible. Those items are listed separately
> as **not runtime-verified** and must not be inferred from the passing build or tests.

## 1. Automated test results

Final command:

```bash
dotnet test NUMERA.Tests/NUMERA.Tests.csproj -c Release --nologo -v minimal
```

Result: **299 passed, 0 failed, 0 skipped** (TRX run duration reported by VSTest: **202 ms**; the release-script run
reported 185 ms). The final TRX file was produced at `artifacts/test-results/final.trx` during verification and is
not committed (build artifacts are ignored).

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

The suite contains 299 executed test cases (theory rows count individually). The earlier checkpoint-2 suite ran
274 cases; checkpoint 9 added 25 deterministic robustness, recovery-matrix, long-chain, repeated-equals and
clipboard-stability cases.

### 1.1 Requirement coverage

| Requirement area | Primary automated coverage |
| --- | --- |
| Addition, subtraction, multiplication, division | `CalculatorEngineTests` required examples: `2 + 2 = 4`, `10 − 15 = −5`, `12 × 12 = 144`, `100 ÷ 4 = 25` |
| Decimal precision | `0.1 + 0.2 = 0.3`; display rounding without changing stored value; `0.1` × 100 +/− chains in `RobustnessTests.LongMixedChain_UsesExactDecimalArithmetic` |
| Percentage semantics | `200 + 10% = 220`, `200 − 10% = 180`, `200 × 10% = 20`, `200 ÷ 10% = 2000`; negative, chained and very-large-base cases |
| Repeated equals | `5 + 2 = 7`, `= 9`, `= 11`; division/subtraction repetition; overflow-on-repeat recovery |
| Chained calculations | Immediate execution, repeated operators, unary functions and percentage on second operands |
| Square, square root, reciprocal | `12² = 144`, `√81 = 9`, `1/4 = 0.25`, `√2` precision cases, invalid inputs |
| Memory functions | Store/reload, recall into pending operation, M+/M− with negative/decimal/zero, zero as a stored value, overflow keeps old memory, MC during error, cleared memory recall, memory operations do not add history |
| Error handling and recovery | Division by zero, negative square root, overflow, underflow, reciprocal of zero, chained errors; recovery by digit, decimal, Clear, Clear Entry, Backspace; `Errors_RecoverThroughEveryPath_AndPreserveMemory` matrix; error state preserves memory |
| Input state transitions | Leading zeros, 28-digit limit, decimal point handling, sign toggle, negative zero normalization/placeholder, repeated operators, equals without operand, CE/C semantics, expression tokens |
| Numeric formatting | Trailing-zero trimming, half-away-from-zero display rounding, thousands grouping, typographic vs ASCII minus, scientific notation thresholds and exponents, culture invariance, entry formatting |
| Clipboard validation | 21 valid forms, 35 invalid/out-of-range forms, malformed grouping, internal spaces, scientific overflow/underflow, length limit, copy→paste round trips |
| Settings persistence | Defaults, round trip of every preference, JSON shape, normalization (precision, limits, enums, non-finite window values), corrupt/partial/invalid JSON quarantine, inaccessible directory failure, reset, no leftover temp files |
| History persistence | Add/load newest-first, timestamp UTC conversion, configured limits, large limit, invalid records skipped, malformed root quarantine, encoding, delete, clear, persistence disabled, concurrent/edge write failures, CSV build/export/BOM/escaping/rounding |
| Recovery from malformed local storage | Settings, history and memory corruption quarantine tests; partial and unreadable file handling |
| Window placement protection | 17 tests covering off-screen/multi-monitor restore, overlap thresholds, clamping, invalid sizes/positions, minimized placeholder, maximized state only when usable |
| Randomized robustness | Six seeded 500-step key sequences (3,000 steps) with invariant checks on every snapshot; all recovered to a valid calculator afterward |

### 1.2 Deterministic robustness tests added in Checkpoint 9

- `RandomKeySequences_NeverThrowAndAlwaysKeepConsistentSnapshots` (6 seeds × 500 steps): mixes digits, invalid digits, decimals, operators, unary operations, percent, equals, sign toggle, backspace, CE, C, memory operations and pasted extreme values across all supported precision settings. After every step it checks display/error/clipboard/memory invariants; pasted clipboard text must parse and be idempotent under formatting; after every sequence the engine must recover, clear, and compute `2 + 2 = 4`.
- `Errors_RecoverThroughEveryPath_AndPreserveMemory`: five fault types × four recovery paths, verifying error kind, message, recovery detail, preserved memory value and subsequent usability.
- `LongMixedChain_UsesExactDecimalArithmetic`: 100 additions of `0.1`, 50 subtractions of `0.1`, multiply by 3, divide by 0.3 → exact `50`.
- `RepeatedEquals_RepeatsDivisionAndSubtractionOperand`: `100 ÷ 10 =` repeated to `0.01`, and `2 − 5 =` repeated to `−13` with history count.
- `ClipboardFormatting_IsAcceptedByParserAndStable`: 12 boundary values (including decimal max/min, tiny values and values around the scientific-notation threshold) round-trip through clipboard formatting and parsing.

## 2. Build results

| Check | Result |
| --- | --- |
| `dotnet build NUMERA.sln -c Release` | **Succeeded — 0 warnings, 0 errors** (3.04 s reported at final debugging-symbols build) |
| Publish `NUMERA.Desktop` for `win-x64`, self-contained, single file | **Succeeded** |
| Files in publish output | **1** (`NUMERA.exe`) — enforced by the release script |
| Publish warnings/errors | None |
| Test build warnings after cleanup | None |

## 3. Packaging and artifact inspection (statically verified)

All inspections below ran on the final artifacts produced by `NUMERA.Packaging/publish-release.sh`.

### 3.1 Final artifacts and SHA-256

| Artifact | Bytes | Size | SHA-256 |
| --- | ---: | ---: | --- |
| `NUMERA.exe` | 66,149,164 | 63.08 MiB | `f565f46ec471e21f1fbd942b48b377eb98c4425a631fe2cf92d292aeee54b190` |
| `NUMERA-Portable-v1.0.0-win-x64.zip` | 60,551,854 | 57.75 MiB | `337c584c039cc5bc1fe4526c1a87a480676bd1e20aa2d5f11dadf74c06086435` |
| `NUMERA-Setup-v1.0.0-win-x64.exe` | 60,016,385 | 57.24 MiB | `c3fc8185b234d03983dd4652db4cd051b88045d3a3393fdae57f36f54623dd76` |

`sha256sum -c dist/SHA256SUMS.txt` → **all three OK**.

### 3.2 `NUMERA.exe` inspection

- PE header: **PE32+ (x86-64)**, machine `0x8664`, GUI subsystem (2), 10 sections.
- Resources: 9 `RT_ICON` images (multi-size icon), 1 `RT_GROUP_ICON`, 1 `RT_VERSION`, 1 `RT_MANIFEST`, plus bundled app data.
- Version metadata: `ProductName NUMERA`, `CompanyName NUMERA`, `FileDescription NUMERA — Premium Desktop Calculator`, `FileVersion 1.0.0.0`, `ProductVersion 1.0.0`, `LegalCopyright Copyright © 2026 NUMERA`, `Comments NUMERA — Premium Desktop Calculator`.
- Authenticode: **not signed** (security directory size 0). No certificate is claimed.
- Single-file bundle: one file in publish output; embedded bundle manifest strings list `NUMERA.dll`, `NUMERA.Core.dll`, `PresentationCore.dll`, `PresentationFramework.dll`, `WindowsBase.dll` and the WPF native dependencies `PresentationNative_cor3.dll`, `wpfgfx_cor3.dll`, `vcruntime140_cor3.dll`, `D3DCompiler_47_cor3.dll`.
- Manifest: `asInvoker`, PerMonitorV2 DPI awareness (not runtime-tested).

### 3.3 Portable ZIP inspection

`unzip -l` shows exactly:

```
NUMERA-Portable-v1.0.0-win-x64/
NUMERA-Portable-v1.0.0-win-x64/NUMERA.exe
NUMERA-Portable-v1.0.0-win-x64/README.txt
NUMERA-Portable-v1.0.0-win-x64/THIRD-PARTY-NOTICES.txt
```

The extracted `NUMERA.exe` SHA-256 equals the standalone executable hash above.

### 3.4 Installer inspection

- Built with **NSIS 3.09** (Unicode, MUI2, solid LZMA) from `NUMERA.Packaging/installer/NUMERA.nsi`.
- PE header: PE32 GUI, Intel 80386 (standard 32-bit NSIS stub; checks for 64-bit Windows at startup), 7 sections, GUI subsystem.
- Manifest: `requestedExecutionLevel level="asInvoker"`, no elevation request; Common Controls 6 dependency.
- Version metadata: `ProductName NUMERA`, `ProductVersion 1.0.0`, `FileDescription NUMERA 1.0.0 Setup`, `FileVersion 1.0.0.0`, company/copyright set.
- Authenticode: **not signed** (security directory size 0).
- 7-Zip lists the archive as **NSIS-3 Unicode** and shows `NUMERA.exe` and the generated `Uninstall.exe` (192,587 bytes, NSIS PE32) plus the branded MUI bitmaps and standard NSIS plug-ins.
- The `NUMERA.exe` extracted from the installer has SHA-256 `f565f46ec471e21f1fbd942b48b377eb98c4425a631fe2cf92d292aeee54b190`, identical to `dist/NUMERA.exe`.
- Script intent: per-user install under `%LOCALAPPDATA%\Programs\NUMERA`, Start Menu shortcuts, optional Desktop shortcut (off by default), HKCU uninstall entry, uninstaller with optional user-data removal. **None of those runtime actions were executed on Windows in this environment.**

## 4. Contrast spot-check (calculated)

WCAG 2.x relative-luminance contrast ratios computed from the theme token values:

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
background, 4.48:1) comes directly from the mandated palette and is documented as a minor limitation. These ratios
were calculated, not measured from rendered pixels.

## 5. Defects found and corrected during development

| # | Defect | How found | Resolution |
| --- | --- | --- | --- |
| 1 | Scientific-notation exponent off by one below 1 (`0.004` → `4E-2`; `1E-27` → `0.1E-26`) | Automated tests | Fixed formatter exponent logic; regression tests retained in `NumberFormatterTests` and `CalculatorEngineTests` |
| 2 | Clipboard parser accepted internal whitespace such as `1 234` | Automated tests | Parser tightened; invalid-input theory rows retained |
| 3 | Theme manager force-refresh path would swap the dictionary and start a fade on every window activation | Desktop code review | `ThemeManager.Apply` now exits when preference and effective theme are unchanged |
| 4 | Toggle switch reserved 10 px for an empty content presenter, so switches sat 10 px left of ComboBoxes/right edge | XAML review + design reference | Template trigger collapses the content host when `Content` is null; switches now align to the inner right edge |
| 5 | Keypad clear-all was labelled "AC" while the specification lists "C" | Requirement audit | Relabelled "C" (Clear all), tooltip "Clear all (Esc)" |
| 6 | Very long results could clip at the minimum window width | Layout review | Wrapped the display in a `Viewbox` with `StretchDirection=DownOnly`; base font sizes still give short results their full hierarchy |
| 7 | Mouse wheel over a focused/closed ComboBox could change its value while scrolling Settings | WPF behavior review | `PreviewMouseWheel` handler forwards wheel events from closed ComboBoxes to the settings scroller |
| 8 | History action buttons and memory badge lacked specific accessible names; toast text lacked a live setting | Accessibility audit | Bound item-specific accessible names, memory accessible name, and polite live settings |
| 9 | `AutomationProperties.AccessibilityView` is not available in WPF XAML | Desktop compile | Attribute removed; Release build succeeds with 0 warnings/errors |

The design-reference images are software-rendered mockups from the palette, spacing and typography (using Selawik
as a Segoe UI stand-in); they exposed layout issues 4–6 but are **not** screenshots of the running WPF application.

## 6. Not executed / not verified on this host

The following require an actual Windows 11 environment and were **not** run:

- Launching `NUMERA.exe` or the WPF UI, including first-run and repeat-run startup.
- Visual inspection of the real rendered interface in light and dark themes, DPI scaling at 100/125/150/175/200%, resizing, maximize/restore, and minimum window size.
- Window dragging, double-click maximize, native snapping, title-bar hit testing, multi-monitor placement restore.
- Keyboard routing inside WPF (`PreviewKeyDown`), focus navigation, focus rings, accessibility live-region announcements, screen-reader behavior, reduced-motion behavior.
- Windows clipboard copy/paste interoperability, including clipboard-busy retry paths.
- System theme detection/live updates through `SystemEvents` and the registry.
- Settings/history/memory persistence through the real app lifecycle and CSV save dialog.
- Installer wizard, per-user install, Start Menu/Desktop shortcuts, HKCU uninstall entry, uninstaller, data-retention prompt, and silent uninstall.
- Cold startup time, input latency, idle CPU, memory use, and resize smoothness. **No runtime performance numbers are claimed.** Design targets remain: ~2 s cold start, <50 ms input feedback, no idle CPU, reasonable memory; these are unmeasured.

A manual Windows verification checklist is provided in [`docs/BUILD.md`](BUILD.md#manual-windows-verification-checklist).

## 7. Reproduce these checks

```bash
export PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet"
dotnet build NUMERA.sln -c Release --nologo -v minimal
dotnet test NUMERA.Tests/NUMERA.Tests.csproj -c Release --nologo -v minimal
MAKENSIS=/path/to/makensis NUMERA.Packaging/publish-release.sh
cd dist && sha256sum -c SHA256SUMS.txt && cd ..
file dist/NUMERA.exe dist/NUMERA-Setup-v1.0.0-win-x64.exe
unzip -l dist/NUMERA-Portable-v1.0.0-win-x64.zip
```
