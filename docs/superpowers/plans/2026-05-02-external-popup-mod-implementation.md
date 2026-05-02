# External Popup Mod Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build and install a BepInEx Mono plugin that lets local or remote systems ask Rusty's Retirement to show an in-game popup.

**Architecture:** Keep the mod as an add-on instead of patching `Assembly-CSharp.dll`. Put request parsing, JSON handling, duplicate detection, and HTTP server logic in pure C# classes with console tests; keep the BepInEx plugin layer thin and responsible for config, lifecycle, queue draining, and calling `ErrorMessage.ins.ShowMessage(...)` on the Unity main thread.

**Tech Stack:** Unity 2022.3 Mono, BepInEx 5 x64, Windows .NET Framework `csc.exe`, PowerShell build/install scripts, plain C# console test runner.

---

## File Structure

- Create `tools/Install-BepInEx.ps1`: downloads and installs BepInEx 5 x64 into the `here` game copy.
- Create `tools/Build-RustysExternalPopup.ps1`: compiles tests and plugin using Windows `csc.exe`.
- Create `mod-src/RustysExternalPopup/Core/PopupMessage.cs`: canonical message model.
- Create `mod-src/RustysExternalPopup/Core/MessageParser.cs`: JSON and query parsing.
- Create `mod-src/RustysExternalPopup/Core/LocalHttpServer.cs`: loopback-only minimal HTTP server built on `TcpListener`.
- Create `mod-src/RustysExternalPopup/Core/RemotePollingClient.cs`: optional outbound HTTPS polling client.
- Create `mod-src/RustysExternalPopup/Core/DeduplicationCache.cs`: id-based duplicate suppression for remote alerts.
- Create `mod-src/RustysExternalPopup/RustysExternalPopupPlugin.cs`: BepInEx plugin entry point.
- Create `mod-src/RustysExternalPopup.Tests/TestRunner.cs`: dependency-light console test runner.
- Create `mods/RustysExternalPopup/README.md`: usage examples and config notes.

### Task 1: Repository Bootstrap

**Files:**
- Modify: `.gitignore`
- Create: `docs/superpowers/plans/2026-05-02-external-popup-mod-implementation.md`

- [ ] Verify git repository exists in the `here` folder.
- [ ] Confirm original game binaries are ignored so commits focus on mod source and docs.
- [ ] Commit `.gitignore`, spec, and plan.

### Task 2: Test-First Message Parsing

**Files:**
- Create: `mod-src/RustysExternalPopup.Tests/TestRunner.cs`
- Create: `mod-src/RustysExternalPopup/Core/PopupMessage.cs`
- Create: `mod-src/RustysExternalPopup/Core/MessageParser.cs`

- [ ] Write tests for valid JSON body, missing `message`, invalid JSON, and `GET /popup?msg=hello`.
- [ ] Run tests and verify they fail because production classes do not exist yet.
- [ ] Implement `PopupMessage` and `MessageParser`.
- [ ] Re-run tests and verify they pass.
- [ ] Commit parser and tests.

### Task 3: Test-First Local HTTP Server Core

**Files:**
- Modify: `mod-src/RustysExternalPopup.Tests/TestRunner.cs`
- Create: `mod-src/RustysExternalPopup/Core/LocalHttpServer.cs`

- [ ] Add tests for raw GET and POST HTTP requests being normalized into `PopupMessage`.
- [ ] Run tests and verify they fail because `LocalHttpServer` parsing helpers do not exist.
- [ ] Implement the minimal request parsing and `TcpListener` server loop.
- [ ] Re-run tests and verify they pass.
- [ ] Commit local HTTP server core.

### Task 4: Test-First Remote Polling Helpers

**Files:**
- Modify: `mod-src/RustysExternalPopup.Tests/TestRunner.cs`
- Create: `mod-src/RustysExternalPopup/Core/DeduplicationCache.cs`
- Create: `mod-src/RustysExternalPopup/Core/RemotePollingClient.cs`

- [ ] Add tests for id de-duplication and remote JSON response parsing.
- [ ] Run tests and verify they fail because helpers do not exist.
- [ ] Implement de-duplication and remote response parsing.
- [ ] Re-run tests and verify they pass.
- [ ] Commit remote polling helpers.

### Task 5: BepInEx Plugin Shell

**Files:**
- Create: `mod-src/RustysExternalPopup/RustysExternalPopupPlugin.cs`
- Create: `tools/Install-BepInEx.ps1`
- Create: `tools/Build-RustysExternalPopup.ps1`

- [ ] Install BepInEx 5 x64 into the `here` folder.
- [ ] Write the plugin shell with config entries, queue draining in `Update`, local HTTP startup, optional remote polling startup, and safe shutdown.
- [ ] Build the plugin against BepInEx, Unity managed assemblies, and `Assembly-CSharp.dll`.
- [ ] Commit plugin shell and scripts.

### Task 6: Usage Docs and Verification

**Files:**
- Create: `mods/RustysExternalPopup/README.md`

- [ ] Document local GET and POST examples.
- [ ] Document remote polling config.
- [ ] Run the console test suite.
- [ ] Build the plugin.
- [ ] Inspect git status and commit docs.
- [ ] If practical, launch the copied game and verify BepInEx logs show the plugin loading.
