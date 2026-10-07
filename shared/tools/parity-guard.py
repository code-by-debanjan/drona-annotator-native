#!/usr/bin/env python3
"""Enforces Spec 4.4 points 1-2: a shared vector/schema/token change must be matched by an updated
verified-vectors hash in every active app, and is otherwise recorded in docs/PARITY-PENDING.md for
apps still 'pending' in shared/phase.json.

Usage:
    python shared/tools/parity-guard.py --check          # CI mode, read-only
    python shared/tools/parity-guard.py --update windows  # record the current hash as verified
"""

import argparse
import hashlib
import json
import sys
from datetime import datetime, timezone
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
HASHED_PATHS = [
    REPO_ROOT / "shared" / "test-vectors",
    REPO_ROOT / "shared" / "schemas",
    REPO_ROOT / "shared" / "design" / "tokens.json",
]
PHASE_FILE = REPO_ROOT / "shared" / "phase.json"
PARITY_PENDING_FILE = REPO_ROOT / "docs" / "PARITY-PENDING.md"
VERIFIED_VECTORS_PATHS = {
    "windows": REPO_ROOT / "windows" / "tests" / ".verified-vectors",
    "macos": REPO_ROOT / "macos" / "DronaCore" / "Tests" / ".verified-vectors",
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


def append_pending(current_hash: str) -> None:
    PARITY_PENDING_FILE.parent.mkdir(parents=True, exist_ok=True)
    existing = (
        PARITY_PENDING_FILE.read_text(encoding="utf-8")
        if PARITY_PENDING_FILE.exists()
        else "# Parity Pending\n\n"
    )
    if current_hash in existing:
        return
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%d")
    existing = existing.rstrip("\n") + f"\n- {stamp} \u2014 shared vectors/schema/tokens hash `{current_hash[:12]}`\n"
    PARITY_PENDING_FILE.write_text(existing, encoding="utf-8")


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
        elif state == "pending":
            append_pending(current_hash)
            print(f"parity-guard: {app} is pending; recorded in docs/PARITY-PENDING.md")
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
