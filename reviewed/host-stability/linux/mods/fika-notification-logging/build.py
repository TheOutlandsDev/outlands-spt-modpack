#!/usr/bin/env python3
"""Build/test the owned logging correction against local pinned libraries; never deploy."""
import argparse
from datetime import datetime, timezone
import hashlib
import json
import os
from pathlib import Path
import subprocess

SOURCE = Path(__file__).resolve().parent
ROOT = SOURCE.parents[2]
NAME = "Outlands.FikaNotificationLogging"
FIKA_SHA256 = "64e01f21f0a460406d8ea24eb9fbedfbe2e10a973767ec6cbdda04626896e1d0"


def sha256(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def environment_path(name):
    value = os.environ.get(name)
    return Path(value).expanduser() if value else None


def run(command, environment):
    result = subprocess.run(command, env=environment, text=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    print(result.stdout, end="")
    result.check_returncode()
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--workspace", type=Path, default=environment_path("OUTLANDS_WORKSPACE"), help="Default path root; otherwise the original source workspace")
    parser.add_argument("--output", type=Path, default=environment_path("OUTLANDS_BUILD_OUTPUT"), help="Separate output directory (or OUTLANDS_BUILD_OUTPUT)")
    parser.add_argument("--runtime", "--spt-root", dest="spt_root", type=Path, default=environment_path("OUTLANDS_RUNTIME"), help="Operator-supplied compatible installation containing SPT/")
    parser.add_argument("--sdk-root", type=Path, default=environment_path("OUTLANDS_DOTNET_SDK"), help="SDK root containing sdk/9.0.316 and packs")
    parser.add_argument("--dotnet", type=Path, default=environment_path("OUTLANDS_DOTNET"), help="Matching dotnet executable")
    args = parser.parse_args()
    if args.output is None:
        parser.error("--output is required unless OUTLANDS_BUILD_OUTPUT is set")
    workspace = (args.workspace or ROOT).expanduser().resolve()
    output = args.output.expanduser().resolve()
    spt_root = (args.spt_root or workspace / "runtime").expanduser().resolve()
    sdk = (args.sdk_root or workspace / "MAINSPT/Tools/dotnet-sdk-9.0.316").expanduser().resolve()
    dotnet = (args.dotnet or workspace / "linux/dotnet/dotnet").expanduser().resolve()
    for protected in ((ROOT / "runtime").resolve(), spt_root, SOURCE, sdk):
        if output == protected or protected in output.parents or output in protected.parents:
            parser.error("Build output must not overlap source, SDK or game reference trees")
    core = spt_root / "SPT"
    fika_dir = core / "user/mods/fika-server"
    fika = fika_dir / "FikaServer.dll"
    if sha256(fika) != FIKA_SHA256:
        raise SystemExit("Unsupported FikaServer DLL hash; build/test require the unmodified pinned 2.2.4 release")
    compiler = sdk / "sdk/9.0.316/Roslyn/bincore/csc.dll"
    references = sorted((sdk / "packs/Microsoft.NETCore.App.Ref/9.0.18/ref/net9.0").glob("*.dll"))
    if not references or not compiler.is_file() or not dotnet.is_file():
        raise SystemExit("Pinned .NET SDK 9.0.316 / reference pack 9.0.18 or dotnet host is unavailable")
    references += [core / name for name in ("SPTarkov.Common.dll", "SPTarkov.DI.dll", "SPTarkov.Reflection.dll", "SPTarkov.Server.Core.dll", "SemanticVersioning.dll", "0Harmony.dll")]
    output.mkdir(parents=True, exist_ok=True)
    config = output / (NAME + ".Tests.runtimeconfig.json")
    config.write_text(json.dumps({"runtimeOptions": {"tfm": "net9.0", "frameworks": [
        {"name": "Microsoft.NETCore.App", "version": "9.0.17"},
        {"name": "Microsoft.AspNetCore.App", "version": "9.0.17"}]}}) + "\n")
    environment = dict(os.environ, COMPlus_ReadyToRun="0")
    logs = []
    for testing in (False, True):
        target = NAME + (".Tests" if testing else "")
        arguments = ["-nologo", "-nostdlib+", "-nullable:enable", "-langversion:latest", "-deterministic+",
                     "-pathmap:" + str(SOURCE) + "=/_/fika-notification-logging",
                     "-target:" + ("exe" if testing else "library"), "-out:" + str(output / (target + ".dll"))]
        arguments += ["-r:" + str(path) for path in references]
        if testing:
            arguments += ["-r:" + str(output / (NAME + ".dll")), "-r:" + str(fika)]
        arguments += [str(SOURCE / ("TestNotificationLogging.cs" if testing else "FikaNotificationLogging.cs"))]
        response = output / (target + ".rsp")
        response.write_text("\n".join('"' + arg + '"' for arg in arguments) + "\n")
        result = run([str(dotnet), "exec", "--runtimeconfig", str(config), str(compiler), "@" + str(response)], environment)
        logs.append(result.stdout)
    result = run([str(dotnet), str(output / (NAME + ".Tests.dll")), str(core), str(fika_dir), str(output)], environment)
    logs.append(result.stdout)
    (output / "test-output.txt").write_text("".join(logs))
    proof = {"schemaVersion": 1, "module": NAME, "version": "1.0.0", "builtAtUtc": datetime.now(timezone.utc).isoformat(),
             "spt": "4.0.13", "fikaRelease": "2.2.4", "fikaSha256": sha256(fika), "compilerSdk": "9.0.316", "compilerSha256": sha256(compiler),
             "serverReferences": [{"path": path.name, "sha256": sha256(path)} for path in references if path.parent == core],
             "source": [{"path": p.name, "sha256": sha256(p)} for p in sorted(SOURCE.glob("*")) if p.is_file()],
             "artifact": {"path": NAME + ".dll", "bytes": (output / (NAME + ".dll")).stat().st_size, "sha256": sha256(output / (NAME + ".dll"))},
             "actualDllTestsPassed": True, "testOutput": result.stdout.strip(), "deployed": False}
    (output / "build-proof.json").write_text(json.dumps(proof, indent=2) + "\n")
    print("SHA256 " + proof["artifact"]["sha256"])


if __name__ == "__main__":
    main()
