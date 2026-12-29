# CS2 Open Tools

Six small, open-source code mods for Cities: Skylines II.

> **Not tested in the game yet.** The logic has automated tests, and the game code compiles against hand-written
> stubs of the game's API. Nobody has built these mods with the real toolchain or loaded them. Keep a backup of your
> save, and please open an issue with your log if you try one.

| Mod | What it does | Default hotkey |
|---|---|---|
| **ZoneGlance** | Shows or hides the zoning grid at any time, with any tool | Shift+Z |
| **DemandHeadroom** | Widens the scale of the demand bars, so that "high" and "extreme" look different | none |
| **PlotDresser** | Fills an area with trees, props, ground and a fence from one of 16 themes | Shift+F |
| **StreetRow** | Lines the free zone cells of a street with buildings of one type | Shift+B |
| **RampWorks** | Draws ramps: straight, curve, S-curve, U-turn, loop, roundabout, free draw, parallel | Ctrl+I |
| **SlopeWeather** | Erodes a painted area of terrain, with a preview you can cancel | Shift+E |

These are independent works, written from the public descriptions of closed-source mods that do similar jobs. No file
of those mods was downloaded, opened or decompiled, and the names, texts and algorithms are our own. This project is not
affiliated with their authors, nor with Paradox Interactive or Colossal Order.

## Using the tools

The hotkeys open and close the tools and can be changed in the options. The keys below work while a tool is open.
In every tool, Esc cancels and closes.

**PlotDresser and StreetRow.** Click the corners of an area and double-click to close it, or drag a frame. Right click
removes the last corner. Enter builds. Ctrl+Z removes the last build, up to ten times.

- PlotDresser: Shift+T changes the theme, Shift+V the variant, Shift+R the arrangement.
- StreetRow: Shift+T changes the building type, N gives a new combination.

**RampWorks.** Select a road, path or track in the game's menu, then open the tool. Tab changes the shape, `[` and `]`
the radius, Page Up and Page Down the height, M mirrors. Enter builds, Ctrl+Z removes the last piece.

**SlopeWeather.** Paint with the left button, erase with the right one, `[` and `]` change the brush. Enter shows a
preview, Enter again keeps it, Shift+R tries again with the current options, Esc restores the original heights.

### Your own PlotDresser themes

Put a `.json` file into `ModsData/PlotDresser` in the game's user folder. A prefab of the base game matches when its name
contains one of the `Words`; no words means any prefab of that role.

```json
{
  "Name": "Orchard",
  "Surface": ["Grass"],
  "Fence": ["Fence"],
  "Slots": [
    { "Role": "Tree", "Pattern": "Rows", "Words": ["Apple"], "Size": 4, "Amount": 6 },
    { "Role": "Prop", "Pattern": "Scatter", "Words": ["Crate"], "Size": 1.5, "Amount": 0.5 }
  ]
}
```

`Role`: Prop, Tree, Bush. `Pattern`: Centre, Rows, Edge, Scatter. `Size`: metres. `Amount`: metres between pieces for Rows
and Edge, pieces for each 100 m² for Scatter.

## Known limits

- **SlopeWeather** changes the heightmap directly. How roads, buildings and water react to that has not been checked:
  use it on empty land. A kept result has no undo. When the game saves during a preview, the preview is taken back first.
- **PlotDresser** finds props by words in their names. Words that match nothing are listed in the mod's log.
- **StreetRow** sets the zone below its buildings to match them; undo puts the old zones back.
- **DemandHeadroom** cannot see demand the game itself has already cut off, so its scale above 100 is an estimate from
  the demand factors.
- The options are in English only.

## Building

With the game's modding toolchain installed (`CSII_TOOLPATH` is set), `dotnet build src/<Mod> -c Release` uses the game's
assemblies and puts the mod into your local mods folder.

Without the toolchain the same command only checks the types against `stubs/GameStubs`; the result is **not** a usable
mod. `sh build.sh` runs all tests and builds. It needs the .NET SDK 10 and Node.js.

`python tools/api_check.py <folder>` lists the game names used here that no other mod in a folder of clones uses.
The last run is in [docs/API-CHECK.md](docs/API-CHECK.md), the design of each mod in
[docs/superpowers/plans](docs/superpowers/plans).

## Licence

[MIT](LICENSE)
