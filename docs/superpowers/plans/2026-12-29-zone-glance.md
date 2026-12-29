# ZoneGlance Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** One hotkey shows or hides the zoning grid at any time, with any tool or with the plain cursor.

**Architecture:** A small state machine decides which value `ToolBaseSystem.requireZones` should have. A system that runs right after the tools reads the active tool's value, writes the forced one, and gives the tool its own value back when it stops being active.

**Tech Stack:** C# (Cities: Skylines II code mod, `IMod`, Unity ECS), `dotnet` for the tests.

**Spec:** the "Behaviour" section below, written only from the public description of the closed-source mod *Toggle Zoning View*.

## Behaviour

- Shift+Z (rebindable) flips what is on screen now: visible becomes hidden, hidden becomes visible.
- The choice stays when the player changes tool.
- An options button returns control to the game.

## Not in v0.1

- A toolbar button: the hotkey and the options page are enough.

## Global Constraints

- Clean room: no download, decompilation, icon, text or name from *Toggle Zoning View*.
- No Harmony patches. No game file is changed. Nothing is written into the save besides ordinary game entities.
- Pure logic lives in `src/ZoneGlance/Core/` (no Unity or game types) and is covered by `tests/CoreTests`.
- Game code compiles against the real toolchain when `CSII_TOOLPATH` is set, otherwise against `stubs/GameStubs`.
- The game is not installed on the development machine: "compiles against stubs" is never reported as "works in game".

## Review Focus

- The tool rewrites its own flag every frame: the forced value must still win on screen.
- The tool changes its own flag while forced: the new value must be the one restored.
- Tool switched while forced: the previous tool must not keep our value.
- A game update renames the setter: log once and do nothing, never throw every frame.
- No active tool while a save loads: skip the frame.

---

### Task 1: State machine

**Files:**
- Create: `src/ZoneGlance/Core/ZoneViewState.cs`
- Test: `tests/CoreTests/ZoneGlanceTests.cs`

**Interfaces:**
- Consumes: nothing
- Produces: `enum ZoneViewMode { FollowGame, Show, Hide }`; `sealed class ZoneViewState { ZoneViewMode Mode; void Toggle(bool visibleNow); bool Resolve(object tool, bool current, out object restoreTool, out bool restoreValue); void Release(out object restoreTool, out bool restoreValue); }`

- [ ] **Step 1:** Write the tests: `Toggle(true)` gives `Hide`, `Toggle(false)` gives `Show`; `Resolve(a,false)` in `Show` returns `true`; after `Resolve(a,false)` then `Resolve(b,true)` the restore pair is `(a,false)`; a tool that writes `true` while `Hide` is forced restores `true`; `FollowGame` returns the current value.
- [ ] **Step 2:** Run `dotnet run --project tests/CoreTests -- zone`; expected: build error, the type does not exist yet.
- [ ] **Step 3:** Implement `ZoneViewState`. A value different from the last forced one means that the tool wrote it, so it becomes the remembered value.
- [ ] **Step 4:** Run `dotnet run --project tests/CoreTests -- zone`; expected last line `OK`.
- [ ] **Step 5:** Commit.

### Task 2: Game adapter

**Files:**
- Create: `src/ZoneGlance/{Mod,Setting,ZoneGlanceSystem}.cs`, `src/ZoneGlance/ZoneGlance.csproj`

**Interfaces:**
- Consumes: `ZoneViewState`; `src/Shared/Kit/ModSupport.cs`
- Produces: the mod `ZoneGlance`

- [ ] **Step 1:** Register `ZoneGlanceSystem` with `UpdateAt<ZoneGlanceSystem>(SystemUpdatePhase.PostTool)`.
- [ ] **Step 2:** Write `requireZones` through a delegate made once from the property setter (or the field), found by reflection; if neither exists log one warning and disable the system.
- [ ] **Step 3:** Restore the tool's value in `OnDestroy` and on the options button.
- [ ] **Step 4:** Run `dotnet build src/ZoneGlance`; expected `0 Error(s)`.
- [ ] **Step 5:** Commit.
