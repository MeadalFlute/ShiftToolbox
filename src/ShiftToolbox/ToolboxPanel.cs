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
        private static readonly KeyCode[] CaptureKeys = (KeyCode[])Enum.GetValues(typeof(KeyCode));
        private static ToolboxPanel _instance;
        private static bool _openRequested;
        private CustomUIWindow _window;
        private CustomUIWindow _hiddenForNightRun;
        private GameObject _page;
        private RectTransform _content;
        private TMP_InputField _search;
        private string _query = "";
        private SettingRow _group;
        private readonly List<SettingRow> _settingRows = new();
        private TextMeshProUGUI _compatibility;
        private float _layoutWidth = -1;
        private string _compatibilityText, _compatibilityLocale;
        private bool _compatibilityAdvanced, _compatibilityDetails, _compatibilityBetter;
        private CustomUIElement _noResults;
        private sealed class SettingRow
        {
            internal RectTransform Rect;
            internal string Keywords;
            internal float Height;
            internal bool Heading;
            internal SettingRow Group;
            internal SettingRow Parent;
            internal TextMeshProUGUI Text;
            internal float TextInset;
            internal ConfigEntry<bool> Config;
            internal bool Available = true;
            internal bool ParentsEnabled => Parent == null || (Parent.Config == null || Parent.Config.Value) && Parent.ParentsEnabled;
            internal CanvasGroup Visuals;
            internal bool Editable => Available && ParentsEnabled;
            internal bool Checked => Available && Config.Value;
            internal float VisualAlpha => Editable ? 1f : .45f;
            internal string MeasuredText;
            internal float MeasuredWidth = -1, MeasuredSize, MeasuredHeight;
            internal TMP_FontAsset MeasuredFont;
            internal FontStyles MeasuredStyle;
            internal int Depth => Parent == null ? 0 : Parent.Depth + 1;
            internal readonly List<RectTransform> Guides = new();
        }
        private bool _standalone;
        private float _height;
        private string _locale;
        private string _error;
        private float _retryAt;
        private Plugin.HotkeyBinding _capture;
        private int _captureFrame, _endedFrame = -1;
        private TextMeshProUGUI _status;
        private readonly List<(ConfigEntry<bool> Config, Toggle Toggle, SettingRow Row)> _toggles = new();
        private readonly List<(Plugin.HotkeyBinding Binding, CustomUIElement Button)> _keys = new();
        private readonly List<object> _callbacks = new();
        internal static bool SuppressHotkeys => _instance != null && (_instance._capture != null || _instance._endedFrame == Time.frameCount
            || _instance._search != null && _instance._search.gameObject.activeInHierarchy && _instance._search.isFocused);
        internal static void OpenOptions()
        {
            if (NightRunCompatibility.IsAway) return;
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
        internal static void ShowNotice(string text)
        {
            if (_instance?._status == null) return;
            _instance._status.text = text;
            _instance.LayoutRows(false);
        }
        internal static void CancelInput()
        {
            var panel = _instance;
            if (panel == null) return;
            if (panel._capture != null) panel.EndCapture(null);
            if (panel._search != null && panel._search.isFocused) panel._search.DeactivateInputField();
        }
        private void Awake() { _instance = this; }
        private void OnDestroy() { ClearPage(); if (_instance == this) _instance = null; }
        private void ClearPage()
        {
            _hiddenForNightRun = null;
            EndCapture(null);
            if (_page != null) { _page.SetActive(false); Destroy(_page); }
            var owned = _standalone ? _window : null;
            _window = null; _page = null; _standalone = false;
            _toggles.Clear(); _keys.Clear(); _callbacks.Clear(); _status = null;
            _settingRows.Clear(); _group = null; _search = null; _compatibility = null; _noResults = null;
            _layoutWidth = -1;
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
            if (UpdateNightRunVisibility()) return;
            if (Application.isFocused && !ToolboxIntegration.SharedPanelKey && Plugin.Down(Plugin.CfgKeyPanel))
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
                RefreshSetting(setting.Row, setting.Toggle);
            if (_compatibility != null)
            {
                string message = CompatibilityMessage();
                if (_compatibility.text != message)
                {
                    _compatibility.text = message;
                    LayoutRows(false);
                }
            }
            if (_content != null && Math.Abs(_content.rect.width - _layoutWidth) > .5f) LayoutRows(false);
            if (_capture != null)
            {
                if (!_page.activeInHierarchy) { EndCapture(null); return; }
                if (Time.frameCount <= _captureFrame) return;
                if (Input.GetKeyDown(KeyCode.Escape)) { EndCapture(null); return; }
                if (Input.GetKeyDown(KeyCode.Backspace)) { EndCapture(_capture.Default); return; }
                if (Input.GetKeyDown(KeyCode.Delete)) { EndCapture(KeyCode.None); return; }
                foreach (KeyCode key in CaptureKeys)
                {
                    if (key == KeyCode.None || key == KeyCode.Mouse0 || key == KeyCode.Mouse1 || key == KeyCode.Mouse5 || key == KeyCode.Mouse6) continue;
                    if (Input.GetKeyDown(key)) { EndCapture(key); return; }
                }
            }
        }
        private bool UpdateNightRunVisibility()
        {
            if (NightRunCompatibility.IsAway)
            {
                _openRequested = false;
                // QuickSL owns visibility for the shared window, including its Toolbox tab.
                if (_standalone && _window != null && _window.IsVisible)
                {
                    _hiddenForNightRun = _window;
                    _window.Hide();
                }
                CancelInput();
                return true;
            }

            var hidden = _hiddenForNightRun;
            _hiddenForNightRun = null;
            // Restore visibility without bringing the window to the front.
            if (_standalone && hidden != null && ReferenceEquals(hidden, _window) && hidden.IsAlive)
                hidden.root.SetActive(true);
            return false;
        }
        private string CompatibilityMessage()
        {
            bool advanced = TooltipCompatibility.AdvancedUi, details = TooltipCompatibility.ItemDetails;
            bool better = TooltipCompatibility.BetterTooltips;
            string locale = InspectionLocale.Code;
            if (_compatibilityText != null && _compatibilityLocale == locale
                && _compatibilityAdvanced == advanced && _compatibilityDetails == details && _compatibilityBetter == better) return _compatibilityText;
            _compatibilityLocale = locale; _compatibilityAdvanced = advanced; _compatibilityDetails = details; _compatibilityBetter = better;
            string message = advanced
            ? InspectionLocale.Text("AdvancedUI已启用：工具箱让出常规提示、Shift详情与固定详情。原设置保留，停用对方后恢复。",
                "AdvancedUI enabled: Toolbox yields regular, held and pinned tooltips. Preferences are retained and resume when it is disabled.")
            : details
            ? InspectionLocale.Text("Item Details 已启用：工具箱让出水质、酿酒标注和重复的水培断电警报。自动改名、按键查看详情的提示和其余机器警报仍受常规物品提示总开关控制。原设置保留。",
                "Item Details enabled: Toolbox yields water quality and wine annotations and duplicate hydroponic power warnings. Auto naming, the hold-for-details hint and other machine warnings still depend on the regular tooltip master switch. Preferences are retained.")
            : InspectionLocale.Text("自动避让：AdvancedUI启用时让出提示控制；Item Details启用时让出常规标注。不会改写已保存设置。",
                "Auto compatibility: yield tooltip control to AdvancedUI and regular annotations to Item Details without changing saved preferences.");
            if (better && !advanced)
                message += "\n" + InspectionLocale.Text("物品详情美化已启用：停用常规 Shift 详情和按键提示。装备工具时仍可按 Shift 查看详情。",
                    "Better Item Tooltips enabled: ordinary Shift details and the hint are disabled. Hold Shift with a tool equipped to view details.");
            return _compatibilityText = message;
        }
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
            BuildSearch();
            var viewport = new GameObject("viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewport.transform.SetParent(_page.transform, false);
            viewport.GetComponent<Image>().color = Color.clear;
            var viewportRect = (RectTransform)viewport.transform;
            Stretch(viewportRect); viewportRect.offsetMax = new Vector2(0, -42);
            _content = new GameObject("content", typeof(RectTransform)).GetComponent<RectTransform>();
            _content.SetParent(viewport.transform, false);
            _content.anchorMin = new Vector2(0, 1); _content.anchorMax = new Vector2(1, 1); _content.pivot = new Vector2(0.5f, 1);
            _content.offsetMin = _content.offsetMax = Vector2.zero;
            var scroll = viewport.AddComponent<ScrollRect>();
            scroll.viewport = viewportRect; scroll.content = _content; scroll.horizontal = false;
            scroll.inertia = false; scroll.scrollSensitivity = 32; scroll.movementType = ScrollRect.MovementType.Clamped;
            var brief = Button(InspectionLocale.Text("查看更新简报", "Read the update brief"), UpdateNotice.OpenDetails);
            Register(brief.Rect, "更新简报 功能介绍 Update brief Features", 36);
            BuildOptions();
            Section("快捷键", "Hotkeys");
            foreach (var binding in Plugin.Hotkeys)
            {
                var b = binding;
                var button = Button(KeyLabel(binding), () =>
                {
                    _capture = b; _captureFrame = Time.frameCount;
                    foreach (var row in _keys) if (row.Binding == b) row.Button.SetText(InspectionLocale.Text("请按键… Esc取消 / Delete停用", "Press a key… Esc cancel / Delete disable"));
                });
                _keys.Add((binding, button));
                Register(button.Rect, binding.Label + " " + binding.Id + " " + KeyLabel(binding), 36);
                button.SetTooltip(InspectionLocale.Text("Esc取消；Backspace恢复默认；Delete停用。", "Esc: cancel; Backspace: default; Delete: disable."));
            }
            var reset = Button(InspectionLocale.Text("恢复默认快捷键", "Reset hotkeys"), () => { Plugin.ResetHotkeys(); EndCapture(null); });
            Register(reset.Rect, "恢复默认快捷键 Reset hotkeys", 36);
            Section("诊断", "Diagnostics");
            NewSetting("详细诊断日志", "Verbose diagnostics", Plugin.CfgVerboseLog);
            var log = Button(InspectionLocale.Text("查看日志", "Open log"), Plugin.OpenLog);
            Register(log.Rect, "查看日志 Open log", 36);
            var status = Label(ToolboxIntegration.Active ? "Shift Toolbox " + Plugin.Version : InspectionLocale.Text("请更新QuickSL，旧版包含重复功能，工具箱已暂停。", "Update QuickSL: the legacy version still includes these features. Toolbox suspended."));
            _status = status.text;
            Register(status.Rect, "Shift Toolbox 状态 status", 20, text: status.text);
            _noResults = Label(InspectionLocale.Text("没有匹配的设置", "No matching settings"));
            Filter();
        }
        private void BuildOptions()
        {
            Section("兼容性", "Compatibility");
            var tooltips = NewSetting("修改常规物品提示（总开关）", "Modify regular tooltips (master)", Plugin.CfgTooltipChanges);
            var compatibility = Label(CompatibilityMessage());
            _compatibility = compatibility.text;
            _compatibility.fontSize = 12; _compatibility.enableWordWrapping = true;
            Register(compatibility.Rect, "自动避让 AdvancedUI Item Details compatibility", 18, tooltips, compatibility.text);
            Section("鉴定与交易", "Appraisal & Trade");
            var appraisal = NewSetting("自动鉴定报价", "Auto appraisal quote", Plugin.CfgAutoAppraisal);
            NewSetting("自动提交鉴定", "Auto-submit appraisal", Plugin.CfgAutoSubmit, appraisal);
            NewSetting("始终覆盖鉴定报价", "Always replace appraisal quote", Plugin.CfgAlwaysOverwrite, appraisal);
            NewSetting("双击物品快速鉴定", "Double-click to inspect", Plugin.CfgDoubleClickInspection);
            NewSetting("显示快速鉴定摘要", "Show quick inspection summary", Plugin.CfgQuickInspection);
            NewSetting("跳过顾客对话和电话寒暄", "Skip customer dialogue and phone greetings", Plugin.CfgSkipCustomerDialogue);
            Section("物品详情与标注", "Details & Annotations");
            var details = NewSetting("Shift详情（独立总开关）", "Shift details (independent master)", Plugin.CfgItemDetails);
            NewSetting("水龙头成分明细", "Tap composition details", Plugin.CfgPipeComposition, details);
            NewSetting("容器成分明细", "Container composition details", Plugin.CfgShiftComposition, details);
            NewSetting("水质标注", "Water quality labels", Plugin.CfgWaterQuality);
            NewSetting("酿酒标注", "Wine annotations", Plugin.CfgWineAppraisal);
            Section("化学辅助", "Chemistry");
            var chemistry = NewSetting("化学辅助", "Chemistry assist", Plugin.CfgChemistry);
            var composition = NewSetting("化学成分标注", "Composition labels", Plugin.CfgChemistryLabels, chemistry);
            NewSetting("显示当前占比", "Show current percentage", Plugin.CfgCompositionCurrent, composition);
            NewSetting("显示预期纯度", "Show expected purity", Plugin.CfgCompositionExpected, composition);
            NewSetting("显示评分", "Show grade", Plugin.CfgCompositionGrade, composition);
            NewSetting("容器自动改名", "Container auto naming", Plugin.CfgContainerAutoRename, chemistry);
            var autoBlend = NewSetting("自动搅拌", "Auto blend", Plugin.CfgAutoBlend, chemistry, Plugin.AutoBlendSupported);
            if (!Plugin.AutoBlendSupported)
            {
                var autoBlendStatus = Label(Plugin.NativeAutoBlendPresent
                    ? InspectionLocale.Text("此功能已被官方实现，无需Shift工具箱处理", "The game now handles auto blend; Shift Toolbox is no longer needed.")
                    : InspectionLocale.Text("工具箱的自动搅拌暂不支持此游戏版本", "Shift Toolbox auto blend is unavailable on this game version."));
                autoBlendStatus.text.fontSize = 12;
                Register(autoBlendStatus.Rect, autoBlendStatus.text.text, 18, autoBlend, autoBlendStatus.text);
            }
            NewSetting("智能挤出", "Smart extrusion", Plugin.CfgSmartExtrusion, chemistry);
            NewSetting("快速萃取", "Rapid extraction", Plugin.CfgAutoExtraction, chemistry);
            NewSetting("快速化学反应", "Rapid chemical reactions", Plugin.CfgRapidReactions, chemistry);
            NewSetting("快速烧开水", "Rapid boiling", Plugin.CfgRapidBoiling, chemistry);
            NewSetting("机器产物预览", "Machine output preview", Plugin.CfgFacilityPreview, chemistry);
            Section("机器与窗口", "Machines & Windows");
            NewSetting("解锁运行中机器模组槽", "Unlock working machine modules", Plugin.CfgUnlockMachineModules);
            var snap = NewSetting("窗口磁吸", "Window snapping", Plugin.CfgWindowSnap);
            NewSetting("磁吸需要 Shift", "Require Shift for snapping", Plugin.CfgWindowSnapRequiresShift, snap);
            var pin = NewSetting("窗口置顶（Shift＋中键）", "Window pinning (Shift + middle-click)", Plugin.CfgWindowPin);
            NewSetting("独立置顶按钮", "Separate pin button", Plugin.CfgWindowPinButton, pin);
        }
        private CustomUIBuilder Builder() => new(CustomUIManager.Instance, _window, _content);
        private SettingRow NewSetting(string zh, string en, ConfigEntry<bool> config, SettingRow parent = null, bool available = true)
        {
            Action<bool> callback = value =>
            {
                if (!available) return;
                config.Value = value;
                if (config == Plugin.CfgAutoAppraisal && value) AppraisalPatch.Postfix(InspectionUIManager.Instance);
            };
            _callbacks.Add(callback);
            var builder = Builder(); builder.AddToggle(InspectionLocale.Text(zh, en), available && config.Value, callback, null);
            Row(builder.Last.Rect);
            if (builder.Last.text != null) { builder.Last.text.fontSize = 13; builder.Last.text.enableWordWrapping = true; }
            var row = Register(builder.Last.Rect, zh + " " + en + " " + config.Key, 32, parent, builder.Last.text, 36);
            row.Config = config;
            row.Available = available;
            // Selectable only tints its target graphic; fade the label and checked mark together.
            row.Visuals = row.Rect.gameObject.AddComponent<CanvasGroup>();
            RefreshSetting(row, builder.Last.toggle);
            _toggles.Add((config, builder.Last.toggle, row));
            return row;
        }
        private static void RefreshSetting(SettingRow row, Toggle toggle)
        {
            if (toggle.isOn != row.Checked) toggle.SetIsOnWithoutNotify(row.Checked);
            bool enabled = row.Editable;
            if (toggle.interactable != enabled) toggle.interactable = enabled;
            float alpha = row.VisualAlpha;
            if (row.Visuals.alpha != alpha) row.Visuals.alpha = alpha;
        }
        private void Section(string zh, string en)
        {
            var title = Label(InspectionLocale.Text(zh, en));
            title.text.color = new Color(.65f, .8f, .84f);
            _group = new SettingRow { Rect = title.Rect, Text = title.text, Keywords = zh + " " + en, Height = 24, Heading = true };
            _settingRows.Add(_group);
        }
        private SettingRow Register(RectTransform rect, string keywords, float height, SettingRow parent = null,
            TextMeshProUGUI text = null, float textInset = 0)
        {
            var row = new SettingRow { Rect = rect, Keywords = keywords, Height = height, Group = _group,
                Parent = parent, Text = text, TextInset = textInset };
            _settingRows.Add(row);
            for (int i = 0; i < row.Depth; i++)
            {
                var line = new GameObject("shift.toolbox.indent-guide", typeof(RectTransform), typeof(Image));
                line.transform.SetParent(_content, false);
                var image = line.GetComponent<Image>();
                image.color = new Color(.45f, .6f, .65f, .4f); image.raycastTarget = false;
                row.Guides.Add((RectTransform)line.transform);
            }
            return row;
        }
        private void BuildSearch()
        {
            // Use the shared native prefab; do not depend on AddInput overloads that differ between game builds.
            var root = Instantiate(CustomUIManager.Instance.inputFieldPrefab, _page.transform, false);
            root.name = "shift.toolbox.search";
            var input = CustomUIElement.Bind(root, null);
            _search = input.input;
            if (_search == null) throw new InvalidOperationException("Native search input prefab is unavailable.");
            var rect = input.Rect; rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, 1);
            var fitter = rect.GetComponent<ContentSizeFitter>(); if (fitter != null) fitter.enabled = false;
            rect.sizeDelta = new Vector2(-42, 34); rect.anchoredPosition = new Vector2(-21, -2);
            if (_search.placeholder is TMP_Text placeholder) placeholder.text = InspectionLocale.Text("搜索设置…", "Search settings…");
            _search.text = _query;
            _search.characterLimit = 256;
            var font = LocalePolicy.IsLanguage(InspectionLocale.Code, "zh") ? FontLoader.Instance?.simplifiedChineseFont : null;
            if (font != null)
            {
                _search.textComponent.font = font;
                if (_search.placeholder is TMP_Text text) text.font = font;
            }
            _search.onValueChanged.AddListener(value => { _query = value; Filter(); });
            var builder = new CustomUIBuilder(CustomUIManager.Instance, _window, (RectTransform)_page.transform);
            builder.AddButton("X", () => { _search.text = ""; }, null).WithTooltip(InspectionLocale.Text("清除搜索", "Clear search"));
            var clear = builder.Last.Rect; clear.anchorMin = clear.anchorMax = Vector2.one; clear.pivot = Vector2.one;
            var clearFitter = clear.GetComponent<ContentSizeFitter>(); if (clearFitter != null) clearFitter.enabled = false;
            clear.sizeDelta = new Vector2(34, 34); clear.anchoredPosition = new Vector2(-2, -2);
        }
        private void Filter() => LayoutRows(true);
        private static HashSet<SettingRow> VisibleRows(string query, List<SettingRow> rows)
        {
            var result = new HashSet<SettingRow>();
            var words = SettingsSearch.Prepare(query);
            foreach (var row in rows)
            {
                if (row.Heading) continue;
                var labels = new List<string> { row.Keywords, row.Group?.Keywords };
                for (var parent = row.Parent; parent != null; parent = parent.Parent) labels.Add(parent.Keywords);
                if (!SettingsSearch.MatchesPrepared(words, labels.ToArray())) continue;
                result.Add(row);
                for (var parent = row.Parent; parent != null; parent = parent.Parent) result.Add(parent);
                if (row.Group != null) result.Add(row.Group);
            }
            return result;
        }
        private void LayoutRows(bool resetScroll)
        {
            if (_content == null || _noResults == null) return;
            float scroll = _content.anchoredPosition.y;
            _layoutWidth = _content.rect.width;
            var visible = VisibleRows(_query, _settingRows);
            _height = 4;
            int shown = 0;
            foreach (var row in _settingRows)
            {
                bool show = visible.Contains(row);
                row.Rect.gameObject.SetActive(show);
                foreach (var guide in row.Guides) guide.gameObject.SetActive(show);
                if (!show) continue;
                if (row.Heading && _height > 4) _height += 6;
                float width = SettingsRowLayout.Bounds(_layoutWidth, 0, row.Height, row.Depth).Width;
                float top = _height;
                // Resolve native toggle text geometry at its final indented width before measuring.
                Row(row.Rect, row.Height, row.Depth);
                _height = top;
                row.Rect.ForceUpdateRectTransforms();
                float textWidth = row.Text != null ? row.Text.rectTransform.rect.width : 0;
                if (textWidth <= 0) textWidth = Math.Max(1, width - row.TextInset);
                float height = row.Height;
                if (row.Text != null)
                {
                    var text = row.Text;
                    if (row.MeasuredText != text.text || row.MeasuredWidth != textWidth
                        || row.MeasuredFont != text.font || row.MeasuredSize != text.fontSize || row.MeasuredStyle != text.fontStyle)
                    {
                        row.MeasuredText = text.text; row.MeasuredWidth = textWidth;
                        row.MeasuredFont = text.font; row.MeasuredSize = text.fontSize; row.MeasuredStyle = text.fontStyle;
                        row.MeasuredHeight = SettingsRowLayout.TextHeight(text.GetPreferredValues(text.text, textWidth, Mathf.Infinity).y, row.Height);
                    }
                    height = row.MeasuredHeight;
                }
                Row(row.Rect, height, row.Depth);
                for (int i = 0; i < row.Guides.Count; i++)
                {
                    var guide = row.Guides[i];
                    guide.anchorMin = guide.anchorMax = new Vector2(0, 1); guide.pivot = new Vector2(0, 1);
                    guide.sizeDelta = new Vector2(1, height + SettingsRowLayout.Gap);
                    guide.anchoredPosition = new Vector2(SettingsRowLayout.GuideX(i), -top);
                }
                if (!row.Heading) shown++;
            }
            _noResults.Rect.gameObject.SetActive(shown == 0);
            if (shown == 0) Row(_noResults.Rect, 24);
            _content.sizeDelta = new Vector2(0, _height + 4);
            float viewport = (_content.parent as RectTransform)?.rect.height ?? 0;
            _content.anchoredPosition = new Vector2(0, resetScroll ? 0 : Mathf.Clamp(scroll, 0, Math.Max(0, _height + 4 - viewport)));
        }
        private CustomUIElement Button(string label, Action action)
        {
            _callbacks.Add(action); var builder = Builder(); builder.AddButton(label, action, null); Row(builder.Last.Rect); return builder.Last;
        }
        private CustomUIElement Label(string text)
        {
            var builder = Builder(); builder.AddLabel(text, null);
            var element = builder.Last;
            foreach (var layout in element.Rect.GetComponents<LayoutGroup>()) layout.enabled = false;
            var label = element.text;
            label.fontSize = 13; label.enableAutoSizing = false; label.enableWordWrapping = true;
            label.margin = Vector4.zero; label.alignment = TextAlignmentOptions.TopLeft;
            label.raycastTarget = false;
            if (label.rectTransform != element.Rect)
            {
                var fitter = label.GetComponent<ContentSizeFitter>(); if (fitter != null) fitter.enabled = false;
                Stretch(label.rectTransform);
            }
            return element;
        }
        private void Row(RectTransform rect, float height = 32, int depth = 0)
        {
            var fitter = rect.GetComponent<ContentSizeFitter>(); if (fitter != null) fitter.enabled = false;
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1); rect.pivot = new Vector2(0.5f, 1);
            float inset = depth * SettingsRowLayout.Indent;
            rect.sizeDelta = new Vector2(-2 * SettingsRowLayout.Padding - inset, height);
            rect.anchoredPosition = new Vector2(inset / 2, -_height);
            _height += height + SettingsRowLayout.Gap;
        }
        private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    }
}
