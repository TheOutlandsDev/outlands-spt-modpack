namespace Codex.PrestigeRequirements
{
    internal static class PrestigeRules
    {
        public const string Rubles = "5449016a4bdc2d6f028b456f";
        public const int TierCount = 6;
        private const string RubleConditionPrefix = "67002511250000000000000";

        public static int PmcLevel(int tier) => tier == 1 ? 20 : tier == 2 ? 30 : 40;
        public static long RubleBalance(int tier) => tier * 1_000_000_000L;
        public static string RubleConditionId(int tier) => RubleConditionPrefix + tier;

    }
}
