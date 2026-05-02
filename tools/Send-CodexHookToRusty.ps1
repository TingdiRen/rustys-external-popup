param(
    [string]$Uri = "http://127.0.0.1:17890/popup",
    [string]$Target = "rusty",
    [string]$FallbackMessage = "Codex turn completed."
)

$ErrorActionPreference = "SilentlyContinue"

function Complete-CodexHook {
    Write-Output '{"continue":true,"suppressOutput":true}'
}

try {
    $raw = [Console]::In.ReadToEnd()
    $payload = $null

    if (-not [string]::IsNullOrWhiteSpace($raw)) {
        try {
            $payload = $raw | ConvertFrom-Json -ErrorAction Stop
        } catch {
            $payload = $null
        }
    }

    $message = $null
    $id = $null

    if ($payload -ne $null) {
        $message = [string]$payload.last_assistant_message
        $id = [string]$payload.turn_id
    }

    if ([string]::IsNullOrWhiteSpace($message)) {
        $message = $FallbackMessage
    }

    $bodyObject = @{
        message = $message
        target = $Target
        id = $id
        level = "info"
    }

    $body = $bodyObject | ConvertTo-Json -Compress
    Invoke-RestMethod -Uri $Uri -Method Post -ContentType "application/json" -Body $body -TimeoutSec 2 | Out-Null
} catch {
    # Codex should not fail a turn just because the game is closed.
}

Complete-CodexHook
