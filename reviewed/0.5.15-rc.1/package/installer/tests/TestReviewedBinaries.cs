using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using SPTarkov.Server.Core.Models.Eft.Common;
using TraderBase = SPTarkov.Server.Core.Models.Eft.Common.Tables.TraderBase;

internal static class BinaryProbe
{
    private static string core = "";

    private static void Main(string[] args)
    {
        core = Path.GetFullPath(args[0]);
        AssemblyLoadContext.Default.Resolving += (_, name) =>
        {
            var path = Path.Combine(core, name.Name + ".dll");
            return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
        };
        Run(args);
    }

    private static Assembly Load(string path)
    {
        var context = new AssemblyLoadContext(Guid.NewGuid().ToString(), isCollectible: true);
        context.Resolving += (_, name) =>
        {
            var file = Path.Combine(core, name.Name + ".dll");
            return File.Exists(file) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(file) : null;
        };
        return context.LoadFromAssemblyPath(Path.GetFullPath(path));
    }

    private static BossLocationSpawn Wave(double time) => new BossLocationSpawn
    {
        BossName = "pmcUSEC", BossChance = 100, Time = time,
        BossEscortAmount = "0,1", IgnoreMaxBots = true
    };

    private static object Result(BossLocationSpawn wave) => new
    {
        chance = wave.BossChance, time = wave.Time, escorts = wave.BossEscortAmount,
        ignoreSharedBotCap = wave.IgnoreMaxBots
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static object Population(string dll, string config, string map = "bigmap")
    {
        var assembly = Load(dll);
        var service = assembly.GetType("Codex.AiPopulationTuning.AiPopulationTuningService", true)!;
        var tuningType = assembly.GetType("Codex.AiPopulationTuning.MapPopulationTuning", true)!;
        using var document = JsonDocument.Parse(File.ReadAllText(config));
        var tuning = JsonSerializer.Deserialize(document.RootElement.GetProperty("Maps").GetProperty(map).GetRawText(), tuningType)!;
        var method = service.GetMethod("TunePmcWaves", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;
        var opening = Wave(30);
        var late = Wave(300);
        method.Invoke(null, new object[] { new[] { opening, late }, tuning });
        return new { representativeOpening = Result(opening), representativeReinforcement = Result(late) };
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static object Calendar(string dll)
    {
        var assembly = Load(dll);
        var calendar = assembly.GetType("Outlands.LiveContent.ContentCalendar", true)!;
        var tuningType = assembly.GetType("Outlands.LiveContent.MapTuning", true)!;
        var tuning = Activator.CreateInstance(tuningType, new object[] { 0, 0, 0, 0, 1.0 })!;
        var method = calendar.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .Single(m => m.Name == "TunePmcWaves" && m.GetParameters().Length == 2 &&
                         m.GetParameters()[1].ParameterType == tuningType);
        var wave = Wave(300);
        method.Invoke(null, new object[] { new[] { wave }, tuning });
        return Result(wave);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static object Traders(string dll, string config)
    {
        var assembly = Load(dll);
        var service = assembly.GetType("Codex.OpenScavTransits.TraderAvailabilityService", true)!;
        var configType = assembly.GetType("Codex.OpenScavTransits.OpenScavTransitsConfig", true)!;
        var fullConfig = JsonSerializer.Deserialize(File.ReadAllText(config), configType)!;
        var traderConfig = configType.GetProperty("TraderAvailability")!.GetValue(fullConfig)!;
        var rules = (IDictionary)traderConfig.GetType().GetProperty("MapTraderRules")!.GetValue(traderConfig)!;
        var stateType = assembly.GetType("Codex.OpenScavTransits.TraderAvailabilityState", true)!;
        var ids = assembly.GetType("Codex.OpenScavTransits.TraderIds", true)!.GetFields()
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .ToDictionary(field => field.Name, field => (string)field.GetRawConstantValue()!);
        var traders = new List<TraderBase>();
        var idProperty = typeof(TraderBase).GetProperty("Id")!;
        foreach (var id in ids.Values)
        {
            var trader = new TraderBase();
            idProperty.SetValue(trader, Activator.CreateInstance(idProperty.PropertyType, new object[] { id }));
            traders.Add(trader);
        }
        var method = service.GetMethod("ResolveAvailableTraderIds",
            BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic)!;
        // The older resolver is an instance method with no instance-state reads.
        // Its constructor and all live profile/service operations remain unused.
        var target = method.IsStatic ? null : RuntimeHelpers.GetUninitializedObject(service);
        var withRef = 0;
        string[] customs = Array.Empty<string>();
        foreach (string map in rules.Keys)
        {
            var state = Activator.CreateInstance(stateType)!;
            stateType.GetProperty("CurrentLocation")!.SetValue(state, map);
            var parameters = method.IsStatic
                ? new object[] { traderConfig, state, ids.Values }
                : new object[] { fullConfig, state, traders };
            var allowed = ((IEnumerable<string>)method.Invoke(target, parameters)!).ToArray();
            if (allowed.Contains(ids["Ref"])) withRef++;
            if (map == "bigmap") customs = ids.Where(pair => allowed.Contains(pair.Value)).Select(pair => pair.Key).OrderBy(name => name).ToArray();
        }
        return new { configuredMapRules = rules.Count, rulesWithRefAvailable = withRef, customsTraderNames = customs };
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Run(string[] args)
    {
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            scope = "Isolated invocation of actual candidate and reference DLL methods; representative enabled PMC waves, not a raid simulation",
            candidatePopulation = Population(args[1], args[2]),
            referencePopulation = Population(args[3], args[4]),
            candidateGroundZero = Population(args[1], args[2], "sandbox"),
            referenceGroundZero = Population(args[3], args[4], "sandbox"),
            candidateCalendar = Calendar(args[5]), referenceCalendar = Calendar(args[6]),
            candidateTraders = Traders(args[7], args[8]), referenceTraders = Traders(args[9], args[10])
        }, new JsonSerializerOptions { WriteIndented = true }));
    }
}
