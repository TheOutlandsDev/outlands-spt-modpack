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
