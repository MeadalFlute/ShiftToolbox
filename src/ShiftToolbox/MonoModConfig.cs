using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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
        private readonly string _path;
        internal bool SaveOnConfigSet { get; set; }
        internal ModConfig() : this(Path.Combine(Application.persistentDataPath, "ShiftToolbox.settings.xml")) { }
        internal ModConfig(string path)
        {
            _path = path;
            if (File.Exists(_path))
            {
                try
                {
                    foreach (var entry in XDocument.Load(_path).Root.Elements("Entry"))
                        _values[(string)entry.Attribute("key")] = (string)entry.Attribute("value");
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[ShiftToolbox] Configuration unreadable; preserving original: " + e.Message);
                    File.Copy(_path, _path + ".unreadable-" + DateTime.Now.ToString("yyyyMMddHHmmss"), false);
                }
            }
        }
        internal void Set(string key, string value) => _values[key] = value;
        internal void ImportLegacy()
        {
            if (_values.ContainsKey("Migration.QuickSL099")) return;
            string path = Path.Combine(Path.GetDirectoryName(_path), "PSTools.settings.xml");
            if (File.Exists(path))
            {
                try
                {
                    foreach (var entry in XDocument.Load(path).Root.Elements("Entry"))
                    {
                        string key = (string)entry.Attribute("key"), value = (string)entry.Attribute("value");
                        if (key == null || value == null || _values.ContainsKey(key)) continue;
                        if (LegacyToolKey(key)) _values[key] = value;
                    }
                }
                catch (Exception e) { EventLog.Write("[Migration] legacy settings unreadable; retry next start: " + e.Message); return; }
            }
            _values["Migration.QuickSL099"] = "true";
        }
        internal static bool LegacyToolKey(string key) => key.StartsWith("AutoAppraisal.", StringComparison.Ordinal)
            || key == "Dialogue.SkipCustomerDialogue" || key.StartsWith("Inspection.", StringComparison.Ordinal)
            || key.StartsWith("WaterQuality.", StringComparison.Ordinal) || key.StartsWith("Chemistry.", StringComparison.Ordinal)
            || key.StartsWith("Machines.", StringComparison.Ordinal) || key.StartsWith("Windows.", StringComparison.Ordinal)
            || key.StartsWith("Wine.", StringComparison.Ordinal);
        internal ConfigEntry<T> Bind<T>(string section, string key, T defaultValue, string description)
        {
            string fullKey = section + "." + key;
            T value = defaultValue;
            if (_values.TryGetValue(fullKey, out string raw))
            {
                try
                {
                    value = (T)(typeof(T).IsEnum ? Enum.Parse(typeof(T), raw, true)
                        : Convert.ChangeType(raw, typeof(T), CultureInfo.InvariantCulture));
                }
                catch { value = defaultValue; }
            }
            _values[fullKey] = Convert.ToString(value, CultureInfo.InvariantCulture);
            return new ConfigEntry<T>(value, this, fullKey);
        }
        internal void Save()
        {
            var doc = new XDocument(new XElement("ShiftToolbox",
                _values.OrderBy(pair => pair.Key).Select(pair => new XElement("Entry",
                    new XAttribute("key", pair.Key), new XAttribute("value", pair.Value)))));
            string temp = _path + ".tmp";
            doc.Save(temp);
            if (File.Exists(_path)) File.Replace(temp, _path, _path + ".bak");
            else File.Move(temp, _path);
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
