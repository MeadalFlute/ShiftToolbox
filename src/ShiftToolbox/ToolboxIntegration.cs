using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftToolbox
{
    // Protocol v1 uses only BCL and public game types; neither mod references the other DLL.
    internal static class ToolboxIntegration
    {
        internal static readonly IDictionary<string, object> Services = new Dictionary<string, object>
        {
            ["protocol"] = 1, ["modId"] = Plugin.Guid,
            ["capturing"] = (Func<bool>)(() => ToolboxPanel.SuppressHotkeys),
            ["keys"] = (Func<KeyCode[]>)Keys,
            ["panelKey"] = (Func<KeyCode>)(() => Plugin.CfgKeyPanel?.Value ?? KeyCode.None),
            ["actionKeys"] = (Func<KeyCode[]>)ActionKeys,
            ["reset"] = (Action)ToolboxRuntime.Clear,
            ["mount"] = (Action<CustomUIWindow, RectTransform>)ToolboxPanel.Mount,
            ["unmount"] = (Action)ToolboxPanel.Unmount
        };
        private static IDictionary<string, object> _peer;
        private static float _next;
        private static bool _legacy, _hooked;
        private static string _error;
        private static KeyCode[] Keys()
        {
            var keys = new KeyCode[Plugin.Hotkeys.Count];
            for (int i = 0; i < keys.Length; i++) keys[i] = Plugin.Hotkeys[i].Config.Value;
            return keys;
        }
        private static KeyCode[] ActionKeys()
        {
            var keys = new List<KeyCode>();
            foreach (var binding in Plugin.Hotkeys)
                if (binding.Config != Plugin.CfgKeyPanel) keys.Add(binding.Config.Value);
            return keys.ToArray();
        }
        internal static bool SharedPanelKey
            => _peer != null && _peer.TryGetValue("panelKey", out var f) && f is Func<KeyCode> get
                && Plugin.CfgKeyPanel?.Value != KeyCode.None && get() == Plugin.CfgKeyPanel?.Value;
        internal static bool PeerKeyUsed(KeyCode key, bool panel = false)
        {
            string service = panel && _peer != null && _peer.ContainsKey("actionKeys") ? "actionKeys" : "keys";
            if (key == KeyCode.None || _peer == null || !_peer.TryGetValue(service, out var f) || !(f is Func<KeyCode[]> get)) return false;
            foreach (var used in get())
                if (used == key || (used == KeyCode.LeftShift || used == KeyCode.RightShift) && (key == KeyCode.LeftShift || key == KeyCode.RightShift)) return true;
            return false;
        }
        internal static bool Active => Plugin.Enabled && !_legacy;
        internal static bool Busy => !Active || Loading || Read("busy");
        internal static bool Loading => ToolboxLoadGuard.Active || SaveManager.IsDecoding || Read("loading");
        internal static bool PeerCapturing => Read("capturing");
        internal static bool Shared => _peer != null;
        private static bool Read(string key)
        {
            try { return _peer != null && _peer.TryGetValue(key, out var value) && value is Func<bool> f && f(); }
            catch (Exception e) { if (_error != e.Message) EventLog.Write("[Bridge] peer state unavailable; pause: " + e.Message); _error = e.Message; return true; }
        }
        internal static void Disable()
        {
            TooltipHooks.Disable(); _hooked = false;
            TooltipCompatibility.Reset();
            _peer = null; _legacy = false; _next = 0; _error = null;
        }
        internal static bool OpenShared()
        {
            Tick(true);
            if (_peer == null || !_peer.TryGetValue("openToolbox", out var action) || !(action is Action open)) return false;
            open(); return true;
        }
        internal static IDictionary<string, string> LegacySettings()
        {
            foreach (var mod in ModLoader.Mods)
            {
                if (!mod.IsEnabled || mod.Manifest.ID != "dsh.probablystolen.tools" || !(mod.Instance is IServiceProvider provider)) continue;
                var services = provider.GetService(typeof(IDictionary<string, object>)) as IDictionary<string, object>;
                if (ValidPeer(services) && services.TryGetValue("legacySettings", out var value)
                    && value is Func<IDictionary<string, string>> read) return read();
            }
            return null;
        }
        private static bool ValidPeer(IDictionary<string, object> candidate)
            => candidate != null && candidate.TryGetValue("protocol", out var v) && v is int n && n == 1
                && candidate.TryGetValue("modId", out var id) && Equals(id, "dsh.probablystolen.tools");
        internal static void Tick(bool force = false)
        {
            if (!force && Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 1f;
            TooltipCompatibility.Refresh();
            if (Plugin.Instance?.Config?.NeedsLegacyImport == true && Plugin.Instance.Config.ImportLegacy(LegacySettings()))
            {
                Plugin.Instance.Config.Save();
                EventLog.Write("[Migration] QuickSL utility preferences imported through protocol; no unrestricted file access.");
            }
            IDictionary<string, object> peer = null;
            bool legacy = false;
            foreach (var mod in ModLoader.Mods)
            {
                if (!mod.IsEnabled || mod.Manifest.ID != "dsh.probablystolen.tools") continue;
                if (mod.Instance is IServiceProvider provider)
                {
                    var candidate = provider.GetService(typeof(IDictionary<string, object>)) as IDictionary<string, object>;
                    if (ValidPeer(candidate)) peer = candidate;
                }
                if (peer == null) legacy = true;
            }
            if (!ReferenceEquals(peer, _peer) || legacy != _legacy)
            {
                ToolboxRuntime.Clear();
                ToolboxPanel.Unmount();
                _peer = peer; _legacy = legacy;
                EventLog.Write("[Bridge] QuickSL=" + (legacy ? "legacy/incompatible; toolbox suspended" : peer != null ? "protocol-v1" : "absent; standalone"));
            }
            if (Active && !_hooked) { TooltipHooks.Enable(); _hooked = true; }
            if (!Active && _hooked) { TooltipHooks.Disable(); _hooked = false; }
        }
    }
}
