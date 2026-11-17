#!/usr/bin/env python3
"""Build reviewed server modules against an operator-supplied SPT 4.0.13 tree.

No downloads or deployment. Requires .NET SDK 9.0.316 reference pack 9.0.18
and a .NET 9 host with Microsoft.AspNetCore.App. Outputs remain in --output.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[1]
PROJECTS = {
    "AiPopulationTuning": ("custom-tools/AiPopulationTuning", "Codex.AiPopulationTuning", "0.2.1"),
    "OpenScavTransits": ("custom-tools/OpenScavTransits", "Codex.OpenScavTransits", "0.2.2"),
    "LiveContent": ("host-kit/player-dashboard/mods/live-content", "Outlands.LiveContent", "1.3.1"),
    "SeasonalDateBoundary": ("custom-tools/SeasonalDateBoundary", "Outlands.SeasonalDateBoundary", "1.0.0"),
}


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project", choices=["all", *PROJECTS], default="all")
    parser.add_argument("--spt-root", type=Path, required=True)
    parser.add_argument("--sdk-root", type=Path, required=True)
    parser.add_argument("--dotnet", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--test", action="store_true")
    args = parser.parse_args()
    core = args.spt_root.resolve() / "SPT"
    sdk = args.sdk_root.resolve()
    dotnet = args.dotnet.resolve()
    output = args.output.resolve()
    # Never permit generated output in an installed game tree or the source tree.
    for protected in (args.spt_root.resolve(), ROOT):
        if output == protected or protected in output.parents:
            parser.error("--output must be outside the SPT and candidate source trees")
    csc = sdk / "sdk/9.0.316/Roslyn/bincore/csc.dll"
    refs = sorted((sdk / "packs/Microsoft.NETCore.App.Ref/9.0.18/ref/net9.0").glob("*.dll"))
    refs += [core / n for n in ("SPTarkov.Common.dll", "SPTarkov.DI.dll",
             "SPTarkov.Reflection.dll", "SPTarkov.Server.Core.dll", "SemanticVersioning.dll", "0Harmony.dll")]
    if len(refs) < 100 or not all(p.is_file() for p in [csc, dotnet, *refs]):
        parser.error("Missing pinned compiler/reference pack or compatible SPT libraries")
    output.mkdir(parents=True, exist_ok=True)
    env = dict(os.environ, COMPlus_ReadyToRun="0")
    results = []
    selected = PROJECTS if args.project == "all" else {args.project: PROJECTS[args.project]}
    for key, (relative, assembly, version) in selected.items():
        source = ROOT / relative
        folder = output / key
        folder.mkdir(exist_ok=True)
        config = folder / (assembly + ".Tests.runtimeconfig.json")
        config.write_text(json.dumps({"runtimeOptions": {"tfm": "net9.0", "frameworks": [
            {"name": "Microsoft.NETCore.App", "version": "9.0.17"},
            {"name": "Microsoft.AspNetCore.App", "version": "9.0.17"}]}}) + "\n")
        usings = folder / "GlobalUsings.cs"
        usings.write_text("\n".join("global using " + n + ";" for n in
            ["System", "System.Collections.Generic", "System.IO", "System.Linq", "System.Net.Http",
             "System.Threading", "System.Threading.Tasks"]) + "\n")
        project_refs = list(refs)
        if key == "LiveContent":
            project_refs += [core / "user/mods/fika-server" / n for n in ("FikaServer.dll", "FikaShared.dll")]
        if not all(p.is_file() for p in project_refs):
            raise SystemExit("Missing Fika server reference")
        if key in ("AiPopulationTuning", "OpenScavTransits"):
            sources = sorted((source / "src" / assembly).glob("*.cs"))
            sources += [usings]
            test = source / "tests" / ("TestPopulation.cs" if key == "AiPopulationTuning" else "TestTraderAvailability.cs")
            test_args = ([str(args.spt_root.resolve()), str(source / "config/config.json")]
                         if key == "AiPopulationTuning" else [str(source / "config/config.json"), str(args.spt_root.resolve())])
        else:
            sources = [source / ("LiveContent.cs" if key == "LiveContent" else "SeasonalDateBoundary.cs")]
            test = source / ("TestPolicy.cs" if key == "LiveContent" else "TestBoundary.cs")
            test_args = [str(args.spt_root.resolve() if key == "LiveContent" else core)]

        def compile_to(name, inputs, extra=(), executable=False):
            arguments = ["-nologo", "-nostdlib+", "-nullable:enable", "-langversion:latest", "-deterministic+",
                         "-pathmap:" + str(ROOT) + "=/_/outlands," + str(output) + "=/_/build",
                         "-target:" + ("exe" if executable else "library"),
                         "-out:" + str(folder / (name + ".dll"))]
            arguments += ["-r:" + str(p) for p in [*project_refs, *extra]]
            arguments += [str(p) for p in inputs]
            response = folder / (name + ".rsp")
            response.write_text("\n".join('"' + a + '"' for a in arguments) + "\n")
            subprocess.run([str(dotnet), "exec", "--runtimeconfig", str(config), str(csc), "@" + str(response)],
                           check=True, env=env)

        compile_to(assembly, sources)
        test_output = None
        if args.test:
            # Population/trader helpers are internal: exercise the same source in test assemblies.
            inputs = [*sources, test] if key in ("AiPopulationTuning", "OpenScavTransits") else [test]
            extra = [] if key in ("AiPopulationTuning", "OpenScavTransits") else [folder / (assembly + ".dll")]
            compile_to(assembly + ".Tests", inputs, extra, executable=True)
            result = subprocess.run([str(dotnet), str(folder / (assembly + ".Tests.dll")), *test_args],
                                    check=True, env=env, capture_output=True, text=True)
            test_output = result.stdout.strip()
            print(test_output)
        artifact = folder / (assembly + ".dll")
        results.append({"project": key, "componentVersion": version,
                        "artifact": str(artifact.relative_to(output)), "sha256": digest(artifact),
                        "bytes": artifact.stat().st_size, "testOutput": test_output,
                        "testSource": {"path": str(test.relative_to(ROOT)), "sha256": digest(test)},
                        "sources": [{"path": str(p.relative_to(ROOT)), "sha256": digest(p)}
                                    for p in sources if p != usings]})
        print(assembly + " SHA256 " + digest(artifact))
    report = {"schemaVersion": 1, "compiler": {"sdk": "9.0.316", "referencePack": "9.0.18",
              "cscSha256": digest(csc)}, "sptReferences": [{"name": p.name, "sha256": digest(p)} for p in refs if p.parent == core],
              "buildOptions": {"deterministic": True, "sourcePathMap": "/_/outlands", "generatedSourcePathMap": "/_/build", "nullable": "enable", "languageVersion": "latest"},
              "fikaReferences": [{"name": p.name, "sha256": digest(p)} for p in (core / "user/mods/fika-server").glob("Fika*.dll")],
              "projects": results, "deployed": False}
    (output / "build-results.json").write_text(json.dumps(report, indent=2) + "\n")


if __name__ == "__main__":
    main()
