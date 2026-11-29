using System;
using EFT.InventoryLogic;
using EFT.Quests;
using HarmonyLib;
using Outlands.RemoteQuests;

internal static class TestPrestigeBalance
{
    private const string Rubles = "5449016a4bdc2d6f028b456f";

    public static void Main()
    {
        PrestigeBalancePatches.Install(new Harmony("outlands.prestige-balance.test"));
        var nested = new TestItemContainer { Items = { Cash(2_000_000_000), Cash(1_999_999_999) } };
        var root = new TestItemContainer
        {
            Items = { Cash(2_000_000_000), new CompoundItem { Containers = { nested } } }
        };
        var closure = new ClientConditionClosure
        {
            gclass4023_0 = new ClientQuestController
            {
                InventoryController_0 = new InventoryController
                {
                    Inventory = new Inventory { Stash = new CompoundItem { Containers = { root } } }
                }
            }
        };
        var prestige = new ConditionProgressChecker
        {
            Condition = new ConditionHasItem { id = "670025112500000000000006", target = new[] { Rubles } }
        };
        prestige.SetCurrentValueGetter(closure.GetCount);
        Check(prestige.CurrentValue == 5_999_999_999d, "Expected exact nested stash total.");
        nested.Items.Add(Cash(1));
        Check(prestige.CurrentValue == 6_000_000_000d, "Expected exact updated total.");

        var quest = new ConditionProgressChecker
        {
            Condition = new ConditionHasItem { id = "aaaaaaaaaaaaaaaaaaaaaaaa", target = new[] { Rubles } }
        };
        quest.SetCurrentValueGetter(closure.GetCount);
        Check(quest.CurrentValue == 10d, "Normal quests must retain the native getter.");
        Console.WriteLine("PASS prestige getter takes exact 64-bit stash totals and preserves normal quest counts.");
    }

    private static Item Cash(int count) => new Item { StringTemplateId = Rubles, StackObjectsCount = count };

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class ClientConditionClosure
    {
        public ClientQuestController gclass4023_0;
        public double GetCount(ConditionProgressChecker _) => 10;
    }

    private sealed class ClientQuestController
    {
        public InventoryController InventoryController_0;
    }
}
