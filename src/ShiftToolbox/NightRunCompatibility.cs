namespace ShiftToolbox
{
    // Source copy of QuickSL's location probe; no optional mod assembly is required.
    internal static class NightRunCompatibility
    {
        // The location stays current through the result screen and the return confirmation.
        internal static bool IsAway => ModHelper.GetCurrentAfterhourLocationId() == "nightrun.run";
    }
}
