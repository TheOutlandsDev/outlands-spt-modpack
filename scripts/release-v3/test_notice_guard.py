"""Synthetic regression for an active hook that falls back to native worker UI."""
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parent))
from notice_guard import verify_startup

CRC = 770002  # Invented fixture value.
LINES = [
    b"Loading [Outlands Headless Compatibility 1.1.3]",
    b"Headless compatibility active: WTT zones and LootingBots teardown.",
    b"Headless operator notice route active.",
    b"with GUID [outlands.headless-compat] and crc32 [770002]",
    b"[Warning : Fika.Core] [HeadlessNotice]: Fika 2.3.9 terms notice for the headless operator. No acknowledgement has been recorded.",
    b"Fika Headless suppresses localized UI text. Displaying the installed English notice.",
    b"Welcome to Fika!",
    b"Plugins verified successfully",
    b"Connected to HeadlessWebSocket",
]
GOOD = b"\n".join(LINES) + b"\n"
ERROR = b"[Error : Fika.Core] You are trying to show error screen from non-main thread!\n"


class NoticeStartup(unittest.TestCase):
    def test_matching_startup(self):
        self.assertIsNone(verify_startup(GOOD, "1.1.3", CRC))

    def test_active_hook_and_registration_do_not_override_original_error(self):
        self.assertIn(b"Headless operator notice route active.", GOOD)
        with self.assertRaisesRegex(ValueError, "threading error"):
            verify_startup(GOOD + ERROR, "1.1.3", CRC)

    def test_each_required_marker_missing(self):
        for line in LINES:
            with self.subTest(line=line), self.assertRaises(ValueError):
                verify_startup(GOOD.replace(line + b"\n", b""), "1.1.3", CRC)

    def test_each_required_marker_duplicated(self):
        for line in LINES:
            with self.subTest(line=line), self.assertRaises(ValueError):
                verify_startup(GOOD + line + b"\n", "1.1.3", CRC)

    def test_wrong_generation_or_checksum(self):
        for version, crc in (("1.1.2", CRC), ("1.1.3", CRC + 1)):
            with self.subTest(version=version, crc=crc), self.assertRaises(ValueError):
                verify_startup(GOOD, version, crc)

    def test_native_failure_with_empty_notice(self):
        bad = b"\n".join(line for line in LINES if b"[HeadlessNotice]" not in line) + b"\n" + ERROR
        with self.assertRaises(ValueError):
            verify_startup(bad, "1.1.3", CRC)

    def test_acknowledged_or_wrong_severity_notice(self):
        for before, after in ((b"No acknowledgement has been recorded.", b"Accepted."),
                              (b"[Warning", b"[Error")):
            with self.subTest(after=after), self.assertRaises(ValueError):
                verify_startup(GOOD.replace(before, after), "1.1.3", CRC)

    def test_early_registration_or_late_notice(self):
        for index in (4, 7, 8):
            lines = LINES.copy()
            item = lines.pop(index)
            lines.insert(0, item)
            with self.subTest(index=index), self.assertRaises(ValueError):
                verify_startup(b"\n".join(lines), "1.1.3", CRC)

    def test_compatibility_exception(self):
        with self.assertRaises(ValueError):
            verify_startup(GOOD + b"[Error :Outlands Headless Compatibility] failed\n", "1.1.3", CRC)


if __name__ == "__main__":
    unittest.main(verbosity=2)
