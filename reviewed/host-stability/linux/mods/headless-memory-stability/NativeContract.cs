using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using Fika.Headless;
using Fika.Headless.Classes.GameMode;
using Outlands.HeadlessRenderStability;

namespace Outlands.HeadlessMemoryStability
{
    internal static class NativeContract
    {
        internal const string GameHash = "faef6f0b9f142f9d047495ec3dccfd5d6974ac048368dc7045955cf54b117982";
        internal const string FikaHash = "91f3830609a659a0b54ea90c9f5dd2929807ce72c2edb3cc2b07992f74048dd3";
        internal const string UpdateHash = "9f88e9985ee11241bfed4903ad397ebd5e14384648ef0ba4d4cc3154ebfdbf13";
        internal const string CleanupHash = "9f13176ef1b676b21de02c7fa09c7d4413804c54e7aa0ff4dd64c9abc213b6f3";
        internal const string NativeSetterHash = "9cefb6332dda8ce31a58ca559b79ddffb197b6600b1071d48878709d07943b2b";
        internal const string DiskNativeSetterHash = "03a262f53b42a0fbafad8cd3f872decac08b36e8967c08d5ab62501a95eeb800";
        internal static MethodInfo Update() => typeof(FikaHeadlessPlugin).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
        internal static MethodInfo Cleanup() => typeof(HeadlessGame).GetMethod("RunMemoryCleanup", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
        internal static string Digest(byte[] bytes)
        {
            using (var algorithm = SHA256.Create()) return BitConverter.ToString(algorithm.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
        internal static bool Matches(string game, string fika, string update, string cleanup, string nativeSetter)
        {
            return game == GameHash && fika == FikaHash && update == UpdateHash && cleanup == CleanupHash && nativeSetter == NativeSetterHash;
        }
        internal static bool Validate(string managedRoot, string pluginRoot, string fikaLocation, out string refusal)
        {
            refusal = "frozen headless memory method signature or loaded assembly identity changed";
            var game = typeof(MemoryControllerClass).Assembly;
            var fika = typeof(FikaHeadlessPlugin).Assembly;
            var update = Update(); var cleanup = Cleanup();
            var setter = typeof(MemoryControllerClass).GetMethod("set_GCEnabled", BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly, null, new[] { typeof(bool) }, null);
            if (game.GetName().Name != "Assembly-CSharp" || fika.GetName().Name != "Fika.Headless" || fika.GetName().Version != new Version(1, 4, 13, 0) ||
                update == null || !update.IsFamily || update.ReturnType != typeof(void) || update.GetParameters().Length != 0 ||
                cleanup == null || !cleanup.IsPrivate || cleanup.ReturnType != typeof(System.Threading.Tasks.Task) || cleanup.GetParameters().Length != 0 ||
                setter == null || setter.ReturnType != typeof(void) || update.GetMethodBody() == null || cleanup.GetMethodBody() == null || setter.GetMethodBody() == null) return false;
            string gameFile, fikaFile;
            if (!ReferenceFiles.TryResolve(managedRoot, pluginRoot, fikaLocation, out gameFile, out fikaFile, out refusal)) return false;
            if (AssemblyName.GetAssemblyName(gameFile).FullName != game.GetName().FullName || AssemblyName.GetAssemblyName(fikaFile).FullName != fika.GetName().FullName) return false;
            var gameHash = Digest(File.ReadAllBytes(gameFile)); var fikaHash = Digest(File.ReadAllBytes(fikaFile));
            var updateHash = Digest(update.GetMethodBody().GetILAsByteArray()); var cleanupHash = Digest(cleanup.GetMethodBody().GetILAsByteArray());
            var setterHash = Digest(setter.GetMethodBody().GetILAsByteArray());
            if (gameHash != GameHash) { refusal = "original game disk hash changed: actual=" + gameHash + "; expected=" + GameHash; return false; }
            if (fikaHash != FikaHash) { refusal = "Fika disk hash changed: actual=" + fikaHash + "; expected=" + FikaHash; return false; }
            if (updateHash != UpdateHash) { refusal = "loaded Fika Update IL changed: actual=" + updateHash + "; expected=" + UpdateHash; return false; }
            if (cleanupHash != CleanupHash) { refusal = "loaded Fika cleanup IL changed: actual=" + cleanupHash + "; expected=" + CleanupHash; return false; }
            refusal = "loaded native memory setter IL changed: actual=" + setterHash + "; expected=" + NativeSetterHash;
            return setterHash == NativeSetterHash;
        }
    }
}
