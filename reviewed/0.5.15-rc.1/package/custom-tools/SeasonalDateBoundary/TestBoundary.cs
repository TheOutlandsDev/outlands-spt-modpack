using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using SPTarkov.Server.Core.Extensions;
using Outlands.SeasonalDateBoundary;

class TestBoundary
{
    static void Main(string[] args)
    {
        var core = Path.GetFullPath(args[0]);
        AssemblyLoadContext.Default.Resolving += (_, name) => {
            var path = Path.Combine(core, name.Name + ".dll");
            return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
        };
        Run();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Run()
    {
        var end = new DateTime(2026, 12, 31, 23, 59, 59).AddTicks(9999999);
        if (end.DateIsBetweenTwoDates(1, 1, 12, 31)) throw new Exception("Expected the pinned native boundary bug.");
        var partial = new Dictionary<DateTime, bool>();
        for (var t = new DateTime(2026, 11, 4); t.Year == 2026; t = t.AddHours(1))
            partial[t] = t.DateIsBetweenTwoDates(11, 4, 12, 31);
        var patch = new FullYearDatePatch();
        patch.Enable();
        var checks = 0;
        try
        {
            if (!patch.IsActive) throw new Exception("Patch did not activate.");
            for (var t = new DateTime(2026, 1, 1); t.Year == 2026; t = t.AddHours(1))
            {
                if (!t.DateIsBetweenTwoDates(1, 1, 12, 31)) throw new Exception("Full-year range lost " + t);
                checks++;
            }
            foreach (var t in new[] { end, new DateTime(2026, 12, 31, 23, 59, 1), new DateTime(2027, 1, 1) })
            {
                if (!t.DateIsBetweenTwoDates(1, 1, 12, 31)) throw new Exception("Boundary lost " + t);
                checks++;
            }
            foreach (var (t, expected) in partial)
            {
                if (t.DateIsBetweenTwoDates(11, 4, 12, 31) != expected) throw new Exception("Partial range changed.");
                checks++;
            }
        }
        finally { patch.Disable(); }
        if (end.DateIsBetweenTwoDates(1, 1, 12, 31)) throw new Exception("Patch removal did not restore native behavior.");
        Console.WriteLine(checks + " native seasonal date checks passed, including the final tick of December 31 and patch removal.");
    }
}
