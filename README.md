# Rusty's External Popup

A small BepInEx 5 mod for Rusty's Retirement that lets external tools show a speech bubble above an in-game character.

The mod is meant for alerts from local scripts, monitoring tools, or remote servers. It exposes a loopback HTTP endpoint by default and can optionally poll a remote HTTPS endpoint.

This repository does not include Rusty's Retirement game binaries, game assets, Steam files, or paid game content.

## Features

- Show external messages as in-world character speech bubbles.
- Local loopback HTTP endpoint at `http://127.0.0.1:17890/popup`.
- Optional remote alert polling from an HTTPS endpoint.
- Duplicate suppression with message `id` values.
- Long-message wrapping, truncation, and bubble-frame resizing.
- Optional target selection for known NPC keys such as `rusty`, `haiku`, `forbic`, `pinion`, `echo`, and `slate`.

## Download

For normal players, use the full install package from GitHub Releases:

```text
RustysExternalPopup-v0.1.0-full.zip
```

That package includes the BepInEx loader files needed to run the mod, so players do not need to install BepInEx separately.

## Install

1. Close Rusty's Retirement.
2. Download `RustysExternalPopup-v0.1.0-full.zip` from the release page.
3. Extract the zip into the game folder, next to `Rusty's Retirement.exe`.
4. Start the game.
5. Open this URL in a browser:

```text
http://127.0.0.1:17890/popup?msg=hello
```

If the mod loaded correctly, a speech bubble should appear above an in-game character.

Expected folder layout after extracting:

```text
Rusty's Retirement/
  Rusty's Retirement.exe
  winhttp.dll
  doorstop_config.ini
  .doorstop_version
  BepInEx/
    core/
    plugins/
      RustysExternalPopup/
        RustysExternalPopup.dll
```

If you already have BepInEx 5 installed, you can instead copy only:

```text
BepInEx/plugins/RustysExternalPopup/RustysExternalPopup.dll
```

## Local HTTP API

The local endpoint listens only on `127.0.0.1` by default.

Quick GET test:

```text
http://127.0.0.1:17890/popup?msg=hello
```

POST JSON:

```powershell
Invoke-RestMethod `
  -Uri 'http://127.0.0.1:17890/popup' `
  -Method Post `
  -ContentType 'application/json' `
  -Body '{"message":"hello Rusty","target":"rusty"}'
```

JSON fields:

| Field | Required | Description |
| --- | --- | --- |
| `message` | Yes | Text to show in the speech bubble. |
| `title` | No | Optional title used by the fallback game message UI. |
| `target` | No | Character target such as `rusty`, `haiku`, `forbic`, `pinion`, `echo`, or `slate`. |
| `id` | No | Duplicate key. Repeated non-empty IDs are ignored by remote polling. |
| `level` | No | Reserved for alert severity metadata. |

## Remote Polling

After launching the game once, BepInEx creates:

```text
BepInEx/config/local.rustysretirement.externalpopup.cfg
```

Enable remote polling there:

```ini
[Remote Polling]
Enabled = true
Url = https://your-server.example/alerts
IntervalSeconds = 10
AuthToken = optional-token
```

The remote endpoint may return one message:

```json
{"message":"remote hello","id":"alert-1"}
```

or an array:

```json
[
  {"message":"first alert","id":"alert-1"},
  {"message":"second alert","id":"alert-2"}
]
```

Keep the local listener on `127.0.0.1` unless you know you want LAN exposure. For remote alerts, prefer HTTPS polling over exposing the local listener to the network.

## Build From Source

Requirements:

- Windows
- Rusty's Retirement copied into the repository root for local compile references
- BepInEx 5 installed into the local game copy
- .NET Framework C# compiler at `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`

Install BepInEx into the local copy:

```powershell
.\tools\Install-BepInEx.ps1
```

Build and run tests:

```powershell
.\tools\Build-RustysExternalPopup.ps1
```

Create the full release zip:

```powershell
.\tools\Package-RustysExternalPopup.ps1
```

The release zip is written to `dist/`.

## Legal

Rusty's Retirement is property of its respective owners. This project is an unofficial mod and is not affiliated with or endorsed by the game's developer or publisher.

BepInEx is an open-source Unity mod loader and is included only in full install packages. See `THIRD_PARTY_NOTICES.md` for details.
