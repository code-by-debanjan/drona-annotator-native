#!/usr/bin/env python3
"""Reads shared/design/tokens.json and writes Tokens.swift for the macOS app.

Not implemented yet - placeholder only, since macOS work (Phase 0/2) is deferred. Written for real
alongside gen-tokens-xaml.py in Scenario 18 (SET-2, Themes), once macOS development starts."""

import sys


def main() -> int:
    print("gen-tokens-swift.py: not implemented yet (macOS deferred; Roadmap Scenario 18, SET-2).", file=sys.stderr)
    return 1


if __name__ == "__main__":
    sys.exit(main())
