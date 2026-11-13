# Scenario 25: Frozen Background QA

Status: Windows and macOS implementations have automated checks; hands-on acceptance remains pending on both platforms. This checklist is not a completed hands-on record.

## Automated Evidence

- Startup connects the existing lifecycle/layer to batch capture, mode transitions, live preferences, Refresh, persisted first-use hint and shutdown release. Exports also exclude frozen images.
- The Windows regression suite passes 304 tests; contract coverage passes all 36 rules. Settings schema, shared JSON, theme-token and Windows parity checks pass. Opt-in native tests are not counted as hardware evidence during this regression run.
- Parallel capture prepares/excludes Drona windows once, captures displays concurrently, and restores windows after all captures.
- Each display is gated until its frame or transparent fallback is ready. Pending capture cancels unfinished strokes and text entry without overriding dialog suspension.
- Drawing exit, toggle-off and stale completion cannot restore a previous frame. Refresh replaces the frame without changing modes; repeated Drawing hooks do not capture again.
- Turning freezing off or entering click-through during pending capture immediately restores the requested toolbar visibility; window-scope cleanup does not override newer dialog suspension or restore a toolbar after exit.
- Capture/preparation failures are logged and drawing remains available. The hint is emitted only after capture exclusion is restored and its preference survives settings reload.
- Pixel rendering verifies an opaque bitmap below the annotation canvas, DPI `96 * scale`, and return to the existing alpha-2 transparent input surface after clearing its source.
- Frozen frames are not written to disk; layer references are cleared on Drawing exit and shutdown.

## Timing Mitigation

Scenario 24 now verifies correct DXGI pixels without fallback on Intel Iris Xe at 1080p/150%, after bounded acquisition ignores initial frames with no desktop presentation. Initial captures measured 101-161 ms, DXGI repeats 57-97 ms, and GDI repeats 29-40 ms. Cold DXGI still exceeds the 100 ms target. Scenario 25 inherits the cached GDI fallback for unsupported/empty outputs, captures displays in parallel, gates pointer input while capture is pending, and permits Esc or tray-click exit during capture. Durations are logged under `FrozenBackground`. These measures do not establish the 4K target or eliminate first-session latency; performance acceptance remains open. Scenario 24's protected-video, second-GPU and screen-sharing acceptance gates also remain pending.

On macOS, capture latency has not been measured. The implementation captures displays concurrently, gates each overlay until its frame is ready, allows exit while capture is pending, and lets users disable freezing; on capture failure it restores transparent drawing. These are mitigations for slow or failed capture, not evidence that the 100 ms or 250 ms targets are met. Measure both first and repeat capture on Apple Silicon and Intel before acceptance.

## Hands-On Checklist

Record machine, OS, GPU/driver, displays and observed timings using `records/TEMPLATE.md`.

- [ ] Play hardware-accelerated video in a browser and media player, including full-screen playback, on integrated and discrete GPUs. Enter Drawing/Quick Annotate: the displayed frame freezes rather than turning black. Exit: live video returns caught up; audio continues throughout.
- [ ] With two 4K displays, measure private/working-set memory before Drawing, during Drawing and after repeated exits with capture tasks finished. Check return toward baseline and no monotonic growth; do not count a one-time runtime allocation as a bitmap leak.
- [ ] Measure first and subsequent capture at 1080p and 4K, targeting under 100 ms and 250 ms respectively. Record any target miss and the fallback backend.
- [ ] Trigger slow/unavailable capture. Drawing input is ignored only until readiness; failed displays permit drawing transparently. Esc and tray-click exit remain usable, with no late image or toolbar resurrection.
- [ ] Turn freezing Off in Settings and with the snowflake: no capture occurs, live content remains visible. Turn On during Drawing: a new frame appears. Restart and verify the saved preference.
- [ ] Right-click the snowflake > Refresh background; also bind Refresh and Toggle Freeze shortcuts. New frames exclude annotations and toolbar, and Undo still removes marks instead of revealing baked-in copies.
- [ ] Verify the first successful frozen session shows the hint once, including toolbar-free Quick Annotate. Subsequent sessions and restart do not repeat it.
- [ ] Observe animated content, clocks, a live terminal and video-call tiles. Note that all displayed content appears paused, while underlying applications and audio continue.
- [ ] Watch the shared stream from a second device in Teams, Zoom and Meet during capture and Refresh, including the opacity fallback where exclusion is unavailable. Record flicker and frame behavior.

Do not mark Scenario 25 fully accepted until the required hardware checks have a hands-on record.
