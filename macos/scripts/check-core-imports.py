#!/usr/bin/env python3
"""Reject UI and platform framework imports in the Foundation-only core."""

import argparse
import re
import sys
from pathlib import Path

IMPORT = re.compile(
    r"^\s*(?:@\w+\s+)*(?:(?:public|internal|private|fileprivate|package)\s+)?"
    r"import\s+(?:class|struct|enum|protocol|func|var|let|typealias)?\s*"
    r"(AppKit|SwiftUI|Cocoa|ScreenCaptureKit|CoreGraphics|QuartzCore|Carbon)\b",
    re.MULTILINE,
)


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("sources", nargs="?", type=Path, default=Path(__file__).resolve().parents[1] / "DronaCore/Sources")
    args = parser.parse_args()
    if not args.sources.is_dir():
        print(f"Core sources not found: {args.sources}", file=sys.stderr)
        return 1
    failures = []
    for path in sorted(args.sources.rglob("*.swift")):
        for match in IMPORT.finditer(path.read_text(encoding="utf-8")):
            failures.append(f"{path}: forbidden import {match.group(1)}")
    if failures:
        print("\n".join(failures), file=sys.stderr)
        return 1
    print("Core import check passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
