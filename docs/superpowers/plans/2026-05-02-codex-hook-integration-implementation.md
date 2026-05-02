# Codex Hook Integration Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a tested optional Codex Stop hook adapter that sends Codex completion messages to the existing popup endpoint.

**Architecture:** Keep the integration outside the game plugin. The hook command is a PowerShell script that translates Codex hook stdin into the already-supported popup HTTP API, while docs describe the future bridge-service upgrade path.

**Tech Stack:** PowerShell 5+, Codex lifecycle hooks, local HTTP loopback, existing Rusty's External Popup API.

---

### Task 1: Hook Script Tests

**Files:**
- Create: `tools/Test-CodexHookToRusty.ps1`

- [ ] Write a test that starts a fake HTTP listener, invokes `tools/Send-CodexHookToRusty.ps1`, and expects one POST with `message`, `target`, `id`, and `level`.
- [ ] Write a test that points the script at an unreachable endpoint and expects exit code `0` plus valid hook JSON.
- [ ] Run the test and verify it fails because `tools/Send-CodexHookToRusty.ps1` does not exist.

### Task 2: Minimal Hook Script

**Files:**
- Create: `tools/Send-CodexHookToRusty.ps1`

- [ ] Implement stdin JSON parsing, fallback message handling, POST body construction, and safe failure behavior.
- [ ] Run `tools/Test-CodexHookToRusty.ps1` and verify it passes.

### Task 3: Developer Docs

**Files:**
- Create: `docs/codex-hook.md`

- [ ] Document the `~/.codex/config.toml` Stop hook snippet.
- [ ] Document test commands and troubleshooting.
- [ ] Document Phase B bridge-service upgrade direction without implementing it.
- [ ] Run the hook tests and mod build tests.
- [ ] Commit the branch changes.

