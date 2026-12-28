"""Portable subset of the v3 installer. Check bytes without touching a server."""
from dataclasses import dataclass
import hashlib
import json

import check_direct_launch as rule


@dataclass(frozen=True)
class Approval:
    version: str
    sync: str
    policy: str
    identity: str
    canonical: str


def require(ok, reason):
    if not ok:
        raise ValueError(reason)


def digest(raw):
    return hashlib.sha256(raw).hexdigest()


def verify(approval, policy, manifest, identity):
    """Use an independently reviewed approval at each release boundary."""
    require(len(manifest) <= 1048576 and len(identity) <= 16384, "oversize release metadata")
    require(digest(manifest) == approval.sync, "unreviewed client manifest")
    issue = rule.check(policy, expected=approval.canonical)
    if issue:
        raise ValueError(issue)
    require(digest(policy) == approval.policy, "changed policy bytes")
    require(digest(identity) == approval.identity, "changed release identity")
    server, client, roster = [
        json.loads(raw.decode("utf-8"), object_pairs_hook=rule.unique)
        for raw in (policy, manifest, identity)
    ]
    require(client["bundleVersion"] == roster["version"] == approval.version,
            "mixed release versions")
    require(server["releaseFingerprint"] == client["releaseFingerprint"] == roster["fingerprint"],
            "mixed release fingerprints")
    require(roster["managedFiles"] == len(client["packages"][0]["files"]),
            "wrong managed file count")
    return approval.version


def crc32c(raw):
    crc = 0xffffffff
    for byte in raw:
        crc ^= byte
        for _ in range(8):
            crc = (crc >> 1) ^ (0x82f63b78 if crc & 1 else 0)
    return crc ^ 0xffffffff


def verify_host_change(previous, target, plugin, approved_sha256, guid):
    """Review a host-only change between independently approved releases."""
    verify(*previous)
    version = verify(*target)
    require(previous[2:] == target[2:], "client files changed")
    require(0 < len(plugin) <= 1048576 and digest(plugin) == approved_sha256,
            "unreviewed host plugin")
    before, after = (json.loads(row[1], object_pairs_hook=rule.unique)
                     for row in (previous, target))
    for policy in (before, after):
        require(guid not in policy["human"]["required"] and
                guid not in policy["human"]["optional"] and
                guid not in policy["headless"]["optional"] and
                type(policy["headless"]["required"].get(guid)) is int,
                "plugin must be required only on the host")
    checksum = crc32c(plugin)
    require(after["headless"]["required"][guid] == checksum, "wrong host CRC32C")
    before["headless"]["required"][guid] = checksum
    require(json.dumps(before, sort_keys=True) == json.dumps(after, sort_keys=True),
            "unrelated policy change")
    return version
