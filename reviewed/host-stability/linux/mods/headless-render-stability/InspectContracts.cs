using System;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Outlands.HeadlessRenderStability;
using Outlands.ContractInspection;

class InspectContracts
{
    static int Checks;
    static void Require(bool pass, string message) { Checks++; if (!pass) throw new Exception(message); }
    static bool PresentationOnly(Mono.Cecil.MethodDefinition method)
    {
        if (!method.IsPublic || method.IsStatic || method.ReturnType.FullName != "System.Void" || method.Parameters.Count != 0 || !method.HasBody)
            return false;
        var calls = method.Body.Instructions.Where(i => i.Operand is MethodReference).Select(i => (MethodReference)i.Operand).ToArray();
        return calls.Length == 3 && calls[0].FullName == "!!0 UnityEngine.Component::GetComponent<UnityEngine.Renderer>()" &&
            calls[1].FullName == "UnityEngine.Material[] UnityEngine.Renderer::get_sharedMaterials()" &&
            calls[2].FullName == "System.Void UnityEngine.Material::set_renderQueue(System.Int32)" &&
            method.Body.Instructions.Count(i => i.Operand is FieldReference) == 1 &&
            method.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldfld && i.Operand is FieldReference f && f.FullName == "System.Int32 RenderQueue::Queue") &&
            !method.Body.Instructions.Any(i => i.OpCode == OpCodes.Stfld || i.OpCode == OpCodes.Stsfld) &&
            method.Body.ExceptionHandlers.Count == 0;
    }
    static void Main(string[] args)
    {
        using (var game = Mono.Cecil.AssemblyDefinition.ReadAssembly(args[0]))
        using (var fika = Mono.Cecil.AssemblyDefinition.ReadAssembly(args[1]))
        using (var plugin = Mono.Cecil.AssemblyDefinition.ReadAssembly(args[2]))
        using (var stream = File.OpenRead(args[0]))
        using (var pe = new PEReader(stream))
        {
            var type = game.MainModule.Types.Single(t => t.FullName == "RenderQueue");
            Require(type.BaseType.FullName == "UnityEngine.MonoBehaviour", "RenderQueue owner changed");
            var method = type.Methods.Single(m => m.Name == "method_0");
            Console.WriteLine("Native access contract: " + method.Attributes);
            foreach (var instruction in method.Body.Instructions.Where(i => i.Operand is MethodReference)) Console.WriteLine("Native call contract: " + ((MethodReference)instruction.Operand).FullName);
            Require(PresentationOnly(method), "Native method gained non-presentation behavior");
            var il = pe.GetMethodBody(method.RVA).GetILBytes();
            Require(NativePins.Digest(File.ReadAllBytes(args[0])) == NativePins.Game && NativePins.Digest(File.ReadAllBytes(args[1])) == NativePins.Fika && NativePins.Digest(il) == NativePins.DiskMethod, "Frozen original disk assembly/IL mismatch");
            using (var loadedGame = Mono.Cecil.AssemblyDefinition.ReadAssembly(args[3]))
            using (var loadedStream = File.OpenRead(args[3]))
            using (var loadedPe = new PEReader(loadedStream))
            {
                var loadedMethod = loadedGame.MainModule.Types.Single(t => t.FullName == "RenderQueue").Methods.Single(m => m.Name == "method_0");
                Require(PresentationOnly(loadedMethod), "Prepatch profile changed presentation behavior");
                Require(NativePins.Digest(loadedPe.GetMethodBody(loadedMethod.RVA).GetILBytes()) == NativePins.Method, "Reviewed prepatched loaded IL pin mismatch");
                Require(SemanticBody.Normalize(method) == SemanticBody.Normalize(loadedMethod), "Prepatch changed opcodes/resolved members/control flow/local or handler contracts");
            }
            Require(fika.Name.Version == new Version(1, 4, 13, 0), "Frozen Fika version changed");
            var start = type.Methods.Single(m => m.Name == "Start");
            Require(start.Body.Instructions.Count == 3 && start.Body.Instructions[1].Operand is MethodReference target && target.FullName == method.FullName, "Start is no longer a presentation delegate");
            var oldCall = method.Body.Instructions.Single(i => i.Operand is MethodReference m && m.Name == "set_renderQueue");
            var oldOperand = oldCall.Operand;
            oldCall.Operand = start;
            Require(!PresentationOnly(method), "Added native behavior was accepted");
            oldCall.Operand = oldOperand;
            Require(PresentationOnly(method), "Native fixture was not restored");
            var changed = (byte[])il.Clone(); changed[0] ^= 1;
            Require(!NativePins.Matches(NativePins.Game, NativePins.Fika, NativePins.Digest(changed)), "Changed IL accepted");
            var destroy = fika.MainModule.Types.Single(t => t.FullName == "Fika.Headless.Patches.DestroyGraphics.SceneModificationHandler").Methods.Single(m => m.Name == "DestroyRenderers");
            Require(destroy.Body.Instructions.Any(i => i.Operand is MethodReference m && m.FullName == "UnityEngine.Material[] UnityEngine.Renderer::get_sharedMaterials()"), "Fika no longer strips shared materials");
            Require(destroy.Body.Instructions.Count(i => i.Operand is MethodReference m && m.FullName == "System.Void UnityEngine.Object::Destroy(UnityEngine.Object)") == 3, "Fika renderer lifecycle changed");
            var guard = plugin.MainModule.Types.Single(t => t.FullName == "Outlands.HeadlessRenderStability.LifecycleGuard").Methods.Single(m => m.Name == "BeforeRenderQueue");
            var pluginType = plugin.MainModule.Types.Single(t => t.FullName == "Outlands.HeadlessRenderStability.Plugin");
            var awake = pluginType.Methods.Single(m => m.Name == "Awake");
            var initialize = pluginType.Methods.Single(m => m.Name == "InitializeGuard");
            Require((initialize.ImplAttributes & Mono.Cecil.MethodImplAttributes.NoInlining) != 0, "Initialization can be inlined before the entry log");
            var awakeCalls = awake.Body.Instructions.Where(i => i.Operand is MethodReference).Select(i => (MethodReference)i.Operand).ToArray();
            Require(Array.FindIndex(awakeCalls, m => m.Name == "LogInfo") < Array.FindIndex(awakeCalls, m => m.Name == "InitializeGuard"), "Entry log does not precede native initialization");
            Require(!awakeCalls.Any(m => m.DeclaringType.FullName.StartsWith("Fika.") || m.DeclaringType.FullName == "RenderQueue" || m.DeclaringType.Name == "NativeContract"), "Awake JIT still resolves optional/native contracts before logging");
            Require(awake.Body.Instructions.Any(i => i.OpCode == OpCodes.Rethrow), "Initialization errors are swallowed");
            var nativeValidator = plugin.MainModule.Types.Single(t => t.FullName == "Outlands.HeadlessRenderStability.NativeContract").Methods.Single(m => m.Name == "Validate");
            var validationCalls = nativeValidator.Body.Instructions.Where(i => i.Operand is MethodReference).Select(i => (MethodReference)i.Operand).ToArray();
            Require(!validationCalls.Any(m => m.DeclaringType.FullName == "System.Reflection.Assembly" && m.Name == "get_Location"), "In-memory Assembly.Location regression returned");
            Require(validationCalls.Any(m => m.DeclaringType.FullName == "Outlands.HeadlessRenderStability.ReferenceFiles" && m.Name == "TryResolve"), "Canonical reference path validation missing");
            Require(validationCalls.Any(m => m.Name == "GetILAsByteArray"), "Actual loaded presentation IL is no longer pinned");
            Require(guard.Body.ExceptionHandlers.Count == 0, "Guard swallows errors");
            foreach (var name in new[] { "get_Instance", "get_ShouldDestroyGraphics", "get_DestroyRenderersOnSceneLoad" })
                Require(guard.Body.Instructions.Any(i => i.Operand is MethodReference m && m.DeclaringType.FullName == "Fika.Headless.FikaHeadlessPlugin" && m.Name == name), "Missing active headless/config gate: " + name);
            foreach (var call in guard.Body.Instructions.Where(i => i.Operand is MethodReference).Select(i => (MethodReference)i.Operand))
                Require(!call.Name.StartsWith("set_") && call.Name != "Destroy" && call.Name != "LogException" && call.Name != "LogError" && call.Name != "AddComponent", "Guard mutates resources or filters errors: " + call);
            Require(!guard.Body.Instructions.Any(i => i.OpCode == OpCodes.Stelem_Ref), "Guard changes shared material arrays");
            Console.WriteLine("Frozen native/Fika lifecycle and plugin contracts: " + Checks + " checks passed, including changed behavior/IL refusal.");
        }
    }
}
