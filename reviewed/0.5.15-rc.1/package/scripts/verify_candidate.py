#!/usr/bin/env python3
"""Verify candidate inventory, provenance, roles, hashes and optional baseline delta."""
import argparse
import collections
import hashlib
import io
import json
from pathlib import Path, PurePosixPath
import re
from urllib.parse import unquote
import zipfile

ROOT = Path(__file__).resolve().parents[1]
VERSION = "0.5.15-rc.1"
BASELINE_SHA256 = "33265ea059877df44237a4a467d4a2fd59ce6cbe438dd209db59faa6cd60c946"


def sha(data):
    return hashlib.sha256(data).hexdigest()


def read(path):
    return json.loads((ROOT / path).read_text())


def require(ok, reason):
    if not ok:
        raise ValueError(reason)


def safe(path):
    p = PurePosixPath(path)
    return not p.is_absolute() and ".." not in p.parts and not re.search(r"[:\\\r\n]", path)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--baseline-zip", type=Path)
    parser.add_argument("--report", type=Path)
    args = parser.parse_args()
    lock, plan = read("installer/setup-lock.json"), read("installer/download-plan.json")
    require(lock["version"] == plan["version"] == VERSION, "Plan/lock version mismatch")
    require(lock["files"] == plan["files"], "Plan/lock inventory mismatch")
    rows = lock["files"]
    require(len(rows) == 2510 and sum(x["mode"] == "client" for x in rows) == 356, "Unexpected role counts")
    require(len({x["path"].lower() for x in rows}) == len(rows), "Duplicate/case-colliding paths")
    require(all(safe(x["path"]) and re.fullmatch("[a-f0-9]{64}", x["sha256"]) and x["size"] > 0 for x in rows), "Unsafe or unpinned inventory")
    bundled = [x for x in rows if x["provider"]["kind"] in ("settings", "bundled-owned", "bundled-licensed")]
    require(len(bundled) == 352, "Unexpected bundled scope")
    with zipfile.ZipFile(ROOT / "installer/owner-layer.zip") as archive:
        require(archive.testzip() is None, "Owner archive CRC failure")
        require(len(archive.namelist()) == len(set(archive.namelist())) == 352, "Duplicate/unexpected owner members")
        require(set(archive.namelist()) == {x["provider"]["file"] for x in bundled}, "Unlisted owner payload")
        for row in bundled:
            require(safe(row["provider"]["file"]), "Unsafe owner member")
            data = archive.read(row["provider"]["file"])
            require(sha(data) == row["sha256"] and len(data) == row["size"], "Bundled hash/size mismatch: " + row["path"])
        for config in read("installer/CONFIGURATION-PROVENANCE.json"):
            match = next((x for x in rows if x["path"] == config["path"]), None)
            require(match and match["sha256"] == config["canonicalSha256"] and match["size"] == config["bytes"], "Configuration provenance mismatch")
        for project in read("installer/AUTHORED-BUILD-PROVENANCE.json")["projects"]:
            match = [x for x in rows if x["path"].endswith("/" + Path(project["artifact"]).name)]
            require(len(match) == 1 and match[0]["sha256"] == project["sha256"] and match[0]["size"] == project["bytes"], "Authored artifact mismatch")
            for source in [*project["sources"], project["testSource"]]:
                require(sha((ROOT / source["path"]).read_bytes()) == source["sha256"], "Authored source drift")
    policy = read("installer/fixed-plugin-policy.json")
    require("outlands.contested-sites.headless" not in policy["headless"]["required"], "Experimental plugin entered baseline")
    require(not any("contested" in x["path"].lower() for x in rows), "Experimental install row")
    for row in rows:
        if row["mode"] == "client":
            require(not re.search(r"/(?:FikaDynamicAI|CodexDiagnostics)/|Fika\.Headless\.dll$|^SPT/|^BepInEx/config/", row["path"]), "Host file in human role")
    for metadata in ("RELEASE-CANDIDATE.json", "VALIDATION.json", "installer/build.json", "installer/BUILD-STATUS.json", "installer/VALIDATION.json", "HOSTED-COMPATIBILITY.json", "host-kit/HOSTED-COMPATIBILITY.json", "host-kit/VALIDATION.json"):
        require(read(metadata)["version"] == VERSION, "Current metadata version differs: " + metadata)
    checksums = {}
    for filename in ("installer/SHA256SUMS", "PACKAGE-SHA256SUMS"):
        base = (ROOT / filename).parent
        checked = []
        for line in (ROOT / filename).read_text().splitlines():
            expected, path = line.split("  ", 1)
            require(safe(path) and sha((base / path).read_bytes()) == expected, "Checksum mismatch: " + path)
            checked.append(path)
        expected_paths = {str(p.relative_to(base)) for p in base.rglob("*") if p.is_file() and p != ROOT / filename}
        require(set(checked) == expected_paths and len(checked) == len(set(checked)), "Incomplete/duplicate checksum inventory")
        checksums[filename] = len(checked)
    for item in read("manifests/source-provenance.json"):
        require(sha((ROOT / item["path"]).read_bytes()) == item["packaged_sha256"], "Source provenance mismatch")
    host_manifest = read("host-kit/SOURCE-MANIFEST.json")
    actual_host = {str(p.relative_to(ROOT / "host-kit")) for p in (ROOT / "host-kit").rglob("*") if p.is_file() and p.name != "SOURCE-MANIFEST.json"}
    require({x["path"] for x in host_manifest["files"]} == actual_host, "Incomplete host source manifest")
    for item in host_manifest["files"]:
        p = ROOT / "host-kit" / item["path"]
        require(sha(p.read_bytes()) == item["sha256"] and p.stat().st_size == item["bytes"], "Host source hash mismatch")
    files = [p for p in ROOT.rglob("*") if p.is_file()]
    for p in ROOT.rglob("*"):
        require(not p.is_symlink(), "Linked package file")
        require(not ({".git", "__pycache__", "profiles", "logs", "deployment", "node_modules"} & set(p.relative_to(ROOT).parts)), "Forbidden runtime path")
        require(p.name not in (".env", "auth.json", "server-profile.json") and p.suffix not in (".pfx", ".key", ".pem"), "Forbidden private file")
    link_count = 0
    for p in ROOT.rglob("*.md"):
        for target in re.findall(r"\]\(([^)]+)\)", p.read_text()):
            target = target.strip("<>").split("#")[0]
            if target and not re.match(r"[a-zA-Z]+:", target):
                require((p.parent / unquote(target)).exists(), "Broken documentation link: " + str(p.relative_to(ROOT)))
                link_count += 1
    baseline_delta = None
    if args.baseline_zip:
        require(sha(args.baseline_zip.read_bytes()) == BASELINE_SHA256, "Unreviewed baseline archive")
        with zipfile.ZipFile(args.baseline_zip) as base:
            old = json.loads(base.read("installer/setup-lock.json"))
            old_rows = {x["path"]: x for x in old["files"]}
            new_rows = {x["path"]: x for x in rows}
            added = sorted(set(new_rows) - set(old_rows))
            removed = sorted(set(old_rows) - set(new_rows))
            changed = sorted(p for p in old_rows.keys() & new_rows.keys() if old_rows[p] != new_rows[p])
            require(not removed and len(added) == 1 and len(changed) == 5, "Unexpected install delta")
            require({x["path"]: x for x in old["files"] if x["mode"] == "client"} == {x["path"]: x for x in rows if x["mode"] == "client"}, "Human inventory changed")
            for path in ("installer/base-prerequisites.json", "installer/fixed-plugin-policy.json"):
                require(base.read(path) == (ROOT / path).read_bytes(), "Base pin or role policy drift")
            old_plan = json.loads(base.read("installer/download-plan.json"))
            require(plan["sources"] == old_plan["sources"] and plan["builds"] == old_plan["builds"], "Third-party source pin drift")
            baseline_delta = {"added": added, "changed": changed, "removed": removed,
                              "humanInventoryUnchanged": True, "rolePolicyUnchanged": True, "thirdPartyPinsUnchanged": True}
    report = {"version": VERSION, "passed": True, "sourceFiles": len(files), "lockEntries": len(rows),
              "providerCounts": dict(collections.Counter(x["provider"]["kind"] for x in rows)),
              "bundledProvidersVerified": len(bundled), "checksumEntriesVerified": checksums,
              "localMarkdownLinksVerified": link_count, "baselineDelta": baseline_delta,
              "scope": "Package/source consistency and bounded forbidden-path checks; no game launch or universal secret-detection claim"}
    if args.report:
        args.report.write_text(json.dumps(report, indent=2) + "\n")
    print(json.dumps(report, indent=2))


if __name__ == "__main__":
    main()
