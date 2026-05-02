$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$testOut = Join-Path $root "mod-src\RustysExternalPopup.Tests\TestRunner.exe"
$pluginOutDir = Join-Path $root "BepInEx\plugins\RustysExternalPopup"
$pluginOut = Join-Path $pluginOutDir "RustysExternalPopup.dll"

if (!(Test-Path $csc)) {
    throw "Could not find csc.exe at $csc"
}

$coreSources = @(
    "mod-src\RustysExternalPopup\Core\PopupMessage.cs",
    "mod-src\RustysExternalPopup\Core\MessageParser.cs",
    "mod-src\RustysExternalPopup\Core\LocalHttpServer.cs",
    "mod-src\RustysExternalPopup\Core\DeduplicationCache.cs",
    "mod-src\RustysExternalPopup\Core\RemotePollingClient.cs",
    "mod-src\RustysExternalPopup\Core\SpeechBubbleLayout.cs"
) | ForEach-Object { Join-Path $root $_ }

$testSources = @(
    (Join-Path $root "mod-src\RustysExternalPopup.Tests\TestRunner.cs")
) + $coreSources

Write-Host "Compiling test runner"
& $csc /nologo /target:exe /out:$testOut /r:System.Runtime.Serialization.dll $testSources
if ($LASTEXITCODE -ne 0) {
    throw "Test runner compilation failed."
}

Write-Host "Running tests"
& $testOut
if ($LASTEXITCODE -ne 0) {
    throw "Tests failed."
}

$bepInEx = Join-Path $root "BepInEx\core\BepInEx.dll"
$netstandard = Join-Path $root "Rusty's Retirement_Data\Managed\netstandard.dll"
$unityEngine = Join-Path $root "Rusty's Retirement_Data\Managed\UnityEngine.dll"
$unityCore = Join-Path $root "Rusty's Retirement_Data\Managed\UnityEngine.CoreModule.dll"
$unityText = Join-Path $root "Rusty's Retirement_Data\Managed\UnityEngine.TextRenderingModule.dll"
$assemblyCSharp = Join-Path $root "Rusty's Retirement_Data\Managed\Assembly-CSharp.dll"

foreach ($required in @($bepInEx, $netstandard, $unityEngine, $unityCore, $unityText, $assemblyCSharp)) {
    if (!(Test-Path $required)) {
        throw "Missing required reference: $required"
    }
}

New-Item -ItemType Directory -Force $pluginOutDir | Out-Null

$pluginSources = @(
    (Join-Path $root "mod-src\RustysExternalPopup\RustysExternalPopupPlugin.cs"),
    (Join-Path $root "mod-src\RustysExternalPopup\SpeechBubblePresenter.cs")
) + $coreSources

Write-Host "Compiling plugin"
& $csc /nologo /target:library /out:$pluginOut /r:System.Runtime.Serialization.dll /r:$bepInEx /r:$netstandard /r:$unityEngine /r:$unityCore /r:$unityText /r:$assemblyCSharp $pluginSources
if ($LASTEXITCODE -ne 0) {
    throw "Plugin compilation failed."
}

Write-Host "Plugin built at $pluginOut"
