using System;
using System.Collections.Generic;
using UnityEngine;
namespace ShiftToolbox
{
    public sealed class Plugin : IMod, IServiceProvider
    {
        public const string Guid = "shift.toolbox";
        public const string Version = "1.0.25";
        internal static bool AutoBlendSupported { get; private set; }
        internal static bool NativeAutoBlendPresent { get; private set; }
        internal static bool ProportionalPurifier { get; private set; }
        internal static Plugin Instance;
        internal static ModManifest Manifest;
        internal static ModLogger LogSource;
        internal static bool Enabled;
        internal ModConfig Config { get; private set; }
        internal static ConfigEntry<KeyCode> CfgKeyPanel, CfgKeyDetails;
        internal static ConfigEntry<bool> CfgVerboseLog;
        internal static ConfigEntry<bool> CfgTooltipChanges, CfgItemDetails;
        internal static bool TooltipChangesEnabled => TooltipCompatibilityRules.Regular(CfgTooltipChanges?.Value ?? true,
            TooltipCompatibility.AdvancedUi);
        internal static bool TooltipAnnotationsEnabled => TooltipCompatibilityRules.Annotations(TooltipChangesEnabled,
            TooltipCompatibility.ItemDetails);
        internal static bool ItemDetailsEnabled => TooltipCompatibilityRules.Details(CfgItemDetails?.Value ?? true, TooltipCompatibility.AdvancedUi);
        internal static ConfigEntry<string> CfgUpdateSeen;
        // ---- auto appraisal ----
        internal static ConfigEntry<bool> CfgAutoAppraisal;
        internal static ConfigEntry<bool> CfgAutoSubmit;
        internal static ConfigEntry<bool> CfgAlwaysOverwrite;
        internal static ConfigEntry<bool> CfgSkipCustomerDialogue;
        internal static ConfigEntry<bool> CfgDoubleClickInspection;
        internal static ConfigEntry<bool> CfgQuickInspection;
        internal static ConfigEntry<bool> CfgWaterQuality;
        internal static ConfigEntry<bool> CfgChemistry;
        internal static ConfigEntry<bool> CfgChemistryLabels, CfgContainerAutoRename;
        internal static ConfigEntry<bool> CfgCompositionCurrent, CfgCompositionExpected, CfgCompositionGrade;
        internal static ConfigEntry<bool> CfgPipeComposition, CfgShiftComposition, CfgUnlockMachineModules;
        internal static ConfigEntry<bool> CfgWindowSnap, CfgWindowPin;
        internal static ConfigEntry<bool> CfgWindowSnapRequiresShift, CfgWindowPinButton;
        internal static ConfigEntry<bool> CfgChemistryExtendedContainers, CfgEmptyContainerNames;
        internal static ConfigEntry<bool> CfgAutoBlend, CfgAutoExtraction, CfgRapidReactions, CfgFacilityPreview, CfgRapidBoiling, CfgSmartExtrusion;
        internal static ConfigEntry<bool> CfgWineAppraisal;
        internal static ConfigEntry<float> CfgInspectionX, CfgInspectionY;


        // ---- hotkeys ----
        internal sealed class HotkeyBinding
        {
            internal readonly string Id;
            internal readonly string Label;
            internal readonly ConfigEntry<KeyCode> Config;
            internal readonly KeyCode Default;

            internal HotkeyBinding(string id, string label, ConfigEntry<KeyCode> config, KeyCode fallback)
            {
                Id = id; Label = label; Config = config; Default = fallback;
            }
        }

        internal static List<HotkeyBinding> Hotkeys = new();

        internal static string KeyName(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.None: return InspectionLocale.Text("<未设置>", "<unbound>");
                case KeyCode.Escape: return "Esc";
                case KeyCode.Return: return "Enter";
                case KeyCode.UpArrow: return "↑";
                case KeyCode.DownArrow: return "↓";
                case KeyCode.LeftShift: return "L-Shift";
                case KeyCode.RightShift: return "R-Shift";
                case KeyCode.LeftControl: return "L-Ctrl";
                case KeyCode.RightControl: return "R-Ctrl";
                case KeyCode.LeftAlt: return "L-Alt";
                case KeyCode.RightAlt: return "R-Alt";
                case KeyCode.BackQuote: return "`";
                case KeyCode.Space: return "Space";
                case KeyCode.Mouse2: return InspectionLocale.Text("鼠标中键", "Mouse middle");
                case KeyCode.Mouse3: return InspectionLocale.Text("鼠标侧键1", "Mouse side 1");
                case KeyCode.Mouse4: return InspectionLocale.Text("鼠标侧键2", "Mouse side 2");
            }

            string name = key.ToString();
            if (name.StartsWith("Alpha", StringComparison.Ordinal)) return name.Substring(5);
            if (name.StartsWith("Keypad", StringComparison.Ordinal)) return "Num" + name.Substring(6);
            if (name.StartsWith("Joystick", StringComparison.Ordinal)) return "Pad";
            return name;
        }

        /// <summary>改键：若目标键已被本 mod 的另一动作占用，两者交换，避免两个功能共用一键。</summary>
        internal static void SetHotkey(ConfigEntry<KeyCode> target, KeyCode key)
        {
            if (ToolboxIntegration.PeerKeyUsed(key, target == CfgKeyPanel))
            {
                PanelNotice.Show(InspectionLocale.Text("此按键已被QuickSL使用，请选择其他按键。", "This key is used by QuickSL. Choose another key."), true);
                return;
            }
            HotkeyBinding self = null;
            HotkeyBinding clash = null;
            foreach (var binding in Hotkeys)
            {
                if (binding.Config == target) { self = binding; continue; }
                if (binding.Config.Value == key || (target == CfgKeyDetails || binding.Config == CfgKeyDetails)
                    && IsShift(key) && IsShift(binding.Config.Value)) clash = binding;
            }
            if (self == null) return;

            KeyCode previous = target.Value;
            if (key == KeyCode.None)
            {
                target.Value = KeyCode.None;
                Instance.Config.Save();
                LogSource?.LogInfo($"[Keys] {self.Label} disabled (no hotkey bound)");
                return;
            }
            if (clash != null)
            {
                clash.Config.Value = previous;
                LogSource?.LogInfo($"[Keys] {clash.Label} swapped to {KeyName(previous)}");
            }
            target.Value = key;
            Instance.Config.Save();
            LogSource?.LogInfo($"[Keys] {self.Label} -> {KeyName(key)}");
        }

        /// <summary>设置页的“查看日志”：在游戏内打开日志窗口，同时把路径复制到剪贴板。</summary>
        internal static void OpenLog()
        {
            string path = EventLog.Path;
            try { GUIUtility.systemCopyBuffer = path; } catch { }
            LogWindow.Toggle();
        }
        internal static void ResetHotkeys()
        {
            bool conflict = false;
            foreach (var binding in Hotkeys)
            {
                bool used = ToolboxIntegration.PeerKeyUsed(binding.Default, binding.Config == CfgKeyPanel);
                binding.Config.Value = used ? KeyCode.None : binding.Default;
                conflict |= used;
            }
            Instance.Config.Save();
            LogSource?.LogInfo("[Keys] all hotkeys reset to defaults");
            if (conflict) PanelNotice.Show(InspectionLocale.Text("被QuickSL占用的默认按键已留空，请手动选择其他按键。", "Default keys already used by QuickSL were left unbound. Choose other keys."), true);
        }

        internal static bool HotkeyInUse(KeyCode key, ConfigEntry<KeyCode> except)
        {
            if (key == KeyCode.None) return false;
            foreach (var binding in Hotkeys)
                if (binding.Config != except && (binding.Config.Value == key
                    || (except == CfgKeyDetails || binding.Config == CfgKeyDetails) && IsShift(key) && IsShift(binding.Config.Value))) return true;
            return false;
        }

        private static bool IsShift(KeyCode key) => key == KeyCode.LeftShift || key == KeyCode.RightShift;



        public void Init(ModManifest manifest) { Manifest = manifest; }
        public object GetService(Type type) => type == typeof(IDictionary<string, object>) && Enabled ? ToolboxIntegration.Services : null;
        public void OnEnable()
        {
            Instance = this;
            string gameVersion = Application.version;
            AutoBlendSupported = ChemistryRules.ToolboxAutoBlendSupported(gameVersion);
            NativeAutoBlendPresent = typeof(MachineBlender).GetMethod("IsAutoBlendOn", new[] { typeof(GameItem) })?.IsStatic == true;
            ProportionalPurifier = ChemistryRules.UsesProportionalPurifier(gameVersion);
            LogSource = new ModLogger();
            if (Manifest != null) ModLogger.Log = new ModLog(Manifest);
            Config = new ModConfig();
            Config.ImportLegacy(ToolboxIntegration.LegacySettings());
            CfgAutoAppraisal = Config.Bind("AutoAppraisal", "Enabled", true,
                "Auto-fill the appraisal quote with the game's correct value.");
            CfgAutoSubmit = Config.Bind("AutoAppraisal", "AutoSubmit", false,
                "Submit the quote automatically (no confirm click needed).");
            CfgAlwaysOverwrite = Config.Bind("AutoAppraisal", "AlwaysOverwrite", false,
                "Rewrite the quote on every panel refresh (otherwise only once per item).");
            CfgSkipCustomerDialogue = Config.Bind("Dialogue", "SkipCustomerDialogue", false,
                "Advance ordinary customer dialogue and skip routine phone greetings to choices or supported order menus.");
            CfgDoubleClickInspection = Config.Bind("Inspection", "DoubleClickToInspect", true,
                "Double-click an inspectable item to apply an owned magnifying glass. Other items keep their original double-click actions.");
            CfgQuickInspection = Config.Bind("Inspection", "ShowQuickInspection", true,
                "Show the draggable read-only quick inspection summary on the native inspection page.");
            CfgInspectionX = Config.Bind("Inspection", "SummaryPositionX", 1f,
                "Quick inspection horizontal position within its available travel, from 0 (left) to 1 (right).");
            CfgInspectionY = Config.Bind("Inspection", "SummaryPositionY", 1f,
                "Quick inspection vertical position within its available travel, from 0 (top) to 1 (bottom).");
            CfgQuickInspection.SettingChanged += (_, _) => QuickInspectionPatch.SettingsChanged();
            CfgTooltipChanges = Config.Bind("Tooltips", "ModifyRegular", true,
                "Master switch for regular tooltip annotations, naming, machine warnings and details hints. Does not control Shift details or automation.");
            CfgItemDetails = Config.Bind("Tooltips", "ItemDetails", true,
                "Independent master switch for held-key details, forced hover tooltips and pinned item details.");
            CfgWaterQuality = Config.Bind("WaterQuality", "Enabled", true,
                "Show water-quality names and mismatch highlights on liquid containers.");
            CfgWaterQuality.SettingChanged += (_, _) => WaterQualityPatch.SettingsChanged();
            CfgPipeComposition = Config.Bind("WaterQuality", "PipeComposition", true,
                "Hold the item-details key to show all nonzero tap-water constituents using today's native purity and distribution, without drawing random numbers.");
            CfgShiftComposition = Config.Bind("Chemistry", "ShiftComposition", true,
                "Hold the item-details key over a liquid container to replace its tooltip with read-only composition details.");
            CfgUnlockMachineModules = Config.Bind("Machines", "UnlockWorkingModules", false,
                "Bypass running-machine module-bay locks only. Does not change lock fields, work tags or ingredient/battery locks.");
            CfgWindowSnap = Config.Bind("Windows", "ShiftSnap", true,
                "Align adjacent edges when dragging native movable windows.");
            CfgWindowPin = Config.Bind("Windows", "ShiftPin", true,
                "Shift-middle-click a title bar to toggle pinning; most recently pinned stays highest. Double-left-click is not used.");
            CfgWindowSnapRequiresShift = Config.Bind("Windows", "SnapRequiresShift", false,
                "Only snap windows while holding either physical Shift key. Off snaps without a modifier.");
            CfgWindowPinButton = Config.Bind("Windows", "PinButton", false,
                "Show a separate pin/unpin button on native window title bars.");
            CfgChemistry = Config.Bind("Chemistry", "Enabled", true,
                "Master switch for chemistry annotations, tooltip naming, automatic blending, rapid extraction, rapid chemical reactions and facility previews.");
            CfgChemistry.SettingChanged += (_, _) => WaterQualityPatch.SettingsChanged();
            CfgChemistryLabels = Config.Bind("Chemistry", "CompositionLabels", true,
                "Show chemical composition, share, purity and grade annotations.");
            CfgChemistryLabels.SettingChanged += (_, _) => WaterQualityPatch.SettingsChanged();
            CfgCompositionCurrent = Config.Bind("Chemistry", "ShowCurrentShare", true,
                "Include current percentage in chemistry composition labels.");
            CfgCompositionExpected = Config.Bind("Chemistry", "ShowExpectedPurity", false,
                "Include predicted purified percentage in chemistry composition labels.");
            CfgCompositionGrade = Config.Bind("Chemistry", "ShowGrade", false,
                "Include predicted grade in chemistry composition labels.");
            CfgCompositionCurrent.SettingChanged += (_, _) => WaterQualityPatch.SettingsChanged();
            CfgCompositionExpected.SettingChanged += (_, _) => WaterQualityPatch.SettingsChanged();
            CfgCompositionGrade.SettingChanged += (_, _) => WaterQualityPatch.SettingsChanged();
            CfgContainerAutoRename = Config.Bind("Chemistry", "ContainerAutoRename", true,
                "Rename liquid containers and seeded hydroponic machines in tooltips only.");
            CfgChemistryExtendedContainers = Config.Bind("Chemistry", "ExtendedContainers", true,
                "Include containers from 150 mL with no upper capacity limit. Droppers and measuring vessels remain excluded from component naming.");
            CfgChemistryExtendedContainers.SettingChanged += (_, _) => WaterQualityPatch.SettingsChanged();
            CfgEmptyContainerNames = Config.Bind("Chemistry", "EmptyContainerNames", true,
                "Distinguish empty micro bottles, water pitchers, jugs and variable-capacity water tanks in tooltips.");
            CfgAutoBlend = Config.Bind("Chemistry", "AutoBlend", true,
                "Blend compatible ingredients after player placement. Mixed-product batches leave incompatible ingredients at their source; whole-item outputs must fit.");
            CfgSmartExtrusion = Config.Bind("Chemistry", "SmartExtrusion", true,
                "Select the chemical finisher product when an inserted container has at least 70% of one matching recipe ingredient. Does not start production.");
            CfgAutoExtraction = Config.Bind("Chemistry", "AutoExtraction", false,
                "Complete alcohol extraction of mushroom and coffee mush. Volume may exceed capacity; independent of RapidReactions.");
            CfgRapidReactions = Config.Bind("Chemistry", "RapidReactions", false,
                "Complete the nine supported non-thermal reagent reactions. Independent of AutoExtraction; preserve native conditions, bounded progress and thermal rates.");
            CfgRapidBoiling = Config.Bind("Chemistry", "RapidBoiling", false,
                "On a hotplate only, fully remove lipobond agent, alcohol, water and microbes once their native temperature conditions are met. Other thermal reactions are unchanged.");
            CfgFacilityPreview = Config.Bind("Chemistry", "FacilityPreview", true,
                "Show read-only next-cycle projections for aquaculture, purifiers, hydroponics and evaporators.");
            CfgWineAppraisal = Config.Bind("Wine", "Enabled", true,
                "Show glowberry condition and unfermented-bottle quality annotations.");
            CfgAutoAppraisal.SettingChanged += (_, _) => AppraisalPatch.Reset();
            CfgAutoSubmit.SettingChanged += (_, _) => AppraisalPatch.Reset();
            CfgAlwaysOverwrite.SettingChanged += (_, _) => AppraisalPatch.Reset();


            CfgKeyDetails = Config.Bind("Inspection", "KeyItemDetails", KeyCode.LeftShift,
                "Hold to show item composition and machine projections. Wine annotations are always visible when enabled. Either Shift works when bound to Shift; None disables details.");

            Config.MigratePanelHotkey();
            CfgKeyPanel = Config.Bind("Panel", "KeyTogglePanel", KeyCode.F8, "Open the toolbox; shared with QuickSL when both use the same panel key.");
            CfgVerboseLog = Config.Bind("Logging", "Verbose", false, "Detailed diagnostics; errors always logged.");
            CfgUpdateSeen = Config.Bind("Updates", "LastShownVersion", "", "Last acknowledged toolbox brief revision.");
            Hotkeys = new List<HotkeyBinding> {
                new HotkeyBinding("panel", "显示 / 隐藏工具箱", CfgKeyPanel, KeyCode.F8),
                new HotkeyBinding("details", "展示物品详细信息", CfgKeyDetails, KeyCode.LeftShift)
            };
            Config.Save();
            Config.SaveOnConfigSet = true;
            Enabled = true;
            ToolboxLoadGuard.Enable();
            NativeToolboxSettings.Register();
            ToolboxRuntime.Ensure();
            ToolboxIntegration.Tick();
            EventLog.Write("[Session] Shift Toolbox " + Version + " game=" + gameVersion
                + " autoBlendSupported=" + AutoBlendSupported + "; legacy configuration imported read-only");
        }
        public void OnDisable()
        {
            Enabled = false;
            ToolboxLoadGuard.Disable();
            NativeToolboxSettings.Disable();
            UpdateNotice.Disable();
            TooltipHooks.Disable();
            ToolboxIntegration.Disable();
            ToolboxRuntime.Clear();
            NativeWindowGestures.Disable();
            QuickInspectionPatch.HideAndRelease();
            LogWindow.Close();
            ToolboxPanel.Release();
            ToolboxRuntime.Release();
        }
        internal static bool Down(ConfigEntry<KeyCode> entry) => !ToolboxPanel.SuppressHotkeys && !ToolboxIntegration.PeerCapturing
            && entry != null && entry.Value != KeyCode.None && Input.GetKeyDown(entry.Value);
        internal static PlayerStore Store() { try { return PlayerStore.IsInstanceExist() ? PlayerStore.Instance : null; } catch { return null; } }
    }
}
