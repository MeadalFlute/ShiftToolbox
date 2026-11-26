using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Xml.Linq;

if (args.Length < 3) throw new ArgumentException("Contracts <game> <dll> <manifest> [quicksl.dll]");
string managed = Path.Combine(args[0], "Probably Stolen_Data", "Managed");
AssemblyLoadContext.Default.Resolving += (_, name) =>
{
    string file = Path.Combine(managed, name.Name + ".dll");
    return File.Exists(file) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(file) : null;
};
var game = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(managed, "Assembly-CSharp.dll"));
var mod = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
void Check(bool value, string message) { if (!value) throw new Exception(message); }
var plugin = mod.GetType("ShiftToolbox.Plugin", true);
Check(!mod.GetReferencedAssemblies().Any(a => a.Name.StartsWith("ProbablyStolenTools")), "Toolbox must not reference QuickSL or layouts");
Check(!mod.GetTypes().Any(t => t.Name is "StateGraph" or "CustomerCheckpoint" or "Rewind"), "Toolbox contains snapshot backend");
var manifest = XDocument.Load(args[2]).Root;
Check(manifest.Element("ID").Value == "shift.toolbox" && manifest.Element("Author").Value == "米德"
    && manifest.Element("ModVersion").Value == (string)plugin.GetField("Version").GetRawConstantValue(), "Toolbox identity/version mismatch");
Console.WriteLine("PASS independent assembly, feature ownership and manifest identity");
int hooks = 0;
foreach (var type in mod.GetTypes())
{
    var attributes = type.GetCustomAttributesData().Where(a => a.AttributeType.FullName == "HarmonyLib.HarmonyPatch").ToArray();
    if (attributes.Length == 0) continue;
    Type target = null; string name = null;
    foreach (var argument in attributes.SelectMany(a => a.ConstructorArguments))
    {
        if (argument.ArgumentType == typeof(Type)) target = (Type)argument.Value;
        if (argument.ArgumentType == typeof(string)) name = (string)argument.Value;
    }
    Check(target != null && name != null, "Unresolved hook: " + type.Name);
    var methods = target.GetMethods(All).Where(m => m.Name == name).ToArray();
    Check(methods.Length == 1, "Missing/ambiguous hook: " + target.Name + "." + name);
    var original = methods[0];
    foreach (var patch in type.GetMethods(All).Where(m => m.GetCustomAttributesData().Any(a => a.AttributeType.Namespace == "HarmonyLib")))
        foreach (var parameter in patch.GetParameters())
        {
            if (parameter.Name is "__state" or "__exception") continue;
            Type expected = parameter.Name == "__instance" ? target : parameter.Name == "__result" ? original.ReturnType
                : original.GetParameters().SingleOrDefault(p => p.Name == parameter.Name)?.ParameterType;
            if (expected == null && parameter.Name.StartsWith("__") && int.TryParse(parameter.Name[2..], out int index)) expected = original.GetParameters()[index].ParameterType;
            Check(expected != null, "Unknown injection: " + type.Name + "." + parameter.Name);
            if (expected.IsByRef) expected = expected.GetElementType();
            Type actual = parameter.ParameterType.IsByRef ? parameter.ParameterType.GetElementType() : parameter.ParameterType;
            Check(actual.IsAssignableFrom(expected), "Wrong hook argument: " + type.Name + "." + parameter.Name);
        }
    hooks++;
}
Console.WriteLine("PASS " + hooks + " native hook signatures");
var loadedNames = Directory.GetFiles(managed, "*.dll").Select(Path.GetFileNameWithoutExtension).ToHashSet(StringComparer.OrdinalIgnoreCase);
game.GetType("ModLoader").GetField("gameAssemblyNames", All).SetValue(null, loadedNames);
object[] parseArgs = { Path.GetDirectoryName(Path.GetFullPath(args[2])), null };
Check(game.GetType("ModLoader").GetMethod("ParseManifestForTools").Invoke(null, parseArgs) != null && parseArgs[1] == null, "Native parser rejected manifest");
var scan = game.GetType("ModScanner").GetMethod("Scan").Invoke(null, new object[] { new[] { mod.Location }, null, null, false });
foreach (var field in scan.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
{
    var value = field.GetValue(scan);
    Console.WriteLine("SCAN " + field.Name + ": " + (value is System.Collections.IEnumerable list && value is not string ? string.Join(", ", list.Cast<object>()) : value));
}
Check(!(bool)scan.GetType().GetProperty("Refused").GetValue(scan), "Official scanner refused toolbox");
var capabilities = ((IEnumerable<string>)scan.GetType().GetField("Capabilities").GetValue(scan)).ToArray();
Check(capabilities.All(c => c == "files"), "Unexpected toolbox permission");
foreach (string field in new[] { "Pending", "HardFlags" })
    Check(!((System.Collections.IEnumerable)scan.GetType().GetField(field).GetValue(scan)).Cast<object>().Any(), "Unexpected scanner " + field);
Console.WriteLine("PASS native manifest parser and files-only loader scan");

string root = Path.Combine(AppContext.BaseDirectory, "shift-toolbox-contract-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
try
{
    string oldPath = Path.Combine(root, "PSTools.settings.xml"), newPath = Path.Combine(root, "ShiftToolbox.settings.xml");
    File.WriteAllText(oldPath, "<ProbablyStolenTools><Entry key=\"Chemistry.AutoBlend\" value=\"False\"/><Entry key=\"Inspection.KeyItemDetails\" value=\"Mouse3\"/><Entry key=\"Snapshot.MaxObjects\" value=\"900000\"/><Entry key=\"Rewind.KeyTogglePanel\" value=\"F8\"/><Entry key=\"Panel.X\" value=\"123\"/></ProbablyStolenTools>");
    File.WriteAllText(newPath, "<ShiftToolbox><Entry key=\"Chemistry.AutoBlend\" value=\"True\"/></ShiftToolbox>");
    string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(oldPath)));
    var config = mod.GetType("ShiftToolbox.ModConfig", true);
    object Open() => config.GetConstructor(All, null, new[] { typeof(string) }, null).Invoke(new object[] { newPath });
    var instance = Open(); config.GetMethod("ImportLegacy", All).Invoke(instance, null); config.GetMethod("Save", All).Invoke(instance, null);
    var values = XDocument.Load(newPath).Root.Elements("Entry").ToDictionary(e => (string)e.Attribute("key"), e => (string)e.Attribute("value"));
    Check(values["Chemistry.AutoBlend"] == "True" && values["Inspection.KeyItemDetails"] == "Mouse3" && values["Migration.QuickSL099"] == "true", "Migration overwrote settings or missed key");
    Check(!values.ContainsKey("Snapshot.MaxObjects") && !values.ContainsKey("Rewind.KeyTogglePanel") && !values.ContainsKey("Panel.X"), "Migration imported rewind/window state");
    Check(hash == Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(oldPath))), "Legacy configuration modified");
    File.WriteAllText(oldPath, "<ProbablyStolenTools><Entry key=\"Wine.Enabled\" value=\"False\"/></ProbablyStolenTools>");
    instance = Open(); config.GetMethod("ImportLegacy", All).Invoke(instance, null); config.GetMethod("Save", All).Invoke(instance, null);
    Check(!XDocument.Load(newPath).Root.Elements("Entry").Any(e => (string)e.Attribute("key") == "Wine.Enabled"), "Migration ran twice");
    Check(File.Exists(newPath + ".bak"), "Atomic settings backup missing");
    Console.WriteLine("PASS read-only whitelist migration, existing preference priority, one-time persistence and atomic backup");
}
finally { Directory.Delete(root, true); }

plugin.GetField("Enabled", All).SetValue(null, true);
ChemistryNativeTests.Run(mod, game);
var service = (IServiceProvider)Activator.CreateInstance(plugin);
var dictionary = (IDictionary<string, object>)service.GetService(typeof(IDictionary<string, object>));
Check((int)dictionary["protocol"] == 1 && (string)dictionary["modId"] == "shift.toolbox", "Protocol identity mismatch");
Check(service.GetService(typeof(string)) == null && dictionary["reset"] is Action && dictionary["capturing"] is Func<bool>, "Protocol type mismatch");
var keyType = Assembly.Load("UnityEngine.CoreModule").GetType("UnityEngine.KeyCode", true);
Check(dictionary["keys"].GetType() == typeof(Func<>).MakeGenericType(keyType.MakeArrayType()), "Hotkey protocol type mismatch");
var hotkeys = (System.Collections.IList)plugin.GetField("Hotkeys", All).GetValue(null);
var bindingType = mod.GetType("ShiftToolbox.Plugin+HotkeyBinding", true);
var configType = mod.GetType("ShiftToolbox.ModConfig", true);
var keyConfig = configType.GetConstructor(All, null, new[] { typeof(string) }, null).Invoke(new object[] { Path.Combine(root, "unused.xml") });
var leftShift = Enum.Parse(keyType, "LeftShift");
var entry = configType.GetMethod("Bind", All).MakeGenericMethod(keyType).Invoke(keyConfig, new[] { "Inspection", "KeyItemDetails", leftShift, "test" });
hotkeys.Add(bindingType.GetConstructors(All).Single().Invoke(new[] { "details", "test", entry, leftShift }));
var exportedKeys = (Array)((Delegate)dictionary["keys"]).DynamicInvoke();
Check(exportedKeys.Length == 1 && Equals(exportedKeys.GetValue(0), leftShift), "Exported hotkeys do not reflect current settings");
var bridge = mod.GetType("ShiftToolbox.ToolboxIntegration", true);
var peer = bridge.GetField("_peer", All);
peer.SetValue(null, new Dictionary<string, object> { ["keys"] = dictionary["keys"] });
var used = bridge.GetMethod("PeerKeyUsed", All);
Check((bool)used.Invoke(null, new[] { Enum.Parse(keyType, "RightShift") })
    && !(bool)used.Invoke(null, new[] { Enum.Parse(keyType, "None") })
    && !(bool)used.Invoke(null, new[] { Enum.Parse(keyType, "F8") }), "Cross-mod key matching must unify Shift and ignore None");
peer.SetValue(null, new Dictionary<string, object> { ["busy"] = (Func<bool>)(() => true), ["capturing"] = (Func<bool>)(() => true) });
Check((bool)bridge.GetProperty("Busy", All).GetValue(null) && (bool)bridge.GetProperty("PeerCapturing", All).GetValue(null), "Restore/key-capture gates did not cross bridge");
peer.SetValue(null, null);
Check(!(bool)bridge.GetProperty("Busy", All).GetValue(null), "Standalone toolbox incorrectly blocked");
bridge.GetField("_legacy", All).SetValue(null, true);
Check((bool)bridge.GetProperty("Busy", All).GetValue(null), "Legacy bundled QuickSL must suspend toolbox");
bridge.GetField("_legacy", All).SetValue(null, false);
if (args.Length > 3)
{
    var quick = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[3]));
    Check(!quick.GetReferencedAssemblies().Any(a => a.Name == "ShiftToolbox"), "QuickSL has hard toolbox dependency");
    quick.GetType("ProbablyStolenTools.CustomerCheckpoint", true).GetField("PatchesReady", All).SetValue(null, true);
    var host = (IServiceProvider)Activator.CreateInstance(quick.GetType("ProbablyStolenTools.Plugin", true));
    var hostServices = (IDictionary<string, object>)host.GetService(typeof(IDictionary<string, object>));
    Check((int)hostServices["protocol"] == 1 && hostServices["busy"] is Func<bool> && hostServices["openToolbox"] is Action, "Host handshake types differ");
    Check(dictionary["mount"].GetType().GetGenericArguments().SequenceEqual(new[] { game.GetType("CustomUIWindow"), Assembly.Load("UnityEngine.CoreModule").GetType("UnityEngine.RectTransform") }), "Shared panel delegate type identity differs");
    var quickBridge = quick.GetType("ProbablyStolenTools.ToolboxBridge", true);
    quickBridge.GetField("_peer", All).SetValue(null, dictionary);
    Check((bool)quickBridge.GetMethod("PeerKeyUsed", All).Invoke(null, new[] { Enum.Parse(keyType, "RightShift") }), "QuickSL did not honor toolbox key ownership");
    quickBridge.GetField("_peer", All).SetValue(null, null);
    Console.WriteLine("PASS dual-assembly BCL/game delegate identity without a common DLL");
}
hotkeys.Clear();
Console.WriteLine("PASS protocol-v1 standalone, busy, input suppression, key ownership and legacy-bundle protection");
