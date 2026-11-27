namespace ShiftToolbox
{
    internal static class TooltipCompatibilityRules
    {
        internal static bool Regular(bool configured, bool advancedUi, bool itemDetails)
            => configured && !advancedUi && !itemDetails;
        internal static bool Details(bool configured, bool advancedUi) => configured && !advancedUi;
        internal static bool Force(bool held, bool dragging, bool equipped, bool mouseHeld)
            => held && (dragging || equipped || mouseHeld);
    }

#if MONO
    internal static class TooltipCompatibility
    {
        internal const string AdvancedUiId = "tinyblack.advancedui.prototype";
        internal const string ItemDetailsId = "item_details";
        internal static bool AdvancedUi { get; private set; }
        internal static bool ItemDetails { get; private set; }
        internal static void Refresh()
        {
            bool advanced = OptionalModCompatibility.IsRunning(AdvancedUiId);
            bool details = OptionalModCompatibility.IsRunning(ItemDetailsId);
            if (AdvancedUi == advanced && ItemDetails == details) return;
            AdvancedUi = advanced; ItemDetails = details;
            EventLog.Write("[TooltipCompatibility] advancedUI=" + advanced + " itemDetails=" + details
                + "; regular tooltips yield to either; held/forced/pinned details yield to AdvancedUI; saved preferences unchanged.");
        }
        internal static void Reset() { AdvancedUi = false; ItemDetails = false; }
    }
#endif
}
