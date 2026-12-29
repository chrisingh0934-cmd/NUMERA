# Windows CI Verification (GitHub Actions)

Supplementary verification record for NUMERA 1.0.0. This is separate from the Linux build-host verification in
[`TEST-REPORT.md`](TEST-REPORT.md) and does **not** constitute WPF runtime verification.

## Workflow

- Workflow: `.github/workflows/windows-ci.yml` (GitHub-hosted, `windows-latest` runner)
- Source commit: `c5ddec83385008e8a64f04afaf69cb19d2c81cd1` (imported source `c76054f8` plus the CI workflow file)
- Trigger: push to `main`
- Run ID: `52430740918` — <https://github.com/chrisingh0934-cmd/NUMERA/actions/runs/52430740918>
- Result: **success** (started 2026-12-29 02:08:48 UTC, completed 2026-12-29 02:09:34 UTC)

## Steps

| Step | Command | Result |
| --- | --- | --- |
| Set up job / checkout / setup-dotnet | `actions/checkout@v4`, `actions/setup-dotnet@v4` (.NET 8.0.x) | success |
| Build solution (Release) | `dotnet build NUMERA.sln -c Release --nologo -v minimal` | success |
| Run automated tests | `dotnet test NUMERA.Tests/NUMERA.Tests.csproj -c Release --no-build --nologo -v minimal` | success |

The test step exits non-zero on any failing test, so the successful step confirms that the same cross-platform
xUnit suite (299 test cases) builds and passes on a Windows runner as well as on the Linux build host.

## What this adds and what it does not

- **Adds:** independent confirmation that the full solution (Core + WPF Desktop + Tests) compiles on real Windows
  tooling and that all engine, formatting, storage, placement and robustness tests pass there.
- **Does not add:** launching the WPF user interface, visual rendering, DPI/snapping checks, clipboard or
  screen-reader checks, installer install/uninstall, or performance measurements. Those remain unverified as listed
  in `TEST-REPORT.md` § 6 and the manual checklist in `BUILD.md` § 8.
- The release binaries in the GitHub Release were built on Linux and were not rebuilt by this workflow.
