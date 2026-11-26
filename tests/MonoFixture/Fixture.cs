using System;
using System.Reflection;

public static partial class OfflineMonoFixture
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    public static void Run(string path)
    {
        var mod = Assembly.LoadFrom(path);
        if (mod.GetReferencedAssemblies().Length == 0) throw new Exception("Invalid toolbox assembly");
        mod.GetType("ShiftToolbox.Plugin", true).GetField("Enabled", All).SetValue(null, true);
        CheckQualityOfLife(mod, Assembly.Load("Assembly-CSharp"));
        Console.WriteLine("PASS standalone Toolbox game-Mono fixture without QuickSL or its static layouts");
    }
}
