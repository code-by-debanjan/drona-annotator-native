#!/usr/bin/env python3
"""Reads shared/design/tokens.json and writes Tokens.Light.xaml / Tokens.Dark.xaml for the WPF app.

Not implemented yet - this is a placeholder so the repo layout matches Spec 4.1 from Scenario 1
onward. The real generator is written in Scenario 18 (SET-2, Themes)."""

import sys


def main() -> int:
    print("gen-tokens-xaml.py: not implemented yet (Roadmap Scenario 18, SET-2).", file=sys.stderr)
    return 1


if __name__ == "__main__":
    sys.exit(main())
