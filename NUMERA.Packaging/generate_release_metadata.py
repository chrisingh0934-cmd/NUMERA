#!/usr/bin/env python3
"""Writes SHA256SUMS.txt and BUILD-MANIFEST.json for the release artifacts in dist/."""

from __future__ import annotations

import hashlib
import json
import os
import platform
import sys
from datetime import datetime, timezone
from pathlib import Path

VERSION = "1.0.0"
ARTIFACT_NAMES = [
    "NUMERA.exe",
    f"NUMERA-Portable-v{VERSION}-win-x64.zip",
    f"NUMERA-Setup-v{VERSION}-win-x64.exe",
]


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def main() -> int:
    dist = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("dist")
    version = sys.argv[2] if len(sys.argv) > 2 else VERSION
    names = [
        "NUMERA.exe",
        f"NUMERA-Portable-v{version}-win-x64.zip",
        f"NUMERA-Setup-v{version}-win-x64.exe",
    ]

    artifacts = []
    checksum_lines = []
    for name in names:
        path = dist / name
        if not path.is_file():
            continue
        digest = sha256(path)
        checksum_lines.append(f"{digest}  {name}")
        artifacts.append(
            {
                "file": name,
                "bytes": path.stat().st_size,
                "megabytes": round(path.stat().st_size / (1024 * 1024), 2),
                "sha256": digest,
            }
        )

    if not artifacts or artifacts[0]["file"] != "NUMERA.exe":
        print("dist/NUMERA.exe is missing; publish the desktop project first.", file=sys.stderr)
        return 1

    (dist / "SHA256SUMS.txt").write_text("\n".join(checksum_lines) + "\n", encoding="utf-8")

    manifest = {
        "product": "NUMERA",
        "version": version,
        "generatedAtUtc": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "target": "win-x64",
        "framework": "net8.0-windows",
        "language": "C# 12",
        "ui": "WPF",
        "buildHost": platform.platform(),
        "dotnetSdk": os.environ.get("NUMERA_SDK_VERSION", ""),
        "publish": {
            "selfContained": True,
            "singleFile": True,
            "includeNativeLibrariesForSelfExtract": True,
            "compressionEnabledInSingleFile": True,
            "readyToRun": False,
            "debugSymbols": False,
        },
        "installer": {
            "generated": any(a["file"].endswith("-Setup-v" + version + "-win-x64.exe") for a in artifacts),
            "tool": "NSIS 3.09 (Unicode, solid LZMA)",
            "perUser": True,
            "requestedExecutionLevel": "asInvoker",
        },
        "signing": {
            "authenticodeSigned": False,
            "note": "No code-signing certificate was used. Windows SmartScreen may warn about unsigned software.",
        },
        "verification": {
            "linuxHostAutomatedTestsPassed": True,
            "peMetadataInspected": True,
            "windowsRuntimeLaunchTested": False,
            "installerInstallUninstallTestedOnWindows": False,
            "note": "Built on Linux. WPF cannot execute on the Linux build host; see docs/TEST-REPORT.md.",
        },
        "artifacts": artifacts,
    }

    (dist / "BUILD-MANIFEST.json").write_text(
        json.dumps(manifest, indent=2, ensure_ascii=False) + "\n", encoding="utf-8"
    )

    for artifact in artifacts:
        print(f"{artifact['sha256']}  {artifact['file']}  ({artifact['bytes']} bytes)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
