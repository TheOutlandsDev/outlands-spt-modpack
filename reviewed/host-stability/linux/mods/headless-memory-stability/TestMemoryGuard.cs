using System;
using Fika.Headless;
using Fika.Headless.Classes.GameMode;
using UnityEngine.Scripting;
using Outlands.HeadlessMemoryStability;

namespace UnityEngine
{
    public class Object
    {
        public bool Destroyed;
        public static bool operator ==(Object a, Object b) => (ReferenceEquals(a, null) || a.Destroyed) == (ReferenceEquals(b, null) || b.Destroyed) && ((ReferenceEquals(a, null) || a.Destroyed) || ReferenceEquals(a, b));
        public static bool operator !=(Object a, Object b) => !(a == b);
        public override bool Equals(object other) => ReferenceEquals(this, other);
        public override int GetHashCode() => base.GetHashCode();
    }
    public static class Time { public static float realtimeSinceStartup; }
}
namespace UnityEngine.Scripting
{
    public static class GarbageCollector
    {
        public enum Mode { Disabled, Enabled, Manual }
        public static Mode Current;
        public static int Reads, Writes;
        public static Mode GCMode { get { Reads++; return Current; } set { Writes++; Current = value; } }
    }
}
namespace Fika.Headless { public class FikaHeadlessPlugin : UnityEngine.Object { public static FikaHeadlessPlugin Instance; } }
namespace Fika.Headless.Classes.GameMode { public class HeadlessGame : UnityEngine.Object { } }
public class MemoryControllerClass { }
class TestMemoryGuard
{
    static int Checks;
    static void Require(bool pass, string message) { Checks++; if (!pass) throw new Exception(message); }
    static void Main()
    {
        int notices = 0;
        MemoryGuard.Notice = _ => notices++;
        var owner = new FikaHeadlessPlugin(); var other = new FikaHeadlessPlugin();
        for (int gate = 0; gate < 5; gate++)
        for (int mode = 0; mode < 3; mode++)
        {
            owner.Destroyed = false;
            FikaHeadlessPlugin.Instance = gate == 0 ? null : owner;
            if (gate == 1) owner.Destroyed = true;
            var callback = gate == 2 ? null : gate == 3 ? other : owner;
            GarbageCollector.Current = (GarbageCollector.Mode)mode; GarbageCollector.Reads = GarbageCollector.Writes = 0;
            MemoryGuard.AfterHeadlessUpdate(callback);
            bool active = gate == 4;
            Require(GarbageCollector.Current == (active && mode == 0 ? GarbageCollector.Mode.Enabled : (GarbageCollector.Mode)mode), "Incorrect owner/mode result");
            Require(GarbageCollector.Writes == (active && mode == 0 ? 1 : 0), "Repeated or unauthorized setter");
            Require(GarbageCollector.Reads == (active ? 1 : 0), "Inactive owner touched GC");
        }
        owner.Destroyed = false; FikaHeadlessPlugin.Instance = owner;
        GarbageCollector.Current = GarbageCollector.Mode.Disabled; GarbageCollector.Writes = 0;
        MemoryGuard.AfterMemoryCleanup(new HeadlessGame());
        Require(GarbageCollector.Current == GarbageCollector.Mode.Enabled && GarbageCollector.Writes == 1, "Raid setup disabled GC was not restored");
        for (int i = 0; i < 10000; i++) MemoryGuard.AfterHeadlessUpdate(owner);
        Require(GarbageCollector.Writes == 1, "Enabled mode was rewritten every frame");
        GarbageCollector.Current = GarbageCollector.Mode.Manual; MemoryGuard.AfterMemoryCleanup(new HeadlessGame());
        Require(GarbageCollector.Current == GarbageCollector.Mode.Manual, "Manual collector ownership was changed");
        GarbageCollector.Current = GarbageCollector.Mode.Disabled;
        for (int i = 0; i < 100; i++) { UnityEngine.Time.realtimeSinceStartup = i * 0.5f; GarbageCollector.Current = GarbageCollector.Mode.Disabled; MemoryGuard.AfterHeadlessUpdate(owner); }
        Require(notices == 1, "Transition logging exceeded once per minute");
        UnityEngine.Time.realtimeSinceStartup = 60; GarbageCollector.Current = GarbageCollector.Mode.Disabled; MemoryGuard.AfterHeadlessUpdate(owner);
        Require(notices == 2, "Next bounded transition was not reported");
        FikaHeadlessPlugin.Instance = null; GarbageCollector.Current = GarbageCollector.Mode.Disabled; MemoryGuard.AfterMemoryCleanup(new HeadlessGame());
        Require(GarbageCollector.Current == GarbageCollector.Mode.Disabled, "Human/no-headless cleanup changed GC");
        Require(NativeContract.Matches(NativeContract.GameHash, NativeContract.FikaHash, NativeContract.UpdateHash, NativeContract.CleanupHash, NativeContract.NativeSetterHash), "Reviewed frozen pins refused");
        var pins = new[] { NativeContract.GameHash, NativeContract.FikaHash, NativeContract.UpdateHash, NativeContract.CleanupHash, NativeContract.NativeSetterHash };
        for (int i = 0; i < pins.Length; i++)
        {
            var changed = (string[])pins.Clone(); changed[i] = "changed";
            Require(!NativeContract.Matches(changed[0], changed[1], changed[2], changed[3], changed[4]), "Changed frozen contract accepted");
        }
        Console.WriteLine("Production automatic-GC owner, mode, no-op and log-bound tests: " + Checks + " checks passed.");
    }
}
