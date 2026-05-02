Rusty's External Popup - Full Install Package

Install

1. Close Rusty's Retirement.
2. Extract this zip into the Rusty's Retirement game folder, next to:

   Rusty's Retirement.exe

3. Start the game.
4. Test the mod by opening this URL in a browser:

   http://127.0.0.1:17890/popup?msg=hello

If the mod loaded correctly, a speech bubble should appear above an in-game character.

What This Package Contains

- BepInEx 5 loader files needed to load Unity mods.
- Rusty's External Popup plugin.
- No game executable, game data, Steam files, or paid game content.

Expected Folder Layout After Extracting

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

Local Popup Endpoint

GET:

  http://127.0.0.1:17890/popup?msg=hello

POST JSON:

  http://127.0.0.1:17890/popup

Example body:

  {"message":"hello Rusty","target":"rusty"}

Remote Alerts

After launching the game once, the mod creates:

  BepInEx/config/local.rustysretirement.externalpopup.cfg

Edit the [Remote Polling] section there if you want the game to poll an external server for alerts.

Included Third-Party Component

BepInEx is an open-source Unity mod loader. The BepInEx project is licensed under LGPL-2.1.

Project:

  https://github.com/BepInEx/BepInEx

License:

  https://github.com/BepInEx/BepInEx/blob/master/LICENSE

