# Shift Toolbox Development

## Workspace after the move

- Shift Toolbox is the independent Git repository at
  `D:\Program\GameProject\ProbablyStolen\ShiftToolbox`. Run its Git commands and
  `scripts/Build.ps1` / `scripts/Test.ps1` from this repository.
- QuickSL's repository is the sibling `..\ProbablyStolenMod`. Use an explicit
  frozen peer DLL for joint tests, with no source or build dependency between repos.
- Put new cross-project communication, code review notes and handoffs in
  `D:\Program\GameProject\ProbablyStolen\Signboard` (`..\Signboard` from here).
  Existing records under `research/` and `out/` are historical; old absolute paths
  in deployment receipts describe the original checkout at the time of deployment.
- Source lives in `src/ShiftToolbox`, tests in `tests`, and the tracked package
  manifest in `release/manifest.xml`. Local test logs and frozen DLLs live in `out/`.

## Current development

2026-11-28, 1.0.5 tooltip review follow-up: Item Details (`item_details`) suppresses
water and wine annotations and duplicate power warnings on normal hover for a
working hydroponic machine whose native power status is insufficient. Current
converter forecasts and measured water warnings are retained. Auto naming, the
hold-for-details hint and other machine warnings remain under the regular tooltip
master switch. AdvancedUI still suppresses Toolbox tooltip rendering. The blue
label and green value for hydroponic remaining volume are unchanged: volume sums
all liquid, and mineral percentage uses only water and minerals by design.

`Dialogue.SkipCustomerDialogue` also skips routine greetings when an outgoing
call connects. 1.0.1 only polled native manual advance and stopped at choice
nodes; quick dial often starts at a choice whose text and buttons still have
native delays. Since 1.0.2 the fast path is scoped to `PhoneUIManager.StartPhoneDialog`,
starts the game dialogue at its first safe menu, and shows its native option
buttons immediately. Dialogue after choosing keeps the game's pacing. The Coffee
Delight single greeting uses the existing callback that opens the order window.
Commissary has the same defensive support but has no registered stock number in
the tested 1.0.0.16 game build.
Ringing, introductions, important/scripted branches and other no-choice calls
keep their original timing. No settings or save migration is involved.

1.0.3 closes the tutorial advance hint, checks choice capacity and labels
before accelerating, logs the selected route, and skips the phone-busy probe
when there is no dialogue. The compatibility text now explains the regular
tooltip master switch. Offline fixtures exercise the tooltip dispatch and the
phone completion sequence with test callbacks; Unity timing needs live acceptance.

Verification: release build, 71 rules, 54 native hooks, zero-capability loader scan,
standalone game Mono fixture and the frozen QuickSL protocol test passed.
Deployed 1.0.5 with the game closed; installed DLL and manifest match the build,
117 player files were verified unchanged, and no settings were migrated.
Backup and receipt: `out/deploy-20261128-234223/deployment.json`.
Tooltip review response: `../Signboard/2026-11-28-shift-toolbox-tooltip-1.0.5.md`.
Prior phone review and live acceptance notes:
`../Signboard/2026-11-28-shift-toolbox-code-review-followup.md`.

1.0.5 distribution: `scripts/Package.ps1` now builds the release zip with
`LICENSE` included; `out/ShiftToolbox-1.0.5.zip` ships
`ShiftToolbox/{manifest.xml,ShiftToolbox.dll,LICENSE}` with DLL
`41EFE5FF…A6682` (identical to the deployed build). The published `v1.0.0`
asset is not rewritten.

2026-11-28 live acceptance: the player reported that 1.0.4 behaves correctly in
play (tooltip compatibility and phone greeting fast-forward) and saw no
unexpected behaviour. The report is a player statement, not an enumerated case
list, so the 1.0.4 deployment receipt still records `InGameValidated=false`.
Independent review: `../Signboard/2026-11-28-shift-toolbox-tooltip-1.0.4-review-ds.md`.
1.0.5 still needs a focused in-game check with Item Details enabled.

## Historical development log

2026-11-27 10:39 first GitHub publication: new repository `MeadalFlute/ShiftToolbox`,
`main` = `71cc193`, tag `v1.0.0` with a pre-release (`ShiftToolbox-1.0.0.zip`, 96235
bytes, `E7CFCCD0…`, API digest matches). Local install now runs `0821EB4E…`, identical
to the release asset. No Workshop upload yet; formal split lands about three days later
with new assets and internal testing.

2026-11-27 11:25 AGPL-3.0: `LICENSE` and the zh/en README license sections are
committed; GitHub reports AGPL-3.0. Reuse and modification are welcome; the author
objects to closed-source profiteering from this work but does not object to commercial
use that gives back to the community (AGPL permits selling, derivatives must stay open).
Known gap: the `v1.0.0` zip asset has no LICENSE; include it in the next package build
instead of rewriting the published asset.

2026-11-27 live follow-up: user accepted resize/wrapping and pinning, but checked
child settings did not visually dim with disabled parents. Native Selectable only
controls its target graphic. Each owned toggle row now has a CanvasGroup fading
the entire label/checkbox/checkmark to .45 when an ancestor is off, restoring 1
when enabled. Toggle.interactable remains the input gate; saved isOn is untouched.
Initial build and Update share RefreshSetting; only changed states are written.
71 rules, actual checked/unchecked parent-chain opacity/preference contracts,
52 hooks, zero-capability scan, standalone Mono and frozen-peer tests passed.
Deployed with game exited: out/deploy-20261127-095623/deployment.json;
SHA256 A15D4C6C4E8F12FDA4D1F731928AC17E895E81768E6E39A6B6A1FD7ECB2CA951.
Visual fade itself still needs player acceptance. See settings review receipt.

2026-11-27 settings-layout DS review follow-up: no blockers in original review.
Use SettingRow.Parent as the sole toggle dependency source; native TMP widths and
per-row text measurements are cached, query tokens prepared once per filter,
compatibility messages and capture-key enumeration cached. Pin root/adoption writes
are conditional and unchanged tablet badge geometry skips re-layout; LateUpdate
order checks and native SyncScale remain. Runtime.Release clears owned UI first.
Search memory, extreme-narrow layout, native tooltip refresh, optional-mod polling
and global exception policy were not expanded in this scoped round.
71 rules, actual parent-gate contracts, 52 hooks, zero-capability scan, standalone
Mono and fixed-peer joint tests passed. Peer SHA256 2E7CFF419C3DB58913486680E53C87ADD0CEFC3AD9837C9FF98DEB44BF02C781
is frozen under out/peer-quicksl/<hash>/, not the released hotfix.
Deployed with game exited: out/deploy-20261127-094957/deployment.json;
SHA256 EA4FC351241449ABA390FA9FE6898C3B30F0ADE89C778AD6836203F13862AAD4.
111 player files unchanged, no migration; QuickSL untouched. No live UI validation.
Receipt: research/2026-11-27-settings-layout-review-receipt.md.

2026-11-27 settings-layout follow-up: explanatory labels now register/layout their
native root instead of a nested TMP rect, normalize label padding/alignment, and
measure wrapped text height; compatibility no longer reserves a fixed 96px block.
SettingRow.Parent gives 16px per-level whole-row indentation and non-raycast guide
lines. Appraisal, Shift details, chemistry/composition, snap and pin child options
follow their real parents; unrelated annotations remain independent. Fuzzy search
includes ancestor context and hides empty groups/guides. Width/status/compatibility
relayout preserves scroll; query changes reset scroll. No keys/defaults/migrations
changed. Removed stale README reference to the deleted tooltip-scope footer.
70 rules, actual hierarchy/search contracts, 52 hooks, zero-capability loader scan,
standalone game-Mono and dual-assembly protocol checks passed. No live UI automation.
Deployed after user confirmed exit: out/deploy-20261127-092441/deployment.json;
SHA256 594D264CF0DF2484AE2B7925B2B61562436E131A5F307D278841C0EC1ACA3347.
111 player files unchanged, no settings migration, QuickSL untouched.
Review: research/2026-11-27-settings-layout-review-handoff.md. Earlier pin/canvas
changes still require live acceptance; automated checks do not verify rendering.

2026-11-27 pin regression follow-up supersedes the previous geometry/layer build.
Tablet button now follows public frame.closeButton to its LEFT with native scale;
badge is a title sibling with native title sizing and reserved name space, never
customer-text mutation. PixelWindow title hit testing uses widthPixels and the
logical top-left, not its unrelated root rectangle. Pins share a UI-only container
inside the native RaisedCanvas, with native adoption release and parent/sibling
restoration; LateUpdate maintains cross-family order without a new canvas/order.
Pin hints use compact native RichText. Removed the settings scope section entirely.
68 rules, 52 hooks, native scanner (zero capabilities/issues), standalone Mono and
joint protocol tests passed; Unity geometry/input/letterbox acceptance still needed.
Deployed SHA256 6D827BE50F4A94DD44E5F96A92A144ED255B3CC48B53675811AE3F802DF87E01.
Receipt out/deploy-20261127-091046/deployment.json; QuickSL/settings/saves untouched.
Handoff: research/2026-11-27-pin-layer-regression-handoff.md.

2026-11-27 pin regression follow-up supersedes the earlier placement candidate:
tablet pin control uses NegotiationTabletFrame.closeButton's parent/anchors/size/
scale and sits to its LEFT (user corrected an initial right-side description).
Tablet badge is a title sibling with matching font/scale, reserves its own width,
and restores observed title geometry; clientName.text remains untouched.
PixelWindow pin hit tests use native top-left widthPixels/title height rather
than the root rectangle. Pinned transforms temporarily share an owned container
inside UIFamilyLayer.RaisedCanvas, preserve world placement, native adoption is
released first, and home parent/index are restored on unpin/hide/reset. No new
canvas sorting order or modal layer is introduced. LateUpdate reasserts order;
later pins stay above earlier pins. Snapping compares pinned/unpinned windows
in canvas space, tablet remains excluded. Pin hints use compact native RichText
instead of the fixed-height CustomUI tooltip prefab. Removed settings' entire
Tooltip modification scope section. Live UI acceptance remains required.
Review: research/2026-11-27-pin-layer-regression-handoff.md.

2026-11-27 window-control follow-up: separate pin buttons now use owned 16x16
pixel sprites, follow native close-button geometry on PixelWindows, and avoid
existing header controls. Tablet button/badge keep separate space. Sprites are
created with public texture APIs (no file/reflection capability) and released
on reset/disable; review PNGs live in assets/window-pin, regenerated with
scripts/ExportPinArt.ps1 from PinButtonArt.cs. Snap uses native widthPixels/
heightPixels instead of the root UI rectangle, actual canvas bounds and an
end-of-frame LateUpdate application. Tablet remains outside snapping scope.
NoRename explicitly rejects non-liquid items, preserving other mods' animal/meat
names. Rats to Piggies 2.2's overlapping name hook is not a demonstrated conflict.
66 rules, 52 hooks, eight real snap-config states, scanner and standalone/joint
tests passed. Live snap/pin placement acceptance pending. Deployed DLL SHA256:
553BFE7B3259EE65650B3833062113429D6E709485AB564EBBC4BE7C8277980B;
receipt out/deploy-20261127-084447/deployment.json (111 player files verified).
Review: research/2026-11-27-pin-snap-naming-handoff.md.

2026-11-27 compatibility follow-up supersedes earlier double-click pin defaults:
window pinning is Shift-middle-click ONLY (optional separate button retained).
Windows.PinGesture is retired/ignored, not migrated or used to re-enable double clicks.
AdvancedUI (tinyblack.advancedui.prototype) yields regular/held/forced/pinned tooltip
ownership; Item Details (item_details) alone yields regular tooltip modifications.
Detection uses enabled ModLoader entries, polls with the existing 1Hz integration
tick, never persists effective suppression over configured preferences. The settings
compatibility group explains current suppression. No third-party runtime references.
Forced rendering only runs during drag/equipped-tool/mouse-held interactions, not
idle Shift hover. Tablet pinning owns a separate non-raycast badge, never writes
clientName or patches RefreshClientHeader. Baseline unpinned name flicker is not
claimed fixed without live verification of the other mods.
Removed PlayerStore.LoadGame Harmony patch; official OnGameLoadedInit cleans UI
and guards the remaining synchronous load frame. EmporiumEntry guard and peer reset
remain. Native save files and language state are not read/written.
65 rules, 52 native hooks and standalone/joint Mono passed. Actual Conflict Scanner
DLL comparison reproduced old savewrite|PlayerStore|LoadGame and excluded it from
the new build; official scanner still has zero capabilities/findings/pending/errors.
Review/deployment details: research/2026-11-27-tooltip-window-compatibility-handoff.md.
Deployed after player saved/exited; installed SHA256 verified:
C91E2505D4EE6F4E3A0193D62EB746992F09F02497041EC189080E7A9C02E136.
Receipt out/deploy-20261127-083058/deployment.json; 111 player files verified,
no settings migration, QuickSL unchanged. Supersedes the earlier deployment below.
Live tooltip/tablet acceptance remains pending; no new shutdown scheduled.

2026-11-27 tooltip follow-up: Tooltips.ModifyRegular and Tooltips.ItemDetails both
default true and remain independent. Regular master gates late tooltip additions,
name replacement and details hints, not trade labels or automated chemistry actions.
Details master gates held-key/forced rendering, faucet visibility and BuildDetails,
so disabling also removes pinned details. Scope explanation is at settings bottom.
Latest deployed DLL F0F2970728ECB81DAE85703D4AD2B75E50B9E8073766CC339BF75E2D826E4E22;
receipt out/deploy-20261127-014917/deployment.json supersedes earlier toolbox hash.
Build/rules/contracts/Mono fixture passed, including four independent master states.

2026-11-27 candidate deployed alongside split QuickSL; neither repo committed/pushed.
Settings now have a fixed fuzzy search header and grouped scrolling rows. Search
focus participates in cross-mod input suppression. Window defaults: snap without
Shift, title-bar double left click to pin, separate pin button disabled. Alternative
pin gesture is Shift+middle click; item detail pinning remains Shift+middle click.
New keys: Windows.SnapRequiresShift, Windows.PinGesture, Windows.PinButton.
Restore reset destroys owned window controls and clears pin state. No new capability.
Rules 63, native contracts 54 hooks, standalone/joint Mono fixtures passed; no live
UI acceptance this round. Handoff: research/2026-11-27-window-settings-handoff.md.

Independent repository split from QuickSL 0.9.9 (5726538). Author: 米德.
Mod ID: shift.toolbox. Version: 1.0.5. Runtime: game Mono / IMod / Harmony.

Do not reference QuickSL DLL or static layouts. This mod must run alone. Integration
uses LoadedMod.Instance as IServiceProvider and a versioned dictionary of delegates.
No third-party DLL or extra runtime capability is required for integration.

Own only scoped ModData/shift_toolbox files and shift.toolbox.* UI IDs.
Use ModHelper scoped data APIs; manifest Capabilities is empty. No direct file IO.
Legacy preferences are imported once through a validated QuickSL protocol whitelist;
never read or write the unrestricted root PSTools configuration from runtime code.
No player save edits during development. Build against the configured game directory.
Do not launch the game, commit or push unless coordinated by the main task.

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
- Deploy the verified build to the local game after each round that changes the
  mod. Never deploy while the game runs. No push, Workshop upload, new permissions,
  or player configuration/save editing without user authorization.
- First local commit is the split baseline, not evidence of live acceptance.

## Protocol v1

Discover enabled peers through public `ModLoader.Mods`; inspect `LoadedMod.Instance`
as `IServiceProvider` and request `typeof(IDictionary<string, object>)`. Verify
`protocol == 1` and `modId`. Only BCL/public game types cross the boundary.
No reflection/dynamic loading, no new ModHelper APIs unavailable in 0.46D.

Toolbox exports `reset: Action`, `mount: Action<CustomUIWindow, RectTransform>`,
`unmount: Action`, `capturing: Func<bool>`, `keys: Func<KeyCode[]>`.
QuickSL exports `busy/loading/capturing: Func<bool>`, `keys: Func<KeyCode[]>`,
`openToolbox: Action`. Both optionally export `panelKey: Func<KeyCode>` and
`actionKeys: Func<KeyCode[]>`; QuickSL also exports a whitelist-only
`legacySettings: Func<IDictionary<string, string>>`. Validate protocol/modId first.
Discovery polls at 1 Hz; restore reset refreshes immediately.
Reset clears transient automated work/appraisal/detail state before native writes;
its failure must propagate to QuickSL before restore, not be silently ignored.
Unmount failure is UI cleanup only and must not strand the QuickSL panel.

Legacy QuickSL with no protocol suspends toolbox feature execution; settings
remain accessible. Missing QuickSL uses standalone operation. Peer state errors
pause operations and log once per distinct error. Rebinding rejects peer-owned
action keys; a shared panel key is allowed and QuickSL alone consumes it.
Either Shift counts as the same detail key. Reset-to-default leaves peer
conflicts unbound. Manually colliding persisted XML is not auto-migrated.

## Settings and storage

- Default panel key is F8 in the main menu and in-game. One-time
  Migration.PanelDefaultF8 upgrades missing/early None bindings, keeps custom keys,
  and does not undo an explicit None after migration.
- Native settings register WaterQuality.Enabled and Chemistry.Enabled so the
  game's gear is enabled. The patched page adds Open Shift Toolbox. XML wins at
  startup; changes mirror both ways and callbacks unsubscribe on disable.
- Scoped files live in <persistentDataPath>/ModData/shift_toolbox/.
  Settings save backs up the last known good XML before writing; this is NOT an
  atomic rename. Missing/corrupt primary tries .bak; corrupt primary is preserved
  as .unreadable-<UTC timestamp>, and unrecoverable files warn and use defaults.
- Delayed protocol import updates bound entries but never overwrites explicit
  toolbox preferences or player changes. No peer means standalone defaults;
  importing remains pending until compatible QuickSL is enabled. Defaults written
  to XML become explicit on the next load: later import will not replace them.
  Same-session delayed import is tested; cross-restart provenance is not tracked.
- Deploy.ps1 can copy a pre-scoped local candidate XML only when the scoped target
  is absent; it backs up/validates/hashes the copy and leaves the source intact.
  This is deployment migration, not a runtime permission requirement.
- Log uses scoped read/write APIs (no append API), bounded to 256 KiB plus three
  archives. Keep routine logging sparse; report errors through the game's ModLog.

## Build, tests, deploy

Use `scripts/Build.ps1`, `scripts/Test.ps1`, `scripts/Deploy.ps1` with `-GameDir` or
`PROBABLY_STOLEN_FULL_DIR`. Optional `Test.ps1 -QuickSLDll <path>` validates both
assemblies' delegates without a hard project dependency.

- Package: `scripts/Package.ps1` builds `out/ShiftToolbox-<version>.zip` from the
  built DLL, the tracked manifest and `LICENSE`, so every distributed package
  carries the AGPL-3.0 text beside the binaries (this closes the `v1.0.0` asset
  gap; the published `v1.0.0` zip itself is left as released). It reads
  `ModVersion` from the manifest, refuses to run when an input is missing, and
  prints the DLL and ZIP SHA-256. `-SkipBuild` packages an existing Release build.

- Rules: 56 assertions link current production rule sources.
- Contracts: 54 native hooks, native manifest parser, zero-capability scanner,
  isolated scoped XML/backup recovery, whitelist/delayed import and live bindings,
  native settings gear/two-way mirror/unsubscribe, chemical native contracts,
  single/dual/legacy/busy/input/keys states.
- MonoFixture/MonoHost: toolbox-only game Mono test process, including 408
  deterministic harvest allocations. Unity internal-call warnings are a known
  offline-host limitation; never claim those prove live UI correctness.
- Current beta: 1.0.0.16, MVID d927a6e4-ae7a-4e65-a5e2-9f9624c131f3.
  Stable 0.46D original assemblies are unavailable, so not revalidated this round.
- Deploy backs up the previous local package and hashes existing player files.
  Never package bin/obj, test hosts, third-party/game DLLs or build tooling.

Basic standalone/shared-panel and rewind acceptance was reported by the player;
this is not exhaustive localization/gesture/lifecycle coverage. The coordinated
review entry is research/2026-11-26-feature-split-review-handoff.md. Known review
boundaries include cross-mod conflicts after same-mod key swaps and persistence
of default-setting provenance across standalone restarts. No production edits,
deployment, commit, push or version bump were made while preparing that review.
The installed QuickSL has reverted to legacy DF901AB7..., not split 977E9E6D...;
do not silently overwrite it or use it as the candidate integration artifact.

Versioning: bump the patch number once per round that changes the mod (for
example, 1.0.0 to 1.0.1). Keep `Plugin.Version`, the project version and
`release/manifest.xml` in sync, then test and deploy the new build. Status and
review rounds without mod changes do not bump it. A Workshop push bumps the
middle number and resets the patch to 0, and is mirrored as a GitHub release
with the same version so players can roll back.
