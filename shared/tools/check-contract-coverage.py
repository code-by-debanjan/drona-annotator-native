#!/usr/bin/env python3
"""Enforces Spec 4.4 point 3: every rule in shared/contract/rules.json must be referenced by a
'// contract: C-XXXX-N' comment in at least one test file of each active app (Spec 1.3, 3.14).

Usage:
    python shared/tools/check-contract-coverage.py --check      # CI mode (default)
    python shared/tools/check-contract-coverage.py --selftest   # proves the tool itself works
"""

import argparse
import json
import re
import sys
import tempfile
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
TAG_PATTERN = re.compile(r"//\s*contract:\s*([A-Z0-9,\-\s]+)")
TEST_GLOBS = {
    "windows": [("windows", "*.cs")],
    "macos": [("macos", "*.swift")],
}


def read_rule_ids(repo_root: Path) -> list[str]:
    rules_file = repo_root / "shared" / "contract" / "rules.json"
    data = json.loads(rules_file.read_text(encoding="utf-8"))
    return [rule["id"] for rule in data.get("rules", [])]


def find_tagged_ids(repo_root: Path, app: str) -> set[str]:
    tagged: set[str] = set()
    for sub_dir, pattern in TEST_GLOBS.get(app, []):
        root = repo_root / sub_dir
        if not root.exists():
            continue
        for file_path in root.rglob(pattern):
            text = file_path.read_text(encoding="utf-8", errors="ignore")
            for match in TAG_PATTERN.finditer(text):
                for raw_id in match.group(1).split(","):
                    rule_id = raw_id.strip()
                    if rule_id:
                        tagged.add(rule_id)
    return tagged


def run_check(repo_root: Path) -> int:
    rule_ids = read_rule_ids(repo_root)
    phase = json.loads((repo_root / "shared" / "phase.json").read_text(encoding="utf-8"))

    if not rule_ids:
        print("check-contract-coverage: shared/contract/rules.json has no rules yet; nothing to check.")
        return 0

    failed = False
    for app, state in phase.items():
        if state != "active":
            continue
        tagged = find_tagged_ids(repo_root, app)
        missing = [rule_id for rule_id in rule_ids if rule_id not in tagged]
        if missing:
            print(f"check-contract-coverage: {app} is missing tests for: {', '.join(missing)}", file=sys.stderr)
            failed = True
        else:
            print(f"check-contract-coverage: {app} covers all {len(rule_ids)} rule(s).")
    return 1 if failed else 0


def run_selftest() -> int:
    with tempfile.TemporaryDirectory() as tmp:
        tmp_path = Path(tmp)
        (tmp_path / "shared" / "contract").mkdir(parents=True)
        (tmp_path / "shared" / "phase.json").write_text(json.dumps({"windows": "active"}), encoding="utf-8")
        (tmp_path / "shared" / "contract" / "rules.json").write_text(
            json.dumps({"rules": [{"id": "C-TEST-1", "description": "demo"}]}), encoding="utf-8"
        )
        windows_dir = tmp_path / "windows"
        windows_dir.mkdir()
        test_file = windows_dir / "Demo.cs"

        test_file.write_text("public class Demo {}\n", encoding="utf-8")
        if run_check(tmp_path) == 0:
            print("selftest FAILED: expected a failure when the tag is missing", file=sys.stderr)
            return 1

        test_file.write_text("public class Demo {} // contract: C-TEST-1\n", encoding="utf-8")
        if run_check(tmp_path) != 0:
            print("selftest FAILED: expected success once the tag is present", file=sys.stderr)
            return 1

    print("check-contract-coverage: selftest OK")
    return 0


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--check", action="store_true", help="run the coverage check (default)")
    parser.add_argument("--selftest", action="store_true", help="prove the tool fails/passes correctly")
    args = parser.parse_args()

    if args.selftest:
        return run_selftest()
    return run_check(REPO_ROOT)


if __name__ == "__main__":
    sys.exit(main())
