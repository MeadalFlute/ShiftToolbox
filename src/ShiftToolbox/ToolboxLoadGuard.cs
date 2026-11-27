using System;
using HarmonyLib;

namespace ShiftToolbox
{
    internal static class ToolboxLoadGuard
    {
        private static int _depth;
        private static int _loadFrame = -1;
        private static bool _subscribed;
        internal static bool Active => _depth > 0 || _loadFrame >= 0 && _loadFrame == CurrentFrame();
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static int CurrentFrame() => UnityEngine.Time.frameCount;
        internal static void Enable()
        {
            if (_subscribed) return;
            ModHook.OnGameLoadedInit += NativeLoading;
            _subscribed = true;
        }
        internal static void Disable()
        {
            if (_subscribed) ModHook.OnGameLoadedInit -= NativeLoading;
            _subscribed = false; _depth = 0; _loadFrame = -1;
        }
        private static void NativeLoading()
        {
            // LoadGame is synchronous; protect its remaining callbacks without hooking save IO.
            // A failed load cannot strand the guard beyond this frame.
            _loadFrame = UnityEngine.Time.frameCount;
            try { ToolboxRuntime.Clear(); }
            catch (Exception e) { EventLog.Write("[Load] transient UI cleanup failed; native loading continues: " + e); }
        }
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
}
