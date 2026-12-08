using ShiftToolbox;

internal static class ChemistryRulesTests
{
    internal static void GroupPrefix(Action<bool> check)
    {
        string[] ids = { "water", "coffee_mush", "alcohol", "acid" };
        int[][] inputs =
        {
            new[] { 10, 90, 0, 0 }, new[] { 0, 0, 0, 100 },
            new[] { 20, 80, 0, 0 }, new[] { 30, 70, 0, 0 },
        };
        int index = 0;
        var state = new ChemistryRules.BlendFrame(new int[4], 20);
        string signature = "";
        var staged = GroupBlendPrefix.Plan(inputs, ref index, ref state, ref signature,
            (input, current, locked) =>
            {
                var product = ChemistryRules.Signature(ids, input);
                return (locked == "" || locked == product) && current.Parts.Sum() + input.Sum() <= 300
                    ? (input, product) : (null, null);
            },
            (_, current, input) => ChemistryRules.BlendFrames(current.Parts, input, 0, 300,
                0, 0, current.Temperature, syncPen: false, finalOnly: true)?[0]);
        check(staged.SequenceEqual(new[] { inputs[0], inputs[2] }));
        check(index == 3 && signature == "caffeine");
        check(state.Parts.SequenceEqual(new[] { 30, 170, 0, 0 }));
        check(Math.Abs(state.Temperature - 26) < 0.00001);
    }
    internal static void Run(Action<string, Action> test, Action<bool, string> check)
    {
        test("hydroponic remaining volume uses two decimal places without changing composition tables", () =>
        {
            check(FacilityProjection.RemainingAmount(6333333) == "6.33L", "litres rounded");
            check(FacilityProjection.RemainingAmount(700125) == "700.13mL", "millilitres rounded");
            check(FacilityProjection.RemainingAmount(1) == "1.00uL", "microlitres");
            check(FacilityProjection.RemainingAmount(0) == "0.00uL", "empty");
            check(FacilityProjection.RemainingAmount(1000000) == "1.00L", "litre threshold");
            check(CompositionDetails.Amount(6333333) == "6.333333L", "shared precision unchanged");
        });
        test("growth score is one current-to-projected line with a font-safe fallback", () =>
        {
            check(FacilityProjection.GrowthScore(10000, 9501, true) == "100 \u2192 95.01", "arrow");
            check(FacilityProjection.GrowthScore(9501, 9501, false) == "95.01 --> 95.01", "unchanged and ASCII");
            check(FacilityProjection.GrowthScore(-1, 0, false) == "-0.01 --> 0", "fractional score");
            check(FacilityProjection.GrowthScore(5000, null, true) == "50", "no forecast when blocked");
        });
        test("nutrient naming uses water plus minerals and summed native plant contaminants", () =>
        {
            var names = new[] { "water", "mineral", "microbe", "heavy_metal", "alcohol" };
            check(FacilityProjection.IsNutrientSolution(names, new[] { 9850, 150, 0, 0, 0 }), "inclusive 1.5 percent");
            check(!FacilityProjection.IsNutrientSolution(names, new[] { 9851, 149, 0, 0, 0 }), "below nutrient threshold");
            check(FacilityProjection.IsNutrientSolution(names, new[] { 10000, 200, 50, 50, 0 }), "inclusive one percent of water");
            check(!FacilityProjection.IsNutrientSolution(names, new[] { 10000, 200, 51, 50, 0 }), "sum not each contaminant");
            check(!FacilityProjection.IsNutrientSolution(names, new[] { 400, 500, 0, 0, 0 }), "water must dominate");
            check(Math.Abs(FacilityProjection.MineralPercent(new[] { 9700, 300, 1000 }, 0, 1) - 3) < .000001, "exclude other liquids from mineral denominator");
            check(!FacilityProjection.IsNutrientSolution(null, null), "null");
            check(!FacilityProjection.IsNutrientSolution(names, new[] { 1 }), "mismatched");
            check(FacilityProjection.MineralPercent(new[] { 0, 0 }, 0, 1) == 0, "empty");
            check(FacilityProjection.IsNutrientSolution(names, new[] { int.MaxValue, 100000000, 0, 0, 0 }), "long denominator");
        });
        test("hydroponic nutrient labeling follows actual growth penalties", () =>
        {
            foreach (var neutral in new[] { "sugar", "starch", "physical_contaminant" })
                check(FacilityProjection.IsNutrientSolution(new[] { "water", "mineral", neutral },
                    new[] { 9000, 200, 800 }), neutral + " does not penalize growth");
            foreach (var contaminant in new[] { "heavy_metal", "chemical_contaminant", "microbe", "organic_waste", "acid", "base" })
                check(!FacilityProjection.IsNutrientSolution(new[] { "water", "mineral", contaminant },
                    new[] { 9000, 200, 800 }), contaminant + " penalizes growth");
            var ids = new[] { "water", "mineral", "microbe", "organic_waste", "sugar" };
            check(FacilityProjection.IsNutrientSolution(ids, new[] { 10000, 500, 40, 60, 200 }), "exact combined boundary");
            check(!FacilityProjection.IsNutrientSolution(ids, new[] { 10000, 500, 40, 61, 200 }),
                "minerals and neutral additives cannot hide excess organic contaminants");
        });
        test("harvest quality split conserves count at all native health boundaries", () =>
        {
            foreach (int health in new[] { 0, 15, 16, 30, 31, 50, 51, 70, 71, 80, 81, 90, 91, 95, 96, 99, 100 })
                foreach (bool huge in new[] { false, true })
                    check(FacilityProjection.HarvestSizes(7, health, huge, 50).Sum() == 7, "count conservation");
            check(FacilityProjection.HarvestSizes(6, 98, true, 50).SequenceEqual(new[] { 0, 0, 3, 3 }), "three large and three huge");
            check(FacilityProjection.HarvestSizes(6, 98, true, 51)[3] == 6, "quality permits all huge");
            check(FacilityProjection.HarvestSizes(6, 98, false, 51)[2] == 6, "crop without huge grade");
            foreach (int health in new[] { 0, 25, 26, 55, 56, 85, 86, 100 })
                check(Math.Abs(FacilityProjection.BerryProbabilities(health).Sum() - 1) < .000001, "native random quality probability mass");
        });
        test("smart extrusion requires inclusive 70 percent without rounding or overflow", () =>
        {
            var names = new[] { "water", "caffeine", "heavy_metal" };
            check(ChemistryRules.ExtrusionIngredient(names, new[] { 30, 70, 0 }) == "caffeine", "exactly 70 percent");
            check(ChemistryRules.ExtrusionIngredient(names, new[] { 31, 69, 0 }) == null, "below threshold");
            check(ChemistryRules.ExtrusionIngredient(names, new[] { 0, 1, 0 }) == "caffeine", "no minimum production volume for selection");
            check(ChemistryRules.ExtrusionIngredient(names, new[] { 0, 0, 0 }) == null, "empty");
            check(ChemistryRules.ExtrusionIngredient(names, new[] { 0, int.MaxValue, 1 }) == "caffeine", "large volume");
            check(ChemistryRules.ExtrusionIngredient(names, new[] { int.MaxValue, int.MaxValue, 0 }) == null, "long total");
            check(ChemistryRules.ExtrusionIngredient(names, new[] { 0, 7000, 3001 }) == null, "include all impurities");
            check(ChemistryRules.ExtrusionIngredient(names, new[] { 0, 0 }) == null, "malformed");
            check(ChemistryRules.ExtrusionIngredient(null, null) == null, "missing data");
        });
        test("1.0.1 purifier proportions follow native rounding and filter ineligible liquids", () =>
        {
            check(ChemistryRules.UsesProportionalPurifier("1.0.1.2")
                && ChemistryRules.UsesProportionalPurifier("1.0.1"), "new algorithm family");
            foreach (var version in new[] { "0.46D", "1.0.0.16", "1.0.10", null })
                check(!ChemistryRules.UsesProportionalPurifier(version), "outside 1.0.1");
            int[] original = { 1000, 500, 50 };
            var result = FacilityProjection.Purify(original, 0, 10000, 400,
                new[] { int.MaxValue, 1000000, 0 }, proportional: true);
            check(result.SequenceEqual(new[] { 1400, 136, 14 }), "ignore legacy priorities");
            check(original.SequenceEqual(new[] { 1000, 500, 50 }), "source unchanged");
            var tie = FacilityProjection.Purify(new[] { 100, 4, 4, 4, 90 }, 0, 10000, 2,
                new[] { int.MaxValue, 0, 0, 0, int.MaxValue }, proportional: true);
            check(tie.SequenceEqual(new[] { 102, 3, 3, 4, 90 }),
                "re-evaluate largest after each unit, use registry order on ties, preserve ineligible");
        });
        test("purifier completion follows actual forecast removal including zero budget", () =>
        {
            var priorities = new[] { int.MaxValue, 0, int.MaxValue };
            bool Removes(int[] parts, int cap = 9999, long budget = 10000) =>
                FacilityProjection.HasRemoval(parts, FacilityProjection.Purify(parts, 0, cap, budget, priorities));
            check(!Removes(new[] { 100000, 0, 0 }), "pure water");
            check(!Removes(new[] { 90000, 0, 10000 }), "ineligible contaminant");
            check(!Removes(new[] { 99000, 1000, 0 }, 9900), "native cap reached");
            check(Removes(new[] { 98000, 2000, 0 }, 9900), "still removable");
            check(!Removes(new[] { 98000, 2000, 0 }, budget: 0), "eligible but forecast empty");
            check(!Removes(new[] { 0, 0, 0 }), "empty vessel");
            check(!Removes(new[] { 0, 100, 0 }), "no water");
        });
        var ids = new[] { "water", "alcohol", "plant_matter", "dream_cap_mush", "dream_cap_extract",
            "nightmare_cap_mush", "nightmare_extract", "coffee_mush", "caffeine", "mineral" };
        test("facility harvest resolves bloomberry's actual item key and seeds keep their native name key", () =>
        {
            check(AnnotationLabels.FacilityItem("bloomberry").Key == "item_wine_berry_name", "native harvested item");
            check(AnnotationLabels.FacilityItem("coffee_bean").Key == "item_coffee_bean_name", "native coffee seed");
            check(AnnotationLabels.FacilityItem("hydroreed_seed").Key == "item_hydroreed_seed_name", "native reed seed");
        });
        test("rapid reaction preserves mass and resumes slow proportional recipes on the next frame", () =>
        {
            foreach (double rate in new[] { .05, .1, .2 })
            {
                int amount = int.MaxValue;
                long output = 0;
                int Step()
                {
                    if (amount <= 0) return 0;
                    int reacted = Math.Min(amount, Math.Max(1, (int)(amount * rate)));
                    amount -= reacted; output += reacted;
                    return 1;
                }
                bool complete = ReactionCompletion.Finish(Step, () => new[] { amount }, out int steps);
                if (rate == .05)
                    check(!complete && steps == 325 && amount > 0, "slow recipe carries work to next frame");
                if (!complete)
                    check(ReactionCompletion.Finish(Step, () => new[] { amount }, out steps), "next frame completes");
                check(amount == 0 && output == int.MaxValue && steps < 325, "mass and convergence");
            }
        });
        test("rapid reaction stops if a third-party handler reports success without changes", () =>
        {
            int calls = 0;
            check(ReactionCompletion.Finish(() => { calls++; return 1; }, () => new[] { 10 }, out _), "unchanged");
            check(calls == 1, "no spin");
        });
        test("rapid reaction synchronizes deferred native base tags before every derived read", () =>
        {
            int baseline = 8, modified = 10, syncs = 0;
            int Step()
            {
                if (modified <= 0) return 0;
                baseline = modified - Math.Min(modified, 2);
                return 1;
            }
            check(ReactionCompletion.Finish(Step, () => new[] { modified }, out _,
                () => { modified = baseline; syncs++; }), "completed");
            check(baseline == 0 && modified == 0 && syncs == 5, "base and derived state agree");
        });
        test("rapid reaction budget bounds third-party unending changes", () =>
        {
            int calls = 0;
            check(!ReactionCompletion.Finish(() => { calls++; return 1; }, () => new[] { calls }, out _), "bounded");
            check(calls == 325, "budget");
        });
        test("rapid reaction does not hide a native failure", () =>
        {
            bool failed = false;
            try { ReactionCompletion.Finish(() => throw new InvalidOperationException(), () => new[] { 1 }, out _); }
            catch (InvalidOperationException) { failed = true; }
            check(failed, "caller handles native exceptions");
        });
        test("blend excludes carriers and sub-one-percent impurities", () =>
        {
            var parts = new[] { 90000, 0, 1000, 9000, 0, 0, 0, 0, 0, 999 };
            check(ChemistryRules.Signature(ids, parts) == "dream_cap_extract", "primary signature");
        });
        test("blend keeps exactly one percent and normalizes three extracts", () =>
        {
            check(ChemistryRules.Signature(new[] { "water", "coffee_mush" }, new[] { 99, 1 }) == "caffeine", "one-percent inclusive");
            check(ChemistryRules.Product("nightmare_cap_mush") == "nightmare_extract", "native nightmare id");
            check(ChemistryRules.Signature(new[] { "coffee_mush", "caffeine" }, new[] { 50, 50 }) == "caffeine", "deduplicated");
        });
        test("blend signature independent of registry ordering", () =>
        {
            check(ChemistryRules.Signature(new[] { "b", "a" }, new[] { 50, 50 })
                == ChemistryRules.Signature(new[] { "a", "b" }, new[] { 50, 50 }), "stable");
        });
        test("blend rounds loss per component away from zero", () =>
        {
            check(ChemistryRules.BlendVolume(new[] { 1, 1, 3 }, 50) == 4, "per-part rounding");
            check(ChemistryRules.BlendVolume(new[] { 100 }, 100) == 0, "full loss");
        });
        test("direct blend matches native amounts and temperature for coffee and registered mod liquids", () =>
        {
            // Native 50 g bean: water, fat, coffee mush, caffeine, debris, protein.
            var bean = new[] { 2000, 5000, 16150, 2750, 5000, 5000, 0 };
            var modded = new[] { 1, 0, 0, 0, 0, 0, 37 };
            var contents = new[] { 6000, 15000, 48450, 8250, 15000, 15000, 0 };
            foreach (var input in new[] { bean, modded })
                for (int loss = 0; loss < 100; loss++)
                {
                    double actual = 19.125, expected = actual;
                    var native = (int[])contents.Clone();
                    var amounts = input.Select(n => (int)Math.Round(n * (1d - loss / 100d),
                        MidpointRounding.AwayFromZero)).ToArray();
                    if (amounts.Sum() == 0) continue;
                    for (int round = 0; round < 10; round++)
                        for (int i = 0; i < native.Length; i++)
                        {
                            int n = amounts[i] / 10 + (round < amounts[i] % 10 ? 1 : 0);
                            if (n == 0) continue;
                            int current = native.Sum();
                            expected = (current * expected + n * 26d) / (current + n);
                            native[i] += n;
                        }
                    var result = ChemistryRules.BlendParts(contents, input, loss, native.Sum(), 0, 9850, ref actual);
                    check(result != null && result.SequenceEqual(native) && actual == expected, "matches native");
                }
            double temp = 24;
            check(ChemistryRules.BlendParts(new int[2], new[] { 10, 10 }, 0, 20, 0, 5000, ref temp) == null
                && temp == 24, "intermediate purity changes state; native fallback");
            check(ChemistryRules.BlendParts(new int[2], new[] { 10, 10 }, 0, 19, 0, 9850, ref temp) == null
                && temp == 24, "over capacity; no mutation");
        });
        test("Pen blend milestones preserve the final label, purity cache and native mismatch effects", () =>
        {
            static (int presumed, int actual, int real, int label, int? cache, bool exposed, bool strip, int modifier)
                Replay(IEnumerable<int> purities, int presumed, int? startingCache)
            {
                int actual = presumed, real = presumed, label = presumed, modifier = 19;
                int? cache = startingCache;
                bool exposed = true, strip = true;
                foreach (int purity in purities)
                {
                    int? previous = cache;
                    actual = purity;
                    if (purity != presumed)
                    {
                        real = purity;
                        exposed = strip = false;
                        modifier = 0;
                    }
                    cache = purity;
                    if (previous.HasValue && previous.Value != purity)
                        label = real = presumed = purity;
                }
                return (presumed, actual, real, label, cache, exposed, strip, modifier);
            }

            var bean = new[] { 2000, 5000, 16150, 2750, 5000, 5000 };
            var cases = new[] { (new int[6], bean, 52, 0), (bean.Select(x => x * 44).ToArray(), bean, 16, 30),
                (new[] { 10, 10 }, new[] { 10, 10 }, 2, 0), (new[] { 0, 20 }, new[] { 0, 1 }, 5, 0),
                (new[] { 0, 0 }, new[] { 1, 1 }, 3, 0), (new[] { 100000, 100000 }, new[] { 1, 4 }, 4, 0) };
            foreach (var (contents, input, count, loss) in cases)
            {
                var parts = (int[])contents.Clone();
                var purities = new List<int>();
                double temperature = 17.5;
                var amounts = input.Select(n => (int)Math.Round(n * (1d - loss / 100d), MidpointRounding.AwayFromZero)).ToArray();
                for (int item = 0; item < count; item++)
                for (int round = 0; round < 10; round++)
                    for (int i = 0; i < input.Length; i++)
                    {
                        int amount = amounts[i] / 10 + (round < amounts[i] % 10 ? 1 : 0);
                        if (amount == 0) continue;
                        int previous = parts.Sum();
                        parts[i] += amount;
                        temperature = (previous * temperature + amount * 26d) / parts.Sum();
                        purities.Add((int)(parts[0] * 10000L / parts.Sum()));
                    }
                foreach (int presumed in new[] { 0, 9850, purities[0], purities.Last() })
                {
                    var batch = new ChemistryRules.PenBlendBatch(0);
                    var state = new ChemistryRules.BlendFrame(contents, 17.5);
                    for (int item = 0; item < count; item++)
                    {
                        batch.Add(ChemistryRules.BlendFrames(state.Parts, input, loss, parts.Sum(), 0, presumed, state.Temperature, true));
                        state = batch.Final;
                    }
                    var frames = batch.Finish();
                    check(frames.Count > 0 && frames.Count <= 4, "at most four feature refreshes across the batch");
                    if (purities.All(p => p == purities[0])) check(frames.Count == 1, "constant purity needs only the final refresh");
                    check(frames.Last().Parts.SequenceEqual(parts) && frames.Last().Temperature == temperature,
                        "exact composition and temperature");
                    var replay = frames.Select(f => (int)(f.Parts[0] * 10000L / f.Parts.Sum()));
                    foreach (int? cache in new int?[] { null, presumed, purities[0], purities.Last() })
                        check(Replay(replay, presumed, cache) == Replay(purities, presumed, cache), "same terminal label state");
                }
            }
        });
        test("combined coffee additions preserve ten-round native component totals", () =>
        {
            for (int loss = 0; loss <= 100; loss++)
                for (int amount = 0; amount < 300; amount++)
                {
                    int rounded = (int)Math.Round(amount * (1.0 - loss / 100.0), MidpointRounding.AwayFromZero);
                    int rounds = 0;
                    for (int round = 0; round < 10; round++) rounds += rounded / 10 + (round < rounded % 10 ? 1 : 0);
                    check(rounds == ChemistryRules.BlendVolume(new[] { amount }, loss), "native rounding and conservation");
                }
        });
        test("one unit alcohol extracts all mush without consumption", () =>
        {
            var source = new[] { 100, 1, 10, 20, 5, 30, 0, 40, 0, 0 };
            var result = ChemistryRules.Extract(ids, source);
            check(result != null && result[1] == 1 && result[2] == 100, "carrier and plant matter");
            check(result[3] == 0 && result[4] == 25 && result[5] == 0 && result[6] == 30
                && result[7] == 0 && result[8] == 40, "all outputs");
            check(source[3] == 20 && source[2] == 10, "no source mutation");
        });
        test("extraction requires alcohol and complete output registry", () =>
        {
            check(ChemistryRules.Extract(ids, new[] { 0, 0, 0, 10, 0, 0, 0, 0, 0, 0 }) == null, "no alcohol");
            check(ChemistryRules.Extract(new[] { "alcohol", "plant_matter", "coffee_mush" }, new[] { 1, 0, 10 }) == null, "missing output");
        });
        test("extraction refuses total integer overflow without mutating", () =>
        {
            var source = new[] { "alcohol", "plant_matter", "coffee_mush", "caffeine" };
            check(ChemistryRules.Extract(source, new[] { 1, int.MaxValue - 5, 5, 0 }) == null, "sum overflow");
            check(ChemistryRules.Extract(source, new[] { 1, 0, 100000, 0 })[3] == 100000, "no capacity constraint");
        });
        test("purifier preserves total, cap, priorities and source", () =>
        {
            var source = new[] { 500000, 200000, 200000, 100000 };
            var result = FacilityProjection.Purify(source, 0, 9901, 250000, new[] { int.MaxValue, 1, 0, int.MaxValue });
            check(result.SequenceEqual(new[] { 750000, 150000, 0, 100000 }), "priority and ineligible");
            check(FacilityProjection.Total(result) == 1000000 && source[0] == 500000, "volume and purity");
            var capped = FacilityProjection.Purify(new[] { 990000, 10000 }, 0, 9901, 50000, new[] { int.MaxValue, 0 });
            check(capped[0] == 990100 && capped[1] == 9900, "purity floor");
        });
        test("purifier proportional group remainder and absent water", () =>
        {
            var result = FacilityProjection.Purify(new[] { 100, 3, 4 }, 0, 10000, 5, new[] { int.MaxValue, 0, 0 });
            check(result.SequenceEqual(new[] { 105, 1, 1 }), "last receives remainder");
            check(FacilityProjection.Purify(new[] { 0, 30 }, 0, 10000, 20, new[] { int.MaxValue, 0 })[1] == 30, "no water");
        });
        test("evaporator splits only volatile parts and handles empty input", () =>
        {
            var result = FacilityProjection.Evaporate(new[] { 3, 4, 100 }, new[] { true, true, false }, 5);
            check(result.SequenceEqual(new[] { 2, 3, 0 }), "proportional");
            check(FacilityProjection.Evaporate(new[] { 0 }, new[] { true }, 300000)[0] == 0, "empty");
        });
        test("plant and fish removal respect native water-relative floors", () =>
        {
            var parts = new[] { 100000, 5000 };
            check(FacilityProjection.Remove(parts, 1, 0, 10000, 100) == 4000 && parts[1] == 1000, "floor");
            check(FacilityProjection.Remove(parts, 1, 0, 10000, 100) == 0, "floor not removed twice");
        });
        test("hydroponic water consumption uses largest remainder and exact volume", () =>
        {
            var parts = new[] { 1001, 1000, 1000 };
            var after = FacilityProjection.Consume(parts, 1);
            check(after.SequenceEqual(new[] { 667, 667, 667 }), "native largest remainder order");
            check(FacilityProjection.Total(after) == 2001 && parts[0] == 1001, "exact volume and no mutation");
            check(FacilityProjection.Total(FacilityProjection.Consume(parts, 100)) == 0, "overdraw");
        });
        test("hydroponic health thresholds match native contamination arithmetic", () =>
        {
            check(FacilityProjection.HealthDamage(10, 1, 1) == 0
                && FacilityProjection.HealthDamage(11, 1, 1) == 15
                && FacilityProjection.HealthDamage(201, 1, 1) == 640, "thresholds");
        });
        test("precise blend formation locks product before any item is moved", () =>
        {
            var plan = new BlendBatchPlan<object>();
            var machine = new object(); var first = new object(); var different = new object();
            check(plan.Reserve(machine, first, "caffeine", 20, 100, 0, 0, _ => false), "first accepted");
            check(!plan.Reserve(machine, different, "nightmare_extract", 20, 100, 0, 0, _ => false), "different product stays at source");
        });
        test("blend reservations account for precise batches without double-counting residents", () =>
        {
            var plan = new BlendBatchPlan<object>();
            var machine = new object(); var first = new object(); var second = new object(); var third = new object();
            check(plan.Reserve(machine, first, "a", 40, 100, 10, 0, _ => false), "first");
            check(plan.Reserve(machine, first, "a", 40, 100, 10, 0, _ => false), "repeat admission not counted twice");
            check(plan.Reserve(machine, second, "a", 40, 100, 10, 40, i => ReferenceEquals(i, first)), "resident not counted twice");
            check(!plan.Reserve(machine, third, "a", 20, 100, 10, 0, _ => false), "whole batch exceeds capacity");
        });
        test("sequential blend batches free reservations but keep their product lock", () =>
        {
            var plan = new BlendBatchPlan<object>();
            var machine = new object(); var first = new object(); var second = new object();
            check(plan.Reserve(machine, first, "a", 40, 100, 0, 0, _ => false), "first");
            plan.BatchBoundary();
            check(plan.Reserve(machine, second, "a", 40, 100, 40, 0, _ => false), "volume now in bottle, not reserved twice");
            check(!plan.Reserve(machine, second, "b", 1, 100, 40, 0, _ => false), "product lock survives batch");
            plan.Clear();
            check(plan.Reserve(machine, second, "b", 1, 100, 40, 0, _ => false), "new gesture resets lock");
        });
        test("failed blend admission does not lock a product or affect other machines", () =>
        {
            var plan = new BlendBatchPlan<object>();
            var a = new object(); var b = new object(); var input = new object();
            check(!plan.Reserve(a, input, "oversize", 101, 100, 0, 0, _ => false), "oversize");
            check(plan.Reserve(a, input, "good", 20, 100, 0, 0, _ => false), "failed candidate not locked");
            check(plan.Reserve(b, input, "different", 20, 100, 0, 0, _ => false), "independent machines");
        });
    }
}
