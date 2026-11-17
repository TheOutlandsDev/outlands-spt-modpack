using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Threading.Tasks;
using HarmonyLib;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.External;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Utils;

namespace Outlands.FikaNotificationLogging;

public record ModMetadata : AbstractModMetadata
{
    public override string ModGuid { get; init; } = "outlands.fika-notification-logging";
    public override string Name { get; init; } = "Outlands Fika Notification Logging";
    public override string Author { get; init; } = "TheOutlandsDev";
    public override List<string>? Contributors { get; init; }
    public override SemanticVersioning.Version Version { get; init; } = new(1, 0, 0);
    public override SemanticVersioning.Range SptVersion { get; init; } = new("=4.0.13");
    public override List<string>? Incompatibilities { get; init; }
    public override Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public override string? Url { get; init; }
    public override bool? IsBundleMod { get; init; } = false;
    public override string License { get; init; } = "MIT";
}

[Injectable]
public sealed class NotificationLoggingLoader(ISptLogger<NotificationLoggingLoader> logger) : IPreSptLoadModAsync
{
    // Keep the owner alive and make its bounded status observable at startup.
    private readonly NotificationLogPatch patch = new();

    public Task PreSptLoadAsync()
    {
        var candidates = AppDomain.CurrentDomain.GetAssemblies().Where(x => x.GetName().Name == "FikaServer").ToArray();
        var fika = candidates.Length == 1 ? candidates[0] : null;
        var reason = "Exactly one loaded FikaServer assembly is required.";
        if (fika == null || !patch.TryEnable(fika, out reason))
            logger.Warning("[Outlands.FikaNotificationLogging] Native notification logging retained: " +
                reason);
        else
            logger.Success("[Outlands.FikaNotificationLogging] Pinned Fika 2.2.4 broadcast progress message uses Debug; notification delivery and real errors retain native behavior.");
        return Task.CompletedTask;
    }
}

public sealed class NotificationLogPatch
{
    public const string SupportedFikaSha256 = "64e01f21f0a460406d8ea24eb9fbedfbe2e10a973767ec6cbdda04626896e1d0";
    public const string HarmonyId = "outlands.fika-notification-logging.1";
    private const string CallbackName = "FikaServer.Callbacks.NotificationCallbacks";
    private const string SocketName = "FikaServer.WebSockets.NotificationWebSocket";
    private static readonly MethodInfo Transpiler = typeof(NotificationLogPatch).GetMethod(nameof(Rewrite))!;
    private readonly Harmony harmony = new(HarmonyId);
    private MethodBase? target;
    public bool IsActive { get; private set; }

    public bool TryEnable(Assembly fika, out string reason)
    {
        if (IsActive) { reason = "Already active."; return true; }
        try
        {
            if (typeof(ISptLogger<>).Assembly.GetName().Version != new Version(4, 0, 13, 0))
                throw new NotSupportedException("SPT Core must be exactly 4.0.13.0.");
            if (fika.GetName().Name != "FikaServer" || string.IsNullOrEmpty(fika.Location) ||
                Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(fika.Location))).ToLowerInvariant() != SupportedFikaSha256)
                throw new NotSupportedException("FikaServer DLL does not match the supported 2.2.4 release hash.");
            var callback = fika.GetType(CallbackName, true)!;
            var entry = callback.GetMethod("HandlePushNotification") ?? throw new MissingMethodException("Notification callback was not found.");
            target = entry.GetCustomAttribute<AsyncStateMachineAttribute>()?.StateMachineType.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                ?? throw new MissingMethodException("Native notification async state machine was not found.");
            // Validate before registration as well as inside the transpiler. Unsupported
            // contracts fail without changing an instruction or suppressing an error.
            Validate(PatchProcessor.GetOriginalInstructions(target), target);
            harmony.Patch(target, transpiler: new HarmonyMethod(Transpiler));
            IsActive = Harmony.GetPatchInfo(target)?.Transpilers.Any(x => x.owner == HarmonyId && x.PatchMethod == Transpiler) == true;
            if (!IsActive) throw new InvalidOperationException("The scoped notification transpiler did not register.");
            reason = "Pinned call changed from Error to Debug.";
            return true;
        }
        catch (Exception exception)
        {
            if (target != null) harmony.Unpatch(target, Transpiler);
            target = null;
            IsActive = false;
            reason = exception.GetType().Name + ": " + exception.Message;
            return false;
        }
    }

    public void Disable()
    {
        if (target != null) harmony.Unpatch(target, Transpiler);
        target = null;
        IsActive = false;
    }

    private static (int Index, MethodInfo Debug) Validate(IList<CodeInstruction> code, MethodBase original)
    {
        if (original.Name != "MoveNext" || original.DeclaringType?.DeclaringType?.FullName != CallbackName ||
            !original.DeclaringType.Name.StartsWith("<HandlePushNotification>", StringComparison.Ordinal))
            throw new NotSupportedException("Unexpected notification patch target.");
        var socket = original.Module.Assembly.GetType(SocketName, true)!;
        var logger = typeof(ISptLogger<>).MakeGenericType(socket);
        var parameters = new[] { typeof(string), typeof(Exception) };
        var error = logger.GetMethod("Error", parameters) ?? throw new MissingMethodException("Pinned Error signature is unavailable.");
        var debug = logger.GetMethod("Debug", parameters) ?? throw new MissingMethodException("Pinned Debug signature is unavailable.");
        var matches = Enumerable.Range(2, Math.Max(0, code.Count - 2)).Where(i =>
            code[i - 2].opcode == OpCodes.Ldstr && Equals(code[i - 2].operand, "broadcasting") &&
            code[i - 1].opcode == OpCodes.Ldnull && code[i].opcode == OpCodes.Callvirt &&
            Equals(code[i].operand, error)).ToArray();
        if (matches.Length != 1) throw new NotSupportedException("Expected exactly one native broadcast progress Error(null) call; found " + matches.Length + ".");
        return (matches[0], debug);
    }

    // Change only the method operand. Branch labels, exception blocks, the message,
    // null exception argument and all notification/broadcast control flow stay intact.
    public static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
    {
        var code = instructions.ToList();
        var match = Validate(code, __originalMethod);
        code[match.Index].operand = match.Debug;
        return code;
    }
}
