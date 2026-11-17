using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.WebSockets;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FikaServer.Callbacks;
using FikaServer.Models.Fika.WebSocket.Notifications;
using FikaServer.WebSockets;
using HarmonyLib;
using Outlands.FikaNotificationLogging;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Utils;
using SPTarkov.Server.Core.Utils.Json;

internal static class TestNotificationLogging
{
    private static int checks;
    public static async Task Main(string[] args)
    {
        var spt = Path.GetFullPath(args[0]);
        var fika = Path.GetFullPath(args[1]);
        AssemblyLoadContext.Default.Resolving += (_, name) => {
            foreach (var dir in new[] { spt, fika }) {
                var path = Path.Combine(dir, name.Name + ".dll");
                if (File.Exists(path)) return AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
            }
            return null;
        };
        await Run(args[2]);
    }

    private static void Check(bool value, string message)
    {
        checks++;
        if (!value) throw new InvalidOperationException(message);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task Run(string output)
    {
        var logger = DispatchProxy.Create<ISptLogger<NotificationWebSocket>, Recorder>();
        var record = (Recorder)(object)logger;
        var json = new JsonUtil(Array.Empty<IJsonConverterRegistrator>());
        var responses = new HttpResponseUtil(json, null!);
        var socket = new NotificationWebSocket(null!, json, logger, null!);
        var callback = new NotificationCallbacks(socket, logger, responses);
        var session = new MongoId("000000000000000000000001");
        var notification = new PushNotification { Notification = "Isolated authored logging test" };
        var native = await callback.HandlePushNotification("/fika/notification/push", notification, session);
        Check(native == responses.NullResponse(), "Native empty-socket callback response changed.");
        Check(record.Calls.Count(x => x.Method == "Error" && x.Message == "broadcasting" && x.Exception == null) == 1, "Expected native upstream Error(null) instrumentation.");
        record.Calls.Clear();
        var nativeNull = await callback.HandlePushNotification("/fika/notification/push", new PushNotification { Notification = null! }, session);
        Check(nativeNull == native && record.Calls.Count == 0, "Native null payload behavior was unexpected.");

        var entry = typeof(NotificationCallbacks).GetMethod("HandlePushNotification")!;
        var target = entry.GetCustomAttribute<AsyncStateMachineAttribute>()!.StateMachineType.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!;
        var original = PatchProcessor.GetOriginalInstructions(target);
        var originalOperands = original.Select(x => x.operand).ToArray();
        var rewritten = NotificationLogPatch.Rewrite(original.Select(x => new CodeInstruction(x)), target).ToList();
        var changed = Enumerable.Range(0, original.Count).Where(i => !Equals(original[i].operand, rewritten[i].operand)).ToArray();
        Check(changed.Length == 1 && ((MethodInfo)rewritten[changed[0]].operand).Name == "Debug", "Exactly one native IL operand must change.");
        Check(original.Zip(rewritten).All(pair => pair.First.opcode == pair.Second.opcode && pair.First.labels.SequenceEqual(pair.Second.labels) && pair.First.blocks.SequenceEqual(pair.Second.blocks)), "Opcodes, labels or exception regions changed.");
        Check(original.Select(x => x.operand).SequenceEqual(originalOperands), "Contract inspection mutated original instructions.");

        var error = typeof(ISptLogger<NotificationWebSocket>).GetMethod("Error")!;
        var unrelated = new List<CodeInstruction> {
            new(OpCodes.Ldstr, "broadcasting"), new(OpCodes.Ldnull), new(OpCodes.Callvirt, error),
            new(OpCodes.Ldstr, "real error"), new(OpCodes.Ldnull), new(OpCodes.Callvirt, error),
            new(OpCodes.Ldstr, "broadcasting"), new(OpCodes.Ldloc_1), new(OpCodes.Callvirt, error)
        };
        var narrow = NotificationLogPatch.Rewrite(unrelated, target).ToList();
        Check(Equals(narrow[5].operand, error) && Equals(narrow[8].operand, error), "Unrelated Error or non-null-exception Error was modified.");
        foreach (var duplicate in new[] { false, true }) {
            var unsupported = duplicate ? new List<CodeInstruction> {
                new(OpCodes.Ldstr, "broadcasting"), new(OpCodes.Ldnull), new(OpCodes.Callvirt, error),
                new(OpCodes.Ldstr, "broadcasting"), new(OpCodes.Ldnull), new(OpCodes.Callvirt, error)
            } : new List<CodeInstruction> { new(OpCodes.Nop) };
            try { NotificationLogPatch.Rewrite(unsupported, target).ToList(); throw new Exception("Unsupported contract accepted."); }
            catch (NotSupportedException) { Check(unsupported.Where(x => x.opcode == OpCodes.Callvirt).All(x => Equals(x.operand, error)), "Unsupported contract was modified before rejection."); }
        }

        var patch = new NotificationLogPatch();
        try {
            Check(patch.TryEnable(typeof(NotificationCallbacks).Assembly, out var reason), "Patch failed: " + reason);
            Check(patch.IsActive, "Patch did not activate.");
            record.Calls.Clear();
            var patched = await callback.HandlePushNotification("/fika/notification/push", notification, session);
            Check(patched == native, "Patched empty-socket response differs from native.");
            Check(record.Calls.Count == 1 && record.Calls[0] is { Method: "Debug", Message: "broadcasting", Exception: null }, "Valid notification did not retain message at Debug.");
            record.Calls.Clear();
            Check(await callback.HandlePushNotification("/fika/notification/push", new PushNotification { Notification = null! }, session) == nativeNull && record.Calls.Count == 0, "Patched null payload changed.");
            var real = new IOException("Isolated actual error sentinel");
            logger.Error("real error", real);
            Check(record.Calls.Count == 1 && record.Calls[0].Method == "Error" && ReferenceEquals(record.Calls[0].Exception, real), "Unrelated actual error/exception was suppressed.");

            var connected = (ConcurrentDictionary<string, WebSocket>)typeof(NotificationWebSocket).GetField("clientWebSockets", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(socket)!;
            var fake = new FixtureWebSocket();
            connected[session] = fake;
            var withRecipient = await callback.HandlePushNotification("/fika/notification/push", notification, session);
            Check(withRecipient == native && fake.Messages.Count == 1 && fake.Messages[0].Contains(notification.Notification, StringComparison.Ordinal), "Real broadcast path did not deliver notification bytes.");
            var sendError = new WebSocketException("Isolated closed-socket sentinel");
            fake.Failure = sendError;
            try { await callback.HandlePushNotification("/fika/notification/push", notification, session); throw new Exception("Real WebSocket failure was suppressed."); }
            catch (WebSocketException errorResult) { Check(ReferenceEquals(errorResult, sendError), "Real WebSocket exception was replaced."); }
            connected.Clear();
        }
        finally { patch.Disable(); }
        Check(!patch.IsActive && !(Harmony.GetPatchInfo(target)?.Transpilers.Any(x => x.owner == NotificationLogPatch.HarmonyId) ?? false), "Disable left an owned patch registered.");
        record.Calls.Clear();
        Check(await callback.HandlePushNotification("/fika/notification/push", notification, session) == native && record.Calls.Single().Method == "Error", "Disable did not restore native instrumentation.");

        var changedPath = Path.Combine(output, "unsupported-fixture-FikaServer.dll");
        File.WriteAllBytes(changedPath, File.ReadAllBytes(typeof(NotificationCallbacks).Assembly.Location).Concat(new byte[] { 0 }).ToArray());
        var context = new AssemblyLoadContext("unsupported-hash-fixture", true);
        try {
            var differentHash = context.LoadFromAssemblyPath(Path.GetFullPath(changedPath));
            Check(!patch.TryEnable(differentHash, out var reason) && reason.Contains("hash", StringComparison.Ordinal) && !patch.IsActive, "Modified Fika hash was accepted or left active.");
        }
        finally { context.Unload(); File.Delete(changedPath); }
        record.Calls.Clear();
        Check(await callback.HandlePushNotification("/fika/notification/push", notification, session) == native && record.Calls.Single().Method == "Error", "Rejected hash changed native behavior.");
        Console.WriteLine(checks + " actual-DLL notification logging checks passed; native/patched/removed callbacks, payload guard, exact IL change, delivery, real WebSocket exceptions and unsupported hash verified.");
    }
}

public class Recorder : DispatchProxy
{
    public record Call(string Method, string? Message, Exception? Exception);
    public List<Call> Calls { get; } = new();
    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        if (method!.Name == "IsLogEnabled") return true;
        Calls.Add(new Call(method.Name, args?.FirstOrDefault() as string, args?.OfType<Exception>().FirstOrDefault()));
        return null;
    }
}

internal sealed class FixtureWebSocket : WebSocket
{
    public List<string> Messages { get; } = new();
    public Exception? Failure { get; set; }
    public override WebSocketCloseStatus? CloseStatus => null;
    public override string? CloseStatusDescription => null;
    public override WebSocketState State => WebSocketState.Open;
    public override string? SubProtocol => null;
    public override void Abort() { }
    public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken) => Task.CompletedTask;
    public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken) => Task.CompletedTask;
    public override void Dispose() { }
    public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken) => throw new NotSupportedException();
    public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken)
    {
        if (Failure != null) return Task.FromException(Failure);
        Messages.Add(Encoding.UTF8.GetString(buffer));
        return Task.CompletedTask;
    }
}
