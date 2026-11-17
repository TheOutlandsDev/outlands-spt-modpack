using System;
using System.Threading;
using Fika.Headless;
using Fika.Headless.Classes.GameMode;
using UnityEngine;
using UnityEngine.Scripting;

namespace Outlands.HeadlessMemoryStability
{
    internal static class MemoryGuard
    {
        internal static Action<string> Notice;
        private static long _restores;
        private static float _nextNotice = Single.NegativeInfinity;
        public static long AutomaticModeRestores => Interlocked.Read(ref _restores);

        internal static void AfterHeadlessUpdate(FikaHeadlessPlugin __instance)
        {
            var owner = FikaHeadlessPlugin.Instance;
            if (owner == null || __instance == null || !ReferenceEquals(owner, __instance)) return;
            RestoreAutomaticMode("headless update");
        }

        internal static void AfterMemoryCleanup(HeadlessGame __instance)
        {
            if (FikaHeadlessPlugin.Instance == null || __instance == null) return;
            RestoreAutomaticMode("headless raid setup");
        }

        private static void RestoreAutomaticMode(string reason)
        {
            // Preserve explicitly manual mode and avoid repeat setter calls.
            // This enables Unity's collector; it never requests a collection.
            if (GarbageCollector.GCMode != GarbageCollector.Mode.Disabled) return;
            GarbageCollector.GCMode = GarbageCollector.Mode.Enabled;
            var count = Interlocked.Increment(ref _restores);
            var now = Time.realtimeSinceStartup;
            if (Notice != null && now >= _nextNotice)
            {
                _nextNotice = now + 60;
                Notice("Restored automatic Unity GC after " + reason + "; transitions=" + count + ". No forced collection requested.");
            }
        }
    }
}
