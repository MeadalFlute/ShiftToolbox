namespace ShiftToolbox
{
    internal static class TooltipCompatibilityRules
    {
        internal static bool Regular(bool configured, bool advancedUi) => configured && !advancedUi;
        internal static bool Annotations(bool regular, bool itemDetails) => regular && !itemDetails;
        internal static bool Details(bool configured, bool advancedUi) => configured && !advancedUi;
        internal static bool HeldDetails(bool enabled, bool betterTooltips, bool equipped)
            => enabled && (!betterTooltips || equipped);
        internal static bool Force(bool held, bool dragging, bool equipped, bool mouseHeld)
            => held && (dragging || equipped || mouseHeld);
    }

#if MONO
    internal static class TooltipCompatibility
    {
        internal const string AdvancedUiId = "tinyblack.advancedui.prototype";
        internal const string ItemDetailsId = "item_details";
        internal const string BetterTooltipsId = "amres.sectioned_tooltips";
        internal static bool AdvancedUi { get; private set; }
        internal static bool ItemDetails { get; private set; }
        internal static bool BetterTooltips { get; private set; }
        internal static void Refresh()
        {
            bool advanced = OptionalModCompatibility.IsRunning(AdvancedUiId);
            bool details = OptionalModCompatibility.IsRunning(ItemDetailsId);
            bool better = OptionalModCompatibility.IsRunning(BetterTooltipsId);
            if (AdvancedUi == advanced && ItemDetails == details && BetterTooltips == better) return;
            AdvancedUi = advanced; ItemDetails = details; BetterTooltips = better;
            EventLog.Write("[TooltipCompatibility] advancedUI=" + advanced + " itemDetails=" + details + " betterTooltips=" + better
                + "; AdvancedUI suppresses all Toolbox tooltips; Item Details suppresses water/wine annotations and duplicate hydroponic power warnings; Better Item Tooltips suppresses ordinary held details and the hint, with equipped-tool details retained; saved preferences unchanged.");
        }
        internal static void Reset() { AdvancedUi = false; ItemDetails = false; BetterTooltips = false; }
    }
#endif
}
