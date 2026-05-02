# Codex Hook Integration Design

Date: 2026-05-02
Branch: `feat/codex-hook-integration`

## Goal

Add an optional Codex lifecycle hook adapter that forwards completed Codex turns into the existing Rusty's External Popup HTTP endpoint.

## Scope

Phase A creates a command-style local adapter script because Codex hooks execute configured local commands. The adapter reads hook JSON from stdin, extracts `last_assistant_message`, and POSTs a normal popup payload to `http://127.0.0.1:17890/popup`.

Phase B is only documented as a future upgrade path: a persistent local bridge service can replace the script later if queueing, routing, filtering, retries, or multi-app integrations become useful.

## Components

- `tools/Send-CodexHookToRusty.ps1`: command invoked by Codex `Stop` hooks.
- `tools/Test-CodexHookToRusty.ps1`: local test runner with a fake HTTP endpoint.
- `docs/codex-hook.md`: developer-facing setup and future bridge notes.

## Behavior

- Read stdin as JSON.
- Use `last_assistant_message` as the popup `message` when present.
- Use `turn_id` as the popup `id` when present.
- Include configurable `target`, defaulting to `rusty`.
- If stdin is invalid or missing a message, use a configurable fallback message.
- If the game is closed or the HTTP request fails, do not fail the hook.
- Always print valid hook JSON: `{"continue":true,"suppressOutput":true}`.

## Non-Goals

- Do not change the BepInEx plugin DLL.
- Do not add Codex hook content to the public player README or release notes.
- Do not build the Phase B daemon in this branch.

## Testing

Tests should start a local fake HTTP listener, invoke the script through PowerShell stdin, assert the hook JSON output, and inspect the posted popup JSON. A second test should call an unreachable endpoint and confirm the script still exits successfully.

