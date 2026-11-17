# Headless RenderQueue lifecycle guard 1.0.4

This host-only plugin prevents native `RenderQueue.method_0` from assigning a material queue after Fika Headless has removed the renderer or its materials. A Customs scene load on November 12, 2026 logged a null dereference in this exact native method. Its frozen IL performs only `GetComponent<Renderer>()`, reading `sharedMaterials`, and assigning each material's `renderQueue`. Fika Headless 1.4.13's scene cleanup destroys these materials/renderers without removing this presentation callback.

The production prefix requires an actual live Fika headless Unity instance and both `ShouldDestroyGraphics` and `DestroyRenderersOnSceneLoad` to be enabled. It returns to native execution when that gate is off or resources remain valid. It bypasses only a missing/destroyed renderer, material array, or material. Unity equality recognizes destroyed objects. The guard does not edit assets, material arrays, bot/weapon state, player inventory, graphics options, logging, or exception handling. Unexpected null callback instances stay native.

Installation identity is `outlands.headless-render-stability`, with DLL `BepInEx/plugins/OutlandsHeadlessRenderStability/Outlands.HeadlessRenderStability.dll`. It requires Fika Headless 1.4.13 and is excluded from human client policy. Integration into the headless allowlist and download exclusion must be performed separately. This build helper never installs or restarts anything.

Build with Python 3, a .NET 9 host, SDK 9.0.316/reference pack 9.0.18, and legally obtained operator-provided game/SPT/Fika libraries. Supply an operator-owned dump produced by the exact `PREPATCH-PROFILE.json`; the helper validates its complete hash and semantic contracts. No libraries or dump are downloaded or supplied with this source.

```sh
python3 path/to/headless-render-stability/build.py \
  --runtime /path/to/compatible-installation \
  --sdk-root /path/to/dotnet-sdk-9.0.316 \
  --dotnet /path/to/dotnet \
  --prepatched-game /path/to/private-prepatch-dump/Assembly-CSharp.dll \
  --output /path/to/separate/render-build
```

Each path also accepts an environment default: `--workspace` / `OUTLANDS_WORKSPACE`, `--runtime` (alias `--spt-root`) / `OUTLANDS_RUNTIME`, `--sdk-root` / `OUTLANDS_DOTNET_SDK`, `--dotnet` / `OUTLANDS_DOTNET`, `--output` / `OUTLANDS_BUILD_OUTPUT`, and `--prepatched-game` (alias `--prepatched-dump`) / `OUTLANDS_PREPATCHED_GAME`. Explicit options override environment values. Without overrides, the original layout remains `<workspace>/runtime`, `<workspace>/MAINSPT/Tools/dotnet-sdk-9.0.316` and `<workspace>/linux/dotnet/dotnet`; workspace defaults to the original source workspace. Output and dump paths must be supplied. Output overlapping game, SDK or module source trees is refused. On Windows use your `dotnet.exe` and local paths.

Keep this folder alongside `headless-memory-stability` when using both guards: the memory builder compiles this folder's `ReferenceFiles.cs` and `SemanticBody.cs` and reads `PREPATCH-PROFILE.json`. This is a shared-source dependency, with no runtime dependency on the render DLL. Publish only authored source or the reviewed authored plugin DLL; build output can contain separately licensed reference libraries. Never publish the game dump, runtime or whole build output.

At startup the plugin validates the exact installed game/Fika assembly hashes, Fika version, native signature and native IL hash before installing a Harmony prefix. This SPT game assembly is publicized, so the frozen callback is a public declared instance method. Updates refuse the patch until reviewed. Build checks inspect the presentation-only contract and Fika cleanup, reject changed native behavior/IL, and execute the production prefix using managed Unity/Fika test doubles across all gate/resource combinations. Compilation uses the pinned local Unity, Fika and BepInEx references; no game libraries are redistributed with the source.

The test doubles model destroyed-object equality but do not execute Unity native code. A real Unity destroyed-object test and an isolated Customs scene/raid remain required acceptance checks. This does not claim to fix unrelated render texture, shader, AI cleanup, corpse equipment synchronization, or WTT human-player errors. Source is MIT licensed.

Version 1.0.2 fixes an observed activation failure: BepInEx loads its prepatched game assembly from memory, leaving `Assembly.Location` empty. The guard now pins `Assembly-CSharp.dll` under `BepInEx.Paths.ManagedPath` and the registered Fika headless plugin's disk location under `Paths.PluginPath`. It still verifies loaded assembly identities and the actual loaded native method IL. Empty/relative/outside paths, links, missing files and oversized references refuse activation visibly. A regression test loads a real managed PE from bytes, reproduces the empty-location failure, and verifies canonical reads and all refusal cases. Initializer entry and error/rethrow diagnostics remain active.

Version 1.0.3 bounds directory-link checks at BepInEx's trusted managed/plugin roots, preserving rejection of linked files or directories inside those trees while allowing Wine's mapped drive ancestors. Each refusal now identifies its bounded reason without printing private paths. Exact assembly and loaded IL hash checks remain mandatory. A mapped-ancestor regression fixture passes alongside the prior link-rejection cases; actual Wine activation remains an explicit integration check.

Version 1.0.4 pins the original game disk file separately from the actual SPT-prepatched loaded method. SPT's exact reviewed prepatch profile remaps metadata tokens, producing different raw method bytes. The build now requires an operator-owned prepatch dump and independently compares opcodes, resolved methods/fields/types, constants, normalized branch targets, locals and exception regions with the frozen original. Runtime still requires exact original disk and exact reviewed loaded IL hashes; mismatches report the specific contract and hash without private paths. Game dumps are private verification inputs, never source-release payloads.
