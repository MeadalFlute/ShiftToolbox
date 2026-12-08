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

2026-12-08, 1.0.25: unavailable auto blend stays visible as a dim, unchecked
toggle without changing the stored preference. Its indented help credits the
native feature only when the game exposes its auto blend API. The settled
container audit confirmed that the game's per-tick reaction skip is disabled
by the existing hooks, but unchanged liquid snapshots can still avoid a
refresh. No reaction hook changes this round.
79 rules, 56 hook contracts, zero-capability scan, game Mono and frozen QuickSL
passed against 1.0.1.2. Unity UI has not been checked in-game.
Deployed: `out/deploy-20261208-193745/deployment.json`.

## 1.0.24 development

2026-12-08, 1.0.24: the 1.0.1.x purifier forecast follows native proportional
removal and registry order for rounding ties; older builds keep priority groups.
Smart extrusion checks the optional native recipe purity rule before resolving
ambiguity, and keeps the 70% toolbox threshold. Beta disables its settled
container reaction shortcut while Shift Toolbox's chemistry hooks are present,
even with rapid reactions off. Keep that limitation in the release notes.
79 rules, 56 hook contracts, zero-capability scan, game Mono and frozen QuickSL
passed against 1.0.1.2. No new Unity gameplay or stable executable run.
Deployed: `out/deploy-20261208-192210/deployment.json`. Review:
`../Signboard/2026-12-08-shift-toolbox-1.0.24-beta-api-review-followup.md`.

## 1.0.23 development

2026-12-08, 1.0.23: the installed open beta reports 1.0.1.2 and its
MachineBlender implements native auto blend. Toolbox auto blend now only
runs on supported stable 0.46D. Beta and unknown versions leave placement
and blending to the game and show an explanation in settings without
changing the saved preference. The manifest also declares 1.0.1.2.
78 rules, 56 hook contracts, game Mono and installed QuickSL peer passed
against the local beta. No fresh Unity gameplay check or stable executable
run this round. Deployed: `out/deploy-20261208-185652/deployment.json`.
Release notes (changes beginning with 1.0.20):
`../Signboard/2026-12-08-shift-toolbox-release-notes-since-1.0.19.md`.

## 1.0.22 development

2026-12-06, 1.0.22: review follow-up. Test the group prefix planner with
multiple eligible residents, a mismatched ingredient, and a native tail.
Group `commitEndReasons` reports only submission timing since 1.0.20.
The native tail refreshes presentation; if removed or aborted, the next
native update does so. Live volume, remaining items and label/sprite parity
are still pending; the 1.0.20 log only proves timing and path selection.
77 rules, 56 hooks, Workshop metadata, game Mono and frozen QuickSL passed.
Deployed: `out/deploy-20261206-002653/deployment.json`. Review:
`../Signboard/2026-12-06-shift-toolbox-1.0.22-review-followup.md`.

## 1.0.21 development

2026-12-05, 1.0.21: accept Pawnshop Billboards 1.0.63 alongside 1.0.54 for
the single-drop blend audit. The reviewed prefix on SyncModifiedState and
ValidateShapeState only marks the hanging-tree snapshot dirty. The group
algorithm is unchanged. 76 rules, 56 hooks, installed Workshop callback
metadata, game Mono and frozen QuickSL passed. Deployed:
`out/deploy-20261205-230225/deployment.json`.

1.0.20 live acceptance at 22:58:14: 13 ingredients in 135.8 ms (12 direct,
1 native tail, no fallback; 1495.7 ms previously for 13 ingredients).
Both logs show no blend errors for that sample with Billboards 1.0.63
running. See `../Signboard/2026-12-05-shift-toolbox-1.0.21.md`.

## 1.0.20 development

2026-12-05, 1.0.20: Better Item Tooltips (`amres.sectioned_tooltips`) suppresses
ordinary held details and the hint, retaining the equipped-tool gesture
and other existing tooltip rules. Group stirring no longer audits third-party
patch identities. It writes ordinary liquid results at synchronous transfer
boundaries, keeping one real grid resident per machine for the final native
blend. The audited path below still applies to single drops. See
`../Signboard/2026-12-05-shift-toolbox-1.0.20.md` for live checks and limits.
76 rules, 56 hook contracts, installed Workshop metadata, game Mono tag
write/rollback and frozen QuickSL passed. Live UI and group timing are pending.
Deployed: `out/deploy-20261205-225331/deployment.json`.

## 1.0.19 development

2026-12-01, 1.0.19: DS review follow-up. Retained pin layers never become a
window's restore parent; prune those layers once empty without destroying
unrestored windows. Zero drag threshold accepts an unmoved pointer only.
The log now reports `commitEndReasons` alongside the direct commit count
and sizes. Simplified Chinese copy explicitly names the trade panel gesture.
75 rules, 56 hook contracts, Workshop metadata, game Mono and frozen QuickSL
passed. Deployed: `out/deploy-20261201-210108/deployment.json`.
Review: `../Signboard/2026-12-01-shift-toolbox-1.0.19-review-followup.md`.

Blend coverage boundary: the 62-item live log observed single-item commits;
it does not verify synchronous multi-state label callback replay or rollback.
A later drain can see multiple eligible items already in the input grid,
for example after loading ingredients at night with auto-blend unavailable.
The planner and milestone rules are tested, but actual replay, exceptions
and rollback through Unity callbacks remain unverified. Do not queue the
work across Unity frames.

## 1.0.18 development

2026-12-01, 1.0.18: after the player confirmed the title click worked in 1.0.17,
Shift+middle now works across the visible negotiation tablet, including its
controls. Both ends of the gesture must hit the same topmost tablet.
Regular PixelWindows still require their title bar. Full offline suite passed;
the expanded Unity hit area needs a live check. Deployed:
`out/deploy-20261201-204713/deployment.json`. Review:
`../Signboard/2026-12-01-shift-toolbox-1.0.18-review.md`.

## 1.0.17 development

2026-12-01, 1.0.17: the player reported that Shift+middle did not pin the
negotiation tablet. Track the middle press and release over the topmost
tablet name/badge rect, excluding selectable controls and drag motion.
This avoids requiring Unity to deliver both pointer events to the tablet
root. Stock PixelWindow gesture hooks and the optional pin button remain
unchanged. Offline suite passed (75 rules, 56 contracts, Workshop metadata,
game Mono and QuickSL); actual tablet hits still need live confirmation.
Receipt: `out/deploy-20261201-204257/deployment.json`.

1.0.16 live acceptance: 62 coffee beans took 247.1 ms, all 62 direct, no
native blending, `splits=accept-boundary:62`. Keep the original synchronous
placement boundary; no chemistry change in 1.0.17.

## 1.0.16 development

2026-12-01, 1.0.16: DS review follow-up. The test script detects the local Steam
Workshop library (or accepts explicit input); absent fixtures report a skip.
Synchronous blend boundaries are unchanged; group logs record first/largest
commit size and split reasons. One machine's exception no longer aborts the
rest of the queue, and failures are not retried on a later frame. Reposition
the visible brief as nearby notices appear, preserve its details when
settings are unavailable during Night Run, and log and retire pin roots
that still contain unrestored windows. 75 rules, 56 contracts, zero
capabilities, installed callback metadata, game Mono and frozen QuickSL
passed. Deployed; new diagnostics and Unity window checks need live testing.
Receipt: `out/deploy-20261201-203452/deployment.json`. Review follow-up:
`../Signboard/2026-12-01-shift-toolbox-1.0.16-review-followup.md`.

## 1.0.15 development

2026-12-01, 1.0.15: the 1.0.14 log showed 45 items at 4301.7 ms,
4208.1 ms in native blending, with zero direct commits. Its two reported
blockers were both Pawnshop Billboards 1.0.54's hanging-item snapshot
prefix, on GameItem.SyncModifiedState and ValidateShapeState. The reviewed
prefix only invalidates the billboard cache for items in a hanging tree.
The fast path still calls the patched refresh methods; the exact prefix
is admitted on those two targets. Use one part-tag order across planning,
read comparison, and commit. The game-Mono fixture checks the five Workshop
patch sets together and runs the direct planner with game item/tag objects
for coffee, keeping special ore on the native path. 75 rules and 56 hook
contracts passed. Deployed; Unity drag timing still pending.
Receipt: `out/deploy-20261201-183810/deployment.json`. Details:
`../Signboard/2026-12-01-shift-toolbox-blend-billboards.md`.

## 1.0.14 development

2026-12-01, 1.0.14: ordinary prefixes/postfixes on the five audited liquid
read APIs no longer require an allowlisted module. Compare their actual
results against the input and container state before batching and after the
tentative final write; restore original tags on mismatch before consuming
inputs. The batch path also works without Pen. Native label-dependent
transitions can split a commit, as can grid placement boundaries. Recipe
and mutation hooks still require review, as do transpilers and inner hooks.
This is a read consistency check, not proof of arbitrary hook behavior.
75 rules, 56 hook contracts, real Workshop callback metadata, game Mono and
frozen QuickSL tests passed. Deployed; live timing pending. Receipt:
`out/deploy-20261201-183023/deployment.json`. Details:
`../Signboard/2026-12-01-shift-toolbox-blend-read-hooks.md`.

## 1.0.13 development

2026-12-01, 1.0.13: 1.0.12's 45-item drag took 4328.1 ms, 4239.2 ms in
the native blend. Machine Status Badges 1.0.26's scoped tag-read prefix
blocked all 45 items. Verified it returns the same tag value or default,
while omitting missing-key insertion during badge reads. Admitted the
reviewed prefix and expanded inspection to report all blockers. Tested
real callback metadata for Badges, Pen, Water Tank Visualizer and Vanilla
Chemistry Expansion together. Receipt: `out/deploy-20261201-182823/deployment.json`.

## 1.0.12 development

2026-12-01, 1.0.12: the 1.0.11 live run did not enter the Pen path:
Harmony method inspection by name threw on overloaded GameItem tag accessors.
A 52-item drop took 4756.9 ms, 4649.4 ms inside the native blend path.
Resolve the string overloads explicitly and exercise inspection against the real
game DLL in the Mono fixture. For the reviewed Pen label hooks, compute all
eligible ingredients in the current grid run in memory before committing the
bottle and consuming the inputs. Publish at most four water feature states
and refresh the sprite once per commit. Grid placement boundaries can split
a large drop; logs count both ingredients and `directCommits`.

75 rules, 56 hook contracts, loader scan, game Mono and frozen QuickSL tests
passed. Installed with the game closed; live timing pending.
Receipt: `out/deploy-20261201-182055/deployment.json`; package:
`out/ShiftToolbox-1.0.12.zip`. Details:
`../Signboard/2026-12-01-shift-toolbox-pen-batch.md`.

## 1.0.11 development

2026-12-01, 1.0.11: the 1.0.10 live log showed 45-item auto-blend at
2711.5 ms, including 2633.0 ms in native blending. Pen QoL's water-label
prefix blocked direct blending for all 45 items. For the reviewed Pen 1.2.1
prefix/postfix pair, replay the first addition, first two purity changes and
final state as needed through the installed hooks. This keeps the native
purity mismatch effects and Pen's final labels while updating the bottle
sprite once per ingredient. Unreviewed hooks and special handling still
use the native path. Group logs include a `penCompatible` count.

Build, rules, 56 native hook contracts, loader scan, game Mono fixture and
frozen QuickSL protocol passed. Installed with the game closed; DLL and manifest
match and 121 player files were unchanged. Live timing is pending.
Receipt: `out/deploy-20261201-181248/deployment.json`; package:
`out/ShiftToolbox-1.0.11.zip`. Evidence and live check:
`../Signboard/2026-12-01-shift-toolbox-pen-blend.md`.

## 1.0.10 development

2026-12-01, 1.0.10: the 1.0.9 session had verbose logging off, so its blend
time cannot be recovered. Inspection found that the active WaterTankVisualizer
2.2.59 sprite postfix blocked direct blending for every bottle. The reviewed
build can now refresh its sprites once, while supported bottles with active or
unknown label sync preserve per-add native handling. Other unreviewed patches
still fall back, including Pen QoL's per-add water-label synchronization.
Slow group drops log direct/native time, remaining drag time and fallback causes
without verbose logging. Nutrient naming already counted microbes and organic
waste; the combined 1% gate now uses water as its denominator, while the mineral
ratio still uses water plus minerals.

Release build, 74 rules, 56 native hooks, zero-capability scan, standalone
game Mono and frozen QuickSL protocol passed. Installed with the game closed.
Receipt: `out/deploy-20261201-175811/deployment.json`; package:
`out/ShiftToolbox-1.0.10.zip`. Details and live check:
`../Signboard/2026-12-01-shift-toolbox-blend-followup.md`.

## 1.0.9 development

2026-12-01, 1.0.9: automated blending computes the native ten-round loss,
amount and temperature updates in memory from the live liquid registry, then
validates and refreshes the bottle once per ingredient. Group drops still free
input slots and check capacity between ingredients. Custom blend hooks, unusual
containers and ambiguous intermediate purity state use the native entry point.
The reviewed Vanilla Chemistry Expansion 1.11.1 hooks are allowed only on
unaffected items; its ore, strain and meat-vial paths stay native.
Rapid reactions are capped at 325 steps per frame. Premium reagents count
heavy metals and cap the chemical contaminant contribution at 0.7%, with
a 1% combined limit. Without chemical contamination the heavy metal limit
changed from less than 0.1% to no more than 1%. Hydroponics retains the six direct native penalties; sugar and starch
are not among them. Equipped-use tooltips use the same naming gate as drag
tooltips. Native floating windows also snap to the physical game viewport.

Release build, 74 rules, 56 native hooks, zero-capability scan, game Mono
fixture and frozen QuickSL peer protocol passed. Installed with the game closed;
DLL and manifest match, 121 player files unchanged.
Receipt: `out/deploy-20261201-174614/deployment.json`.
Package: `out/ShiftToolbox-1.0.9.zip`.
Review and live test checklist: `../Signboard/2026-12-01-shift-toolbox-1.0.9.md`.
Chinese Workshop copy and photo placement are in `../Signboard`; final assets
are in `../工坊素材/工坊成品`. Nothing has been uploaded.

## 1.0.8 development

2026-12-01, 1.0.8: The Long Night compatibility uses the public
`ModHelper.GetCurrentAfterhourLocationId()` to cover destination selection, combat,
results and return confirmation while `nightrun.run` is current. Only a visible
standalone Toolbox window is temporarily hidden; after returning, the same live
window resumes without reopening a panel that was already closed. Panel open
requests and capture/search input are suppressed while away. QuickSL 1.0.2 owns
the shared window's visibility; the Toolbox leaves that window under its control.

Release build, 72 rules, 55 native hooks, zero-capability loader scan, game Mono
fixture and frozen QuickSL 1.0.2 protocol passed on the local 0.46D install.
The fixture checks the real location API and open-request gate without Unity UI.
Deployed with the game closed; DLL and manifest match the package, 121 player files
unchanged, no settings migration. Receipt: `out/deploy-20261201-144750/deployment.json`.
Local package: `out/ShiftToolbox-1.0.8.zip`. Review and pending live checks:
`../Signboard/2026-12-01-shift-toolbox-long-night.md`.

## 1.0.7 development

2026-12-01, 1.0.7: restored the QuickSL-style blue text and whole-banner click
target. The details page links to settings, and F8 settings can reopen the brief.
The content revision stays the same so previously acknowledged copies do not repeat.
Keep pinned PixelWindows out of native re-adoption, restore them to a real window
parent, and only destroy an empty pin root. Refresh the trading tablet's native drag
canvas on reparent. Focus loss/pause cancels Toolbox's pending pointer/keyboard
input. The Steam overlay symptom has no confirmed cause; live checks for banner
hit targets, scaled tablet drag, unpin, and closing the overlay remain open.

Conflict Scanner 1.7.0 labels shared `GameItem.CanTarget` hooks as “item prices
& shapes.” Thermo Cellar 1.6.7 handles metal/electronics on the stock wine rack;
Toolbox handles VBE brewing ingredients on different targets and does not patch
native price or shape methods. Details and live checks:
`../Signboard/2026-12-01-shift-toolbox-window-followup.md`.

Release build, 72 rules, 55 native hooks, zero-capability loader scan, game Mono
fixture and frozen QuickSL protocol passed. Deployed with the game closed; DLL
and manifest match, 121 player files unchanged, no settings migration. Receipt:
`out/deploy-20261201-143348/deployment.json`. Local package:
`out/ShiftToolbox-1.0.7.zip`. Workshop captures are in `../工坊素材`.

## 1.0.6 development

2026-12-01, 1.0.6: replaced the old split announcement with a short guide to
appraisal, dialogue, item details, chemistry, machines and windows. A fresh
brief is announced when the shop is ready, including with split QuickSL; the
existing banner stack and acknowledgement timing are reused. The brief has a
direct settings button, and the settings page can reopen it. Acknowledgement
tracks the content revision in the existing scoped key. Bump the revision when
publishing a new brief so a patch with the same text does not repeat it.

Release build, 72 rules, 54 native hooks, zero-capability loader scan, game Mono
fixture and frozen QuickSL protocol passed. Deployed with the game closed;
installed DLL and manifest match the build, 118 player files unchanged, no
settings migration. Receipt: `out/deploy-20261201-081037/deployment.json`.
Local package: `out/ShiftToolbox-1.0.6.zip`. In-game banner layout and settings
navigation still need acceptance, standalone and with split QuickSL.

Workshop Chinese BBCode draft and art plan are in Signboard:
`2026-12-01-shift-toolbox-workshop-zh.txt` and `2026-12-01-shift-toolbox-workshop-art.md`.
The English Workshop copy follows approval of the Chinese draft. No upload yet.

## Earlier development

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
Mod ID: shift.toolbox. Version: 1.0.10. Runtime: game Mono / IMod / Harmony.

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

`Test.ps1 -WorkshopRoot <path>` (or `SHIFT_BLEND_WORKSHOP`) points to
the Steam Workshop content folder, which must contain the five reviewed
`<workshopId>/<mod>.dll` paths listed in the script. Otherwise `Test.ps1`
auto-detects `steamapps/workshop/content/4348910` next to the game's library
and reports a skip if the fixture is unavailable. `out/blend-followup`
contains decompiled reference material, not an input directory.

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
