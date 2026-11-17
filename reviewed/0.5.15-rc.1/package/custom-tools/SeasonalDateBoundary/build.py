#!/usr/bin/env python3
"""Build without downloads or deployment; see scripts/BUILDING.md."""
from pathlib import Path
import subprocess
import sys
ROOT = Path(__file__).resolve().parents[2]
subprocess.run([sys.executable, str(ROOT / "scripts/build_authored.py"), "--project", "SeasonalDateBoundary", *sys.argv[1:]], check=True)
