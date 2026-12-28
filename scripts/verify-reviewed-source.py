#!/usr/bin/env python3
"""Verify the reviewed source snapshot without starting/installing the game."""
import ast
import hashlib
import json
import os
from pathlib import Path, PurePosixPath
import subprocess
import sys
import zipfile

ROOT = Path(__file__).resolve().parent.parent
REVIEWED = ROOT / 'reviewed'
ARCHIVE_SHA = 'c8b65962036c3cca4b3936e7927afe8fe7e627cc7f047cea6615d471a6422873'


def require(value, message):
    if not value:
        raise ValueError(message)


def sha(path):
    with path.open('rb') as source:
        return hashlib.file_digest(source, 'sha256').hexdigest()


def main():
    manifest = json.loads((REVIEWED / 'SOURCE-MANIFEST.json').read_text())
    rows = manifest['files']
    paths = {r['path'] for r in rows}
    require(len(paths) == len(rows), 'Duplicate reviewed source paths')
    for row in rows:
        rel = PurePosixPath(row['path'])
        require(not rel.is_absolute() and '..' not in rel.parts and '\\' not in str(rel), 'Unsafe source path')
        path = REVIEWED / str(rel)
        require(path.is_file() and not path.is_symlink(), 'Missing/linked reviewed source')
        require(path.stat().st_size == row['bytes'] and sha(path) == row['sha256'], 'Reviewed source hash drift: ' + str(rel))
    actual = {p.relative_to(REVIEWED).as_posix() for p in REVIEWED.rglob('*') if p.is_file() and p != REVIEWED / 'SOURCE-MANIFEST.json'}
    require(actual == paths, 'Unlisted or missing reviewed files')
    candidate = REVIEWED / '0.5.15-rc.1'
    package = candidate / 'package'
    archive = candidate / 'The-Outlands-SPT-0.5.15-rc.1.zip'
    require(sha(archive) == ARCHIVE_SHA, 'Frozen RC archive changed')
    with zipfile.ZipFile(archive) as zipped:
        require(zipped.testzip() is None, 'RC ZIP CRC error')
        names = zipped.namelist()
        require(len(names) == len(set(names)), 'Duplicate archive member')
        package_paths = {p.relative_to(package).as_posix() for p in package.rglob('*') if p.is_file()}
        require(set(names) == package_paths and len(package_paths) == 376, 'RC source/archive inventory differs')
        for name in names:
            require(hashlib.sha256(zipped.read(name)).hexdigest() == sha(package / name), 'RC source/archive bytes differ')
    for path in (REVIEWED / 'host-stability').rglob('*'):
        if not path.is_file():
            continue
        require(path.suffix.lower() not in {'.dll', '.exe', '.pdb', '.zip', '.log', '.key', '.pem', '.pfx'}, 'Non-source file in host fixes')
        if path.suffix == '.py':
            ast.parse(path.read_text(), filename=str(path))
    environment = dict(os.environ, PYTHONDONTWRITEBYTECODE='1')
    subprocess.run([sys.executable, '-B', str(package / 'scripts/verify_candidate.py')], check=True, env=environment)
    subprocess.run([sys.executable, '-B', '-m', 'unittest', 'discover', '-s', str(REVIEWED / 'host-stability/containers/tests'), '-p', 'test_memory_buffer.py'], check=True, env=environment)
    for test in ('test_direct_launch.py', 'test_release_guard.py', 'test_notice_guard.py'):
        subprocess.run([sys.executable, '-I', '-B', str(ROOT / 'scripts/release-v3' / test)],
                       check=True, env=environment, timeout=30)
    print(json.dumps({'passed': True, 'reviewedFiles': len(rows), 'frozenPackageFiles': 376, 'archiveSha256': ARCHIVE_SHA, 'gameOrServicesStarted': False}))


if __name__ == '__main__':
    main()
