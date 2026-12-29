# DemandHeadroom Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Demand bars keep telling levels apart when the game would show all of them as full.

**Architecture:** C# publishes, for each of the six bars, the building demand and the sum of its factors on a wider scale. The UI module wraps the game's `DemandBars` (prop `items`) and `DemandSection` (prop `demand`) and swaps the numbers, so the simulation is never touched.

**Tech Stack:** C# (Cities: Skylines II code mod, `IMod`, Unity ECS), `dotnet` for the tests, one hand-written UI module (`.mjs`, no npm).

**Spec:** the "Behaviour" section below, written only from the public description of the closed-source mod *Calmer Demand Bars*.

## Behaviour

- Below the cap a bar follows the game's demand; at the cap the sum of the demand factors gives the real level.
- The full scale is an option from 100 to 500 (default 300); 100 is the game's own look.
- Display only: no demand, economy or save change.

## Not in v0.1

- New bars or colours.

## Global Constraints

- Clean room: no download, decompilation, icon, text or name from *Calmer Demand Bars*.
- No Harmony patches. No game file is changed. Nothing is written into the save besides ordinary game entities.
- Pure logic lives in `src/DemandHeadroom/Core/` (no Unity or game types) and is covered by `tests/CoreTests`.
- Game code compiles against the real toolchain when `CSII_TOOLPATH` is set, otherwise against `stubs/GameStubs`.
- The game is not installed on the development machine: "compiles against stubs" is never reported as "works in game".

## Review Focus

- Another mod adds a seventh bar: it must stay untouched.
- The factor sum is lower than a capped demand: the bar must not drop below the game's 100.
- The UI changes the shape of `items`: show the native bars.
- Demand is 0 while factors are positive (no unlocked zone): show 0.
- The bars are read before the first C# update: show the native values.

---

### Task 1: Scale

**Files:**
- Create: `src/DemandHeadroom/Core/DemandScale.cs`
- Test: `tests/CoreTests/DemandHeadroomTests.cs`

**Interfaces:**
- Consumes: nothing
- Produces: `static int DemandScale.Level(int gameDemand, int factorSum)`; `static float DemandScale.Bar(int level, int fullScale)`

- [ ] **Step 1:** Write the tests: `Level(40,250)==40`, `Level(100,250)==250`, `Level(100,60)==100`, `Level(0,250)==0`; `Bar(150,300)==0.5f`, `Bar(900,300)==1f`, `Bar(-5,300)==0f`, `Bar(50,0)==0.5f` (scale floor 100).
- [ ] **Step 2:** Run `dotnet run --project tests/CoreTests -- demand`; expected: build error, the type does not exist yet.
- [ ] **Step 3:** Implement both functions.
- [ ] **Step 4:** Run `dotnet run --project tests/CoreTests -- demand`; expected last line `OK`.
- [ ] **Step 5:** Commit.

### Task 2: Bindings

**Files:**
- Create: `src/DemandHeadroom/{Mod,Setting,DemandHeadroomSystem}.cs`

**Interfaces:**
- Consumes: `DemandScale`
- Produces: bindings `demandHeadroom.levels` (`float[6]`: low, medium, high, commercial, industrial, office) 

- [ ] **Step 1:** A `UISystemBase` reads the three demand systems every 16 frames and updates one `ValueBinding<float[]>`; factor arrays are read after `deps.Complete()`.
- [ ] **Step 2:** Run `dotnet build src/DemandHeadroom`; expected `0 Error(s)`.
- [ ] **Step 3:** Commit.

### Task 3: UI module

**Files:**
- Create: `src/DemandHeadroom/UI/DemandHeadroom.mjs`
- Test: `tests/ui/demand.test.mjs`

**Interfaces:**
- Consumes: `demandHeadroom.levels`, the game's `cityInfo.*Demand$` bindings
- Produces: `remap(items, native, levels)`

- [ ] **Step 1:** Write the tests: six items equal to the six native values are replaced; a seventh stays; an item that differs from its native value stays; an empty `levels` changes nothing.
- [ ] **Step 2:** Run `node --test tests/ui/`; expected: failure, module not found.
- [ ] **Step 3:** Implement `remap` and the two `moduleRegistry.extend` calls inside `try`.
- [ ] **Step 4:** Run `node --test tests/ui/`; expected: all pass.
- [ ] **Step 5:** Commit.
