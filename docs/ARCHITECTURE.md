# NUMERA Architecture

Version 1.0.0 · Last updated 2026-12-29

## 1. Overview

NUMERA is a native Windows desktop calculator built with C# 12, .NET 8 (LTS) and Windows Presentation Foundation (WPF). It is a single-process, offline, per-user application. It has no background services, no network code, no telemetry and no runtime plug-ins.

The code is split so that all calculation, formatting, validation and persistence rules live in a plain `net8.0` library. The WPF project contains only presentation, commands, platform integration and animation. This keeps the business rules testable on any operating system while the interface remains a native Windows application.

## 2. Solution layout

| Path | Responsibility |
| --- | --- |
| `NUMERA.Core/` | Calculation engine, decimal math, number formatting, clipboard validation, settings/history/memory models and services, window-placement logic. No WPF or Windows-only dependencies. |
| `NUMERA.Desktop/` | WPF application: `App.xaml`, views, view models, reusable controls, theme dictionaries, theme manager and platform adapters. Output assembly name: `NUMERA`. |
| `NUMERA.Tests/` | xUnit test suite referencing `NUMERA.Core`. Runs on Linux and Windows. |
| `NUMERA.Packaging/` | Release publish profiles, packaging scripts, installer sources and build helpers. |
| `docs/` | Architecture, progress log, build guide, test report, release notes and UI previews. |
| `dist/` | Generated release artifacts (executable, portable ZIP, installer, checksums). Not committed to source control. |

Dependency direction is strictly one-way:

```
NUMERA.Desktop  ──►  NUMERA.Core
NUMERA.Tests    ──►  NUMERA.Core
```

`NUMERA.Core` has zero NuGet dependencies. `NUMERA.Desktop` has zero NuGet dependencies beyond the .NET 8 Windows Desktop shared framework. `NUMERA.Tests` uses xUnit and the Microsoft test SDK only.

## 3. Core namespaces

| Namespace | Contents |
| --- | --- |
| `Numera.Core.Calculations` | `CalculatorEngine`, `CalculatorSnapshot`, `DecimalMath`, `ClipboardNumberParser`, enums and event args. |
| `Numera.Core.Formatting` | `NumberFormatter` (display, entry, clipboard, scientific notation, grouping, editable strings). |
| `Numera.Core.Models` | `AppSettings`, `ThemeMode`, `WindowPlacementSettings`, `WindowMetrics`, `HistoryEntry`, `MemoryState`, `DisplayPrecision`, `HistoryLimits`, `StorageResult`. |
| `Numera.Core.Services` | `AppPaths`, `SettingsService`, `HistoryService`, `HistoryCsvExporter`, `MemoryService`, `WindowPlacementHelper`, `MonitorBounds`. |
| `Numera.Core.Storage` | `JsonFileHelper` (defensive UTF-8 reads, atomic writes, quarantine, file deletion). |

## 4. MVVM in the desktop project

- `MainViewModel` is the application shell. It owns the calculator snapshot, history collection, settings panel model, overlay navigation, status toast, confirmation dialog state and platform commands.
- `CalculatorEngine` is the single source of truth for calculator state. The view model calls engine methods and then refreshes its bound properties from `CalculatorSnapshot`.
- `RelayCommand` and `ObservableObject` are small local MVVM primitives. No MVVM framework is used.
- The view (`MainWindow.xaml`) binds to the view model. Code-behind is limited to window-level concerns: keyboard routing, native clipboard access, window minimize/maximize/close, focus, title-bar integration and running animations. No arithmetic is implemented in event handlers.
- Services are constructed once in `App.xaml.cs` (composition root). The data directory can be redirected in tests, but the shipping app always uses `%LOCALAPPDATA%\NUMERA`.

## 5. Calculation engine

### 5.1 Model

`CalculatorEngine` is an immediate-execution state machine. Its private state is:

- the current value and, while typing, a raw entry buffer (digits, optional leading `-`, optional decimal point);
- an optional pending binary operator, the accumulator and a flag that says whether a second operand has been entered;
- the last binary operator and right operand for repeated `=`;
- a chain prefix for the expression line plus an optional display token override (used by `%`, `√`, `x²`, `1/x` and sign changes);
- error kind, display message and accessible detail;
- the memory register and whether it holds a value;
- display options (precision and thousands grouping).

Every public operation is total: invalid or unavailable operations are ignored rather than throwing. Arithmetic exceptions (`OverflowException`) are caught at the operation boundary. The snapshot returned by `Snapshot` is immutable and is what the UI renders.

### 5.2 Immediate execution

Binary operations evaluate left to right as soon as the next binary operator or `=` is pressed:

- `2 + 3 × 4 =` evaluates `2 + 3` first (5), then `5 × 4` = 20.
- `2 × 3 + 4 =` → 10.
- The secondary display keeps the full original chain, for example `2 + 3 × 4 =`.
- Pressing another binary operator before typing the second operand replaces the pending operator (`5 + × 3 =` → 15) and rewrites the trailing operator in the expression.
- Pressing `=` with no second operand uses the accumulator as the right operand (`5 + =` → 10 with expression `5 + 5 =`).
- After `=`, the result becomes the left operand of a new operation when an operator is pressed.
- Repeated `=` reuses the last binary operator and right operand. The expression line shows the new calculation each time: `5 + 2 =` → 7; `=` → `7 + 2 =` 9; `=` → `9 + 2 =` 11.
- Unary operations and sign changes end the repeated-equals context.

### 5.3 Percentage semantics

| Form | Rule | Example |
| --- | --- | --- |
| `a + b%` | `a + (a × b / 100)` | `200 + 10% = 220` |
| `a − b%` | `a − (a × b / 100)` | `200 − 10% = 180` |
| `a × b%` | `a × (b / 100)` | `200 × 10% = 20` |
| `a ÷ b%` | `a ÷ (b / 100)` | `200 ÷ 10% = 2000` |
| `b%` | `b / 100`, finalized and recorded immediately | `200 % = 2` |

`%` is ignored while an operator is waiting for its second operand (`200 + %` does nothing until a number is typed). The expression line keeps the original percent token (`200 + 10% =`). For very large bases, the relative percentage is computed as `a × (b / 100)` if `a × b` would overflow, so `7E+28 + 10%` works. A second `%` on a percent-derived operand wraps the token: `(10%)%`.

### 5.4 Unary functions and expression tokens

| Operation | Token | Notes |
| --- | --- | --- |
| Square root | `√(x)` | Negative input → `Invalid input` error. |
| Square | `(x)²` | Overflow and underflow are detected. |
| Reciprocal | `1/(x)` | Zero input → `Cannot divide by zero`; tiny non-zero results → `Result too small`. |

A unary operation on a standalone number finalizes immediately, writes `" = "` to the expression line and raises `CalculationCompleted`. A unary operation on the second operand of a pending binary operation only replaces that operand; the expression token is composed (`5 + √(9) =`). Unary operations are ignored while waiting for a second operand.

### 5.5 Entry rules

- Up to 28 digits can be entered (sign and decimal point excluded). Further digits are ignored.
- Leading zeros are replaced (`0005` → `5`); `0.` is shown while a fractional part is being typed.
- Only one decimal point is accepted per entry; extra decimal keys and pasted-text decimal errors are rejected before reaching the engine.
- `±` toggles the sign of a non-zero entry or calculated operand. Toggling zero does nothing. After an operator, `±` starts a negative placeholder (`−0`); toggling again returns to `0`. Zero is never stored or displayed as a calculated negative zero.
- `Backspace` deletes the last typed character. A result can also be edited: backspace converts it to plain editable digits. It is ignored while waiting for a second operand. After an error it clears the error and resets to zero.
- `CE` clears only the current entry. With a pending operator it resets the second operand to zero and keeps the pending chain. Without a pending operator it also clears the expression and repeat context.
- `C`/`Escape` resets all calculation state and errors but keeps memory.

### 5.6 Error handling

| Kind | Main display | Accessible detail | History |
| --- | --- | --- | --- |
| Division by zero | `Cannot divide by zero` | Explains that division by zero is undefined and how to recover. | Not recorded |
| Negative square root | `Invalid input` | Explains that real square roots of negative numbers are undefined. | Not recorded |
| Overflow | `Overflow` | Result is outside the 29-digit decimal range. | Not recorded |
| Underflow | `Result too small` | A non-zero result is below the decimal range. | Not recorded |

On error, pending operations and repeat context are discarded, memory and history are untouched, and the expression that caused the error remains in the secondary line. Operator, unary, percent, sign and memory-store commands are ignored while the error is shown. Recovery is always possible with a digit, decimal point, `C`, `CE`, `Backspace`, a valid paste or a history selection.

`Underflow` is raised only when non-zero operands produce zero through multiplication, division, reciprocal, square or percent. `Overflow` is raised when `System.Decimal` throws `OverflowException`. Both are recoverable states, not crashes.

### 5.7 Memory

- `MS` stores the current value (including zero) and sets `HasMemory`.
- `M+`/`M−` add or subtract the current value; with empty memory they start from zero. If entering a number, the entry is committed first.
- `MR` inserts memory into the display. If a binary operator is pending, it becomes the second operand (`5 + MR =`); otherwise it starts a fresh value.
- `MC` clears memory and the indicator, even while an error is shown.
- Memory overflow shows the `Overflow` error and leaves the previously stored value intact.
- Memory has no effect on history.
- `HasMemory` is distinct from `MemoryValue == 0`: storing zero shows the `M` indicator and survives save/load.

## 6. Numeric precision, rounding and formatting

### 6.1 Internal precision

All standard arithmetic uses `System.Decimal`: 96-bit integer significand, scale 0–28, 28–29 significant decimal digits, range ±79,228,162,514,264,337,593,543,950,335. Decimal addition, subtraction and multiplication are exact when the result fits. Decimal division rounds to the representable decimal result supplied by .NET. Internal results are never rounded to the display precision; subsequent operations use the full stored decimal.

### 6.2 Display precision setting

Allowed maximum fractional digit settings: 2, 4, 6, 8, 10 (default) and 12. For normal-range numbers:

1. Round the value to the selected number of fractional digits with `MidpointRounding.AwayFromZero`.
2. Remove trailing zeros and a trailing decimal point.
3. Apply `,` thousands grouping to the integer part when enabled.
4. Use the typographic minus sign `−` (U+2212) for negative values. Calculated zero is always `0`.

Entry mode shows exactly what the user typed (including trailing zeros and a trailing decimal point) with grouping applied only to the integer part.

### 6.3 Scientific notation

The main display switches to scientific notation when `|x| ≥ 1,000,000,000,000,000` (10^15) or when `0 < |x| < 10^-p`, where `p` is the selected display precision. This keeps extremely large values compact and avoids showing a non-zero tiny value as zero.

The mantissa is rounded half away from zero to `p` fractional digits; trailing zeros are removed. If rounding produces 10, the mantissa becomes 1 and the exponent increases. Output has an uppercase `E`, a signed exponent, no leading exponent zeros and no grouping: `1E+15`, `−1.2345678901E+15`, `1E-27`. Display precision does not change the stored value.

### 6.4 Square root approximation

`DecimalMath.Sqrt` starts from `Math.Sqrt((double)value)` converted to decimal and runs Newton-Raphson iteration `x ← (x + value / x) / 2` at decimal precision until the value stops changing (maximum 64 iterations). The result is approximate beyond its converged decimal digits; like every result, it is rounded only for display. `√81` is exactly 9; `√2` displays `1.4142135624` at the default precision and `1.414213562373` at precision 12.

### 6.5 Clipboard numbers

`NumberFormatter.FormatForClipboard` produces ungrouped invariant text with an ASCII `-` for the clipboard. Copying the current result copies what is shown (respecting precision and scientific notation) without grouping. `ClipboardNumberParser` accepts:

- optional leading `+`, `-` or `−`, surrounding whitespace;
- plain integers/decimals (`5`, `.5`, `5.`, `-0.25`);
- correctly grouped thousands with commas (`1,234`, `1,234,567.89`);
- scientific notation (`1.5E+20`, `1E-28`).

It rejects empty text, internal spaces, malformed grouping, multiple decimal points, non-numeric characters, values outside the decimal range, overlong text and non-zero scientific values that underflow to zero. A rejected paste leaves calculator state unchanged and shows a status message.

## 7. Local persistence

### 7.1 Locations

`AppPaths.DataDirectory` resolves to `%LOCALAPPDATA%\NUMERA` (on non-Windows test hosts, the platform's local application data folder, with a profile fallback). Files:

| File | Purpose |
| --- | --- |
| `settings.json` | Preferences and last window placement. |
| `history.json` | Calculation history array (only when history saving is enabled). |
| `memory.json` | Memory register (only when memory saving is enabled). |
| `logs\crash.log` | Local-only crash diagnostics; never transmitted. |

No file is written on application start unless the user changes a setting or a calculation completes.

### 7.2 Atomic writes and recovery

`JsonFileHelper.TryWriteTextAtomic` creates a uniquely named temporary file in the same directory, writes UTF-8, then moves it over the destination with overwrite. Temporary files are cleaned up on failure. All I/O exceptions (`IOException`, `UnauthorizedAccessException`, `NotSupportedException`, `SecurityException`, `ArgumentException`) are caught and converted into `StorageResult.Fail(...)`; no storage failure is allowed to crash the app.

Malformed JSON files are preserved by renaming them to `<name>.corrupt-yyyyMMddTHHmmssZ` (with a GUID suffix if needed). Missing or unreadable files fall back to defaults/empty values.

### 7.3 Settings validation

`AppSettings.Normalize` forces schema version 1, replaces unknown theme values with `System`, maps precision and history-limit values to the nearest supported choice, and normalizes window placement. `WindowPlacementSettings.Normalize` replaces non-finite or invalid sizes with defaults, clamps sizes to `[min, 10000]` and discards non-finite positions. JSON is read case-insensitively with comments/trailing commas allowed; unknown properties are ignored. Invalid enum strings or wrong JSON types are treated as corruption and reset to defaults with quarantine.

### 7.4 History validation and limit

History is newest-first. Each record requires a non-empty ID (≤ 64 chars), non-empty expression (≤ 512 chars), decimal result and non-default UTC timestamp. On load, each array element is parsed separately: malformed records are skipped without discarding valid siblings. A malformed root or invalid JSON quarantines the file and returns an empty list with a failure result. The configurable limit is one of 25, 50, 100 (default), 250, 500 entries; adding an entry trims the oldest records and persists the trimmed list.

When history saving is disabled, the saved history file is removed on load/disable, new entries remain in memory for the current session only, and re-enabling persistence writes the current list.

### 7.5 CSV export

`HistoryCsvExporter` writes RFC 4180-style CSV with the header `Timestamp (UTC),Expression,Result`, ISO 8601 UTC timestamps (`O` format), full expressions and ungrouped invariant results formatted with the current display precision. Fields containing commas, quotes, CR or LF are quoted and embedded quotes are doubled. Export files use UTF-8 with BOM for spreadsheet compatibility, rows end with CRLF, and history is newest-first. Export writes through the same atomic helper.

### 7.6 Window placement

`WindowPlacementHelper.Restore` validates saved placement against the virtual screen bounds passed by the view:

1. Normalize and clamp width/height to the monitor and to reasonable minimums.
2. A saved placement is usable only if at least `min(96, width)` of horizontal overlap and `min(32, title bar height)` of title-bar overlap remain visible.
3. Usable placements are clamped fully inside the virtual screen.
4. Unusable placements are centered on the monitor at the restored size; maximized state is kept only for usable placements.

## 8. Desktop design system

### 8.1 Themes

`Themes/Dark.xaml` and `Themes/Light.xaml` define the same keys. `ThemeManager` swaps the active dictionary at runtime. The brand palette is fixed by the product specification:

| Token | Dark | Light |
| --- | --- | --- |
| Main background | `#101318` | `#F2F3F5` |
| Secondary surface / keys | `#20252D` | `#FFFFFF` |
| Operator surface | `#263B3B` | `#DBE9E5` |
| Primary accent | `#64E2BA` | `#107D64` |
| Primary text | `#F6FAFC` | `#19212B` |
| Secondary text | `#89949F` | `#667085` |

Additional derived tokens cover function keys, elevated panels, inputs, borders, inset surfaces, hover/pressed overlays, accent contrast text, danger text and toggle-off tracks. The equals key is the only large accent-filled surface; accent is otherwise limited to focus rings, active controls, the brand mark, memory badge and small selection accents. State is never communicated by color alone: memory uses an `M` badge with value, errors use a text message plus detail, active panels use a filled indicator and text labels, toggles use position and labels.

Typography uses a `Segoe UI Variable Display, Segoe UI Variable Text, Segoe UI, Arial` fallback chain. The primary display shrinks in steps from 54 to 19 logical pixels as the formatted text grows, keeping long numbers inside the display without wrapping.

### 8.2 Custom title bar and window chrome

`WindowChrome` provides native caption dragging, double-click maximize, Windows snapping, high-DPI resize borders and standard window behavior while the title bar is drawn by WPF. Interactive title-bar controls enable `WindowChrome.IsHitTestVisibleInChrome`. Minimize, maximize/restore and close are custom vector buttons; maximize state is reflected by a swapped vector icon and accessible name. `app.manifest` requests `asInvoker`, `PerMonitorV2` DPI awareness and Windows 10/11 compatibility.

### 8.3 Reusable controls

- `CalculatorButton` derives from `Button`. It supports corner radius, hover/press overlay animations, press scale, keyboard flash (`Flash()`) and visible focus rings. Duration is 120 ms (hover) or 90 ms (press); when `SystemParameters.ClientAreaAnimation` is false, all durations become zero.
- `IconButton` styling shares the rounded overlay treatment for title-bar, panel and history actions.
- `ToggleSwitch` is a custom `CheckBox` template: an animated pill with a sliding thumb, label and accessible on/off state. The state is readable from thumb position and the check mark, not color alone.
- `SegmentedRadio` styling presents theme choices as a three-part segmented control using radio buttons for keyboard and screen-reader semantics.
- `VectorIcons.xaml` stores geometry resources for window controls, backspace, history, settings, copy, clipboard, trash, close, check, import/use and chevrons.

### 8.4 Motion

- Button hover: 120 ms overlay fade; press: 90 ms scale to 0.96 and overlay fade; keyboard input calls `Flash()` on the matching button using the same press visual.
- Panels (History, Settings) slide and fade in over 160 ms and out over 120 ms with cubic easing; closing panels stop receiving input immediately.
- Theme change cross-fades a non-hit-testable overlay from the previous background color over 160 ms after the resource dictionary swap, so input is never blocked.
- Confirmation scrim/card fades in over 120 ms.
- Status toast uses a short 120 ms fade; auto-dismiss timing is handled by the view model.
- All animations are short, independent of calculator state and never awaited before an engine call. `MotionPreferences.IsEnabled` reads `SystemParameters.ClientAreaAnimation`; all custom animation code uses zero duration when it is false, and panel visibility changes synchronously.

### 8.5 Overlay panels

History and Settings are full-content slide-over panels under the title bar. The title-bar History and Settings buttons toggle the active panel. Only one panel is open at a time. A custom confirmation overlay handles clearing history and resetting preferences; it traps Tab focus and is dismissed by Escape.

## 9. Keyboard handling

`MainWindow.PreviewKeyDown` maps physical keys to view-model commands and marks recognized events handled so WPF does not also generate a button click or text input. Only this single event route is used, preventing duplicate input. Auto-repeat is honored for digits, Backspace and navigation; operator/equals-style keys ignore repeat events to avoid accidental repeated operations.

| Keys | Action |
| --- | --- |
| `0`–`9`, numpad `0`–`9` | Digits |
| `.`, numpad `.` | Decimal point |
| `+`, numpad `+`, `Shift` + `=` | Add |
| `-`, numpad `-` | Subtract |
| `*`, `Shift` + `8`, numpad `*` | Multiply |
| `/`, numpad `/` | Divide |
| `Enter`, numpad `Enter`, `=` | Equals |
| `Backspace` | Delete last digit |
| `Escape` | Clear all (`C`) |
| `Delete` | Clear entry (`CE`) |
| `Ctrl+C` | Copy current result |
| `Ctrl+V` | Validate and paste number |

Clipboard access is wrapped in the platform clipboard adapter; COM/access errors become a status message. While a confirmation dialog is open, `Escape` cancels and `Enter` confirms (unless focus is on Cancel), and calculator shortcuts are disabled.

## 10. Accessibility

- Every interactive control has an `AutomationProperties.Name`; icon-only buttons also have tooltips and help text.
- The display uses a polite live region. Error detail is exposed through help text and a status announcement when an error appears.
- Tab order is logical: title-bar buttons, memory row, keypad row by row, then overlay controls. Focus rings are 2 px accent outlines with sufficient contrast, shown on keyboard focus.
- All controls have hit areas of at least 40 logical pixels (keypad keys expand with the window; minimum window size keeps keys above 47 px tall and 67 px wide at 100% scale).
- Text and control color pairs are checked in both themes; see `docs/TEST-REPORT.md`.
- High contrast: the app follows its own palettes; Windows High Contrast users can still read text because content does not rely on images, and focus rings/labels remain visible. A dedicated high-contrast theme is not part of 1.0.0 (listed as a limitation).

## 11. Error containment and security

- `App.xaml.cs` subscribes to `DispatcherUnhandledException`, `AppDomain.CurrentDomain.UnhandledException` and `TaskScheduler.UnobservedTaskException`. Unhandled exceptions are written to the local crash log and, where recovery is possible, shown in a plain error dialog instead of terminating silently.
- No `Process.Start`, reflection-based code evaluation, `CSharpScript`, network client or HTTP stack is used in application code.
- Clipboard text is validated by `ClipboardNumberParser` before conversion to decimal.
- Persisted files are parsed with `System.Text.Json` into strongly typed models; there is no binary formatter or type metadata.
- The process manifest requests `asInvoker`; installation is per-user under `%LOCALAPPDATA%\Programs\NUMERA`.
- Release builds are not code-signed; Windows SmartScreen may show an unknown-publisher warning. This is documented in the release notes.

## 12. Packaging and release pipeline

Checkpoint 10–12 scripts live in `NUMERA.Packaging/`:

- `publish-release.ps1` / `publish-release.sh`: restore, test, publish a self-contained single-file `win-x64` executable, create the portable ZIP, build the optional per-user installer, compute SHA-256 checksums and write a build manifest.
- Publish properties: `SelfContained=true`, `PublishSingleFile=true`, `IncludeNativeLibrariesForSelfExtract=true`, `EnableCompressionInSingleFile=true`, `DebugType=none`, `GenerateDocumentationFile=false`, invariant globalization off (Windows needs culture data; decimal formatting itself is invariant).
- The installer is an independent .NET 8 Windows executable that embeds the published `NUMERA.exe`, copies it under the per-user programs folder, creates Start Menu and optional desktop shortcuts, and registers an uninstall entry under `HKCU`. It requires no administrator rights. See `docs/BUILD.md` for verification status on the Linux build host.

## 13. Extensibility

New unary or binary operations are added by extending the enums, engine switch statements, formatter tokens, view-model commands and keypad XAML. New persisted preferences belong in `AppSettings` with normalization rules and tests. New panels follow the existing overlay and `MainViewModel.ActivePanel` pattern. Keeping calculation rules in `NUMERA.Core` means new UI surfaces can reuse the same tested engine.
