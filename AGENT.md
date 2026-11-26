# Shift Toolbox Development

Independent repository split from QuickSL 0.9.9 (5726538). Author: 米德.
Mod ID: shift.toolbox. Initial version: 0.0.1. Runtime: game Mono / IMod / Harmony.

Do not reference QuickSL DLL or static layouts. This mod must run alone. Integration
uses LoadedMod.Instance as IServiceProvider and a versioned dictionary of delegates.
No third-party DLL or extra runtime capability is required for integration.

Own only ShiftToolbox.settings.xml, ShiftToolbox logs and shift.toolbox.* UI IDs.
Legacy PSTools configuration may be read once using a whitelist; never write it.
No player save edits during development. Build against the configured game directory.
Do not launch the game, deploy, commit or push unless coordinated by the main task.

The user requested separate Git management. Keep this repository self-contained.

## Ownership and workflow

- QuickSL owns rewind, snapshots/static layouts, native save history/actions,
  random reseeding and rewind-specific third-party adapters. Its existing ID,
  installation/configuration filenames and repository stay unchanged.
- Toolbox owns all other prior features, its runner, native settings button,
  standalone settings window, tooltip/window state and utility compatibility.
- Small UI/config/locale/logging helpers are source copies, not another runtime
  dependency. Do not add a common DLL or references to either sibling's project.
- One coordination task may change protocol/migration in both repositories.
  Routine feature work and review can use one conversation per repository.
  Each repo must build/test alone; integration tests take an explicit other DLL.
- Never deploy while the game runs. No push, workshop upload, new permissions,
  version bump or player configuration/save editing without user authorization.
- First local commit is the split baseline, not evidence of live acceptance.

## Protocol v1

Discover enabled peers through public `ModLoader.Mods`; inspect `LoadedMod.Instance`
as `IServiceProvider` and request `typeof(IDictionary<string, object>)`. Verify
`protocol == 1` and `modId`. Only BCL/public game types cross the boundary.
No reflection/dynamic loading, no new ModHelper APIs unavailable in 0.46D.

Toolbox exports `reset: Action`, `mount: Action<CustomUIWindow, RectTransform>`,
`unmount: Action`, `capturing: Func<bool>`, `keys: Func<KeyCode[]>`.
QuickSL exports `busy/loading/capturing: Func<bool>`, `keys: Func<KeyCode[]>`,
`openToolbox: Action`. Discovery polls at 1 Hz; restore reset refreshes immediately.
Reset clears transient automated work/appraisal/detail state before native writes;
its failure must propagate to QuickSL before restore, not be silently ignored.
Unmount failure is UI cleanup only and must not strand the QuickSL panel.

Legacy QuickSL with no protocol suspends toolbox feature execution; settings
remain accessible. Missing QuickSL uses standalone operation. Peer state errors
pause operations and log once per distinct error. Rebinding rejects peer-owned
keys; either Shift counts as the same detail key. Reset-to-default leaves peer
conflicts unbound. Manually colliding persisted XML is not auto-migrated.

## Build, tests, deploy

Use `scripts/Build.ps1`, `scripts/Test.ps1`, `scripts/Deploy.ps1` with `-GameDir` or
`PROBABLY_STOLEN_FULL_DIR`. Optional `Test.ps1 -QuickSLDll <path>` validates both
assemblies' delegates without a hard project dependency.

- Rules: 56 assertions link current production rule sources.
- Contracts: 54 native hooks, native manifest parser, files-only scanner, real
  isolated XML whitelist migration/atomic save, chemical native contracts,
  single/dual/legacy/busy/input/keys states.
- MonoFixture/MonoHost: toolbox-only game Mono test process, including 408
  deterministic harvest allocations. Unity internal-call warnings are a known
  offline-host limitation; never claim those prove live UI correctness.
- Current beta: 1.0.0.16, MVID d927a6e4-ae7a-4e65-a5e2-9f9624c131f3.
  Stable 0.46D original assemblies are unavailable, so not revalidated this round.
- Deploy backs up the previous local package and hashes existing player files.
  Never package bin/obj, test hosts, third-party/game DLLs or build tooling.

Remaining live acceptance: standalone/native settings; dual-panel tabs and scroll;
Chinese/English switching; hotkey capture; representative tools and rewind;
disable/re-enable/restart and report-dismissal notice timing.
