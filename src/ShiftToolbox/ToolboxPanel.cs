using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftToolbox
{
    public sealed class ToolboxPanel : MonoBehaviour
    {
        private const string WindowId = "shift.toolbox.settings";
        private static ToolboxPanel _instance;
        private static bool _openRequested;
        private CustomUIWindow _window;
        private GameObject _page;
        private RectTransform _content;
        private bool _standalone;
        private float _height;
        private string _locale;
        private string _error;
        private float _retryAt;
        private Plugin.HotkeyBinding _capture;
        private int _captureFrame, _endedFrame = -1;
        private TextMeshProUGUI _status;
        private readonly List<(ConfigEntry<bool> Config, Toggle Toggle)> _toggles = new();
        private readonly List<(Plugin.HotkeyBinding Binding, CustomUIElement Button)> _keys = new();
        private readonly List<object> _callbacks = new();
        internal static bool SuppressHotkeys => _instance != null && (_instance._capture != null || _instance._endedFrame == Time.frameCount);
        internal static void OpenOptions()
        {
            if (ToolboxIntegration.OpenShared()) return;
            ToolboxRuntime.Ensure(); _openRequested = true;
        }
        internal static void Mount(CustomUIWindow window, RectTransform parent)
        {
            ToolboxRuntime.Ensure();
            if (_instance == null) _instance = FindObjectOfType<ToolboxPanel>();
            if (_instance == null || window == null || !window.IsAlive || parent == null)
                throw new InvalidOperationException("Toolbox settings host is not ready.");
            _instance.Build(window, parent, false);
        }
        internal static void Unmount() => _instance?.ClearPage();
        internal static void Release()
        {
            _openRequested = false;
            if (_instance == null) return;
            _instance.ClearPage();
            _instance = null;
        }
        internal static void ShowNotice(string text) { if (_instance?._status != null) _instance._status.text = text; }
        private void Awake() { _instance = this; }
        private void OnDestroy() { ClearPage(); if (_instance == this) _instance = null; }
        private void ClearPage()
        {
            EndCapture(null);
            if (_page != null) { _page.SetActive(false); Destroy(_page); }
            var owned = _standalone ? _window : null;
            _window = null; _page = null; _standalone = false;
            _toggles.Clear(); _keys.Clear(); _callbacks.Clear(); _status = null;
            if (owned != null && owned.IsAlive) owned.Close();
        }
        private void Update()
        {
            if (!Plugin.Enabled) return;
            if (Time.unscaledTime < _retryAt) return;
            try { UpdatePanel(); _error = null; }
            catch (Exception e)
            {
                if (_error != e.ToString()) EventLog.Write("[Panel] update failed: " + e);
                _error = e.ToString();
                _retryAt = Time.unscaledTime + 5f;
                _openRequested = false;
                try { ClearPage(); } catch { }
            }
        }
        private void UpdatePanel()
        {
            if (Plugin.Down(Plugin.CfgKeyPanel))
            {
                if (_standalone && _page != null) ClearPage(); else OpenOptions();
            }
            if (_openRequested && CustomUIManager.Instance != null)
            {
                _openRequested = false;
                var builder = NativeUi.Create(WindowId, InspectionLocale.Text("Shift工具箱", "Shift Toolbox"), 480, 540, true, out var window);
                if (builder != null)
                {
                    Build(window, window.ContentRoot, true);
                    if (window.frame.closeButton != null) window.frame.closeButton.gameObject.SetActive(true);
                    builder.OnClose(ClearPage); builder.Show(); NativeUi.FixedSize(window, 480, 540);
                }
            }
            if (_page == null) return;
            if (_window == null || !_window.IsAlive) { ClearPage(); return; }
            if (_locale != InspectionLocale.Code)
            {
                var window = _window; var parent = _page.transform.parent as RectTransform; bool standalone = _standalone;
                if (standalone) { ClearPage(); _openRequested = true; } else Build(window, parent, false);
                return;
            }
            foreach (var setting in _toggles)
            {
                setting.Toggle.SetIsOnWithoutNotify(setting.Config.Value);
                setting.Toggle.interactable = setting.Config != Plugin.CfgAutoSubmit && setting.Config != Plugin.CfgAlwaysOverwrite || Plugin.CfgAutoAppraisal.Value;
                if (IsChemistryChild(setting.Config)) setting.Toggle.interactable = Plugin.CfgChemistry.Value;
                if (setting.Config == Plugin.CfgCompositionCurrent || setting.Config == Plugin.CfgCompositionExpected || setting.Config == Plugin.CfgCompositionGrade)
                    setting.Toggle.interactable = Plugin.CfgChemistry.Value && Plugin.CfgChemistryLabels.Value;
            }
            if (_capture != null)
            {
                if (!_page.activeInHierarchy) { EndCapture(null); return; }
                if (Time.frameCount <= _captureFrame) return;
                if (Input.GetKeyDown(KeyCode.Escape)) { EndCapture(null); return; }
                if (Input.GetKeyDown(KeyCode.Backspace)) { EndCapture(_capture.Default); return; }
                if (Input.GetKeyDown(KeyCode.Delete)) { EndCapture(KeyCode.None); return; }
                foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
                {
                    if (key == KeyCode.None || key == KeyCode.Mouse0 || key == KeyCode.Mouse1 || key == KeyCode.Mouse5 || key == KeyCode.Mouse6) continue;
                    if (Input.GetKeyDown(key)) { EndCapture(key); return; }
                }
            }
        }
        private static bool IsChemistryChild(ConfigEntry<bool> config) => config == Plugin.CfgChemistryLabels
            || config == Plugin.CfgContainerAutoRename || config == Plugin.CfgAutoBlend || config == Plugin.CfgSmartExtrusion
            || config == Plugin.CfgAutoExtraction || config == Plugin.CfgRapidReactions || config == Plugin.CfgRapidBoiling || config == Plugin.CfgFacilityPreview;
        private void EndCapture(KeyCode? key)
        {
            var binding = _capture; _capture = null;
            if (binding != null)
            {
                _endedFrame = Time.frameCount;
                if (key.HasValue) Plugin.SetHotkey(binding.Config, key.Value);
            }
            foreach (var row in _keys) row.Button.SetText(KeyLabel(row.Binding));
        }
        private static string KeyLabel(Plugin.HotkeyBinding binding) => InspectionLocale.Text(binding.Label,
            binding.Id == "details" ? "Item details (hold)" : "Show / hide toolbox") + ": " + Plugin.KeyName(binding.Config.Value);
        private void Build(CustomUIWindow window, RectTransform parent, bool standalone)
        {
            ClearPage();
            _window = window; _standalone = standalone; _locale = InspectionLocale.Code; _height = 4;
            _page = new GameObject("shift.toolbox.page", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            _page.transform.SetParent(parent, false);
            Stretch((RectTransform)_page.transform);
            _page.GetComponent<Image>().color = Color.clear;
            var ignore = _page.AddComponent<LayoutElement>(); ignore.ignoreLayout = true;
            _content = new GameObject("content", typeof(RectTransform)).GetComponent<RectTransform>();
            _content.SetParent(_page.transform, false);
            _content.anchorMin = new Vector2(0, 1); _content.anchorMax = new Vector2(1, 1); _content.pivot = new Vector2(0.5f, 1);
            _content.offsetMin = _content.offsetMax = Vector2.zero;
            var scroll = _page.AddComponent<ScrollRect>();
            scroll.viewport = (RectTransform)_page.transform; scroll.content = _content; scroll.horizontal = false;
            scroll.inertia = false; scroll.scrollSensitivity = 32; scroll.movementType = ScrollRect.MovementType.Clamped;
            BuildOptions();
            Heading(InspectionLocale.Text("快捷键", "Hotkeys"));
            foreach (var binding in Plugin.Hotkeys)
            {
                var b = binding;
                var button = Button(KeyLabel(binding), () =>
                {
                    _capture = b; _captureFrame = Time.frameCount;
                    foreach (var row in _keys) if (row.Binding == b) row.Button.SetText(InspectionLocale.Text("请按键… Esc取消 / Delete停用", "Press a key… Esc cancel / Delete disable"));
                });
                _keys.Add((binding, button));
                button.SetTooltip(InspectionLocale.Text("Esc取消；Backspace恢复默认；Delete停用。", "Esc: cancel; Backspace: default; Delete: disable."));
            }
            Button(InspectionLocale.Text("恢复默认快捷键", "Reset hotkeys"), () => { Plugin.ResetHotkeys(); EndCapture(null); });
            Button(InspectionLocale.Text("查看日志", "Open log"), Plugin.OpenLog);
            _status = Heading(ToolboxIntegration.Active ? "Shift Toolbox " + Plugin.Version : InspectionLocale.Text("请更新QuickSL，旧版包含重复功能，工具箱已暂停。", "Update QuickSL: the legacy version still includes these features. Toolbox suspended."));
            _content.sizeDelta = new Vector2(0, _height + 4);
        }
        private void BuildOptions()
        {
            NewSetting(InspectionLocale.Text("自动鉴定报价", "Auto appraisal quote"), Plugin.CfgAutoAppraisal);
            NewSetting(InspectionLocale.Text("自动提交鉴定", "Auto-submit appraisal"), Plugin.CfgAutoSubmit);
            NewSetting(InspectionLocale.Text("始终覆盖鉴定报价", "Always replace appraisal quote"), Plugin.CfgAlwaysOverwrite);
            NewSetting(InspectionLocale.Text("双击物品快速鉴定", "Double-click to inspect"), Plugin.CfgDoubleClickInspection);
            NewSetting(InspectionLocale.Text("显示快速鉴定摘要", "Show quick inspection summary"), Plugin.CfgQuickInspection);
            NewSetting(InspectionLocale.Text("跳过顾客对话", "Skip customer dialogue"), Plugin.CfgSkipCustomerDialogue);
            NewSetting(InspectionLocale.Text("水质标注", "Water quality labels"), Plugin.CfgWaterQuality);
            NewSetting(InspectionLocale.Text("水管成分明细", "Tap composition details"), Plugin.CfgPipeComposition);
            NewSetting(InspectionLocale.Text("酿酒标注", "Wine annotations"), Plugin.CfgWineAppraisal);

            Divider();
            NewSetting(InspectionLocale.Text("化学辅助", "Chemistry assist"), Plugin.CfgChemistry);
            NewSetting(InspectionLocale.Text("化学成分标注", "Composition labels"), Plugin.CfgChemistryLabels);
            NewSetting(InspectionLocale.Text("显示当前占比", "Show current percentage"), Plugin.CfgCompositionCurrent);
            NewSetting(InspectionLocale.Text("显示预期纯度", "Show expected purity"), Plugin.CfgCompositionExpected);
            NewSetting(InspectionLocale.Text("显示评分", "Show grade"), Plugin.CfgCompositionGrade);
            NewSetting(InspectionLocale.Text("容器成分明细", "Container composition details"), Plugin.CfgShiftComposition);
            NewSetting(InspectionLocale.Text("容器自动改名", "Container auto naming"), Plugin.CfgContainerAutoRename);
            NewSetting(InspectionLocale.Text("自动搅拌", "Auto blend"), Plugin.CfgAutoBlend);
            NewSetting(InspectionLocale.Text("智能挤出", "Smart extrusion"), Plugin.CfgSmartExtrusion);
            NewSetting(InspectionLocale.Text("快速萃取", "Rapid extraction"), Plugin.CfgAutoExtraction);
            NewSetting(InspectionLocale.Text("快速化学反应", "Rapid chemical reactions"), Plugin.CfgRapidReactions);
            NewSetting(InspectionLocale.Text("快速烧开水", "Rapid boiling"), Plugin.CfgRapidBoiling);
            NewSetting(InspectionLocale.Text("机器产物预览", "Machine output preview"), Plugin.CfgFacilityPreview);

            Divider();
            NewSetting(InspectionLocale.Text("解锁运行中机器模组槽", "Unlock working machine modules"), Plugin.CfgUnlockMachineModules);
            NewSetting(InspectionLocale.Text("Shift拖动窗口磁吸", "Shift-drag window snapping"), Plugin.CfgWindowSnap);
            NewSetting(InspectionLocale.Text("Shift＋中键窗口置顶", "Shift + middle-click window pinning"), Plugin.CfgWindowPin);

        }
        private CustomUIBuilder Builder() => new(CustomUIManager.Instance, _window, _content);
        private void NewSetting(string label, ConfigEntry<bool> config)
        {
            Action<bool> callback = value => { config.Value = value; if (config == Plugin.CfgAutoAppraisal && value) AppraisalPatch.Postfix(InspectionUIManager.Instance); };
            _callbacks.Add(callback);
            var builder = Builder(); builder.AddToggle(label, config.Value, callback, null);
            Row(builder.Last.Rect); _toggles.Add((config, builder.Last.toggle));
        }
        private CustomUIElement Button(string label, Action action)
        {
            _callbacks.Add(action); var builder = Builder(); builder.AddButton(label, action, null); Row(builder.Last.Rect); return builder.Last;
        }
        private TextMeshProUGUI Heading(string text)
        {
            var builder = Builder(); builder.AddLabel(text, null); Row(builder.Last.Rect, 34); builder.Last.text.fontSize = 13;
            return builder.Last.text;
        }
        private void Divider()
        {
            var line = new GameObject("divider", typeof(RectTransform), typeof(Image)); line.transform.SetParent(_content, false);
            line.GetComponent<Image>().color = new Color(0.45f, 0.6f, 0.65f, 0.6f); _height += 6; Row((RectTransform)line.transform, 1); _height += 6;
        }
        private void Row(RectTransform rect, float height = 32)
        {
            var fitter = rect.GetComponent<ContentSizeFitter>(); if (fitter != null) fitter.enabled = false;
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1); rect.pivot = new Vector2(0.5f, 1);
            rect.sizeDelta = new Vector2(-8, height); rect.anchoredPosition = new Vector2(0, -_height); _height += height + 2;
        }
        private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    }
}
