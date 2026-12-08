using System;
using System.Collections.Generic;

namespace ShiftToolbox
{
    internal static class GroupBlendPrefix
    {
        // Inspect candidates in order using the projected liquid state. The first
        // admitted item that cannot be staged remains for native processing.
        internal static List<T> Plan<T>(IReadOnlyList<T> items, ref int index, ref ChemistryRules.BlendFrame state,
            ref string signature, Func<T, ChemistryRules.BlendFrame, string, (int[] Input, string Product)> admit,
            Func<T, ChemistryRules.BlendFrame, int[], ChemistryRules.BlendFrame?> project)
        {
            var staged = new List<T>();
            for (; index < items.Count; index++)
            {
                var item = items[index];
                var (input, product) = admit(item, state, signature);
                if (input == null) continue;
                var after = project(item, state, input);
                if (!after.HasValue) break;
                bool hasSuccessor = false;
                for (int i = index + 1; i < items.Count && !hasSuccessor; i++)
                    hasSuccessor = admit(items[i], after.Value, product).Input != null;
                if (!hasSuccessor) break;
                state = after.Value;
                signature = product;
                staged.Add(item);
            }
            return staged;
        }
    }

    internal sealed class BlendBatchPlan<T> where T : class
    {
        private sealed class MachinePlan
        {
            internal string Product;
            internal readonly Dictionary<T, long> Inputs = new();
        }
        private readonly Dictionary<T, MachinePlan> _machines = new();

        internal bool Reserve(T machine, T input, string product, long output, long capacity,
            long contents, long residentOutput, Predicate<T> isResident)
        {
            _machines.TryGetValue(machine, out var plan);
            if (plan != null && plan.Product != product) return false;
            long reserved = residentOutput;
            if (plan != null)
                foreach (var pair in plan.Inputs)
                    if (!ReferenceEquals(pair.Key, input) && !isResident(pair.Key)) reserved += pair.Value;
            if (output <= 0 || contents + reserved + output > capacity) return false;
            if (plan == null) _machines.Add(machine, plan = new MachinePlan { Product = product });
            plan.Inputs[input] = output;
            return true;
        }

        // Completed transfers are visible in the bottle or still occupy real grid
        // cells (including the native tail). Keep only the product lock.
        internal void BatchBoundary()
        {
            foreach (var plan in _machines.Values) plan.Inputs.Clear();
        }
        internal void Clear() => _machines.Clear();
    }
}
