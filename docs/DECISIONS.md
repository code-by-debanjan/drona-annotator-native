# Decisions

Records the outcome of every scenario gate and spike (Roadmap sections 1.1 item 5, and 6). One entry per decision, newest first.

Format: `## <date> - <Scenario ID>: <short title>`, then what was tried, the result, and the decision taken.

## 2026-10-07 - DSP-1 (Scenario 7, Windows): display service

Built `Drona.Windows.Interop/Displays` (`IDisplayNativeApi`/`RawMonitor`/`DisplayPathInfo`, `Win32DisplayNativeApi`, `WindowsDisplayService`), `Drona.Windows.Interop/Native/IWindowMessageSource`, `Drona.Wpf/Composition/MessageWindow`, and `Drona.Core/Abstractions/IDisplayService`. 11 new tests (72 total), all passing: 8 against a fake `IDisplayNativeApi`/`IWindowMessageSource` (stable id survives a simulated replug that changes the GDI device name, "Display N" fallback when the friendly name is missing, GDI-name fallback when no display-config path matches at all, primary sorted first, bounds/scale passthrough, debounce collapses a message burst to exactly one `DisplaysChanged`, unrelated messages are ignored), plus 2 tests against the REAL Win32/DisplayConfig P/Invoke on this machine's actual 3-monitor hardware, plus a `MessageWindow` test confirming a real hidden `HWND_MESSAGE` window receives forwarded messages.

**Significant live finding, not just theorized**: running the real `Win32DisplayNativeApi` test without first calling `SetProcessDpiAwarenessContext` returned **scale 1.0 for all 3 monitors and DISPLAY1's bounds virtualized to 1280x720** - even though this exact machine's real configuration (confirmed in Scenario 2) is 150%/125%/100% scale with DISPLAY1 physically 1920x1080. Adding `SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2)` in the test's static constructor immediately fixed this (scale read back correctly as 1.5/1.25/1.0, bounds as the real physical pixels). This was never a bug in `Win32DisplayNativeApi` itself - `GetDpiForMonitor`/monitor rects are virtualized by Windows for any DPI-**unaware** CALLING PROCESS (the `dotnet test` host has no such manifest), independent of the actual per-monitor settings. The real shipped app is unaffected (its `app.manifest` already declares PerMonitorV2 from Scenario 1), but this was an easy trap for the **test** to fall into and silently validate the wrong code path. Recorded here and in repo memory as a reusable fact for any future diagnostic/test code that queries monitor DPI.

The `DISPLAYCONFIG_*` structs needed for the stable id and friendly name (`QueryDisplayConfig`/`DisplayConfigGetDeviceInfo`) have real union-typed fields (`modeInfoIdx`, `flags`) that are deliberately modeled as plain same-size fields rather than full C bitfield unions, since their individual bits are never read - only the struct's overall size/layout matters for correct marshaling. `DISPLAYCONFIG_MODE_INFO` is modeled as an empty `[StructLayout(Explicit, Size = 64)]` placeholder for the same reason (the mode array must be correctly sized for `QueryDisplayConfig` to populate successfully, but its contents are never read).

Live data from this machine's real hardware (3 monitors) also surfaced a REAL instance of the "Display N" fallback being necessary: one of the three real monitors reports an **empty** friendly name from `DISPLAYCONFIG_TARGET_DEVICE_NAME`, confirming the fallback path isn't just a defensive-only branch.

The debounce window is configurable (`debounceMilliseconds`, default 300) specifically so tests can use a short interval (20-30 ms) instead of waiting a real 300 ms, keeping the test suite fast while still proving the real debounce behavior.

Not wired into the running app's composition root in this scenario (no `CompositionRoot.cs` yet) - this scenario's "Touches" list is the display service and its native/message-window plumbing only; wiring it into `App.xaml.cs` to drive the real overlay manager is Scenario 8's job.

**Manual matrix** (roadmap plan step 8: "1, 2 and 3 monitors; a portrait monitor; a monitor left of or above the primary; re-plugging into different ports") is only partially covered: this dev machine's real 3-monitor, mixed-DPI, negative-coordinate configuration was exercised live (not a portrait monitor, and no actual physical re-plug was performed - only simulated via the fake API). A true physical re-plug test still needs a human.

Decision: Scenario 7 acceptance criteria met for the Windows track (automated + one live-hardware check). Proceed to Scenario 8 (overlay per display).

## 2026-10-07 - RND-2 (Scenario 6, Windows): all five tools, group opacity, smoothing, text

Extended `ToolController` (Arrow → all five tools: Rectangle/Ellipse via a stored drag anchor + `Rect2.FromPoints`, Pen via point accumulation, Text via a new `CreateText` placement factory since it is clicked, not dragged) and `ShapeRenderer` (added `DrawRect`, `DrawEllipse`, `DrawPen` - a `StreamGeometry` built from `PenSmoothing`'s kept points/quadratic segments/final line, round caps and joins - and `DrawText` using `FormattedText`). Added `Drona.Wpf/Overlay/TextEntryBox` (a `TextBox` with public `Commit()`/`Cancel()` so tests can drive it without real keyboard focus, same testable-wrapper pattern as `AnnotationCanvas`) and `ITextInputHost` (an empty forward-looking hook for Scenario 12's real window-activation wiring). 14 new tests added (61 total), all passing.

All 4 roadmap acceptance items verified: (1) a self-crossing semi-transparent pen stroke's peak alpha does not exceed a single, non-crossing pass of the same stroke/style - proven by comparing rendered peak alpha values rather than hand-computing an exact crossing pixel through quadratic Bezier math (judgment call, recorded here); (2) each tool's committed shape matches a checked-in golden image (rect, ellipse, pen, text, plus the existing arrow); (3) the Text tool commits non-empty text on Enter, commits nothing on empty text, and Esc cancels, all exercised directly via `TextEntryBox.Commit()`/`Cancel()`; (4) 2,000 mixed shapes followed by one Undo resyncs the visual host in well under 200 ms (a generous, regression-catching floor, not an exact spec number - Spec 5.8 gives no numeric target for this specific case, only "pointer to ink latency within one frame").

`PenSmoothing`'s single-kept-point case (a tap, not a drag) now renders as a filled dot sized by the pen weight, since the roadmap's quad-segment construction alone has nothing to draw for zero segments and no final line.

Text rendering uses "Segoe UI" (the Spec's own documented Windows fallback font), not a bundled custom typeface - no font assets exist in the repo yet; true bundled-font wiring is deferred to whichever scenario first adds `Drona.Wpf/Assets/Fonts`, and does not block this scenario's behavior contract (commit/cancel/opacity/geometry), which is unaffected by which font renders the glyphs.

Performance profiling "on a laptop" (roadmap step 6) and the real smoothness/responsiveness feel are explicitly not substitutable by an automated test - same category as Scenario 5's "feels immediate" item - flagged here, not silently assumed done.

Decision: Scenario 6 acceptance criteria fully met for the Windows track (automated portion). Proceed to Scenario 7 (display service).

## 2026-10-07 - RND-1 (Scenario 5, Windows): canvas with committed and live layers, Arrow tool

Built `Drona.Wpf/Rendering` (`ShapeRenderer`, `ShapeVisualHost`, `LiveLayer`, `AnnotationCanvas`) and a minimal `Drona.Core/Application/ToolController` (Arrow only; Scenario 6 adds the other four tools). All 4 roadmap acceptance items verified with 9 new tests (47 total in the solution): a drag's stored end point equals the release position; 50 committed shapes stay untouched (0 extra `Add`/`Remove` calls on `ShapeVisualHost`) while a new drag repeatedly updates only the live layer; undoing one committed arrow triggers exactly one `Remove` call and zero extra `Add` calls on the remaining shape; a rendered arrow matches a checked-in golden PNG within an average per-channel tolerance (anti-aliasing is not pixel-exact).

`AnnotationCanvas`'s WPF mouse event handlers are thin wrappers around public `BeginDrag(Point)`/`UpdateDrag(Point)`/`CommitDrag()`/`CancelDrag()` methods, so tests drive drags directly without simulating real WPF input routing (consistent with this project's established preference for authoritative, non-synthetic verification over simulated input). Added `Xunit.StaFact` 1.1.11 (the xunit-v2-compatible line, not the newer xunit-v3-based 4.x line) to `Drona.Wpf.Tests` for `[WpfFact]`, since WPF visual-tree and `RenderTargetBitmap` rendering need a real STA thread with a Dispatcher.

The golden image (`Drona.Wpf.Tests/Rendering/GoldenImages/arrow.png`) was produced by a throwaway generator test (rendered once, saved to disk, then the generator file was deleted) rather than hand-computed, since pixel output isn't something to hand-derive; the comparison test tolerates anti-aliasing differences via an average per-channel difference threshold rather than requiring an exact match.

`ShapeVisualHost.Sync(shapes)` diffs against its own tracked ids and adds/removes only the delta, per the roadmap's "add and remove visuals individually" guidance - this works against `DisplayCanvasStore`'s existing generic `Changed` event from Scenario 4 without needing more granular per-shape events added to Core.

Not verified by this automated pass (needs the user, same category as Scenario 2's unverifiable items): "drawing feels immediate on a 60 Hz display" is inherently a human-judgment smoothness call, not something a render-counter test can substitute for.

Decision: Scenario 5 acceptance criteria fully met for the Windows track (automated portion). Proceed to Scenario 6 (RND-2, remaining four tools).

## 2026-10-07 - CORE-2 (Scenario 4, Windows): history and global undo

Built `Drona.Core/Domain/History` (`IHistoryCommand`, `CommitShapeCommand`, `ClearAllCommand`, `UndoCoordinator`) and `Drona.Core/Application/DisplayCanvasStore`, exactly matching the roadmap's prescribed `UndoCoordinator` code. All 6 roadmap acceptance items verified: reverse-order undo/forward-order redo across two displays, a new commit clearing Redo, Clear all as one undo step, unplugged-display shapes persisting (true by construction - the store has no "remove display" operation at all), the 200-command depth cap dropping the oldest without error, and the `history-sequences.json` sequence runner. 11 new tests added (38 total in the solution), all passing; 5 new contract rules covered (C-HIST-1..5).

`shared/test-vectors/history-sequences.json` had only one sequence (commit A,B,A then undo x3). Added three more, hand-traced: undo x3 then redo x3 (checks redo restores in forward order), clear-all-then-one-undo (checks Clear all is exactly one undo step), and a new-commit-after-undo case (checks the stale redo entry is gone, not just emptied-then-silently-ignored). `parity-guard.py` re-seeded after this intentional vector change.

The shared vector's shape ids are plain strings (`"s1"`, `"s2"`) but `Shape.Id` is a `Guid`; the test runner maps each vector id to a deterministic `Guid` via `MD5(id)` so the same vector works without changing the real `Shape` type to use string ids just for testing.

`DisplayCanvasStore` lives under `Application/`, not `Domain/`, yet `Domain/History`'s commands reference it directly - this looks backwards for a typical Domain/Application layering but is exactly what the roadmap's own file-placement specifies (both are in the same `Drona.Core` assembly; the architecture test only forbids WPF/Win32/System.Drawing dependencies, not intra-assembly folder layering).

Decision: Scenario 4 acceptance criteria fully met for the Windows track. Proceed to Scenario 5.

## 2026-10-07 - CORE-1 (Scenario 3, Windows): domain model - shapes, style, geometry

Built `Drona.Core/Domain` (Shapes, Style, Geometry, Input, Displays) with no WPF/Win32 dependency, per Spec 5.2/5.3. All 4 roadmap acceptance items verified against shared test vectors: arrow head geometry (`geometry.json` "arrowHead", tolerance 0.01), rectangle normalization regardless of drag direction (`geometry.json` "rectNormalize"), style clamping (`geometry.json` "styleClamp" plus extra per-field clamp/rounding cases), and pen smoothing (`pen-smoothing.json`, newly filled in - see below). 23 new tests added (27 total in the solution), all passing; `check-contract-coverage.py --check` covers the 7 rules this scenario introduces (C-TOOL-1..5, C-SET-3, C-KEY-2); `parity-guard.py` re-seeded after intentionally changing `pen-smoothing.json`.

`shared/test-vectors/pen-smoothing.json` was only a placeholder before this scenario (no worked example existed anywhere in the docs). Filled it in with 5 hand-computed cases (decimation-only, one quad segment, decimation+curve combined, degenerate single point, two quad segments) using a concrete, documented algorithm: decimate points closer than `minDistance` to the last kept point, then for kept points `P0..Pn` build quadratic segments `(control=Pi, end=midpoint(Pi,Pi+1))` for `i=1..n-2`, with a final `lineTo(Pn)`. This is a judgment call (the spec only names the two ingredients, not the exact segment construction), recorded here so macOS implements the identical algorithm later for parity.

One build-time finding: a C# namespace and a type inside it sharing the same simple name (`Drona.Core.Domain.Style` namespace containing a `Style` type) breaks from a **sibling** namespace (`Drona.Core.Domain.Shapes`) - the compiler resolves the bare name to the enclosing/sibling namespace before the `using`-imported type, giving a confusing "is a namespace but is used like a type" error. Fixed by fully qualifying the property type in `Shape.cs` instead of renaming the namespace (spec's folder-name-mirrors-namespace convention is otherwise preserved).

`KeyCombo`/`DefaultShortcuts`/`AppAction` were implemented as data types only (parse/format + the Windows default table) - the duplicate/reserved-combo validation engine (`ShortcutValidator`) is explicitly out of scope here per the roadmap (that belongs to `KEY-1`, Scenario built on top of this one).

Decision: Scenario 3 acceptance criteria fully met for the Windows track. Proceed to Scenario 4 (CORE-2, history and undo).

**Verdict: GO, with two findings fixed in the spike and one mitigation that must carry forward into Scenario 8+.** Built `windows/spikes/OverlaySpike.Wpf` per the roadmap plan: both overlay approaches (A: `AllowsTransparency`, B: DWM glass via `WindowChrome`), one overlay per monitor, a separate always-interactive toolbar, a global hotkey (Ctrl+Shift+A, five hotkeys total for driving the spike without mouse clicks), GDI capture with both exclusion fallbacks, and a memory/CPU logger. Verified with real automated evidence (native self-checks and `WindowFromPoint`/`GetWindowLongPtr` queries - **not** synthetic clicks, per Roadmap section 4) on this machine's genuine 3-monitor, mixed-DPI setup (DISPLAY1 150%, DISPLAY2 125%, DISPLAY3 100%).

**Acceptance items checked automatically, with real evidence:**

- **Click-through routes to the real window underneath, both directions, for both approaches** - confirmed via `WindowFromPoint` resolving to Notepad's/VS Code's own PID when click-through is on (even over the overlay's own _opaque_ drawn content, not just empty transparent area), and back to the overlay's own PID when off. Verified holding after an 11-second wait, not just immediately after toggling.
- **Each overlay exactly covers its monitor on a real mixed-DPI setup** - confirmed via `GetWindowRect` vs `rcMonitor` on all 3 real monitors at 3 different real scale factors, after a fix (below).
- **Capture exclusion** - both `WDA_EXCLUDEFROMCAPTURE` and the opacity-0 fallback ran successfully and produced plausible-sized (~3.7 MB) PNG captures.
- **Memory** - idle private memory settled around 216-262 MB across this session (3 monitors, toolbar, heavy spike-only diagnostic logging, two capture tests). This is **higher than Spec 5.8's ~90 MB target for 2x1080p**, but not a fair comparison yet: this is 3 monitors not 2, plus unoptimized spike-only overhead (verbose file logging on every check, two overlay implementations loaded side by side). Revisit with the real, leaner app in Scenario 8.
- **Toolbar always clickable regardless of click-through state** - true by construction (confirmed via code review): `SetClickThroughAll` only ever touches the overlay windows, never the toolbar's own `HWND`; the toolbar's ex-style never gained `WS_EX_TRANSPARENT` in any log across the whole session.

**Two real bugs found and fixed live, not just theorized:**

1. **Mixed-DPI overlay bounds mismatch.** The very first self-check run showed DISPLAY2 and DISPLAY3's overlays _not_ matching their monitor rectangles (DISPLAY1, the primary at creation-time DPI, matched fine) - exactly the `WM_DPICHANGED` rescale problem Spec 5.4.3 warns about. Fixed by (a) setting the window's `Left`/`Top` in DIP scaled by the _target_ monitor's own scale _before_ `Show()`, so the HWND is created with that monitor's DPI context from the start, and (b) hooking `WM_DPICHANGED` to re-assert the exact physical bounds if Windows still tries to rescale. Re-verified: all 3 monitors matched exactly afterward.
2. **`WS_EX_LAYERED` gets silently dropped after the window is shown, for _both_ approaches A and B**, not just once at startup - confirmed via direct `GetWindowLongPtr` reads showing it present right at `SourceInitialized` (`0x80008`) but missing later (`0x080000A8`, no `0x80000` bit) even though neither approach's own code ever removes it. Without `WS_EX_LAYERED`, `WS_EX_TRANSPARENT` alone does not route clicks through (the exact class of bug the sibling Flutter project hit historically). **This was not a one-time quirk**: re-asserting it once inside `SetClickThrough` was not sufficient on its own in every case tested. Mitigation applied: a periodic timer (400 ms, the same safety-net pattern Spec 5.4.3 already plans for topmost maintenance) that checks and re-asserts `WS_EX_LAYERED | WS_EX_TRANSPARENT` while click-through is on. Held correctly through an 11-second test after the fix.

**Not yet resolved - flagged, not silently assumed:**

- **Root cause of finding 2 is not fully understood**, only mitigated. Whether it's WPF's own `AllowsTransparency` handling, `WindowChrome`'s glass-frame extension, or a DWM-composition interaction, is unconfirmed. The periodic re-assertion works but carry it forward explicitly into Scenario 8 (`OverlayManager`) rather than assuming a one-shot fix is enough there too.
- **A vs B smoothness/CPU/GPU comparison while drawing a long stroke** (plan step 5) was not done - that is a genuine human-judgment task needing Task Manager observation, not something this automated pass can substitute for.
- **Screen-share flicker test with Teams/Zoom/Meet and a second device** (plan step 11, marked high priority in Spec RW5) was **not done** - needs real meeting software and a second device to watch the shared stream, neither available in this pass. The capture-exclusion mechanism itself works (produced valid captures); only the _visible flicker during a live share_ is unverified.
- **GPU usage** was not measured (only CPU% and memory were automatable here).

**Decision:** proceed to Scenario 3 (Windows track). The three Windows-only items above are logged here and must get a real hands-on pass (`docs/qa/records/`) before Scenario 24 (screen capture) is considered done, not before Scenario 2 is "re-closed" - Scenario 2's own automatable acceptance items all pass.
