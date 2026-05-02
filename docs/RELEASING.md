# Releasing

This project publishes two things:

- The GitHub repository source code.
- A full install zip that contains the BepInEx loader files plus `RustysExternalPopup.dll`.

The release zip must not contain game binaries, game assets, Steam files, or paid game content.

## Prepare

Run:

```powershell
.\tools\Package-RustysExternalPopup.ps1
```

The script builds the test runner, runs tests, builds the plugin, creates the full install zip, writes a SHA256 file, and rejects the zip if game payload files are found.

Expected output:

```text
Passed: 15
Failed: 0
Created E:\...\dist\RustysExternalPopup-v0.1.0-full.zip
No game payload files found in zip.
```

## Create Repository

If this is a new repository:

```powershell
& 'C:\Program Files\GitHub CLI\gh.exe' repo create rustys-external-popup --public --source . --remote origin --push
```

If the repository already exists, set the remote and push:

```powershell
git remote add origin git@github.com:TingdiRen/rustys-external-popup.git
git push -u origin main
```

## Create Release

```powershell
& 'C:\Program Files\GitHub CLI\gh.exe' release create v0.1.0 `
  .\dist\RustysExternalPopup-v0.1.0-full.zip `
  .\dist\RustysExternalPopup-v0.1.0-full.zip.sha256.txt `
  --title "Rusty's External Popup v0.1.0" `
  --notes-file .\docs\releases\v0.1.0.md
```

## Verify Release

After publishing, check that:

- The release page shows the full install zip.
- The zip asset downloads correctly.
- The release notes mention that the package includes BepInEx and no game files.
- The repository page renders `README.md`.

