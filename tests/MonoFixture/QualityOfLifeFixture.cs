using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

public static partial class OfflineMonoFixture
{
    private static void CheckQualityOfLife(Assembly mod, Assembly game)
    {
        object Data(string name) => System.Runtime.Serialization.FormatterServices.GetUninitializedObject(game.GetType(name, true));
        var plugin = mod.GetType("ShiftToolbox.Plugin", true);
        var boolType = mod.GetType("ShiftToolbox.ConfigEntry`1", true).MakeGenericType(typeof(bool));
        object Setting(bool value) => boolType.GetConstructors(All)[0].Invoke(new object[] { value, null, "qol-fixture" });
        string[] fields = { "CfgUnlockMachineModules", "CfgCompositionCurrent", "CfgCompositionExpected", "CfgCompositionGrade", "CfgTooltipChanges", "CfgItemDetails", "CfgPipeComposition" };
        var old = new object[fields.Length];
        for (int i = 0; i < fields.Length; i++) old[i] = plugin.GetField(fields[i], All).GetValue(null);
        void Set(string field, bool value) => plugin.GetField(field, All).SetValue(null, Setting(value));
        try
        {
            var scope = mod.GetType("ShiftToolbox.TooltipNameScope", true);
            var compatibility = mod.GetType("ShiftToolbox.TooltipCompatibility", true);
            var renderer = mod.GetType("ShiftToolbox.TooltipHooks", true).GetMethod("AddTooltipLines", All);
            var tooltipBuilder = Data("RichTextBuilder");
            var tooltipItem = Data("GameItemElement");
            var layer = typeof(OfflineMonoFixture).GetMethod(nameof(ProbeTooltipLayer), All)
                .MakeGenericMethod(tooltipBuilder.GetType(), game.GetType("GameItem", true));
            scope.GetMethod("Push", All).Invoke(null, null);
            try
            {
                for (int mask = 0; mask < 16; mask++)
                {
                    bool regular = (mask & 1) != 0, details = (mask & 2) != 0;
                    bool itemDetailsMod = (mask & 4) != 0, advancedUi = (mask & 8) != 0;
                    compatibility.GetProperty("ItemDetails", All).SetValue(null, itemDetailsMod);
                    compatibility.GetProperty("AdvancedUi", All).SetValue(null, advancedUi);
                    Set("CfgTooltipChanges", regular);
                    Set("CfgItemDetails", details);
                    Set("CfgPipeComposition", true);
                    int annotations = 0, warnings = 0, hints = 0;
                    renderer.Invoke(null, new[] { tooltipBuilder, tooltipItem,
                        layer.Invoke(null, new object[] { (Action)(() => annotations++) }),
                        layer.Invoke(null, new object[] { (Action)(() => warnings++) }),
                        layer.Invoke(null, new object[] { (Action)(() => hints++) }) });
                    if ((bool)plugin.GetProperty("TooltipChangesEnabled", All).GetValue(null) != (regular && !advancedUi)
                        || annotations != (regular && !advancedUi && !itemDetailsMod ? 1 : 0)
                        || warnings != (regular && !advancedUi ? 1 : 0)
                        || hints != (regular && !advancedUi ? 1 : 0)
                        || (bool)plugin.GetProperty("ItemDetailsEnabled", All).GetValue(null) != (details && !advancedUi)
                        || (bool)scope.GetProperty("Active", All).GetValue(null) != (regular && !advancedUi)
                        || (bool)mod.GetType("ShiftToolbox.DetailedCompositionTooltip", true)
                            .GetMethod("PipeDetailsEnabled", All).Invoke(null, new object[] { true }) != (details && !advancedUi))
                        throw new Exception("Independent tooltip master switches failed: " + mask);
                }
            }
            finally
            {
                compatibility.GetMethod("Reset", All).Invoke(null, null);
                scope.GetMethod("Pop", All).Invoke(null, null);
            }
            Set("CfgTooltipChanges", true);
            Set("CfgItemDetails", true);
            Console.WriteLine("PASS regular/Shift tooltip masters and Item Details/AdvancedUI combinations");
            var component = mod.GetType("ShiftToolbox.InspectionText", true).GetMethod("Component", All);
            for (int mask = 0; mask < 8; mask++)
            {
                Set("CfgCompositionCurrent", (mask & 1) != 0);
                Set("CfgCompositionExpected", (mask & 2) != 0);
                Set("CfgCompositionGrade", (mask & 4) != 0);
                string text = (string)component.Invoke(null, new object[] { "test-component", 12.34, 98.76, "test-grade", "#123456" });
                if (!text.Contains("test-component") || text.Contains("12.34%") != ((mask & 1) != 0)
                    || text.Contains("98.76%") != ((mask & 2) != 0) || text.Contains("test-grade") != ((mask & 4) != 0)
                    || (mask == 0 && text.Contains("("))) throw new Exception("Composition option combination failed: " + mask);
            }
            var machine = Data("GameItemElement");
            var itemType = game.GetType("GameItem", true);
            itemType.GetField("itemTypes", All).SetValue(machine, new List<string> { "MACHINE" });
            var tags = Data("TagSystem");
            var tag = Data("TagState");
            var tagType = game.GetType("TagState", true);
            tagType.GetField("valueEnabled", All).SetValue(tag, true);
            var dict = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), tagType));
            dict["LOCKED_WORKING_TAG"] = tag;
            tags.GetType().GetField("<dict>k__BackingField", All).SetValue(tags, dict);
            itemType.GetProperty("modifiedState", All).SetValue(machine, tags);
            var window = Data("PixelWindow");
            var grid = Data("GridPixelElement");
            var bay = Data("GameGridInventory");
            var battery = Data("GameSlotInventory");
            var inventoryType = game.GetType("GameInventory", true);
            inventoryType.GetProperty("parent", All).SetValue(bay, grid);
            inventoryType.GetProperty("parent", All).SetValue(battery, grid);
            grid.GetType().GetProperty("parent", All).SetValue(grid, window);
            var parents = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(itemType));
            parents.Add(machine);
            window.GetType().GetProperty("parentItems", All).SetValue(window, parents);
            window.GetType().GetProperty("childElement", All).SetValue(window, grid);
            itemType.GetProperty("contentWindow", All).SetValue(machine, window);
            grid.GetType().GetField("gridWidth", All).SetValue(grid, 2);
            var elements = Array.CreateInstance(game.GetType("PixelElement", true), 4);
            elements.SetValue(battery, 2);
            elements.SetValue(bay, 3);
            grid.GetType().GetField("childElements", All).SetValue(grid, elements);
            inventoryType.GetField("overrideLockInsert", All).SetValue(bay, true);
            inventoryType.GetField("overrideLockRemove", All).SetValue(bay, true);
            var allows = mod.GetType("ShiftToolbox.MachineModuleUnlock", true).GetMethod("Allows", All);
            bool Allowed(object inv) => (bool)allows.Invoke(null, new[] { inv });
            Set("CfgUnlockMachineModules", false);
            if (Allowed(bay)) throw new Exception("Module unlock must be opt-in.");
            Set("CfgUnlockMachineModules", true);
            if (!Allowed(bay) || Allowed(battery) || Allowed(null)) throw new Exception("Module unlock escaped bay identity boundary.");
            foreach (string patch in new[] { "MachineModuleInsertUnlockPatch", "MachineModuleRemoveUnlockPatch" })
            {
                var method = mod.GetType("ShiftToolbox." + patch, true).GetMethod("Postfix", All);
                object[] arguments = { bay, true };
                method.Invoke(null, arguments);
                if ((bool)arguments[1]) throw new Exception("Module lock query was not bypassed.");
                arguments = new object[] { battery, true };
                method.Invoke(null, arguments);
                if (!(bool)arguments[1]) throw new Exception("Battery lock was bypassed.");
            }
            object[] result = { machine };
            mod.GetType("ShiftToolbox.MachineModuleDragUnlockPatch", true).GetMethod("Postfix", All).Invoke(null, result);
            if (result[0] != null) throw new Exception("Explicit native module drag blocker was not bypassed.");
            CheckModuleAdmission(mod, game, bay);
            tagType.GetField("valueEnabled", All).SetValue(tag, false);
            if (Allowed(bay)) throw new Exception("Non-working lock was bypassed.");
            tagType.GetField("valueEnabled", All).SetValue(tag, true);
            Set("CfgUnlockMachineModules", false);
            if (Allowed(bay) || !(bool)inventoryType.GetField("overrideLockInsert", All).GetValue(bay)
                || !(bool)inventoryType.GetField("overrideLockRemove", All).GetValue(bay)
                || !(bool)tagType.GetField("valueEnabled", All).GetValue(tag) || dict.Count != 1)
                throw new Exception("Module query override mutated native lock state.");
            Console.WriteLine("PASS actual game Mono QoL: all eight composition display combinations; exact working-module bay identity, insertion/removal/drag bypass, battery and non-working exclusion, immediate disable and unchanged native lock fields/tags.");

            CheckFaucetTooltip(mod, game, Setting);
            CheckRapidBoiling(mod, game);
            CheckSmartExtrusion(mod, game);
            CheckHydroponicForecast(mod, game);
            CheckPhoneGreeting(mod, game, Setting);
            CheckItemDetailsInput(mod, game);
            CheckMagnifierBoundary(mod, game);
            CheckSmallContainerDetails(mod, game);
            CheckMiddlePinRejections(mod);
            CheckPinnedCompositionLifecycle(mod, game);
            CheckNightRunPanelGate(mod, game);
        }
        finally
        {
            for (int i = 0; i < fields.Length; i++) plugin.GetField(fields[i], All).SetValue(null, old[i]);
        }
    }

    private static Action<TBuilder, TItem> ProbeTooltipLayer<TBuilder, TItem>(Action call) => (builder, item) => call();
    private static Func<T> ProbeCurrent<T>(Func<object> current) => () => (T)current();

    private static void CheckNightRunPanelGate(Assembly mod, Assembly game)
    {
        var mapType = game.GetType("MapUIManager", true);
        var instance = mapType.GetProperty("Instance", All);
        var current = mapType.GetProperty("Current", All);
        var locationType = game.GetType("DelegateAfterhourLocation", true);
        var panelType = mod.GetType("ShiftToolbox.ToolboxPanel", true);
        var requested = panelType.GetField("_openRequested", All);
        var gate = panelType.GetMethod("UpdateNightRunVisibility", All);
        var panel = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(panelType);
        var map = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(mapType);
        // Model a live manager for Unity's null comparison. Only managed location data is read.
        var unityObject = mapType.BaseType.Assembly.GetType("UnityEngine.Object", true);
        unityObject.GetField("m_CachedPtr", All).SetValue(map, new IntPtr(1));
        object previousMap = instance.GetValue(null), previousRequest = requested.GetValue(null);
        bool Blocked() => (bool)gate.Invoke(panel, null);
        void At(string id)
        {
            var location = Activator.CreateInstance(locationType);
            locationType.GetField("id", All).SetValue(location, id);
            current.SetValue(map, location);
        }
        try
        {
            instance.SetValue(null, map);
            At("commissary");
            requested.SetValue(null, true);
            if (Blocked() || !(bool)requested.GetValue(null)) throw new Exception("Ordinary outing blocked Toolbox settings.");
            At("nightrun.run");
            if (!Blocked() || (bool)requested.GetValue(null)) throw new Exception("Night Run did not cancel pending Toolbox open.");
            panelType.GetMethod("OpenOptions", All).Invoke(null, null);
            if ((bool)requested.GetValue(null) || !Blocked()) throw new Exception("Night Run accepted a settings open request.");
            current.SetValue(map, null);
            if (Blocked() || (bool)requested.GetValue(null)) throw new Exception("Return blocked settings or reopened a closed panel.");
        }
        finally { instance.SetValue(null, previousMap); requested.SetValue(null, previousRequest); }
        Console.WriteLine("PASS native Night Run location gate: other outings unaffected, panel opens blocked while away, no queued reopen on return; visibility requires Unity.");
    }

    private static void CheckPhoneGreeting(Assembly mod, Assembly game, Func<bool, object> setting)
    {
        var dialogue = game.GetType("Dialogue", true);
        var next = dialogue.GetField("nextDialogue", All);
        var choices = dialogue.GetField("choices", All);
        object Line(object following = null)
        {
            var line = Activator.CreateInstance(dialogue);
            next.SetValue(line, following);
            return line;
        }
        var menu = Line();
        var disabled = Line();
        dialogue.GetField("forceDisabled", All).SetValue(disabled, true);
        var choiceList = (IList)choices.GetValue(menu);
        choiceList.Add(Activator.CreateInstance(choiceList.GetType().GetGenericArguments()[0], null, disabled, null));

        var skip = mod.GetType("ShiftToolbox.PhoneGreetingSkip", true);
        var select = skip.GetMethod("SelectOpening", All);
        var openingLine = skip.GetNestedType("Opening", All).GetField("Line", All);
        object Prepare(object line, object client = null, int slots = 3)
        {
            object[] arguments = { line, client, slots };
            var plan = select.Invoke(null, arguments);
            if (!ReferenceEquals(arguments[0], openingLine.GetValue(plan) ?? line))
                throw new Exception("Phone greeting selection failed to preserve the native argument boundary.");
            return plan;
        }
        object OpeningMenu(object line, int slots = 3) => openingLine.GetValue(Prepare(line, slots: slots));
        var second = Line(menu);
        var first = Line(second);
        var important = Line(menu);
        dialogue.GetField("priority", All).SetValue(important, dialogue.GetField("IMPORTANT_PRIORITY", All).GetRawConstantValue());
        Action script = () => throw new Exception("Unexpected dialogue action");
        var scriptedStart = Line(menu);
        var scriptedEnd = Line(menu);
        dialogue.GetField("startAction", All).SetValue(scriptedStart, script);
        dialogue.GetField("endAction", All).SetValue(scriptedEnd, script);
        var choiceResponse = Line(menu);
        dialogue.GetField("isDummyChoiceDialogue", All).SetValue(choiceResponse, true);
        var cycle = Line();
        next.SetValue(cycle, cycle);
        next.SetValue(menu, scriptedEnd);
        if (!ReferenceEquals(OpeningMenu(first), menu) || !ReferenceEquals(OpeningMenu(menu), menu)
            || !ReferenceEquals(next.GetValue(first), second) || !ReferenceEquals(next.GetValue(menu), scriptedEnd)
            || !ReferenceEquals(choices.GetValue(menu), choiceList) || choiceList.Count != 1
            || OpeningMenu(Line(Line())) != null || OpeningMenu(Line(important)) != null
            || OpeningMenu(Line(scriptedStart)) != null || OpeningMenu(Line(scriptedEnd)) != null
            || OpeningMenu(choiceResponse) != null || OpeningMenu(cycle) != null || OpeningMenu(null) != null
            || OpeningMenu(first, slots: 0) != null)
            throw new Exception("Phone opening must reach the original first choice, including quick dial, without bypassing scripted lines.");

        var prefix = skip.GetMethod("Prefix", All);
        void CheckPrefixUnchanged(string message)
        {
            object[] arguments = { null, first, null };
            prefix.Invoke(null, arguments);
            if (!ReferenceEquals(arguments[1], first) || openingLine.GetValue(arguments[2]) != null)
                throw new Exception(message);
        }
        CheckPrefixUnchanged("Phone-style dialogue outside an outgoing call was modified.");
        var scope = mod.GetType("ShiftToolbox.OutgoingPhoneCallScope", true);
        var enter = scope.GetMethod("Prefix", All);
        var leave = scope.GetMethod("Finalizer", All);
        var active = scope.GetProperty("Active", All);
        var option = mod.GetType("ShiftToolbox.Plugin", true).GetField("CfgSkipCustomerDialogue", All);
        var loadDepth = mod.GetType("ShiftToolbox.ToolboxLoadGuard", true).GetField("_depth", All);
        var savedOption = option.GetValue(null);
        var savedDepth = loadDepth.GetValue(null);
        object[] outer = { null }, inner = { null };
        enter.Invoke(null, outer);
        try
        {
            enter.Invoke(null, inner);
            leave.Invoke(null, inner);
            if (!(bool)active.GetValue(null)) throw new Exception("Nested phone call lost its outer scope.");
            option.SetValue(null, setting(false));
            CheckPrefixUnchanged("Phone greeting was modified with the option off.");
            option.SetValue(null, setting(true));
            loadDepth.SetValue(null, 1);
            CheckPrefixUnchanged("Phone greeting was modified while loading.");
        }
        finally
        {
            option.SetValue(null, savedOption);
            loadDepth.SetValue(null, savedDepth);
            leave.Invoke(null, outer);
        }
        if ((bool)active.GetValue(null)) throw new Exception("Outgoing call scope leaked after completion.");

        var clientType = game.GetType("StorePhoneClient", true);
        var idField = clientType.GetField("dialogFuncId", All);
        var client = Activator.CreateInstance(clientType);
        var orderWindow = skip.GetMethod("OpensOrderWindow", All);
        bool OpensOrderWindow(object line) => (bool)orderWindow.Invoke(null, new[] { client, line });
        var orderGreeting = Line();
        dialogue.GetField("endAction", All).SetValue(orderGreeting, script);
        foreach (var id in new[] { "cp.coffee.order", "Commissary" })
        {
            idField.SetValue(client, id);
            if (!OpensOrderWindow(orderGreeting) || OpensOrderWindow(scriptedEnd) || OpensOrderWindow(menu) || OpensOrderWindow(Line()))
                throw new Exception("Order window fast-forward escaped its supported one-line opening.");
        }
        idField.SetValue(client, "unknown");
        if (OpensOrderWindow(orderGreeting)) throw new Exception("Unrelated one-line scripted call was fast-forwarded.");
        var complete = skip.GetMethod("CompleteOpening", All);
        var capture = typeof(OfflineMonoFixture).GetMethod(nameof(ProbeCurrent), All).MakeGenericMethod(dialogue);
        var trace = new List<string>();
        bool timerQueued = false;
        object current = menu;
        var currentLine = capture.Invoke(null, new object[] { (Func<object>)(() => current) });
        void Complete(object opening, bool replaceWhileTyping = false, int slots = 3)
        {
            complete.Invoke(null, new[] { opening, currentLine, (Action)(() => trace.Add("hint")),
                (Action)(() => { trace.Add("typing"); timerQueued = true; if (replaceWhileTyping) current = disabled; }),
                (Action)(() => { if (!timerQueued) throw new Exception("Canceled the timer before it was queued."); timerQueued = false; trace.Add("cancel"); }),
                (Action)(() => { if (timerQueued) throw new Exception("Opened a menu with a pending timer."); trace.Add("choices"); }),
                (Action)(() => trace.Add("end")), (Func<int>)(() => slots) });
        }
        void CheckTrace(string expected)
        {
            var actual = string.Join(",", trace);
            if (actual != expected) throw new Exception("Unexpected phone opening sequence: " + actual);
            trace.Clear();
            timerQueued = false;
        }
        var menuOpening = Prepare(first);
        Complete(menuOpening);
        CheckTrace("hint,typing,cancel,choices");
        Complete(menuOpening, slots: 0);
        CheckTrace("hint,typing");
        Complete(menuOpening, replaceWhileTyping: true);
        CheckTrace("hint,typing");
        Complete(menuOpening);
        CheckTrace("");
        Complete(Prepare(orderGreeting, client));
        CheckTrace("");

        idField.SetValue(client, "cp.coffee.order");
        current = orderGreeting;
        dialogue.GetField("endAction", All).SetValue(orderGreeting, (Action)(() => trace.Add("order")));
        Complete(Prepare(orderGreeting, client));
        dialogue.GetMethod("ExecuteEndAction", All).Invoke(orderGreeting, null);
        CheckTrace("hint,typing,end,order");
        Console.WriteLine("PASS native phone opening: manual/quick dial choice, scoped Commissary/Coffee order windows, scripted and unrelated calls stay");
        Console.WriteLine("PASS phone hooks gate on setting/load, menu cancels native delay before showing, and order callback executes once");
    }

    private static void CheckHydroponicForecast(Assembly mod, Assembly game)
    {
        var projection = mod.GetType("ShiftToolbox.FacilityProjection", true);
        var split = projection.GetMethod("HarvestSizes", All);
        var native = game.GetType("PlantHarvest", true).GetMethod("SplitByHealth", All);
        foreach (int count in new[] { 0, 1, 6, 17 })
            foreach (int health in new[] { 0, 15, 16, 30, 31, 50, 51, 70, 71, 80, 81, 90, 91, 95, 96, 99, 100 })
                foreach (bool huge in new[] { false, true })
                    foreach (int quality in new[] { 0, 50, 51 })
                    {
                        var expected = native.Invoke(null, new object[] { count, health, false, huge, quality });
                        var actual = (int[])split.Invoke(null, new object[] { count, health, huge, quality });
                        string[] fields = { "small", "normal", "large", "huge" };
                        for (int i = 0; i < fields.Length; i++)
                            if (actual[i] != (int)expected.GetType().GetField(fields[i]).GetValue(expected))
                                throw new Exception("Hydroponic size forecast diverged from native split: " + health + "/" + count);
                    }
        var mineral = projection.GetMethod("MineralPercent", All);
        double percent = (double)mineral.Invoke(null, new object[] { new[] { 9700, 300, 1000 }, 0, 1 });
        if (Math.Abs(percent - 3) > .000001) throw new Exception("Nutrient denominator includes contaminants.");
        if (mod.GetType("ShiftToolbox.ToolboxRuntime", true).GetMethod("LateUpdate", All) == null)
            throw new Exception("Forced tooltips must render after native drag hints, without changing drag callbacks.");
        Console.WriteLine("PASS actual game Mono hydroponic forecast: 408 deterministic size splits match native, mineral denominator excludes contaminants; no RNG or item production invoked. Forced tooltip rendering/input requires Unity.");
        CheckHydroponicTooltip(mod, game);
    }

    private static void CheckHydroponicTooltip(Assembly mod, Assembly game)
    {
        var preview = mod.GetType("ShiftToolbox.FacilityPreview", true);
        var remaining = preview.GetMethod("HydroponicRemaining", All);
        var record = typeof(OfflineMonoFixture).GetMethod(nameof(RecordTooltipRun), All)
            .MakeGenericMethod(remaining.GetParameters()[4].ParameterType.GetGenericArguments()[1]);
        foreach (var (locale, label) in new[] { ("zh-Hans", "剩余水(矿)："), ("en", "Remaining water (minerals): ") })
        {
            var runs = new List<(string Text, string Color)>();
            // 3% of water plus minerals; the contaminant still counts toward volume.
            remaining.Invoke(null, new object[] { locale, new[] { 5820000, 180000, 333333 }, 0, 1, record.Invoke(null, new[] { runs }) });
            if (runs.Count != 2 || runs[0] != (label, "LightBlue") || runs[1] != ("6.33L(3%)", "LightGreen"))
                throw new Exception("Unexpected hydroponic remaining-volume line: " + locale);
        }

        object Data(string name) => System.Runtime.Serialization.FormatterServices.GetUninitializedObject(game.GetType(name, true));
        object TaggedItem(string tagId)
        {
            var item = Data("GameItemElement");
            var tags = Data("TagSystem");
            var tag = Data("TagState");
            tag.GetType().GetField("valueEnabled", All).SetValue(tag, true);
            var dict = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), tag.GetType()));
            dict[tagId] = tag;
            tags.GetType().GetField("<dict>k__BackingField", All).SetValue(tags, dict);
            game.GetType("GameItem", true).GetProperty("modifiedState", All).SetValue(item, tags);
            return item;
        }
        var machine = TaggedItem("HYDROPONIC_MACHINE_TAG");
        var converter = TaggedItem("CURRENT_CONVERTER_TAG");
        var compatibility = mod.GetType("ShiftToolbox.TooltipCompatibility", true).GetProperty("ItemDetails", All);
        var yieldWarning = preview.GetMethod("YieldHydroponicPowerWarning", All);
        object previous = compatibility.GetValue(null);
        try
        {
            foreach (var (itemDetails, warningsOnly, working, powerSource, expectYield) in new[] {
                (true, true, true, null, true), (false, true, true, null, false), (true, true, false, null, false),
                (true, false, true, null, false), (true, true, true, converter, false) })
            {
                compatibility.SetValue(null, itemDetails);
                if ((bool)yieldWarning.Invoke(null, new[] { machine, powerSource, (object)working, warningsOnly }) != expectYield)
                    throw new Exception("Unexpected hydroponic power-warning behavior: " + (itemDetails, warningsOnly, working));
            }
        }
        finally { compatibility.SetValue(null, previous); }
        Console.WriteLine("PASS localized hydroponic tooltip runs and scoped power-warning suppression");
    }

    private static Action<string, T> RecordTooltipRun<T>(List<(string Text, string Color)> runs)
        => (text, color) => runs.Add((text, color.ToString()));

    private static void CheckMiddlePinRejections(Assembly mod)
    {
        var gestures = mod.GetType("ShiftToolbox.NativeWindowGestures", true);
        var pressed = gestures.GetMethod("PointerPressed", All);
        var clicked = gestures.GetMethod("ConsumePinClick", All);
        var armed = gestures.GetField("_pinPressAllowed", All);
        var pointerId = gestures.GetField("_pinPointerId", All);
        var pendingSnap = gestures.GetField("_pendingSnap", All);
        object oldArmed = armed.GetValue(null), oldPointer = pointerId.GetValue(null);
        object oldSnap = pendingSnap.GetValue(null);
        var pointerType = pressed.GetParameters()[0].ParameterType;
        var button = pointerType.GetProperty("button", All);
        var pointer = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(pointerType);
        void Button(string name) => button.SetValue(pointer, Enum.Parse(button.PropertyType, name));
        try
        {
            armed.SetValue(null, false);
            if ((bool)clicked.Invoke(null, new object[] { null })) throw new Exception("Null pin click accepted.");
            Button("Left");
            if ((bool)clicked.Invoke(null, new[] { pointer })) throw new Exception("Left click still triggered pinning.");
            Button("Right");
            if ((bool)clicked.Invoke(null, new[] { pointer })) throw new Exception("Right click triggered pinning.");
            Button("Middle");
            if ((bool)clicked.Invoke(null, new[] { pointer })) throw new Exception("Unarmed middle click triggered pinning.");
            armed.SetValue(null, true);
            pointerId.SetValue(null, 10);
            pointerType.GetProperty("pointerId", All).SetValue(pointer, 11);
            if ((bool)clicked.Invoke(null, new[] { pointer }) || (bool)armed.GetValue(null))
                throw new Exception("Mismatched pointer was accepted or retained its pin gesture.");
            armed.SetValue(null, true);
            Button("Left");
            pressed.Invoke(null, new[] { pointer });
            if ((bool)armed.GetValue(null)) throw new Exception("Left-button press did not cancel pending pinning.");
            armed.SetValue(null, true);
            pointerId.SetValue(null, 11);
            pendingSnap.SetValue(null, System.Runtime.Serialization.FormatterServices.GetUninitializedObject(pendingSnap.FieldType));
            gestures.GetMethod("CancelInput", All).Invoke(null, null);
            Button("Middle");
            if (pendingSnap.GetValue(null) != null || (bool)clicked.Invoke(null, new[] { pointer }))
                throw new Exception("Cancelling window input retained a snap or let a pending middle click pin a window.");
            Console.WriteLine("PASS actual game Mono middle-pin rejection and pending window-input cancellation; live modifier/drag sampling requires Unity.");
        }
        finally { armed.SetValue(null, oldArmed); pointerId.SetValue(null, oldPointer); pendingSnap.SetValue(null, oldSnap); }
    }

    private static void CheckPinnedCompositionLifecycle(Assembly mod, Assembly game)
    {
        var pinned = mod.GetType("ShiftToolbox.PinnedCompositionTooltip", true);
        var entries = (IList)pinned.GetField("Entries", All).GetValue(null);
        if (entries.Count != 0) throw new Exception("Pinned-composition fixture requires initially empty UI state.");
        var type = pinned.GetNestedType("Entry", All);
        object Window() => System.Runtime.Serialization.FormatterServices.GetUninitializedObject(game.GetType("PixelWindow", true));
        var owner = Window();
        var outer = Window();
        var unrelated = Window();
        void Add(params object[] windows)
        {
            var entry = Activator.CreateInstance(type, true);
            var dependencies = (IList)type.GetField("Containers", All).GetValue(entry);
            foreach (var window in windows) dependencies.Add(window);
            entries.Add(entry);
        }
        try
        {
            Add(owner, outer);
            Add(unrelated);
            pinned.GetMethod("Closed", All).Invoke(null, new[] { outer });
            if (entries.Count != 1) throw new Exception("Outer container close did not remove only its pinned details.");
            pinned.GetMethod("Closed", All).Invoke(null, new[] { owner });
            if (entries.Count != 1) throw new Exception("Unrelated pinned details were removed.");
            pinned.GetMethod("Disable", All).Invoke(null, null);
            if (entries.Count != 0) throw new Exception("Pinned UI reset retained references.");
        }
        finally { entries.Clear(); }
        Console.WriteLine("PASS actual game Mono pinned-composition ownership: outer close, unrelated-window isolation and reset release; live placement/raycast/rendering require Unity.");
    }

    private static bool RejectModule(object item, object inventory) => false;
    private static bool AcceptModule(object item, object inventory) => true;

    private static void CheckModuleAdmission(Assembly mod, Assembly game, object bay)
    {
        object Data(string name) => System.Runtime.Serialization.FormatterServices.GetUninitializedObject(game.GetType(name, true));
        object Shape(int w, int h)
        {
            var shape = Data("GridShapeBuilder");
            shape.GetType().GetProperty("width", All).SetValue(shape, w);
            shape.GetType().GetProperty("height", All).SetValue(shape, h);
            return shape;
        }
        var item = Data("GameItemElement");
        var tags = Data("TagSystem");
        var tagType = game.GetType("TagState", true);
        tags.GetType().GetField("<dict>k__BackingField", All).SetValue(tags,
            Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), tagType)));
        var itemType = game.GetType("GameItem", true);
        itemType.GetProperty("modifiedState", All).SetValue(item, tags);
        itemType.GetProperty("modifiedShape", All).SetValue(item, Shape(2, 1));
        bay.GetType().GetProperty("inventoryShape", All).SetValue(bay, Shape(1, 2));
        var gridFilter = game.GetType("GameInventoryFunc", true).GetProperty("mayInventoryAddItemFunc", All);
        var itemFilter = game.GetType("GameItemFunc", true).GetProperty("mayInventoryAddItemFunc", All);
        Delegate Filter(Type type, string name) => Delegate.CreateDelegate(type,
            typeof(OfflineMonoFixture).GetMethod(name, All));
        var patch = mod.GetType("ShiftToolbox.MachineModuleAdmissionUnlockPatch", true).GetMethod("Postfix", All);
        bool Apply(object inventory, object candidate)
        {
            object[] args = { inventory, candidate, false };
            patch.Invoke(null, args);
            return (bool)args[2];
        }
        if (!Apply(bay, item) || Apply(bay, null)) throw new Exception("Working bay admission did not allow a rotated fit or rejected null incorrectly.");
        gridFilter.SetValue(bay, Filter(gridFilter.PropertyType, "RejectModule"));
        if (Apply(bay, item)) throw new Exception("Working bay bypassed module-type filter.");
        gridFilter.SetValue(bay, Filter(gridFilter.PropertyType, "AcceptModule"));
        itemFilter.SetValue(item, Filter(itemFilter.PropertyType, "RejectModule"));
        if (Apply(bay, item)) throw new Exception("Working bay bypassed item filter.");
        itemFilter.SetValue(item, null);
        if (!Apply(bay, item)) throw new Exception("Working bay rejected an allowed module.");
        itemType.GetProperty("modifiedShape", All).SetValue(item, Shape(3, 3));
        if (Apply(bay, item)) throw new Exception("Working bay bypassed size admission.");
        if (Apply(null, item)) throw new Exception("Working bay admission escaped inventory identity.");
        gridFilter.SetValue(bay, null);
        Console.WriteLine("PASS actual game Mono module admission: rotated fit, module/item filters, oversized/null rejection; native lock fields unchanged.");
    }

    private static void CheckSmallContainerDetails(Assembly mod, Assembly game)
    {
        object Data(string name) => System.Runtime.Serialization.FormatterServices.GetUninitializedObject(game.GetType(name, true));
        var item = Data("GameItemElement");
        var itemType = game.GetType("GameItem", true);
        var tagType = game.GetType("TagState", true);
        var tags = Data("TagSystem");
        var dict = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), tagType));
        void Tag(string key, int value)
        {
            var tag = Data("TagState");
            tagType.GetField("valueEnabled", All).SetValue(tag, true);
            tagType.GetField("valueInt", All).SetValue(tag, value);
            dict[key] = tag;
        }
        tags.GetType().GetField("<dict>k__BackingField", All).SetValue(tags, dict);
        itemType.GetProperty("modifiedState", All).SetValue(item, tags);
        Tag("LIQUID_CONTAINER_TAG", 1);
        var supports = mod.GetType("ShiftToolbox.LiquidComposition", true).GetMethod("SupportsDetails", All);
        var noRename = mod.GetType("ShiftToolbox.LiquidComposition", true).GetMethod("NoRename", All);
        foreach (string marker in new[] { "LIQUID_CONTAINER_DROPPER_TAG", "GRADUATED_CONTAINER_TAG" })
        {
            Tag(marker, 1);
            foreach (int capacity in new[] { 1, 1000, 10000, 100000, 149999 })
            {
                Tag("LIQUID_CONTAINER_CAPACITY", capacity);
                if (!(bool)supports.Invoke(null, new[] { item }) || !(bool)noRename.Invoke(null, new[] { item }))
                    throw new Exception("Small vessel details inherited rename limits.");
            }
            dict.Remove(marker);
        }
        Tag("LIQUID_CONTAINER_CAPACITY", 0);
        if ((bool)supports.Invoke(null, new[] { item })) throw new Exception("Invalid-capacity vessel admitted.");
        Tag("LIQUID_CONTAINER_CAPACITY", 1000);
        Tag("VBE_STATE", 1);
        if ((bool)supports.Invoke(null, new[] { item })) throw new Exception("VBE details exclusion lost.");
        dict.Remove("VBE_STATE");
        dict.Remove("LIQUID_CONTAINER_TAG");
        if ((bool)supports.Invoke(null, new[] { item })) throw new Exception("Non-liquid vessel admitted.");
        Tag("LIQUID_CONTAINER_CAPACITY", 6000000);
        itemType.GetProperty("identifier", All).SetValue(item, "rat");
        if (!(bool)noRename.Invoke(null, new[] { item })) throw new Exception("Unrelated animal display name admitted to auto rename.");
        Console.WriteLine("PASS actual game Mono small vessel details: dropper/graduated 1uL-149999uL, no renaming, invalid capacity/non-liquid/VBE exclusion; live localized rows require Unity.");
    }

    private static void CheckItemDetailsInput(Assembly mod, Assembly game)
    {
        var input = mod.GetType("ShiftToolbox.ItemDetailsInput", true).GetMethod("Matches", All);
        var keyType = input.GetParameters()[0].ParameterType;
        bool Held(string key, bool primary, bool alternate) => (bool)input.Invoke(null,
            new object[] { Enum.Parse(keyType, key), primary, alternate });
        foreach (string key in new[] { "LeftShift", "RightShift" })
        {
            if (!Held(key, true, false) || !Held(key, false, true) || Held(key, false, false))
                throw new Exception("Either Shift must activate Shift-bound details.");
        }
        foreach (string key in new[] { "F10", "Mouse2", "Mouse3", "LeftControl" })
            if (!Held(key, true, false) || Held(key, false, true) || Held(key, false, false))
                throw new Exception("Rebound details key fell back to Shift: " + key);
        if (Held("None", true, true)) throw new Exception("Unbound details key remained active.");
        Console.WriteLine("PASS actual game Mono item-details binding: either Shift, rebound keyboard/mouse/modifier, release and disabled states.");
    }

    private static void CheckMagnifierBoundary(Assembly mod, Assembly game)
    {
        object Data(string name) => System.Runtime.Serialization.FormatterServices.GetUninitializedObject(game.GetType(name, true));
        var itemType = game.GetType("GameItem", true);
        var tagType = game.GetType("TagState", true);
        var tool = Data("GameItemElement");
        var target = Data("GameItemElement");
        var tags = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), tagType));
        var enabled = Data("TagState");
        tagType.GetField("valueEnabled", All).SetValue(enabled, true);
        tags["MAGNIFYING_GLASS"] = enabled;
        tags["IS_OWNED_TAG"] = enabled;
        var state = Data("TagSystem");
        state.GetType().GetField("<dict>k__BackingField", All).SetValue(state, tags);
        itemType.GetProperty("modifiedState", All).SetValue(tool, state);
        var candidates = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(itemType));
        candidates.Add(tool);
        var find = mod.GetType("ShiftToolbox.DoubleClickInspectionPatch", true).GetMethod("FindMagnifier", All);
        object Find(object item) => find.Invoke(null, new[] { candidates, item });
        // Native labelers also carry MAGNIFYING_GLASS. These rejections must not
        // reach MayTarget/CanTarget (which need a live GameMaster in Unity).
        foreach (string id in new[] { "labeler", "sec_keycard", "custom_tool" })
        {
            itemType.GetProperty("identifier", All).SetValue(tool, id);
            if (Find(target) != null) throw new Exception("Double click accepted a non-magnifier: " + id);
        }
        itemType.GetProperty("identifier", All).SetValue(tool, "magnifier");
        if (Find(tool) != null) throw new Exception("Magnifier targeted itself.");
        itemType.GetProperty("forceDisableUse", All).SetValue(tool, true);
        if (Find(target) != null) throw new Exception("Disabled magnifier was accepted.");
        itemType.GetProperty("forceDisableUse", All).SetValue(tool, false);
        tags.Remove("IS_OWNED_TAG");
        if (Find(target) != null) throw new Exception("Unowned magnifier was accepted.");
        Console.WriteLine("PASS actual game Mono magnifier boundary: labeler/keycard/custom tool, self, disabled and unowned exclusions before targeting; live close/open ordering requires gameplay.");
    }

    private static void CheckFaucetTooltip(Assembly mod, Assembly game, Func<bool, object> setting)
    {
        object Data(string name) => System.Runtime.Serialization.FormatterServices.GetUninitializedObject(game.GetType(name, true));
        var playerType = game.GetType("PlayerStore", true);
        var stationType = game.GetType("StoreStation", true);
        var playerField = playerType.GetField("instance", All);
        var stationField = stationType.GetField("instance", All);
        var option = mod.GetType("ShiftToolbox.Plugin", true).GetField("CfgPipeComposition", All);
        object oldPlayer = playerField.GetValue(null), oldStation = stationField.GetValue(null), oldOption = option.GetValue(null);
        try
        {
            var player = Data("PlayerStore");
            var station = Data("StoreStation");
            playerField.SetValue(null, player);
            stationField.SetValue(null, station);
            stationType.GetField("todayRustwaterPurity", All).SetValue(station, 9123);
            stationType.GetField("todayGutterflowPurity", All).SetValue(station, 8345);
            var upgradeType = game.GetType("NetworkUpgrade", true);
            var upgrades = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), upgradeType));
            playerType.GetField("networkUpgrade", All).SetValue(player, upgrades);
            var faucet = Data("GameItemElement");
            game.GetType("GameItem", true).GetProperty("identifier", All).SetValue(faucet, "faucet");
            var tagType = game.GetType("TagState", true);
            var hidden = Data("TagState");
            tagType.GetField("valueEnabled", All).SetValue(hidden, true);
            var tags = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), tagType));
            tags["IS_TOOLTIP_DISABLED_TAG"] = hidden;
            var tagSystem = Data("TagSystem");
            tagSystem.GetType().GetField("<dict>k__BackingField", All).SetValue(tagSystem, tags);
            game.GetType("GameItem", true).GetProperty("modifiedState", All).SetValue(faucet, tagSystem);
            if ((bool)faucet.GetType().GetMethod("HasTooltip", All).Invoke(faucet, null))
                throw new Exception("Native hidden faucet regression setup did not reproduce.");
            var details = mod.GetType("ShiftToolbox.DetailedCompositionTooltip", true);
            var purity = details.GetMethod("TryPipePurity", All);
            int Read()
            {
                object[] args = { faucet, 0 };
                return (bool)purity.Invoke(null, args) ? (int)args[1] : -1;
            }
            if (Read() != -1) throw new Exception("Unconnected faucet received invented water quality.");
            var gutter = Data("NetworkUpgrade");
            upgradeType.GetField("state", All).SetValue(gutter, 2);
            upgrades["GUTTERFLOW_TAP"] = gutter;
            if (Read() != 8345) throw new Exception("Faucet did not read today's gutterflow quality with absent rust upgrade.");
            var rust = Data("NetworkUpgrade");
            upgradeType.GetField("state", All).SetValue(rust, 2);
            upgrades["RUSTWATER_TAP"] = rust;
            if (Read() != 9123) throw new Exception("Faucet did not prefer native rustwater fill path.");
            var visible = details.GetMethod("PipeTooltipVisible", All);
            option.SetValue(null, setting(true));
            if (!(bool)visible.Invoke(null, new object[] { faucet, false, true }))
                throw new Exception("Shift-upgraded faucet retained native hidden-tooltip query.");
            if ((bool)visible.Invoke(null, new object[] { faucet, false, false }))
                throw new Exception("Unshifted faucet changed native hidden-tooltip query.");
            if (!(bool)visible.Invoke(null, new object[] { faucet, true, false }))
                throw new Exception("Unshifted faucet suppressed an originally visible tooltip.");
            option.SetValue(null, setting(false));
            if ((bool)visible.Invoke(null, new object[] { faucet, false, true }))
                throw new Exception("Disabled composition option changed native tooltip visibility.");
            var rich = game.GetType("RichText", true);
            object Rich(string s, bool truncated = false) => Activator.CreateInstance(rich, new object[] { s, "s:" + s, "u:" + s,
                "f:" + s, "b:" + s, 20, 2, truncated });
            var original = Rich("connected to native supply", true);
            var joined = details.GetMethod("Append", All).Invoke(null, new[] { original, Rich("water share") });
            foreach (string field in new[] { "nakedText", "richTextStrikethrough", "richTextUnderline", "richTextForeground", "richTextBackground" })
                if (!((string)rich.GetProperty(field).GetValue(joined)).StartsWith((string)rich.GetProperty(field).GetValue(original) + "\n"))
                    throw new Exception("Faucet final append lost native tooltip layer: " + field);
            if (!(bool)rich.GetProperty("isTruncated").GetValue(joined) || (int)rich.GetProperty("recommendedHeight").GetValue(joined) != 4)
                throw new Exception("Faucet append lost native tooltip dimensions or truncation state.");
            if (upgrades.Count != 2 || (int)upgradeType.GetField("state", All).GetValue(rust) != 2
                || (int)stationType.GetField("todayRustwaterPurity", All).GetValue(station) != 9123
                || !(bool)tagType.GetField("valueEnabled", All).GetValue(hidden) || tags.Count != 1)
                throw new Exception("Faucet description mutated runtime quality or upgrades.");
            Console.WriteLine("PASS actual game Mono faucet: missing upgrades/unconnected excluded, native water source priority and today's quality, opt-in hidden-query override; final append preserves all five original tooltip layers and metadata without mutation.");
        }
        finally
        {
            playerField.SetValue(null, oldPlayer);
            stationField.SetValue(null, oldStation);
            option.SetValue(null, oldOption);
        }
    }

}
