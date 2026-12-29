# RampWorks Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Draw interchange pieces (ramps, loops, U-turns, roundabouts, parallel roads) with exact radius and grade.

**Architecture:** The core makes each shape from arcs and lines, converts it to cubic curves of at most 90 degrees and adds a height profile of constant grade. The adapter takes start and end from existing nodes, edges or the ground and writes one net course for each curve.

**Tech Stack:** C# (Cities: Skylines II code mod, `IMod`, Unity ECS), `dotnet` for the tests.

**Spec:** the "Behaviour" section below, written only from the public description of the closed-source mod *InterchangeBuilder*.

## Behaviour

- Ctrl+I opens the tool with the last used road, path or track.
- Shapes: Straight, Curve, S-curve, U-turn, Loop, Roundabout, Free draw, Parallel. Tab changes the shape.
- Start and end snap to nodes and edges and leave along the road direction.
- Page Up and Page Down change the end height, `[` and `]` the radius.
- The tooltip shows length, smallest radius and grade; over the grade limit (option, 1 to 100 %) it warns but still builds.
- `M` mirrors the shape. Enter builds, Esc cancels, Ctrl+Z removes the last piece.

## Not in v0.1

- Adjust Grade and Node Edit: CS2-NetworkTools, which is open source and in the same playset, already edits existing roads.

## Global Constraints

- Clean room: no download, decompilation, icon, text or name from *InterchangeBuilder*.
- No Harmony patches. No game file is changed. Nothing is written into the save besides ordinary game entities.
- Pure logic lives in `src/RampWorks/Core/` (no Unity or game types) and is covered by `tests/CoreTests`.
- Game code compiles against the real toolchain when `CSII_TOOLPATH` is set, otherwise against `stubs/GameStubs`.
- The game is not installed on the development machine: "compiles against stubs" is never reported as "works in game".

## Review Focus

- Start and end at the same point: no preview, no crash.
- Radius too large for the distance: use the largest that fits and show it.
- S-curve with parallel ends in line: degenerates to a straight.
- Curve whose end lies behind the start direction: a turn of more than 180 degrees must still be made of short curves.
- Hidden prefab or no road picked yet: the tooltip asks to pick one first.

---

### Task 1: Shapes

**Files:**
- Create: `src/RampWorks/Core/{Curve2,Shapes,RampPath}.cs`
- Test: `tests/CoreTests/RampWorksTests.cs`

**Interfaces:**
- Consumes: `Vec2`
- Produces: `struct Curve2 { Vec2 A,B,C,D; Point(t); Tangent(t); Length }`; `Shapes.Straight/Curve/SCurve/UTurn/Loop/Roundabout/FreeDraw/Parallel` returning `List<Curve2>`; `RampPath(curves, startHeight, endHeight) { Length, MinRadius, Grade, HeightAt(i,t) }`

- [ ] **Step 1:** Write the tests: a quarter arc of radius 50 stays within 0.03 m of the circle and has length 78.54 within 0.05; neighbouring curves share points and tangents (dot above 0.9999) for every shape; `Curve` starts along the given direction and ends on the target; `SCurve` ends along the given direction; `UTurn` ends opposite; `Loop` of 270 degrees turns 270; `Roundabout` closes and has 4 curves; `Parallel` keeps the offset within 0.1 m; no curve turns more than 90 degrees; a 10 m rise in 100 m gives grade 0.10; equal start and end return an empty list.
- [ ] **Step 2:** Run `dotnet run --project tests/CoreTests -- ramp`; expected: build error, the type does not exist yet.
- [ ] **Step 3:** Implement arcs with handle length `4/3 * tan(angle/4) * radius`; the S-curve is a biarc (two tangent arcs), and Free draw chains biarcs.
- [ ] **Step 4:** Run `dotnet run --project tests/CoreTests -- ramp`; expected last line `OK`.
- [ ] **Step 5:** Commit.

### Task 2: Game adapter

**Files:**
- Create: `src/RampWorks/{Mod,Setting,RampWorksTool}.cs`

**Interfaces:**
- Consumes: `Shapes`, `RampPath`, `PlacementTool`, `Definitions`
- Produces: the mod `RampWorks`

- [ ] **Step 1:** Course ends on an existing node or edge carry its entity and curve position; heights are the ground plus the chosen elevation, and `m_Elevation` carries that elevation so the game picks bridge, ground or tunnel pieces.
- [ ] **Step 2:** Run `dotnet build src/RampWorks`; expected `0 Error(s)`.
- [ ] **Step 3:** Commit.
