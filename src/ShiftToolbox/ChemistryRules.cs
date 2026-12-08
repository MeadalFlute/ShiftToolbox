using System;
using System.Collections.Generic;

namespace ShiftToolbox
{
    internal static class ChemistryRules
    {
        // Only the supported stable build uses Toolbox auto blend. Leave Beta and
        // unclassified builds to the game until their blending behavior is known.
        internal static bool ToolboxAutoBlendSupported(string gameVersion)
            => string.Equals(gameVersion?.Trim(), "0.46D", StringComparison.OrdinalIgnoreCase);

        internal static bool UsesProportionalPurifier(string gameVersion)
        {
            var version = gameVersion?.Trim();
            return version == "1.0.1" || version?.StartsWith("1.0.1.", StringComparison.Ordinal) == true;
        }

        internal static string Product(string id) => id switch
        {
            "dream_cap_mush" => "dream_cap_extract",
            "nightmare_cap_mush" => "nightmare_extract",
            "coffee_mush" => "caffeine",
            _ => id
        };

        internal static string Signature(string[] ids, int[] parts)
        {
            long total = 0;
            for (int i = 0; i < parts.Length; i++) total += Math.Max(0, parts[i]);
            var products = new SortedSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < parts.Length; i++)
            {
                string id = ids[i];
                if (id == null || id == "water" || id == "alcohol" || id == "plant_matter"
                    || parts[i] <= 0 || (long)parts[i] * 100 < total) continue;
                products.Add(Product(id));
            }
            return string.Join("|", products);
        }

        internal static long BlendVolume(int[] parts, int loss)
        {
            double multiplier = 1.0 - Math.Max(0, Math.Min(100, loss)) / 100.0;
            long volume = 0;
            foreach (int part in parts)
                volume += Math.Max(0, (long)Math.Round(part * multiplier, MidpointRounding.AwayFromZero));
            return volume;
        }

        // Player-tuned share of the container's contents that the largest ingredient must hold for the
        // finisher to preselect its recipe; 70% still rules out mixed dilutions while covering retail grade.
        internal const int ExtrusionPercent = 70;

        internal static string ExtrusionIngredient(string[] ids, int[] parts)
        {
            if (ids == null || parts == null || ids.Length != parts.Length) return null;
            long total = 0;
            int largest = -1;
            for (int i = 0; i < parts.Length; i++)
            {
                total += Math.Max(0, parts[i]);
                if (parts[i] > 0 && (largest < 0 || parts[i] > parts[largest])) largest = i;
            }
            return total > 0 && (long)parts[largest] * 100 >= total * ExtrusionPercent ? ids[largest] : null;
        }

        // Match the native ten rounds in memory. AddLiquid itself only mixes temperature
        // and updates presentation; it does not run the chemical reaction engine.
        internal readonly record struct BlendFrame(int[] Parts, double Temperature);

        // An ingredient's frames already contain its first three distinct-in-sequence
        // purities and its final state. That is enough to select the same milestones
        // across a whole batch, without retaining or replaying all ingredient frames.
        internal sealed class PenBlendBatch
        {
            private readonly List<BlendFrame> _milestones = new(4);
            private readonly int _water;
            private int _lastPurity = -1;
            internal BlendFrame Final { get; private set; }

            internal PenBlendBatch(int water) => _water = water;

            internal void Add(List<BlendFrame> frames)
            {
                Final = frames[frames.Count - 1];
                foreach (var frame in frames)
                {
                    if (_milestones.Count == 3) break;
                    long total = 0;
                    foreach (int amount in frame.Parts) total += amount;
                    int purity = (int)(frame.Parts[_water] * 10000L / total);
                    if (purity != _lastPurity) _milestones.Add(frame);
                    _lastPurity = purity;
                }
            }

            internal List<BlendFrame> Finish()
            {
                if (_milestones.Count == 1) _milestones[0] = Final;
                else if (!ReferenceEquals(_milestones[_milestones.Count - 1].Parts, Final.Parts))
                    _milestones.Add(Final);
                return _milestones;
            }
        }

        internal static int[] BlendParts(int[] contents, int[] input, int loss, int capacity, int water,
            int presumedPurity, ref double temperature)
        {
            var frames = BlendFrames(contents, input, loss, capacity, water, presumedPurity, temperature, false);
            if (frames == null) return null;
            temperature = frames[0].Temperature;
            return frames[0].Parts;
        }

        internal static List<BlendFrame> BlendFrames(int[] contents, int[] input, int loss, int capacity, int water,
            int presumedPurity, double temperature, bool syncPen, bool finalOnly = false)
        {
            if (input.Length != contents.Length || water < 0 || water >= contents.Length
                || double.IsNaN(temperature) || double.IsInfinity(temperature)) return null;
            double multiplier = 1.0 - Math.Max(0, Math.Min(100, loss)) / 100.0;
            var amounts = new int[input.Length];
            var active = new int[input.Length];
            int count = 0;
            long current = 0, added = 0;
            for (int i = 0; i < input.Length; i++)
            {
                if (input[i] < 0 || contents[i] < 0) return null;
                current += contents[i];
                amounts[i] = (int)Math.Round(input[i] * multiplier, MidpointRounding.AwayFromZero);
                added += amounts[i];
                if (amounts[i] > 0) active[count++] = i;
            }
            if (added == 0 || current + added > capacity) return null;
            var result = (int[])contents.Clone();
            var frames = new List<BlendFrame>(syncPen ? 4 : 1);
            int step = 0, lastSaved = 0, lastPurity = -1;
            bool mismatch = false;
            for (int round = 0; round < 10; round++)
                for (int n = 0; n < count; n++)
                {
                    int i = active[n], amount = amounts[i] / 10 + (round < amounts[i] % 10 ? 1 : 0);
                    if (amount == 0) continue;
                    temperature = (current * temperature + amount * 26d) / (current + amount);
                    current += amount;
                    result[i] += amount;
                    int purity = (int)(result[water] * 10000L / current);
                    mismatch |= purity != presumedPurity;
                    step++;
                    // The first callback establishes Pen's cache. The first change syncs
                    // the label, and the second guarantees the native mismatch side effects.
                    // After that, only the final purity can affect the resulting label/cache.
                    if (syncPen && frames.Count < 3 && purity != lastPurity)
                    {
                        frames.Add(new BlendFrame((int[])result.Clone(), temperature));
                        lastSaved = step;
                    }
                    lastPurity = purity;
                }
            // An intermediate purity mismatch can clear the strip test and alter feature
            // state, even if the final amount matches. Keep the real callbacks in that case.
            if ((!syncPen && !finalOnly && mismatch && lastPurity == presumedPurity)
                || double.IsNaN(temperature) || double.IsInfinity(temperature)) return null;
            if (lastSaved != step) frames.Add(new BlendFrame(result, temperature));
            return frames;
        }

        // Prepare every resulting amount before changing any game tags.
        internal static int[] Extract(string[] ids, int[] parts)
        {
            int plant = Array.IndexOf(ids, "plant_matter");
            int alcohol = Array.IndexOf(ids, "alcohol");
            if (plant < 0 || alcohol < 0 || parts[alcohol] <= 0) return null;
            var result = (int[])parts.Clone();
            bool changed = false;
            for (int i = 0; i < ids.Length; i++)
            {
                string output = Product(ids[i]);
                if (output == ids[i] || parts[i] <= 0) continue;
                int target = Array.IndexOf(ids, output);
                if (target < 0) return null;
                long extract = (long)result[target] + parts[i];
                long waste = (long)result[plant] + parts[i];
                if (extract > int.MaxValue || waste > int.MaxValue) return null;
                result[target] = (int)extract;
                result[plant] = (int)waste;
                result[i] = 0;
                changed = true;
            }
            long total = 0;
            foreach (int part in result) total += Math.Max(0, part);
            return changed && total <= int.MaxValue ? result : null;
        }
    }
}
