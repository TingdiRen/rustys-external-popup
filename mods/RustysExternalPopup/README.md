# Rusty's External Popup

This mod lets external tools ask Rusty's Retirement to show an in-game popup above a character. It falls back to the game's existing `ErrorMessage` UI if no character can be found yet.

## Install

From the copied game folder:

```powershell
.\tools\Install-BepInEx.ps1
.\tools\Build-RustysExternalPopup.ps1
```

The built plugin is installed at:

```text
BepInEx\plugins\RustysExternalPopup\RustysExternalPopup.dll
```

## Local Popup Endpoint

By default the mod listens only on loopback:

```text
http://127.0.0.1:17890/popup
```

Quick browser test:

```text
http://127.0.0.1:17890/popup?msg=hello
```

PowerShell POST test:

```powershell
Invoke-RestMethod `
  -Uri 'http://127.0.0.1:17890/popup' `
  -Method Post `
  -ContentType 'application/json' `
  -Body '{"title":"Warning","message":"Server detected an issue","level":"warning","id":"abc-123"}'
```

Optional `target` can select a chatter name or known NPC key such as `rusty`, `haiku`, `forbic`, `pinion`, `echo`, or `slate`:

```powershell
Invoke-RestMethod `
  -Uri 'http://127.0.0.1:17890/popup' `
  -Method Post `
  -ContentType 'application/json' `
  -Body '{"message":"hello Rusty","target":"rusty"}'
```

## Remote Polling

After launching the game once, BepInEx creates:

```text
BepInEx\config\local.rustysretirement.externalpopup.cfg
```

Set remote polling there:

```ini
[Remote Polling]
Enabled = true
Url = https://your-server.example/alerts
IntervalSeconds = 10
AuthToken = optional-token

[Speech Bubble]
Seconds = 6
VerticalOffset = 1.6
```

The remote endpoint may return either one message:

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

Messages with the same non-empty `id` are shown only once while the cache remembers that id.

## Safety

The local listener defaults to `127.0.0.1`. Do not change it to `0.0.0.0` unless you also put the game behind a trusted network boundary.
