#!/usr/bin/env python3
"""Enforces that shared vector/schema/token changes are matched by the Windows verified-vectors hash.

Usage:
    python shared/tools/parity-guard.py --check          # CI mode, read-only
    python shared/tools/parity-guard.py --update windows  # record the current hash as verified
"""

import argparse
import hashlib
import json
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
HASHED_PATHS = [
    REPO_ROOT / "shared" / "test-vectors",
    REPO_ROOT / "shared" / "schemas",
    REPO_ROOT / "shared" / "design" / "tokens.json",
]
PHASE_FILE = REPO_ROOT / "shared" / "phase.json"
VERIFIED_VECTORS_PATHS = {
    "windows": REPO_ROOT / "windows" / "tests" / ".verified-vectors",
}


def iter_hashed_files():
    for path in HASHED_PATHS:
        if path.is_file():
            yield path
        elif path.is_dir():
            yield from (p for p in path.rglob("*") if p.is_file())


def compute_hash() -> str:
    digest = hashlib.sha256()
    files = sorted(iter_hashed_files(), key=lambda p: p.relative_to(REPO_ROOT).as_posix())
    for file_path in files:
        digest.update(file_path.relative_to(REPO_ROOT).as_posix().encode("utf-8"))
        digest.update(file_path.read_bytes())
    return digest.hexdigest()


def read_phase() -> dict:
    return json.loads(PHASE_FILE.read_text(encoding="utf-8"))


def cmd_check() -> int:
    phase = read_phase()
    current_hash = compute_hash()
    failed = False
    for app, state in phase.items():
        verified_path = VERIFIED_VECTORS_PATHS.get(app)
        if verified_path is None:
            print(f"parity-guard: unknown app '{app}' in phase.json", file=sys.stderr)
            failed = True
            continue
        if state == "active":
            verified_hash = verified_path.read_text(encoding="utf-8").strip() if verified_path.exists() else ""
            if verified_hash != current_hash:
                print(
                    "parity-guard: " + app + " is active but its verified hash is stale.\n"
                    f"  current hash:  {current_hash}\n"
                    f"  recorded hash: {verified_hash or '(missing)'} in {verified_path}\n"
                    f"  Fix: python shared/tools/parity-guard.py --update {app}",
                    file=sys.stderr,
                )
                failed = True
            else:
                print(f"parity-guard: {app} hash OK ({current_hash[:12]}...)")
        else:
            print(f"parity-guard: unknown phase state '{state}' for {app}", file=sys.stderr)
            failed = True
    return 1 if failed else 0


def cmd_update(app: str) -> int:
    verified_path = VERIFIED_VECTORS_PATHS.get(app)
    if verified_path is None:
        print(f"parity-guard: unknown app '{app}'", file=sys.stderr)
        return 1
    current_hash = compute_hash()
    verified_path.parent.mkdir(parents=True, exist_ok=True)
    verified_path.write_text(current_hash + "\n", encoding="utf-8")
    print(f"parity-guard: wrote {verified_path} = {current_hash}")
    return 0


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    group = parser.add_mutually_exclusive_group(required=True)
    group.add_argument("--check", action="store_true", help="verify hashes for active apps (CI mode)")
    group.add_argument("--update", metavar="APP", help="record the current hash as verified for APP")
    args = parser.parse_args()

    return cmd_check() if args.check else cmd_update(args.update)


if __name__ == "__main__":
    sys.exit(main())
