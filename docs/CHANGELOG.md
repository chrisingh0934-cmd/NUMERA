# Changelog

All notable changes to NUMERA are recorded in this file. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/).

## [1.0.0] — 2026-12-29

First public release. Native Windows 11 x64 WPF desktop calculator, distributed as a self-contained single-file executable, a portable ZIP and an optional per-user installer.

### Added

**Calculation engine (`NUMERA.Core`)**
- Decimal (`System.Decimal`) immediate-execution engine with addition, subtraction, multiplication, division, percent, sign change, square, square root, reciprocal, backspace, clear entry, clear all, equals and repeated equals.
- Standard calculator percent semantics: `a + b% = a + a·b/100`, `a − b% = a − a·b/100`, `a × b% = a·b/100`, `a ÷ b% = a/(b/100)`.
- Recoverable error states for division by zero, square root of a negative number, overflow, underflow, invalid input and reciprocal of zero, with recovery by digit entry, decimal entry, clear, clear entry and backspace.
- `DecimalMath.Sqrt` (converging decimal Newton–Raphson iteration, up to 64 steps) and checked squaring; `MidpointRounding.AwayFromZero` display rounding without altering stored values.
- Culture-invariant `NumberFormatter` with thousands grouping, trimming, typographic/ASCII minus selections, and scientific notation for very large/small magnitudes.
- 28-digit input limit, negative-zero normalization, repeated-operator replacement, `-0` placeholder while entering a negative operand.
- Memory: MS, MR, M+, M−, MC with negative/decimal/zero values and overflow protection that preserves the previous memory value.
- Strict `ClipboardNumberParser` for pasted numeric text (plain, grouped, signed, scientific, Unicode minus), decimal range and length validation.
- Bounded, persistent calculation history with timestamps, individual delete, clear, CSV export (UTF-8 BOM, escaping) and seeded generation numbers.
- Settings model and service with validation, normalization, defaults and corrupt-file quarantine; local storage under `%LOCALAPPDATA%\NUMERA`.
- `WindowPlacementHelper` for restoring remembered bounds safely on the current virtual screen.

**Desktop application (`NUMERA.Desktop`)**
- Custom-chrome WPF window (default 404 × 620 DIPs, minimum 344 × 560, resizable, `WindowChrome`, native snapping, PerMonitorV2 DPI manifest, remembered placement).
- Custom title bar with history, settings, minimize, maximize/restore and close controls.
- Large right-aligned result display with expression line, `Viewbox`-protected long-number scaling, error colouring and live-region automation text.
- Six-row keypad: `%`, `CE`, `C`, backspace; `1/x`, `x²`, `√`, `÷`; 7–9, `×`; 4–6, `−`; 1–3, `+`; `±`, 0, `.`, `=`; memory strip `MC`, `MR`, `M+`, `M−`, `MS` with memory indicator and tooltips.
- History panel: newest-first scrollable cards with expression, result and local timestamp; Use, Copy result, Copy calculation and Delete actions; Clear all with confirmation; Export CSV; empty state.
- Settings panel: System/Light/Dark theme segmented control, Always on top, Thousands separator, precision (2/4/6/8/10/12; default 10), history limit (25/50/100/250/500; default 100), Save history, Save memory, Reset preferences (with confirmation) and About NUMERA.
- Confirmation dialog overlay with focus trapping, Escape/Enter handling and accessible labelling.
- Original sigma-and-dot application icon generated as 9-resolution `NUMERA.ico` and PNG assets; vector stroke icons in XAML.
- Exact dark palette (`#101318`, `#20252D`, `#263B3B`, `#64E2BA`, `#F6FAFC`, `#89949F`) and light palette (`#F2F3F5`, `#FFFFFF`, `#DBE9E5`, `#107D64`, `#19212B`, `#667085`).
- Custom `CalculatorButton`, `ToggleSwitch`, segmented radio, ComboBox, ScrollBar, ToolTip and repeating-button templates.
- Short 90–170 ms animations for hover, press, keyboard flash, theme cross-fade, panel slide/fade, confirmation and toast; all disabled or zero-duration when Windows "Animation effects" is off.
- Full keyboard control (digits, decimal, `+ - * /`, Enter, `=`, Backspace, Escape, Delete, Ctrl+C, Ctrl+V, numpad) through a single `PreviewKeyDown` route with button flash feedback and auto-repeat guarding.
- Tooltips, accessible names, live regions, logical tab order, visible focus rings and screen-reader-friendly dialog trapping.
- Platform adapters for clipboard (with retries on clipboard-busy), CSV save dialog, theme registry reading (`AppsUseLightTheme`), reduced-motion preference, and window placement persistence.
- Centralized exception handling with local crash log rotation and a one-time recovery dialog.

**Testing, packaging and documentation**
- 299 xUnit tests covering engine operations, formatting, memory, history, settings, clipboard parsing, window placement and seeded robustness walks.
- Single-file self-contained `win-x64` publish producing `NUMERA.exe` (66,149,164 bytes).
- Portable ZIP `NUMERA-Portable-v1.0.0-win-x64.zip` with README and third-party notices.
- NSIS 3.09 per-user installer `NUMERA-Setup-v1.0.0-win-x64.exe`: `asInvoker`, `%LOCALAPPDATA%\Programs\NUMERA`, Start Menu shortcuts, optional Desktop shortcut, HKCU uninstall entry, uninstaller with optional data removal, branded MUI artwork.
- Release scripts (`publish-release.sh`, `publish-release.ps1`), metadata generator, build manifest, `SHA256SUMS.txt`, version metadata and `asInvoker` manifest.
- Documentation set: `README.md`, `ARCHITECTURE.md`, `PROGRESS.md`, `CHANGELOG.md`, `BUILD.md`, `TEST-REPORT.md`, `RELEASE-NOTES.md`, `QA-AUDIT.md`, plus design-reference images clearly labelled as non-runtime renderings.

### Fixed

- Scientific notation exponent off by one for values below 1 (`0.004` now formats as `4E-3`, not `4E-2`; `1E-27` formats as `1E-27`).
- Clipboard parser accepted internal whitespace (`1 234`); now rejected while exterior whitespace and thousands separators remain accepted.
- Theme refresh path could reapply the resource dictionary and restart the fade on every window activation; unchanged theme now exits early.
- Toggle switches were inset 10 px from the right edge because of an empty label column; the label host now collapses when unused.
- Keypad clear-all was relabelled from "AC" to "C" to match the specification.
- Very long results could clip at minimum window width; the display is now wrapped in a `StretchDirection=DownOnly` viewbox.
- Mouse wheel over closed ComboBoxes in Settings could change selections during scroll; wheel input is forwarded to the settings scroller.
- Missing item-specific accessible names for history actions and memory badge; live-region settings added for display and toast.
- Desktop compile issues resolved: missing `System.IO` import in `ThemeManager`, monitor-bounds namespace import, duplicate `Key.Return` switch arm, and unsupported `AutomationProperties.AccessibilityView` XAML attribute.

### Security and reliability

- No network client, telemetry, analytics, advertising, web views, accounts or subscriptions.
- No dynamic code execution or expression evaluation; input is parsed by a restricted numeric parser.
- Persisted settings, history and memory are validated; corrupted files are quarantined and defaults restored.
- Filesystem errors are caught and surfaced as non-fatal status messages.
- Installer runs as the invoking user (`asInvoker`), installs per user and writes only HKCU registry entries.
- Executable and installer are **not** Authenticode-signed; no signing is claimed. SmartScreen warnings are expected until signed.

### Verification status

- Automated tests: 299 passed, 0 failed, 0 skipped (Linux, .NET 8.0.428).
- Release build: 0 warnings, 0 errors; single-file bundle, ZIP, NSIS installer, PE metadata and hashes statically verified.
- WPF runtime behaviour, actual screenshots, DPI scaling, installer execution and performance numbers were **not** verified on Windows in this environment. See [`TEST-REPORT.md`](TEST-REPORT.md) and [`QA-AUDIT.md`](QA-AUDIT.md).
