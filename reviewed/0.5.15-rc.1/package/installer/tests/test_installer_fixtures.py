#!/usr/bin/env python3
"""Exercise the shipped PowerShell installer on small, synthetic idle-host fixtures.

No game files, downloads, live processes or installed profiles are used. This
tests control flow and backups; it does not replace full Windows/game testing.
"""
import argparse
import copy
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import zipfile

INSTALLER = Path(__file__).resolve().parents[1]


def sha(data):
    return hashlib.sha256(data).hexdigest()


def write_json(path, value):
    path.write_text(json.dumps(value, indent=2) + "\n")


def set_value(document, path, value):
    if not path:
        return copy.deepcopy(value)
    key, *rest = path
    if isinstance(key, int):
        if document is None:
            document = []
        while len(document) <= key:
            document.append(None)
        document[key] = set_value(document[key], rest, value)
    else:
        if document is None:
            document = {}
        document[key] = set_value(document.get(key), rest, value)
    return document


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--pwsh", required=True, type=Path)
    parser.add_argument("--report", required=True, type=Path)
    args = parser.parse_args()
    passed = []
    with tempfile.TemporaryDirectory(prefix="outlands-installer-") as temp:
        root = Path(temp)
        package = root / "installer"
        package.mkdir()
        for name in ("Outlands-Setup.ps1", "Install-Outlands-Authors.ps1", "Apply-Outlands-Gameplay.ps1",
                     "base-config-overrides.json", "README.md", "PLAYING.md", "mod-downloads.json", "build.json"):
            shutil.copy2(INSTALLER / name, package / name)
        wrapper = root / "invoke.ps1"
        wrapper.write_text('''param([string]$Script,[string]$ArgumentsJson,[switch]$Busy)
$ErrorActionPreference='Stop'
if($Busy){function global:Get-Process {[PSCustomObject]@{ProcessName='SPT.Server'}}}
else {function global:Get-Process {}}
$values=ConvertFrom-Json -InputObject $ArgumentsJson -AsHashtable
& $Script @values
exit $LASTEXITCODE
''')

        def run(script, parameters, success=True, busy=False, contains=None):
            result = subprocess.run([str(args.pwsh.resolve()), "-NoLogo", "-NoProfile", "-File", str(wrapper),
                                     "-Script", str(package / script), "-ArgumentsJson", json.dumps(parameters),
                                     *(["-Busy"] if busy else [])], text=True, capture_output=True,
                                    env=dict(os.environ, LOCALAPPDATA=str(root / "local")), timeout=45)
            if (result.returncode == 0) != success or (contains and contains not in result.stdout + result.stderr):
                raise AssertionError(f"Unexpected result for {script} {parameters}: {result.returncode}\n{result.stdout}\n{result.stderr}")
            return result.stdout

        def row(path, data, mode="client"):
            return {"path": path, "sha256": sha(data), "size": len(data), "mode": mode,
                    "component": "synthetic-test", "provider": {"kind": "bundled-owned", "file": "owner-payload/" + path}}

        content = {"BepInEx/plugins/Example/Example.dll": b"synthetic current client DLL\n",
                   "Example/settings.json": b'{"synthetic":true}\n',
                   "SPT/user/mods/Example/Example.dll": b"synthetic server DLL\n"}
        rows = [row(path, data, "server" if path.startswith("SPT/") else "client") for path, data in content.items()]
        lock = {"version": "fixture", "files": rows}
        write_json(package / "setup-lock.json", lock)
        write_json(package / "download-plan.json", {**lock, "sources": [], "builds": {"projects": []}})
        base = {"EscapeFromTarkov.exe": b"synthetic compatible EFT\n", "SPT/SPT.Server.exe": b"synthetic compatible SPT\n"}
        write_json(package / "base-prerequisites.json", [row(path, data) for path, data in base.items()])
        old_path = "BepInEx/plugins/Old/Old.dll"
        old_bytes = b"synthetic obsolete DLL\n"
        write_json(package / "legacy-0.4.0-lock.json", {"files": [row(old_path, old_bytes)]})
        with zipfile.ZipFile(package / "owner-layer.zip", "w") as archive:
            for item in rows:
                archive.writestr(item["provider"]["file"], content[item["path"]])
        donor = root / "donor"
        donor.mkdir()
        for item in rows:
            path = donor / item["path"]
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(content[item["path"]])
        stage = root / "assembled"
        run("Outlands-Setup.ps1", {"Action": "Assemble", "Mode": "SelfHost", "DonorRoot": [str(donor)], "Destination": str(stage)})
        assert all((stage / "payload" / p).read_bytes() == data for p, data in content.items())
        shutil.copytree(stage / "payload", package / "payload")
        passed.append("Exact-hash local donor assembly")
        for mode in ("Client", "SelfHost"):
            out = run("Install-Outlands-Authors.ps1", {"Action": "Plan", "Mode": mode})
            assert json.loads(out)["required_files"] == (2 if mode == "Client" else 3)
            cache = root / ("cache-" + mode)
            run("Install-Outlands-Authors.ps1", {"Action": "Assemble", "Mode": mode, "CacheRoot": str(cache), "NoDownload": True})
            report = json.loads((cache / ("report-" + mode + ".json")).read_text())
            assert report["ready"] and report["verified_files"] == (2 if mode == "Client" else 3)
        passed.append("Author installer plan and bundled-payload assembly for both roles without downloads")

        patches = json.loads((package / "base-config-overrides.json").read_text())

        def game(name):
            target = root / name
            for path, data in base.items():
                dest = target / path
                dest.parent.mkdir(parents=True, exist_ok=True)
                dest.write_bytes(data)
            for spec in patches["files"]:
                doc = {"unrelatedSentinel": "retain"}
                for change in spec["changes"]:
                    doc = set_value(doc, change["path"], change["expected"])
                dest = target / spec["path"]
                dest.parent.mkdir(parents=True, exist_ok=True)
                write_json(dest, doc)
            profile = target / "SPT/user/profiles/synthetic.json"
            profile.parent.mkdir(parents=True, exist_ok=True)
            profile.write_text('{"syntheticProfile":"retain unchanged"}\n')
            return target

        def snapshot(target):
            return {str(p.relative_to(target)): sha(p.read_bytes()) for p in target.rglob("*") if p.is_file()}

        target = game("client")
        initial = snapshot(target)
        common = {"Action": "Install", "SptRoot": str(target)}
        run("Outlands-Setup.ps1", common, contains='"preview": true')
        assert snapshot(target) == initial
        passed.append("Install preview performs no writes")
        old = target / old_path
        old.parent.mkdir(parents=True)
        old.write_bytes(old_bytes)
        current = target / rows[0]["path"]
        current.parent.mkdir(parents=True)
        current.write_bytes(b"previous client bytes")
        run("Outlands-Setup.ps1", {**common, "Apply": True})
        assert not old.exists() and current.read_bytes() == content[rows[0]["path"]]
        backups = list((target / "Outlands-backups").iterdir())
        assert len(backups) == 1
        backup = backups[0]
        assert (backup / old_path).read_bytes() == old_bytes
        assert (backup / rows[0]["path"]).read_bytes() == b"previous client bytes"
        assert (backup / "SPT/user/profiles/synthetic.json").read_bytes() == (target / "SPT/user/profiles/synthetic.json").read_bytes()
        assert not (target / "SPT/user/mods/Example/Example.dll").exists()
        run("Outlands-Setup.ps1", {"Action": "Audit", "SptRoot": str(target)})
        passed.append("Client install backs up profiles/overwrites, quarantines exact obsolete files, excludes server role and audits cleanly")
        before = {p: (target / p).read_bytes() for p in content if not p.startswith("SPT/")}
        run("Outlands-Setup.ps1", {**common, "Apply": True})
        assert all((target / p).read_bytes() == data for p, data in before.items())
        passed.append("Repeated Client install retains identical payload bytes")

        for kind in ("busy", "base", "extra", "modified-obsolete", "corrupt-payload", "linked-target"):
            bad = game("negative-" + kind)
            if kind == "base":
                (bad / "EscapeFromTarkov.exe").write_bytes(b"wrong base")
            if kind in ("extra", "modified-obsolete"):
                f = bad / (old_path if kind == "modified-obsolete" else "BepInEx/plugins/Unknown.dll")
                f.parent.mkdir(parents=True, exist_ok=True)
                f.write_bytes(b"unknown modified DLL")
            if kind == "linked-target":
                (bad / "BepInEx").symlink_to(donor / "BepInEx", target_is_directory=True)
            payload = package / "payload" / rows[0]["path"]
            original = payload.read_bytes()
            if kind == "corrupt-payload":
                payload.write_bytes(b"wrong payload")
            before = snapshot(bad)
            run("Outlands-Setup.ps1", {"Action": "Install", "SptRoot": str(bad), "Apply": True}, success=False, busy=kind == "busy")
            assert snapshot(bad) == before
            payload.write_bytes(original)
            passed.append(kind + " refuses before changing the fixture installation")

        host = game("selfhost")
        original_configs = {s["path"]: (host / s["path"]).read_bytes() for s in patches["files"]}
        run("Outlands-Setup.ps1", {"Action": "Install", "Mode": "SelfHost", "SptRoot": str(host), "Apply": True})
        run("Outlands-Setup.ps1", {"Action": "Audit", "Mode": "SelfHost", "SptRoot": str(host)})
        run("Apply-Outlands-Gameplay.ps1", {"SptRoot": str(host), "Check": True})
        for spec in patches["files"]:
            actual = json.loads((host / spec["path"]).read_text())
            expected = json.loads(original_configs[spec["path"]])
            for change in spec["changes"]:
                expected = set_value(expected, change["path"], change["value"])
            assert actual == expected and actual["unrelatedSentinel"] == "retain"
            assert any(p.read_bytes() == original_configs[spec["path"]] for p in (host / "Outlands-backups").rglob(Path(spec["path"]).name))
        before = snapshot(host)
        run("Apply-Outlands-Gameplay.ps1", {"SptRoot": str(host), "Apply": True})
        assert snapshot(host) == before
        passed.append("SelfHost install/audit, all 18 gameplay leaves, verified original-config backups, unrelated fields and idempotence")
        drift = game("unknown-gameplay")
        weather = drift / patches["files"][0]["path"]
        doc = json.loads(weather.read_text()); doc["overrideSeason"] = 99; write_json(weather, doc)
        before = snapshot(drift)
        run("Outlands-Setup.ps1", {"Action": "Install", "Mode": "SelfHost", "SptRoot": str(drift), "Apply": True}, success=False)
        assert snapshot(drift) == before
        passed.append("Unknown gameplay settings refuse before mod installation")
    report = {"schemaVersion": 1, "scope": "Synthetic fixtures with shipped PowerShell scripts; process inventory mocked only in isolated child PowerShell",
              "passed": passed, "checks": len(passed), "liveFilesChanged": False,
              "fullWindowsInstallTested": False, "thirdPartyDownloadsRepeated": False, "gameplayTested": False}
    args.report.parent.mkdir(parents=True, exist_ok=True)
    write_json(args.report, report)
    print(f"{len(passed)} installer fixture scenarios passed")


if __name__ == "__main__":
    main()
