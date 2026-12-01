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
{
    var panel = mod.GetType("ShiftToolbox.ToolboxPanel", true);
    var rowType = panel.GetNestedType("SettingRow", All);
    var rows = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(rowType));
    object Row(string keywords, object group = null, object parent = null, bool heading = false)
    {
        var row = Activator.CreateInstance(rowType, true);
        rowType.GetField("Keywords", All).SetValue(row, keywords);
        rowType.GetField("Heading", All).SetValue(row, heading);
        rowType.GetField("Group", All).SetValue(row, group);
        rowType.GetField("Parent", All).SetValue(row, parent);
        rows.Add(row);
        return row;
    }
    var group = Row("化学辅助 Chemistry", heading: true);
    var root = Row("化学辅助 Chemistry assist", group);
    var composition = Row("成分标注 Composition labels", group, root);
    var grade = Row("显示评分 Show grade", group, composition);
    var percentage = Row("当前占比 Current share", group, composition);
    Row("自动搅拌 Auto blend", group, root);
    var emptyGroup = Row("空分组 Empty group", heading: true);
    var filter = panel.GetMethod("VisibleRows", All);
    HashSet<object> Visible(string query) => ((System.Collections.IEnumerable)filter.Invoke(null, new object[] { query, rows }))
        .Cast<object>().ToHashSet();
    Check(Visible("grade").SetEquals(new[] { group, root, composition, grade }), "Search omitted parent context or included unrelated siblings");
    Check(Visible("composition").SetEquals(new[] { group, root, composition, grade, percentage }), "Parent search omitted child settings");
    Check(Visible("chemistry grade").SetEquals(new[] { group, root, composition, grade }), "Hierarchical keyword search failed");
    Check(Visible("no-such-option").Count == 0, "Unmatched search retained empty headings/guides");
    Check(Visible("").Count == 6 && !Visible("").Contains(emptyGroup), "Cleared search did not restore all nonempty settings groups");
    Check((int)rowType.GetProperty("Depth", All).GetValue(root) == 0
        && (int)rowType.GetProperty("Depth", All).GetValue(composition) == 1
        && (int)rowType.GetProperty("Depth", All).GetValue(grade) == 2, "Settings indentation lost parent depth");
    Console.WriteLine("PASS actual settings hierarchy: child/parent/multiword/empty search, ancestor context and two-level indentation");
    var boolEntry = mod.GetType("ShiftToolbox.ConfigEntry`1", true).MakeGenericType(typeof(bool));
    foreach (bool master in new[] { false, true })
        foreach (bool child in new[] { false, true })
        {
            object Entry(bool value) => Activator.CreateInstance(boolEntry, All, null, new object[] { value, null, "test" }, null);
            rowType.GetField("Config", All).SetValue(root, Entry(master));
            rowType.GetField("Config", All).SetValue(composition, Entry(child));
            var enabled = rowType.GetProperty("ParentsEnabled", All);
            Check((bool)enabled.GetValue(root), "Root must remain editable when disabled");
            Check((bool)enabled.GetValue(composition) == master, "Child gating diverged from declared parent");
            Check((bool)enabled.GetValue(grade) == (master && child), "Grandchild must require every ancestor");
            Check((bool)enabled.GetValue(group), "Heading must not acquire an artificial gate");
            var alpha = rowType.GetProperty("VisualAlpha", All);
            foreach (bool selected in new[] { false, true })
            {
                rowType.GetField("Config", All).SetValue(grade, Entry(selected));
                Check((float)alpha.GetValue(grade) == (master && child ? 1f : .45f),
                    "Disabled row must fade independently of its checked state");
                Check((bool)boolEntry.GetProperty("Value", All).GetValue(rowType.GetField("Config", All).GetValue(grade)) == selected,
                    "Disabled appearance must preserve the checked preference");
            }
            Check((float)alpha.GetValue(root) == 1f, "Root switch must not fade itself when unchecked");
        }
    Console.WriteLine("PASS settings use the declared hierarchy as the sole interaction dependency source");
    Console.WriteLine("PASS disabled settings fade for both checked states without altering stored preferences");
}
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
    Check(target != game.GetType("GameItem") || name is not ("GetValue" or "GetCurrentValue" or "GetNegociatedValue" or "SetShape" or "ValidateShapeState"),
        "Toolbox must not patch native item prices or shape: " + type.Name);
    Check(!(target == game.GetType("PlayerStore") && (name == "LoadGame" || name == "SaveGame"))
        && !target.Name.StartsWith("ES3") && target.Name != "SaveFiles" && target.Name != "SaveManager",
        "Toolbox must observe lifecycle events, not patch native save IO: " + type.Name);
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
var dragPatch = mod.GetType("ShiftToolbox.NativeWindowDragPatch", true);
var dragWriter = dragPatch.GetMethod("Prefix", All).GetParameters().Single(p => p.Name == "__state");
var dragReader = dragPatch.GetMethod("Postfix", All).GetParameters().Single(p => p.Name == "__state");
Check(dragWriter.IsOut && dragWriter.ParameterType.GetElementType() == dragReader.ParameterType,
    "Window drag geometry must be captured before native callbacks");
{
    var configClass = mod.GetType("ShiftToolbox.ModConfig", true);
    var snapConfig = configClass.GetConstructor(All, null, new[] { typeof(Func<string, string>), typeof(Action<string, string>) }, null)
        .Invoke(new object[] { (Func<string, string>)(_ => null), (Action<string, string>)((_, _) => { }) });
    var bind = configClass.GetMethod("Bind", All).MakeGenericMethod(typeof(bool));
    var snap = bind.Invoke(snapConfig, new object[] { "Windows", "ShiftSnap", true, "test" });
    var requires = bind.Invoke(snapConfig, new object[] { "Windows", "SnapRequiresShift", false, "test" });
    var snapField = plugin.GetField("CfgWindowSnap", All);
    var requiresField = plugin.GetField("CfgWindowSnapRequiresShift", All);
    var oldSnap = snapField.GetValue(null); var oldRequires = requiresField.GetValue(null);
    try
    {
        snapField.SetValue(null, snap); requiresField.SetValue(null, requires);
        var value = snap.GetType().GetProperty("Value", All);
        var requested = mod.GetType("ShiftToolbox.NativeWindowGestures", true).GetMethod("SnapRequested", All);
        foreach (bool enabled in new[] { false, true })
            foreach (bool required in new[] { false, true })
                foreach (bool held in new[] { false, true })
                {
                    value.SetValue(snap, enabled); value.SetValue(requires, required);
                    Check((bool)requested.Invoke(null, new object[] { held }) == (enabled && (!required || held)),
                        "Live window-snap bindings ignore master/modifier configuration");
                }
    }
    finally { snapField.SetValue(null, oldSnap); requiresField.SetValue(null, oldRequires); }
}
Console.WriteLine("PASS drag geometry writer/reader and all eight actual snapping configuration states");
{
    var family = game.GetType("UIFamilyLayer", true);
    Check(family.GetProperty("RaisedCanvas")?.GetMethod.IsPublic == true
        && family.GetMethod("SyncScale") != null && family.GetMethod("ReleaseWindow") != null
        && family.GetMethod("BringWindowsToFront") != null, "Native pin-layer public API missing");
    var tablet = game.GetType("NegotiationTabletFrame", true);
    Check(tablet.GetField("closeButton")?.IsPublic == true && tablet.GetField("clientName")?.IsPublic == true,
        "Tablet pin controls require public native close/name fields");
    var gestures = mod.GetType("ShiftToolbox.NativeWindowGestures", true);
    Check(gestures.GetMethod("WindowTitleHit", All) != null && gestures.GetField("_pinRoot", All) != null,
        "Native window geometry or shared pin container missing");
    var drag = game.GetType("UIDragHandler", true);
    Check(drag.GetField("canvas", All)?.FieldType.FullName == "UnityEngine.Canvas",
        "Tablet reparenting requires the native drag canvas cache");
    var tooltip = mod.GetType("ShiftToolbox.PinButtonTooltip", true);
    Check(tooltip.GetMethod("OnPointerExit", All) != null && tooltip.GetMethod("OnDisable", All) != null,
        "Pin tooltip exit/disable cleanup missing");
    Console.WriteLine("PASS public tablet close/name and native floating-layer contracts; live geometry/layering requires Unity");
}
string scannerDll = Environment.GetEnvironmentVariable("SHIFT_TOOLBOX_TEST_SCANNER_DLL");
if (!string.IsNullOrEmpty(scannerDll))
{
    var scannerAssembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(scannerDll));
    var hotspots = scannerAssembly.GetType("ConflictScanner.HotspotScan", true);
    var collect = hotspots.GetMethod("CollectFromFile", All, null, new[] { typeof(string), typeof(HashSet<string>) }, null);
    HashSet<string> Hits(string dll)
    {
        var result = new HashSet<string>();
        collect.Invoke(null, new object[] { Path.GetFullPath(dll), result });
        Check((int)hotspots.GetField("LastReadFailures", All).GetValue(null) == 0, "Conflict Scanner could not read toolbox DLL");
        return result;
    }
    var currentHits = Hits(args[1]);
    Console.WriteLine("CONFLICT SCANNER current hotspots: " + string.Join(", ", currentHits.Order()));
    Check(!currentHits.Any(hit => hit.StartsWith("savewrite|", StringComparison.Ordinal)), "Third-party conflict scanner still identifies save-IO hooks");
    string baseline = Environment.GetEnvironmentVariable("SHIFT_TOOLBOX_TEST_SCANNER_BASELINE");
    if (!string.IsNullOrEmpty(baseline))
    {
        var previousHits = Hits(baseline);
        Console.WriteLine("CONFLICT SCANNER previous hotspots: " + string.Join(", ", previousHits.Order()));
        Check(previousHits.Any(hit => hit.StartsWith("savewrite|", StringComparison.Ordinal)), "Expected old candidate save-IO heuristic was not reproduced");
    }
    Console.WriteLine("PASS actual Conflict Scanner hotspot scan: no savewrite combination in current toolbox");
}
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
Check(capabilities.Length == 0 && !manifest.Element("Capabilities").Elements().Any(), "Toolbox must not request or use file permissions");
foreach (string field in new[] { "Pending", "HardFlags" })
    Check(!((System.Collections.IEnumerable)scan.GetType().GetField(field).GetValue(scan)).Cast<object>().Any(), "Unexpected scanner " + field);
Console.WriteLine("PASS native manifest parser and zero-capability loader scan");

var config = mod.GetType("ShiftToolbox.ModConfig", true);
const string settingsFile = "ShiftToolbox.settings.xml";
var files = new Dictionary<string, string> { [settingsFile] = "<ShiftToolbox><Entry key=\"Chemistry.AutoBlend\" value=\"True\"/></ShiftToolbox>" };
Func<string, string> read = name => files.GetValueOrDefault(name);
Action<string, string> write = (name, text) => files[name] = text;
object Open() => config.GetConstructor(All, null, new[] { typeof(Func<string, string>), typeof(Action<string, string>) }, null)
    .Invoke(new object[] { read, write });
var legacy = new Dictionary<string, string> { ["Chemistry.AutoBlend"] = "False", ["Inspection.KeyItemDetails"] = "Mouse3",
    ["Snapshot.MaxObjects"] = "900000", ["Rewind.KeyTogglePanel"] = "F8", ["Panel.X"] = "123" };
var instance = Open();
void Import() => config.GetMethod("ImportLegacy", All).Invoke(instance, new object[] { legacy });
void Save() => config.GetMethod("Save", All).Invoke(instance, null);
Dictionary<string, string> Values() => XDocument.Parse(files[settingsFile]).Root.Elements("Entry")
    .ToDictionary(e => (string)e.Attribute("key"), e => (string)e.Attribute("value"));
Import(); Save();
var values = Values();
Check(values["Chemistry.AutoBlend"] == "True" && values["Inspection.KeyItemDetails"] == "Mouse3" && values["Migration.QuickSL099"] == "true", "Migration overwrote settings or missed key");
Check(!values.ContainsKey("Snapshot.MaxObjects") && !values.ContainsKey("Rewind.KeyTogglePanel") && !values.ContainsKey("Panel.X"), "Migration imported rewind/window state");
legacy["Wine.Enabled"] = "False";
instance = Open(); Import(); Save();
Check(!Values().ContainsKey("Wine.Enabled"), "Migration ran twice");
Check(files.ContainsKey(settingsFile + ".bak"), "Settings backup missing");
foreach (string key in new[] { "None", "F10" })
{
    files[settingsFile] = "<ShiftToolbox><Entry key=\"Panel.KeyTogglePanel\" value=\"" + key + "\"/></ShiftToolbox>";
    instance = Open(); config.GetMethod("MigratePanelHotkey", All).Invoke(instance, null); Save();
    Check(Values()["Panel.KeyTogglePanel"] == (key == "None" ? "F8" : key), "F8 migration did not preserve custom binding");
    config.GetMethod("Set", All).Invoke(instance, new[] { "Panel.KeyTogglePanel", "None" }); Save();
    instance = Open(); config.GetMethod("MigratePanelHotkey", All).Invoke(instance, null); Save();
    Check(Values()["Panel.KeyTogglePanel"] == "None", "F8 migration overrode subsequent explicit disabling");
}
Console.WriteLine("PASS scoped settings, whitelist migration, preference priority, backup and one-time F8 migration");

files.Clear();
instance = Open();
var blend = config.GetMethod("Bind", All).MakeGenericMethod(typeof(bool))
    .Invoke(instance, new object[] { "Chemistry", "AutoBlend", true, "test" });
legacy["Chemistry.AutoBlend"] = "False";
Import();
Check(!(bool)blend.GetType().GetProperty("Value", All).GetValue(blend), "Delayed migration did not update an existing binding");
Check(!(bool)config.GetProperty("NeedsLegacyImport", All).GetValue(instance), "Completed migration must stop requesting peer settings");
files.Clear();
instance = Open();
blend = config.GetMethod("Bind", All).MakeGenericMethod(typeof(bool))
    .Invoke(instance, new object[] { "Chemistry", "AutoBlend", true, "test" });
blend.GetType().GetProperty("Value", All).SetValue(blend, false);
legacy["Chemistry.AutoBlend"] = "True"; Import();
Check(!(bool)blend.GetType().GetProperty("Value", All).GetValue(blend), "Delayed migration overwrote a player change");
var validBackup = "<ShiftToolbox><Entry key=\"Wine.Enabled\" value=\"False\"/></ShiftToolbox>";
var recoveryConstructor = config.GetConstructor(All, null,
    new[] { typeof(Func<string, string>), typeof(Action<string, string>), typeof(Action<string>) }, null);
foreach (string primary in new string[] { null, "<broken>" })
{
    files.Clear();
    if (primary != null) files[settingsFile] = primary;
    files[settingsFile + ".bak"] = validBackup;
    instance = recoveryConstructor.Invoke(new object[] { read, write, (Action<string>)(_ => { }) }); Save();
    Check(Values()["Wine.Enabled"] == "False" && files[settingsFile + ".bak"] == validBackup, "Missing/corrupt primary lost the good backup");
    if (primary != null) Check(files.Any(p => p.Key.Contains(".unreadable-") && p.Value == primary), "Corrupt original not preserved");
}
files[settingsFile] = "<broken>"; files[settingsFile + ".bak"] = "<broken-backup>";
instance = recoveryConstructor.Invoke(new object[] { read, write, (Action<string>)(_ => { }) }); Save();
Check(Values().Count == 0, "Two corrupt copies must fall back without aborting startup");
Console.WriteLine("PASS delayed migration, explicit preference priority and missing/corrupt primary recovery");

// Inject an in-memory native registry; never call the game's filesystem-backed For/Save path.
files.Clear(); instance = Open();
var water = config.GetMethod("Bind", All).MakeGenericMethod(typeof(bool))
    .Invoke(instance, new object[] { "WaterQuality", "Enabled", true, "test" });
var chemistry = config.GetMethod("Bind", All).MakeGenericMethod(typeof(bool))
    .Invoke(instance, new object[] { "Chemistry", "Enabled", true, "test" });
plugin.GetField("CfgWaterQuality", All).SetValue(null, water);
plugin.GetField("CfgChemistry", All).SetValue(null, chemistry);
var nativeConfigType = game.GetType("ModConfig", true);
var nativeRegistry = (System.Collections.IDictionary)nativeConfigType.GetField("configs", All).GetValue(null);
var nativeConfig = nativeConfigType.GetConstructor(All, null, new[] { typeof(string) }, null).Invoke(new object[] { "shift.toolbox" });
nativeRegistry["shift.toolbox"] = nativeConfig;
var nativeSettings = mod.GetType("ShiftToolbox.NativeToolboxSettings", true);
nativeSettings.GetMethod("Register", All).Invoke(null, null);
Check((bool)nativeConfigType.GetMethod("HasSettings").Invoke(null, new object[] { "shift.toolbox" }), "Native mod-settings gear remains disabled");
var nativeWater = nativeConfigType.GetMethod("Get").Invoke(nativeConfig, new object[] { "WaterQuality.Enabled" });
nativeWater.GetType().GetProperty("Config", All).SetValue(nativeWater, null);
nativeWater.GetType().GetMethod("Set").Invoke(nativeWater, new object[] { false });
Check(!(bool)water.GetType().GetProperty("Value", All).GetValue(water), "Native setting did not reach toolbox settings");
water.GetType().GetProperty("Value", All).SetValue(water, true);
Check((bool)nativeWater.GetType().GetProperty("Value").GetValue(nativeWater), "Toolbox setting did not mirror native settings");
nativeSettings.GetMethod("Disable", All).Invoke(null, null);
nativeWater.GetType().GetMethod("Set").Invoke(nativeWater, new object[] { false });
Check((bool)water.GetType().GetProperty("Value", All).GetValue(water), "Disable left native subscriptions active");
nativeRegistry.Remove("shift.toolbox");
Console.WriteLine("PASS native settings availability, two-way mirror and unsubscribe without player file access");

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
files.Clear();
var keyConfig = Open();
var leftShift = Enum.Parse(keyType, "LeftShift");
var entry = configType.GetMethod("Bind", All).MakeGenericMethod(keyType).Invoke(keyConfig, new[] { "Inspection", "KeyItemDetails", leftShift, "test" });
hotkeys.Add(bindingType.GetConstructors(All).Single().Invoke(new[] { "details", "test", entry, leftShift }));
var exportedKeys = (Array)((Delegate)dictionary["keys"]).DynamicInvoke();
Check(exportedKeys.Length == 1 && Equals(exportedKeys.GetValue(0), leftShift), "Exported hotkeys do not reflect current settings");
var bridge = mod.GetType("ShiftToolbox.ToolboxIntegration", true);
var peer = bridge.GetField("_peer", All);
peer.SetValue(null, new Dictionary<string, object> { ["keys"] = dictionary["keys"] });
var used = bridge.GetMethod("PeerKeyUsed", All);
Check((bool)used.Invoke(null, new[] { Enum.Parse(keyType, "RightShift"), (object)false })
    && !(bool)used.Invoke(null, new[] { Enum.Parse(keyType, "None"), (object)false })
    && !(bool)used.Invoke(null, new[] { Enum.Parse(keyType, "F8"), (object)false }), "Cross-mod key matching must unify Shift and ignore None");
peer.SetValue(null, new Dictionary<string, object> { ["busy"] = (Func<bool>)(() => true), ["capturing"] = (Func<bool>)(() => true) });
Check((bool)bridge.GetProperty("Busy", All).GetValue(null) && (bool)bridge.GetProperty("PeerCapturing", All).GetValue(null), "Restore/key-capture gates did not cross bridge");
peer.SetValue(null, null);
Check(!(bool)bridge.GetProperty("Busy", All).GetValue(null), "Standalone toolbox incorrectly blocked");
bridge.GetField("_legacy", All).SetValue(null, true);
Check((bool)bridge.GetProperty("Busy", All).GetValue(null), "Legacy bundled QuickSL must suspend toolbox");
bridge.GetField("_legacy", All).SetValue(null, false);
var panelEntry = configType.GetMethod("Bind", All).MakeGenericMethod(keyType).Invoke(keyConfig,
    new[] { "Panel", "KeyTogglePanel", Enum.Parse(keyType, "F8"), "test" });
plugin.GetField("CfgKeyPanel", All).SetValue(null, panelEntry);
hotkeys.Add(bindingType.GetConstructors(All).Single().Invoke(new[] { "panel", "test", panelEntry, Enum.Parse(keyType, "F8") }));
peer.SetValue(null, new Dictionary<string, object> { ["keys"] = dictionary["keys"], ["panelKey"] = dictionary["panelKey"], ["actionKeys"] = dictionary["actionKeys"] });
Check((bool)bridge.GetProperty("SharedPanelKey", All).GetValue(null), "Same F8 must have a single host consumer");
Check(!(bool)used.Invoke(null, new[] { Enum.Parse(keyType, "F8"), (object)true })
    && (bool)used.Invoke(null, new[] { Enum.Parse(keyType, "F8"), (object)false })
    && (bool)used.Invoke(null, new[] { Enum.Parse(keyType, "RightShift"), (object)true }), "Shared panel key exception leaked to action bindings");
peer.SetValue(null, null);
Console.WriteLine("PASS shared F8 ownership and cross-mod action conflict detection");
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
    Check((bool)quickBridge.GetMethod("PeerKeyUsed", All).Invoke(null, new[] { Enum.Parse(keyType, "RightShift"), (object)false }), "QuickSL did not honor toolbox key ownership");
    quickBridge.GetField("_peer", All).SetValue(null, null);
    Console.WriteLine("PASS dual-assembly BCL/game delegate identity without a common DLL");
}
hotkeys.Clear();
Console.WriteLine("PASS protocol-v1 standalone, busy, input suppression, key ownership and legacy-bundle protection");
