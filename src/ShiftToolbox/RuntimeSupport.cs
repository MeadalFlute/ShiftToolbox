using System;
using System.Runtime.CompilerServices;
using System.Threading;
using UnityEngine;

namespace System.Runtime.CompilerServices { internal sealed class IsExternalInit { } }
namespace ShiftToolbox
{
    internal static class RuntimeIdentity
    {
        private sealed class Identity { internal readonly IntPtr Value = new IntPtr(Interlocked.Increment(ref _next)); }
        private static long _next;
        private static readonly ConditionalWeakTable<object, Identity> Ids = new();
        internal static IntPtr Id(object value) => ReferenceEquals(value, null) ? IntPtr.Zero : Ids.GetValue(value, _ => new Identity()).Value;
        internal static T Cast<T>(this object value) where T : class => (T)value;
        internal static T TryCast<T>(this object value) where T : class => value as T;
    }
    internal static class GameFields
    {
        internal static T Get<T>(object owner, string name) => ModReflect.Get<T>(owner, name);
        internal static void Set<T>(object owner, string name, T value) => ModReflect.Set(owner, name, value);
        internal static bool PhoneBusy(PhoneUIManager phone) => phone != null && (Get<bool>(phone, "isCalling") || Get<bool>(phone, "isTalking"));
    }
    internal static class EventLog
    {
        internal const string FileName = "ShiftToolbox.log";
        internal static string Path => ToolboxFiles.FullPath(FileName);
        internal static bool Verbose => Plugin.CfgVerboseLog?.Value == true;
        internal static void Write(string text)
        {
            try { RollingLog.Append(FileName, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + text); }
            catch (Exception e) { Plugin.LogSource?.LogWarning("Log write failed: " + e.Message); }
            Plugin.LogSource?.LogInfo(text);
        }
        internal static void Debug(string text) { if (Verbose) Write(text); }
    }
    internal static class PanelNotice
    {
        internal static void Show(string text, bool warning = false)
        {
            EventLog.Write("[Notice] " + text);
            ToolboxPanel.ShowNotice(text);
        }
    }
}
