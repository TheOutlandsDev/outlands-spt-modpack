"""Portable v3 role check using an example checksum. Supply a reviewed policy digest."""
import hashlib
import json

UI = "outlands.trader.tab-lifetime"
CRC = 770001  # Synthetic example, never a checksum for a real client build.


def unique(pairs):
    result = dict(pairs)
    if len(result) != len(pairs):
        raise ValueError("duplicate keys")
    return result


def check(raw, *, expected):
    if len(raw) > 524288:
        raise ValueError("oversize policy")
    doc = json.loads(raw.decode("utf-8"), object_pairs_hook=unique)
    human = doc["human"]
    if UI in human["required"] or human["optional"] != {UI: CRC}:
        return "HOLD - trader UI must be optional with its approved checksum"
    # This installer also verifies rollback. Reject reclassification or
    # changes to the approved UI CRC even if a new digest is reviewed.
    host = doc["headless"]
    if (UI in host["required"] or host["optional"].get(UI) != CRC or
            type(human["optional"][UI]) is not int or type(host["optional"][UI]) is not int):
        return "HOLD - altered trader UI role contract"
    canonical = json.dumps(doc, sort_keys=True, separators=(",", ":")).encode()
    if hashlib.sha256(canonical).hexdigest() != expected:
        return "HOLD - unexpected policy or generation, review the full diff"
    return None
