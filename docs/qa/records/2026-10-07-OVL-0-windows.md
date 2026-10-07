# Hands-on verification record

**Scenario:** OVL-0 (Scenario 2) - Spike: transparent click-through overlay, Windows block
**Date:** 2026-10-07 (automated pass); live human pass still needed (see below)
**Machine:** Dev machine, 3 monitors enumerated (DISPLAY1 1920x1080 @150%, DISPLAY2 2560x864 @125%, DISPLAY3 1920x1080 @100%)
**OS build:** Windows (via .NET SDK 10.0.401, WPF net10.0-windows)
**Monitors:** 3, genuinely mixed DPI (150% / 125% / 100%), real arrangement with negative coordinates

## Steps performed (automated, via `verify.ps1` + native self-checks - not synthetic clicks)

1. Launched the spike (`dotnet run` on `OverlaySpike.Wpf`), confirmed 3 overlays + 1 toolbar created.
2. `GetWindowRect` vs `rcMonitor` self-check on all 3 displays - found and fixed a mixed-DPI bounds bug (see `docs/DECISIONS.md`), then re-verified all 3 match exactly.
3. Positioned Notepad and checked `WindowFromPoint` over the overlay's own opaque demo dot: baseline (click-through off) resolved to the overlay; after Ctrl+Shift+A, resolved to the real window underneath (Notepad, then separately VS Code); toggled back, reverted correctly. Repeated for both overlay approaches (A and B) after switching via hotkey.
4. Found `WS_EX_LAYERED` silently dropping after window creation for both approaches; added a 400 ms periodic re-assertion; re-verified click-through held after an 11-second wait.
5. Ran both capture-exclusion modes (`WDA_EXCLUDEFROMCAPTURE` and opacity-0 fallback); both produced valid-sized PNG captures.
6. Logged memory/CPU every 5s for the session duration; private memory settled around 216-262 MB (3 monitors, spike-only overhead - see caveat in DECISIONS.md).

## Result

Pass, with reservations - see `docs/DECISIONS.md` (2026-10-07, OVL-0) for the full writeup, two real bugs found and fixed, and the items below still needing a human.

## Notes / follow-ups (needs a human on real hardware, not done in this pass)

- [ ] **Screen-share flicker test**: share the screen in Teams, then Zoom, then Meet, watch from a second device, press the capture-exclusion button on a display with marks and one without, record whether/how long marks visibly vanish. Repeat with the opacity-0 fallback. (Roadmap Scenario 2 step 11, Spec RW5 - marked high priority.)
- [ ] **A vs B smoothness/CPU/GPU comparison**: draw a long stroke with each approach active, watch Task Manager's CPU and GPU engine graphs, judge smoothness by feel. Record the winner in `docs/DECISIONS.md`.
- [ ] Confirm click-through still holds over a much longer session (this pass only confirmed ~11 seconds after the periodic-reassert fix).
- [ ] Re-run the mixed-DPI bounds and click-through checks on a _different_ real multi-monitor machine if available, to confirm this isn't specific to this one dev machine's display configuration.
