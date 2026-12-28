"""Exercise the v3 role rule using invented plugin names and no game files."""
import hashlib
import json
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parent))
import check_direct_launch as rule


def sample(generation="example-a"):
    return {
        "schemaVersion": 2,
        "releaseFingerprint": hashlib.sha256(generation.encode()).hexdigest(),
        "human": {
            "required": {f"example.player.{i}": i + 1 for i in range(43)},
            "optional": {rule.UI: rule.CRC},
        },
        "headless": {
            "required": {f"example.host.{i}": i + 51 for i in range(52)},
            "optional": {rule.UI: rule.CRC},
        },
    }


def encode(doc):
    return json.dumps(doc, sort_keys=True, separators=(",", ":")).encode()


# Only fixed, known-good fixtures define the expected digests.
GOOD = hashlib.sha256(encode(sample())).hexdigest()
ROLLBACK = hashlib.sha256(encode(sample("example-b"))).hexdigest()


class RolePolicy(unittest.TestCase):
    def test_optional_in_both_roles(self):
        self.assertIsNone(rule.check(encode(sample()), expected=GOOD))

    def test_format_only_change(self):
        raw = json.dumps(sample(), indent=2).encode()
        self.assertIsNone(rule.check(raw, expected=GOOD))

    def test_original_rejection(self):
        broken = sample()
        human = broken["human"]
        human["required"][rule.UI] = human["optional"].pop(rule.UI)
        self.assertEqual(len(human["required"]), 44)
        # Isolate the mandatory UI rule from the separate digest check.
        raw = encode(broken)
        self.assertIn("optional", rule.check(raw, expected=hashlib.sha256(raw).hexdigest()))

    def test_headless_cannot_require_ui(self):
        host = sample()
        host["headless"]["required"][rule.UI] = rule.CRC
        raw = encode(host)
        self.assertIn("HOLD", rule.check(raw, expected=hashlib.sha256(raw).hexdigest()))

    def test_missing_and_changed_checksums(self):
        total = 0
        for role in ("human", "headless"):
            for group, entries in sample()[role].items():
                for plugin in entries:
                    for mutation in ("missing", "different"):
                        with self.subTest(role=role, group=group, plugin=plugin, mutation=mutation):
                            changed = sample()
                            row = changed[role][group]
                            if mutation == "missing":
                                del row[plugin]
                            else:
                                row[plugin] ^= 1
                            self.assertIn("HOLD", rule.check(encode(changed), expected=GOOD))
                            total += 1
        self.assertEqual(total, 194)

    def test_extra_plugin(self):
        doc = sample()
        doc["human"]["optional"]["example.extra"] = 42
        self.assertIn("HOLD", rule.check(encode(doc), expected=GOOD))

    def test_duplicate_keys(self):
        with self.assertRaises(ValueError):
            rule.check(b'{"human":{},' + encode(sample())[1:], expected=GOOD)

    def test_limit(self):
        with self.assertRaises(ValueError):
            rule.check(b" " * 524289, expected=GOOD)

    def test_separate_rollback(self):
        restored = encode(sample("example-b"))
        self.assertIsNone(rule.check(restored, expected=ROLLBACK))
        self.assertIn("HOLD", rule.check(restored, expected=GOOD))
        self.assertIn("HOLD", rule.check(encode(sample()), expected=ROLLBACK))


if __name__ == "__main__":
    unittest.main(verbosity=2)
