"""Model release boundaries with synthetic bytes. No cluster or filesystem writes."""
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parent))
from test_direct_launch import encode, sample
from release_guard import Approval, digest, verify


def fixture(version):
    doc = sample(version)
    fingerprint = doc["releaseFingerprint"]
    policy = encode(doc)
    manifest = encode({"bundleVersion": version, "releaseFingerprint": fingerprint,
                       "packages": [{"files": ["example"]}]})
    identity = encode({"version": version, "fingerprint": fingerprint, "managedFiles": 1})
    return (Approval(version, digest(manifest), digest(policy), digest(identity), digest(policy)),
            policy, manifest, identity)


FORWARD = fixture("example-a")
ROLLBACK = fixture("example-b")


def rehearse(forward, rollback, generated, installed, served, events):
    verify(*forward)
    verify(*rollback)
    events.append("prepare")
    verify(forward[0], *generated[1:])
    events.append("drain")
    verify(forward[0], *installed[1:])
    events.append("start")
    verify(forward[0], *installed[1:])
    events.append("publish")
    verify(forward[0], *served[1:])
    events.append("commit")


class ReleaseBoundaries(unittest.TestCase):
    def test_forward_and_rollback(self):
        events = []
        rehearse(FORWARD, ROLLBACK, FORWARD, FORWARD, FORWARD, events)
        self.assertEqual(events, ["prepare", "drain", "start", "publish", "commit"])
        self.assertEqual(verify(*ROLLBACK), "example-b")

    def test_break_each_boundary(self):
        for index, blocked in enumerate(("prepare", "prepare", "drain", "start", "commit")):
            with self.subTest(boundary=index):
                inputs = [FORWARD, ROLLBACK, FORWARD, FORWARD, FORWARD]
                approval, policy, manifest, identity = inputs[index]
                inputs[index] = (approval, policy + b" ", manifest, identity)
                events = []
                with self.assertRaises(ValueError):
                    rehearse(*inputs, events)
                self.assertNotIn(blocked, events)

    def test_wrong_target_even_when_both_are_approved(self):
        events = []
        with self.assertRaises(ValueError):
            rehearse(FORWARD, ROLLBACK, ROLLBACK, FORWARD, FORWARD, events)
        self.assertEqual(events, ["prepare"])

    def test_no_mixed_files(self):
        for i in range(1, 4):
            pieces = list(FORWARD)
            pieces[i] = ROLLBACK[i]
            with self.assertRaises(ValueError):
                verify(*pieces)

    def test_cross_file_consistency_even_if_individual_hashes_match(self):
        approval, policy, manifest, identity = FORWARD
        mixed = Approval(approval.version, approval.sync, ROLLBACK[0].policy,
                         approval.identity, ROLLBACK[0].canonical)
        with self.assertRaisesRegex(ValueError, "fingerprints"):
            verify(mixed, ROLLBACK[1], manifest, identity)


if __name__ == "__main__":
    unittest.main(verbosity=2)
