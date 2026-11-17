using System;
using System.IO;
using System.Reflection;

namespace Outlands.HeadlessRenderStability
{
    internal static class NativeContract
    {
        internal static MethodInfo Target()
        {
            // This exact installed SPT game assembly is publicized.
            return typeof(RenderQueue).GetMethod("method_0", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
        }
        internal static bool Validate(Assembly game, Assembly fika, MethodInfo method,
            string managedRoot, string pluginsRoot, string fikaLocation, out string refusal)
        {
            refusal = "frozen assembly or presentation method contract changed";
            if (game.GetName().Name != "Assembly-CSharp" || fika.GetName().Name != "Fika.Headless" ||
                fika.GetName().Version != new Version(1, 4, 13, 0) || method == null || !method.IsPublic ||
                method.IsStatic || method.ReturnType != typeof(void) || method.GetParameters().Length != 0 ||
                method.DeclaringType != typeof(RenderQueue) || method.GetMethodBody() == null)
                return false;
            // BepInEx loads the prepatched game assembly from memory: its
            // Assembly.Location is empty. Pin trusted canonical disk files and
            // independently validate the actual loaded presentation method IL.
            string gameFile, fikaFile;
            if (!ReferenceFiles.TryResolve(managedRoot, pluginsRoot, fikaLocation, out gameFile, out fikaFile, out refusal)) return false;
            if (AssemblyName.GetAssemblyName(gameFile).FullName != game.GetName().FullName ||
                AssemblyName.GetAssemblyName(fikaFile).FullName != fika.GetName().FullName)
            {
                refusal = "loaded assembly identity differs from its canonical frozen reference";
                return false;
            }
            var gameHash = NativePins.Digest(File.ReadAllBytes(gameFile));
            var fikaHash = NativePins.Digest(File.ReadAllBytes(fikaFile));
            var loadedIl = NativePins.Digest(method.GetMethodBody().GetILAsByteArray());
            if (gameHash != NativePins.Game) { refusal = "original game disk hash changed: actual=" + gameHash + "; expected=" + NativePins.Game; return false; }
            if (fikaHash != NativePins.Fika) { refusal = "Fika disk hash changed: actual=" + fikaHash + "; expected=" + NativePins.Fika; return false; }
            refusal = "loaded RenderQueue IL hash changed: actual=" + loadedIl + "; expected=" + NativePins.Method;
            return loadedIl == NativePins.Method;
        }
    }
}
