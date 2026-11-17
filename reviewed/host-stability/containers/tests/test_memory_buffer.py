"""Exercise the swap rollout against temporary files and mocked host commands."""
import importlib.util
from pathlib import Path
import stat
import subprocess
import tempfile
from types import SimpleNamespace
import unittest
from unittest.mock import patch


SCRIPT = Path(__file__).resolve().parents[1] / "install-memory-buffer.py"


class MemoryBufferTests(unittest.TestCase):
    def setUp(self):
        spec = importlib.util.spec_from_file_location("memory_buffer_under_test", SCRIPT)
        self.module = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(self.module)
        self.temporary = tempfile.TemporaryDirectory(prefix="outlands-memory-test-")
        self.addCleanup(self.temporary.cleanup)
        root = Path(self.temporary.name)
        m = self.module
        m.TARGET = root / "outlands/swap/spt-headroom.swap"
        m.FSTAB = root / "etc/fstab"
        m.BACKUP = root / "backups/operation"
        # Keep the production reserve calculation, but allocate only 64 KiB.
        m.SIZE = 64 * 1024
        m.ENTRY = f"{m.TARGET} none swap sw,nofail,pri=10 0 0"
        m.FSTAB.parent.mkdir()
        m.BACKUP.parent.mkdir()
        m.TARGET.parent.parent.mkdir(mode=0o700)
        self.before = b"# Existing entries retained verbatim\n/existing.swap none swap sw 0 0"
        m.FSTAB.write_bytes(self.before)
        self.active = {"/existing.swap": {"sizeKiB": 8192, "usedKiB": 8000}}
        self.commands = []
        self.activation_failure = None
        self.fail_after_activation = False
        self.free = m.SIZE + 40 * m.GIB
        self.addCleanup(patch.stopall)
        patch.object(m.os, "geteuid", return_value=0).start()
        patch.object(m.os, "fchown", return_value=None).start()
        patch.object(m.shutil, "disk_usage", side_effect=lambda _: SimpleNamespace(free=self.free)).start()
        patch.object(m, "swaps", side_effect=lambda: dict(self.active)).start()
        patch.object(m, "run", side_effect=self.fake_command).start()
        real_stat = Path.stat

        def root_owned_swap_directories(path, *args, **kwargs):
            result = real_stat(path, *args, **kwargs)
            if path in (m.TARGET.parent, m.TARGET.parent.parent):
                return SimpleNamespace(st_uid=0, st_mode=result.st_mode)
            return result

        patch.object(Path, "stat", new=root_owned_swap_directories).start()

    def fake_command(self, arguments):
        self.commands.append(arguments)
        if Path(arguments[0]).name != "swapon":
            return
        if self.activation_failure:
            raise self.activation_failure
        m = self.module
        self.active[str(m.TARGET)] = {"sizeKiB": m.SIZE // 1024 - 4, "usedKiB": 0}
        if self.fail_after_activation:
            m.FSTAB.write_bytes(self.before + b"\n# Concurrent operator edit\n")

    def test_disk_reserve_refuses_before_allocation(self):
        m = self.module
        self.free -= 1
        with self.assertRaisesRegex(RuntimeError, "40 GiB"):
            m.install()
        self.assertFalse(m.TARGET.exists())
        self.assertFalse(m.BACKUP.exists())
        self.assertEqual(self.commands, [])
        self.assertEqual(m.FSTAB.read_bytes(), self.before)

    def test_existing_target_or_backup_is_never_overwritten(self):
        m = self.module
        m.TARGET.parent.mkdir(parents=True)
        m.TARGET.write_bytes(b"existing target")
        with self.assertRaisesRegex(RuntimeError, "Existing target/backup"):
            m.install()
        self.assertEqual(m.TARGET.read_bytes(), b"existing target")
        m.TARGET.unlink()
        m.BACKUP.mkdir()
        with self.assertRaisesRegex(RuntimeError, "Existing target/backup"):
            m.install()
        self.assertEqual(self.commands, [])

    def test_existing_fstab_reference_is_refused(self):
        m = self.module
        data = self.before + b"\n" + (m.ENTRY + "\n").encode()
        m.FSTAB.write_bytes(data)
        with self.assertRaisesRegex(RuntimeError, "Pre-existing fstab"):
            m.install()
        self.assertEqual(m.FSTAB.read_bytes(), data)
        self.assertEqual(self.commands, [])

    def test_activation_preserves_fstab_and_existing_swap(self):
        m = self.module
        m.install()
        expected = self.before + b"\n" + (m.ENTRY + "\n").encode()
        self.assertEqual(m.FSTAB.read_bytes(), expected)
        self.assertEqual((m.BACKUP / "fstab.before").read_bytes(), self.before)
        self.assertEqual(stat.S_IMODE(m.TARGET.stat().st_mode), 0o600)
        self.assertTrue(m.active_and_persisted())
        self.assertIn("/existing.swap", self.active)
        self.assertEqual([Path(c[0]).name for c in self.commands], ["mkswap", "swapon"])
        self.assertTrue((m.BACKUP / "receipt.json").is_file())

    def test_failed_swapon_removes_only_inactive_new_file(self):
        m = self.module
        self.activation_failure = RuntimeError("fixture activation failure")
        with self.assertRaisesRegex(RuntimeError, "activation failure"):
            m.install()
        self.assertFalse(m.TARGET.exists())
        self.assertEqual(m.FSTAB.read_bytes(), self.before)
        self.assertEqual(list(self.active), ["/existing.swap"])
        self.assertEqual((m.BACKUP / "fstab.before").read_bytes(), self.before)

    def test_swapon_timeout_cannot_remove_observed_active_file(self):
        m = self.module

        def activated_then_timeout(arguments):
            if Path(arguments[0]).name == "swapon":
                self.active[str(m.TARGET)] = {"sizeKiB": m.SIZE // 1024 - 4, "usedKiB": 1}
                raise subprocess.TimeoutExpired(arguments, 60)

        with patch.object(m, "run", side_effect=activated_then_timeout):
            with self.assertRaises(subprocess.TimeoutExpired):
                m.install()
        self.assertTrue(m.TARGET.is_file())
        self.assertIn(str(m.TARGET), self.active)
        self.assertEqual(m.FSTAB.read_bytes(), self.before)

    def test_postactivation_concurrent_edit_preserves_buffer_and_edit(self):
        m = self.module
        self.fail_after_activation = True
        with self.assertRaisesRegex(RuntimeError, "changed concurrently"):
            m.install()
        self.assertTrue(m.TARGET.is_file())
        self.assertIn(str(m.TARGET), self.active)
        self.assertEqual(m.FSTAB.read_bytes(), self.before + b"\n# Concurrent operator edit\n")
        self.assertEqual((m.BACKUP / "fstab.before").read_bytes(), self.before)

    def test_failed_persistence_keeps_active_buffer(self):
        m = self.module
        with patch.object(m.os, "replace", side_effect=OSError("fixture rename failure")):
            with self.assertRaisesRegex(OSError, "rename failure"):
                m.install()
        self.assertTrue(m.TARGET.is_file())
        self.assertIn(str(m.TARGET), self.active)
        self.assertEqual(m.FSTAB.read_bytes(), self.before)
        self.assertFalse(list(m.FSTAB.parent.glob(".outlands-memory-*")))


if __name__ == "__main__":
    unittest.main()
