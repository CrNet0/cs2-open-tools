# StreetRow Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Select a stretch of street and fill its zone lots with a varied, gap-free row of zoned buildings.

**Architecture:** The core packs building types into rows of zone cells: exact cover of the width first, then depth, variety and height at the corners. The adapter reads zone blocks and the spawnable building prefabs and writes building definitions with their sub-areas and sub-nets.

**Tech Stack:** C# (Cities: Skylines II code mod, `IMod`, Unity ECS), `dotnet` for the tests.

**Spec:** the "Behaviour" section below, written only from the public description of the closed-source mod *StreetBuilder*.

## Behaviour

- Shift+B opens the tool. Drag a frame, or click an outline; every zone block with its centre inside is used.
- Building type: residential, mixed, commercial, office or industrial. Residential density and building level come from the options.
- One architectural style (zone) per street, or mixed.
- Taller buildings at corners. Existing buildings and blocked cells are kept.
- Steep lots are skipped. `N` gives a new combination, Enter builds, Ctrl+Z removes the last build.
- The zone type of every used cell is set to match the building, so the game keeps it.

## Not in v0.1

- Hand-picked building list and special buildings with counts.
- Extra street decoration: use PlotDresser.

## Global Constraints

- Clean room: no download, decompilation, icon, text or name from *StreetBuilder*.
- No Harmony patches. No game file is changed. Nothing is written into the save besides ordinary game entities.
- Pure logic lives in `src/StreetRow/Core/` (no Unity or game types) and is covered by `tests/CoreTests`.
- Game code compiles against the real toolchain when `CSII_TOOLPATH` is set, otherwise against `stubs/GameStubs`.
- The game is not installed on the development machine: "compiles against stubs" is never reported as "works in game".

## Review Focus

- Row width that no combination covers: leave the smallest gap, never overlap.
- Block partly occupied: only the free run of cells is used.
- No unlocked building for the type: tooltip says so, nothing is placed.
- Frame over a whole city: stop at the building limit and say so.
- Curved road where two blocks overlap: a cell flagged blocked is never used.

---

### Task 1: Row packing

**Files:**
- Create: `src/StreetRow/Core/RowPacker.cs`
- Test: `tests/CoreTests/StreetRowTests.cs`

**Interfaces:**
- Consumes: `Rng`
- Produces: `BuildingType { int Id, Width, Depth; double Height; int Style; bool Corner }`; `Row { int[] Depths; bool CornerStart, CornerEnd }`; `List<Lot> RowPacker.Fill(Row, IReadOnlyList<BuildingType>, PackOptions, uint seed)` with `Lot { int Id, Start, Width, Depth }`

- [ ] **Step 1:** Write the tests: widths {2,3} fill a row of 7 with no gap; width {4} in a row of 6 leaves 2 cells; no lot is deeper than its shallowest column; a zero-depth column splits the row; the tallest type stands on a corner end; same seed gives the same row; two neighbours differ when two types fit; `SingleStyle` uses one style.
- [ ] **Step 2:** Run `dotnet run --project tests/CoreTests -- street`; expected: build error, the type does not exist yet.
- [ ] **Step 3:** Implement a right-to-left dynamic programme for the fewest empty cells, then walk left to right choosing at random among the options that keep that minimum, weighted by depth use, variety and corner height.
- [ ] **Step 4:** Run `dotnet run --project tests/CoreTests -- street`; expected last line `OK`.
- [ ] **Step 5:** Commit.

### Task 2: Game adapter

**Files:**
- Create: `src/StreetRow/{Mod,Setting,StreetRowTool,BuildingCatalogue}.cs`

**Interfaces:**
- Consumes: `RowPacker`, `PlacementTool`, `Definitions`
- Produces: the mod `StreetRow`

- [ ] **Step 1:** Catalogue: prefabs with `BuildingData` + `SpawnableBuildingData`, without `SignatureBuildingData`, zone `AreaType` equal to the chosen type.
- [ ] **Step 2:** Lot centre: mean of the centres of its four corner cells; rotation: the block direction. Front to back height difference above the option skips the lot.
- [ ] **Step 3:** Zone cells are written when the build is applied.
- [ ] **Step 4:** Run `dotnet build src/StreetRow`; expected `0 Error(s)`.
- [ ] **Step 5:** Commit.
