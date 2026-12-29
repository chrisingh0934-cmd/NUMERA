# NUMERA Development Progress

This log is updated after every checkpoint. Start time: **2026-12-29 00:33:26 UTC**.

| # | Checkpoint | Status | Completed (UTC) |
| --- | --- | --- | --- |
| 1 | Architecture and repository initialization | Complete | 2026-12-29 00:45 UTC |
| 2 | Calculation engine | Complete | 2026-12-29 01:05 UTC |
| 3 | Premium visual design system | In progress | — |
| 4 | Functional desktop interface | Pending | — |
| 5 | Memory and keyboard controls | Pending | — |
| 6 | Persistent calculation history | Pending | — |
| 7 | Settings and theme management | Pending | — |
| 8 | Accessibility and error handling | Pending | — |
| 9 | Comprehensive automated testing | In progress | — |
| 10 | Production compilation and packaging | Pending | — |
| 11 | Windows executable verification | Pending | — |
| 12 | Final release audit and artifact delivery | Pending | — |

## Checkpoint 1 — Architecture and repository initialization

- Created the solution layout: `NUMERA.Core`, `NUMERA.Desktop`, `NUMERA.Tests`, `NUMERA.Packaging`, `docs`, `dist`, `scripts`.
- Added shared build properties (`Directory.Build.props`), repository ignore rules, Windows application manifest (`asInvoker`, PerMonitorV2 DPI, Windows 10/11 compatibility).
- Defined MVVM boundaries, persistence model, calculation semantics, formatting rules and packaging approach in `docs/ARCHITECTURE.md`.
- Decision: keep all non-UI logic in a cross-platform `net8.0` core library so it can be compiled and tested on the Linux build host. WPF is compiled as `net8.0-windows` on Linux with `EnableWindowsTargeting`, but cannot be launched here.
- Decision: use `System.Decimal` throughout the calculation engine with explicit overflow/underflow error states instead of silently switching to binary floating point.

## Checkpoint 2 — Calculation engine

- Implemented `CalculatorEngine`: immediate execution, chained operations, repeated operators, repeated equals, missing-operand equals, sign toggle, backspace, CE/C, unary functions, percent semantics, memory register and recoverable errors.
- Implemented expression tracking and `CalculationCompleted` events for history (`2 + 3 × 4 =`, `200 + 10% =`, `√(81) =`, repeated-equals expressions).
- Implemented `NumberFormatter`: half-away-from-zero display rounding, thousands grouping, scientific notation for very large/small values, entry formatting, clipboard and editable text.
- Implemented `DecimalMath.Sqrt` using decimal Newton-Raphson iteration.
- Implemented `ClipboardNumberParser` with strict validation of plain, grouped and scientific numbers.
- Implemented settings, history, memory and window-placement models/services with atomic writes, quarantine of corrupt files and graceful failure results.
- Added the initial xUnit suite. First run: 15 failures from test expectations and two real defects. Real defects fixed: scientific exponent off-by-one for values below 1 (`0.004` became `4E-2`; `1E-27` became `0.1E-26`) and a parser that was too permissive with internal spaces. Second run: **274 passed, 0 failed**.
- Regression tests retained for both defects (`NumberFormatterTests.Format_SmallValues_UseScientificNotationBelowPrecisionThreshold`, `CalculatorEngineTests.VerySmallRepresentableResult_IsShownInScientificNotation`, `ClipboardNumberParserTests.TryParse_InvalidOrOutOfRangeText_ReturnsFalse` with internal-space cases).

## Open items at this stage

- Desktop UI, design system, panels, keyboard shortcuts and accessibility are implemented in Checkpoints 3–8.
- Tests covering view-model behavior, randomized engine sequences and final edge cases are expanded in Checkpoint 9.
- Windows runtime launch cannot be performed on this Linux host and will be reported as not verified.
