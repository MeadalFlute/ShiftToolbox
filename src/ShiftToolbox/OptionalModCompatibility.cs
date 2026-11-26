namespace ShiftToolbox { internal static class OptionalModCompatibility {
 internal const string BrewingId = "vanilla.brewing.expansion";
 internal static bool IsRunning(string id) { foreach (var mod in ModLoader.Mods) if (mod.IsEnabled && mod.Manifest.ID == id) return true; return false; }
        internal static bool BrewingOwns(GameItem item)
        {
            if (item == null) return false;
            // Preserve marked products even if the expansion has been disabled.
            if (item.IsTag("VBE_STATE")) return true;
            if (!IsRunning(BrewingId)
                || !(item.IsTag("WINE_CONTAINER_TAG") || item.identifier == "water_jug")) return false;
            var contents = item.FindAllChildItems();
            if (contents != null)
                foreach (var child in contents)
                    if (child != null && (child.identifier == "nutrifruit" || child.identifier == "dream_cap"))
                        return true;
            return false;
        }

        internal static bool BrewingRecipeTarget(GameItem ingredient, GameItem container)
            => ToolboxIntegration.Active && ingredient != null && container != null
                && (ingredient.identifier == "nutrifruit" || ingredient.identifier == "dream_cap")
                && (container.identifier == "water_jug" || container.IsTag("WINE_CONTAINER_TAG"))
                && (container.IsTag("VBE_STATE") || IsRunning(BrewingId));

} }
