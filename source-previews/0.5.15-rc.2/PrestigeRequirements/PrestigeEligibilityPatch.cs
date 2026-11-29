using System.Reflection;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.Callbacks;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.Extensions;
using SPTarkov.Server.Core.Helpers;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Prestige;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Utils;

namespace Codex.PrestigeRequirements;

public sealed class PrestigeEligibilityPatch : AbstractPatch
{
    private static PrestigeEligibilityPatch? _active;
    private readonly ProfileHelper _profiles;
    private readonly PrestigeController _controller;
    private readonly HttpResponseUtil _responses;

    public PrestigeEligibilityPatch(ProfileHelper profiles, PrestigeController controller, HttpResponseUtil responses)
    {
        _profiles = profiles;
        _controller = controller;
        _responses = responses;
        _active = this;
    }

    protected override MethodBase GetTargetMethod() =>
        typeof(PrestigeCallbacks).GetMethod(
            nameof(PrestigeCallbacks.ObtainPrestige),
            [typeof(string), typeof(ObtainPrestigeRequestList), typeof(MongoId)])!;

    [PatchPrefix]
    public static bool Prefix(ObtainPrestigeRequestList __1, MongoId __2, ref ValueTask<string> __result)
    {
        __result = _active!.Obtain(__2, __1);
        return false;
    }

    private ValueTask<string> Obtain(MongoId session, ObtainPrestigeRequestList request)
    {
        if (!_profiles.GetProfiles().TryGetValue(session, out var profile))
        {
            return Reject("Your PMC profile could not be loaded. Reconnect and try again.");
        }

        lock (profile)
        {
            if (profile.ProfileInfo is not { } profileInfo || profile.SptData is not { } sptData)
            {
                return Reject("Your PMC profile could not be loaded. Reconnect and try again.");
            }
            if (profileInfo.IsWiped == true || sptData.PendingPrestige is not null)
            {
                return Reject("Your prestige reset is already pending. Reopen the launcher to continue.");
            }
            var pmc = profile.CharacterData?.PmcData;
            if (pmc?.Info is null)
            {
                return Reject("Your PMC profile could not be loaded. Reconnect and try again.");
            }

            var currentTier = pmc.Info.PrestigeLevel ?? 0;
            if (currentTier < 0 || currentTier >= PrestigeRules.TierCount)
            {
                return Reject("There is no further prestige tier available.");
            }

            var tier = currentTier + 1;
            var requiredLevel = PrestigeRules.PmcLevel(tier);
            var requiredRubles = PrestigeRules.RubleBalance(tier);
            if (pmc.Info.Level.GetValueOrDefault() < requiredLevel || CountStashRubles(pmc) < requiredRubles)
            {
                return Reject($"Prestige {tier} requires PMC level {requiredLevel} and {requiredRubles:N0} rubles in your stash.");
            }

            // The native controller records the pending reset before its first await.
            return Complete(_controller.ObtainPrestige(session, request));
        }
    }

    public static long CountStashRubles(PmcData pmc)
    {
        if (pmc.Inventory is not { Stash: { } stash, Items: { } items })
        {
            return 0;
        }

        long total = 0;
        foreach (var item in items.GetItemWithChildren(stash))
        {
            if (item.Template != PrestigeRules.Rubles)
            {
                continue;
            }

            var count = item.Upd?.StackObjectsCount ?? 1d;
            if (count is >= 1 and <= int.MaxValue && count == Math.Truncate(count))
            {
                total += (long)count;
            }
        }
        return total;
    }

    private ValueTask<string> Reject(string message) =>
        new(_responses.GetBody<object?>(null, BackendErrorCodes.UnknownError, message));

    private async ValueTask<string> Complete(Task pending)
    {
        await pending;
        return _responses.NullResponse();
    }
}
