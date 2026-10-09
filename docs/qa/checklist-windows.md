# Windows Release Checklist

Status: Scenario 27 hardening and automated evidence are implemented; release acceptance is pending. An unchecked item is not a pass. macOS is deferred; this checklist certifies Windows only.

## Record

Record date, tester, machine, Windows build, application version/commit, SDK/runtime, GPU/driver, display IDs/resolutions/scales/orientation/arrangement, theme, and whether this is an unpackaged or installed build. Use `records/TEMPLATE.md` for hands-on evidence. Archive local CSV/JSON, crash-log review and observations with the build identity. Do not include screen content, typed text, document paths or credentials in diagnostics.

For every check below, record **Pass**, **Fail** or **Blocked**, machine, evidence path and any issue. Tick only Pass. A documented performance exception needs an owner, rationale and approval; it does not silently become a pass.

## Automated Gates

Development baseline (2026-10-09): 314 Windows tests and all 36 contracts passed. Settings schema, shared JSON, theme-token, Windows parity and banned-package checks passed. Sampler one-row/timed output, no-overwrite and network-rejection tooling checks passed. Shared-vector tests require build outputs beneath the repository; an initial TEMP-output run failed fixture lookup and was rerun successfully. This baseline does not sign off hardware, Narrator, budgets or a 30-minute application soak; repeat these gates on the release candidate and attach its build identity.

- [ ] Windows solution builds in Release without errors; all unit, architecture, Interop and WPF tests pass. Preserve the test output and commit.
- [ ] All contract rules have executable coverage; settings schema, shared JSON, generated themes and parity hashes pass.
- [ ] Third-party notices are generated and nonempty; banned networking/telemetry/update dependencies are absent.
- [ ] Sampler regression checks pass. Short sampler tests are tooling checks, not application performance evidence.
- [ ] Error tests cover export-directory failure, capture/preparation failure, hotkey rollback, activation/resume conflicts, and queued messages after suspension/scope exit.

## Display And Input Matrix

- [ ] Overlay is transparent and visible on every connected display in Drawing/Quick Annotate; committed marks remain after mode changes.
- [ ] Click-through works over both empty canvas and opaque marks in Background/click-through modes. Drawing-only shortcuts do not affect the underlying application.
- [ ] Native bounds match physical display bounds at 100%, 125%, 150% and 200% DPI, including three monitors, mixed DPI, negative coordinates and portrait orientation (RW1/RW2).
- [ ] Long strokes, shapes and text remain responsive; pointer-to-ink target is one frame/16 ms at 60 Hz. Record the measurement method, not only a subjective impression.
- [ ] Taskbar and Start-menu interaction do not displace the overlay permanently; repeat after focus changes and idle (RW4).
- [ ] Ten physical unplug/replug cycles in Drawing and Background: overlay/input readiness within one second, toolbar on primary when its monitor disappears, retained marks on reconnect, no stray native windows, and memory return toward a warmed baseline.
- [ ] Display updates during toolbar dragging settle after release. Repeat with Settings/About open, capture pending, scale/resolution changes, and display sleep/wake.

## Capture And Sharing

- [ ] Browser and media-player hardware video, including full screen, freeze without an unexplained black frame on integrated and discrete GPUs; audio and underlying playback continue (RW3).
- [ ] Freeze off performs no capture; Refresh excludes previous frozen images, annotations and toolbar. Undo edits marks rather than baked-in copies.
- [ ] First and repeat capture meet 100 ms at 1080p and 250 ms at 4K, or an approved exception is recorded. Record backend/fallback and driver; current cold-DXGI exceptions remain open.
- [ ] Protected content and capture failure are handled safely; drawing remains usable with a transparent fallback. No bypass of content protection is attempted.
- [ ] Teams, Zoom and Meet: observe from a second device while sharing, capturing and refreshing on marked/unmarked displays; test affinity and opacity fallback and record visible flicker (RW5).
- [ ] Ten frozen sessions release sources and return memory toward baseline, including dual-4K displays.

## Accessibility

- [ ] Keyboard-only: Windows+B opens the tray, Show Toolbar brings focus to controls after capture, Tab/Shift+Tab remain in the toolbar, Space/Enter operate controls, and Esc exits without leaving an invisible focused window.
- [ ] Keyboard-only: open Settings from the focused toolbar; traverse every section, record with Enter, cancel with Esc, clear/reset/swap bindings, and close back to the toolbar. Verify tool-options sliders and popup close.
- [ ] Narrator: announce window, tool and swatch names, selected/toggle states, shortcut values, action-specific clear names, slider labels/ranges and export/error status. Test actual announcements, not only AutomationProperties.
- [ ] Focus indicators remain visible on all controls, including Close, in Light/Dark/System and real Windows high contrast. Swatch colors remain unchanged while selection/focus indicators are discernible.
- [ ] Settings and toolbar remain usable with text scaling and small/portrait displays; no clipped text or unreachable controls.

## Errors And Lifecycle

- [ ] Deny access to an isolated export destination; failure is visible, no partial PNG survives, and retry works. Do not change ACLs on the user's real Pictures directory.
- [ ] Reserve a test hotkey in another program, then rebind/enter Drawing/resume. Clear feedback is shown, saved/previous bindings are preserved, and releasing the conflict permits recovery.
- [ ] Force capture/preparation failure using the automated fakes; verify status, transparent fallback, restored window/input state, Esc and Quit. Record real hardware failures separately.
- [ ] Corrupt settings recover with backup; atomic writes, debounce, startup restore and shutdown flush work without unrelated data loss.
- [ ] Repeated mode changes, dialogs, text editing, exports and duplicate launches leave one instance, no orphan windows, leaked registrations or continuing process after Quit.

## Budgets And Soak

Spec 5.8 targets: private memory Background dual-1080p <90 MiB / dual-4K <130 MiB; Drawing/frozen dual-1080p <160 MiB / dual-4K <260 MiB; idle CPU <1%; start-to-tray <2 s; self-contained installer <110 MiB. Record actual display/profile and mode; do not compare a three-display workload to a two-display target as if equivalent. MiB uses 1,048,576 bytes. Live background, whiteboard and selected-shape targets apply only when those future features ship, not as implied completed features.

From the repository root, use a unique local output path:

```powershell
$app = Get-Process -Name Drona.Wpf -ErrorAction Stop
.\windows\build\Measure-DronaSoak.ps1 -ProcessId $app.Id -DurationSeconds 1800 -IntervalSeconds 5 -OutputPath "$env:LOCALAPPDATA\Drona\QA\mixed-soak.csv"
```

For a separate dual-1080p Background measurement, pass `-MemoryBudgetMiB 90 -CpuBudgetPercent 1`. The CPU percentage is normalized across logical processors; the CSV also includes the one-core equivalent. The first CPU row is empty because there is no preceding interval. JSON flags are observations, not acceptance. End-minus-start memory is not a leak verdict: review warmed baseline, trend, mark/history growth and return after Clear/exit. The script never overwrites evidence and rejects UNC/network-drive output. Ctrl+C/early process exit must be reviewed as incomplete.

- [ ] Record a genuine 30-minute session on two or three monitors: drawing all tools, undo/redo/clear, text editing, mode and freeze toggles, Refresh/export, Settings/About, real plug/unplug and sleep/wake. Annotate workload/time ranges outside the numeric CSV.
- [ ] Review crash logs and responsiveness; sampler reaching 30 minutes does not prove the mixed workload occurred or that there was no crash/restart.
- [ ] Review private/working-set trend after warm-up and repeated release; handle/thread counts remain bounded, no monotonic unexplained growth or leftover windows.
- [ ] Run separate idle/Drawing measurements on required dual-1080p/dual-4K profiles and record budget pass/fail or approved exceptions; independently measure startup, ink/capture latency and installer size.

## Fresh Machine And Release Decision

- [ ] Clean Windows 10 and Windows 11 VMs: install, launch offline, discover tray, draw, undo, configure shortcuts, export, quit and uninstall. Record runtime requirements, signing/security prompts and leftover process/data. Packaging/signing completion belongs to Scenario 28 and is not certified here.
- [ ] Archive evidence and issues, fix failures and rerun affected checks. Every blocked hardware/human check remains visible.
- [ ] Review `../PARITY.md`: all shipped Windows behavior has evidence or an explained limitation; future/unshipped behavior and deferred macOS are not labelled complete.
- [ ] Release owner signs off every required check/exception. Do not mark Scenario 27 accepted or proceed to release certification with unexplained failures.
