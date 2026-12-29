# Windows CI Verification (GitHub Actions)

Supplementary verification record for NUMERA 1.0.1. It complements the Linux build-host verification in
[`TEST-REPORT.md`](TEST-REPORT.md) with runtime checks executed on GitHub-hosted Windows 11 runners
(`windows-latest`, Microsoft Windows NT 10.0.26100.0, 64-bit, interactive desktop session). Physical-PC checks
(DPI, snapping, screen reader, clipboard, CSV dialog, interactive installer pages, performance) remain manual and are
listed in [`BUILD.md`](BUILD.md#8-manual-windows-verification-checklist).

## 1. Workflows

| Workflow | File | Trigger | Purpose |
| --- | --- | --- | --- |
| Windows CI | `.github/workflows/windows-ci.yml` | push to `main`, pull request, manual dispatch | Release build, 299 xUnit tests, `NUMERA.UiSmoke` WPF UI harness; publishes its log, result and PNG renders to branch `ci-logs` |
| Verify release assets (Windows) | `.github/workflows/verify-release.yml` | manual dispatch (`version`, `exe_url`, `installer_url`, `release_tag`) | Launch-checks the packaged `NUMERA.exe`, silently installs the setup, checks the installed exe hash/shortcut/registry version, launch-checks the installed exe, silently uninstalls and checks cleanup; publishes log and desktop captures to branch `ci-verify` |

## 2. How the 1.0.0 startup crash was found and fixed

The user reported a NUMERA 1.0.0 dialog on Windows 11:

```text
NUMERA could not start.

Provide value on 'System.Windows.Baml2006.TypeConverterMarkupExtension' threw an exception.

A local diagnostic record was written to:
C:\Users\User\AppData\Local\NUMERA\logs\crash.log
```

Because this message comes from the `App.OnStartup` catch around `ComposeAndShowMainWindow()`, the application
resources had loaded and the failure was inside `MainWindow` creation. `NUMERA.UiSmoke` was added to reproduce the
production composition on a real Windows runner.

| Run | Workflow | Commit | Result |
| --- | --- | --- | --- |
| [`52430740918`](https://github.com/chrisingh0934-cmd/NUMERA/actions/runs/52430740918) | Windows CI | `c5ddec83` | **Success** — solution build + 299 tests on Windows (before smoke harness existed) |
| [`52432023046`](https://github.com/chrisingh0934-cmd/NUMERA/actions/runs/52432023046) | Windows CI | `7f14bc5c` | **Failure — crash reproduced.** `NUMERA.UiSmoke` log: `XamlParseException: Provide value on 'System.Windows.Baml2006.TypeConverterMarkupExtension' threw an exception.` → inner `IOException: Cannot locate resource 'views/assets/numera.ico'.` at `MainWindow.InitializeComponent()` (`MainWindow.xaml:line 1`). |
| [`52432328600`](https://github.com/chrisingh0934-cmd/NUMERA/actions/runs/52432328600) | Windows CI | `403e9ee3` | **Failure (harness bug only).** After changing the icon to the absolute pack URI, `MainWindow` loaded, showed at 404 × 620, all panels opened and 9 PNGs rendered. The single failed check compared `-5` with the UI's typographic minus `−5` (U+2212). |
| [`52432790970`](https://github.com/chrisingh0934-cmd/NUMERA/actions/runs/52432790970) | Windows CI | `31d614d1` | **Success** — build, 299 tests, `NUMERA.UiSmoke` PASS (`RESULT: PASS`; 17 checks, 9 renders; settings scroller 392/392; ComboBox 6 items; System theme → Light). |
| [`52433474452`](https://github.com/chrisingh0934-cmd/NUMERA/actions/runs/52433474452) | Windows CI | `18a99b6e` | Success — after adding `verify-release.yml` |
| [`52433626350`](https://github.com/chrisingh0934-cmd/NUMERA/actions/runs/52433626350) | Windows CI | `76407271` | Success |
| [`52433766680`](https://github.com/chrisingh0934-cmd/NUMERA/actions/runs/52433766680) | Windows CI | `b8a83f0b` | Success — build, 299 tests, UI smoke PASS |

The fix (commit `403e9ee3`): in `NUMERA.Desktop/Views/MainWindow.xaml`,

```diff
-        Icon="Assets/NUMERA.ico"
+        Icon="pack://application:,,,/NUMERA;component/Assets/NUMERA.ico"
```

A relative `Icon` URI in a view under `Views/` is resolved by WPF against that view's folder
(`views/assets/numera.ico`), not the resource root (`Assets/NUMERA.ico`). The absolute pack URI removes the ambiguity.
No other code changed for the fix.

### `NUMERA.UiSmoke` checks (run `52432790970` result log)

- `App.InitializeComponent` (application resources) loaded; services and `MainViewModel` constructed; `MainWindow`
  XAML loaded and shown; window size 404 × 620; initial display `0`; initial theme System → Light.
- Dark theme selected; Light theme selected; System theme resolved to the Windows app theme.
- `2 + 2 = 4`; `10 − 15 = −5` (U+2212); `12 × 12 = 144`; `100 ÷ 4 = 25`; `0.1 + 0.2 = 0.3`; `200 + 10% = 220`;
  `5 + 2 = = =` → `11`; `√81 = 9`.
- `MS` activates the memory badge; `MR` recalls `4`; `8 ÷ 0` enters an error state; digit entry recovers.
- History opened (dark and light); Settings opened, scrolled to the bottom in light theme, ComboBox drop-down opened
  (6 items); reset preferences confirmation opened and cancelled; window closed and placement persisted.
- Nine 808 × 1240 RGBA renders written: `01-calculator-dark.png`, `02-history-dark.png`,
  `03-calculator-light.png`, `04-history-light.png`, `05-error-dark.png`, `06-settings-light-top.png`,
  `07-settings-light-lower.png`, `08-confirmation-light.png`, `09-settings-dark-top.png` (branch `ci-logs`).

## 3. Release-asset verification (`verify-release.yml`)

| Run | Commit | Result |
| --- | --- | --- |
| `52433635245` | `76407271` | Failure in the workflow's download step (PowerShell `Invoke-WebRequest` / tmpfiles staging link). No artifact check ran. Fixed by resolving the staging page link and downloading with `curl`, with output logged to `download-log.txt`. |
| [`52433770693`](https://github.com/chrisingh0934-cmd/NUMERA/actions/runs/52433770693) | `b8a83f0b` | **Success — RESULT: PASS** |

Run `52433770693` (2026-12-29 02:31:47–02:32:48 UTC) verified the exact files later published as v1.0.1:

- **Standalone `NUMERA.exe`** — 66,149,217 bytes; SHA-256
  `3175b9a65368a6795b063b88bf302893efd6f4f88e0e42066842de2fc7693195`; after 10 s: `exited=False`,
  `title='NUMERA'`, non-zero window handle, `crashLog=False`; desktop capture saved (`404x620 px`).
- **Installer `NUMERA-Setup-v1.0.1-win-x64.exe`** — 60,019,941 bytes; SHA-256
  `e2384588bd17c0cdb9bfffa97d00a9dd103cbe1906c49b16a0f251aeccd62324`; silent install exit code 0;
  installed `%LOCALAPPDATA%\Programs\NUMERA\NUMERA.exe` SHA-256 identical to the standalone asset (66,149,217 bytes);
  Start Menu shortcut present; `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\NUMERA` `DisplayVersion='1.0.1'`.
- **Installed executable** — launched from `%LOCALAPPDATA%\Programs\NUMERA\NUMERA.exe`; after 10 s: `exited=False`,
  `title='NUMERA'`, non-zero window handle, `crashLog=False`; desktop capture saved (`404x620 px`).
- **Silent uninstall** — `Uninstall.exe /S`; afterwards exe gone, Start Menu shortcut gone, uninstall registry key gone.
- Outputs on branch `ci-verify`: `verify-log.txt`, `download-log.txt`, `run.txt`, `real-window.png`,
  `installed-window.png`. `real-window.png` is committed as
  [`docs/screenshots/packaged-exe-window.png`](screenshots/packaged-exe-window.png).

## 4. Real application captures

Real renders/captures from the running WPF application are stored in [`docs/screenshots/`](screenshots/):

| File | Source |
| --- | --- |
| `calculator-dark.png`, `calculator-light.png`, `history-dark.png`, `history-light.png`, `settings-light.png`, `settings-dark.png`, `confirmation-light.png` | `NUMERA.UiSmoke` client-area renders, run `52432790970` (`ci-logs` branch) |
| `packaged-exe-window.png` | Desktop capture of the packaged 1.0.1 `NUMERA.exe` window, `verify-release.yml` run `52433770693` (`ci-verify` branch) |

The earlier files under `docs/assets/design/` remain clearly labelled design-reference mockups, not runtime
screenshots.

## 5. What this adds and what it does not

**Adds:** real Windows compilation and 299-test pass; real WPF window creation, visibility, layout, theme switching,
panel and dialog opening, data binding, commands, error recovery, ComboBox popup and client-area rendering on
Windows 11; launch verification of the exact packaged executable; installer silent install, installed-file hash
match, shortcut and registry verification, installed launch verification, and silent uninstall cleanup.

**Does not add:** physical-PC checks for DPI scaling (100–200%), snapping, multi-monitor restore, real keyboard and
focus traversal, screen-reader output, clipboard interop, system-theme live events, CSV save dialog, interactive
installer wizard pages, the data-retention uninstall prompt, or performance measurements. Those remain listed in
[`TEST-REPORT.md`](TEST-REPORT.md) §7 and the manual checklist in [`BUILD.md`](BUILD.md).
