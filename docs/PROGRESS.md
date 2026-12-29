# NUMERA Development Progress

This log is updated after every checkpoint. Start time: **2026-12-29 00:33:26 UTC**. Host: Linux (Ubuntu 24.04.5,
x86_64), .NET SDK 8.0.428. No Windows or Wine runtime was available; checkpoints that require running the WPF
application on Windows are marked accordingly.

| # | Checkpoint | Status | Completed (UTC) |
| --- | --- | --- | --- |
| 1 | Architecture and repository initialization | Complete | 2026-12-29 00:45 |
| 2 | Calculation engine | Complete | 2026-12-29 01:05 |
| 3 | Premium visual design system | Complete (themes, controls, icon, design references) | 2026-12-29 01:28 |
| 4 | Functional desktop interface | Complete (compiled and code-reviewed; UI not executable on Linux) | 2026-12-29 01:36 |
| 5 | Memory and keyboard controls | Complete (logic tested; WPF keyboard not runtime-tested) | 2026-12-29 01:36 |
| 6 | Persistent calculation history | Complete (service tested; panel compiled) | 2026-12-29 01:36 |
| 7 | Settings and theme management | Complete (service tested; panel compiled) | 2026-12-29 01:36 |
| 8 | Accessibility and error handling | Complete to static-review level; screen-reader runtime test blocked | 2026-12-29 01:44 |
| 9 | Comprehensive automated testing | Complete — 299/299 passing | 2026-12-29 01:44 |
| 10 | Production compilation and packaging | Complete — artifacts built and statically verified | 2026-12-29 01:44 |
| 11 | Windows executable verification (1.0.0) | **Failed on the user's Windows 11 PC** — startup crash; reproduced and fixed in the 1.0.1 follow-up | — |
| 12 | Final release audit and artifact delivery (1.0.0) | Complete, with above limitation stated | 2026-12-29 02:06 UTC |
| 13 | Reproduce startup crash on Windows CI | Complete — `NUMERA.UiSmoke` reproduced the exact dialog/exception; root cause identified | 2026-12-29 02:19 |
| 14 | Fix window icon resource and re-run Windows UI smoke | Complete — run `52432790970` PASS (17 checks, 9 renders) | 2026-12-29 02:25 |
| 15 | Build 1.0.1 artifacts and verify them on Windows | Complete — release verification run `52433770693` PASS (launch, install, uninstall) | 2026-12-29 02:33 |
| 16 | Publish 1.0.1 release, source, screenshots and docs | Complete | 2026-12-29 02:5x UTC |

## Checkpoint 1 — Architecture and repository initialization

- Created the solution layout: `NUMERA.Core`, `NUMERA.Desktop`, `NUMERA.Tests`, `NUMERA.Packaging`, `docs`, `dist`, `scripts`.
- Added shared build properties (`Directory.Build.props`), repository ignore rules, Windows application manifest (`asInvoker`, PerMonitorV2 DPI, Windows 10/11 compatibility).
- Defined MVVM boundaries, persistence model, calculation semantics, formatting rules and packaging approach in `docs/ARCHITECTURE.md`.
- Decision: keep all non-UI logic in a cross-platform `net8.0` core library so it can be compiled and tested on the Linux build host. WPF is compiled as `net8.0-windows` on Linux with `EnableWindowsTargeting`, but cannot be launched here.
- Decision: use `System.Decimal` throughout the calculation engine with explicit overflow/underflow error states instead of silently switching to binary floating point.
- Commit: `chore: initialize NUMERA solution architecture`.

## Checkpoint 2 — Calculation engine

- Implemented `CalculatorEngine`: immediate execution, chained operations, repeated operators, repeated equals, missing-operand equals, sign toggle, backspace, CE/C, unary functions, percent semantics, memory register and recoverable errors.
- Implemented expression tracking and `CalculationCompleted` events for history (`2 + 3 × 4 =`, `200 + 10% =`, `√(81) =`, repeated-equals expressions).
- Implemented `NumberFormatter`: half-away-from-zero display rounding, thousands grouping, scientific notation for very large/small values, entry formatting, clipboard and editable text.
- Implemented `DecimalMath.Sqrt` using decimal Newton–Raphson iteration (up to 64 steps until convergence).
- Implemented `ClipboardNumberParser` with strict validation of plain, grouped and scientific numbers.
- Implemented settings, history, memory and window-placement models/services with atomic writes, quarantine of corrupt files and graceful failure results.
- Added the initial xUnit suite. First run: 15 failures from test expectations and two real defects. Real defects fixed: scientific exponent off-by-one for values below 1 (`0.004` became `4E-2`; `1E-27` became `0.1E-26`) and a parser that was too permissive with internal spaces. Second run: **274 passed, 0 failed**.
- Regression tests retained for both defects (`NumberFormatterTests.Format_SmallValues_UseScientificNotationBelowPrecisionThreshold`, `CalculatorEngineTests.VerySmallRepresentableResult_IsShownInScientificNotation`, `ClipboardNumberParserTests.TryParse_InvalidOrOutOfRangeText_ReturnsFalse` with internal-space cases).
- Commit: `feat(core): implement calculator engine, formatting and local services`.

## Checkpoint 3 — Premium visual design system

- Implemented `Themes/Dark.xaml` and `Themes/Light.xaml` with the exact required palettes (`#101318/#20252D/#263B3B/#64E2BA/#F6FAFC/#89949F` and `#F2F3F5/#FFFFFF/#DBE9E5/#107D64/#19212B/#667085`) plus derived tokens for surfaces, borders, overlays, accent-soft text and danger.
- Implemented `Themes/Icons.xaml` (24-unit vector geometry for window controls, backspace, history, settings, copy, clipboard, trash, export, close, check, import/use, reset and chevrons) and `Themes/Controls.xaml` (buttons, keypad keys, equals key, memory keys, pill actions, icon buttons, title-bar buttons, ToggleSwitch, segmented radios, ComboBox/ComboBoxItem, ScrollBar, ToolTip, repeating buttons).
- Implemented reusable `CalculatorButton` (rounded corners, hover/press overlays, press scale, keyboard flash, focus ring) and `ToggleSwitch` (animated pill with thumb position cue and accessible toggle semantics).
- Generated the original sigma-and-decimal-point icon with `scripts/generate_icon.py`: 9-resolution `NUMERA.Desktop/Assets/NUMERA.ico` (16, 20, 24, 32, 40, 48, 64, 128, 256), PNG for docs and icon preview sheet.
- Rendered **design-reference images** (Pillow + Selawik standing in for Segoe UI Variable) for calculator dark/light, history dark/light and settings light/dark; stored under `docs/assets/design/`. These are explicitly labelled as design references, **not runtime WPF screenshots**.
- Design-reference review corrected toggle alignment (empty label column removed) and confirmed the right-edge alignment of switches with ComboBoxes.

## Checkpoint 4 — Functional desktop interface

- Implemented `App.xaml.cs` composition root with settings, history, memory, clipboard, dialog, theme and motion services.
- Implemented `MainWindow` with `WindowChrome`: custom 44 DIP title bar, brand mark, History/Settings toggle buttons, minimize/maximize-restore/close commands, native drag/double-click maximize/snapping delegate, and 12 DIP rounded corners.
- Implemented `CalculatorView`: expression line, large right-aligned result, `Viewbox StretchDirection=DownOnly` protection for long results, error style, six-row keypad (`% CE C ⌫`, `1/x x² √ ÷`, `7 8 9 ×`, `4 5 6 −`, `1 2 3 +`, `± 0 . =`) with uniform star sizing and rounded keys.
- Implemented `MainViewModel` binding all calculator operations to engine calls and refreshing bound snapshot properties (`DisplayText`, expression, error state, memory badge, active operator/pending highlight, panel state, toast).
- Changed the clear-all label from `AC` to `C` to match the specification; added tooltips for every function key.
- Wired `ClipboardService` (retry on clipboard-busy, validation via `ClipboardNumberParser`, status messages) and `FileDialogService` (CSV save dialog).
- Wired window placement persistence in `MainWindow` (`WindowPlacementHelper` restore with virtual-screen clamping, save on close; default 404 × 620, minimum 344 × 560).
- Resolved desktop compile issues (`using System.IO` in `ThemeManager`, monitor-bounds namespace import, duplicate `Key.Return` switch arm, unsupported `AutomationProperties.AccessibilityView` attribute); solution built cleanly.

## Checkpoint 5 — Memory and keyboard controls

- Added the memory strip (`MC`, `MR`, `M+`, `M−`, `MS`) with `M` badge indicator, accessible name that includes the current memory value, tooltips, and status feedback.
- Verified memory commands route through the engine (zero/negative/decimal values, pending-operator recall, overflow preserving old value, MC during error) and `MemoryService` persistence when enabled.
- Implemented `MainWindow.PreviewKeyDown` as the single keyboard route: digits, decimal, `+ - * /`, Enter, `=`, Backspace, Escape, Delete, Ctrl+C, Ctrl+V, numpad keys; recognized events are marked handled to prevent duplicate click/text input; auto-repeat limited to digits and Backspace; calculator keys paused while panels/dialogs are open; Enter on focused title-bar button activates that button.
- Added keyboard flash feedback by tagging each keypad/memory button and invoking `CalculatorButton.Flash()` from the view on keyboard input.
- Added a polite toast live region for copy/paste/memory messages with 2.8 s auto-dismiss.

## Checkpoint 6 — Persistent calculation history

- Implemented `HistoryPanelView` and `HistoryPanelViewModel`: virtualized newest-first list; cards show expression, result and local timestamp; actions Use, Copy result, Copy calculation, Delete; Clear all with confirmation; Export CSV; empty state; close button and Escape/close-panel behavior.
- Wired `HistoryService`: persistence in `history.json` when saving is enabled, 25/50/100/250/500 entry limit (default 100), oldest trimmed first, individual delete, clear, malformed record skipping and corrupt-file quarantine.
- Wired `HistoryCsvExporter`: UTF-8 BOM, header `Timestamp (UTC),Expression,Result`, ISO-8601 UTC timestamps, ungrouped results at current precision, RFC-4180 quoting, atomic export through the save dialog.
- History list is not a tab stop; history and settings panels move focus to their Close button on open; panel transitions are 170 ms in / 130 ms out (zero when reduced motion is requested).

## Checkpoint 7 — Settings and theme management

- Implemented `SettingsPanelView` and `SettingsViewModel`: System/Light/Dark segmented theme selector, Always on top, Thousands separator, Display precision (2/4/6/8/10/12), History storage limit (25/50/100/250/500), Save calculation history, Save memory between sessions, Reset preferences (confirmation), About NUMERA.
- Implemented `ThemeManager`: swaps the active theme dictionary, follows `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme` in System mode with `SystemEvents` notifications, applies a 170 ms non-blocking cross-fade, and skips work when the effective theme is unchanged.
- Always-on-top binds `Window.Topmost` to the settings value for immediate effect; precision and grouping refresh the displayed result immediately; history limit trims and re-saves; save toggles remove or write their files; reset restores documented defaults.
- Prevented accidental setting changes from mouse wheel scrolling over closed ComboBoxes by forwarding wheel events to the settings scroller.
- Toggle switches animate thumb travel over 140 ms, honor reduced motion, and show state by position as well as fill. Settings are validated, normalized and persisted via `SettingsService` with corrupt-file quarantine.

## Checkpoint 8 — Accessibility and error handling

- Added `AutomationProperties.Name` to every interactive control; item-specific names for history actions; summary accessible names for history results; memory badge name includes the value; display live region contains result/expression/error detail; toast is a polite live region.
- Added tooltips and help text for less obvious keys and all icon-only buttons; error state uses text plus detail, not color alone; focus rings are 2 px (white on filled equals/primary/danger surfaces).
- Logical tab order; history list skipped; panels focus Close button; confirmation overlay traps Tab/Shift+Tab, cycles focus, handles Escape/Enter/Space, blocks calculator keys, and restores prior focus on close.
- Implemented `MotionPreferences` reading `SystemParameters.ClientAreaAnimation`; all custom animation durations become zero when reduced motion is active.
- Implemented centralized exception handling in `App.xaml.cs` for UI thread (one-time recovery dialog + log), background threads and unobserved tasks; local rotating crash log at `%LOCALAPPDATA%\NUMERA\logs\crash.log`.
- Accessibility fixes from review: item-specific history accessible names, memory badge name, toast/display live regions, focus styles, hit-area sizing (keypad ≥ 72 × 44.4 DIPs at minimum window size), and contrast calculation for 18 token pairs in both themes (17 pass 4.5:1; light secondary on `#F2F3F5` is 4.48:1, documented limitation of the fixed palette).
- Desktop-only runtime behaviors (screen reader, DPI, snapping) remain unverified on this Linux host.

## Checkpoint 9 — Comprehensive automated testing

- Expanded the suite with `NUMERA.Tests/RobustnessTests.cs`: six seeded 500-step random key walks with snapshot invariants, a 5-error × 4-recovery-path matrix verifying memory preservation, a 100-step exact decimal chain, repeated-equals division/subtraction checks and 12 clipboard formatting/parse round trips.
- Final executed suite: **299 passed, 0 failed, 0 skipped** (`dotnet test NUMERA.Tests/NUMERA.Tests.csproj -c Release`; VSTest duration 202 ms in the TRX verification run). Breakdown: CalculatorEngine 80, CalculatorMemory 14, ClipboardNumberParser 58, HistoryService 22, MemoryService 16, NumberFormatter 44, Robustness 25, SettingsService 23, WindowPlacementHelper 17.
- Confirmed regression tests for the two engine defects found in Checkpoint 2 remain in the suite; test project compiles with no warnings.
- Tests cover all required calculation examples and semantics, persistence/recovery, CSV export, clipboard validation and window placement; WPF UI behavior is intentionally not claimed as tested.

## Checkpoint 10 — Production compilation and packaging

- Final Release solution build: **0 warnings, 0 errors**. Publish: self-contained single-file `win-x64` (`PublishSingleFile`, `IncludeNativeLibrariesForSelfExtract`, `EnableCompressionInSingleFile`, no debug symbols); publish folder contains exactly one file.
- Implemented `NUMERA.Packaging/publish-release.sh` (tests → publish → portable ZIP → NSIS installer when available → checksums/manifest), `publish-release.ps1` (Windows equivalent, not executed here), `generate_release_metadata.py`, NSIS script `installer/NUMERA.nsi`, installer build wrapper, branded BMP artwork, portable `README.txt` and `THIRD-PARTY-NOTICES.txt`.
- Ran the release pipeline with NSIS 3.09 (`MAKENSIS=/tmp/nsis-root/usr/bin/makensis NSISDIR=/tmp/nsis-root/usr/share/nsis NUMERA.Packaging/publish-release.sh`); tests passed, publish succeeded, ZIP and installer built, metadata written.
- Final artifacts:
  - `dist/NUMERA.exe` — 66,149,164 bytes (63.08 MiB), SHA-256 `f565f46ec471e21f1fbd942b48b377eb98c4425a631fe2cf92d292aeee54b190`
  - `dist/NUMERA-Portable-v1.0.0-win-x64.zip` — 60,551,854 bytes (57.75 MiB), SHA-256 `337c584c039cc5bc1fe4526c1a87a480676bd1e20aa2d5f11dadf74c06086435`
  - `dist/NUMERA-Setup-v1.0.0-win-x64.exe` — 60,016,385 bytes (57.24 MiB), SHA-256 `c3fc8185b234d03983dd4652db4cd051b88045d3a3393fdae57f36f54623dd76`
  - `dist/SHA256SUMS.txt`, `dist/BUILD-MANIFEST.json` (build timestamp 2026-12-29T01:44:30Z; flags: `windowsRuntimeLaunchTested=false`, `installerInstallUninstallTestedOnWindows=false`, `authenticodeSigned=false`).
- `sha256sum -c dist/SHA256SUMS.txt` → all OK.

## Checkpoint 11 — Windows executable verification

> **Update (1.0.1):** this initial limitation was resolved in the follow-up below. The Windows CI runner reproduced the
> 1.0.0 startup crash, the fix made the WPF UI run and render on Windows, and the packaged executable and installer
> were launch/install/uninstall verified there.

**Status initially: not completed — blocked by the Linux build host.** No Windows 11 machine, VM or Wine runtime was available, so
the WPF executable could not be launched, the interface could not be rendered or screenshotted, and the installer
could not be executed. Per the specification, cross-compiled output is not treated as Windows runtime verification.

Static verification performed instead (all on the final artifacts):

- `NUMERA.exe`: PE32+ x86-64, GUI subsystem, 9 `RT_ICON` + group icon, version resource (`FileDescription NUMERA — Premium Desktop Calculator`, `FileVersion 1.0.0.0`, ProductName/Company/Copyright), manifest resource, single-file bundle manifest includes `NUMERA.dll`, `NUMERA.Core.dll`, `PresentationCore.dll`, `PresentationFramework.dll`, `WindowsBase.dll`, `PresentationNative_cor3.dll`, `wpfgfx_cor3.dll`, `vcruntime140_cor3.dll`, `D3DCompiler_47_cor3.dll`; security directory size 0 (unsigned).
- Portable ZIP: top-level `NUMERA-Portable-v1.0.0-win-x64/` containing `NUMERA.exe`, `README.txt`, `THIRD-PARTY-NOTICES.txt`; extracted exe hash equals standalone exe.
- Installer: NSIS 3.09 archive (PE32 stub, `asInvoker`, version metadata, unsigned); 7-Zip lists `NUMERA.exe` and generated `Uninstall.exe`; extracted `NUMERA.exe` hash equals standalone exe; MUI bitmaps present.
- Actual screenshots: none available (runtime rendering impossible here). Labelled design references are in `docs/assets/design/`.
- Manual Windows verification checklist added to `docs/BUILD.md`; unverified items listed in `docs/TEST-REPORT.md` § 6.

## Checkpoint 12 — Final release audit and artifact delivery

- Compared every requirement in the assignment against the implementation and recorded status in `docs/QA-AUDIT.md`.
- Completed documentation: `README.md`, `docs/ARCHITECTURE.md` (updated for final implementation details: `Viewbox` display scaling, theme/panel timings, `Themes/Icons.xaml`, keyboard guards, NSIS installer, accessibility and contrast), `docs/PROGRESS.md`, `docs/CHANGELOG.md`, `docs/BUILD.md`, `docs/TEST-REPORT.md`, `docs/RELEASE-NOTES.md`, `docs/QA-AUDIT.md`.
- Replaced outdated documentation claims (Newton iteration count, toggle row-click behavior, compression baseline, installer technology, animation timings) after source verification; no unavailable verification is claimed.
- Committed milestones locally (desktop/design, tests, packaging, documentation).
- Published complete source to the authorized GitHub repository `chrisingh0934-cmd/NUMERA` and created release `v1.0.0` with `NUMERA.exe`, `NUMERA-Portable-v1.0.0-win-x64.zip`, `NUMERA-Setup-v1.0.0-win-x64.exe`, `SHA256SUMS.txt` and `BUILD-MANIFEST.json`.
- Final status: all checkpoints complete except Checkpoint 11 (Windows runtime verification), which is explicitly blocked on this host and documented. Release is delivered as compiled, statically verified and unit-tested (299/299), pending Windows runtime smoke testing.

## Checkpoint 13 — Reproduce the reported startup crash on Windows CI

- User reported the Windows 11 startup dialog: `NUMERA could not start. Provide value on 'System.Windows.Baml2006.TypeConverterMarkupExtension' threw an exception.` with crash log at `C:\Users\User\AppData\Local\NUMERA\logs\crash.log`. That dialog comes from the `App.OnStartup` catch around `ComposeAndShowMainWindow()`, so application resources had loaded and the failure was inside `MainWindow` construction.
- Added `NUMERA.UiSmoke` (`net8.0-windows`, console exe, `UseWPF`, references `NUMERA.Desktop`): loads `App.xaml` resources via `App.InitializeComponent()`, builds the same services/`MainViewModel` as the production composition root, constructs and shows `MainWindow`, drives calculations/memory/errors, switches themes, opens panels/dialogs, closes the window and renders `RenderTargetBitmap` PNGs; failed checks or unhandled exceptions return exit code 1.
- Updated `.github/workflows/windows-ci.yml` to build/run the harness after the build and 299 tests and publish its log/screenshots to the `ci-logs` branch even on failure; the job fails if the harness fails.
- Windows CI run `52432023046` (commit `7f14bc5c`) reproduced the exact user-visible exception text on `windows-latest`: `XamlParseException` → `TypeConverterMarkupExtension` → `IOException: Cannot locate resource 'views/assets/numera.ico'` at `MainWindow.InitializeComponent()` (`MainWindow.xaml:line 1`).
- Root cause: `Icon="Assets/NUMERA.ico"` is a relative pack URI resolved against `Views/`, producing `views/assets/numera.ico`; the embedded resource is `Assets/NUMERA.ico`.

## Checkpoint 14 — Fix and verify the WPF UI on Windows

- Changed `NUMERA.Desktop/Views/MainWindow.xaml` to `Icon="pack://application:,,,/NUMERA;component/Assets/NUMERA.ico"` (commit `403e9ee3`).
- Windows CI run `52432328600`: `MainWindow` loaded, showed at 404 × 620, all panels opened and nine screenshots rendered. The only failure was a harness assertion bug: the display uses the typographic minus U+2212 (`−5`), while the harness compared against ASCII `-5`.
- Updated the harness to expect U+2212, to force Dark before dark screenshots (default preference is System; the runner's Windows theme is Light), to scroll the Settings `ScrollViewer` inside `SettingsView` (the earlier lookup found the hidden History scroller), to open a Settings ComboBox drop-down, and to assert System theme resolution.
- Windows CI run `52432790970` (commit `31d614d1`): **success** — build, 299 tests and `NUMERA.UiSmoke` all pass (RESULT: PASS; 17 checks, 9 renders: calculator dark/light, history dark/light, settings light top/lower, settings dark, confirmation, error). Screenshots reviewed and saved under `docs/screenshots/`.
- Later Windows CI runs on commits `18a99b6e`, `76407271` and `b8a83f0b` also passed build/tests/UI smoke.

## Checkpoint 15 — NUMERA 1.0.1 artifacts and release verification

- Bumped version to 1.0.1: `Directory.Build.props`, `NUMERA.Desktop.csproj` (`FileVersion`/`AssemblyVersion` 1.0.1.0, `InformationalVersion` 1.0.1), `app.manifest`, `MainViewModel.VersionText`, release scripts, metadata generator, `NUMERA.nsi`, portable README/notices, packaging READMEs.
- Updated the portable `README.txt` verification text and `generate_release_metadata.py` verification flags/notes.
- Rebuilt with `MAKENSIS=/tmp/nsis-root/usr/bin/makensis NSISDIR=/tmp/nsis-root/usr/share/nsis NUMERA.Packaging/publish-release.sh` on Linux: 299/299 tests; publish produced one file; ZIP and NSIS installer built; checksums/manifest written.
  - `dist/NUMERA.exe` — 66,149,217 bytes (63.08 MiB), SHA-256 `3175b9a65368a6795b063b88bf302893efd6f4f88e0e42066842de2fc7693195`
  - `dist/NUMERA-Portable-v1.0.1-win-x64.zip` — 60,551,671 bytes (57.75 MiB), SHA-256 `1e1412437d225a9c296c307d9d14fc8f6219b22460dcbd701ba88c5087e9befa`
  - `dist/NUMERA-Setup-v1.0.1-win-x64.exe` — 60,019,941 bytes (57.24 MiB), SHA-256 `e2384588bd17c0cdb9bfffa97d00a9dd103cbe1906c49b16a0f251aeccd62324`
  - `sha256sum -c dist/SHA256SUMS.txt` → all OK; `unzip -l` shows `NUMERA-Portable-v1.0.1-win-x64/{NUMERA.exe,README.txt,THIRD-PARTY-NOTICES.txt}`; installer version strings `NUMERA 1.0.1 Setup`, `1.0.1.0`, `1.0.1`.
- Added `.github/workflows/verify-release.yml` (`workflow_dispatch`): downloads staged `NUMERA.exe`/setup or release assets, launch-checks the standalone exe (process alive after 10 s, non-zero `MainWindowHandle`, title `NUMERA`, no `crash.log`, best-effort desktop screenshot), silently installs the setup, compares the installed exe SHA-256 with the standalone asset, checks the Start Menu shortcut and HKCU uninstall `DisplayVersion`, launch-checks the installed exe, silently uninstalls and checks exe/shortcut/registry removal; publishes output to `ci-verify`.
- First verification dispatch `52433635245` failed in the download step (`Invoke-WebRequest`/tmpfiles); the download step was rewritten to resolve tmpfiles links and fetch with `curl`, logging to `download-log.txt`.
- Verification run `52433770693` (commit `b8a83f0b`): **success / RESULT: PASS** — standalone `NUMERA.exe` hash/size matched, exited=False, title `NUMERA`, window handle present, crashLog=False, screenshot saved; installer silent install exit 0, installed exe hash identical, shortcut present, `DisplayVersion='1.0.1'`, installed launch OK with no crash log, silent uninstall removed exe/shortcut/registry. Logs and screenshots (`real-window.png`, `installed-window.png`) stored on `ci-verify`; `real-window.png` copied to `docs/screenshots/packaged-exe-window.png`.
- `dist/BUILD-MANIFEST.json` updated after verification: `windowsReleaseExecutableLaunchTested=true`, `installerInstallUninstallTestedOnWindows=true`, `releaseVerification` run `52433770693` PASS, note updated.

## Checkpoint 16 — Documentation, release and delivery of 1.0.1

- Rewrote `README.md`, `docs/RELEASE-NOTES.md`, `docs/TEST-REPORT.md`, `docs/BUILD.md`, `docs/CI-VERIFICATION.md`, `docs/QA-AUDIT.md`; updated `docs/ARCHITECTURE.md`, `docs/CHANGELOG.md`, `docs/PROGRESS.md`; added `docs/screenshots/` with real application captures and the packaged-exe window capture.
- Marked the GitHub release `v1.0.0` as superseded in its description; kept its assets for history.
- Published NUMERA 1.0.1 source to `main` and release `v1.0.1` with `NUMERA.exe`, `NUMERA-Portable-v1.0.1-win-x64.zip`, `NUMERA-Setup-v1.0.1-win-x64.exe`, `SHA256SUMS.txt` and the verified `BUILD-MANIFEST.json`.
- Triggered Windows CI and release verification on the final source state; recorded results in `docs/CI-VERIFICATION.md`.

## Open items after delivery

- Manual checks that CI cannot cover on a physical Windows 11 PC (`docs/BUILD.md` § 8): DPI 100–200%, snapping/multi-monitor, real keyboard/focus/screen-reader walkthrough, clipboard interop, CSV save dialog, interactive installer wizard and data-retention prompt, and startup/input/memory performance measurements.
- Authenticode-sign `NUMERA.exe` and the installer before wide public distribution, or keep publishing SHA-256 hashes and the unsigned-binary notice.
- Optional future work: dedicated High Contrast theme, localized keyboard mappings, additional calculator modes, and slightly darker light-theme secondary text if strict WCAG AA is required.

## Total development duration

- **NUMERA 1.0.0:** **1 h 32 min 41 s** of wall-clock time from 2026-12-29 00:33:26 UTC to the final release audit at 2026-12-29 02:06:07 UTC.
- **NUMERA 1.0.1 follow-up:** about **37 minutes** on 2026-12-29 (roughly 02:10 → 02:47 UTC), covering diagnosis, the Windows UI smoke harness, the fix, the 1.0.1 rebuild, release verification and documentation.
