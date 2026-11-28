# Shift Toolbox

[中文](README.md) | [English]()

Utility mod for **Probably Stolen**, split out of QuickSL. Works on its own or alongside QuickSL.

## Features

- Quick appraisal summaries, automatic appraisal quotes and optional auto-submit; double-click opens the existing magnifier.
- Faster regular customer dialogue. Calls skip routine greetings and show their choices or supported order menus on connection. Dialogue after a choice, important events, and special dialogue keep their original pacing.
- Water quality, glowing-berry and brewing quality labels, reusing native localized terms with safe fallbacks.
- Shift-held composition details: containers list names, actual amounts and shares, all non-zero components sorted by share; droppers and graduated cylinders included.
- While moving items, pouring or using tools, hold the details key to inspect the hovered target; Shift + middle-click pins details.
- Chemistry annotations, automatic container naming, hydroponic-nutrient detection and premium reagent `*` marks.
- Automatic stirring and smart extrusion (picks an item when a single component is at least 70% and the recipe is unique; never produces by itself).
- Rapid extraction, rapid chemistry reactions and rapid boiling, each off by default.
- Fish pond, water purifier, hydroponics and evaporator projections; hydroponics also shows growth score, remaining nutrient and per-quality yields.
- Runtime machine module-slot access, off by default and limited to module slots.
- Window snapping while dragging (optionally requiring Shift); Shift + middle-click on a title bar toggles always-on-top, newest on top.
- Settings search by Chinese/English name, category and configuration key.

## Install

- **Manual**: copy `ShiftToolbox.dll` and `manifest.xml` into `<game folder>\Mods\ShiftToolbox\`, enable it in the in-game mod list and restart.
- **GitHub**: download the archive from [Releases](https://github.com/MeadalFlute/ShiftToolbox/releases) and unpack it into the same folder.
- Workshop upload follows the public release of this mod; rely on the version shown in Releases and on the Workshop page.

It works standalone with every feature available. With the split QuickSL installed, both share one panel and keep separate settings.

## Usage

- Panel: **F8** by default, or Main menu / in-game → Mods settings → Shift Toolbox → **Open Shift Toolbox**.
- Details key: Shift by default; either Shift works when bound. Gestures that require Shift still use the physical key.
- The top-level “modify regular item tooltips” switch turns off hover labels, tooltip renaming and machine alerts in one place; automation is unaffected.
- With AdvancedUI enabled, the toolbox yields the regular and detail tooltips to avoid duplicate rendering and restores them when disabled.
- Settings and logs live under `ModData\shift_toolbox\` in the player data folder; game saves are never read or written.

## Compatibility

- **QuickSL**: the split build shares the panel through the public service protocol; an old 0.9.x full package that still bundles the utilities makes the toolbox suspend its own actions to avoid duplicates.
- **AdvancedUI / Item Details**: AdvancedUI takes over tooltip rendering. With Item Details alone, the toolbox yields water quality and wine annotations and keeps auto naming, the “Hold Shift for details” hint and machine warnings. On normal hover, it omits duplicate power warnings for running hydroponics and keeps measured water shortages and overnight power forecasts. Saved settings stay intact.
- **Vanilla Brewing Expansion**: the expansion keeps its own recipe containers, and its item-drop dissolving behaviour is protected.
- **Proper Signboards**: signboard rewind compatibility belongs to QuickSL, not the toolbox.

## Reporting issues

Attach `ShiftToolbox.log` with its archives, `ShiftToolbox.settings.xml`, `Player.log`, plus game and mod versions and your mod list.
For rewind problems also attach QuickSL's `PSTools.log`. The settings panel shows the log tail and can copy its path.

## Development

Requires the .NET 8 SDK and the game assemblies; the game path never enters Git.

```powershell
.\scripts\Build.ps1 -GameDir "<game folder>"
.\scripts\Test.ps1 -GameDir "<game folder>"
.\scripts\Deploy.ps1 -GameDir "<game folder>"
```

Joint protocol validation accepts the peer DLL and freezes that copy by SHA256:

```powershell
.\scripts\Test.ps1 -GameDir "<game folder>" -QuickSLDll "<QuickSL.dll>"
```

This mod does not reference QuickSL or its layout assemblies; the two share a panel only through the `IServiceProvider` protocol.
Do not add shared prerequisites, read player saves or relax the declared capabilities; boundaries and protocol details live in `AGENT.md`.
Offline passes do not prove in-game UI or input acceptance.

## License

Released under the [GNU Affero General Public License v3.0](LICENSE). You may use, modify and redistribute it; if you distribute a modified version, or offer one over a network, you must publish the corresponding source under the same license.
