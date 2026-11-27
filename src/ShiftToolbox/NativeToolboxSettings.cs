using System;
using System.Collections.Generic;

namespace ShiftToolbox
{
    internal static class NativeToolboxSettings
    {
        private static readonly List<Action> Unsubscribe = new();
        internal static void Register()
        {
            Disable();
            var config = ModHelper.GetConfig(Plugin.Guid);
            Bind(config, "WaterQuality.Enabled", Plugin.CfgWaterQuality, "水质标注", "Water quality labels");
            Bind(config, "Chemistry.Enabled", Plugin.CfgChemistry, "化学辅助", "Chemistry assist");
        }
        private static void Bind(global::ModConfig config, string key, ConfigEntry<bool> xml, string zh, string en)
        {
            var native = config.Define(key, true, "Shift Toolbox", () => InspectionLocale.Text(zh, en));
            native.Set(xml.Value);
            Action<bool> apply = value => xml.Value = value;
            EventHandler mirror = (_, _) => native.Set(xml.Value);
            native.OnChanged += apply;
            xml.SettingChanged += mirror;
            Unsubscribe.Add(() => { native.OnChanged -= apply; xml.SettingChanged -= mirror; });
        }
        internal static void Disable()
        {
            foreach (var action in Unsubscribe) action();
            Unsubscribe.Clear();
        }
    }
}
