# Window Pin Regression Follow-Up

Date: 2026-11-27. Shift Toolbox 0.0.1 candidate only; no version bump or publish.

## Scope

- Tablet pin button follows the public native closeButton's parent, anchors,
  pivot, dimensions, scale and rotation, to its LEFT. Existing header controls
  are avoided. It no longer guesses a 14px position left of the customer name.
- Tablet badge is a non-raycast title sibling, uses the native title font and
  scale, reserves leading name space, and restores observed geometry on removal.
  It never modifies customer text or hooks RefreshClientHeader, preserving
  faction-name ownership. Controls/badge ignore automatic layout groups.
- Normal-window Shift-middle hit testing uses PixelWindow's logical top-left
  origin and widthPixels instead of an unrelated/zero-sized root rectangle.
- Pinned transforms share a mod-owned container in the native RaisedCanvas.
  Same-parent sibling sorting alone could not cross tablet/floating canvases.
  Native adoption records are released before taking ownership; original parent
  and sibling index are restored on unpin, close, disable and runtime reset.
  World position is preserved; LateUpdate reasserts ordering after native focus
  changes. Later pins are higher. No independent canvas or elevated sorting
  order is added, preserving the native canvas's modal/visibility policy.
- Snapping uses canvas-space comparisons across the pin container boundary;
  trading tablet remains outside snapping scope.
- Pin hint uses the compact native RichText renderer, not a fixed-height CustomUI
  prefab. Chinese/English text remains supported. No trailing empty paragraphs.
- Removed the entire settings Tooltip modification scope heading/body.

## Verification And Limits

68 rule groups, native hooks/configuration contracts, zero-capability official
loader scan, standalone game-Mono fixture and dual-assembly protocol tests are
the automated gates. Added close-scale/left-offset cases and native title-origin
regressions; contracts check the public native family-layer API. These tests do
not instantiate Unity rendering, raycasts or event loops. They cannot establish
visual correctness, modal occlusion, zoom/letterbox drag behavior or actual click
delivery. Do not label this candidate live-accepted until player verification.

## Acceptance

1. Enable the optional pin button: tablet button is beside the LEFT of x,
   appropriately sized at normal/reduced zoom; its hover hint is compact.
2. Shift-middle on storage/machine titles and tablet customer header toggles once.
   Left clicks, Shift-left, item drags and middle without Shift do not pin windows.
3. Pin tablet, focus/open a normal window: tablet remains above it. Reverse the
   pin order of two windows and tablet: latest pin remains highest; native modal
   dialogs remain usable above the pinned layer.
4. Tablet shows one readable brown [置顶]/[PIN], without fighting faction text.
   Test no customer, customer changes, resizing/zoom and hide/reopen.
5. Unpin, close pinned windows, disable pinning, return to menu and rewind: no
   orphan UI, changed position/scale, missing windows or leftover badges.
6. Drag and snap pinned and unpinned machines/storage, with/without Shift;
   check zoom and letterbox layouts. Tablet does not join snapping.
7. Settings bottom ends after diagnostics/status, with no removed-scope gaps.

QuickSL, player settings, saves, other mods and permissions are not in scope.

## Deployment

Build and all listed automated gates passed; zero compiler warnings/errors.
Deployed while game was exited. Receipt:
`out/deploy-20261127-091046/deployment.json`.
DLL SHA256: `6D827BE50F4A94DD44E5F96A92A144ED255B3CC48B53675811AE3F802DF87E01`.
Prior package backed up by deployment script; no commit/publish performed.
