using System;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine.Scripting;

namespace Outlands.HeadlessMemoryStability
{
    [BepInPlugin("outlands.headless-memory-stability", "Outlands Headless Memory Stability", "1.0.1")]
    [BepInDependency("com.fika.headless", "1.4.13")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private Harmony _harmony;
        private void Awake()
        {
            Logger.LogInfo("Headless memory guard initialization entered.");
            try { InitializeGuard(); }
            catch (Exception error)
            {
                if (_harmony != null) _harmony.UnpatchSelf();
                MemoryGuard.Notice = null;
                Logger.LogError("Headless memory guard initialization failed: " + error);
                enabled = false;
                throw;
            }
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private void InitializeGuard()
        {
            PluginInfo headless;
            if (!Chainloader.PluginInfos.TryGetValue("com.fika.headless", out headless))
            { Logger.LogError("Headless memory guard refused: registered headless owner missing; no patch installed."); enabled = false; return; }
            string refusal;
            if (!NativeContract.Validate(BepInEx.Paths.ManagedPath, BepInEx.Paths.PluginPath, headless.Location, out refusal))
            { Logger.LogError("Headless memory guard refused: " + refusal + "; no patch installed."); enabled = false; return; }
            MemoryGuard.Notice = message => Logger.LogInfo(message);
            _harmony = new Harmony("outlands.headless-memory-stability");
            _harmony.Patch(NativeContract.Update(), postfix: new HarmonyMethod(typeof(MemoryGuard), nameof(MemoryGuard.AfterHeadlessUpdate)));
            _harmony.Patch(NativeContract.Cleanup(), postfix: new HarmonyMethod(typeof(MemoryGuard), nameof(MemoryGuard.AfterMemoryCleanup)));
            Logger.LogInfo("Frozen headless automatic GC guard installed. Current mode=" + GarbageCollector.GCMode + ". Disabled mode is restored only for the actual headless owner; manual mode and native cleanup remain intact.");
        }
        private void OnDestroy()
        {
            if (_harmony != null) _harmony.UnpatchSelf();
            MemoryGuard.Notice = null;
        }
    }
}
