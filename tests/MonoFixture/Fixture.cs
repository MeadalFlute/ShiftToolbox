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
        var blend = mod.GetType("ShiftToolbox.ChemistryAutomation", true);
        if (!(bool)blend.GetMethod("InspectBlendMethods", All).Invoke(null, null))
            throw new Exception("Unpatched game methods must admit direct blending: " + blend.GetField("_fastBlendBlocker", All).GetValue(null));
        Console.WriteLine("PASS direct blend resolves actual game methods including overloaded tag accessors");
        CheckWorkshopBlendPatches(blend);
        CheckQualityOfLife(mod, Assembly.Load("Assembly-CSharp"));
        Console.WriteLine("PASS standalone Toolbox game-Mono fixture without QuickSL or its static layouts");
    }
}
