# SlopeWeather Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Paint an area of terrain and give it natural erosion, with a preview that can be cancelled exactly.

**Architecture:** The core runs its own droplet erosion on a height grid and blends the result through a feathered mask. The adapter reads the full-resolution heightmap, keeps an untouched copy, and writes the preview or the copy back with `TerrainSystem.ReplaceHeightmap`.

**Tech Stack:** C# (Cities: Skylines II code mod, `IMod`, Unity ECS), `dotnet` for the tests.

**Spec:** the "Behaviour" section below, written only from the public description of the closed-source mod *Terrain Enhancer*.

## Behaviour

- Shift+E opens the tool. Hold left click to paint the mask, right click to erase, `[` and `]` change the brush size.
- Enter previews. Enter again keeps the result, Shift+R tries again. Esc restores the exact original heights.
- Presets: Soft, Alpine, Dry mesa, Rolling. Options: depth, gully size, detail, feather, extra noise in metres.
- Works in the game and in the map editor.

## Not in v0.1

- A live preview while a slider moves: press Shift+R after a change.
- The erosion filter used by the original: this is a different algorithm, so results differ.

## Global Constraints

- Clean room: no download, decompilation, icon, text or name from *Terrain Enhancer*.
- No Harmony patches. No game file is changed. Nothing is written into the save besides ordinary game entities.
- Pure logic lives in `src/SlopeWeather/Core/` (no Unity or game types) and is covered by `tests/CoreTests`.
- Game code compiles against the real toolchain when `CSII_TOOLPATH` is set, otherwise against `stubs/GameStubs`.
- The game is not installed on the development machine: "compiles against stubs" is never reported as "works in game".

## Review Focus

- Cancel after a preview: every height equals the original, bit for bit.
- Mask at the map border: no read outside the grid.
- Leaving the tool with a preview open: restore, as Esc does.
- Heights near 0 or the maximum: clamp, never wrap.
- Very large mask: refuse above the cell limit with a tooltip instead of freezing.

---

### Task 1: Erosion

**Files:**
- Create: `src/SlopeWeather/Core/{Erosion,ErosionPreset,HeightCodec}.cs`
- Test: `tests/CoreTests/SlopeWeatherTests.cs`

**Interfaces:**
- Consumes: `Rng`
- Produces: `float[] Erosion.Run(float[] heights, float[] mask, int width, int height, float cell, ErosionSettings, uint seed)`; `ErosionPresets.All` (4); `ushort HeightCodec.Encode(float metres, float scale, float offset)` and `Decode`; `Erosion.Feather(float[] mask, int w, int h, int cells)`

- [ ] **Step 1:** Write the tests: cells with mask 0 are bit-identical; the input array is not changed; the result has no NaN and stays inside the input range plus the noise; a cone loses height at the top; a flat field without noise does not change; same seed gives the same result; doubled depth changes more; `Decode(Encode(x))` is within half a step; encode clamps below 0 and above the maximum; 512 x 512 finishes in under 5 s.
- [ ] **Step 2:** Run `dotnet run --project tests/CoreTests -- slope`; expected: build error, the type does not exist yet.
- [ ] **Step 3:** Implement droplets that follow the interpolated slope, carry sediment up to a capacity of slope x speed x water, erode with a round brush and never dig below the next point.
- [ ] **Step 4:** Run `dotnet run --project tests/CoreTests -- slope`; expected last line `OK`.
- [ ] **Step 5:** Commit.

### Task 2: Game adapter

**Files:**
- Create: `src/SlopeWeather/{Mod,Setting,SlopeWeatherTool,HeightmapStore}.cs`

**Interfaces:**
- Consumes: `Erosion`, `PointerTool`
- Produces: the mod `SlopeWeather`

- [ ] **Step 1:** `HeightmapStore` reads with `AsyncGPUReadback` and `WaitForCompletion`, once for each session of the tool, and keeps the `ushort[]` original until confirm or cancel.
- [ ] **Step 2:** Run `dotnet build src/SlopeWeather`; expected `0 Error(s)`.
- [ ] **Step 3:** Commit.
