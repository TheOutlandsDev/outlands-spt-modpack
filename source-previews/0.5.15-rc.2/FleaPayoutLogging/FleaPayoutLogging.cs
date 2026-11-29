using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Security.Cryptography;
using System.Threading.Tasks;
using HarmonyLib;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Helpers;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.ItemEvent;
using SPTarkov.Server.Core.Models.Eft.Ragfair;
using SPTarkov.Server.Core.Models.External;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Utils;

namespace Outlands.FleaPayoutLogging;

public record ModMetadata : AbstractModMetadata
{
    public override string ModGuid { get; init; } = "outlands.flea-payout-logging";
    public override string Name { get; init; } = "Outlands Flea Payout Logging";
    public override string Author { get; init; } = "TheOutlandsDev";
    public override List<string>? Contributors { get; init; }
    public override SemanticVersioning.Version Version { get; init; } = new(1, 0, 0);
    public override SemanticVersioning.Range SptVersion { get; init; } = new("=4.0.13");
    public override List<string>? Incompatibilities { get; init; }
    public override Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public override string? Url { get; init; }
    public override bool? IsBundleMod { get; init; } = false;
    public override string License { get; init; } = "MIT";
}

[Injectable]
public sealed class PayoutLoggingLoader(ISptLogger<PayoutLoggingLoader> logger) : IPreSptLoadModAsync
{
    public Task PreSptLoadAsync()
    {
        if (PayoutObserver.Enable(message => logger.Info(message)))
            logger.Info("[Outlands.FleaPayout] observer_active");
        else
            logger.Warning("[Outlands.FleaPayout] observer_unavailable: unsupported SPT contract or patch registration failed");
        return Task.CompletedTask;
    }
}

public static class PayoutObserver
{
    private const string CoreHash = "80ffc1ea8ffc8ed5fe117db5bdcf8df7b645a902b40d2a906c7a1d762afcb4c0";
    private const string Owner = "outlands.flea-payout-logging.1";
    private static readonly MethodInfo Complete = typeof(RagfairOfferHelper).GetMethod("CompleteOffer",
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null,
        [typeof(MongoId), typeof(RagfairOffer), typeof(int)], null)!;
    private static readonly MethodInfo Observe = typeof(PayoutObserver).GetMethod(nameof(CompleteAndObserve))!;
    private static readonly MethodInfo RewriteMethod = typeof(PayoutObserver).GetMethod(nameof(Rewrite))!;
    private static Action<string>? write;

    public static bool Enable(Action<string> sink)
    {
        var harmony = new Harmony(Owner);
        var target = typeof(RagfairOfferHelper).GetMethod(nameof(RagfairOfferHelper.ProcessOffersOnProfile), [typeof(MongoId)]);
        try
        {
            var core = typeof(RagfairOfferHelper).Assembly;
            using var assemblyFile = File.OpenRead(core.Location);
            if (target == null || Complete == null || !Convert.ToHexString(SHA256.HashData(assemblyFile))
                .Equals(CoreHash, StringComparison.OrdinalIgnoreCase))
                return false;

            var original = target.GetMethodBody();
            if (original == null || original.LocalVariables.Count <= 4 || original.LocalVariables[4].LocalType != typeof(SellResult))
                return false;

            nativeComplete = Complete.CreateDelegate<Func<RagfairOfferHelper, MongoId, RagfairOffer, int, ItemEventRouterResponse>>();
            write = sink;
            harmony.Patch(target, transpiler: new HarmonyMethod(RewriteMethod));
            if (Harmony.GetPatchInfo(target)?.Transpilers.Any(patch => patch.owner == Owner) == true)
                return true;
        }
        catch (Exception)
        {
            if (target != null && Harmony.GetPatchInfo(target)?.Transpilers.Any(patch => patch.owner == Owner) == true)
                harmony.Unpatch(target, RewriteMethod);
        }
        write = null;
        return false;
    }

    private static Func<RagfairOfferHelper, MongoId, RagfairOffer, int, ItemEventRouterResponse>? nativeComplete;

    public static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        var matches = code.Select((instruction, index) => (instruction, index))
            .Where(pair => pair.instruction.opcode == OpCodes.Call && Equals(pair.instruction.operand, Complete))
            .Select(pair => pair.index).ToArray();
        if (matches.Length != 1 || code[matches[0]].labels.Count != 0 || code[matches[0]].blocks.Count != 0)
            throw new NotSupportedException("Expected one unbranched native sale completion call.");

        // The pinned method has just removed this exact SellResult from the offer.
        code[matches[0]] = new CodeInstruction(OpCodes.Ldloc_S, (byte)4);
        code.Insert(matches[0] + 1, new CodeInstruction(OpCodes.Call, Observe));
        return code;
    }

    public static ItemEventRouterResponse CompleteAndObserve(RagfairOfferHelper helper, MongoId owner,
        RagfairOffer offer, int amount, SellResult scheduled)
    {
        var result = nativeComplete!(helper, owner, offer, amount);
        try
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            write?.Invoke(FormatEvent(offer.StartTime, scheduled.SellTime, now));
        }
        catch (Exception)
        {
            // A diagnostics failure cannot propagate after the native payout committed.
        }
        return result;
    }

    public static string FormatEvent(long? listed, long? due, long queued)
    {
        static string Delta(long? start, long? end) => start is > 0 && end >= start
            ? (end.Value - start.Value).ToString(System.Globalization.CultureInfo.InvariantCulture) : "unknown";
        return $"[Outlands.FleaPayout] payout_queued schedule_s={Delta(listed, due)} queue_lag_s={Delta(due, queued)}";
    }
}
