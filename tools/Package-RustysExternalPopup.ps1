param(
    [string]$Version = "0.1.0",
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root "dist"
$stageName = "RustysExternalPopup-v$Version-full"
$stage = Join-Path $dist $stageName
$zip = Join-Path $dist ($stageName + ".zip")
$shaFile = $zip + ".sha256.txt"

function Assert-ChildPath {
    param(
        [string]$Parent,
        [string]$Child
    )

    $parentResolved = (Resolve-Path -LiteralPath $Parent).Path
    $childResolved = (Resolve-Path -LiteralPath $Child).Path

    if (-not $childResolved.StartsWith($parentResolved, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to operate outside $parentResolved`: $childResolved"
    }
}

function Copy-RequiredItem {
    param(
        [string]$Source,
        [string]$Destination
    )

    if (-not (Test-Path -LiteralPath $Source)) {
        throw "Missing required release input: $Source"
    }

    Copy-Item -LiteralPath $Source -Destination $Destination -Recurse -Force
}

if (-not $SkipBuild) {
    & (Join-Path $root "tools\Build-RustysExternalPopup.ps1")
}

New-Item -ItemType Directory -Force -Path $dist | Out-Null

if (Test-Path -LiteralPath $stage) {
    Assert-ChildPath -Parent $dist -Child $stage
    Remove-Item -LiteralPath $stage -Recurse -Force
}

if (Test-Path -LiteralPath $zip) {
    Assert-ChildPath -Parent $dist -Child $zip
    Remove-Item -LiteralPath $zip -Force
}

if (Test-Path -LiteralPath $shaFile) {
    Assert-ChildPath -Parent $dist -Child $shaFile
    Remove-Item -LiteralPath $shaFile -Force
}

New-Item -ItemType Directory -Force -Path $stage | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $stage "BepInEx\plugins\RustysExternalPopup") | Out-Null

Copy-RequiredItem -Source (Join-Path $root ".doorstop_version") -Destination $stage
Copy-RequiredItem -Source (Join-Path $root "doorstop_config.ini") -Destination $stage
Copy-RequiredItem -Source (Join-Path $root "winhttp.dll") -Destination $stage
Copy-RequiredItem -Source (Join-Path $root "BepInEx\core") -Destination (Join-Path $stage "BepInEx")
Copy-RequiredItem -Source (Join-Path $root "BepInEx\plugins\RustysExternalPopup\RustysExternalPopup.dll") -Destination (Join-Path $stage "BepInEx\plugins\RustysExternalPopup")
Copy-RequiredItem -Source (Join-Path $root "mods\RustysExternalPopup\README_FULL_RELEASE.txt") -Destination (Join-Path $stage "README.txt")
Copy-RequiredItem -Source (Join-Path $root "LICENSE") -Destination (Join-Path $stage "LICENSE.txt")
Copy-RequiredItem -Source (Join-Path $root "THIRD_PARTY_NOTICES.md") -Destination (Join-Path $stage "THIRD_PARTY_NOTICES.txt")

try {
    Invoke-WebRequest -Uri "https://raw.githubusercontent.com/BepInEx/BepInEx/master/LICENSE" -OutFile (Join-Path $stage "BEPINEX_LICENSE.txt") -UseBasicParsing -TimeoutSec 20
} catch {
    "BepInEx license: https://github.com/BepInEx/BepInEx/blob/master/LICENSE" | Set-Content -LiteralPath (Join-Path $stage "BEPINEX_LICENSE.txt") -Encoding ASCII
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $false)

$archive = [System.IO.Compression.ZipFile]::OpenRead($zip)
try {
    $blocked = $archive.Entries | Where-Object {
        $_.FullName -match "(^|[\\/])(Rusty's Retirement\.exe|RustyLauncher\.exe|UnityPlayer\.dll|UnityCrashHandler64\.exe|Rusty's Retirement_Data[\\/]|MonoBleedingEdge[\\/]|steam_api)"
    }

    if ($blocked) {
        $blockedNames = ($blocked | ForEach-Object { $_.FullName }) -join ", "
        throw "Release zip contains blocked game payload files: $blockedNames"
    }
} finally {
    $archive.Dispose()
}

$hash = Get-FileHash -Algorithm SHA256 -LiteralPath $zip
($hash.Hash + "  " + (Split-Path -Leaf $zip)) | Set-Content -LiteralPath $shaFile -Encoding ASCII

Write-Host "Created $zip"
Write-Host "Created $shaFile"
Write-Host "SHA256 $($hash.Hash)"
Write-Host "No game payload files found in zip."
