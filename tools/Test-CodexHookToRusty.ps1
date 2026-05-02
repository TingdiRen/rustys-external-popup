$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$hookScript = Join-Path $root "tools\Send-CodexHookToRusty.ps1"
$powershellExe = Join-Path $PSHOME "powershell.exe"
$testsRun = 0
$testsFailed = 0

function Assert-True {
    param(
        [bool]$Condition,
        [string]$Message
    )

    if (-not $Condition) {
        throw $Message
    }
}

function Assert-Equal {
    param(
        [object]$Expected,
        [object]$Actual,
        [string]$Message
    )

    if ($Expected -ne $Actual) {
        throw "$Message Expected '$Expected', got '$Actual'."
    }
}

function Get-FreeLoopbackPort {
    $listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
    $listener.Start()
    try {
        return $listener.LocalEndpoint.Port
    } finally {
        $listener.Stop()
    }
}

function Read-HttpRequest {
    param(
        [System.Net.Sockets.TcpClient]$Client
    )

    $stream = $Client.GetStream()
    $stream.ReadTimeout = 5000
    $buffer = New-Object byte[] 4096
    $data = New-Object System.Collections.Generic.List[byte]
    $headerEnd = -1

    while ($headerEnd -lt 0) {
        $read = $stream.Read($buffer, 0, $buffer.Length)
        if ($read -le 0) {
            break
        }

        for ($i = 0; $i -lt $read; $i++) {
            $data.Add($buffer[$i])
        }

        $text = [System.Text.Encoding]::ASCII.GetString($data.ToArray())
        $headerEnd = $text.IndexOf("`r`n`r`n", [System.StringComparison]::Ordinal)
    }

    Assert-True ($headerEnd -ge 0) "HTTP request did not include a complete header."

    $rawHeader = [System.Text.Encoding]::ASCII.GetString($data.ToArray(), 0, $headerEnd + 4)
    $contentLength = 0
    foreach ($line in $rawHeader -split "`r`n") {
        if ($line -match "^Content-Length:\s*(\d+)\s*$") {
            $contentLength = [int]$Matches[1]
        }
    }

    $bodyStart = $headerEnd + 4
    while (($data.Count - $bodyStart) -lt $contentLength) {
        $read = $stream.Read($buffer, 0, $buffer.Length)
        if ($read -le 0) {
            break
        }

        for ($i = 0; $i -lt $read; $i++) {
            $data.Add($buffer[$i])
        }
    }

    Assert-True (($data.Count - $bodyStart) -ge $contentLength) "HTTP request body was shorter than Content-Length."

    $body = [System.Text.Encoding]::UTF8.GetString($data.ToArray(), $bodyStart, $contentLength)

    $response = [System.Text.Encoding]::ASCII.GetBytes("HTTP/1.1 200 OK`r`nContent-Length: 2`r`nConnection: close`r`n`r`nOK")
    $stream.Write($response, 0, $response.Length)
    $stream.Flush()

    [PSCustomObject]@{
        Header = $rawHeader
        Body = $body
    }
}

function Invoke-HookScript {
    param(
        [string]$InputJson,
        [string]$Uri,
        [string]$Target = "rusty",
        [string]$FallbackMessage = "Codex turn completed."
    )

    Assert-True (Test-Path -LiteralPath $hookScript) "Missing hook script at $hookScript"

    $psi = [System.Diagnostics.ProcessStartInfo]::new()
    $psi.FileName = $powershellExe
    $psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -File `"$hookScript`" -Uri `"$Uri`" -Target `"$Target`" -FallbackMessage `"$FallbackMessage`""
    $psi.UseShellExecute = $false
    $psi.RedirectStandardInput = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true

    $process = [System.Diagnostics.Process]::Start($psi)
    $process.StandardInput.Write($InputJson)
    $process.StandardInput.Close()

    [PSCustomObject]@{
        Process = $process
        ReadOutput = {
            param($Process)
            $stdout = $Process.StandardOutput.ReadToEnd()
            $stderr = $Process.StandardError.ReadToEnd()
            Assert-True ($Process.WaitForExit(5000)) "Hook script did not exit within 5 seconds."
            [PSCustomObject]@{
                ExitCode = $Process.ExitCode
                Stdout = $stdout.Trim()
                Stderr = $stderr.Trim()
            }
        }
    }
}

function Run-WithFakeEndpoint {
    param(
        [string]$InputJson,
        [string]$Target = "rusty",
        [string]$FallbackMessage = "Codex turn completed."
    )

    $listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
    $listener.Start()
    try {
        $port = $listener.LocalEndpoint.Port
        $invocation = Invoke-HookScript -InputJson $InputJson -Uri "http://127.0.0.1:$port/popup" -Target $Target -FallbackMessage $FallbackMessage
        $acceptTask = $listener.AcceptTcpClientAsync()

        Assert-True ($acceptTask.Wait(5000)) "Hook script did not POST to the fake endpoint."
        $client = $acceptTask.Result
        try {
            $request = Read-HttpRequest -Client $client
        } finally {
            $client.Close()
        }

        $result = & $invocation.ReadOutput $invocation.Process

        [PSCustomObject]@{
            Result = $result
            Request = $request
        }
    } finally {
        $listener.Stop()
    }
}

function Assert-HookOutput {
    param(
        [string]$Stdout
    )

    $hookResult = $Stdout | ConvertFrom-Json
    Assert-Equal $true $hookResult.continue "Hook output should allow Codex to continue."
    Assert-Equal $true $hookResult.suppressOutput "Hook output should suppress command output."
}

function Test-ForwardsLastAssistantMessage {
    $payload = '{"last_assistant_message":"hello from codex","turn_id":"turn-123"}'
    $run = Run-WithFakeEndpoint -InputJson $payload -Target "rusty"
    Assert-Equal 0 $run.Result.ExitCode "Hook script should exit successfully."
    Assert-HookOutput -Stdout $run.Result.Stdout

    Assert-True ($run.Request.Header.StartsWith("POST /popup ")) "Hook script should send POST /popup."
    $body = $run.Request.Body | ConvertFrom-Json
    Assert-Equal "hello from codex" $body.message "Popup message should come from last_assistant_message."
    Assert-Equal "rusty" $body.target "Popup target should use the script target argument."
    Assert-Equal "turn-123" $body.id "Popup id should come from turn_id."
    Assert-Equal "info" $body.level "Popup level should be info."
}

function Test-UsesFallbackForInvalidJson {
    $run = Run-WithFakeEndpoint -InputJson "not-json" -Target "haiku" -FallbackMessage "fallback alert"
    Assert-Equal 0 $run.Result.ExitCode "Hook script should exit successfully for invalid JSON."
    Assert-HookOutput -Stdout $run.Result.Stdout

    $body = $run.Request.Body | ConvertFrom-Json
    Assert-Equal "fallback alert" $body.message "Invalid hook JSON should use fallback message."
    Assert-Equal "haiku" $body.target "Fallback request should still include target."
}

function Test-UnreachableEndpointStillSucceeds {
    $port = Get-FreeLoopbackPort
    $invocation = Invoke-HookScript -InputJson '{"last_assistant_message":"ignored","turn_id":"turn-404"}' -Uri "http://127.0.0.1:$port/popup"
    $result = & $invocation.ReadOutput $invocation.Process

    Assert-Equal 0 $result.ExitCode "Hook script should not fail when the game endpoint is unavailable."
    Assert-HookOutput -Stdout $result.Stdout
}

function Run-Test {
    param(
        [string]$Name,
        [scriptblock]$Body
    )

    $script:testsRun++
    try {
        & $Body
        Write-Host "[PASS] $Name"
    } catch {
        $script:testsFailed++
        Write-Host "[FAIL] $Name"
        Write-Host $_.Exception.Message
    }
}

Run-Test "Forwards last assistant message" { Test-ForwardsLastAssistantMessage }
Run-Test "Uses fallback for invalid JSON" { Test-UsesFallbackForInvalidJson }
Run-Test "Unreachable endpoint still succeeds" { Test-UnreachableEndpointStillSucceeds }

Write-Host "Passed: $($testsRun - $testsFailed)"
Write-Host "Failed: $testsFailed"

if ($testsFailed -ne 0) {
    exit 1
}

