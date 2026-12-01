using ShiftToolbox;

internal static class WindowSnapTests
{
    internal static void Run(Action<string, Action> test, Action<bool> check)
    {
        test("window pinning accepts Shift-middle only, never double-left clicks", () =>
        {
            check(WindowGestureRules.PinClick(true, true, 1, false, true));
            foreach (bool shift in new[] { false, true })
                foreach (int clicks in new[] { 1, 2, 3 })
                    check(!WindowGestureRules.PinClick(shift, false, clicks, false, true));
        });
        test("alternate window pin gesture remains independent of item detail middle-clicks", () =>
        {
            check(!WindowGestureRules.PinClick(false, true, 1, false, true));
            check(!WindowGestureRules.PinClick(true, true, 2, false, true));
            check(!WindowGestureRules.PinClick(true, true, 1, true, true));
            check(!WindowGestureRules.PinClick(true, true, 1, false, false));
            check(WindowGestureRules.PinClick(true, true, 1, false, true));
        });
        test("title hit test excludes close button, content and outside-window coordinates", () =>
        {
            check(WindowGestureRules.TitleHit(10, -5, 200, 20));
            check(!WindowGestureRules.TitleHit(190, -5, 200, 20));
            check(!WindowGestureRules.TitleHit(10, -50, 200, 20));
            check(!WindowGestureRules.TitleHit(-1, -5, 200, 20));
            check(!WindowGestureRules.TitleHit(10, 1, 200, 20));
            check(!WindowGestureRules.TitleHit(1, -5, 18, 20));
            check(WindowGestureRules.TabletPinWithinDragThreshold(0, 0));
            check(!WindowGestureRules.TabletPinWithinDragThreshold(0.25f, 0));
            check(WindowGestureRules.TabletPinWithinDragThreshold(24, 5));
            check(!WindowGestureRules.TabletPinWithinDragThreshold(25, 5));

        });
        test("snapping defaults require no modifier, optional Shift and master switch stay independent", () =>
        {
            for (int flags = 0; flags < 8; flags++)
            {
                bool enabled = (flags & 1) != 0, requires = (flags & 2) != 0, shift = (flags & 4) != 0;
                check(WindowGestureRules.SnapEnabled(enabled, requires, shift) == (enabled && (!requires || shift)));
            }
        });
        test("pin control matches native close scale and stays to its left", () =>
        {
            check(WindowGestureRules.PinButtonOffset(16, 1) == -18);
            check(WindowGestureRules.PinButtonOffset(40, .5f) == -22);
            check(WindowGestureRules.PinButtonOffset(16, 2) == -34);
            check(WindowGestureRules.PinButtonOffset(16, -1) == -18);
        });
        test("native title hit uses logical top-left coordinates, not the zero-sized root rectangle", () =>
        {
            check(WindowGestureRules.TitleHit(150, -10, 320, 20));
            check(!WindowGestureRules.TitleHit(150, -10, 0, 20));
            check(!WindowGestureRules.TitleHit(150, -21, 320, 20));
            check(!WindowGestureRules.TitleHit(310, -10, 320, 20));
        });
        test("pin markers follow Chinese locales and fall back to English", () =>
        {
            check(WindowGestureRules.PinLabel("zh-CN") == "[置顶]");
            check(WindowGestureRules.PinLabel("zh-TW") == "[置顶]");
            check(WindowGestureRules.PinLabel("en") == "[PIN]");
            check(WindowGestureRules.PinLabel("de") == "[PIN]");
            check(WindowGestureRules.PinLabel(null) == "[PIN]");
        });
        test("pinning toggles off and re-pinning places the window after existing pins", () =>
        {
            var first = new object();
            var second = new object();
            var pins = new List<object>();
            check(WindowGestureRules.TogglePin(pins, first));
            check(WindowGestureRules.TogglePin(pins, second));
            check(pins.SequenceEqual(new[] { first, second }));
            check(!WindowGestureRules.TogglePin(pins, first));
            check(pins.SequenceEqual(new[] { second }));
            check(WindowGestureRules.TogglePin(pins, first));
            check(pins.SequenceEqual(new[] { second, first }));
        });
        test("pinned composition follows item position and flips at the viewport edge", () =>
        {
            check(PinnedTooltipLayout.Place(new PanelBounds(100, 80, 30, 40), 200, 150, 800, 600)
                == new PanelBounds(136, 80, 200, 150));
            check(PinnedTooltipLayout.Place(new PanelBounds(750, 80, 30, 40), 200, 150, 800, 600)
                == new PanelBounds(544, 80, 200, 150));
            check(PinnedTooltipLayout.Place(new PanelBounds(750, 590, 30, 40), 200, 150, 800, 600).Y == 450);
        });
        test("pinned composition clamps negative coordinates without resizing its contents", () =>
        {
            check(PinnedTooltipLayout.Place(new PanelBounds(-90, -30, 20, 20), 200, 150, 800, 600)
                == new PanelBounds(0, 0, 200, 150));
        });
        test("inventory tooltip uses canvas-space item and scaled view bounds", () =>
        {
            // A fixed inventory can have a zero-sized intermediate root. Its origin is not a viewport.
            check(PinnedTooltipLayout.Place(new PanelBounds(350, 438, 30, 40), 200, 150, 800, 600)
                == new PanelBounds(386, 438, 200, 150));
            check(PinnedTooltipLayout.Place(new PanelBounds(700, 550, 45, 60), 300, 225, 800, 600)
                == new PanelBounds(394, 375, 300, 225));
        });
        test("pinning accepts only idle Shift-middle single clicks on eligible targets", () =>
        {
            check(WindowGestureRules.PinClick(true, true, 1, false, true));
            check(!WindowGestureRules.PinClick(false, true, 1, false, true));
            check(!WindowGestureRules.PinClick(true, false, 1, false, true));
            check(!WindowGestureRules.PinClick(true, true, 2, false, true));
            check(!WindowGestureRules.PinClick(true, true, 1, true, true));
            check(!WindowGestureRules.PinClick(true, true, 1, false, false));
        });
        test("pinning refuses left-held, single/group item drag and UI drag independently", () =>
        {
            for (int mask = 0; mask < 16; mask++)
            {
                bool busy = WindowGestureRules.PinInteractionBusy((mask & 1) != 0, (mask & 2) != 0,
                    (mask & 4) != 0, (mask & 8) != 0);
                check(busy == (mask != 0));
                check(WindowGestureRules.PinClick(true, true, 1, busy, true) == (mask == 0));
                check(!WindowGestureRules.PinClick(true, false, 1, busy, true));
            }
        });
        test("pin button bitmap has a fixed pixel grid and visible pin glyph", () =>
        {
            check(PinButtonPixels.Rows.Length == 16);
            check(PinButtonPixels.Rows.All(row => row.Length == 16 && row.All(c => ".#LSPoF".Contains(c))));
            check(PinButtonPixels.Rows.Count(row => row.Contains('P')) >= 8);
        });
        test("window snapping aligns adjacent sides and title edges", () =>
        {
            var result = WindowSnap.Align(new PanelBounds(205, 103, 100, 100),
                new[] { new PanelBounds(100, 100, 100, 100) }, 800, 600);
            check(result == new PanelBounds(200, 100, 100, 100));
        });
        test("window snapping aligns vertical neighbours and preserves size", () =>
        {
            var result = WindowSnap.Align(new PanelBounds(98, 208, 100, 100),
                new[] { new PanelBounds(100, 100, 100, 100) }, 800, 600);
            check(result == new PanelBounds(100, 200, 100, 100));
        });
        test("window snapping ignores distant windows", () =>
        {
            var moving = new PanelBounds(201, 400, 100, 100);
            check(WindowSnap.Align(moving, new[] { new PanelBounds(100, 100, 100, 100) }, 800, 600) == moving);
        });
        test("window snapping uses all four projected screen edges and excludes the inner canvas edge", () =>
        {
            var screen = new PanelBounds(-60, -30, 920, 660);
            var none = Array.Empty<PanelBounds>();
            PanelBounds Align(float x, float y) =>
                WindowSnap.Align(new PanelBounds(x, y, 100, 100), none, 800, 600, screen: screen);
            check(Align(-55, -28) == new PanelBounds(-60, -30, 100, 100));
            check(Align(755, 537) == new PanelBounds(760, 530, 100, 100));
            check(Align(4, 4) == new PanelBounds(4, 4, 100, 100));
            check(WindowSnap.Align(new PanelBounds(-55, 120, 100, 100),
                new[] { new PanelBounds(-58, 220, 100, 100) }, 800, 600, screen: screen).X == -58);
        });
        test("window snapping never introduces out-of-bounds edges", () =>
        {
            var moving = new PanelBounds(0, 0, 100, 100);
            check(WindowSnap.Align(moving, new[] { new PanelBounds(95, 0, 100, 100) }, 800, 600) == moving);
        });
        test("window snapping chooses nearest edge independent of enumeration order", () =>
        {
            var moving = new PanelBounds(205, 100, 100, 100);
            var near = new PanelBounds(100, 100, 100, 100);
            var far = new PanelBounds(98, 100, 100, 100);
            var result = WindowSnap.Align(moving, new[] { far, near }, 800, 600);
            check(result.X == 200 && result.Y == 100);
            check(result == WindowSnap.Align(moving, new[] { near, far }, 800, 600));
        });
    }
}
