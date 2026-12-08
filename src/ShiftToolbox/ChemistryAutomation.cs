#if MONO
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using HarmonyLib;

namespace ShiftToolbox
{
    internal static class ChemistryAutomation
    {
        private static readonly HashSet<GameItem> Pending = new();
        private static readonly HashSet<GameItem> GroupTails = new();
        private static readonly BlendBatchPlan<GameItem> GroupPlan = new();
        private static int _placements, _groups;
        private static bool _running, _extracting;
        private static bool? _fastBlendHooks;
        private static bool _reviewedLabelHook, _reviewedPenLabelHook;
        [Flags]
        private enum BlendReads { None = 0, Tag = 1, Volume = 2, TotalCapacity = 4, CurrentVolume = 8, Purity = 16 }
        private static BlendReads _blendReads;
        private static string _fastBlendBlocker;
        private static long _groupStarted, _groupDirectTicks, _groupNativeTicks;
        private static int _groupBlended, _groupDirect, _groupDirectCommits, _groupFirstCommit, _groupLargestCommit;
        private static int _groupNative, _groupNativeTails;
        // Reviewed Workshop build: these three patches do nothing to ordinary
        // ingredients/bottles. A changed assembly or any other hook falls back.
        private static readonly Guid ReviewedChemistryExtension = new("5c2d9948-15f2-4470-b46c-532bf7c00c2c");
        private static readonly Guid ReviewedTankVisualizer = new("a6376a9f-1c83-4a0c-be66-b47fc1622730");
        private static readonly Guid ReviewedPen = new("a0bc24a9-aff0-4950-8a19-a4f74c98fade");
        private static readonly Guid ReviewedMachineBadges = new("8f30a99b-adb7-4942-847a-d64c9db30e47");
        private static readonly HashSet<Guid> ReviewedBillboards = new()
        {
            new("28cc8158-ece9-42e5-bbcb-29a4eb8fa7d2"), // 1.0.54
            new("99c3eb10-19f6-463f-b234-f599ad02ac20"), // 1.0.63
        };
        private const string PenLabelPatch = "PenLabelerAssist.PatchWaterLabelSync";
        private const string BadgeReadPrefix = "MachineStatusBadges.ReadGuard.Prefix";
        private const string BillboardSnapshotPrefix = "PawnshopBillboards.HangingItemSnapshotHook.Prefix";
        private static readonly Dictionary<string, int> GroupFallbacks = new(), GroupCommitEndReasons = new();

        private static void Count(Dictionary<string, int> counts, string reason)
        {
            if (_groups == 0) return;
            counts.TryGetValue(reason, out int count);
            counts[reason] = count + 1;
        }
        private static double Milliseconds(long ticks) => ticks * 1000d / Stopwatch.Frequency;
        private static readonly HashSet<string> Reported = new();
        internal static bool ExtractionEnabled => Plugin.CfgChemistry?.Value == true && Plugin.CfgAutoExtraction?.Value == true;
        internal static bool ReactionsEnabled => Plugin.CfgChemistry?.Value == true && Plugin.CfgRapidReactions?.Value == true;
        private static bool Available => Plugin.Enabled && Plugin.CfgChemistry?.Value == true
            && !ToolboxIntegration.Busy
            && !ToolboxIntegration.Loading && !SaveManager.IsDecoding
            && !CurrentConverterHelper.isNightCycle && Plugin.Store() != null;
        private static bool AutoBlend => Plugin.AutoBlendSupported && Available && Plugin.CfgAutoBlend?.Value == true;
        private static bool PlayerMoving => _placements > 0
            || ItemMouseDragHandler.current?.IsDraggingItem == true
            || ItemMultiSelectHandler.current?.IsGroupDragging == true;

        internal static void BeginPlacement(bool group)
        {
            if (!Plugin.AutoBlendSupported) return;
            if (_placements == 0) { _fastBlendHooks = null; _fastBlendBlocker = null; }
            _placements++;
            if (!group) return;
            if (_groups++ == 0)
            {
                GroupPlan.Clear();
                GroupTails.Clear();
                _groupStarted = Stopwatch.GetTimestamp();
                _groupBlended = _groupDirect = _groupDirectCommits = _groupFirstCommit = _groupLargestCommit = 0;
                _groupDirectTicks = _groupNativeTicks = 0;
                _groupNative = _groupNativeTails = 0;
                GroupFallbacks.Clear();
                GroupCommitEndReasons.Clear();
            }
        }
        internal static void EndPlacement(bool group, bool success)
        {
            if (!Plugin.AutoBlendSupported) return;
            _placements = Math.Max(0, _placements - 1);
            if (!success) { Pending.Clear(); GroupTails.Clear(); }
            else if (_placements == 0)
            {
                Pending.UnionWith(GroupTails);
                GroupTails.Clear();
                Drain("placement-end");
            }
            if (group) _groups = Math.Max(0, _groups - 1);
            if (_groups != 0) return;
            GroupPlan.Clear();
            if (group && (_groupBlended > 0 || _groupNative > 0))
            {
                long groupTicks = Stopwatch.GetTimestamp() - _groupStarted;
                double elapsed = Milliseconds(groupTicks);
                if (EventLog.Verbose || elapsed >= 100 || _groupBlended >= 8)
                    EventLog.Write($"[Chemistry] AUTO BLEND group items={_groupBlended} direct={_groupDirect}"
                        + $" native={_groupNative} nativeTails={_groupNativeTails} directCommits={_groupDirectCommits}"
                        + $" firstCommit={_groupFirstCommit} largestCommit={_groupLargestCommit}"
                        + $" elapsedMs={elapsed:F1} directMs={Milliseconds(_groupDirectTicks):F1}"
                        + $" nativeMs={Milliseconds(_groupNativeTicks):F1}"
                        + $" otherMs={Milliseconds(Math.Max(0, groupTicks - _groupDirectTicks - _groupNativeTicks)):F1} fallback="
                        + string.Join(", ", GroupFallbacks.Select(pair => pair.Key + ":" + pair.Value))
                        + " commitEndReasons=" + string.Join(", ", GroupCommitEndReasons.Select(pair => pair.Key + ":" + pair.Value)));
            }
        }
        internal static void Reset() { Pending.Clear(); GroupTails.Clear(); GroupPlan.Clear(); _fastBlendHooks = null; HydroponicWorkWatch.Reset(); }

        private static GameItem Blender(GameGridInventory grid)
        {
            var machine = grid?.GetParentItem();
            return machine?.identifier == "blender" && ReferenceEquals(MachineHelper.GetBodyStorage(machine, 1), grid)
                ? machine : null;
        }
        private static GameItem Bottle(GameItem machine) =>
            (MachineHelper.GetBodyStorage(machine, 2) as GameSlotInventory)?.childItem;
        internal static bool BlendBottleAvailable(GameItem bottle) => bottle != null && !OptionalModCompatibility.BrewingOwns(bottle);

        internal static bool IsExtrusionSlot(GameItem machine, GameSlotInventory slot)
            // Unlike the blender, the manual finisher has no battery panel: module=0, container=1, output=2.
            => machine?.identifier == "chem_finisher" && slot != null
                && ReferenceEquals(MachineHelper.GetBodyStorage(machine, 1), slot);

        // This recipe check was added in 1.0.1; older game builds keep the toolbox's own threshold.
        private static readonly Lazy<Func<ChemFinisherRecipe, GameItem, bool>> NativeExtrusionPurity =
            new(() =>
            {
                var method = AccessTools.DeclaredMethod(typeof(ChemFinisherRecipe), "IsMixPureEnough", new[] { typeof(GameItem) });
                return method == null ? null : (Func<ChemFinisherRecipe, GameItem, bool>)
                    Delegate.CreateDelegate(typeof(Func<ChemFinisherRecipe, GameItem, bool>), method);
            });

        internal static bool MeetsExtrusionPurity(ChemFinisherRecipe recipe, GameItem item)
            => NativeExtrusionPurity.Value?.Invoke(recipe, item) ?? true;

        internal static void ExtrusionAdded(GameSlotInventory slot, GameItem item, bool accepted)
        {
            if (!accepted || !Available || Plugin.CfgSmartExtrusion?.Value != true || item == null) return;
            try
            {
                var machine = slot?.GetParentItem();
                if (!IsExtrusionSlot(machine, slot)
                    || !ReferenceEquals(slot.childItem, item) || !ReferenceEquals(item.parentInventory, slot)
                    || !item.IsTag("LIQUID_CONTAINER_TAG") || !GeneralHelper.IsItemOwned(machine)
                    || !GeneralHelper.IsItemOwned(item) || OptionalModCompatibility.BrewingOwns(item)) return;
                string ingredient = ChemistryRules.ExtrusionIngredient(ChemistryData.Ids(), ChemistryData.Parts(item));
                if (ingredient == null) return;
                string product = null;
                foreach (var recipe in ChemFinisherRecipe.chemFinisherRecipes)
                {
                    if (recipe == null || recipe.activeIngredientId != ingredient || string.IsNullOrEmpty(recipe.identifier)
                        || !MeetsExtrusionPurity(recipe, item)) continue;
                    if (product != null) return; // Ambiguous extension recipes remain a manual choice.
                    product = recipe.identifier;
                }
                if (product == null || ChemistryData.Tag(machine, "SELECTED_CHEM_ID_TAG")?.GetString() == product) return;
                machine.ModifyTag("SELECTED_CHEM_ID_TAG", state => state.Enable().SetString(product));
                EventLog.Debug("[Chemistry] SMART EXTRUSION machine=" + machine.uniqueId + " product=" + product);
            }
            catch (Exception e) { Warn("extrusion", e); }
        }

        internal static bool SequentialGroup(GameGridInventory grid)
        {
            if (!AutoBlend || _running || (_groups == 0 && ItemMultiSelectHandler.current?.IsGroupDragging != true)) return false;
            try
            {
                var machine = Blender(grid);
                var bottle = machine == null ? null : Bottle(machine);
                return bottle != null && !OptionalModCompatibility.BrewingOwns(bottle);
            }
            catch (Exception e) { Warn("blend-group", e); return false; }
        }

        internal static bool Allow(GameGridInventory grid, GameItem ingredient)
        {
            if (ingredient == null || !AutoBlend || !PlayerMoving || _running) return true;
            try
            {
                var machine = Blender(grid);
                if (machine == null) return true;
                var bottle = Bottle(machine);
                if (bottle == null) return true;
                if (!BlendBottleAvailable(bottle)) return true;
                var ids = ChemistryData.Ids();
                var contents = ChemistryData.Parts(bottle);
                var input = ChemistryData.Parts(ingredient);
                long total = ChemistryData.Total(contents);
                string signature = ChemistryRules.Signature(ids, input);
                bool compatible = ingredient != null && ingredient.IsTag("BLENDABLE_TAG")
                    && (total == 0 || signature.Length > 0 && signature == ChemistryRules.Signature(ids, contents));
                // A single incompatible placement remains available for manual recipes.
                if (!compatible) return _groups == 0 && ItemMultiSelectHandler.current?.IsGroupDragging != true;
                int loss = MachineBlender.GetLoss(machine);
                long reserved = 0;
                var residents = grid.childItems;
                foreach (var item in residents)
                {
                    if (ReferenceEquals(item, ingredient) || !item.IsTag("BLENDABLE_TAG")) continue;
                    var parts = ChemistryData.Parts(item);
                    if (ChemistryRules.Signature(ids, parts) != signature)
                    {
                        if (total == 0) return false;
                        continue;
                    }
                    reserved += ChemistryRules.BlendVolume(parts, loss);
                }
                long output = ChemistryRules.BlendVolume(input, loss);
                if (_groups > 0)
                    return GroupPlan.Reserve(machine, ingredient, signature, output, ChemistryData.Capacity(bottle),
                        total, reserved, item => residents.Contains(item));
                return output > 0 && output + reserved + total
                    <= ChemistryData.Capacity(bottle);
            }
            catch (Exception e) { Warn("blend-plan", e); return false; }
        }

        internal static void Added(GameGridInventory grid, bool accepted)
        {
            if (!accepted || !AutoBlend || _placements == 0 || _running) return;
            try
            {
                var machine = Blender(grid);
                if (machine != null) Pending.Add(machine);
            }
            catch (Exception e) { Warn("blend-queue", e); }
        }
        internal static void BatchBoundary()
        {
            if (_groups > 0 && !_running) { Drain("accept-boundary"); GroupPlan.BatchBoundary(); }
        }
        private static void Drain(string cause)
        {
            if (_running || Pending.Count == 0) return;
            var machines = new List<GameItem>(Pending);
            Pending.Clear();
            if (!AutoBlend) return;
            _running = true;
            try
            {
                var ids = ChemistryData.Ids();
                var partTags = Liquid.Liquids.Select(liquid => liquid.currentPart).ToArray();
                foreach (var machine in machines)
                {
                    try
                    {
                        if (_groups > 0) BlendGroupMachine(machine, ids, partTags, cause == "accept-boundary");
                        else BlendMachine(machine, ids, partTags);
                    }
                    catch (Exception e) { Warn("blend-machine", e); }
                }
            }
            catch (Exception e) { Warn("blend", e); }
            finally { _running = false; }
        }

        // Admission between native transfers sees the published contents plus one
        // real resident. Keep that resident in the grid until the group finishes.
        private static void BlendGroupMachine(GameItem machine, string[] ids, string[] partTags, bool holdTail)
        {
            GroupTails.Remove(machine);
            var grid = MachineHelper.GetBodyStorage(machine, 1) as GameGridInventory;
            var bottle = Bottle(machine);
            if (grid == null || !BlendBottleAvailable(bottle) || !GeneralHelper.IsItemOwned(machine)
                || !GeneralHelper.IsItemOwned(bottle)) return;

            var items = grid.childItems;
            int loss = MachineBlender.GetLoss(machine), water = Array.IndexOf(ids, "water");
            bool played = false;
            int index = 0;
            while (index < items.Count)
            {
                long started = Stopwatch.GetTimestamp();
                var original = ChemistryData.Parts(bottle);
                int capacity = ChemistryData.Capacity(bottle);
                string signature = ChemistryRules.Signature(ids, original);
                double temperature = ChemistryData.Tag(bottle, BlendTemperatureTag)?.GetDouble() ?? 0;
                bool directBottle = CanWriteGroupBlend(bottle, original, partTags, capacity, temperature);
                var state = new ChemistryRules.BlendFrame(original, temperature);
                var staged = GroupBlendPrefix.Plan(items, ref index, ref state, ref signature,
                    (item, current, productLock) => CanAutoBlend(item, grid, ids, current.Parts, productLock,
                        loss, capacity, out var input, out string product, out _) ? (input, product) : (null, null),
                    (item, current, input) =>
                    {
                        var frames = directBottle && OrdinaryBlendInput(item)
                            ? ChemistryRules.BlendFrames(current.Parts, input, loss, capacity, water,
                                0, current.Temperature, syncPen: false, finalOnly: true) : null;
                        return frames == null ? (ChemistryRules.BlendFrame?)null : frames[0];
                    });
                if (staged.Count > 0)
                {
                    if (!played) { AudioManager.Instance?.Play2("blender"); played = true; }
                    bool written = WriteGroupBlend(bottle, original, state, partTags, bottle.SyncModifiedState);
                    if (written)
                    {
                        foreach (var item in staged) item.Destroy();
                        _groupBlended += staged.Count;
                        _groupDirect += staged.Count;
                        if (_groupDirectCommits++ == 0) _groupFirstCommit = staged.Count;
                        _groupLargestCommit = Math.Max(_groupLargestCommit, staged.Count);
                        Count(GroupCommitEndReasons, holdTail ? "accept-boundary" : "placement-end");
                    }
                    _groupDirectTicks += Stopwatch.GetTimestamp() - started;
                    if (!written)
                    {
                        // Nothing was consumed. Re-read live state before each native
                        // fallback; keep the same reserved tail.
                        foreach (var item in staged)
                        {
                            var contents = ChemistryData.Parts(bottle);
                            if (CanAutoBlend(item, grid, ids, contents, ChemistryRules.Signature(ids, contents),
                                loss, ChemistryData.Capacity(bottle), out _, out _, out _))
                                NativeGroupBlend(item, bottle, loss, false, "direct write rejected");
                        }
                    }
                    continue; // Recheck the next candidate against the committed bottle.
                }
                _groupDirectTicks += Stopwatch.GetTimestamp() - started;
                if (index >= items.Count) break;

                var candidate = items[index++];
                bool last = true;
                for (int i = index; i < items.Count && last; i++)
                    last = !CanAutoBlend(items[i], grid, ids, original, signature, loss, capacity, out _, out _, out _);
                if (last && holdTail) { GroupTails.Add(machine); break; }
                if (!played) { AudioManager.Instance?.Play2("blender"); played = true; }
                NativeGroupBlend(candidate, bottle, loss, last, last ? null : "direct plan stopped before native input");
            }
        }

        private static void NativeGroupBlend(GameItem item, GameItem bottle, int loss, bool tail, string fallback)
        {
            long started = Stopwatch.GetTimestamp();
            ChemicalHelper.BlendInto(item, bottle, loss);
            _groupNativeTicks += Stopwatch.GetTimestamp() - started;
            _groupNative++;
            if (tail) _groupNativeTails++;
            else Count(GroupFallbacks, fallback);
            if (item.parentInventory == null) _groupBlended++;
        }

        private static bool CanWriteGroupBlend(GameItem bottle, int[] contents, string[] partTags, int capacity, double temperature)
        {
            if (bottle.identifier == "vce_meat_cells" || !bottle.IsTag("LIQUID_CONTAINER_TAG")
                || bottle.IsTag("WINE_CONTAINER_TAG") || bottle.IsTag("HEATING_TAG")
                || GraphUtils.FindChildrenType<GameItem>(bottle).Count != 0
                || (Raw(bottle, BlendTemperatureTag)?.GetDouble() ?? 0) != temperature
                || Raw(bottle, BlendCapacityTag)?.GetInt() != capacity) return false;
            for (int i = 0; i < contents.Length; i++)
                if ((Raw(bottle, partTags[i])?.GetInt() ?? 0) != contents[i]) return false;
            return true;
        }

        private static bool WriteGroupBlend(GameItem bottle, int[] before, ChemistryRules.BlendFrame after, string[] partTags,
            Action sync)
        {
            var originals = new Dictionary<string, TagState>(StringComparer.Ordinal);
            void Write(string key, Action<TagState> assign)
            {
                originals.Add(key, Raw(bottle, key)?.Clone());
                bottle.ModifyTag(key, assign, skipValidate: true);
            }
            try
            {
                Write(BlendTemperatureTag, tag => tag.Enable().SetDouble(after.Temperature));
                for (int i = 0; i < before.Length; i++)
                {
                    int amount = after.Parts[i];
                    if (amount != before[i]) Write(partTags[i], tag => tag.Enable().SetInt(amount));
                }
                // Publish liquid tags for admission on the next native transfer.
                // The native tail must survive to refresh shape, water features and sprite.
                // If placement aborts or removes it, the next native update refreshes the view.
                sync();
                if (ChemistryData.Tag(bottle, BlendTemperatureTag)?.GetDouble() == after.Temperature)
                {
                    bool matches = true;
                    for (int i = 0; i < partTags.Length && matches; i++)
                        matches = ChemistryData.Int(bottle, partTags[i]) == after.Parts[i];
                    if (matches) return true;
                }
            }
            catch (Exception e) { Warn("group-blend-write", e); }
            foreach (var entry in originals)
                if (entry.Value == null) bottle.state.dict.Remove(entry.Key);
                else bottle.state.GetTag(entry.Key).Set(entry.Value).SetEnabled(entry.Value.valueEnabled);
            if (originals.Count > 0) sync();
            return false;
        }

        private static void BlendMachine(GameItem machine, string[] ids, string[] partTags)
        {
            var grid = MachineHelper.GetBodyStorage(machine, 1) as GameGridInventory;
            var bottle = Bottle(machine);
            if (grid == null || bottle == null || !GeneralHelper.IsItemOwned(machine)
                || !GeneralHelper.IsItemOwned(bottle) || !BlendBottleAvailable(bottle)) return;
            string signature = ChemistryRules.Signature(ids, ChemistryData.Parts(bottle));
            bool played = false;
            int loss = MachineBlender.GetLoss(machine);
            var items = grid.childItems;
            for (int index = 0; index < items.Count; index++)
            {
                var item = items[index];
                var contents = ChemistryData.Parts(bottle);
                int capacity = ChemistryData.Capacity(bottle);
                if (!CanAutoBlend(item, grid, ids, contents, signature, loss, capacity,
                        out var input, out string product, out long output)) continue;
                signature = product;
                if (!played) { AudioManager.Instance?.Play2("blender"); played = true; }
                var frames = PlanDirectBlend(item, bottle, ids, partTags, input, contents, capacity, loss, out string fallback);
                int end = index + 1;
                if (frames != null)
                {
                    int water = Array.IndexOf(ids, "water");
                    int presumed = bottle.FindItemFeatureByCategory("CATEGORY_WATER_PURITY")?.customIntValue1 ?? 0;
                    var batch = _reviewedPenLabelHook ? new ChemistryRules.PenBlendBatch(water) : null;
                    batch?.Add(frames);
                    while (end < items.Count)
                    {
                        var next = items[end];
                        var current = frames[frames.Count - 1];
                        if (!CanAutoBlend(next, grid, ids, current.Parts, signature, loss, capacity,
                                out var nextInput, out _, out _)) break;
                        if (!OrdinaryBlendInput(next)) break;
                        if (!BlendInputReadsAgree(next, nextInput, partTags)) break;
                        var nextFrames = ChemistryRules.BlendFrames(current.Parts, nextInput, loss, capacity,
                            water, presumed, current.Temperature, _reviewedPenLabelHook);
                        if (nextFrames == null) break;
                        // Vanilla can leave a mismatch's real condition in place even
                        // after purity returns to the printed value. Keep that boundary.
                        if (batch == null && BlendPurity(current.Parts, water) != presumed
                            && BlendPurity(nextFrames[0].Parts, water) == presumed) break;
                        frames = nextFrames;
                        batch?.Add(frames);
                        end++;
                    }
                    if (batch != null) frames = batch.Finish();
                }
                bool direct = frames != null && CommitDirectBlend(bottle, contents, frames, items, index, end,
                    capacity, Array.IndexOf(ids, "water"), partTags, out fallback);
                if (direct) index = end - 1;
                if (!direct) ChemicalHelper.BlendInto(item, bottle, loss);
                EventLog.Debug("[Chemistry] AUTO BLEND machine=" + machine.uniqueId + " product=" + product
                    + " ul=" + output + " direct=" + direct + " fallback=" + fallback);
            }
        }

        private static bool CanAutoBlend(GameItem item, GameGridInventory grid, string[] ids, int[] contents,
            string signature, int loss, int capacity, out int[] input, out string product, out long output)
        {
            input = null;
            product = null;
            output = 0;
            if (!ReferenceEquals(item.parentInventory, grid) || !GeneralHelper.IsItemOwned(item)
                || !item.IsTag("BLENDABLE_TAG")) return false;
            input = ChemistryData.Parts(item);
            product = ChemistryRules.Signature(ids, input);
            long total = ChemistryData.Total(contents);
            if (total > 0 && (product.Length == 0 || product != ChemistryRules.Signature(ids, contents))) return false;
            if (signature.Length > 0 && signature != product) return false;
            output = ChemistryRules.BlendVolume(input, loss);
            return output > 0 && output + total <= capacity;
        }

        private static bool OrdinaryBlendInput(GameItem item) => item.identifier != "common_ore" && item.identifier != "vce_strain";
        private const string BlendTemperatureTag = "CONTAINER_TEMP_TAG";
        private const string BlendCapacityTag = "LIQUID_CONTAINER_CAPACITY";

        private static int BlendPurity(int[] parts, int water)
        {
            long total = ChemistryData.Total(parts);
            return total == 0 ? 0 : (int)(parts[water] * 10000L / total);
        }

        private static bool BlendInputReadsAgree(GameItem item, int[] parts, string[] partTags)
        {
            if ((_blendReads & BlendReads.Tag) == 0) return true;
            for (int i = 0; i < parts.Length; i++)
                if (Math.Max(0, item.GetTagReadonly(partTags[i]).GetInt()) != parts[i]) return false;
            return true;
        }

        private static bool BlendBottleReadsAgree(GameItem bottle, int[] parts, int capacity, double temperature, int water,
            string[] partTags)
        {
            if (_blendReads == BlendReads.None) return true;
            long total = ChemistryData.Total(parts);
            if ((_blendReads & BlendReads.Tag) != 0)
            {
                if (bottle.GetTagReadonly(BlendCapacityTag).GetInt() != capacity
                    || bottle.GetTagReadonly(BlendTemperatureTag).GetDouble() != temperature) return false;
                for (int i = 0; i < parts.Length; i++)
                    if (bottle.GetTagReadonly(partTags[i]).GetInt() != parts[i]) return false;
            }
            return ((_blendReads & BlendReads.Volume) == 0 || WaterHelper.GetTotalVolume(bottle) == total)
                && ((_blendReads & BlendReads.TotalCapacity) == 0 || WaterHelper.GetTotalCapacity(bottle) == capacity)
                && ((_blendReads & BlendReads.CurrentVolume) == 0 || WaterHelper.GetCurrentCapacityUL(bottle) == total)
                && ((_blendReads & BlendReads.Purity) == 0 || WaterHelper.GetWaterPurity(bottle) == BlendPurity(parts, water));
        }

        private static List<ChemistryRules.BlendFrame> PlanDirectBlend(GameItem item, GameItem bottle, string[] ids, string[] partTags,
            int[] input, int[] contents, int capacity, int loss, out string fallback)
        {
            fallback = "special recipe or container";
            if (!OrdinaryBlendInput(item) || bottle.identifier == "vce_meat_cells"
                || !bottle.IsTag("LIQUID_CONTAINER_TAG") || bottle.IsTag("WINE_CONTAINER_TAG")
                || bottle.IsTag("HEATING_TAG") || GraphUtils.FindChildrenType<GameItem>(bottle).Count != 0) return null;
            if (!(_fastBlendHooks ??= CheckDirectBlendHooks()))
            {
                fallback = _fastBlendBlocker ?? "hook inspection failed";
                return null;
            }
            if (_reviewedLabelHook && (bottle.identifier is "water_tank" or "water_pitcher" or "water_jug")
                && !bottle.IsTag("CHEMICAL_PRODUCT_TAG") && VisualizerMaySyncLabels())
            {
                fallback = "WaterTankVisualizer label sync";
                return null;
            }
            fallback = "modified liquid state";
            double temperature = ChemistryData.Tag(bottle, BlendTemperatureTag)?.GetDouble() ?? 0;
            if (Raw(bottle, BlendTemperatureTag)?.GetDouble() != ChemistryData.Tag(bottle, BlendTemperatureTag)?.GetDouble()
                || Raw(bottle, BlendCapacityTag)?.GetInt() != capacity) return null;
            for (int i = 0; i < ids.Length; i++)
            {
                if ((Raw(bottle, partTags[i])?.GetInt() ?? 0) != contents[i]) return null;
            }
            int water = Array.IndexOf(ids, "water");
            if (water < 0) return null;
            fallback = "hooked reads differ before blend";
            if (_blendReads != BlendReads.None
                && (!BlendInputReadsAgree(item, input, partTags)
                    || !BlendBottleReadsAgree(bottle, contents, capacity, temperature, water, partTags)))
                return null;
            var feature = bottle.FindItemFeatureByCategory("CATEGORY_WATER_PURITY");
            if (_reviewedPenLabelHook && (feature?.fakeCondition?.HasOnActivateAction() == true
                || feature?.realCondition?.HasOnActivateAction() == true))
            {
                fallback = "water label activation action";
                return null;
            }
            fallback = "intermediate purity or invalid composition";
            return ChemistryRules.BlendFrames(contents, input, loss, capacity, water,
                feature?.customIntValue1 ?? 0, temperature, _reviewedPenLabelHook);
        }

        private static bool CommitDirectBlend(GameItem bottle, int[] contents, List<ChemistryRules.BlendFrame> frames,
            List<GameItem> items, int start, int end, int capacity, int water, string[] partTags, out string fallback)
        {
            fallback = "rollback";
            const string tempKey = BlendTemperatureTag;
            var originals = new Dictionary<string, TagState>();
            var final = frames[frames.Count - 1];
            int[] applied = contents;
            void Apply(ChemistryRules.BlendFrame frame, bool force = false)
            {
                bottle.ModifyTag(tempKey, tag => tag.Enable().SetDouble(frame.Temperature), skipValidate: true);
                for (int i = 0; i < frame.Parts.Length; i++)
                {
                    int amount = frame.Parts[i];
                    if (force ? amount == contents[i] : amount == applied[i]) continue;
                    bottle.ModifyTag(partTags[i], tag => tag.Enable().SetInt(amount), skipValidate: true);
                }
                applied = frame.Parts;
            }
            void RestoreOriginals()
            {
                foreach (var entry in originals)
                    if (entry.Value == null) bottle.state.dict.Remove(entry.Key);
                    else bottle.state.dict[entry.Key].Set(entry.Value).SetEnabled(entry.Value.valueEnabled);
                bottle.ValidateShapeState();
            }
            try
            {
                originals.Add(tempKey, Raw(bottle, tempKey)?.Clone());
                for (int i = 0; i < final.Parts.Length; i++)
                    if (final.Parts[i] != contents[i])
                    {
                        string key = partTags[i];
                        originals.Add(key, Raw(bottle, key)?.Clone());
                    }
                Apply(final);
                bottle.ValidateShapeState();
                if (!BlendBottleReadsAgree(bottle, final.Parts, capacity, final.Temperature, water, partTags))
                {
                    RestoreOriginals();
                    fallback = "hooked reads differ after batch write";
                    return false;
                }
            }
            catch (Exception e)
            {
                RestoreOriginals();
                Warn("blend-direct-rollback", e);
                return false;
            }
            // Prove that the final amounts can be installed before running callbacks.
            // Replay only the purity milestones through the real Pen prefix/postfix;
            // leave its cache alone and update the actual container sprite at the end.
            bool committed = true;
            try
            {
                if (frames.Count > 1)
                {
                    bool presented = false;
                    try
                    {
                        for (int i = 0; i < frames.Count - 1; i++)
                        {
                            Apply(frames[i]);
                            bottle.SyncModifiedState();
                            WaterFeatureHelper.UpdateWaterFeature(bottle, isExpose: false);
                        }
                        presented = true;
                    }
                    finally
                    {
                        // Restore the already validated composition even if a label callback fails.
                        try
                        {
                            Apply(final, force: !presented);
                            bottle.SyncModifiedState();
                        }
                        catch
                        {
                            committed = false;
                            RestoreOriginals();
                            throw;
                        }
                    }
                }
                WaterFeatureHelper.UpdateWaterFeature(bottle, isExpose: false);
                SpriteHelper.UpdateWaterContainerSprite(bottle);
            }
            finally
            {
                if (committed)
                    for (int i = start; i < end; i++) items[i].Destroy();
            }
            fallback = null;
            return true;
        }

        // Find only reads already loaded settings. If the reviewed hook is present
        // but its setting cannot be read, preserve native label transitions.
        private static bool VisualizerMaySyncLabels()
        {
            var config = global::ModConfig.Find("water_tank_visualizer");
            return (config?.Entries.FirstOrDefault(e => e.Key == "sync_water_labels")
                as global::ConfigEntry<bool>)?.Value != false;
        }

        private static TagState Raw(GameItem item, string key)
            => item.state.dict.TryGetValue(key, out var tag) ? tag : null;

        private static bool CheckDirectBlendHooks()
        {
            try { return DirectBlendHooks(); }
            catch (Exception e) { Warn("blend-hooks", e); return false; }
        }

        private static bool DirectBlendHooks()
        {
            _reviewedLabelHook = _reviewedPenLabelHook = false;
            var liquidIds = new HashSet<string>(StringComparer.Ordinal);
            var liquidTags = new HashSet<string>(StringComparer.Ordinal);
            foreach (var liquid in Liquid.Liquids)
                if (liquid == null || !liquidIds.Add(liquid.identifier) || !liquidTags.Add(liquid.currentPart)
                    || !ReferenceEquals(Liquid.GetLiquidFromId(liquid.identifier), liquid)
                    || Liquid.GetCurrentPartFromId(liquid.identifier) != liquid.currentPart)
                { _fastBlendBlocker = "liquid registry"; return false; }

            return InspectBlendMethods();
        }

        internal static bool InspectBlendMethods() => InspectBlendPatches(Harmony.GetPatchInfo);

        // Check every target, even when one already requires fallback. This reports all
        // blockers for the installed patch set in the same drag instead of one per build.
        internal static bool InspectBlendPatches(Func<MethodBase, Patches> getPatches)
        {
            _fastBlendBlocker = null;
            _reviewedLabelHook = _reviewedPenLabelHook = false;
            _blendReads = BlendReads.None;
            bool Compatible(MethodBase method, params string[] known)
            {
                if (method == null) { AddBlendBlocker("native hook target missing"); return false; }
                return CompatiblePatches(method, getPatches(method), known, BlendReads.None);
            }
            bool CompatibleRead(MethodBase method, BlendReads read, params string[] known)
            {
                if (method == null) { AddBlendBlocker("native read target missing"); return false; }
                return CompatiblePatches(method, getPatches(method), known, read);
            }
            return Compatible(((Action<GameItem, GameItem, int>)ChemicalHelper.BlendInto).Method, "BlendOrePatch", "StrainBlendPatch")
                & Compatible(((Action<GameItem, string, int>)WaterHelper.AddLiquid).Method, nameof(ChemistryAddExtractionPatch))
                & Compatible(((Action<GameItem, int, double>)ChemicalHelper.HandleReceiveLiquidTemp).Method)
                & Compatible(((Action<GameItem>)WaterHelper.RemoveExcessLiquid).Method)
                & CompatibleRead(((Func<GameItem, int>)WaterHelper.GetTotalVolume).Method, BlendReads.Volume)
                & CompatibleRead(((Func<GameItem, int>)WaterHelper.GetTotalCapacity).Method, BlendReads.TotalCapacity)
                & CompatibleRead(((Func<GameItem, int>)WaterHelper.GetCurrentCapacityUL).Method, BlendReads.CurrentVolume)
                & CompatibleRead(((Func<GameItem, int>)WaterHelper.GetWaterPurity).Method, BlendReads.Purity)
                & Compatible(((Action<GameItem, bool>)WaterFeatureHelper.UpdateWaterFeature).Method,
                    "WaterTankVisualizer.WaterLabelSync.WaterFeatureUpdated", PenLabelPatch)
                & Compatible(((Action<GameItem>)SpriteHelper.UpdateWaterContainerSprite).Method,
                    "MeatVialSpritePatch", "WaterTankVisualizer.ModEntry+LiquidChanged.Postfix")
                & CompatibleRead(AccessTools.DeclaredMethod(typeof(GameItem), nameof(GameItem.GetTagReadonly), new[] { typeof(string) }),
                    BlendReads.Tag, BadgeReadPrefix)
                & Compatible(AccessTools.DeclaredMethod(typeof(GameItem), nameof(GameItem.ModifyTag),
                    new[] { typeof(string), typeof(Action<TagState>), typeof(bool) }))
                & Compatible(AccessTools.DeclaredMethod(typeof(GameItem), nameof(GameItem.SyncModifiedState), Type.EmptyTypes),
                    BillboardSnapshotPrefix)
                & Compatible(AccessTools.DeclaredMethod(typeof(GameItem), nameof(GameItem.ValidateShapeState), Type.EmptyTypes),
                    BillboardSnapshotPrefix);
        }

        private static void AddBlendBlocker(string reason)
        {
            _fastBlendBlocker = _fastBlendBlocker == null ? reason : _fastBlendBlocker + " + " + reason;
        }

        private static bool CompatiblePatches(MethodBase method, Patches info, string[] known, BlendReads checkedRead)
        {
            if (info == null) return true;
            bool allowed = true;
            Patch penPrefix = null, penPostfix = null;
            foreach (var patch in info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers).Concat(info.Finalizers)
                .Concat(info.InnerPrefixes).Concat(info.InnerPostfixes))
            {
                var callback = patch.PatchMethod;
                if (callback.DeclaringType == typeof(ChemistryAddExtractionPatch) && known.Contains(nameof(ChemistryAddExtractionPatch)))
                    continue; // Extraction already ignores additions made inside Drain.
                if (callback.DeclaringType != null && known.Contains(callback.DeclaringType.FullName)
                    && callback.Module.ModuleVersionId == ReviewedChemistryExtension) continue;
                string callbackName = callback.DeclaringType?.FullName + "." + callback.Name;
                // Inactive outside badge reads; while active it returns a clone of the
                // same modified-state value/default, omitting only the missing-tag insertion.
                if (callbackName == BadgeReadPrefix && callback.Module.ModuleVersionId == ReviewedMachineBadges
                    && known.Contains(BadgeReadPrefix) && info.Prefixes.Contains(patch)) continue;
                // This observer only marks display snapshots stale. Keep calling the
                // patched sync/validation on the committed bottle and any Pen milestones.
                if (callbackName == BillboardSnapshotPrefix && ReviewedBillboards.Contains(callback.Module.ModuleVersionId)
                    && known.Contains(BillboardSnapshotPrefix) && info.Prefixes.Contains(patch)) continue;
                if (callback.Module.ModuleVersionId == ReviewedPen && callback.DeclaringType?.FullName == PenLabelPatch
                    && known.Contains(PenLabelPatch))
                {
                    if (callback.Name == "Prefix" && penPrefix == null && info.Prefixes.Contains(patch))
                    { penPrefix = patch; continue; }
                    if (callback.Name == "Postfix" && penPostfix == null && info.Postfixes.Contains(patch))
                    { penPostfix = patch; continue; }
                }
                if (callback.Module.ModuleVersionId == ReviewedTankVisualizer && known.Contains(callbackName)
                    && info.Postfixes.Contains(patch))
                {
                    if (callbackName == "WaterTankVisualizer.WaterLabelSync.WaterFeatureUpdated")
                        _reviewedLabelHook = true;
                    continue;
                }
                if (checkedRead != BlendReads.None && (info.Prefixes.Contains(patch) || info.Postfixes.Contains(patch)))
                {
                    _blendReads |= checkedRead;
                    continue;
                }
                AddBlendBlocker(method.DeclaringType?.Name + "." + method.Name + "/" + callbackName);
                allowed = false;
            }
            if (penPrefix != null || penPostfix != null)
            {
                if (penPrefix == null || penPostfix == null || penPrefix.owner != penPostfix.owner)
                { AddBlendBlocker("incomplete Pen water-label hooks"); allowed = false; }
                else _reviewedPenLabelHook = true;
            }
            return allowed;
        }

        internal static void AlcoholAdded(GameItem container, int before)
        {
            if (!Available || !ExtractionEnabled || _running || _extracting
                || container?.parentInventory == null || !container.IsTag("LIQUID_CONTAINER_TAG")
                || container.IsTag("WINE_CONTAINER_TAG") || OptionalModCompatibility.BrewingOwns(container)
                || !GeneralHelper.IsItemOwned(container)) return;
            try
            {
                var ids = ChemistryData.Ids();
                int alcohol = Array.IndexOf(ids, "alcohol");
                var parts = ChemistryData.Parts(container);
                if (alcohol < 0 || parts[alcohol] <= before) return;
                var result = ChemistryRules.Extract(ids, parts);
                if (result == null) return;
                _extracting = true;
                var originals = new Dictionary<string, TagState>();
                try
                {
                    for (int i = 0; i < result.Length; i++)
                    {
                        if (result[i] == parts[i]) continue;
                        string key = Liquid.Liquids[i].currentPart;
                        originals[key] = container.state.dict.TryGetValue(key, out var old) ? old.Clone() : null;
                        int value = result[i];
                        container.ModifyTag(key, state => state.Enable().SetInt(value), skipValidate: true);
                    }
                    container.ValidateShapeState();
                }
                catch
                {
                    foreach (var pair in originals)
                        if (pair.Value == null) container.state.dict.Remove(pair.Key);
                        else container.state.dict[pair.Key].Set(pair.Value).SetEnabled(pair.Value.valueEnabled);
                    container.ValidateShapeState();
                    throw;
                }
                WaterFeatureHelper.UpdateWaterFeature(container, isExpose: false);
                SpriteHelper.UpdateWaterContainerSprite(container);
                EventLog.Debug("[Chemistry] AUTO EXTRACT item=" + container.uniqueId + " ul="
                    + ChemistryData.Total(parts) + "->" + ChemistryData.Total(result) + " overflowAllowed=true");
            }
            catch (Exception e) { Warn("extract", e); }
            finally { _extracting = false; }
        }
        internal static bool CanReact(GameItem container)
            => Available && ReactionsEnabled && !_extracting
                && container?.parentInventory != null && container.IsTag("LIQUID_CONTAINER_TAG")
                && !container.IsTag("WINE_CONTAINER_TAG") && !OptionalModCompatibility.BrewingOwns(container)
                && GeneralHelper.IsItemOwned(container);
        internal static int Alcohol(GameItem container)
        {
            if (!Available || !ExtractionEnabled) return 0;
            var liquid = Liquid.GetLiquidFromId("alcohol");
            return liquid == null ? 0 : ChemistryData.Int(container, liquid.currentPart);
        }
        private static void Warn(string phase, Exception e)
        {
            if (Reported.Add(phase + ":" + e.GetType().Name + ":" + e.Message))
                EventLog.Write("[Chemistry] " + phase + " failed: " + e);
        }
    }

    // Native EndDrag tries Target after inserting into a container. VBE recipe
    // ingredients must remain solid instead of immediately dissolving in that vessel.
    [HarmonyPatch(typeof(GameItem), nameof(GameItem.CanTarget))]
    internal static class BrewingIngredientTargetPatch
    {
        [HarmonyPostfix] private static void Postfix(GameItem __instance, GameItem targetItem, ref bool __result)
        { if (__result && OptionalModCompatibility.BrewingRecipeTarget(__instance, targetItem)) __result = false; }
    }

    [HarmonyPatch(typeof(ChemicalHelper), nameof(ChemicalHelper.DissolveInto))]
    internal static class BrewingIngredientDissolvePatch
    {
        [HarmonyPrefix] private static bool Prefix(GameItem chemicalItem, GameItem liquidContainer)
            => !OptionalModCompatibility.BrewingRecipeTarget(chemicalItem, liquidContainer);
    }

    [HarmonyPatch(typeof(GameGridInventory), nameof(GameGridInventory.MayHaveValidInventorySlot))]
    internal static class ChemistryBlendAdmissionPatch
    {
        [HarmonyPostfix] private static void Postfix(GameGridInventory __instance, GameItem item, ref bool __result)
        { if (__result) __result = ChemistryAutomation.Allow(__instance, item); }
    }
    [HarmonyPatch(typeof(GameSlotInventory), nameof(GameSlotInventory.UncheckedAccept))]
    internal static class ChemistryExtrusionAddedPatch
    {
        [HarmonyPostfix] private static void Postfix(GameSlotInventory __instance, GameItem item, bool __result)
            => ChemistryAutomation.ExtrusionAdded(__instance, item, __result);
    }
    [HarmonyPatch(typeof(GameGridInventory), nameof(GameGridInventory.UncheckedAccept))]
    internal static class ChemistryBlendAddedPatch
    {
        [HarmonyPostfix] private static void Postfix(GameGridInventory __instance, bool __result)
            => ChemistryAutomation.Added(__instance, __result);
    }
    [HarmonyPatch(typeof(GameGridInventory), "get_SupportsGroupPlacement")]
    internal static class ChemistryBlendGroupModePatch
    {
        // Native sequential placement can leave rejected members at home and free the
        // blender between items; precise formation placement is all-or-nothing.
        [HarmonyPostfix] private static void Postfix(GameGridInventory __instance, ref bool __result)
        { if (__result && ChemistryAutomation.SequentialGroup(__instance)) __result = false; }
    }
    [HarmonyPatch(typeof(GraphUtils), nameof(GraphUtils.TryAcceptAll))]
    internal static class ChemistryBlendBatchPatch
    {
        [HarmonyPostfix] private static void Postfix() => ChemistryAutomation.BatchBoundary();
    }
    [HarmonyPatch(typeof(ItemMouseDragHandler), "EndDrag")]
    internal static class ChemistrySinglePlacementPatch
    {
        [HarmonyPrefix] private static void Prefix() => ChemistryAutomation.BeginPlacement(false);
        [HarmonyFinalizer] private static void Finalizer(Exception __exception)
            => ChemistryAutomation.EndPlacement(false, __exception == null);
    }
    [HarmonyPatch(typeof(ItemMultiSelectHandler), "EndGroupDrag")]
    internal static class ChemistryGroupPlacementPatch
    {
        [HarmonyPrefix] private static void Prefix() => ChemistryAutomation.BeginPlacement(true);
        [HarmonyFinalizer] private static void Finalizer(Exception __exception)
            => ChemistryAutomation.EndPlacement(true, __exception == null);
    }
    [HarmonyPatch(typeof(WaterHelper), nameof(WaterHelper.TransferLiquid))]
    internal static class ChemistryPourExtractionPatch
    {
        [HarmonyPrefix] private static void Prefix(GameItem targetContainer, out int __state)
            => __state = ChemistryAutomation.Alcohol(targetContainer);
        [HarmonyPostfix] private static void Postfix(GameItem targetContainer, int __state)
            => ChemistryAutomation.AlcoholAdded(targetContainer, __state);
    }
    [HarmonyPatch(typeof(WaterHelper), nameof(WaterHelper.AddLiquid))]
    internal static class ChemistryAddExtractionPatch
    {
        [HarmonyPrefix] private static void Prefix(GameItem waterContainer, string liquidId, out int __state)
            => __state = liquidId == "alcohol" ? ChemistryAutomation.Alcohol(waterContainer) : -1;
        [HarmonyPostfix] private static void Postfix(GameItem waterContainer, int __state)
        { if (__state >= 0) ChemistryAutomation.AlcoholAdded(waterContainer, __state); }
    }
}
#endif
