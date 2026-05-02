# Codex Hook Integration

This is an optional developer integration. It is not part of the normal player install path and is not included in release zips unless a future release explicitly says so.

## Phase A: Command Hook

Codex lifecycle hooks run local commands. The first integration therefore uses a small PowerShell command adapter:

```text
tools/Send-CodexHookToRusty.ps1
```

It reads Codex hook JSON from stdin, extracts `last_assistant_message`, and sends a normal popup request to the running game:

```text
POST http://127.0.0.1:17890/popup
```

If the game is closed or the JSON is missing fields, the script still exits successfully so it does not interrupt Codex.

## Codex Config

Add a Stop hook to your Codex config. Adjust the path if your checkout is somewhere else.

```toml
[features]
codex_hooks = true

[[hooks.Stop]]
[[hooks.Stop.hooks]]
type = "command"
command = "powershell -NoProfile -ExecutionPolicy Bypass -File \"E:/Steam/steamapps/common/Rusty's Retirement/here/tools/Send-CodexHookToRusty.ps1\""
timeout = 5
```

The game must be running with Rusty's External Popup loaded. Test the mod endpoint first:

```text
http://127.0.0.1:17890/popup?msg=hello
```

## Script Options

```powershell
.\tools\Send-CodexHookToRusty.ps1 `
  -Uri "http://127.0.0.1:17890/popup" `
  -Target "rusty" `
  -FallbackMessage "Codex turn completed."
```

- `Uri`: popup endpoint. Defaults to the local game mod endpoint.
- `Target`: in-game target key. Defaults to `rusty`.
- `FallbackMessage`: message used when hook stdin is empty, invalid, or missing `last_assistant_message`.

## Test

Run:

```powershell
.\tools\Test-CodexHookToRusty.ps1
```

Expected:

```text
Passed: 3
Failed: 0
```

The tests start a fake loopback HTTP endpoint and verify the posted popup JSON.

## Phase B: Bridge Service Direction

If this grows into a richer desktop-pet style integration, replace the direct script POST with a small local bridge service.

The hook command can then notify the bridge instead of the game directly:

```text
Codex Stop hook -> hook command -> local bridge -> Rusty's External Popup
```

That bridge can add behavior that does not belong in the simple hook script:

- message queueing when the game is closed;
- filtering noisy turns;
- summarizing or truncating messages;
- routing different sources to different targets;
- retrying failed deliveries;
- providing a tiny local status page.

The game mod should still keep the same popup HTTP API so Phase A scripts and Phase B bridges can share one stable target.
