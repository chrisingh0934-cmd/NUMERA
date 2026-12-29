# NUMERA 1.0.1 — Quality Audit

Audit date: 2026-12-29 (UTC) · Auditor: build agent  
Hosts: Linux build host (Ubuntu 24.04.5, .NET SDK 8.0.428) and GitHub Actions `windows-latest` (Windows NT 10.0.26100.0, 64-bit, .NET 8.0.34).  
Status labels: **Verified** = executed or inspected; **Windows CI verified** = executed on the Windows 11 GitHub Actions runner (not a physical PC); **Manual pending** = requires a physical Windows 11 desktop session.

This audit updates the original 1.0.0 audit after the user reported the 1.0.0 startup crash. NUMERA 1.0.1 fixes
that crash and adds Windows runtime verification; the 1.0.0 release is superseded.

## A. Audit summary

| Requirement area | Status | Evidence / notes |
| --- | --- | --- |
| 1. Project objective — complete offline Windows desktop calculator | **Verified (build) + Windows CI runtime** | Self-contained `NUMERA.exe`, portable ZIP, NSIS installer; 1.0.0 startup crash fixed; packaged exe and installer verified in `verify-release.yml` run `52433770693`; physical-PC UX checks remain manual |
| 2. Platform and technology — Win11 x64, C#/.NET LTS, WPF, MVVM, self-contained, no Electron, no external APIs | **Verified** | .NET 8 LTS, `net8.0-windows`, WPF, MVVM, single-file `win-x64`; built and run on Windows 11 CI; no NuGet dependencies in app/core |
| 3. Product identity and icons | **Verified (assets + running window)** | Original sigma-and-dot icon; 9-resolution ICO embedded; real window created with absolute icon pack URI; title bar shows brand; taskbar/Explorer icon appearance manual pending |
| 4. Premium visual design, exact palettes, typography, animations, reduced motion | **Windows CI verified (light/dark renders); reduced motion manual pending** | Palettes match specification values; real WPF renders captured for dark/light calculator, history, settings, confirmation (`docs/screenshots/`); design references also available; durations 90–170 ms; reduced-motion logic inspected, Windows setting not toggled in CI |
| 5. Responsive window | **Windows CI verified (creation/show/size/close/placement persistence); resize/DPI/snap manual pending** | 404 × 620 shown, 344 × 560 minimum layout, resizable `WindowChrome`, PerMonitorV2 manifest; 17 placement tests pass; DPI 100–200%, snapping and multi-monitor still manual |
| 6. Standard calculator operations | **Automated tests pass (Linux + Windows) + Windows CI UI smoke** | All operations and chaining covered in `CalculatorEngineTests` (80 cases); required examples also driven through real view model on Windows |
| 7. Mathematical behavior and examples | **Automated tests pass + UI smoke subset** | Required examples asserted in tests; division by zero, √negative, overflow, underflow, repeated operators, negative zero, error recovery; `8 ÷ 0` error + digit recovery verified in WPF |
| 8. Memory system | **Automated tests pass + Windows CI UI smoke** | 14 engine memory tests + 16 memory-service tests; `MS` badge and `MR` recall verified in WPF; session restart persistence manual pending |
| 9. Calculation history | **Automated tests pass + Windows CI UI smoke (panel open, dark/light render)** | 22 history-service tests; panel rendered with entries; Use/Copy/Delete/Clear/Export clicks and CSV save dialog manual pending |
| 10. Keyboard controls | **Automated/logic inspected; Manual pending** | Single `PreviewKeyDown` route, key table, numpad, repeat guards, button flash; CI drove the view model rather than real key events |
| 11. Settings | **Automated tests pass + Windows CI UI (panel, scroll, ComboBox popup, theme switching, confirmation)** | 23 settings tests; real WPF renders of settings light (top/lower) and dark; ComboBox opened with 6 items; System theme resolved to runner theme; live registry events manual pending |
| 12. Software architecture | **Verified** | Core/Desktop/Tests/UiSmoke/Packaging separation; MVVM; zero calculation logic in code-behind; centralized error handling; documented in `ARCHITECTURE.md` |
| 13. Accessibility and usability | **Static review + contrast calculated; Manual pending** | Names, tab order, focus rings, live regions, tooltips, focus trap, hit areas; 17/18 token pairs ≥ 4.5:1 (one 4.48:1); screen reader not run |
| 14. Performance targets | **Not measured** | No performance numbers claimed; design targets remain ~2 s cold start, <50 ms input feedback |
| 15. Security and reliability | **Verified (static) + automated storage/logic tests; startup XAML fault fixed and regression-guarded** | `asInvoker`, no network/telemetry/eval, clipboard validation (58 tests), storage validation/corruption tests, local crash log; `NUMERA.UiSmoke` + `windows-ci.yml` guard startup resources; PE security directory size 0 |
| 16. Automated testing | **Verified** | 299 passed on Linux and Windows; Windows UI smoke 17 checks + 9 renders PASS; release-asset verification PASS |
| 17. Production packaging | **Verified (artifacts inspected) + Windows CI launch/install/uninstall** | Single-file exe, ZIP, per-user NSIS installer, icons, version metadata 1.0.1.0/1.0.1, unsigned status, checksums; installer silent install, shortcut, registry, installed launch and silent uninstall verified in run `52433770693`; interactive wizard manual pending |
| 18. Source control and documentation | **Verified** | GitHub repo `chrisingh0934-cmd/NUMERA`; v1.0.0 release marked superseded; v1.0.1 release with assets; docs + CI-VERIFICATION + real screenshots |
| 19. Checkpoints 1–16 | **Complete** | 1–12 for 1.0.0; 13–16 for the 1.0.1 crash diagnosis, fix, Windows verification and delivery (`PROGRESS.md`) |
| 20. Final quality audit | **Completed with remaining manual limits** | This document and `TEST-REPORT.md`; remaining physical-PC checks listed in `BUILD.md` §8 |
| 21. Final delivery | **Delivered** | Links, source, build/install docs, test and CI results, limitations, sizes, SHA-256, duration and assessment |

## B. Detailed requirement checks

### 1–3. Objective, platform, identity, startup

- [x] Native WPF app in C# on .NET 8 LTS (`net8.0-windows`); MVVM; self-contained `win-x64`; single-file publish verified (1 file, 66,149,217 bytes for 1.0.1).
- [x] **1.0.0 startup crash diagnosed and fixed:** `Views/MainWindow.xaml` used `Icon="Assets/NUMERA.ico"`, resolved by WPF to the missing `views/assets/numera.ico`; now `Icon="pack://application:,,,/NUMERA;component/Assets/NUMERA.ico"`. Reproduced (`run 52432023046`) and verified fixed in Windows runs `52432328600`, `52432790970`, `52433770693`.
- [x] No Electron, no web view, no external API, no telemetry, no mandatory runtime install, no third-party app UI dependencies.
- [x] Original icon: 9 sizes (16–256) embedded; ICO used as application icon and window icon resource; installer/shortcut icons set.
- [ ] *Taskbar/Explorer/Start Menu icon appearance on a physical desktop* — manual pending.

### 4. Visual design

- [x] Dark tokens: `#101318`, `#20252D`, `#263B3B`, `#64E2BA`, `#F6FAFC`, `#89949F` — exact in `Themes/Dark.xaml`.
- [x] Light tokens: `#F2F3F5`, `#FFFFFF`, `#DBE9E5`, `#107D64`, `#19212B`, `#667085` — exact in `Themes/Light.xaml`.
- [x] Real WPF renders: calculator dark/light, history dark/light, settings light top/lower and dark, confirmation dialog, error state — produced by `NUMERA.UiSmoke` on Windows CI and stored in `docs/screenshots/`. Visual review of those captures confirms the intended layout, hierarchy, palette, key grid, title bar, panels and dialog.
- [x] Typography fallback chain Segoe UI Variable Display / Text / Segoe UI / Arial.
- [x] Hover/press/keyboard flash/theme fade/panel/toast timings 90–170 ms; reduced motion zeroes durations (code inspected; Windows setting not toggled in CI).
- [x] Earlier design-reference mockups remain labelled as non-runtime references.

### 5. Window

- [x] Default 404 × 620 shown in CI; minimum 344 × 560 layout; resizable star-grid; `Viewbox StretchDirection=DownOnly` for long results.
- [x] `WindowChrome` caption height 44, resize border 6, custom min/max/restore/close commands; native drag/double-click/snapping delegated to Windows.
- [x] `PerMonitorV2` DPI awareness in `app.manifest`; placement saved on close; `WindowPlacementHelper` (17 tests) clamps/centers safely.
- [x] Window close persisted placement during UI smoke; crash log absent for packaged and installed exe.
- [ ] *DPI 100–200%, snapping, multi-monitor, double-click title bar, minimize/maximize visuals on a real desktop* — manual pending.

### 6–7. Calculator and mathematics

- [x] Required operations `+ − × ÷ % ± x² √ 1/x Backspace CE C =` and repeated `=`; immediate execution; exact `0.1 + 0.2 = 0.3`; `System.Decimal`.
- [x] Required examples tested in `CalculatorEngineTests` and verified in the Windows UI smoke harness for `2+2`, `10−15`, `12×12`, `100÷4`, `0.1+0.2`, `200+10%`, `√81`, repeated equals.
- [x] Error handling tested: division by zero, negative sqrt, overflow, underflow, invalid input, repeated operators, negative zero; recovery matrix; random walks; UI `8 ÷ 0` error + digit recovery verified.
- [x] Precision, half-away-from-zero display rounding, Newton–Raphson sqrt, scientific-notation thresholds documented in `ARCHITECTURE.md § 6`.
- [x] No `eval`, dynamic compilation or external calculation services.

### 8. Memory

- [x] `MC`, `MR`, `M+`, `M−`, `MS`; tests cover zero, negative, decimal, pending operator recall, overflow preserving value, MC during error, no history side effects.
- [x] `M` badge visible whenever memory holds a value; accessible name includes value; status messages.
- [x] `MemoryService` persistence tested (16 tests) with corrupt-file recovery; UI `MS` badge + `MR` verified in UI smoke.
- [ ] *Persistence across a real app restart* — manual pending.

### 9. History

- [x] Expression, result, timestamp; newest-first list; Use, copy result, copy full calculation, delete one, clear all with confirmation, export CSV, configurable limit 25/50/100/250/500 (default 100).
- [x] History service tests (22) cover caps, order, UTC conversion, invalid records, corrupt quarantine, persistence-off, CSV BOM/escaping/rounding, export failures.
- [x] History panel opened and rendered in dark and light themes on Windows CI; clear-all confirmation dialog rendered.
- [ ] *Clicking Use/Copy/Delete/Clear/Export, CSV Save dialog and spreadsheet open, restart persistence* — manual pending.

### 10. Keyboard

- [x] Mapping includes digits, decimal, `+ - * /`, Enter, `=`, Backspace, Escape, Delete, Ctrl+C, Ctrl+V, numpad; single event route; repeat guards; button flash; dialog focus trap.
- [ ] *Real WPF key events, focus traversal, Narrator/NVDA announcements, High Contrast* — manual pending.

### 11. Settings

- [x] System/Light/Dark theme, always on top, thousands separator, precision 2/4/6/8/10/12, save history, save memory, history limit, reset preferences confirmation, About.
- [x] Settings persisted under `%LOCALAPPDATA%\NUMERA\settings.json`; defaults verified; 23 settings tests pass.
- [x] Windows CI UI smoke: Dark/Light applied, System resolved to runner theme, settings panel rendered light (top and scrolled bottom) and dark, ComboBox drop-down opened (6 items), reset confirmation opened/cancelled, About shows Version 1.0.1 in the 1.0.1 build.
- [ ] *Live registry theme-change events, toggle clicks by mouse, persistence across real restart* — manual pending.

### 12. Architecture

- [x] `NUMERA.Core` (pure `net8.0`), `NUMERA.Desktop` (WPF), `NUMERA.Tests` (xUnit), `NUMERA.UiSmoke` (Windows harness), `NUMERA.Packaging`, `docs`, workflows.
- [x] Strongly typed models, centralized themes, reusable controls, no arithmetic in code-behind, centralized exception handling.
- [x] No unsafe dynamic evaluation, no network types, no `Process.Start` in app code.

### 13. Accessibility and usability

- [x] `AutomationProperties.Name` on controls; item-specific history action names; memory badge name; tooltips on less obvious keys and icon buttons.
- [x] Live regions for display and toast; text error states; logical tab order; history list not a tab stop; panels focus Close; 2 px focus rings; confirmation dialog traps focus.
- [x] Hit areas: keypad keys ≥ 72 × 44.4 DIPs at minimum size; memory keys 32 px; title-bar 44 × 44; panel buttons 34 × 32 or 28 × 28; switches 40 × 32.
- [x] Contrast 17/18 pairs ≥ 4.5:1; light secondary on `#F2F3F5` = 4.48:1 (fixed palette, documented).
- [ ] *Narrator/NVDA pass, keyboard-only walkthrough, High Contrast mode* — manual pending.

### 14. Performance

- [x] No background polling, services or network; synchronous UI-thread calculator input; short animations; virtualized history list.
- [ ] *Cold startup ≤ ~2 s, input feedback < 50 ms, idle CPU ≈ 0%, memory footprint, resize smoothness* — not measured; no runtime performance numbers are claimed.

### 15. Security and reliability

- [x] `asInvoker` app and installer manifests; per-user install; no admin rights.
- [x] No background services, network code, telemetry or executable code evaluation.
- [x] Clipboard input validated by `ClipboardNumberParser` (58 tests).
- [x] Persisted settings normalized; malformed history records skipped; corrupt files quarantined; inaccessible paths handled.
- [x] UI-thread, background-thread and unobserved-task handlers; local rotating crash log; verified no crash log during successful launches.
- [x] Atomic writes with temp cleanup; binaries unsigned and documented as unsigned.

### 16. Automated testing

- [x] Final suite: **299 passed, 0 failed, 0 skipped** on Linux and on the Windows runner.
- [x] Coverage spans operations, decimal precision, percentages, repeated equals, chaining, memory, error handling, input transitions, formatting, clipboard validation, settings/history/memory persistence, storage recovery, window placement, seeded robustness.
- [x] Regression tests retained for engine/formatter defects; new Windows smoke harness guards XAML/resource startup.
- [x] `NUMERA.UiSmoke` PASS in Windows CI (17 checks, 9 renders) and release verification PASS in `verify-release.yml`.
- [x] No passing tests or runtime checks are claimed that were not executed.

### 17. Production packaging

- [x] `NUMERA.exe` self-contained single-file Windows x64 (66,149,217 bytes); 9 icon sizes, manifest, version metadata `1.0.1.0`/`1.0.1`; unsigned.
- [x] `NUMERA-Portable-v1.0.1-win-x64.zip` contains `NUMERA.exe`, `README.txt`, `THIRD-PARTY-NOTICES.txt`; extracted exe hash matches.
- [x] `NUMERA-Setup-v1.0.1-win-x64.exe` compiled with NSIS 3.09: per-user install path, Start Menu shortcuts, optional Desktop shortcut, HKCU uninstall entry with `DisplayVersion 1.0.1`, `Uninstall.exe`, `asInvoker`, x64 OS check, embedded exe hash matches.
- [x] SHA-256 checksums (`SHA256SUMS.txt`) generated and validated with `sha256sum -c`.
- [x] Windows release verification run `52433770693`: standalone launch, silent install, installed exe hash/shortcut/registry check, installed launch, silent uninstall cleanup — all PASS.
- [x] `BUILD-MANIFEST.json` records `releaseVerification` PASS and updated verification flags.
- [ ] *Interactive wizard pages, Desktop shortcut option, data-retention prompt, upgrade over 1.0.0* — manual pending.

### 18. Source control and documentation

- [x] GitHub repository `chrisingh0934-cmd/NUMERA`; `main` contains source, docs, workflows, screenshots; release `v1.0.1` with `NUMERA.exe`, portable ZIP, setup exe, `SHA256SUMS.txt`, `BUILD-MANIFEST.json`.
- [x] `v1.0.0` release description updated to state it is superseded by 1.0.1.
- [x] Required docs present and updated: `README.md`, `ARCHITECTURE.md`, `PROGRESS.md`, `CHANGELOG.md`, `BUILD.md`, `TEST-REPORT.md`, `RELEASE-NOTES.md`, `QA-AUDIT.md`, plus `CI-VERIFICATION.md` and real captures in `docs/screenshots/`.
- [x] `PROGRESS.md` records checkpoints 1–16 with status and timestamps.
- [x] No credentials committed or exposed.

### 19. Checkpoints

| # | Checkpoint | Outcome |
| --- | --- | --- |
| 1 | Architecture and repository initialization | Complete |
| 2 | Calculation engine | Complete |
| 3 | Premium visual design system | Complete (themes, controls, icon, design references) |
| 4 | Functional desktop interface | Complete (compiled; later runtime-verified on Windows CI) |
| 5 | Memory and keyboard controls | Complete (logic tested; keyboard hardware input manual pending) |
| 6 | Persistent calculation history | Complete (service tested; panel rendered on Windows CI) |
| 7 | Settings and theme management | Complete (service tested; panel/theme verified on Windows CI) |
| 8 | Accessibility and error handling | Complete to static-review level; screen-reader manual pending |
| 9 | Comprehensive automated testing | Complete — 299/299 passing on Linux and Windows |
| 10 | Production compilation and packaging | Complete — artifacts built and inspected |
| 11 | Windows executable verification (1.0.0) | Failed on user's PC; fixed and superseded by checkpoints 13–15 |
| 12 | Final release audit and delivery (1.0.0) | Complete with stated limitation |
| 13 | Reproduce startup crash on Windows CI | Complete — `NUMERA.UiSmoke` reproduced the exact exception |
| 14 | Fix window icon resource and re-verify UI | Complete — Windows UI smoke PASS (run `52432790970`) |
| 15 | Build 1.0.1 artifacts and verify on Windows | Complete — release verification PASS (run `52433770693`) |
| 16 | Publish 1.0.1 release, source, screenshots and docs | Complete |

### 20–21. Final quality audit and delivery

- [x] Every requirement reviewed; all visible buttons exist and bind to commands/behavior; history/settings action buttons mapped.
- [x] Mathematical correctness verified by 299 automated tests and UI smoke subsets.
- [x] Theme consistency verified by token comparison, real WPF renders and design references.
- [x] Startup failure mode reproduced, root cause fixed, regression-guarded by Windows CI.
- [x] Packaged exe and installer verified on Windows 11 CI; remaining physical-PC items documented.
- [x] Defects corrected: engine exponent bug, clipboard parser, theme reapply, toggle alignment, AC→C label, display clipping, ComboBox wheel scroll, accessible names, **1.0.0 window-icon startup crash**, smoke-harness U+2212 expectation/settings scroller lookup, verification-workflow staging download.
- [x] No claim of physical-PC verification is made; exact CI scope and remaining manual items are documented.

## C. Residual risks and sign-off

| Risk | Impact | Mitigation / recommendation |
| --- | --- | --- |
| Physical-PC behavior not exercised (DPI, snapping, keyboard focus, screen reader, clipboard, CSV dialog) | Platform integration issues could remain despite CI rendering and view-model checks | Run the manual checklist in `BUILD.md` §8 on a typical Windows 11 PC |
| Interactive installer pages not exercised | Wizard layout, Desktop shortcut option or data-retention prompt could have issues | Walk the installer manually on a clean Windows 11 profile |
| Unsigned binaries | SmartScreen warning and manual trust step | Verify SHA-256; sign with an Authenticode certificate before wide distribution |
| Performance targets unmeasured | Startup/latency/memory may differ from targets | Measure on a typical Windows 11 machine |
| Contrast 4.48:1 in light secondary-on-window text | Marginal AA miss for normal text | Fixed palette; consider darkening light secondary text in a future brand update |
| Keyboard layout dependency | Punctuation shortcuts differ on non-US layouts | Use numpad or US layout; localization is future work |

**Completion assessment:** NUMERA 1.0.1 is delivered as a **Windows-runtime-verified** release for the scope covered
by GitHub Actions Windows 11: the Release build, 299 automated tests, real WPF window creation/rendering and
interactions through the view model (`NUMERA.UiSmoke`), and launch plus silent install/launch/uninstall of the packaged
release assets all pass on Windows 11. The startup crash that broke 1.0.0 is reproduced, fixed and regression-guarded.
Remaining manual checks are limited to physical-desktop behaviors (DPI, snapping, keyboard/focus/screen reader,
clipboard, CSV dialog, interactive installer wizard) and performance measurement, and are listed explicitly rather
than claimed.
