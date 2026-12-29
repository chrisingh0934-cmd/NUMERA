NUMERA 1.0.1 — Portable Edition (Windows 11, 64-bit)
=====================================================

NUMERA is a precise, private desktop calculator. It runs completely offline.

QUICK START
-----------
1. Extract this folder anywhere you have write access (for example Documents\NUMERA).
2. Double-click NUMERA.exe.
3. No installer, .NET runtime installation, account, or internet connection is required.

The executable is self-contained and carries its own icon and version information.
Do not move NUMERA.exe on its own if you want to keep this README with it.

WHERE YOUR DATA IS KEPT
-----------------------
NUMERA stores settings, history, memory, and any local crash diagnostics only in:
  %LOCALAPPDATA%\NUMERA

Nothing is written to the registry and no data leaves your computer. You can delete that
folder at any time to remove all saved NUMERA data.

KEYBOARD
--------
0-9, .        Enter numbers and decimals (main keyboard or numeric keypad)
+ - * /       Add, subtract, multiply, divide (numeric keypad operators also work)
Enter / =     Equals (repeated Equals repeats the last operation)
Backspace     Delete the last digit
Delete        Clear entry (CE)
Esc           Clear all (C); closes an open panel when a panel is shown
Ctrl+C        Copy the current result
Ctrl+V        Paste a valid number

FULL FEATURES
-------------
- Standard calculator: +, -, x, /, %, +/-, x squared, square root, reciprocal, CE, C, backspace.
- Immediate-execution chaining and repeated equals, with exact decimal arithmetic.
- Memory: MC, MR, M+, M-, MS with a visible memory indicator and optional persistence.
- History: browse, reuse, copy, delete, clear with confirmation, export as CSV.
- Settings: System/Light/Dark theme, always on top, thousands separator, precision
  (2 to 12 decimal places), history limit, saving history/memory, reset preferences.
- Light and dark themes designed for clarity, keyboard use, screen readers, and high DPI.

REQUIREMENTS
------------
- Windows 11, 64-bit. Also compatible with 64-bit Windows 10.
- No administrator privileges are needed.

SECURITY AND PRIVACY
--------------------
- No telemetry, advertising, analytics, accounts, or network connections.
- No background services.
- NUMERA.exe is NOT digitally signed with an Authenticode certificate. Windows SmartScreen
  may show a warning for unsigned software from the internet. You can verify the download
  against the SHA-256 checksum published with the release before running it.

VERIFICATION STATUS
-------------------
This build was compiled and packaged on Linux. The shared calculation/persistence engine
passed its automated tests. The WPF user interface is exercised on a Windows 11 GitHub
Actions runner by the NUMERA.UiSmoke harness: the window is created and shown, arithmetic
and memory commands run through the real view model, the history, settings and confirmation
views are opened, and the client area is rendered to PNG. Release verification also
launch-checks the packaged executable on a Windows 11 runner and records the result in
docs/CI-VERIFICATION.md. Clipboard integration, keyboard focus behavior, high-DPI monitors,
screen readers and physical Windows hardware were not manually verified; see
docs/TEST-REPORT.md, docs/CI-VERIFICATION.md and docs/RELEASE-NOTES.md in the source
repository for details.

Version 1.0.1 fixes the startup crash in 1.0.0 ("NUMERA could not start" dialog caused by
the window icon resource path). If you have NUMERA 1.0.0, replace it with 1.0.1.

THIRD-PARTY SOFTWARE
--------------------
See THIRD-PARTY-NOTICES.txt in this folder.
