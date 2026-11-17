#!/usr/bin/env python3
"""Add one bounded swap buffer after the confirmed 2026-11-12 host OOM.

Default is read-only. --apply requires root, preserves existing swap, and never
turns swap off. Run --check after installation. Removal must be scheduled when
the host has enough RAM; blindly calling swapoff can recreate the original OOM.
"""
import argparse
import datetime
import hashlib
import json
import os
from pathlib import Path
import shutil
import stat
import subprocess
import tempfile

GIB = 1024 ** 3
SIZE = 16 * GIB
TARGET = Path('/var/lib/outlands/swap/spt-headroom.swap')
FSTAB = Path('/etc/fstab')
BACKUP = Path('/var/backups/outlands-spt-memory-2026-11-13')
ENTRY = f'{TARGET} none swap sw,nofail,pri=10 0 0'


def digest(data):
    return hashlib.sha256(data).hexdigest()


def ordinary(path, missing=False):
    for p in [path, *path.parents]:
        if p.is_symlink():
            raise RuntimeError('Linked host configuration path refused')
    if not missing and not path.exists():
        raise RuntimeError('Expected host configuration path missing')


def swaps():
    result = {}
    for line in Path('/proc/swaps').read_text().splitlines()[1:]:
        parts = line.split()
        result[parts[0]] = {'sizeKiB': int(parts[2]), 'usedKiB': int(parts[3])}
    return result


def meminfo():
    fields = {}
    for line in Path('/proc/meminfo').read_text().splitlines():
        key, value = line.split(':', 1)
        if key in ('MemTotal', 'MemAvailable', 'SwapTotal', 'SwapFree'):
            fields[key + 'KiB'] = int(value.split()[0])
    return fields


def run(args):
    proc = subprocess.run(args, capture_output=True, text=True, timeout=60)
    if proc.returncode:
        raise RuntimeError(f'{Path(args[0]).name} failed; existing swap preserved')


def active_and_persisted():
    active = swaps().get(str(TARGET))
    persisted = FSTAB.read_text().splitlines().count(ENTRY) == 1
    return bool(active and active['sizeKiB'] * 1024 >= SIZE - 4096 and persisted)


def install():
    if os.geteuid() != 0:
        raise RuntimeError('Root privileges are required for --apply')
    ordinary(TARGET, True)
    ordinary(FSTAB)
    ordinary(BACKUP, True)
    if TARGET.exists() or BACKUP.exists():
        raise RuntimeError('Existing target/backup refused; use --check')
    if str(TARGET) in FSTAB.read_text():
        raise RuntimeError('Pre-existing fstab reference refused')
    if shutil.disk_usage('/var/lib').free < SIZE + 40 * GIB:
        raise RuntimeError('At least 40 GiB disk reserve must remain after allocation')
    before_swap = swaps()
    before = FSTAB.read_bytes()
    before_stat = FSTAB.stat()
    BACKUP.mkdir(mode=0o700)
    (BACKUP / 'fstab.before').write_bytes(before)
    os.chmod(BACKUP / 'fstab.before', 0o600)
    assert (BACKUP / 'fstab.before').read_bytes() == before
    TARGET.parent.parent.mkdir(mode=0o700, exist_ok=True)
    TARGET.parent.mkdir(mode=0o700, exist_ok=True)
    for p in (TARGET.parent, TARGET.parent.parent):
        info = p.stat()
        if info.st_uid != 0 or info.st_mode & 0o022:
            raise RuntimeError('Swap directory must be root-owned and not writable by others')
    fd = os.open(TARGET, os.O_WRONLY | os.O_CREAT | os.O_EXCL | os.O_NOFOLLOW, 0o600)
    enabled = False
    try:
        try:
            os.posix_fallocate(fd, 0, SIZE)
            os.fsync(fd)
            info = os.fstat(fd)
            if info.st_size != SIZE or info.st_blocks * 512 < SIZE:
                raise RuntimeError('Swap buffer is not fully allocated')
        finally:
            os.close(fd)
        run(['/usr/sbin/mkswap', '--label', 'spt-headroom', str(TARGET)])
        run(['/usr/sbin/swapon', '--priority', '10', str(TARGET)])
        enabled = True
        if str(TARGET) not in swaps():
            raise RuntimeError('New swap activation was not observed')
        if FSTAB.read_bytes() != before:
            raise RuntimeError('fstab changed concurrently; active buffer retained, no overwrite')
        data = before + (b'' if before.endswith(b'\n') else b'\n') + (ENTRY + '\n').encode()
        handle, name = tempfile.mkstemp(prefix='.outlands-memory-', dir=FSTAB.parent)
        try:
            with os.fdopen(handle, 'wb') as dest:
                os.fchown(dest.fileno(), before_stat.st_uid, before_stat.st_gid)
                os.fchmod(dest.fileno(), stat.S_IMODE(before_stat.st_mode))
                dest.write(data)
                dest.flush()
                os.fsync(dest.fileno())
            os.replace(name, FSTAB)
        finally:
            if os.path.exists(name):
                os.unlink(name)
        if not active_and_persisted() or not set(before_swap).issubset(swaps()):
            raise RuntimeError('Swap persistence or preservation verification failed')
        receipt = {'createdAtUtc': datetime.datetime.now(datetime.timezone.utc).isoformat(),
                   'addedBytes': SIZE, 'swapPath': str(TARGET),
                   'fstabBeforeSha256': digest(before), 'fstabAfterSha256': digest(data),
                   'existingSwapPreserved': True, 'profileEditsPerformed': False,
                   'servicesRestarted': False, 'raidPerformanceAcceptancePending': True}
        (BACKUP / 'receipt.json').write_text(json.dumps(receipt, indent=2) + '\n')
        os.chmod(BACKUP / 'receipt.json', 0o600)
    except Exception:
        # Never turn off a buffer after it is active: pages may already be using
        # it. Keep the verified fstab backup for a controlled later removal.
        if not enabled and TARGET.exists() and str(TARGET) not in swaps():
            TARGET.unlink()
        raise


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    parser.add_argument('--check', action='store_true')
    args = parser.parse_args()
    if args.apply and args.check:
        parser.error('Choose --apply or --check')
    if args.apply:
        install()
    report = {'addedBufferActiveAndPersisted': active_and_persisted(),
              'requestedAdditionalGiB': 16, 'memory': meminfo(),
              'diskFreeGiB': round(shutil.disk_usage('/var/lib').free / GIB, 2),
              'changedHost': args.apply, 'servicesRestarted': False}
    print(json.dumps(report, indent=2))
    return 0 if not args.check or report['addedBufferActiveAndPersisted'] else 1


if __name__ == '__main__':
    raise SystemExit(main())
