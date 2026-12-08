using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

public static partial class OfflineMonoFixture
{
    private static void CheckWorkshopBlendPatches(Type blend)
    {
        CheckCoffeeBlendAdmission(blend);
        string root = Environment.GetEnvironmentVariable("SHIFT_BLEND_WORKSHOP");
        if (string.IsNullOrWhiteSpace(root))
        {
            Console.WriteLine("SKIP Workshop patch metadata (no complete SHIFT_BLEND_WORKSHOP fixture)");
            return;
        }
        Console.WriteLine("Workshop patch metadata: " + root);
        MethodInfo Callback(string id, string dll, string type, string name) =>
            Assembly.LoadFrom(Path.Combine(root, id, dll + ".dll")).GetType(type, true).GetMethod(name, All)
            ?? throw new Exception("Missing reviewed blend callback " + type + "." + name);
        var badge = Callback("3830844233", "MachineStatusBadges", "MachineStatusBadges.ReadGuard", "Prefix");
        var billboard = Callback("3830874694", "PawnshopBillboards.Mod", "PawnshopBillboards.HangingItemSnapshotHook", "Prefix");
        var penPrefix = Callback("3829957165", "Pen_mod_QoL_Tweaks", "PenLabelerAssist.PatchWaterLabelSync", "Prefix");
        var penPostfix = Callback("3829957165", "Pen_mod_QoL_Tweaks", "PenLabelerAssist.PatchWaterLabelSync", "Postfix");
        var tankLabel = Callback("3834350667", "WaterTankVisualizer", "WaterTankVisualizer.WaterLabelSync", "WaterFeatureUpdated");
        var tankSprite = Callback("3834350667", "WaterTankVisualizer", "WaterTankVisualizer.ModEntry+LiquidChanged", "Postfix");
        var ore = Callback("3832077837", "VanillaChemExt", "BlendOrePatch", "Prefix");
        var strainPrefix = Callback("3832077837", "VanillaChemExt", "StrainBlendPatch", "Prefix");
        var strainPostfix = Callback("3832077837", "VanillaChemExt", "StrainBlendPatch", "Postfix");
        var vial = Callback("3832077837", "VanillaChemExt", "MeatVialSpritePatch", "Postfix");
        var harmony = Assembly.Load("0Harmony");
        var patchType = harmony.GetType("HarmonyLib.Patch", true);
        var patchesType = harmony.GetType("HarmonyLib.Patches", true);
        int index = 0;
        Array List(params MethodInfo[] callbacks)
        {
            var list = Array.CreateInstance(patchType, callbacks.Length);
            for (int i = 0; i < callbacks.Length; i++)
            {
                var callback = callbacks[i];
                list.SetValue(Activator.CreateInstance(patchType, new object[] {
                    callback, index++, callback.DeclaringType.Assembly.GetName().Name,
                    400, Array.Empty<string>(), Array.Empty<string>(), false
                }), i);
            }
            return list;
        }
        object Info(Array prefixes = null, Array postfixes = null, Array innerPrefixes = null) =>
            Activator.CreateInstance(patchesType, new object[] {
                prefixes ?? List(), postfixes ?? List(), List(), List(), innerPrefixes ?? List(), List()
            });
        var installed = new Dictionary<string, object>
        {
            ["GameItem.GetTagReadonly"] = Info(List(badge)),
            ["WaterFeatureHelper.UpdateWaterFeature"] = Info(List(penPrefix), List(penPostfix, tankLabel)),
            ["ChemicalHelper.BlendInto"] = Info(List(ore, strainPrefix), List(strainPostfix)),
            ["SpriteHelper.UpdateWaterContainerSprite"] = Info(postfixes: List(tankSprite, vial)),
            ["GameItem.SyncModifiedState"] = Info(List(billboard)),
            ["GameItem.ValidateShapeState"] = Info(List(billboard)),
        };
        var adapter = typeof(OfflineMonoFixture).GetMethod(nameof(InspectWithWorkshopMetadata), All)
            .MakeGenericMethod(patchesType);
        Func<MethodBase, object> patches = method => installed.TryGetValue(method.DeclaringType.Name + "." + method.Name, out var info) ? info : null;
        bool Inspect() => (bool)adapter.Invoke(null, new object[] { blend, patches });
        string Blockers() => (string)blend.GetField("_fastBlendBlocker", All).GetValue(null);
        bool Reviewed(MethodInfo method, string field)
            => method.Module.ModuleVersionId == (Guid)blend.GetField(field, All).GetValue(null);
        bool reviewedPen = Reviewed(penPrefix, "ReviewedPen");
        bool reviewedTank = Reviewed(tankLabel, "ReviewedTankVisualizer");
        bool reviewedBillboard = billboard.Module.ModuleVersionId == new Guid("28cc8158-ece9-42e5-bbcb-29a4eb8fa7d2")
            || billboard.Module.ModuleVersionId == new Guid("99c3eb10-19f6-463f-b234-f599ad02ac20");
        bool allReviewed = reviewedPen && reviewedTank && Reviewed(ore, "ReviewedChemistryExtension")
            && reviewedBillboard;
        if (Inspect() != allReviewed
            || (bool)blend.GetField("_reviewedPenLabelHook", All).GetValue(null) != reviewedPen
            || (bool)blend.GetField("_reviewedLabelHook", All).GetValue(null) != reviewedTank)
            throw new Exception("Single-drop audit did not match the installed callback identities: " + Blockers());
        if (!allReviewed)
            Console.WriteLine("PASS updated Workshop builds remain native for single-drop blending: " + Blockers());
        var reader = typeof(OfflineMonoFixture).GetMethod(nameof(ObserveBlendRead), All);
        installed.Clear();
        installed["GameItem.SyncModifiedState"] = Info(List(billboard));
        installed["GameItem.ValidateShapeState"] = Info(List(billboard));
        if (Inspect() != reviewedBillboard)
            throw new Exception("Billboard snapshot prefixes on sync and validation must match the reviewed builds: " + Blockers());
        if (reviewedBillboard) Console.WriteLine("PASS installed reviewed Billboard snapshot prefixes on both targets");
        installed.Clear();
        installed["GameItem.GetTagReadonly"] = Info(List(reader));
        installed["WaterHelper.GetWaterPurity"] = Info(postfixes: List(reader));
        if (!Inspect() || Convert.ToInt32(blend.GetField("_blendReads", All).GetValue(null)) != 17)
            throw new Exception("Unknown tag/purity readers should enable value checks instead of blocking: " + Blockers());
        installed["GameItem.GetTagReadonly"] = Info(innerPrefixes: List(badge));
        installed["GameItem.ModifyTag"] = Info(List(billboard));
        if (Inspect() || !Blockers().Contains("GameItem.GetTagReadonly/") || !Blockers().Contains("GameItem.ModifyTag/"))
            throw new Exception("Blend must reject unreviewed hook kinds and targets in one pass: " + Blockers());
        Console.WriteLine("PASS installed Workshop patch metadata; wrong targets and kinds rejected together by the single-drop audit");
        Console.WriteLine("PASS generic tag and purity readers enable consistency checks without blocking direct blending");
    }

    private static void ObserveBlendRead() { }

    private static void CheckCoffeeBlendAdmission(Type blend)
    {
        var game = Assembly.Load("Assembly-CSharp");
        var itemType = game.GetType("GameItem", true);
        var tagType = game.GetType("TagState", true);
        var tagSystemType = game.GetType("TagSystem", true);
        var getTag = tagSystemType.GetMethod("GetTag", All, null, new[] { typeof(string) }, null);
        var itemFeatures = itemType.GetField("itemFeatures", All);
        object Item(string id)
        {
            var item = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(game.GetType("GameItemElement", true));
            itemType.GetProperty("identifier", All).SetValue(item, id);
            var tags = Activator.CreateInstance(tagSystemType);
            itemType.GetProperty("state", All).SetValue(item, tags);
            itemType.GetProperty("modifiedState", All).SetValue(item, tags);
            itemFeatures.SetValue(item, Activator.CreateInstance(itemFeatures.FieldType));
            return item;
        }
        void Tag(object item, string key, object value)
        {
            var tag = getTag.Invoke(itemType.GetProperty("state", All).GetValue(item), new object[] { key });
            tagType.GetMethod("Enable", All).Invoke(tag, null);
            tagType.GetMethod(value is int ? "SetInt" : "SetDouble", All).Invoke(tag, new[] { value });
        }
        var bottle = Item("fixture_chemical_container");
        var bean = Item("coffee_bean");
        const int capacity = 1000000;
        Tag(bottle, "LIQUID_CONTAINER_TAG", 1);
        Tag(bottle, "CHEMICAL_PRODUCT_TAG", 1);
        Tag(bottle, "LIQUID_CONTAINER_CAPACITY", capacity);
        Tag(bottle, "CONTAINER_TEMP_TAG", 24d);

        // The registry initializer needs Unity localization. Use the game's
        // liquid IDs/tag schema, and the actual game GameItem and TagSystem classes.
        var ids = new[] { "water", "physical_contaminant", "caffeine", "protein", "fat", "coffee_mush" };
        var partTags = ids.Select(id => "CURRENT_PART_" + id.ToUpperInvariant()).ToArray();
        var input = new[] { 2000, 5000, 2750, 5000, 5000, 16150 };
        for (int i = 0; i < ids.Length; i++) Tag(bean, partTags[i], input[i]);
        var contents = new int[ids.Length];
        blend.GetField("_fastBlendHooks", All).SetValue(null, (bool?)true);
        try
        {
            var plan = blend.GetMethod("PlanDirectBlend", All);
            var args = new object[] { bean, bottle, ids, partTags, input, contents, capacity, 0, null };
            var frames = (System.Collections.IList)plan.Invoke(null, args);
            if (frames == null || frames.Count < 1 || frames.Count > 4)
                throw new Exception("Ordinary coffee and an empty native-layout vessel must enter the reviewed Pen fast path: " + args[8]);
            var final = frames[frames.Count - 1];
            var result = (int[])final.GetType().GetProperty("Parts", All).GetValue(final);
            if (!result.SequenceEqual(input) || contents.Any(amount => amount != 0))
                throw new Exception("Planning coffee must produce the expected amount without changing the vessel.");
            var write = blend.GetMethod("WriteGroupBlend", All);
            // Simulate a sync that changes a published amount, then allow the
            // rollback sync. The real game's tag methods perform both writes.
            int syncs = 0;
            Action mismatch = () => { if (++syncs == 1) Tag(bottle, partTags[0], 1); };
            if ((bool)write.Invoke(null, new object[] { bottle, contents, final, partTags, mismatch }) || syncs != 2)
                throw new Exception("Rejected group write should roll back and synchronize.");
            var data = blend.Assembly.GetType("ShiftToolbox.ChemistryData", true);
            var read = data.GetMethod("Int", All);
            if (partTags.Any(key => (int)read.Invoke(null, new object[] { bottle, key }) != 0))
                throw new Exception("Rejected group write left liquid in the vessel.");
            Action sync = () => { };
            if (!(bool)write.Invoke(null, new object[] { bottle, contents, final, partTags, sync })
                || !partTags.Select(key => (int)read.Invoke(null, new object[] { bottle, key })).SequenceEqual(input))
                throw new Exception("Group write must commit the final native tags.");
            itemType.GetProperty("identifier", All).SetValue(bean, "common_ore");
            if (plan.Invoke(null, args) != null) throw new Exception("Native ore recipe must stay out of direct blend.");
            Console.WriteLine("PASS coffee enters the direct planner with game items and liquid tags; special ore stays native");
            Console.WriteLine("PASS group blend publishes final liquid tags and rolls back an inconsistent write");
        }
        finally { blend.GetField("_fastBlendHooks", All).SetValue(null, null); }
    }

    private static bool InspectWithWorkshopMetadata<T>(Type blend, Func<MethodBase, object> patches)
    {
        Func<MethodBase, T> typed = method => (T)patches(method);
        return (bool)blend.GetMethod("InspectBlendPatches", All).Invoke(null, new object[] { typed });
    }
}
