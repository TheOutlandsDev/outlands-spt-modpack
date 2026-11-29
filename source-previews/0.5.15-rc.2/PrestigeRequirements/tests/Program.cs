using Codex.PrestigeRequirements;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Utils.Json;

const string rubles = "5449016a4bdc2d6f028b456f";
const string stashId = "aaaaaaaaaaaaaaaaaaaaaaaa";
const string containerId = "bbbbbbbbbbbbbbbbbbbbbbbb";
const string equipmentId = "cccccccccccccccccccccccc";

var prestige = new Prestige
{
    Elements = Enumerable.Range(1, 6).Select(tier => new PrestigeElement
    {
        Id = $"tier-{tier}",
        Conditions =
        [
            new QuestCondition { Id = default, DynamicLocale = false, ConditionType = "Level", Value = 55 },
            new QuestCondition { Id = default, DynamicLocale = false, ConditionType = "Skill" },
            new QuestCondition { Id = default, DynamicLocale = false, ConditionType = "Quest" },
            new QuestCondition { Id = default, DynamicLocale = false, ConditionType = "HasItem", Target = new ListOrT<string>(["another-item"], null!) },
            new QuestCondition { Id = default, DynamicLocale = false, ConditionType = "HasItem", Target = new ListOrT<string>([rubles], null!) }
        ],
        Rewards = []
    }).ToList()
};

PrestigeRequirementTransformer.Configure(prestige);
int[] levels = [20, 30, 40, 40, 40, 40];
var ids = new HashSet<string>();
for (var index = 0; index < levels.Length; index++)
{
    var conditions = prestige.Elements[index].Conditions;
    var required = (index + 1) * 1_000_000_000L;
    Assert(conditions.Count == 2, $"Tier {index + 1} must have exactly two requirements.");
    Assert(conditions[0].ConditionType == "Level" && conditions[0].CompareMethod == ">=" &&
        conditions[0].Value == levels[index], $"Tier {index + 1} has the wrong level gate.");
    Assert(conditions[1].ConditionType == "HasItem" && conditions[1].CompareMethod == ">=" &&
        conditions[1].Value == required, $"Tier {index + 1} has the wrong cash gate.");
    Assert((long)(float)required == required, "Native client rounding must preserve the exact threshold.");
    Assert(conditions[1].Id.ToString() == $"67002511250000000000000{index + 1}" &&
        ids.Add(conditions[1].Id.ToString()), "Ruble conditions must have unique identities.");
}

var pmc = new PmcData
{
    Inventory = new BotBaseInventory
    {
        Stash = stashId,
        Items =
        [
            new Item { Id = stashId, Template = stashId },
            new Item { Id = containerId, Template = containerId, ParentId = stashId },
            Cash("dddddddddddddddddddddddd", stashId, 2_000_000_000),
            Cash("eeeeeeeeeeeeeeeeeeeeeeee", containerId, 2_000_000_000),
            Cash("ffffffffffffffffffffffff", containerId, 1_999_999_999),
            Cash("eeeeeeeeeeeeeeeeeeeeee00", equipmentId, 2_000_000_000),
            Cash("eeeeeeeeeeeeeeeeeeeeee01", stashId, -10),
            Cash("eeeeeeeeeeeeeeeeeeeeee02", stashId, 1.5)
        ]
    }
};
Assert(PrestigeEligibilityPatch.CountStashRubles(pmc) == 5_999_999_999L,
    "Stash counting must retain precision and include nested stacks only in the stash.");
pmc.Inventory.Items.Add(Cash("eeeeeeeeeeeeeeeeeeeeee03", stashId, 1));
Assert(PrestigeEligibilityPatch.CountStashRubles(pmc) == 6_000_000_000L,
    "Expected exactly six billion rubles.");
Console.WriteLine("PASS all six tiers, exact ruble boundaries, and nested stash counting.");

static Item Cash(string id, string parent, double count) => new()
{
    Id = id,
    Template = "5449016a4bdc2d6f028b456f",
    ParentId = parent,
    Upd = new Upd { StackObjectsCount = count }
};

static void Assert(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}
