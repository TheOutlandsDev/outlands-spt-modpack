using System;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Bootstrap;
using Fika.Headless;
using HarmonyLib;

namespace Outlands.HeadlessRenderStability
{
    [BepInPlugin("outlands.headless-render-stability", "Outlands Headless Render Stability", "1.0.4")]
    [BepInDependency("com.fika.headless", "1.4.13")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private Harmony _harmony;

        private void Awake()
        {
            Logger.LogInfo("Headless render guard initialization entered.");
            try { InitializeGuard(); }
            catch (Exception error)
            {
                Logger.LogError("Headless render guard initialization failed: " + error);
                enabled = false;
                throw;
            }
        }

        // Keep optional/native type resolution out of Awake's initial JIT so
        // an activation failure is explicitly reported by this plugin too.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private void InitializeGuard()
        {
            var method = NativeContract.Target();
            string refusal;
            PluginInfo headless;
            if (!Chainloader.PluginInfos.TryGetValue("com.fika.headless", out headless))
            {
                Logger.LogError("Headless render guard refused: registered Fika headless owner is unavailable; no patch installed.");
                enabled = false;
                return;
            }
            if (!NativeContract.Validate(typeof(RenderQueue).Assembly, typeof(FikaHeadlessPlugin).Assembly, method,
                BepInEx.Paths.ManagedPath, BepInEx.Paths.PluginPath, headless.Location, out refusal))
            {
                Logger.LogError("Headless render guard refused: " + refusal + "; no patch installed.");
                enabled = false;
                return;
            }
            _harmony = new Harmony("outlands.headless-render-stability");
            _harmony.Patch(method, prefix: new HarmonyMethod(typeof(LifecycleGuard), nameof(LifecycleGuard.BeforeRenderQueue)));
            Logger.LogInfo("Frozen RenderQueue lifecycle guard installed. Only missing presentation resources on graphics-stripped Fika headless are bypassed; native behavior is retained otherwise.");
        }

        private void OnDestroy()
        {
            if (_harmony != null) _harmony.UnpatchSelf();
        }
    }
}
