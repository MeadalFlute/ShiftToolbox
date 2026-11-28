using System;
using HarmonyLib;

namespace ShiftToolbox
{
    [HarmonyPatch(typeof(PhoneUIManager), nameof(PhoneUIManager.StartPhoneDialog))]
    internal static class OutgoingPhoneCallScope
    {
        [ThreadStatic] private static bool _active;
        internal static bool Active => _active;

        [HarmonyPrefix]
        private static void Prefix(out bool __state) { __state = _active; _active = true; }

        [HarmonyFinalizer]
        private static void Finalizer(bool __state) => _active = __state;
    }

    [HarmonyPatch(typeof(DialoguePhoneUIManager), nameof(DialoguePhoneUIManager.StartDialogue))]
    internal static class PhoneGreetingSkip
    {
        internal readonly struct Opening
        {
            internal readonly Dialogue Line;
            internal readonly bool OrderWindow;
            internal Opening(Dialogue line, bool orderWindow = false) { Line = line; OrderWindow = orderWindow; }
        }

        private static Dialogue FindOpeningMenu(Dialogue opening, int choiceSlots, out int steps)
        {
            // Use the first native choice, including disabled options and quick dial's menu at the root.
            // Leave the full opening intact if jumping would bypass a script or an important line.
            var line = opening;
            for (steps = 0; steps <= 32 && line != null; steps++, line = line.nextDialogue)
            {
                if (line.choices == null || line.isDummyChoiceDialogue || line.priority >= Dialogue.IMPORTANT_PRIORITY
                    || line.startAction != null || line.endAction != null) return null;
                if (line.choices.Count != 0) return CanShowMenu(line, choiceSlots) ? line : null;
            }
            return null;
        }

        private static bool CanShowMenu(Dialogue line, int choiceSlots)
        {
            if (line.choices == null || line.choices.Count == 0 || line.choices.Count > choiceSlots) return false;
            foreach (var choice in line.choices)
                if (choice.Item2 == null) return false;
            return true;
        }

        internal static bool OpensOrderWindow(StorePhoneClient client, Dialogue opening)
        {
            // These services use one line's native end action to open the order menu instead of phone choices.
            return (client?.dialogFuncId == "Commissary" || client?.dialogFuncId == "cp.coffee.order")
                && opening != null && opening.choices?.Count == 0 && opening.nextDialogue == null
                && !opening.isDummyChoiceDialogue && opening.priority < Dialogue.IMPORTANT_PRIORITY
                && opening.startAction == null && opening.endAction != null;
        }

        internal static Opening SelectOpening(ref Dialogue dialogue, StorePhoneClient client, int choiceSlots)
        {
            var menu = FindOpeningMenu(dialogue, choiceSlots, out int steps);
            if (menu != null)
            {
                EventLog.Debug($"[Skip] phone: {client?.dialogFuncId} selected native menu after {steps} greeting line(s)");
                dialogue = menu;
                return new Opening(menu);
            }
            if (OpensOrderWindow(client, dialogue))
            {
                EventLog.Debug($"[Skip] phone: {client.dialogFuncId} selected native order window");
                return new Opening(dialogue, orderWindow: true);
            }
            EventLog.Debug($"[Skip] phone: {client?.dialogFuncId} has no supported opening menu");
            return default;
        }

        [HarmonyPrefix]
        private static void Prefix(DialoguePhoneUIManager __instance, ref Dialogue dialogue, out Opening __state)
        {
            __state = default;
            if (!OutgoingPhoneCallScope.Active || Plugin.CfgSkipCustomerDialogue?.Value != true) return;
            if (ToolboxIntegration.Busy)
            {
                EventLog.Debug("[Skip] phone: paused for load or peer action");
                return;
            }
            var store = Plugin.Store();
            if (store == null || store.isHandlingShootout || store.isClientBeingArrested) return;
            __state = SelectOpening(ref dialogue, PhoneUIManager.Instance?.currentPhoneClient,
                __instance.dialogChoiceBubbles?.Count ?? 0);
        }

        [HarmonyPostfix]
        private static void Postfix(DialoguePhoneUIManager __instance, Opening __state)
        {
            if (__state.Line == null) return;
            CompleteOpening(__state, () => __instance.currentDialog, DialogueSkip.DismissHint, __instance.OnAdvancePressed,
                __instance.StopAllTrackedDialogueCoroutines, __instance.DisplayChoice, __instance.EndConversation,
                () => __instance.dialogChoiceBubbles?.Count ?? 0);
        }

        internal static void CompleteOpening(Opening opening, Func<Dialogue> current, Action dismissHint, Action finishTyping,
            Action cancelDelayedFlow, Action displayChoices, Action endConversation, Func<int> choiceSlots)
        {
            var line = opening.Line;
            if (line == null || !ReferenceEquals(current(), line)) return;
            dismissHint();
            // Finish the prompt's typewriter. Its completion callback runs synchronously when skipped.
            finishTyping();
            if (!ReferenceEquals(current(), line)) return;
            if (opening.OrderWindow)
            {
                // Use the native finish sequence without depending on the manual-advance state.
                // ExecuteEndAction also guards against the callback the game may have queued while typing.
                if (!line.isEndActionExecuted)
                {
                    endConversation();
                    line.ExecuteEndAction();
                    EventLog.Debug("[Skip] phone: opened native order window immediately");
                }
                return;
            }
            // Replace the delayed native menu timer before showing the buttons, so it cannot fire after a selection.
            if (!CanShowMenu(line, choiceSlots())) return;
            cancelDelayedFlow();
            displayChoices();
            EventLog.Debug("[Skip] phone: opened native choice menu immediately");
        }
    }
}
