using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using UnityEngine;

namespace ShiftToolbox
{
    internal sealed class ConfigEntry<T>
    {
        private T _value;
        private readonly ModConfig _owner;
        private readonly string _key;
        internal string Key => _key;
        internal ConfigEntry(T value, ModConfig owner, string key)
        { _value = value; _owner = owner; _key = key; }
        internal T Value
        {
            get => _value;
            set
            {
                if (EqualityComparer<T>.Default.Equals(_value, value)) return;
                _value = value;
                _owner.Set(_key, Convert.ToString(value, CultureInfo.InvariantCulture));
                SettingChanged?.Invoke(this, EventArgs.Empty);
                if (_owner.SaveOnConfigSet) _owner.Save();
            }
        }
        internal event EventHandler SettingChanged;
    }

    internal sealed class ModConfig
    {
        private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);
        internal const string FileName = "ShiftToolbox.settings.xml";
        private readonly Func<string, string> _read;
        private readonly Action<string, string> _write;
        private readonly Action<string> _warn;
        private string _knownGood;
        private readonly HashSet<string> _explicitKeys = new(StringComparer.Ordinal);
        private readonly Dictionary<string, Action<string>> _bindings = new(StringComparer.Ordinal);
        internal bool SaveOnConfigSet { get; set; }
        internal ModConfig() : this(ToolboxFiles.Read, ToolboxFiles.Write) { }
        internal ModConfig(Func<string, string> read, Action<string, string> write)
            : this(read, write, message => Debug.LogWarning(message)) { }
        internal ModConfig(Func<string, string> read, Action<string, string> write, Action<string> warn)
        {
            _read = read; _write = write; _warn = warn;
            string text = read(FileName);
            if (text != null && TryLoad(text)) return;
            if (text != null)
            {
                try
                {
                    write(FileName + ".unreadable-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"), text);
                }
                catch (Exception e) { warn("[ShiftToolbox] Cannot preserve unreadable settings: " + e.Message); }
            }
            string backup = read(FileName + ".bak");
            if (backup != null) TryLoad(backup);
        }
        private bool TryLoad(string text)
        {
            try { Load(text); _knownGood = text; return true; }
            catch (Exception e) { _warn("[ShiftToolbox] Configuration unreadable; trying backup/defaults: " + e.Message); return false; }
        }
        private void Load(string text)
        {
            var root = XDocument.Parse(text).Root;
            if (root == null || root.Name != "ShiftToolbox") throw new FormatException("Invalid Shift Toolbox settings root.");
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in root.Elements("Entry"))
            {
                string key = (string)entry.Attribute("key"), value = (string)entry.Attribute("value");
                if (key == null || value == null) throw new FormatException("Invalid settings entry.");
                values[key] = value;
            }
            foreach (var pair in values) { _values[pair.Key] = pair.Value; _explicitKeys.Add(pair.Key); }
        }
        internal void Set(string key, string value) { _values[key] = value; _explicitKeys.Add(key); }
        internal void MigratePanelHotkey()
        {
            if (_values.ContainsKey("Migration.PanelDefaultF8")) return;
            if (!_values.TryGetValue("Panel.KeyTogglePanel", out string key) || key == "None")
                _values["Panel.KeyTogglePanel"] = "F8";
            _values["Migration.PanelDefaultF8"] = "true";
        }
        internal bool ImportLegacy(IDictionary<string, string> values)
        {
            if (!NeedsLegacyImport || values == null) return false;
            bool autoSave = SaveOnConfigSet;
            SaveOnConfigSet = false;
            try
            {
                foreach (var pair in values)
                {
                    if (pair.Key == null || pair.Value == null || _explicitKeys.Contains(pair.Key) || !LegacyToolKey(pair.Key)) continue;
                    _values[pair.Key] = pair.Value;
                    if (_bindings.TryGetValue(pair.Key, out var apply)) apply(pair.Value);
                    _explicitKeys.Add(pair.Key);
                }
                _values["Migration.QuickSL099"] = "true";
                return true;
            }
            finally { SaveOnConfigSet = autoSave; }
        }
        internal bool NeedsLegacyImport => !_values.ContainsKey("Migration.QuickSL099");
        internal static bool LegacyToolKey(string key) => key.StartsWith("AutoAppraisal.", StringComparison.Ordinal)
            || key == "Dialogue.SkipCustomerDialogue" || key.StartsWith("Inspection.", StringComparison.Ordinal)
            || key.StartsWith("WaterQuality.", StringComparison.Ordinal) || key.StartsWith("Chemistry.", StringComparison.Ordinal)
            || key.StartsWith("Machines.", StringComparison.Ordinal) || key.StartsWith("Windows.", StringComparison.Ordinal)
            || key.StartsWith("Wine.", StringComparison.Ordinal);
        internal ConfigEntry<T> Bind<T>(string section, string key, T defaultValue, string description)
        {
            string fullKey = section + "." + key;
            T value = defaultValue;
            T Parse(string raw)
            {
                try
                {
                    return (T)(typeof(T).IsEnum ? Enum.Parse(typeof(T), raw, true)
                        : Convert.ChangeType(raw, typeof(T), CultureInfo.InvariantCulture));
                }
                catch { return defaultValue; }
            }
            if (_values.TryGetValue(fullKey, out string raw)) value = Parse(raw);
            _values[fullKey] = Convert.ToString(value, CultureInfo.InvariantCulture);
            var bound = new ConfigEntry<T>(value, this, fullKey);
            _bindings[fullKey] = text => bound.Value = Parse(text);
            return bound;
        }
        internal void Save()
        {
            var doc = new XDocument(new XElement("ShiftToolbox",
                _values.OrderBy(pair => pair.Key).Select(pair => new XElement("Entry",
                    new XAttribute("key", pair.Key), new XAttribute("value", pair.Value)))));
            string text = doc.ToString();
            if (_knownGood != null) _write(FileName + ".bak", _knownGood);
            _write(FileName, text);
            _knownGood = text;
        }
    }

    internal sealed class ModLogger
    {
        // 指南要求用游戏的 ModLog：控制台里会带 [模组名] 前缀，玩家能分辨来源。
        internal static ModLog Log;

        internal void LogInfo(string message)
        {
            if (Log != null) { Log.Log(message); return; }
            Debug.Log("[ShiftToolbox] " + message);
        }

        internal void LogWarning(string message)
        {
            if (Log != null) { Log.Warning(message); return; }
            Debug.LogWarning("[ShiftToolbox] " + message);
        }

        internal void LogError(string message)
        {
            if (Log != null) { Log.Error(message); return; }
            Debug.LogError("[ShiftToolbox] " + message);
        }
    }
}
