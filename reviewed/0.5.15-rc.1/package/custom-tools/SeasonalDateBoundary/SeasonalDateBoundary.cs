using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.Extensions;
using SPTarkov.Server.Core.Models.External;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Utils;

namespace Outlands.SeasonalDateBoundary;

public record ModMetadata : AbstractModMetadata
{
    public override string ModGuid { get; init; } = "outlands.seasonal-date-boundary";
    public override string Name { get; init; } = "Outlands Seasonal Date Boundary";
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
public sealed class SeasonalDateBoundaryLoader(ISptLogger<SeasonalDateBoundaryLoader> logger) : IPreSptLoadModAsync
{
    public Task PreSptLoadAsync()
    {
        var patch = new FullYearDatePatch();
        patch.Enable();
        if (!patch.IsActive) throw new InvalidOperationException("Seasonal date boundary hook did not activate.");
        logger.Success("[Outlands.SeasonalDateBoundary] Full-year seasonal ranges include the complete final day.");
        return Task.CompletedTask;
    }
}

public sealed class FullYearDatePatch : AbstractPatch
{
    protected override MethodBase GetTargetMethod() => typeof(DateTimeExtensions).GetMethod(
        nameof(DateTimeExtensions.DateIsBetweenTwoDates),
        new[] { typeof(DateTime), typeof(int), typeof(int), typeof(int), typeof(int) })
        ?? throw new MissingMethodException("Pinned SPT seasonal date method was not found.");

    // SPT 4.0.13 constructs the upper bound at 23:59:00. Only normalize
    // December 31 for an explicitly full-year range; all other inputs retain
    // their native behavior. This neither enables events nor changes the clock.
    [PatchPrefix]
    public static void Prefix(ref DateTime dateToCheck, int startMonth, int startDay, int endMonth, int endDay)
    {
        if (startMonth == 1 && startDay == 1 && endMonth == 12 && endDay == 31 &&
            dateToCheck.Month == 12 && dateToCheck.Day == 31)
            dateToCheck = dateToCheck.Date;
    }
}
