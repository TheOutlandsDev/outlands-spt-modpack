using System;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using Mono.Cecil;
using Outlands.ContractInspection;

class InspectContracts
{
    static int Checks;
    static void Require(bool pass, string message) { Checks++; if (!pass) throw new Exception(message); }
    static string Digest(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    static void Main(string[] args)
    {
        using (var game = Mono.Cecil.AssemblyDefinition.ReadAssembly(args[0]))
        using (var fika = Mono.Cecil.AssemblyDefinition.ReadAssembly(args[1]))
        using (var plugin = Mono.Cecil.AssemblyDefinition.ReadAssembly(args[2]))
        using (var gameStream = File.OpenRead(args[0])) using (var gamePe = new PEReader(gameStream))
        using (var fikaStream = File.OpenRead(args[1])) using (var fikaPe = new PEReader(fikaStream))
        {
            var contract = plugin.MainModule.Types.Single(t => t.FullName == "Outlands.HeadlessMemoryStability.NativeContract");
            Func<string, string> pin = name => (string)contract.Fields.Single(f => f.Name == name).Constant;
            Require(Digest(File.ReadAllBytes(args[0])) == pin("GameHash"), "Game pin mismatch");
            Require(Digest(File.ReadAllBytes(args[1])) == pin("FikaHash"), "Fika pin mismatch");
            var update = fika.MainModule.Types.Single(t => t.FullName == "Fika.Headless.FikaHeadlessPlugin").Methods.Single(m => m.Name == "Update");
            var cleanup = fika.MainModule.Types.Single(t => t.FullName == "Fika.Headless.Classes.GameMode.HeadlessGame").Methods.Single(m => m.Name == "RunMemoryCleanup");
            var setter = game.MainModule.Types.Single(t => t.FullName == "MemoryControllerClass").Methods.Single(m => m.Name == "set_GCEnabled");
            Require(update.IsFamily && !update.IsStatic && update.ReturnType.FullName == "System.Void" && update.Parameters.Count == 0, "Update signature mismatch");
            Require(cleanup.IsPrivate && !cleanup.IsStatic && cleanup.ReturnType.FullName == "System.Threading.Tasks.Task" && cleanup.Parameters.Count == 0, "Cleanup signature mismatch");
            var updateIl = fikaPe.GetMethodBody(update.RVA).GetILBytes();
            Require(Digest(updateIl) == pin("UpdateHash"), "Update IL pin mismatch");
            Require(Digest(fikaPe.GetMethodBody(cleanup.RVA).GetILBytes()) == pin("CleanupHash"), "Cleanup IL pin mismatch");
            Require(Digest(gamePe.GetMethodBody(setter.RVA).GetILBytes()) == pin("DiskNativeSetterHash"), "Original disk native setter IL pin mismatch");
            using (var loadedGame = Mono.Cecil.AssemblyDefinition.ReadAssembly(args[3]))
            using (var loadedStream = File.OpenRead(args[3]))
            using (var loadedPe = new PEReader(loadedStream))
            {
                var loadedSetter = loadedGame.MainModule.Types.Single(t => t.FullName == "MemoryControllerClass").Methods.Single(m => m.Name == "set_GCEnabled");
                Require(Digest(loadedPe.GetMethodBody(loadedSetter.RVA).GetILBytes()) == pin("NativeSetterHash"), "Reviewed prepatched native setter pin mismatch");
                Require(SemanticBody.Normalize(setter) == SemanticBody.Normalize(loadedSetter), "Prepatch changed native memory opcodes/resolved members/control flow/local or handler contracts");
            }
            var changed = (byte[])updateIl.Clone(); changed[0] ^= 1;
            Require(Digest(changed) != pin("UpdateHash"), "Changed method accepted");
            Require(update.Body.Instructions.Any(i => i.Operand is MethodReference m && m.Name == "CollectIncremental"), "Fika incremental branch changed");
            Require(cleanup.Body.Instructions.Any(i => i.Operand is MethodReference m && m.Name == "set_GCEnabled"), "Native headless disable point changed");
            var guard = plugin.MainModule.Types.Single(t => t.FullName == "Outlands.HeadlessMemoryStability.MemoryGuard");
            foreach (var method in guard.Methods.Where(m => m.HasBody))
            {
                Require(method.Body.ExceptionHandlers.Count == 0, "Memory guard swallows unrelated errors");
                foreach (var call in method.Body.Instructions.Where(i => i.Operand is MethodReference).Select(i => (MethodReference)i.Operand))
                    Require(!call.Name.Contains("Collect") && call.Name != "UnloadUnusedAssets" && call.Name != "Destroy", "Guard added forced cleanup: " + call);
            }
            var afterUpdate = guard.Methods.Single(m => m.Name == "AfterHeadlessUpdate");
            // Roslyn lowers ReferenceEquals to an IL reference comparison.
            Require(afterUpdate.Body.Instructions.Any(i => i.OpCode == Mono.Cecil.Cil.OpCodes.Bne_Un_S || i.OpCode == Mono.Cecil.Cil.OpCodes.Bne_Un || i.OpCode == Mono.Cecil.Cil.OpCodes.Beq_S || i.OpCode == Mono.Cecil.Cil.OpCodes.Beq || i.OpCode == Mono.Cecil.Cil.OpCodes.Ceq), "Actual callback owner reference comparison is missing");
            var validator = contract.Methods.Single(m => m.Name == "Validate");
            Require(!validator.Body.Instructions.Any(i => i.Operand is MethodReference m && m.DeclaringType.FullName == "System.Reflection.Assembly" && m.Name == "get_Location"), "In-memory assembly path regression");
            Require(validator.Body.Instructions.Count(i => i.Operand is MethodReference m && m.Name == "GetILAsByteArray") == 3, "Loaded IL checks missing");
            Console.WriteLine("Frozen memory lifecycle, changed IL refusal and no-forced-GC contracts: " + Checks + " checks passed.");
        }
    }
}
