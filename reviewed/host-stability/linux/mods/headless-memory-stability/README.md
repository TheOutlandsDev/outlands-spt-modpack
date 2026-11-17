# Headless automatic GC stability 1.0.1

This separate host-only plugin addresses managed memory accumulation when Fika Headless disables Unity garbage collection during raids. The observed Customs process was killed by global host OOM while its managed heap grew from about 4.5 to 8.3 GB with no recorded collection. Render warnings are a separate problem.

Frozen Fika Headless 1.4.13 disables GC during `HeadlessGame.RunMemoryCleanup`. Its periodic `Update` also enables GC briefly for a 1 ms incremental slice, then disables it again; the configured 30 minute interval is longer than the failed raid. This guard runs **after** both native methods, preserving every cleanup call. It changes only `GarbageCollector.Mode.Disabled` to `Enabled`, permitting Unity's normal automatic collector. It preserves `Enabled` and explicitly `Manual` modes and does not call full/incremental collection, unload assets, alter the OOM killer, change bots, or affect human client GC.

The Update postfix requires reference equality with the actual live `FikaHeadlessPlugin.Instance`; cleanup requires the actual headless singleton and the frozen headless game callback. A raid-phase filter is intentionally absent: native cleanup disables collection before every phase necessarily reports in-raid. The hot path has one GC mode read with no allocation or repeated setter when enabled. Restoration counts are in memory; transition logging is limited to one message per 60 seconds. Existing raid diagnostics record heap and collection deltas.

GUID: `outlands.headless-memory-stability`. Installation path: `BepInEx/plugins/OutlandsHeadlessMemoryStability/Outlands.HeadlessMemoryStability.dll`. The separate human exclusion/CRC policy must be integrated by the deployer. Build never installs or restarts.

Build with Python 3, a .NET 9 host, SDK 9.0.316/reference pack 9.0.18, and legally obtained operator-provided game/SPT/Fika libraries. Supply an operator-owned dump produced by the exact sibling `headless-render-stability/PREPATCH-PROFILE.json`; the helper verifies its complete hash and semantic contracts. No libraries or dump are downloaded or supplied with this source.

```sh
python3 path/to/headless-memory-stability/build.py \
  --runtime /path/to/compatible-installation \
  --sdk-root /path/to/dotnet-sdk-9.0.316 \
  --dotnet /path/to/dotnet \
  --prepatched-game /path/to/private-prepatch-dump/Assembly-CSharp.dll \
  --output /path/to/separate/memory-build
```

Each path also accepts an environment default: `--workspace` / `OUTLANDS_WORKSPACE`, `--runtime` (alias `--spt-root`) / `OUTLANDS_RUNTIME`, `--sdk-root` / `OUTLANDS_DOTNET_SDK`, `--dotnet` / `OUTLANDS_DOTNET`, `--output` / `OUTLANDS_BUILD_OUTPUT`, and `--prepatched-game` (alias `--prepatched-dump`) / `OUTLANDS_PREPATCHED_GAME`. Explicit options override environment values. Without overrides, the original layout remains `<workspace>/runtime`, `<workspace>/MAINSPT/Tools/dotnet-sdk-9.0.316` and `<workspace>/linux/dotnet/dotnet`; workspace defaults to the original source workspace. Output and dump paths must be supplied. Output overlapping game, SDK or module source trees is refused. On Windows use your `dotnet.exe` and local paths.

Keep the complete sibling `../headless-render-stability` source folder: this builder compiles its `ReferenceFiles.cs` and `SemanticBody.cs` and reads `PREPATCH-PROFILE.json`. No runtime render-DLL dependency is introduced. Disk hashes, loaded identities and exact loaded native/Fika method IL must match before patching. The game, Fika Headless and Fika Core build references are pinned. Tests execute the production postfixes with managed Unity/Fika test doubles and inspect the frozen native lifecycle. Actual Unity activation, a raid memory plateau/RSS measurement and acceptable hitches remain explicit acceptance checks; enabling automatic GC trades potential collection pauses for reclaiming temporary allocations. MIT covers authored source only. Publish only authored source or the reviewed authored plugin DLL; output can contain separately licensed reference libraries. Never publish the game dump, runtime or whole build output.

Version 1.0.1 keeps the original game disk hash and separately pins the actual SPT-prepatched native memory setter IL; Fika Update/cleanup loaded IL pins are unchanged. Metadata-token remapping is validated against an operator-owned prepatch dump by normalized opcode/resolved-member/control-flow/local/handler comparison. Failure logs identify disk versus loaded-method mismatches explicitly. This does not weaken hash validation or patch the native memory setter; that setter remains a causal contract check.
