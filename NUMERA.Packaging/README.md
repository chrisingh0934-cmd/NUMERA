# NUMERA.Packaging

Release publishing scripts, installer sources, portable-package extras, and metadata generation for NUMERA 1.0.0.

| File | Purpose |
| --- | --- |
| `publish-release.sh` | Builds all release artifacts on Linux/macOS (tests, win-x64 single-file publish, portable ZIP, optional NSIS installer, checksums, manifest). |
| `publish-release.ps1` | Same release flow for Windows with PowerShell 5.1 or 7+. |
| `generate_release_metadata.py` | Writes `dist/SHA256SUMS.txt` and `dist/BUILD-MANIFEST.json` from the built files (Python 3 standard library only). |
| `portable/README.txt` | Quick-start readme placed inside the portable ZIP. |
| `portable/THIRD-PARTY-NOTICES.txt` | .NET/WPF MIT notice and other third-party notes placed inside the portable ZIP. |
| `installer/NUMERA.nsi` | NSIS 3.x source for the per-user installer and uninstaller. |
| `installer/assets/` | Branded welcome and header bitmaps for the installer wizard. |
| `installer/build-installer.sh` | Convenience wrapper that runs `makensis` against `NUMERA.nsi`. |

See `docs/BUILD.md` for prerequisites, exact commands, and verification status.
