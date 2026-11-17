#!/usr/bin/env python3
"""Build and test the exact frozen headless guard; never install or restart."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess

SOURCE = Path(__file__).resolve().parent
ROOT = SOURCE.parents[2]
PINS = {
    "EscapeFromTarkov_Data/Managed/Assembly-CSharp.dll": "faef6f0b9f142f9d047495ec3dccfd5d6974ac048368dc7045955cf54b117982",
    "BepInEx/plugins/Fika/Fika.Headless.dll": "91f3830609a659a0b54ea90c9f5dd2929807ce72c2edb3cc2b07992f74048dd3",
}


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def environment_path(name):
    value = os.environ.get(name)
    return Path(value).expanduser() if value else None


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--workspace", type=Path, default=environment_path("OUTLANDS_WORKSPACE"), help="Default path root; otherwise the original source workspace")
    parser.add_argument("--output", type=Path, default=environment_path("OUTLANDS_BUILD_OUTPUT"), help="Separate output directory (or OUTLANDS_BUILD_OUTPUT)")
    parser.add_argument("--runtime", "--spt-root", dest="runtime", type=Path, default=environment_path("OUTLANDS_RUNTIME"), help="Operator-supplied compatible game/SPT installation")
    parser.add_argument("--sdk-root", type=Path, default=environment_path("OUTLANDS_DOTNET_SDK"), help="SDK root containing sdk/9.0.316 and packs")
    parser.add_argument("--dotnet", type=Path, default=environment_path("OUTLANDS_DOTNET"), help="Matching dotnet executable")
    parser.add_argument("--prepatched-game", "--prepatched-dump", dest="prepatched_game", type=Path, default=environment_path("OUTLANDS_PREPATCHED_GAME"), help="Owned Assembly-CSharp dump from the reviewed complete SPT prepatch profile")
    args = parser.parse_args()
    if args.output is None or args.prepatched_game is None:
        parser.error("--output and --prepatched-game are required unless their OUTLANDS_* environment paths are set")
    workspace = (args.workspace or ROOT).expanduser().resolve()
    output = args.output.expanduser().resolve()
    runtime = (args.runtime or workspace / "runtime").expanduser().resolve()
    sdk = (args.sdk_root or workspace / "MAINSPT/Tools/dotnet-sdk-9.0.316").expanduser().resolve()
    dotnet = (args.dotnet or workspace / "linux/dotnet/dotnet").expanduser().resolve()
    prepatched_game = args.prepatched_game.expanduser().resolve()
    live = (ROOT / "runtime").resolve()
    for protected in (live, runtime, SOURCE, sdk):
        if output == protected or protected in output.parents or output in protected.parents:
            parser.error("Build output must not overlap source, SDK or game reference trees")
    compiler = sdk / "sdk/9.0.316/Roslyn/bincore/csc.dll"
    reference_pack = sdk / "packs/Microsoft.NETCore.App.Ref/9.0.18/ref/net9.0"
    if not dotnet.is_file() or not compiler.is_file() or not reference_pack.is_dir():
        parser.error("Pinned .NET SDK 9.0.316 / reference pack 9.0.18 or dotnet host is unavailable")
    for relative, expected in PINS.items():
        if digest(runtime / relative) != expected:
            raise SystemExit("Frozen reference mismatch: " + relative)
    profile = json.loads((SOURCE / "PREPATCH-PROFILE.json").read_text())
    for folder, key in (("patchers", "patcherFiles"), ("plugins", "pluginPresenceFiles")):
        for relative, expected in profile[key].items():
            if digest(runtime / "BepInEx" / folder / relative) != expected:
                raise SystemExit("Reviewed SPT prepatch input mismatch: " + relative)
    if digest(prepatched_game) != profile["proof"]["patchedAssemblySha256"]:
        raise SystemExit("Reviewed SPT prepatch dump mismatch")
    output.mkdir(parents=True, exist_ok=True)
    config = output / "tests.runtimeconfig.json"
    config.write_text(json.dumps({"runtimeOptions": {"tfm": "net9.0", "framework": {"name": "Microsoft.NETCore.App", "version": "9.0.17"}}}) + "\n")
    environment = dict(os.environ, COMPlus_ReadyToRun="0")
    records = []

    def run(arguments):
        result = subprocess.run(arguments, env=environment, text=True, capture_output=True)
        if result.stdout.strip():
            print(result.stdout.strip())
        if result.stderr.strip():
            print(result.stderr.strip())
        result.check_returncode()
        return result.stdout.strip()

    def compile_target(name, files, references, executable=False):
        arguments = ["-nologo", "-langversion:latest", "-deterministic+", "-nostdlib+", "-optimize+", "-target:" + ("exe" if executable else "library"), "-out:" + str(output / (name + ".dll"))]
        arguments += ["-r:" + str(path) for path in references]
        arguments += [str(SOURCE / name) for name in files]
        response = output / (name + ".rsp")
        response.write_text("\n".join('"' + argument + '"' for argument in arguments) + "\n")
        run([str(dotnet), "exec", "--runtimeconfig", str(config), str(compiler), "@" + str(response)])

    managed = runtime / "EscapeFromTarkov_Data/Managed"
    references = [managed / name for name in ["mscorlib.dll", "System.dll", "System.Core.dll", "netstandard.dll", "Assembly-CSharp.dll", "UnityEngine.dll", "UnityEngine.CoreModule.dll"]]
    references += [runtime / "BepInEx/core" / name for name in ["BepInEx.dll", "0Harmony.dll"]]
    references += [runtime / "BepInEx/plugins/Fika/Fika.Headless.dll"]
    artifact = "Outlands.HeadlessRenderStability"
    compile_target(artifact, ["Plugin.cs", "LifecycleGuard.cs", "NativePins.cs", "NativeContract.cs", "ReferenceFiles.cs"], references)
    net_references = sorted(reference_pack.glob("*.dll"))
    compile_target("TestPrefix", ["LifecycleGuard.cs", "NativePins.cs", "TestPrefix.cs"], net_references, True)
    records.append(run([str(dotnet), "exec", "--runtimeconfig", str(config), str(output / "TestPrefix.dll")]))
    compile_target("TestReferenceFiles", ["NativePins.cs", "ReferenceFiles.cs", "TestReferenceFiles.cs"], net_references, True)
    records.append(run([str(dotnet), "exec", "--runtimeconfig", str(config), str(output / "TestReferenceFiles.dll"), str(output / "reference-file-tests")]))
    cecil = runtime / "SPT/Mono.Cecil.dll"
    (output / "Mono.Cecil.dll").write_bytes(cecil.read_bytes())
    compile_target("InspectContracts", ["NativePins.cs", "SemanticBody.cs", "InspectContracts.cs"], net_references + [cecil], True)
    records.append(run([str(dotnet), "exec", "--runtimeconfig", str(config), str(output / "InspectContracts.dll"), str(managed / "Assembly-CSharp.dll"), str(runtime / "BepInEx/plugins/Fika/Fika.Headless.dll"), str(output / (artifact + ".dll")), str(prepatched_game)]))
    report = {
        "schemaVersion": 1,
        "plugin": {"guid": "outlands.headless-render-stability", "version": "1.0.4", "path": "BepInEx/plugins/OutlandsHeadlessRenderStability/" + artifact + ".dll", "sha256": digest(output / (artifact + ".dll"))},
        "frozenReferences": PINS,
        "originalDiskMethodIlSha256": "8e47334a7a182ceb238d318626fb86efaea1dabac3ace436e01178712746a43e",
        "expectedLoadedMethodIlSha256": "91212f98ae0965473efff2a23da7e5e1709963e8fa9f3bd624f61d707dff3329",
        "reviewedPrepatchedAssemblySha256": digest(prepatched_game),
        "prepatchProfileSha256": digest(SOURCE / "PREPATCH-PROFILE.json"),
        "twoFreshUnityPrepatchProof": profile["proof"],
        "sources": {path.name: digest(path) for path in sorted(SOURCE.iterdir()) if path.is_file()},
        "compileReferences": {str(path.relative_to(runtime)): digest(path) for path in references},
        "tooling": {"compiler": "dotnet-sdk-9.0.316/Roslyn/csc.dll", "compilerSha256": digest(sdk / "sdk/9.0.316/Roslyn/bincore/csc.dll"), "testRuntime": ".NET 9.0.17", "referencePack": "Microsoft.NETCore.App.Ref 9.0.18"},
        "tests": records,
        "acceptance": {"compiledAgainstInstalledFrozenLibraries": True, "managedProductionPrefixTests": True, "frozenNativeContractInspection": True, "wrongContractRefusal": True, "actualUnityDestroyedObjectTest": False, "isolatedCustomsRaid": False, "deployed": False},
    }
    (output / "BUILD-REPORT.json").write_text(json.dumps(report, indent=2) + "\n")
    print("Plugin SHA256 " + report["plugin"]["sha256"])


if __name__ == "__main__":
    main()
