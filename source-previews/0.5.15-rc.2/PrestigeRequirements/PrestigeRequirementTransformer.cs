using SPTarkov.Server.Core.Models.Eft.Common.Tables;

namespace Codex.PrestigeRequirements;

public static class PrestigeRequirementTransformer
{
    public static void Configure(Prestige prestige)
    {
        if (prestige.Elements is not { Count: PrestigeRules.TierCount } tiers)
        {
            throw new InvalidOperationException("Expected the six Outlands prestige tiers.");
        }

        var gates = tiers.Select(element =>
        {
            var level = element.Conditions.Single(condition => condition.ConditionType == "Level");
            var rubles = element.Conditions.Single(condition =>
                condition.ConditionType == "HasItem" &&
                (condition.Target?.Item == PrestigeRules.Rubles ||
                 condition.Target?.List?.Contains(PrestigeRules.Rubles) == true));
            return (level, rubles);
        }).ToArray();

        for (var index = 0; index < tiers.Count; index++)
        {
            var tier = index + 1;
            var (level, rubles) = gates[index];
            level.Value = PrestigeRules.PmcLevel(tier);
            level.CompareMethod = ">=";
            rubles.Id = PrestigeRules.RubleConditionId(tier);
            rubles.Value = PrestigeRules.RubleBalance(tier);
            rubles.CompareMethod = ">=";
            tiers[index].Conditions = [level, rubles];
        }
    }
}
