using System.Threading;
using Fika.Headless;
using UnityEngine;

namespace Outlands.HeadlessRenderStability
{
    internal static class LifecycleGuard
    {
        private static long _missingRenderer, _missingMaterials;
        public static long MissingRendererSkips => Interlocked.Read(ref _missingRenderer);
        public static long MissingMaterialSkips => Interlocked.Read(ref _missingMaterials);

        internal static bool BeforeRenderQueue(RenderQueue __instance)
        {
            // The actual headless Unity instance and both live Fika options are
            // required on every call. A human client never enters this guard.
            if (FikaHeadlessPlugin.Instance == null ||
                FikaHeadlessPlugin.ShouldDestroyGraphics == null || !FikaHeadlessPlugin.ShouldDestroyGraphics.Value ||
                FikaHeadlessPlugin.DestroyRenderersOnSceneLoad == null || !FikaHeadlessPlugin.DestroyRenderersOnSceneLoad.Value)
                return true;
            // An unexpected null caller is not a renderer lifecycle condition.
            if (__instance == null) return true;
            var renderer = __instance.GetComponent<Renderer>();
            if (renderer == null)
            {
                Interlocked.Increment(ref _missingRenderer);
                return false;
            }
            var materials = renderer.sharedMaterials;
            if (materials == null)
            {
                Interlocked.Increment(ref _missingMaterials);
                return false;
            }
            foreach (var material in materials)
                // Unity equality also recognizes a destroyed native object.
                if (material == null)
                {
                    Interlocked.Increment(ref _missingMaterials);
                    return false;
                }
            // Do not replace the native loop, mutate shared arrays/materials,
            // create resources, catch errors, or change unrelated behavior.
            return true;
        }
    }
}
