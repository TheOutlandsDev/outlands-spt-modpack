"""Model release boundaries with synthetic bytes. No cluster or filesystem writes."""
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parent))
from test_direct_launch import encode, sample
from release_guard import Approval, crc32c, digest, verify, verify_host_change


def fixture(version, edit=None):
    doc = sample(version)
    if edit:
        edit(doc)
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


HOST = "example.host.0"
OLD, NEW = b"previous host fixture", b"replacement host fixture"


def host_fixture(plugin, edit=None):
    def update(doc):
        doc["headless"]["required"][HOST] = crc32c(plugin)
        if edit:
            edit(doc)
    return fixture("example-host", update)


class PairedHostUpgrade(unittest.TestCase):
    def test_known_crc32c(self):
        self.assertEqual(crc32c(b"123456789"), 0xe3069283)

    def test_install_and_restore(self):
        for source, target in [(OLD, NEW), (NEW, OLD)]:
            version = verify_host_change(host_fixture(source), host_fixture(target),
                                         target, digest(target), HOST)
            self.assertEqual(version, "example-host")

    def test_reject_crossed_pairs(self):
        for source, target in [(OLD, NEW), (NEW, OLD)]:
            with self.assertRaisesRegex(ValueError, "wrong host CRC32C"):
                verify_host_change(host_fixture(source), host_fixture(target),
                                   source, digest(source), HOST)

    def test_bad_binary_even_when_crc_matches_policy(self):
        with self.assertRaisesRegex(ValueError, "unreviewed host plugin"):
            verify_host_change(host_fixture(OLD), host_fixture(NEW), NEW, digest(OLD), HOST)

    def test_changes_outside_host_entry(self):
        for edit in (
            lambda doc: doc["human"]["required"].update({HOST: 5}),
            lambda doc: doc["headless"]["required"].pop(HOST),
            lambda doc: doc["headless"]["required"].update({"example.host.1": 19}),
            lambda doc: doc["human"]["required"].update({"example.player.0": True}),
        ):
            with self.assertRaises(ValueError):
                verify_host_change(host_fixture(OLD), host_fixture(NEW, edit),
                                   NEW, digest(NEW), HOST)

    def test_reject_client_change(self):
        with self.assertRaisesRegex(ValueError, "client files changed"):
            verify_host_change(host_fixture(OLD), FORWARD, NEW, digest(NEW), HOST)


if __name__ == "__main__":
    unittest.main(verbosity=2)
