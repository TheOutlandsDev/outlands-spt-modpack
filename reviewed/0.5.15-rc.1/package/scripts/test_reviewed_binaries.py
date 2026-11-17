#!/usr/bin/env python3
"""Invoke actual packaged server DLL methods without starting or modifying SPT."""
import argparse
import json
import os
from pathlib import Path
import subprocess
import zipfile

ROOT = Path(__file__).resolve().parents[1]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("spt-root", "sdk-root", "dotnet", "output"):
        parser.add_argument("--" + name, required=True, type=Path)
    args = parser.parse_args()
    output = args.output.resolve()
    for protected in (ROOT, args.spt_root.resolve()):
        if output == protected or protected in output.parents:
            parser.error("Output must be outside source and SPT trees")
    output.mkdir(parents=True, exist_ok=True)
    core = args.spt_root.resolve() / "SPT"
    sdk = args.sdk_root.resolve()
    dotnet = args.dotnet.resolve()
    targets = {
        "ai.dll": "SPT/user/mods/zzz-CodexAiPopulationTuning/Codex.AiPopulationTuning.dll",
        "ai.json": "SPT/user/mods/zzz-CodexAiPopulationTuning/config/config.json",
        "calendar.dll": "SPT/user/mods/zzz-OutlandsLiveContent/Outlands.LiveContent.dll",
        "traders.dll": "SPT/user/mods/zzz-CodexOpenScavTransits/Codex.OpenScavTransits.dll",
        "traders.json": "SPT/user/mods/zzz-CodexOpenScavTransits/config/config.json",
    }
    lock = json.loads((ROOT / "installer/setup-lock.json").read_text())
    with zipfile.ZipFile(ROOT / "installer/owner-layer.zip") as archive:
        for name, path in targets.items():
            row = next(r for r in lock["files"] if r["path"] == path)
            (output / name).write_bytes(archive.read(row["provider"]["file"]))
    refs = sorted((sdk / "packs/Microsoft.NETCore.App.Ref/9.0.18/ref/net9.0").glob("*.dll"))
    refs += [core / n for n in ("SPTarkov.Common.dll", "SPTarkov.DI.dll", "SPTarkov.Reflection.dll",
                              "SPTarkov.Server.Core.dll", "SemanticVersioning.dll", "0Harmony.dll")]
    if len(refs) < 100 or any(not p.is_file() for p in refs):
        parser.error("Pinned references are missing")
    config = output / "TestReviewedBinaries.runtimeconfig.json"
    config.write_text(json.dumps({"runtimeOptions": {"tfm": "net9.0", "frameworks": [
        {"name": "Microsoft.NETCore.App", "version": "9.0.17"},
        {"name": "Microsoft.AspNetCore.App", "version": "9.0.17"}]}}))
    compiler_args = ["-nologo", "-nullable:enable", "-langversion:latest", "-deterministic+", "-target:exe",
                     "-out:" + str(output / "TestReviewedBinaries.dll")]
    compiler_args += ["-r:" + str(p) for p in refs]
    compiler_args += [str(ROOT / "installer/tests/TestReviewedBinaries.cs")]
    response = output / "compiler.rsp"
    response.write_text("\n".join('"' + a + '"' for a in compiler_args) + "\n")
    env = dict(os.environ, COMPlus_ReadyToRun="0")
    subprocess.run([str(dotnet), "exec", "--runtimeconfig", str(config),
                    str(sdk / "sdk/9.0.316/Roslyn/bincore/csc.dll"), "@" + str(response)], check=True, env=env)
    def reference(name):
        return str(args.spt_root.resolve() / targets[name])
    parameters = [str(core), str(output / "ai.dll"), str(output / "ai.json"), reference("ai.dll"), reference("ai.json"),
                  str(output / "calendar.dll"), reference("calendar.dll"), str(output / "traders.dll"),
                  str(output / "traders.json"), reference("traders.dll"), reference("traders.json")]
    result = subprocess.run([str(dotnet), str(output / "TestReviewedBinaries.dll"), *parameters],
                            check=True, text=True, capture_output=True, env=env)
    report = json.loads(result.stdout)
    for component in ("Population", "GroundZero", "Calendar", "Traders"):
        if report["candidate" + component] != report["reference" + component]:
            raise SystemExit("Candidate and reviewed reference differ: " + component)
    traders = report["candidateTraders"]
    assert traders["rulesWithRefAvailable"] == traders["configuredMapRules"] == 20
    assert traders["customsTraderNames"] == ["Fence", "Prapor", "Ref", "Skier"]
    for part in ("candidatePopulation", "candidateGroundZero"):
        assert all(w["ignoreSharedBotCap"] is True for w in report[part].values())
    assert report["candidateCalendar"]["ignoreSharedBotCap"] is True
    report.update(passed=True, liveFilesChanged=False, gameplayTested=False)
    (output / "reviewed-binaries-results.json").write_text(json.dumps(report, indent=2) + "\n")
    print("Packaged DLL policy checks and reviewed-reference comparisons passed")


if __name__ == "__main__":
    main()
