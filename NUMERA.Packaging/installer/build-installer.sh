#!/usr/bin/env bash
# Builds dist/NUMERA-Setup-v1.0.0-win-x64.exe from dist/NUMERA.exe with NSIS 3.x.
# Usage: MAKENSIS=/path/to/makensis NUMERA.Packaging/installer/build-installer.sh
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
if [ ! -f "$ROOT/dist/NUMERA.exe" ]; then
  echo "ERROR: $ROOT/dist/NUMERA.exe is missing. Publish NUMERA.Desktop first." >&2
  exit 1
fi

MAKENSIS_BIN="${MAKENSIS:-makensis}"
if [ ! -x "$MAKENSIS_BIN" ] && ! command -v "$MAKENSIS_BIN" >/dev/null 2>&1; then
  echo "ERROR: makensis not found. Set MAKENSIS=/path/to/makensis or install NSIS 3.x." >&2
  exit 1
fi

cd "$ROOT/NUMERA.Packaging/installer"
"$MAKENSIS_BIN" -V2 NUMERA.nsi
echo "Built $ROOT/dist/NUMERA-Setup-v1.0.0-win-x64.exe"
