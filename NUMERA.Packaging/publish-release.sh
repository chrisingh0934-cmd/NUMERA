#!/usr/bin/env bash
# Builds every NUMERA 1.0.0 release artifact on Linux or macOS.
# Usage: NUMERA.Packaging/publish-release.sh
# Optional environment:
#   MAKENSIS=/path/to/makensis   NSIS compiler (skipped with a warning when absent)
#   NSISDIR=/path/to/nsis/share  Only needed for a relocated NSIS installation
set -euo pipefail

VERSION="1.0.0"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1

DIST="$ROOT/dist"
ARTIFACTS="$ROOT/artifacts/publish/win-x64"
PORTABLE_NAME="NUMERA-Portable-v${VERSION}-win-x64"
SETUP_NAME="NUMERA-Setup-v${VERSION}-win-x64.exe"

mkdir -p "$DIST"
rm -f "$DIST/NUMERA.exe" "$DIST/$PORTABLE_NAME.zip" "$DIST/$SETUP_NAME" "$DIST/SHA256SUMS.txt" "$DIST/BUILD-MANIFEST.json"

echo "==> 1/5 Run the automated test suite"
dotnet test NUMERA.Tests/NUMERA.Tests.csproj -c Release --nologo -v minimal

echo "==> 2/5 Publish the self-contained single-file win-x64 executable"
rm -rf "$ARTIFACTS"
dotnet publish NUMERA.Desktop/NUMERA.Desktop.csproj \
  -c Release -r win-x64 --self-contained true -o "$ARTIFACTS" \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true \
  -p:DebugType=None \
  -p:DebugSymbols=false \
  --nologo -v minimal

FILE_COUNT="$(find "$ARTIFACTS" -maxdepth 1 -type f | wc -l | tr -d ' ')"
if [ "$FILE_COUNT" != "1" ] || [ ! -f "$ARTIFACTS/NUMERA.exe" ]; then
  echo "ERROR: expected exactly one publish file (NUMERA.exe), found:" >&2
  ls -la "$ARTIFACTS" >&2
  exit 1
fi

cp "$ARTIFACTS/NUMERA.exe" "$DIST/NUMERA.exe"

echo "==> 3/5 Create the portable ZIP"
STAGE="$(mktemp -d)"
trap 'rm -rf "$STAGE"' EXIT
mkdir -p "$STAGE/$PORTABLE_NAME"
cp "$DIST/NUMERA.exe" "$STAGE/$PORTABLE_NAME/NUMERA.exe"
cp "$ROOT/NUMERA.Packaging/portable/README.txt" "$STAGE/$PORTABLE_NAME/README.txt"
cp "$ROOT/NUMERA.Packaging/portable/THIRD-PARTY-NOTICES.txt" "$STAGE/$PORTABLE_NAME/THIRD-PARTY-NOTICES.txt"
rm -f "$DIST/$PORTABLE_NAME.zip"
(cd "$STAGE" && zip -q -9 -r -X "$DIST/$PORTABLE_NAME.zip" "$PORTABLE_NAME")

echo "==> 4/5 Build the optional per-user Windows installer (NSIS)"
if [ -n "${MAKENSIS:-}" ] && [ -x "${MAKENSIS}" ]; then
  MAKENSIS_BIN="$MAKENSIS"
elif command -v makensis >/dev/null 2>&1; then
  MAKENSIS_BIN="$(command -v makensis)"
else
  MAKENSIS_BIN=""
fi

if [ -n "$MAKENSIS_BIN" ]; then
  (cd "$ROOT/NUMERA.Packaging/installer" && "$MAKENSIS_BIN" -V2 NUMERA.nsi)
  if [ ! -f "$DIST/$SETUP_NAME" ]; then
    echo "ERROR: NSIS finished but $SETUP_NAME was not created." >&2
    exit 1
  fi
else
  echo "WARNING: makensis was not found. Skipping $SETUP_NAME (the portable NUMERA.exe is complete)."
fi

echo "==> 5/5 Write checksums and build manifest"
export NUMERA_SDK_VERSION="$(dotnet --version)"
python3 "$ROOT/NUMERA.Packaging/generate_release_metadata.py" "$DIST" "$VERSION"

echo
echo "Release artifacts in $DIST:"
ls -lh "$DIST"
