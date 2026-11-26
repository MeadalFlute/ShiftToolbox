using System;
using HarmonyLib;

namespace ShiftToolbox
{
    internal static class ToolboxLoadGuard
    {
        private static int _depth;
        internal static bool Active => _depth > 0;
        internal static bool Enter()
        {
            if (!Plugin.Enabled) return false;
            if (_depth++ == 0)
            {
                try { ToolboxRuntime.Clear(); }
                catch (Exception e) { EventLog.Write("[Load] transient UI cleanup failed; native loading continues: " + e); }
            }
            return true;
        }
        internal static void Exit(bool entered) { if (entered) _depth = Math.Max(0, _depth - 1); }
    }
    [HarmonyPatch(typeof(EmporiumEntry), "Start")]
    internal static class ToolboxEntryLoadPatch
    {
        [HarmonyPrefix] private static void Prefix(out bool __state) => __state = ToolboxLoadGuard.Enter();
        [HarmonyFinalizer] private static void Finalizer(bool __state) => ToolboxLoadGuard.Exit(__state);
    }
    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.LoadGame))]
    internal static class ToolboxNativeLoadPatch
    {
        [HarmonyPrefix] private static void Prefix(out bool __state) => __state = ToolboxLoadGuard.Enter();
        [HarmonyFinalizer] private static void Finalizer(bool __state) => ToolboxLoadGuard.Exit(__state);
    }
}
