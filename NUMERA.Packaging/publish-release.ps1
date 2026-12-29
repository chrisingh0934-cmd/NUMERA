#requires -Version 5.1
<#
.SYNOPSIS
Builds the NUMERA 1.0.1 release artifacts on Windows (PowerShell 5.1 or PowerShell 7+).

.DESCRIPTION
Runs the automated tests, publishes the self-contained single-file win-x64 executable, creates the
portable ZIP, builds the per-user NSIS installer when makensis is available, and writes SHA-256
checksums plus a build manifest into dist/.
#>
[CmdletBinding()]
param(
    [string]$Version = "1.0.1",
    [string]$MakeNsisPath = ""
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
Set-Location $Root

$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$env:DOTNET_NOLOGO = "1"

function Invoke-Native {
    param(
        [Parameter(Mandatory = $true)][string]$FilePath,
        [Parameter(Mandatory = $true)][string[]]$Arguments
    )

    & $FilePath @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$FilePath failed with exit code $LASTEXITCODE"
    }
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw "The .NET 8 SDK is required. Install it from https://dotnet.microsoft.com/download/dotnet/8.0 and reopen the terminal."
}

$Dist = Join-Path $Root "dist"
$PublishDir = Join-Path $Root "artifacts\publish\win-x64"
$PortableName = "NUMERA-Portable-v$Version-win-x64"
$SetupName = "NUMERA-Setup-v$Version-win-x64.exe"
$ZipPath = Join-Path $Dist "$PortableName.zip"

New-Item -ItemType Directory -Path $Dist -Force | Out-Null
foreach ($old in @("NUMERA.exe", "$PortableName.zip", $SetupName, "SHA256SUMS.txt", "BUILD-MANIFEST.json")) {
    $candidate = Join-Path $Dist $old
    if (Test-Path $candidate) { Remove-Item $candidate -Force }
}

Write-Host "==> 1/5 Run the automated test suite"
Invoke-Native "dotnet" @("test", "NUMERA.Tests\NUMERA.Tests.csproj", "-c", "Release", "--nologo", "-v", "minimal")

Write-Host "==> 2/5 Publish the self-contained single-file win-x64 executable"
if (Test-Path $PublishDir) { Remove-Item $PublishDir -Recurse -Force }
Invoke-Native "dotnet" @(
    "publish", "NUMERA.Desktop\NUMERA.Desktop.csproj",
    "-c", "Release", "-r", "win-x64", "--self-contained", "true",
    "-o", $PublishDir,
    "-p:PublishSingleFile=true",
    "-p:IncludeNativeLibrariesForSelfExtract=true",
    "-p:EnableCompressionInSingleFile=true",
    "-p:DebugType=None",
    "-p:DebugSymbols=false",
    "--nologo", "-v", "minimal"
)

$publishedFiles = @(Get-ChildItem -Path $PublishDir -File)
if ($publishedFiles.Count -ne 1 -or $publishedFiles[0].Name -ne "NUMERA.exe") {
    throw "Expected exactly one publish file (NUMERA.exe) in $PublishDir."
}

Copy-Item (Join-Path $PublishDir "NUMERA.exe") (Join-Path $Dist "NUMERA.exe") -Force

Write-Host "==> 3/5 Create the portable ZIP"
$Stage = Join-Path ([System.IO.Path]::GetTempPath()) ("numera-stage-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path (Join-Path $Stage $PortableName) -Force | Out-Null
try {
    Copy-Item (Join-Path $Dist "NUMERA.exe") (Join-Path $Stage "$PortableName\NUMERA.exe") -Force
    Copy-Item (Join-Path $Root "NUMERA.Packaging\portable\README.txt") (Join-Path $Stage "$PortableName\README.txt") -Force
    Copy-Item (Join-Path $Root "NUMERA.Packaging\portable\THIRD-PARTY-NOTICES.txt") (Join-Path $Stage "$PortableName\THIRD-PARTY-NOTICES.txt") -Force

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory(
        $Stage,
        $ZipPath,
        [System.IO.Compression.CompressionLevel]::Optimal,
        $false
    )
}
finally {
    if (Test-Path $Stage) { Remove-Item $Stage -Recurse -Force }
}

Write-Host "==> 4/5 Build the optional per-user Windows installer (NSIS)"
$nsis = $null
if ($MakeNsisPath -and (Test-Path $MakeNsisPath)) {
    $nsis = $MakeNsisPath
}
elseif (Get-Command makensis -ErrorAction SilentlyContinue) {
    $nsis = (Get-Command makensis).Source
}

if ($nsis) {
    Push-Location (Join-Path $Root "NUMERA.Packaging\installer")
    try {
        Invoke-Native $nsis @("-V2", "NUMERA.nsi")
    }
    finally {
        Pop-Location
    }

    if (-not (Test-Path (Join-Path $Dist $SetupName))) {
        throw "NSIS finished but $SetupName was not created."
    }
}
else {
    Write-Warning "makensis was not found. Skipping $SetupName. Install NSIS 3.x or pass -MakeNsisPath."
}

Write-Host "==> 5/5 Write checksums and build manifest"
$names = @("NUMERA.exe", "$PortableName.zip", $SetupName)
$artifacts = @()
$checksumLines = @()
foreach ($name in $names) {
    $path = Join-Path $Dist $name
    if (-not (Test-Path $path)) { continue }

    $file = Get-Item $path
    $hash = (Get-FileHash -Path $path -Algorithm SHA256).Hash.ToLowerInvariant()
    $checksumLines += "$hash  $name"
    $artifacts += [ordered]@{
        file    = $name
        bytes   = $file.Length
        megabytes = [Math]::Round($file.Length / 1MB, 2)
        sha256  = $hash
    }
}

Set-Content -Path (Join-Path $Dist "SHA256SUMS.txt") -Value $checksumLines -Encoding ASCII

$sdkVersion = (& dotnet --version | Out-String).Trim()
$manifest = [ordered]@{
    product       = "NUMERA"
    version       = $Version
    generatedAtUtc = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    target        = "win-x64"
    framework     = "net8.0-windows"
    language      = "C# 12"
    ui            = "WPF"
    buildHost     = [System.Environment]::OSVersion.VersionString
    dotnetSdk     = $sdkVersion
    publish       = [ordered]@{
        selfContained                       = $true
        singleFile                          = $true
        includeNativeLibrariesForSelfExtract = $true
        compressionEnabledInSingleFile      = $true
        readyToRun                          = $false
        debugSymbols                        = $false
    }
    installer     = [ordered]@{
        generated             = [bool]($artifacts | Where-Object { $_.file -eq $SetupName })
        tool                  = "NSIS 3.x (Unicode, solid LZMA)"
        perUser               = $true
        requestedExecutionLevel = "asInvoker"
    }
    signing       = [ordered]@{
        authenticodeSigned = $false
        note               = "No code-signing certificate was used. Windows SmartScreen may warn about unsigned software."
    }
    verification  = [ordered]@{
        windowsRuntimeLaunchTested               = $false
        installerInstallUninstallTestedOnWindows = $false
        note                                     = "Check docs/TEST-REPORT.md and run the manual checklist in docs/BUILD.md on Windows 11 before publishing a verified release."
    }
    artifacts     = $artifacts
}

$manifest | ConvertTo-Json -Depth 8 | Set-Content -Path (Join-Path $Dist "BUILD-MANIFEST.json") -Encoding UTF8

Write-Host ""
Write-Host "Release artifacts in $Dist :"
Get-ChildItem -Path $Dist | Format-Table Name, Length -AutoSize
