# PlotDresser Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Outline an empty plot and fill it with a themed layout of props, trees, ground surface and fence.

**Architecture:** The core turns a polygon, obstacles, a theme and a seed into a list of placements, fence runs and one surface. The adapter finds matching base-game prefabs by type and name words, and writes ordinary creation definitions, so the game shows its own preview and does its own checks.

**Tech Stack:** C# (Cities: Skylines II code mod, `IMod`, Unity ECS), `dotnet` for the tests.

**Spec:** the "Behaviour" section below, written only from the public description of the closed-source mod *Area Filler*.

## Behaviour

- Shift+F opens the tool. Click corners, double-click or click the first one to close. Right click removes the last corner. Enter builds, Esc cancels.
- Option `Zone cells`: one click takes the connected free cells of the zone block under the cursor.
- 16 themes; Shift+T next theme, Shift+V next variant, Shift+R new arrangement.
- Options: density, upkeep (tidy to wild), maximum objects, surface on or off, fence on or off.
- Nothing is placed on buildings, roads or existing objects.
- Ctrl+Z removes the last ten fills. Custom themes come from `ModsData/PlotDresser/*.json`.

## Not in v0.1

- A thumbnail panel: theme and options are shown in the cursor tooltip and in the options page.
- Fill by clicking inside a road block: use the outline.

## Global Constraints

- Clean room: no download, decompilation, icon, text or name from *Area Filler*.
- No Harmony patches. No game file is changed. Nothing is written into the save besides ordinary game entities.
- Pure logic lives in `src/PlotDresser/Core/` (no Unity or game types) and is covered by `tests/CoreTests`.
- Game code compiles against the real toolchain when `CSII_TOOLPATH` is set, otherwise against `stubs/GameStubs`.
- The game is not installed on the development machine: "compiles against stubs" is never reported as "works in game".

## Review Focus

- Outline that crosses itself: refuse with a tooltip, place nothing.
- Plot smaller than the theme's main object: skip that object, keep the rest.
- Theme word that matches no installed prefab: skip that slot and log it once.
- Huge plot: stop at the object limit instead of freezing the game.
- Broken custom JSON: name the file in the log, keep the other themes.

---

### Task 1: Geometry

**Files:**
- Create: `src/Shared/Core/{Vec2,Geo,Rng}.cs`
- Test: `tests/CoreTests/GeoTests.cs`

**Interfaces:**
- Consumes: nothing
- Produces: `struct Vec2 { double X, Z }`; `Geo.Area/Contains/BoundaryDistance/IsSimple/MainAngle/Bounds/Centroid(IReadOnlyList<Vec2>)`; `sealed class Rng(uint) { double Next(); double Range(double,double); int Index(int); }`

- [ ] **Step 1:** Write the tests on a 20 x 10 rectangle: area 200, centre inside, corner + 1 outside, boundary distance of the centre 5, main angle 0; a bow-tie is not simple; the same seed gives the same numbers.
- [ ] **Step 2:** Run `dotnet run --project tests/CoreTests -- geo`; expected: build error, the type does not exist yet.
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** Run `dotnet run --project tests/CoreTests -- geo`; expected last line `OK`.
- [ ] **Step 5:** Commit.

### Task 2: Layout planner

**Files:**
- Create: `src/PlotDresser/Core/{Theme,LayoutPlanner,ThemeFile}.cs`
- Test: `tests/CoreTests/PlotDresserTests.cs`

**Interfaces:**
- Consumes: Task 1
- Produces: `Theme { Name, Surface, Fence, Slots }`; `Slot { Role, Words, Size, Weight, Pattern }` with `Pattern { Scatter, Edge, Rows, Centre }`; `Plan LayoutPlanner.Fill(outline, obstacles, theme, options, seed)`; `Themes.BuiltIn` (16)

- [ ] **Step 1:** Write the tests: every placement is inside the outline and at least half its size from the edge; no two placements overlap; none touches an obstacle; the count is at most `MaxObjects`; double density gives more objects; same seed gives the same plan; another variant gives a different plan; fence runs cover the perimeter minus one 4 m gate; `ThemeFile.Parse` reads one theme and rejects a file without slots.
- [ ] **Step 2:** Run `dotnet run --project tests/CoreTests -- plot`; expected: build error, the type does not exist yet.
- [ ] **Step 3:** Implement: centre pieces first, then rows along the main angle, edge pieces every `spacing` metres, then dart-throwing scatter.
- [ ] **Step 4:** Run `dotnet run --project tests/CoreTests -- plot`; expected last line `OK`.
- [ ] **Step 5:** Commit.

### Task 3: Placement tool base

**Files:**
- Create: `src/Shared/Kit/{PointerTool,PlacementTool,Definitions,UndoLog,CursorTip}.cs`

**Interfaces:**
- Consumes: nothing
- Produces: `abstract class PlacementTool : PointerTool { protected abstract bool WritePreview(); protected bool Confirm(); }`; `Definitions.Object/Net/Area(...)`; `UndoLog.CaptureNext()`, `UndoLog.Undo()`

- [ ] **Step 1:** Preview: `applyMode = Clear` and new definitions when the input changed, `None` otherwise; confirm: `Apply` only when `GetAllowApply()` is true.
- [ ] **Step 2:** `UndoLog` runs at `ModificationEnd` and keeps the entities that are `Created` and `Applied` in the frame of the apply.
- [ ] **Step 3:** Run `dotnet build src/PlotDresser`; expected `0 Error(s)`.
- [ ] **Step 4:** Commit.

### Task 4: Game adapter

**Files:**
- Create: `src/PlotDresser/{Mod,Setting,PlotDresserTool,PrefabFinder}.cs`

**Interfaces:**
- Consumes: Tasks 1 to 3
- Produces: the mod `PlotDresser`

- [ ] **Step 1:** Obstacles come from the object and net search trees inside the bounds of the outline.
- [ ] **Step 2:** Run `dotnet build src/PlotDresser`; expected `0 Error(s)`.
- [ ] **Step 3:** Commit.
