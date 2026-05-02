param(
    [string]$Version = "5.4.23.4"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$assetName = "BepInEx_win_x64_$Version.zip"
$url = "https://github.com/BepInEx/BepInEx/releases/download/v$Version/$assetName"
$tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("rustys-bepinex-" + [System.Guid]::NewGuid().ToString("N"))
$zipPath = Join-Path $tempDir $assetName
$extractDir = Join-Path $tempDir "extract"

New-Item -ItemType Directory -Force $tempDir | Out-Null
New-Item -ItemType Directory -Force $extractDir | Out-Null

Write-Host "Downloading $url"
Invoke-WebRequest -Uri $url -OutFile $zipPath

Write-Host "Extracting BepInEx $Version"
Expand-Archive -LiteralPath $zipPath -DestinationPath $extractDir -Force

Write-Host "Installing into $root"
Copy-Item -Path (Join-Path $extractDir "*") -Destination $root -Recurse -Force

Remove-Item -LiteralPath $tempDir -Recurse -Force

Write-Host "BepInEx installed. Launch the game once to let BepInEx generate its config files."
