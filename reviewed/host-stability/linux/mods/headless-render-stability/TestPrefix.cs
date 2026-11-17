using System;
using Outlands.HeadlessRenderStability;
using Fika.Headless;
using UnityEngine;

// Managed test doubles exercise the production prefix itself. Native Unity
// destroyed-object equality and a real scene load remain acceptance checks.
namespace UnityEngine
{
    public class Object
    {
        public bool Destroyed;
        public static bool operator ==(Object a, Object b) => (ReferenceEquals(a, null) || a.Destroyed) == (ReferenceEquals(b, null) || b.Destroyed) &&
            ((ReferenceEquals(a, null) || a.Destroyed) || ReferenceEquals(a, b));
        public static bool operator !=(Object a, Object b) => !(a == b);
        public override bool Equals(object other) => ReferenceEquals(this, other);
        public override int GetHashCode() => base.GetHashCode();
    }
    public class Material : Object { public int Writes; }
    public class Renderer : Object
    {
        public Material[] Materials;
        public int Reads;
        public bool ThrowOnRead;
        public Material[] sharedMaterials { get { Reads++; if (ThrowOnRead) throw new InvalidOperationException("Unrelated resource failure"); return Materials; } }
    }
}
namespace Fika.Headless
{
    public class Entry { public bool Value; }
    public class FikaHeadlessPlugin : UnityEngine.Object
    {
        public static FikaHeadlessPlugin Instance;
        public static Entry ShouldDestroyGraphics;
        public static Entry DestroyRenderersOnSceneLoad;
    }
}
public class RenderQueue : UnityEngine.Object
{
    public Renderer Renderer;
    public int Reads;
    public T GetComponent<T>() where T : UnityEngine.Object { Reads++; return Renderer as T; }
}
class TestPrefix
{
    static int Checks;
    static void Require(bool pass, string message) { Checks++; if (!pass) throw new Exception(message); }
    static void Gate(bool host, bool graphics, bool renderers)
    {
        FikaHeadlessPlugin.Instance = host ? new FikaHeadlessPlugin() : null;
        FikaHeadlessPlugin.ShouldDestroyGraphics = new Entry { Value = graphics };
        FikaHeadlessPlugin.DestroyRenderersOnSceneLoad = new Entry { Value = renderers };
    }
    static void Main()
    {
        for (int gate = 0; gate < 8; gate++)
        for (int resources = 0; resources < 6; resources++)
        {
            Gate((gate & 1) != 0, (gate & 2) != 0, (gate & 4) != 0);
            var material = new Material();
            var renderer = new Renderer { Materials = new[] { material } };
            var queue = new RenderQueue { Renderer = renderer };
            if (resources == 0) queue.Renderer = null;
            if (resources == 1) renderer.Destroyed = true;
            if (resources == 2) renderer.Materials = null;
            if (resources == 3) renderer.Materials = new Material[] { null };
            if (resources == 4) material.Destroyed = true;
            var originalArray = renderer.Materials;
            bool run = LifecycleGuard.BeforeRenderQueue(queue);
            Require(run == (gate != 7 || resources == 5), "Incorrect gate/resource result");
            Require(queue.Reads == (gate == 7 ? 1 : 0), "Inactive guard touched Unity resources");
            Require(renderer.Reads == (gate == 7 && resources >= 2 ? 1 : 0), "Unexpected material read");
            Require(ReferenceEquals(originalArray, renderer.Materials) && material.Writes == 0, "Guard changed presentation resources");
        }
        Gate(true, true, true);
        Require(LifecycleGuard.BeforeRenderQueue(null), "Unexpected null caller was hidden");
        var empty = new RenderQueue { Renderer = new Renderer { Materials = new Material[0] } };
        Require(LifecycleGuard.BeforeRenderQueue(empty), "Valid empty native loop was replaced");
        FikaHeadlessPlugin.Instance.Destroyed = true;
        Require(LifecycleGuard.BeforeRenderQueue(new RenderQueue()), "Destroyed headless instance activated guard");
        Gate(true, true, true); FikaHeadlessPlugin.ShouldDestroyGraphics = null;
        Require(LifecycleGuard.BeforeRenderQueue(new RenderQueue()), "Missing graphics config activated guard");
        Gate(true, true, true); FikaHeadlessPlugin.DestroyRenderersOnSceneLoad = null;
        Require(LifecycleGuard.BeforeRenderQueue(new RenderQueue()), "Missing renderer config activated guard");
        Require(NativePins.Matches(NativePins.Game, NativePins.Fika, NativePins.Method), "Reviewed contract rejected");
        Require(!NativePins.Matches("changed", NativePins.Fika, NativePins.Method), "Changed game accepted");
        Require(!NativePins.Matches(NativePins.Game, "changed", NativePins.Method), "Changed Fika accepted");
        Require(!NativePins.Matches(NativePins.Game, NativePins.Fika, "changed"), "Changed IL accepted");
        Require(LifecycleGuard.MissingRendererSkips == 2 && LifecycleGuard.MissingMaterialSkips == 3, "Skip counters do not describe actual refusal paths");
        Gate(true, true, true);
        var validMaterials = new[] { new Material(), new Material() };
        var validQueue = new RenderQueue { Renderer = new Renderer { Materials = validMaterials } };
        Require(LifecycleGuard.BeforeRenderQueue(validQueue), "Valid multi-material native loop was replaced");
        var mixedMaterials = new[] { new Material(), null, new Material() };
        var mixedQueue = new RenderQueue { Renderer = new Renderer { Materials = mixedMaterials } };
        Require(!LifecycleGuard.BeforeRenderQueue(mixedQueue), "Mixed missing material entered the native dereference");
        Require(mixedMaterials[0] != null && mixedMaterials[1] == null && mixedMaterials[2] != null && ReferenceEquals(mixedMaterials, mixedQueue.Renderer.Materials), "Mixed material array was edited");
        var throwingQueue = new RenderQueue { Renderer = new Renderer { ThrowOnRead = true } };
        bool propagated = false;
        try { LifecycleGuard.BeforeRenderQueue(throwingQueue); }
        catch (InvalidOperationException e) { propagated = e.Message == "Unrelated resource failure"; }
        Require(propagated, "Unrelated resource exception was swallowed");
        Console.WriteLine("Production prefix and frozen-pin refusal tests: " + Checks + " checks passed.");
    }
}
