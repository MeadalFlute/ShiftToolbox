using System;
using System.IO;

namespace ShiftToolbox
{
    internal static class ToolboxFiles
    {
        internal static string Read(string name) => ModHelper.ReadModDataFileText(Plugin.Guid, name);
        internal static void Write(string name, string text) => ModHelper.WriteModDataFileText(Plugin.Guid, name, text);
        internal static bool Delete(string name) => ModHelper.DeleteModDataFile(Plugin.Guid, name);
        internal static string FullPath(string name) => Path.Combine(ModHelper.GetModDataFolder(Plugin.Guid), name);
    }
}
