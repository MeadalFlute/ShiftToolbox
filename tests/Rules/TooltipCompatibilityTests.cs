using ShiftToolbox;

internal static class TooltipCompatibilityTests
{
    internal static void Run(Action<string, Action> test, Action<bool> check)
    {
        test("Item Details suppresses annotations only; AdvancedUI suppresses all tooltip changes", () =>
        {
            for (int flags = 0; flags < 8; flags++)
            {
                bool configured = (flags & 1) != 0, advanced = (flags & 2) != 0, details = (flags & 4) != 0;
                bool regular = TooltipCompatibilityRules.Regular(configured, advanced);
                check(regular == (configured && !advanced));
                check(TooltipCompatibilityRules.Annotations(regular, details) == (configured && !advanced && !details));
                check(TooltipCompatibilityRules.Details(configured, advanced) == (configured && !advanced));
            }
        });
        test("forced tooltip rendering never competes with normal idle hover", () =>
        {
            for (int flags = 0; flags < 16; flags++)
            {
                bool held = (flags & 1) != 0, dragging = (flags & 2) != 0,
                    equipped = (flags & 4) != 0, mouse = (flags & 8) != 0;
                check(TooltipCompatibilityRules.Force(held, dragging, equipped, mouse) == (held && (dragging || equipped || mouse)));
            }
        });
        test("Better Item Tooltips leaves held details available only with an equipped tool", () =>
        {
            check(TooltipCompatibilityRules.HeldDetails(true, false, false));
            check(!TooltipCompatibilityRules.HeldDetails(true, true, false));
            check(TooltipCompatibilityRules.HeldDetails(true, true, true));
            check(!TooltipCompatibilityRules.HeldDetails(false, true, true));
        });
    }
}
