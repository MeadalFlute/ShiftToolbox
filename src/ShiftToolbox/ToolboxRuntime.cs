using System;
using HarmonyLib;
using UnityEngine;

namespace ShiftToolbox
{
    public sealed class ToolboxRuntime : MonoBehaviour
    {
        private static GameObject _root;
        private string _error;
        internal static void Ensure()
        {
            if (!Plugin.Enabled || _root != null) return;
            _root = new GameObject("ShiftToolbox.Runtime");
            DontDestroyOnLoad(_root);
            _root.AddComponent<ToolboxRuntime>();
            _root.AddComponent<ToolboxPanel>();
        }
        internal static void Clear()
        {
            AppraisalPatch.Reset();
            QuickInspectionPatch.Close();
            ChemistryAutomation.Reset();
            PinnedCompositionTooltip.Disable();
            ForcedItemTooltip.Clear();
            NativeWindowGestures.Disable();
        }
        internal static void Release()
        {
            try { Clear(); }
            finally { if (_root != null) Destroy(_root); _root = null; }
        }
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) CancelInput();
        }
        private void OnApplicationPause(bool paused)
        {
            if (paused) CancelInput();
        }
        private static void CancelInput()
        {
            NativeWindowGestures.CancelInput();
            ToolboxPanel.CancelInput();
            ForcedItemTooltip.Clear();
        }
        private void Update()
        {
            if (!Plugin.Enabled) return;
            try
            {
                ToolboxIntegration.Tick();
                UpdateNotice.Tick();
                if (!ToolboxIntegration.Active) return;
                InspectionLocale.LogState();
                QuickInspectionPatch.Tick();
                NativeWindowGestures.Tick();
                PinnedCompositionTooltip.Tick();
                DialogueSkip.Tick();
                _error = null;
            }
            catch (Exception e) { if (_error != e.ToString()) EventLog.Write("[Runtime] " + e); _error = e.ToString(); }
        }
        private void LateUpdate()
        {
            if (!Plugin.Enabled || !ToolboxIntegration.Active) return;
            NativeWindowGestures.LateTick();
            if (Application.isFocused) ForcedItemTooltip.Tick();
        }
    }
    [HarmonyPatch(typeof(MainMenuUIController), "Awake")]
    internal static class ToolboxMenuPatch { [HarmonyPostfix] private static void Postfix() => ToolboxRuntime.Ensure(); }
    [HarmonyPatch(typeof(InspectionUIManager), "Awake")]
    internal static class ToolboxInspectionBootstrap { [HarmonyPostfix] private static void Postfix() => ToolboxRuntime.Ensure(); }
    [HarmonyPatch(typeof(ModConfigWindow), nameof(ModConfigWindow.Open))]
    internal static class ToolboxNativeSettingsPatch
    {
        [HarmonyPostfix] private static void Postfix(LoadedMod mod, CustomUIWindow __result)
        {
            if (!Plugin.Enabled || mod?.Manifest?.ID != Plugin.Guid || __result == null || !__result.IsAlive) return;
            var window = __result;
            new CustomUIBuilder(CustomUIManager.Instance, window).AddButton(InspectionLocale.Text("打开Shift工具箱", "Open Shift Toolbox"),
                () => { window.Close(); ToolboxPanel.OpenOptions(); }, "shift_toolbox_features");
        }
    }
}
