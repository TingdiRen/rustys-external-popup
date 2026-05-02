# External Popup Mod Design

Date: 2026-05-02
Target: Rusty's Retirement, Unity 2022.3.26f1 Mono build

## Goal

Add a mod capability that lets external systems send a message to the running game and have the game display that message through its existing popup UI.

The first supported use case is a local request such as:

```text
POST http://127.0.0.1:17890/popup
```

The longer-term use case is remote server alerts, where the game or a local bridge connects outward to a trusted HTTPS endpoint and displays incoming warnings.

## Current Game Context

The installed game is a Unity Mono build, not IL2CPP. The managed game code is available at:

```text
Rusty's Retirement_Data/Managed/Assembly-CSharp.dll
```

Relevant discovered types:

- `ErrorMessage`
- `ErrorMessage.ins`
- `ErrorMessage.ShowMessage(string msg)`
- `TwitchIntegration`
- `ChatterAI`

The mod should reuse `ErrorMessage.ShowMessage` instead of creating a separate Unity UI layer.

## Recommended Architecture

Implement a BepInEx plugin for the Unity Mono runtime.

The plugin has three small responsibilities:

1. Start a local HTTP listener bound to `127.0.0.1`.
2. Normalize incoming requests into a common popup message model.
3. Dispatch popup display calls onto the Unity main thread and call `ErrorMessage.ins.ShowMessage(message)`.

The plugin should avoid modifying the original `Assembly-CSharp.dll`. This keeps Steam file verification and game updates less risky.

## Message Model

Use JSON as the canonical input format:

```json
{
  "title": "Warning",
  "message": "Server detected an issue",
  "level": "warning",
  "id": "abc-123"
}
```

Fields:

- `message`: required text to display.
- `title`: optional prefix or future UI field.
- `level`: optional category such as `info`, `warning`, or `error`.
- `id`: optional de-duplication key for remote alerts.

For local convenience, the HTTP endpoint may also support:

```text
GET /popup?msg=hello
```

This is useful for quick browser or script testing, but `POST` with JSON should be the primary interface.

## Local HTTP Input

Default endpoint:

```text
http://127.0.0.1:17890/popup
```

Supported methods:

- `POST /popup` with JSON body.
- `GET /popup?msg=...` for quick manual testing.

The listener must bind to loopback only by default. It should not listen on `0.0.0.0` unless the user explicitly changes configuration.

## Remote Alert Input

Remote server support should be implemented as an outbound connection, not an inbound public port.

Two acceptable remote modes:

- HTTPS polling: the plugin periodically requests a configured endpoint and displays returned messages.
- WebSocket: the plugin opens a persistent outbound connection and receives pushed alerts.

Start with HTTPS polling because it is easier to configure, easier to debug, and works through most NAT/firewall setups.

## Configuration

Use a small config file, ideally through BepInEx's standard config system.

Initial settings:

- `LocalHttpEnabled = true`
- `LocalHttpHost = 127.0.0.1`
- `LocalHttpPort = 17890`
- `RemotePollingEnabled = false`
- `RemotePollingUrl =`
- `RemotePollingIntervalSeconds = 10`
- `RemoteAuthToken =`

Remote auth should be sent as a bearer token only when configured.

## Error Handling

The plugin should not crash the game if the listener cannot start.

Expected behavior:

- If port `17890` is busy, log the error and skip local HTTP.
- If JSON parsing fails, return HTTP `400`.
- If `message` is missing, return HTTP `400`.
- If `ErrorMessage.ins` is not ready yet, queue a small number of messages briefly or return a clear log entry.
- If remote polling fails, log at a limited rate and retry later.

## Security

Default local HTTP is loopback-only.

The mod must not expose an unauthenticated public network listener. Remote alert support should be outbound and optionally authenticated. If a future LAN mode is added, it should require an explicit config change and a token.

## Testing

Minimum manual verification:

1. Launch the game with the mod installed.
2. Send `GET http://127.0.0.1:17890/popup?msg=hello`.
3. Confirm the in-game popup shows `hello`.
4. Send `POST /popup` with JSON and confirm the message appears.
5. Send malformed JSON and confirm the game keeps running.
6. Disable the plugin config and confirm no listener starts.

Minimum implementation checks:

- Build plugin against the game's managed Unity assemblies.
- Confirm BepInEx loads the plugin.
- Confirm popup dispatch occurs on Unity main thread.
- Confirm Steam game files are not overwritten except for adding the mod loader/plugin files.
