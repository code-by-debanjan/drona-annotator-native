# macOS Release Checklist

Status: Scenario 27 is in progress. Unchecked items are not passes. Later features are not yet implemented; no release acceptance is implied. Distribution is GitHub-only, per the project owner's decision.

## Evidence

For each check, record Pass, Fail or Blocked, date, tester, app version and commit, macOS version, Mac model, architecture, display resolutions/scales/arrangement, build signing and sandbox status, and evidence or issue. Use [the record template](records/TEMPLATE.md). Do not record screen content, typed text, credentials or private document paths. A performance exception needs an owner, rationale and approval.

## Automated baseline

- [ ] Release build and app/core tests pass for the release candidate; record skipped tests and warnings.
- [ ] Shared contract vectors, settings schema and generated tokens are checked against the release candidate.
- [ ] Bundled third-party notices are present; confirm no unexpected network capability or telemetry.
- [ ] Capture denial, failure, stale completion and output-write failure are covered; rerun affected tests after fixes.

## Displays, input and modes

- [ ] Overlay covers each display, including menu bar and Dock, across Spaces and other apps' full-screen windows; verify z-order after activation (RM1).
- [ ] Test a notch, auto-hiding menu bar, mixed Retina/non-Retina, negative coordinates, portrait and three displays (RM6/RM7); verify pointer alignment at each scale.
- [ ] Click-through works on empty and annotated regions; Drawing, Quick Annotate, toolbar visibility and return states behave correctly.
- [ ] Toolbar first click registers; menu-bar icon is legible in light and dark appearances; no Dock icon or app-switcher entry.
- [ ] Ten physical unplug/replug cycles in Drawing and Background: overlay and input ready within one second, toolbar recovers to primary, marks return, native windows do not accumulate, and memory returns toward a warmed baseline.
- [ ] Test unplugging during toolbar drag, pending capture and text editing, plus display sleep/wake. Verify no orphan panel or suspended hotkeys.
- [ ] Carbon shortcuts operate across apps, do not persist outside their scope, and work in a sandboxed build without Accessibility permission (RM4/RM9).
- [ ] Type and commit/cancel text while another app was active; focus and shortcuts are restored (RM5).

## Capture, permission and privacy

- [ ] On a clean account, explanation precedes the Screen Recording prompt; test allow, decline, Settings and cancellation. Drawing remains usable without permission (RM3).
- [ ] Observe and document the system's periodic screen-recording reminder and subsequent behavior. Do not assume its frequency or response.
- [ ] Freeze and refresh exclude Drona windows and annotations at each scale; disabled freeze performs no capture. Save output has correct dimensions and orientation.
- [ ] Browser and media-player video, including full-screen playback, freezes without a black frame; underlying playback and audio continue, and live video returns on exit.
- [ ] Capture failure and protected content do not block transparent drawing; no content-protection bypass is attempted.
- [ ] Verify first and repeat capture times at 1080p and 4K on Apple Silicon and Intel against 100 ms and 250 ms targets; record measured values and exceptions.
- [ ] Frozen frames are released after exit/disable, including dual-4K sessions. Screenshots are saved only on request; diagnostics contain no screen content or typed text.

## Accessibility

- [ ] With VoiceOver and keyboard alone, enter the toolbar, traverse and operate every tool, swatch, action and slider, and exit without leaving an invisible focused window.
- [ ] Traverse Settings, record/cancel/clear/swap shortcuts, read status and errors, and close with focus restored.
- [ ] Verify announced labels, selected/toggle states, shortcut values and focus indicators in Light, Dark and increased-contrast modes.
- [ ] Test small displays and larger text sizes for clipped or unreachable controls.

## Performance and soak

Spec 6.8 targets: Background footprint under about 60 MB on dual 1080p or 90 MB on dual 4K; Drawing with freeze under about 120 MB or 200 MB respectively; idle CPU under 1%; pointer-to-ink within one frame; app size under about 20 MB. Record the measurement method and profile; use Activity Monitor or `footprint` and retain local measurements.

- [ ] Record separate warmed Background and Drawing measurements on both display profiles, idle CPU, app size, ink latency and capture times; report failures or approved exceptions.
- [ ] Run a genuine 30-minute mixed-workload soak with two or three displays: drawing, text, undo/redo/clear, mode and freeze toggles, refresh, export, settings and physical plug/unplug.
- [ ] Review memory trend, crash reports, responsiveness and leftover windows; a timed idle run alone is not a mixed-workload soak.
- [ ] Repeat key permission, hotkey, display, capture and performance checks in the sandboxed build.

## Later features and release

- [ ] Once implemented, verify native color dialog focus/z-order, Done/Cancel/Esc and drawing-hotkey restoration (RM12).
- [ ] Once implemented, verify Eraser mode menu and that its shortcut reaches other apps when disabled; measure the 2,000-shape budget (RM13).
- [ ] Once implemented, test live capture indicator/energy (RM10), login-item status and user approval (RM11), whiteboard, clipboard export and image placement.
- [ ] On a clean machine, install the GitHub-distributed build, launch offline, draw, undo, quit and uninstall; document signing warnings and retained settings.
- [ ] Review [parity](../PARITY.md) row by row with evidence, explain every difference, archive results, and resolve failures or formally approve exceptions before release.
