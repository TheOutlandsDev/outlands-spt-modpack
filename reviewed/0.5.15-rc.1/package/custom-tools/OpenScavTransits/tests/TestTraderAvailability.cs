using System;
using System.Linq;
using System.IO;
using System.Text.Json;
using System.Reflection;
using System.Runtime.Loader;
using System.Runtime.CompilerServices;
using Codex.OpenScavTransits;

internal static class TestTraderAvailability
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static void Main(string[] args)
    {
        if (args.Length != 2) throw new Exception("Expected config path and SPT root");
        var core = Path.GetFullPath(Path.Combine(args[1], "SPT"));
        AssemblyLoadContext.Default.Resolving += (_, name) => {
            var path = Path.Combine(core, name.Name + ".dll");
            return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
        };
        Run(args[0]);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Run(string configPath)
    {
        var config = JsonSerializer.Deserialize<OpenScavTransitsConfig>(
            File.ReadAllText(configPath), OpenScavTransitsConfig.JsonOptions)?.TraderAvailability
            ?? throw new Exception("Invalid staged trader config");
        var known = new[] { TraderIds.Fence, TraderIds.Ref, TraderIds.Prapor,
            TraderIds.Skier, TraderIds.Mechanic, TraderIds.Therapist, TraderIds.Peacekeeper,
            TraderIds.Ragman, TraderIds.Jaeger };

        foreach (var (map, mapTraders) in config.MapTraderRules)
        {
            var allowed = TraderAvailabilityService.ResolveAvailableTraderIds(
                config, new TraderAvailabilityState { CurrentLocation = map }, known);
            Check(allowed.Contains(TraderIds.Fence) && allowed.Contains(TraderIds.Ref),
                $"Fence and Ref must be available on {map}");
            Check(allowed.SetEquals(mapTraders.Concat(new[] { TraderIds.Fence, TraderIds.Ref })),
                $"Expected the configured map traders in addition to Fence and Ref on {map}");
        }

        var customs = TraderAvailabilityService.ResolveAvailableTraderIds(
            config, new TraderAvailabilityState { CurrentLocation = "bigmap" }, known);
        Check(customs.Contains(TraderIds.Skier) && customs.Contains(TraderIds.Prapor),
            "Customs map traders changed");

        config.RotationMode = "random";
        var random = TraderAvailabilityService.ResolveAvailableTraderIds(
            config, new TraderAvailabilityState { CurrentLocation = "bigmap", RaidCounter = 23 }, known);
        Check(random.Contains(TraderIds.Fence) && random.Contains(TraderIds.Ref) && random.Count == 4,
            "Ref must remain globally available in random mode");
        config.RotationMode = "map";

        var withoutRef = TraderAvailabilityService.ResolveAvailableTraderIds(
            config, new TraderAvailabilityState { CurrentLocation = "bigmap" },
            known.Where(id => id != TraderIds.Ref));
        Check(withoutRef.SetEquals(new[] { TraderIds.Fence, TraderIds.Skier, TraderIds.Prapor }),
            "A missing Ref must not consume a map trader slot");

        config.ExtraTraderCount = 0;
        var globalOnly = TraderAvailabilityService.ResolveAvailableTraderIds(
            config, new TraderAvailabilityState { CurrentLocation = "bigmap" }, known);
        Check(globalOnly.SetEquals(new[] { TraderIds.Fence, TraderIds.Ref }),
            "Zero map traders must retain only the always-available traders");

        Console.WriteLine("Trader availability checks passed");
    }
}
