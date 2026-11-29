using System;
using HarmonyLib;
using EFT.InventoryLogic;
using EFT.Quests;

namespace Outlands.RemoteQuests
{
    internal static class PrestigeBalancePatches
    {
        private const string RubleConditionPrefix = "67002511250000000000000";
        private const string RubleTemplateId = "5449016a4bdc2d6f028b456f";

        internal static void Install(Harmony harmony)
        {
            var original = AccessTools.Method(typeof(ConditionProgressChecker),
                nameof(ConditionProgressChecker.SetCurrentValueGetter));
            var prefix = AccessTools.Method(typeof(PrestigeBalancePatches), nameof(SetBalanceGetter));
            harmony.Patch(original, prefix: new HarmonyMethod(prefix));
        }

        private static void SetBalanceGetter(ConditionProgressChecker __instance,
            ref Func<ConditionProgressChecker, double> __0)
        {
            if (!(__instance.Condition is ConditionHasItem condition) ||
                condition.target == null || condition.target.Length != 1 ||
                condition.target[0] != RubleTemplateId)
            {
                return;
            }

            var id = condition.id.ToString();
            if (id.Length != 24 || !id.StartsWith(RubleConditionPrefix, StringComparison.Ordinal) ||
                id[23] < '1' || id[23] > '6')
            {
                return;
            }

            // The native find-item getter captures its quest and inventory controller.
            var closure = __0?.Target;
            var controller = FieldValue(closure, "gclass4023_0");
            var inventoryController = FieldValue(controller, "InventoryController_0") as InventoryController;
            __0 = _ => CountRubles(inventoryController?.Inventory?.Stash);
        }

        private static object FieldValue(object instance, string name) =>
            instance == null ? null : AccessTools.Field(instance.GetType(), name)?.GetValue(instance);

        private static long CountRubles(Item item)
        {
            if (item == null)
            {
                return 0;
            }

            if (item.StringTemplateId == RubleTemplateId)
            {
                return Math.Max(0, item.StackObjectsCount);
            }

            long total = 0;
            if (item is CompoundItem compound)
            {
                foreach (var container in compound.Containers)
                {
                    foreach (var child in container.Items)
                    {
                        total += CountRubles(child);
                    }
                }
            }
            return total;
        }
    }
}
