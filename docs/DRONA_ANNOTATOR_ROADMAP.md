# Drona Annotator: Implementation Roadmap (Native Edition)

### Scenario-by-scenario build plan: Windows in C# + WPF, macOS in Swift

Version 0.7 (Native) · Draft · October 2026
Companion to `DRONA_ANNOTATOR_TECH_SPEC.md` (called **Spec** below). References like "Spec 5.4.3" point to its sections.

> **2026-11-13 product decision:** macOS is distributed through GitHub only, not the Mac App Store. References below to App Review, App Store Connect, TestFlight, paid store distribution, and store approval gates are superseded and do not apply. Signing and notarization for GitHub downloads remain undecided. The macOS GitHub Actions workflow is removed in this change; until it reaches the relevant branch, disable the existing workflow in GitHub as well. Run its build, test, shared-validation, architecture, and parity checks locally. Development may continue while unavailable hardware checks remain open, but they must pass before release; do not mark those checks or the spike gate complete without evidence. See [DECISIONS.md](DECISIONS.md).

---

## 1. How to Use This Roadmap

1. **Do the scenarios in number order.** Scenario N builds only on scenarios with a smaller number.
2. **Two apps, one contract.** Drona Annotator is two separate native apps (Windows: C# + WPF; macOS: Swift). They share no source code; they share the **behavior contract** (Spec section 3) and the **parity kit** (`shared/`: JSON test vectors, settings schema, design tokens).
3. **Every scenario has the same shape:** a shared **Goal** and shared **Acceptance** criteria (both apps must pass them), then a **Windows (WPF)** block and a **macOS (Swift)** block, each with its own folders, implementation plan and checks.
4. **Three phases:**
   - **Phase 0: macOS feasibility (first macOS work, scheduled for next year).** Do the small macOS part of Scenario 1 and the **macOS (Swift)** block of **Scenario 2**, including the **App Review submission**, before any other macOS scenario. It is delayed to next year because it needs a Mac and an Apple Developer Program membership, neither of which exist yet. Windows work proceeds now and is not blocked by it; once Mac access exists, Phase 0 runs before Scenario 3 onward for macOS, and the Mac plan is decided from its result.
   - **Phase 1: Windows.** Do only the **Windows (WPF)** block of Scenarios 1 to 36. Skip the macOS blocks. Scenarios 1 to 28 end in the first release (Scenario 28); Scenarios 29 to 36 are the **final feature set** and end in the feature-complete release (see the final release gate after Scenario 36).
   - **Phase 2: macOS (next year).** Do the **macOS (Swift)** block of Scenario 1 (the remaining steps) and of Scenarios 3 to 36, in the same order (Scenario 2 was done in Phase 0). Use the finished Windows app, `docs/PARITY.md` and `docs/PARITY-PENDING.md` as the reference for behavior.
5. **Gates.** Scenario 2 is a spike for each OS. If it fails, stop, record the decision in `docs/DECISIONS.md`, and revisit the approach before building on top.
6. **Acceptance criteria** use Given / When / Then, so they can become manual checks or automated tests.
7. **Parity.** Any behavior that differs between the apps is written into `docs/PARITY.md` when the scenario is finished. If a scenario changes behavior, update Spec section 3 and the shared vectors **first**.

### 1.1 Anatomy of every scenario

| Field                                   | What it tells you                                                                                  |
| --------------------------------------- | -------------------------------------------------------------------------------------------------- |
| **ID, Module, Size (W / M), Builds on** | Short code, module, planning size for the Windows and macOS blocks, and required earlier scenarios |
| **Goal**                                | What the scenario delivers                                                                         |
| **Acceptance (both apps)**              | Given / When / Then checks that both apps must pass                                                |
| **Windows (WPF) block**                 | Folders (Touches), numbered implementation plan with key code, Windows-only checks                 |
| **macOS (Swift) block**                 | Folders (Touches), numbered implementation plan with key code, macOS-only checks                   |
| **Do not proceed until**                | The gate before the next scenario                                                                  |
| **Done when**                           | A reminder to tick the Definition of Done                                                          |

### 1.2 Sizes (one developer)

S: 1 to 3 days. M: 4 to 7 days. L: 1 to 2 weeks. XL: 2+ weeks. Planning guesses, not commitments.

### 1.3 Definition of Done (every scenario, for the app being built)

- [ ] Acceptance criteria pass on the target OS.
- [ ] Unit tests added for new logic, including the **shared test vectors** where the scenario defines them.
- [ ] Architecture rules still pass (Spec 5.3 and 6.3).
- [ ] No new network package or permission.
- [ ] Memory and CPU still inside the budget (Spec 5.8 and 6.8) where the scenario can affect them.
- [ ] If behavior differs from the contract or from the other app: Spec section 3 (and 3.14, `rules.json`) and `docs/PARITY.md` are updated.
- [ ] Tests carry the `// contract: C-XXXX-N` tags of the rules they cover, and the parity guard and coverage check pass in CI.
- [ ] Key events of the scenario are written to the **local diagnostic log** (never content), and any self-check it needs exists.
- [ ] If the scenario adds a setting: its default value, its entry in `settings.schema.json`, its place in the Settings dialog and a regression check with the setting **Off** all exist.
- [ ] For scenarios listed in section 4 (Verification Plan): a **hands-on record** exists in `docs/qa/records/` (machine, OS build, monitors, steps, result). Synthetic clicks or keystrokes are not accepted as proof.

### 1.4 Working agreements

- **macOS:** use the single `mac-implementation` branch for all scenarios and identify each scenario in its commit message. Windows keeps its existing scenario-branch convention.
- **Follow the numbered steps in order** and commit after each step so a failed step is easy to undo.
- **Write the tests named in the plan before or with the code.**
- **Code samples are sketches.** They show the shape of the solution and the traps to avoid. Verify API names against the SDK and library versions you pin.
- **If a step turns out wrong, change the plan** in the same pull request, so the roadmap stays true.
- **Each pull request** lists: scenario ID, which acceptance items were checked and how, memory and CPU numbers if relevant, and any parity difference recorded.
- **Windows work is done on Windows, macOS work on a Mac.**

---

## 2. Scenario Index

| #   | ID     | Scenario                                                | Builds on (#)                                   | Size W | Size M | Gate        |
| --- | ------ | ------------------------------------------------------- | ----------------------------------------------- | ------ | ------ | ----------- |
| 1   | SOL-1  | Repository, projects, CI, parity kit                    | none                                            | M      | S      |             |
| 2   | OVL-0  | Spike: transparent click-through overlay                | 1                                               | M      | L      | Yes         |
| 3   | CORE-1 | Domain: shapes, style, geometry                         | 1                                               | M      | M      |             |
| 4   | CORE-2 | History and global undo                                 | 3                                               | M      | M      |             |
| 5   | RND-1  | Canvas with committed and live layers, Arrow tool       | 2, 3                                            | L      | L      |             |
| 6   | RND-2  | All five tools, group opacity, smoothing, text          | 5                                               | L      | L      |             |
| 7   | DSP-1  | Display service                                         | 1                                               | M      | M      |             |
| 8   | OVL-1  | Overlay per display, exact bounds                       | 5, 7                                            | L      | M      |             |
| 9   | CORE-3 | Mode controller and state machine                       | 4                                               | M      | S      |             |
| 10  | TBR-1  | Toolbar window: tools, colors, actions                  | 6, 8, 9                                         | L      | L      |             |
| 11  | TBR-2  | Style controls                                          | 10                                              | M      | S      |             |
| 12  | OVL-2  | Click-through integration and layer order               | 9, 10                                           | M      | M      |             |
| 13  | KEY-1  | Shortcut model, defaults, validation, scopes            | 3                                               | M      | S      |             |
| 14  | KEY-2  | Global hotkey service with scoped registration          | 9, 13                                           | M      | M      |             |
| 15  | TBR-3  | Vertical layout and idle collapse                       | 10, 11                                          | M      | M      |             |
| 16  | TBR-4  | Active tool cursor indicator                            | 6, 13                                           | S      | S      |             |
| 17  | SET-1  | Persistence                                             | 10, 13                                          | M      | S      |             |
| 18  | SET-2  | Themes: System, Light, Dark                             | 10                                              | S      | S      |             |
| 19  | SET-3  | Settings dialog and shortcut editor                     | 13, 14, 17, 18                                  | L      | L      |             |
| 20  | SET-4  | About dialog                                            | 19                                              | S      | S      |             |
| 21  | TRY-1  | Background mode and Quick Annotate logic                | 9, 13                                           | M      | S      |             |
| 22  | TRY-2  | Tray / status item and single instance                  | 21                                              | M      | M      |             |
| 23  | CAP-1  | Capture abstraction and export compositor               | 6                                               | M      | M      |             |
| 24  | CAP-2  | Screen capture implementation and permission            | 23, 8                                           | L      | L      |             |
| 25  | CAP-3  | Frozen background while drawing                         | 9, 24                                           | M      | M      |             |
| 26  | DSP-2  | Monitor hot-plug                                        | 8, 10                                           | M      | S      |             |
| 27  | QA-1   | Hardening, accessibility, soak                          | 1 to 26                                         | L      | L      |             |
| 28  | PKG-1  | Packaging, signing, release                             | 27                                              | L      | XL     |             |
| 29  | SET-5  | Launch at login                                         | 19, 22, 28                                      | M      | S      |             |
| 30  | TBR-5  | Four-color palette and custom color dialog              | 3, 10, 13, 17                                   | M      | M      |             |
| 31  | SEL-1  | Eraser: shape and pixel modes (setting)                 | 4, 6, 12, 13, 17, 19                            | L      | L      |             |
| 32  | CORE-4 | Per-display undo (setting)                              | 4, 10, 17, 19, 31                               | S      | S      |             |
| 33  | CAP-4  | Copy screenshot to the clipboard                        | 23, 24                                          | S      | S      |             |
| 34  | WBD-1  | Whiteboard mode (Settings section, board color)         | 4, 8, 9, 10, 12, 17, 19, 23, 26, 30, 31, 32, 33 | L      | M      |             |
| 35  | CAP-5  | Live background drawing without a full freeze (setting) | 19, 24, 25, 26, 34                              | L      | L      | Yes (spike) |
| 36  | WBD-2  | Images on the whiteboard                                | 3, 4, 23, 31, 32, 33, 34                        | M      | M      |             |

Scenario 2's macOS block is done first, in Phase 0, once a Mac and an Apple Developer Program membership exist (currently planned for next year); every other macOS block follows it in Phase 2.

**Phase 0 exit (macOS feasibility):** the sandboxed spike has run from TestFlight, the App Review result is recorded in `docs/DECISIONS.md`, and the Mac distribution plan (store or notarized download) is decided.
**Phase 1 exit (Windows):** Windows v1.0 published (Scenario 28); then Scenarios 29 to 36 built and the feature-complete Windows release published through the same workflow (final release gate after Scenario 36); the Windows checklist archived; `docs/PARITY.md` has the Windows baseline.
**Phase 2 exit (macOS):** the macOS app (Scenarios 1 to 36) live on the Mac App Store and the parity table has no unexplained difference. Because the macOS port starts from the finished Windows app, its first public release already contains the full feature set.

**Scope freeze:** Scenarios 29 to 36 are the last features (Spec 1.5, section 8 below). After them there is no further feature development in either app.

---

## 3. Scenarios

### Scenario 1 · Repository, projects, CI, parity kit

**ID:** `SOL-1` · **Module:** SOL · **Size:** W: M / M: S · **Builds on:** none

**Goal:** Both codebases build and test in CI, and the shared parity kit exists.

**Acceptance (both apps):**

- **Given** a fresh clone on Windows, **when** the Windows build and tests run, **then** they succeed.
- **Given** a fresh clone on a Mac, **when** `swift test` (DronaCore) and the Xcode build and tests run, **then** they succeed. (Phase 2.)
- **Given** the files in `shared/`, **when** CI validates them, **then** every JSON file parses and every settings example validates against `settings.schema.json`.
- **Given** a pull request that makes the core layer import a UI framework (WPF types, `AppKit`, `SwiftUI`), **when** CI runs, **then** it fails.
- **Given** a pull request that changes a file under `shared/test-vectors/`, **when** the verified-vectors hash of an active app is not updated, **then** the parity guard fails (and while macOS is `pending`, the change is listed in `docs/PARITY-PENDING.md`).
- **Given** a rule in `shared/contract/rules.json` with no `// contract:` tag in an active app's tests, **then** the coverage check fails.
- **Given** the app starts, **then** it writes a local diagnostic log file (no network).

#### Windows (WPF)

**Touches:** `shared/`, `windows/`, `.github/workflows/ci-windows.yml`, `docs/`.

**Implementation plan:**

1. Create the repo with the layout from Spec 4.1 (`docs/`, `shared/`, `windows/`, a placeholder `macos/`).
2. **Parity kit (done once, now):**
   - `shared/schemas/settings.schema.json` from Spec 3.11;
   - `shared/test-vectors/*.json` with the example entries from Spec 4.2 (valid JSON; later scenarios 3, 4, 9, 13 and 17 fill in the expected values);
   - `shared/design/tokens.json` with placeholder values (Spec appendix C);
   - generator scripts `shared/tools/gen-tokens-xaml.py` (written in Scenario 18) and a stub for Swift;
   - a CI job `validate-shared` that parses all JSON and validates settings examples (for example with `check-jsonschema`).
3. `cd windows`; `dotnet new globaljson --sdk-version <x> --roll-forward latestFeature`; `dotnet new sln -n DronaAnnotator.Windows`.
4. Create the projects from Spec 5.2: `Drona.Core` (classlib), `Drona.Windows.Interop` (classlib, Windows target), `Drona.Wpf` (`dotnet new wpf`), and the four test projects. `dotnet sln add` each.
5. References exactly as Spec 5.3: Core references nothing; Interop references Core; Wpf references Core and Interop.
6. `Directory.Build.props` (nullable, implicit usings, latest language, warnings as errors when `CI=true`) and `Directory.Packages.props` (central versions).
7. `Drona.Architecture.Tests` with NetArchTest (below).
8. Test helper `SharedVectors` (below) used by every later test project.
9. `ci-windows.yml` on `windows-latest`, triggered by `windows/**` and `shared/**`: setup-dotnet from `global.json`, build, test, banned-package check (fail if a project references telemetry, crash-reporting or update packages).
10. **Parity guards (Spec 4.4):** create `shared/phase.json` (`windows: active`, `macos: pending`), `shared/contract/rules.json` (the IDs from Spec 3.14), `shared/tools/parity-guard.py` and `shared/tools/check-contract-coverage.py`, and `windows/tests/.verified-vectors`. Add a `parity-guard` CI job that runs on every pull request touching `shared/`, `windows/` or `macos/`. Test it by changing a vector without updating the hash (must fail).
11. **Diagnostic log foundation (Spec 3.13, 5.4.11):** `IDiagnosticLog` in Core and a rolling-file implementation; log app start (version, OS, architecture). Every later scenario logs its key events through it.
12. Create `docs/qa/records/` and a one-page template for hands-on records (section 4).

**Key code:**

```cs
public class DependencyRules
{
    [Fact]
    public void Core_has_no_ui_or_os_dependencies()
    {
        var result = Types.InAssembly(typeof(Drona.Core.AssemblyMarker).Assembly)
            .ShouldNot().HaveDependencyOnAny("System.Windows", "Drona.Wpf", "Drona.Windows.Interop", "System.Drawing")
            .GetResult();
        Assert.True(result.IsSuccessful);
    }
}

public static class SharedVectors
{
    public static string Path(string file)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(System.IO.Path.Combine(dir.FullName, "shared", "test-vectors")))
            dir = dir.Parent;
        return System.IO.Path.Combine(dir!.FullName, "shared", "test-vectors", file);
    }
}
```

**Windows checks:** push a throwaway branch where Core references WPF; CI must fail; delete it.

#### macOS (Swift)

**Touches:** `macos/`, `.github/workflows/ci-macos.yml`.

**Implementation plan:**

1. In Xcode, create a macOS **App** project `DronaAnnotator` (Swift, AppKit lifecycle) in `macos/`. Bundle id `com.drona.annotator`; deployment target macOS 14; remove the storyboard and default window; add `main.swift` that starts an `NSApplication` with an `AppDelegate`; set `LSUIElement` to YES.
2. Create a local **Swift Package** `DronaCore` in `macos/DronaCore` (platforms: macOS 14; a library target and a test target) and add it to the app target.
3. Add the `SharedVectors` helper to `DronaCoreTests` (below).
4. Create empty `Drona.MAS.entitlements` and `Drona.Direct.entitlements` (filled in Scenario 2 and 28).
5. `ci-macos.yml` on `macos-latest`, triggered by `macos/**` and `shared/**`: `swift test --package-path macos/DronaCore`, `xcodebuild ... build test`, and a check that fails if any file under `DronaCore/Sources` imports `AppKit`, `SwiftUI`, `Cocoa` or `ScreenCaptureKit`.
6. Confirm `shared/` validation also runs from this workflow.
7. Add `DiagnosticLogging` in `DronaCore` and a rolling-file implementation in the app (Spec 6.4.11); log app start. Add `macos/DronaCore/Tests/.verified-vectors` (it is only enforced once `shared/phase.json` marks macOS `active`).
8. **Phase 0 scope:** only steps 1, 3, 5 (the build and test commands) and 7 are needed for the Scenario 2 spike. Do the rest when Phase 2 starts.

**Key code:**

```swift
enum SharedVectors {
    static func url(_ file: String, from path: String = #filePath) -> URL {
        var dir = URL(fileURLWithPath: path).deletingLastPathComponent()
        while dir.path != "/" {
            let candidate = dir.appendingPathComponent("shared/test-vectors")
            if FileManager.default.fileExists(atPath: candidate.path) { return candidate.appendingPathComponent(file) }
            dir.deleteLastPathComponent()
        }
        fatalError("shared/test-vectors not found")
    }
}
```

**macOS checks:** the app launches with no Dock icon and quits cleanly; a throwaway commit that imports `AppKit` in `DronaCore` fails CI.

**Do not proceed until:** CI is green for the platform you are building and the architecture rule demonstrably fails on a bad import.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 2 · Spike: transparent click-through overlay (GATE)

**ID:** `OVL-0` · **Module:** OVL · **Size:** W: M / M: L · **Builds on:** Scenario 1

**Goal:** Prove, on each OS, the overlay approach the rest of the app depends on, within the memory budget. This decides whether the approach continues.

**Acceptance (both apps):**

- **Given** an overlay window, **when** click-through is on, **then** clicks reach the app beneath on **every** monitor; **when** it is off, **then** the overlay receives the clicks.
- **Given** both states, **then** a drawn dot stays visible and the background stays transparent (no black or solid rectangle).
- **Given** a separate toolbar window, **then** it is always clickable, whatever the click-through state.
- **Given** two monitors at different scales (for example 100% and 150%), **then** each overlay exactly covers its monitor, including the taskbar area (Windows) or the menu bar and Dock (macOS).
- **Given** a global hotkey, **then** it toggles click-through while another app is focused.
- **Given** memory readings in idle and while drawing, **then** they are recorded and compared with the budget (Spec 5.8 and 6.8).
- **macOS only:** the overlay also appears over another app's full-screen window and on every Space; the toolbar responds on its **first** click; the hotkey works with **no Accessibility permission**; a capture excludes the overlay; a **sandboxed TestFlight build** installs, runs offline and passes all of this.
- **macOS only (Phase 0):** the spike is a minimal but **real** annotator (overlay, at least arrow and pen, the hotkey, a capture) so App Review sees a working purpose; it is **submitted to App Review with manual release** and the outcome (approved, rejected with reasons, or questions) is recorded.
- **macOS only:** the **fallback** ways to work without global hotkeys are tried and recorded: Drawing-scope shortcuts handled as ordinary key events while the panel is key, and Quick Annotate reachable from the status item alone (Spec 6.4.5).
- **Windows only:** during an active **screen-sharing call** (Teams, Zoom and Meet), when a capture runs with the capture exclusion on a display **that has marks**, any flicker the viewers see (watched on a second device) is recorded; the **opacity-0 fallback** is tested the same way; and a capture on a display **with no marks** applies no exclusion at all. A decision is written (exclusion rules from Spec 5.4.8, or another approach).

#### Windows (WPF)

**Touches:** `windows/spikes/OverlaySpike.Wpf` (not in the solution), `docs/DECISIONS.md`.

**Implementation plan:**

1. Create `spikes/OverlaySpike.Wpf` (a plain WPF app).
2. **Overlay window, approach A (`AllowsTransparency`):**

```xml
<Window WindowStyle="None" AllowsTransparency="True" Background="Transparent"
        ShowInTaskbar="False" Topmost="True" ResizeMode="NoResize" ShowActivated="False">
  <Ellipse Width="40" Height="40" Fill="#CCFF3B30" HorizontalAlignment="Left" VerticalAlignment="Top" Margin="200,200"/>
</Window>
```

3. In `SourceInitialized`, get the HWND (`WindowInteropHelper`) and add `WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE`. Write `SetClickThrough(hwnd, bool)`: toggle `WS_EX_TRANSPARENT`, then `SetWindowPos(... SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED)`.
4. **Approach B (DWM glass):** a second window without `AllowsTransparency`, using `WindowChrome` with `GlassFrameThickness = -1`, `HwndSource.CompositionTarget.BackgroundColor = Colors.Transparent`, and `WS_EX_LAYERED | WS_EX_TRANSPARENT` for click-through (with `SetLayeredWindowAttributes(hwnd, 0, 255, LWA_ALPHA)` once).
5. Compare A and B while drawing a long stroke: CPU, GPU use (Task Manager), smoothness. Record the winner.
6. Toolbar window: small, topmost, `WS_EX_NOACTIVATE`, with a button toggling click-through on every overlay.
7. Global hotkey: a hidden message-only `HwndSource` and `RegisterHotKey(Ctrl+Shift+A)` (first draft of Scenario 14).
8. Monitors: enumerate with `EnumDisplayMonitors`; create one overlay per monitor; place each with `SetWindowPos` in physical pixels; log `GetWindowRect` versus `rcMonitor`.
9. Log memory every 5 seconds (`Process.PrivateMemorySize64`) and read Task Manager's private working set.
10. Test matrix: one monitor; two at the same scale; two at different scales; click on a text editor beneath in both states; check the taskbar area is covered.
11. **Screen-share capture test (do this now, not in Scenario 24):** add a button that captures a display (GDI is enough for the spike) with `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)` applied to the overlay for the capture only, then restored. Start a call in Teams, then Zoom, then Meet, share the screen, and watch the shared stream from a second device while pressing the button on a display with marks and on one without. Record whether viewers see the marks vanish and for how long. Repeat with the opacity-0 fallback.
12. Write the result in `docs/DECISIONS.md`: pass or fail per acceptance item, the memory table, the chosen overlay approach (A or B), the screen-share result and the chosen exclusion rule, go or no-go.

**Windows checks:** a stroke follows the pointer without lag; no flicker when toggling; works with an app maximized beneath.

#### macOS (Swift)

**Phase 0: do this block first among macOS work, once a Mac and an Apple Developer Program membership exist (currently planned for next year).** It no longer needs to happen before any Windows scenario — Windows work proceeds now and is unaffected by the delay.

**Touches:** `macos/spikes/OverlaySpike` (separate Xcode project), `docs/DECISIONS.md`.

**Implementation plan:**

1. New Xcode macOS app `OverlaySpike` (AppKit lifecycle, accessory policy).
2. Create `OverlayPanel` exactly as in Spec 6.4.3 (borderless, non-activating panel; level status bar + 1; collection behavior; `constrainFrameRect` override). Put a view that draws one dot.
3. For each `NSScreen`, create a panel and `setFrame(screen.frame, display: true)`.
4. Toolbar: a second non-activating panel at level + 2 with a button toggling `ignoresMouseEvents` on every overlay.
5. Test the menu bar and Dock coverage, another app's full-screen window, every Space (Mission Control), a notch screen, and first-click behavior on the toolbar.
6. Carbon hotkey (`RegisterEventHotKey`, `Ctrl+Shift+A`); confirm it fires from another app and that **no Accessibility prompt** appears.
7. ScreenCaptureKit capture of one display excluding the overlay window numbers (Spec 6.4.8); confirm the Screen Recording prompt appears once.
8. Add `Drona.MAS.entitlements` (sandbox, user-selected read-write, pictures read-write, no network). Archive, upload to TestFlight, install on a second Mac, and repeat steps 5 to 7 offline.
9. Record memory (Activity Monitor "Memory" or `footprint`).
10. Make the spike a **real minimal annotator** (not a blank overlay): arrow and pen tools, the click-through toggle, the hotkey, one capture. Apps with no clear purpose risk a "minimum functionality" rejection that says nothing about the real product.
11. **Submit to App Review.** Create the App Store Connect record with the real bundle id, name and a description of the real purpose; upload the build; fill in the privacy answers ("no data collected") and **review notes** (why Screen Recording is used, that nothing is transmitted, how to test the overlay); choose **manual release**. Record the outcome. If approved, keep the record for the real app and do not release the spike. If rejected, record the exact reasons and answer them (or adjust the design) before deciding.
12. **Try the hotkey fallbacks** (Spec 6.4.5): (a) with the panel as key window, handle the Drawing-scope shortcuts as ordinary `keyDown` events; (b) check that Quick Annotate and the click-through toggle work from the status item alone. Record how each feels.
13. Write the decisions in `docs/DECISIONS.md`: levels used, whether re-ordering on Space changes is needed, the text-editing key behavior, the minimum macOS version, the App Review outcome, the fallback results, and **whether the Mac App Store is feasible**. If it is not, record it and decide the Mac plan (for example notarized direct download, or dropping the capture feature) **before** more Mac work is planned.

**macOS checks:** nothing in the sandboxed build needs Accessibility permission; the overlay still covers the menu bar after switching Spaces.

**Do not proceed until:** the decision is written down for the OS you are building. If both Windows overlay approaches fail to be smooth and click-through capable, stop and consider a plain Win32/Direct2D overlay window before going further. For macOS: record the App Review outcome; if the store is not feasible, decide the Mac business model before any further Mac work. Windows work continues either way.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 3 · Domain: shapes, style, geometry

**ID:** `CORE-1` · **Module:** CORE · **Size:** W: M / M: M · **Builds on:** Scenario 1

**Goal:** The data model and math, fully tested, with no UI, producing the **same numbers in both apps**.

**Acceptance (both apps):**

- **Given** the arrow cases in `shared/test-vectors/geometry.json`, **when** `ArrowGeometry` runs, **then** head length, point A, point B and shaft end match within 0.01. (Example: weight 4, start (100,100), end (200,150) gives `L = 22`, A `(187.245, 132.075)`, B `(178.007, 150.551)`, shaft end `(182.626, 141.313)`.)
- **Given** a drag from a lower-right to an upper-left point, **then** the rectangle is normalized (positive width and height).
- **Given** style values outside their ranges, **then** they are clamped (opacity 0.10 to 1.00, weight 1 to 20, font size 14 to 72, integers rounded).
- **Given** `pen-smoothing.json`, **then** points closer than 1.5 DIP are dropped and the segments match the expected control points.

#### Windows (WPF)

**Touches:** `windows/src/Drona.Core/Domain`, `windows/tests/Drona.Core.Tests`.

**Implementation plan:**

1. Folders under `Drona.Core/Domain` as in Spec 5.2.
2. `SwatchColor` and `Swatches.All` (8 colors; values from `tokens.json`).
3. `Style` with a clamping factory (below). Shape records for the five shapes; `Guid.NewGuid()` ids.
4. `Vec2` and `Rect2` with `Rect2.FromPoints(a, b)`.
5. `ArrowGeometry.Compute(start, end, weight)` returning head length, point A (back direction rotated +28 degrees), point B (rotated -28 degrees) and shaft end (midpoint of A and B). Keep 3.5, 8 and 28 as named constants.
6. `PenSmoothing.Smooth(points, minDistance = 1.5)`.
7. `AppAction`, `KeyCode`, `ModifierKeys`, `KeyCombo`, `DisplayInfo`, `PixelRect`.
8. Tests in `Drona.Core.Tests` that read `geometry.json` and `pen-smoothing.json` through `SharedVectors`; also degenerate cases (zero-length arrow, single-point pen).

**Key code:**

```cs
public static Style Create(SwatchColor c, double opacity, double weight, double fontSize) =>
    new(c, Math.Clamp(opacity, 0.10, 1.0), Math.Clamp(Math.Round(weight), 1, 20),
        Math.Clamp(Math.Round(fontSize), 14, 72));

public static ArrowHead Compute(Vec2 s, Vec2 e, double weight)
{
    double L = 3.5 * weight + 8, a = Math.Atan2(e.Y - s.Y, e.X - s.X) + Math.PI, h = 28 * Math.PI / 180;
    var A = new Vec2(e.X + L * Math.Cos(a + h), e.Y + L * Math.Sin(a + h));
    var B = new Vec2(e.X + L * Math.Cos(a - h), e.Y + L * Math.Sin(a - h));
    return new ArrowHead(L, A, B, new Vec2((A.X + B.X) / 2, (A.Y + B.Y) / 2));
}
```

#### macOS (Swift)

**Touches:** `macos/DronaCore/Sources/DronaCore/Domain`, `macos/DronaCore/Tests`.

**Implementation plan:**

1. Same folders under `DronaCore/Sources/DronaCore/Domain`.
2. `SwatchColor`, `Style` (struct with a clamping `make` factory), `Shape` as an enum with associated values (or structs behind a protocol), all `Codable`, `Equatable`, `Sendable`.
3. `Vec2`, `Rect2.fromPoints(_:_:)`, `ArrowGeometry.compute`, `PenSmoothing.smooth` with the same constants as Windows (put the constants in one `GeometryConstants` enum).
4. `AppAction`, `KeyCode`, `ModifierKeys`, `KeyCombo`, `DisplayInfo`.
5. XCTest cases that decode `geometry.json` and `pen-smoothing.json` with `JSONDecoder` through `SharedVectors` and compare with `accuracy: 0.01`.

**Key code:**

```swift
public static func make(color: SwatchColor, opacity: Double, weight: Double, fontSize: Double) -> Style {
    Style(color: color, opacity: min(max(opacity, 0.10), 1.0),
          weight: min(max(weight.rounded(), 1), 20), fontSize: min(max(fontSize.rounded(), 14), 72))
}
```

**Do not proceed until:** the shared geometry and smoothing vectors pass in the app you are building.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 4 · History and global undo

**ID:** `CORE-2` · **Module:** CORE · **Size:** W: M / M: M · **Builds on:** Scenario 3

**Goal:** Undo, Redo and Clear that work across all displays (decision D5), identical in both apps.

**Acceptance (both apps):**

- **Given** shapes committed on display A, then B, then A, **when** Undo runs three times, **then** they are removed in reverse order across displays; **and** Redo restores them in order.
- **Given** an undone shape, **when** a new shape is committed, **then** Redo is cleared.
- **Given** marks on two displays, **when** Clear all runs, **then** all marks disappear; **and** one Undo restores all of them.
- **Given** a display that is unplugged and replugged, **then** its shapes are still there.
- **Given** more than 200 commands, **when** another is committed, **then** the oldest is dropped without error.
- **Given** the sequences in `shared/test-vectors/history-sequences.json`, **then** the shape ids per display after each step match.

**Vector format** (fill in `history-sequences.json`):

```json
{
  "sequences": [
    {
      "name": "A,B,A then undo x3",
      "steps": [
        { "op": "commit", "display": "A", "id": "s1" },
        { "op": "commit", "display": "B", "id": "s2" },
        { "op": "commit", "display": "A", "id": "s3" },
        { "op": "undo" },
        { "op": "undo" },
        { "op": "undo" }
      ],
      "after": [
        { "A": ["s1"], "B": [] },
        { "A": ["s1"], "B": ["s2"] },
        { "A": ["s1", "s3"], "B": ["s2"] },
        { "A": ["s1"], "B": ["s2"] },
        { "A": ["s1"], "B": [] },
        { "A": [], "B": [] }
      ]
    }
  ]
}
```

#### Windows (WPF)

**Touches:** `Drona.Core/Domain/History`, `Drona.Core/Application`, `Drona.Core.Tests`.

**Implementation plan:**

1. `IHistoryCommand { void Do(); void Undo(); }`.
2. `DisplayCanvasStore`: observable shape list per display id (created on demand), `Add`, `RemoveById`, `SnapshotAll`, `RestoreAll`, `HasAnyShapes`. Never delete a list when a display is unplugged.
3. `CommitShapeCommand(store, displayId, shape)` and `ClearAllCommand(store)` (snapshot in `Do`, restore in `Undo`).
4. `UndoCoordinator` (below).
5. Write the tests first, including a runner that reads `history-sequences.json`.

**Key code:**

```cs
public sealed class UndoCoordinator
{
    private const int MaxDepth = 200;
    private readonly LinkedList<IHistoryCommand> _undo = new();
    private readonly Stack<IHistoryCommand> _redo = new();
    public event EventHandler? Changed;
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    public void Execute(IHistoryCommand cmd)
    {
        cmd.Do(); _undo.AddLast(cmd); _redo.Clear();
        while (_undo.Count > MaxDepth) _undo.RemoveFirst();
        Changed?.Invoke(this, EventArgs.Empty);
    }
    public void Undo()
    {
        if (_undo.Last is not { } node) return;
        _undo.RemoveLast(); node.Value.Undo(); _redo.Push(node.Value);
        Changed?.Invoke(this, EventArgs.Empty);
    }
    public void Redo()
    {
        if (!_redo.TryPop(out var cmd)) return;
        cmd.Do(); _undo.AddLast(cmd);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
```

#### macOS (Swift)

**Touches:** `DronaCore/Sources/DronaCore/Domain/History`, `.../Application`, `DronaCoreTests`.

**Implementation plan:**

1. `protocol HistoryCommand { func apply(); func revert() }`.
2. `DisplayCanvasStore` (`@MainActor @Observable`): `[String: [Shape]]`, same operations as Windows.
3. `CommitShapeCommand` and `ClearAllCommand` as final classes.
4. `UndoCoordinator` (`@MainActor @Observable`) with the same rules (below).
5. XCTest runner for `history-sequences.json`.

**Key code:**

```swift
@MainActor @Observable public final class UndoCoordinator {
    public static let maxDepth = 200
    private var undoStack: [HistoryCommand] = []
    private var redoStack: [HistoryCommand] = []
    public var canUndo: Bool { !undoStack.isEmpty }
    public var canRedo: Bool { !redoStack.isEmpty }

    public func execute(_ cmd: HistoryCommand) {
        cmd.apply(); undoStack.append(cmd); redoStack.removeAll()
        if undoStack.count > Self.maxDepth { undoStack.removeFirst() }
    }
    public func undo() { guard let c = undoStack.popLast() else { return }; c.revert(); redoStack.append(c) }
    public func redo() { guard let c = redoStack.popLast() else { return }; c.apply(); undoStack.append(c) }
}
```

(If `canUndo` does not refresh SwiftUI because the stacks are private, mirror them in an observed counter or make the stacks `private(set)`; verify with the Observation macro.)

**Do not proceed until:** all history sequences pass as unit tests.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 5 · Canvas with committed and live layers, Arrow tool

**ID:** `RND-1` · **Module:** RND · **Size:** W: L / M: L · **Builds on:** Scenarios 2, 3

**Goal:** Draw an arrow on a transparent overlay with a smooth, efficient two-layer canvas.

**Acceptance (both apps):**

- **Given** the overlay in a Drawing state, **when** the user drags, **then** a live arrow follows the pointer exactly and becomes a committed arrow on release (the stored end point equals the release position).
- **Given** 50 committed shapes, **when** the pointer moves during a new drag, **then** the committed shapes are **not** re-rendered (verified by a render counter in a test).
- **Given** a committed arrow, **when** it is undone, **then** exactly that shape disappears and nothing else is redrawn.
- **Given** a known arrow, **then** its render matches the app's own golden image within tolerance.

#### Windows (WPF)

**Touches:** `windows/src/Drona.Wpf/Rendering`, `Drona.Wpf.Tests`.

**Implementation plan:**

1. `ShapeRenderer.Draw(DrawingContext, Shape)` (start with the arrow: round-capped shaft pen plus a filled `StreamGeometry` head from `ArrowGeometry`).
2. `ShapeVisualHost : FrameworkElement` with one `DrawingVisual` per shape (below). `IsHitTestVisible = false`.
3. `LiveLayer : FrameworkElement` with a single `DrawingVisual` redrawn on every mouse move.
4. `AnnotationCanvas` (a `Grid`): committed host + live layer; handles `MouseDown` (capture the mouse, ask `ToolController` for an in-progress shape), `MouseMove`, `MouseUp` (commit with `UndoCoordinator.Execute(new CommitShapeCommand(...))`), `LostMouseCapture` (cancel).
5. Subscribe the host to `DisplayCanvasStore` changes (add and remove visuals individually).
6. Show the canvas in the spike's overlay window; compare the pointer with the arrow end by eye, then with a small test.
7. Golden image test: render the host to a `RenderTargetBitmap` and compare with a stored PNG (tolerance for anti-aliasing).
8. Profile on a 60 Hz display: only the live layer should change during a drag.

**Key code:**

```cs
public sealed class ShapeVisualHost : FrameworkElement
{
    private readonly VisualCollection _visuals;
    private readonly Dictionary<Guid, DrawingVisual> _byId = new();
    public ShapeVisualHost() { _visuals = new VisualCollection(this); IsHitTestVisible = false; }
    protected override int VisualChildrenCount => _visuals.Count;
    protected override Visual GetVisualChild(int i) => _visuals[i];

    public void Add(Shape s)
    {
        var v = new DrawingVisual { Opacity = s.Style.Opacity };   // group opacity (verify)
        using (var dc = v.RenderOpen()) ShapeRenderer.Draw(dc, s);
        _visuals.Add(v); _byId[s.Id] = v;
    }
    public void Remove(Guid id) { if (_byId.Remove(id, out var v)) _visuals.Remove(v); }
}
```

#### macOS (Swift)

**Touches:** `macos/DronaAnnotator/Overlay` (`CanvasView.swift`, `ShapeLayerFactory.swift`, `LiveLayer.swift`).

**Implementation plan:**

1. `ShapeLayerFactory.makeContainer(for:scale:)`: for an arrow returns a container `CALayer` with a stroked shaft `CAShapeLayer` and a filled head `CAShapeLayer`.
2. `CanvasView: NSView` (`wantsLayer = true`) with `committedRoot` and `liveRoot` layers (Spec 6.4.2). Add and remove containers individually (below).
3. Mouse handling: `acceptsFirstMouse` returns true; `mouseDown`, `mouseDragged` (update the live container inside a `CATransaction` with actions disabled), `mouseUp` (commit through `UndoCoordinator`), cancel on `mouseExited` only if the drag ended.
4. Observe `DisplayCanvasStore` to add and remove containers.
5. Hook the canvas into the spike's `OverlayPanel` content view.
6. Test with a counter of `addSublayer` calls: dragging adds nothing to `committedRoot`.
7. Visual check at 1x and 2x scale (`contentsScale`).

**Key code:**

```swift
func addCommitted(_ shape: Shape) {
    let node = ShapeLayerFactory.makeContainer(for: shape, scale: window?.backingScaleFactor ?? 2)
    node.opacity = Float(shape.style.opacity)          // group opacity
    committedRoot.addSublayer(node)
    layersById[shape.id] = node
}
func removeCommitted(id: UUID) { layersById.removeValue(forKey: id)?.removeFromSuperlayer() }
```

**Do not proceed until:** drawing feels immediate on a 60 Hz display (no visible lag) and the render-counter test passes.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 6 · All five tools, group opacity, smoothing, text

**ID:** `RND-2` · **Module:** RND · **Size:** W: L / M: L · **Builds on:** Scenario 5

**Goal:** Rectangle, Ellipse, Pen and Text with correct opacity and smooth strokes.

**Acceptance (both apps):**

- **Given** a semi-transparent pen stroke that crosses itself, **then** the crossing is not darker than the rest of the stroke.
- **Given** each tool, **then** the committed shape matches the contract (3.2): arrow with filled head, bounding-box rectangle and ellipse, smoothed pen, text.
- **Given** the Text tool, **when** the user clicks, types and presses Enter (or clicks elsewhere), **then** the text becomes a static shape; **empty text** commits nothing; **Esc** cancels.
- **Given** 2,000 mixed shapes, **when** the canvas redraws after Undo, **then** it stays responsive (Spec budget).

#### Windows (WPF)

**Touches:** `Drona.Wpf/Rendering` (painters), `Drona.Wpf/Overlay/TextEntryBox`.

**Implementation plan:**

1. Add painters one at a time, each with a golden test before moving on: rectangle (`DrawRectangle`, no fill), ellipse (`DrawEllipse`, no fill), pen, text.
2. Pen: build a `StreamGeometry` from `PenSmoothing` output (`BeginFigure`, `QuadraticBezierTo`), round caps and joins; freeze it.
3. Text: `FormattedText` with the bundled typeface and the current `pixelsPerDip` (`VisualTreeHelper.GetDpi`), drawn with `DrawText`.
4. Group opacity is already provided by `DrawingVisual.Opacity` (Scenario 5); add the self-crossing pen test.
5. `TextEntryBox`: a `TextBox` placed at the click point with the current font size and color; commit on Enter or `LostFocus`; Esc cancels; empty commits nothing. Add an `ITextInputHost` callback so Scenario 12 can activate the window while editing.
6. Performance test: 2,000 mixed shapes, add and remove visuals, assert the time stays under the agreed limit; profile on a laptop.

#### macOS (Swift)

**Touches:** `DronaAnnotator/Overlay` (`ShapeLayerFactory`, `TextEntryField`).

**Implementation plan:**

1. Extend `ShapeLayerFactory`: rectangle and ellipse as stroked `CAShapeLayer`s (no fill); pen as a `CAShapeLayer` whose `CGPath` comes from `PenSmoothing` (`addQuadCurve`), `lineCap`/`lineJoin` round; text as `CATextLayer` with `contentsScale = backingScaleFactor`, `fontSize` from the style, not wrapped.
2. Group opacity is already provided by the container layer's `opacity` (Scenario 5); add the self-crossing pen test (compare pixel values at the crossing in a rendered bitmap).
3. `TextEntryField`: a borderless `NSTextField` placed at the click point; commit on Enter or when it loses first responder; Esc cancels; empty commits nothing. It needs key focus, so call a `setAllowsKey(true)` hook on the panel (implemented in Scenario 12).
4. Performance test: 2,000 shapes, add and remove layers.
5. Check crispness on 1x and 2x screens.

**Do not proceed until:** each tool has a golden-image or pixel test in the app you are building.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 7 · Display service

**ID:** `DSP-1` · **Module:** DSP · **Size:** W: M / M: M · **Builds on:** Scenario 1

**Goal:** A reliable display list with stable ids, friendly names, exact bounds and scale, and debounced change events.

**Acceptance (both apps):**

- **Given** the same monitors after a reboot, or re-plugged in a different port order, **then** each keeps the same id.
- **Given** a monitor that reports no friendly name, **then** its name is "Display N".
- **Given** a burst of change events (for example docking), **then** exactly one `DisplaysChanged` is raised after a 300 ms debounce.
- **Given** several displays, **then** the primary is listed first, and bounds and scale are correct for each (Windows: physical pixels; macOS: points plus scale).

#### Windows (WPF)

**Touches:** `Drona.Windows.Interop/Displays`, `Drona.Wpf/Composition/MessageWindow.cs`, `Drona.Windows.Interop.Tests`.

**Implementation plan:**

1. Declare the Win32 functions (`NativeMethods.txt` for CsWin32, or `DllImport`): `EnumDisplayMonitors`, `GetMonitorInfo`, `GetDpiForMonitor`, `GetDisplayConfigBufferSizes`, `QueryDisplayConfig`, `DisplayConfigGetDeviceInfo`.
2. `MessageWindow` (in `Drona.Wpf`, because it uses `HwndSource`): a hidden message-only window (below). The Interop services receive it through a small `IWindowMessageSource` interface defined in Interop, so Interop stays free of WPF types. Scenario 14 reuses it.
3. `WindowsDisplayService.GetDisplays()`: enumerate monitors; read `rcMonitor` (physical bounds), the primary flag, the GDI name (`szDevice`), and the scale (`GetDpiForMonitor` with the effective-DPI type, divided by 96).
4. Stable id and friendly name: query the active display paths; match each path's source GDI name to `szDevice`; read the target's monitor device path (the id) and friendly name. On any failure use the GDI name as the id and "Display N" as the name.
5. Sort the primary display first.
6. Listen for `WM_DISPLAYCHANGE` and settings-change messages through `IWindowMessageSource`; restart a 300 ms debounce timer on each; raise one `DisplaysChanged` when it fires.
7. Put the raw calls behind `IDisplayNativeApi` so sorting, id fallback and debounce are tested with fakes.
8. Manual matrix: 1, 2 and 3 monitors; a portrait monitor; a monitor left of or above the primary (negative coordinates); re-plugging into different ports.

**Key code:**

```cs
public sealed class MessageWindow : IWindowMessageSource, IDisposable
{
    private readonly HwndSource _source;
    public IntPtr Handle => _source.Handle;
    public event Func<int, IntPtr, IntPtr, bool>? Message;           // msg, wParam, lParam -> handled
    public MessageWindow()
    {
        var p = new HwndSourceParameters("DronaMessageWindow") { ParentWindow = new IntPtr(-3), Width = 0, Height = 0 }; // HWND_MESSAGE (verify)
        _source = new HwndSource(p);
        _source.AddHook(WndProc);
    }
    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool handled)
    { handled = Message?.Invoke(msg, w, l) ?? false; return IntPtr.Zero; }
    public void Dispose() => _source.Dispose();
}
```

#### macOS (Swift)

**Touches:** `DronaAnnotator/Platform/DisplayService.swift`, `DronaAnnotatorTests`.

**Implementation plan:**

1. `DisplayService` conforms to `DisplayProviding` (defined in `DronaCore/Abstractions`).
2. For each `NSScreen.screens`: `localizedName`; the `CGDirectDisplayID` from `deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")]`; the **stable id** from `CGDisplayCreateUUIDFromDisplayID` (convert the `CFUUID` to a string).
3. Bounds in points with a top-left origin: `y = primaryHeight - (frame.origin.y + frame.size.height)`; scale = `backingScaleFactor`; primary = `NSScreen.screens.first`.
4. Observe `NSApplication.didChangeScreenParametersNotification`; 300 ms debounce (a cancelable `Task` sleeping 300 ms); then publish `DisplaysChanged`.
5. Keep the `NSScreen` for each id internally so Scenario 8 can set frames from `screen.frame`.
6. Tests: id fallback, ordering and debounce with a fake screen provider. Manual matrix: external display left of or above the built-in screen, Retina plus non-Retina, display sleep and wake, unplug and replug.

**Key code:**

```swift
func stableId(for screen: NSScreen) -> String? {
    guard let num = screen.deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? CGDirectDisplayID,
          let uuid = CGDisplayCreateUUIDFromDisplayID(num)?.takeRetainedValue() else { return nil }
    return CFUUIDCreateString(nil, uuid) as String
}
```

**Do not proceed until:** the monitor matrix is recorded and ids are stable across reconnection.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 8 · Overlay per display, exact bounds

**ID:** `OVL-1` · **Module:** OVL · **Size:** W: L / M: M · **Builds on:** Scenarios 5, 7

**Goal:** One overlay per display, each exactly covering its monitor, with its own canvas.

**Acceptance (both apps):**

- **Given** two or three monitors (on Windows with different scales), **when** the app starts, **then** each overlay exactly equals its monitor's rectangle.
- **Given** a drawing on each display, **then** strokes align with the cursor within 1 pixel and each display keeps its own marks.
- **Given** the scale of one monitor is changed while running (Windows) or a display is rearranged (macOS), **then** that overlay re-fits its monitor.
- **Given** the toolbar and overlays, **then** the toolbar is always above the overlays.

#### Windows (WPF)

**Touches:** `Drona.Wpf/Overlay`, `Drona.Windows.Interop/Windowing`.

**Implementation plan:**

1. Move the spike's winning overlay (A or B from Scenario 2) into `Drona.Wpf/Overlay/OverlayWindow.xaml`: a `Grid` with the frozen-background placeholder, the `AnnotationCanvas`, and the cursor indicator (later).
2. `WindowController` (Interop) implementing `IWindowController`:
   - `Configure(hwnd, layer)`: styles per Spec 5.4.3;
   - `SetBounds(hwnd, display)`: `SetWindowPos(hwnd, HWND_TOPMOST, x, y, w, h, SWP_NOACTIVATE)` with the display's physical rectangle;
   - `BringToFront(hwnd, layer)`: `SetWindowPos(HWND_TOPMOST, ... SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE)` in the order overlay, toolbar, dialog.
3. `OverlayManager.Reconcile` (below). Create each window with `Left/Top` at the display origin **before** `Show()`; call `Configure` and `SetBounds` in `SourceInitialized`.
4. Handle `DpiChanged` on each overlay and call `SetBounds` again.
5. Bind each overlay's canvas to `DisplayCanvasStore.GetShapes(displayId)`.
6. Unit-test `Reconcile` with a fake controller and fake display lists (add, remove, move, no-op).
7. Manual: log `GetWindowRect` versus `rcMonitor`; draw near each corner and compare with the cursor.

**Key code:**

```cs
public void Reconcile(IReadOnlyList<DisplayInfo> displays)
{
    var wanted = displays.ToDictionary(d => d.Id);
    foreach (var id in _windows.Keys.Where(id => !wanted.ContainsKey(id)).ToList())
    { _windows[id].Close(); _windows.Remove(id); }                 // marks stay in the store

    foreach (var d in displays)
    {
        if (!_windows.TryGetValue(d.Id, out var w)) { w = _factory.Create(d); _windows[d.Id] = w; w.Show(); }
        _controller.Configure(w.Hwnd, OverlayLayer.Overlay);
        _controller.SetBounds(w.Hwnd, d);
    }
    _mode.Reapply();                                              // click-through, scopes, frozen layer
    BringAllToFront();
}
```

#### macOS (Swift)

**Touches:** `DronaAnnotator/Overlay` (`OverlayPanel.swift`, `OverlayManager.swift`).

**Implementation plan:**

1. Move the spike's `OverlayPanel` into the app (Spec 6.4.3). Its content view hosts `CanvasView`, a frozen-background placeholder view and the cursor indicator (later).
2. `OverlayManager.reconcile(_:)` (below): create a panel per display, set its frame from the matching `NSScreen.frame`, order it front, close panels of removed displays (marks stay in the store).
3. Bind each canvas to `DisplayCanvasStore` for its display id.
4. Re-run `reconcile` on `DisplaysChanged` and on `NSWorkspace.activeSpaceDidChangeNotification`.
5. Tests: `reconcile` with a fake panel factory. Manual: displays arranged with negative coordinates, a notch screen, menu bar auto-hide on and off, covering the Dock.

**Key code:**

```swift
func reconcile(_ displays: [DisplayInfo]) {
    let wanted = Set(displays.map(\.id))
    for id in panels.keys where !wanted.contains(id) { panels[id]?.close(); panels[id] = nil }
    for d in displays {
        let panel = panels[d.id] ?? makePanel(for: d)
        panels[d.id] = panel
        if let screen = displayService.screen(for: d.id) { panel.setFrame(screen.frame, display: true) }
        panel.orderFrontRegardless()
    }
    mode.reapply()
    orderAll()
}
```

**Do not proceed until:** the Windows mixed-DPI matrix (Spec 5.4.3) or the macOS arrangement matrix (Spec 6.9) passes.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 9 · Mode controller and state machine

**ID:** `CORE-3` · **Module:** CORE · **Size:** W: M / M: S · **Builds on:** Scenario 4

**Goal:** One place that owns the four states and their side effects, identical in both apps.

**Acceptance (both apps):**

- **Given** each row of `shared/test-vectors/mode-transitions.json`, **when** its event is raised, **then** the new state and the effects (click-through flag, toolbar visibility, Drawing hotkey scope, frozen background request) match the vector.
- **Given** Drawing with the toolbar shown from QuickDrawing, **when** the toolbar is hidden, **then** the state returns to QuickDrawing.
- **Given** `Reapply()`, **then** the current state's effects are applied again (used after display changes).

#### Windows (WPF)

**Touches:** `Drona.Core/Application/ModeController.cs`, `Drona.Core.Tests`.

**Implementation plan:**

1. `AppMode` and `ModeEvent` enums; `IModeEffects` with `SetOverlaysClickThrough(bool)`, `SetToolbarVisible(bool)`, `SetHotkeyScopeActive(HotkeyScope, bool)`, `BeginFrozenBackgroundCapture()`, `ReleaseFrozenBackground()`.
2. `ModeController` with the transition table (below); remember `_modeBeforeToolbar` for `HideToolbar`.
3. One `Apply(old, new)` method for side effects; expose `Current`, `ModeChanged`, `Handle(ModeEvent)` and `Reapply()`.
4. Write the table-driven test that loads `mode-transitions.json` first; then fill the code until it passes.

**Key code:**

```cs
private static readonly Dictionary<(AppMode, ModeEvent), AppMode> Table = new()
{
    [(AppMode.Background, ModeEvent.QuickAnnotate)]                   = AppMode.QuickDrawing,
    [(AppMode.Background, ModeEvent.ShowToolbar)]                     = AppMode.Drawing,
    [(AppMode.Background, ModeEvent.ToggleClickThrough)]              = AppMode.Drawing,
    [(AppMode.QuickDrawing, ModeEvent.QuickAnnotate)]                 = AppMode.Background,
    [(AppMode.QuickDrawing, ModeEvent.Escape)]                        = AppMode.Background,
    [(AppMode.QuickDrawing, ModeEvent.ToggleClickThrough)]            = AppMode.Background,
    [(AppMode.QuickDrawing, ModeEvent.ShowToolbar)]                   = AppMode.Drawing,
    [(AppMode.Drawing, ModeEvent.ToggleClickThrough)]                 = AppMode.ClickThroughWithToolbar,
    [(AppMode.Drawing, ModeEvent.Escape)]                             = AppMode.Background,
    [(AppMode.ClickThroughWithToolbar, ModeEvent.ToggleClickThrough)] = AppMode.Drawing,
    // HideToolbar from Drawing / ClickThroughWithToolbar returns to _modeBeforeToolbar
};
```

#### macOS (Swift)

**Touches:** `DronaCore/Sources/DronaCore/Application/ModeController.swift`, `DronaCoreTests`.

**Implementation plan:**

1. `enum AppMode`, `enum ModeEvent`, `protocol ModeEffects` with the same five methods.
2. `@MainActor @Observable final class ModeController` with a `next(from:event:)` function (a `switch` over the pair, or the same dictionary) and `modeBeforeToolbar`.
3. `apply(old:new:)`, `handle(_:)`, `reapply()`.
4. XCTest that decodes `mode-transitions.json` and checks every transition and its effects.

**Do not proceed until:** every transition and effect row is covered by a passing test.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 10 · Toolbar window: tools, colors, actions

**ID:** `TBR-1` · **Module:** TBR · **Size:** W: L / M: L · **Builds on:** Scenarios 6, 8, 9

**Goal:** A separate, always-interactive toolbar window that controls the app.

**Acceptance (both apps):**

- **Given** overlays in click-through mode, **when** the user clicks a toolbar button, **then** it responds (the toolbar is never blocked).
- **Given** two displays, **when** the toolbar is dragged from one to the other, **then** it moves smoothly across and stays above the overlays.
- **Given** marks on both displays, **when** Undo, Redo or Clear all is pressed, **then** the most recent mark anywhere is undone (or all are cleared), per D5.
- **Given** no marks anywhere, **then** Undo and Clear all show as unavailable.
- **Given** any button, **then** its tooltip shows the current shortcut and it has an accessibility name.
- **Given** the toolbar, **then** it also has a freeze-background toggle (snowflake) that is wired in Scenario 25 (a disabled placeholder until then).

#### Windows (WPF)

**Touches:** `Drona.Wpf/Toolbar`, `Drona.Wpf/Themes` (temporary placeholder styles).

**Implementation plan:**

1. `ToolbarViewModel`: current tool, current color, `CanUndo`, `CanRedo`, `HasShapes`, and commands (SelectTool, SelectColor, Undo, Redo, ClearAll, ToggleClickThrough, HideToolbar, Quit, OpenSettings, SaveScreenshot). It uses only `AppState`, `UndoCoordinator`, `ModeController`, `ShortcutMap` and `DisplayCanvasStore`.
2. Controls in `Toolbar/Controls`: `ToolButton`, `ColorSwatchRow`, `DragHandle`, `GlassPanel` (XAML control templates).
3. `ToolbarWindow.xaml`: `WindowStyle="None"`, `AllowsTransparency="True"`, `Topmost`, `SizeToContent="WidthAndHeight"`; `Configure(hwnd, OverlayLayer.Toolbar)`; never click-through.
4. `DragHandle`: on `MouseLeftButtonDown` call the window's `DragMove()` so the OS moves it across monitors.
5. Enable states: subscribe to `UndoCoordinator.Changed` and `DisplayCanvasStore` changes.
6. Tooltips from `ShortcutMap`; `AutomationProperties.Name` on every control.
7. Initial position: top-left of the primary display with a margin (saving and restoring comes in Scenario 17).
8. Tests: view-model tests for enable states and commands; manual full session across two displays (draw on each, undo, redo, clear, drag the toolbar across).

#### macOS (Swift)

**Touches:** `DronaAnnotator/Toolbar`.

**Implementation plan:**

1. `ToolbarViewModel` (`@Observable`) with the same state and actions, using only `DronaCore` types.
2. `ToolbarPanel: NSPanel` (borderless, `.nonactivatingPanel`, floating, level status bar + 2, same collection behavior as overlays) hosting `ToolbarView` through `NSHostingView`. It never sets `ignoresMouseEvents`.
3. `ToolbarView` (SwiftUI): tool buttons, swatches, action buttons; `.help(...)` tooltips with the current shortcut; `accessibilityLabel` on each control.
4. Drag handle: an `NSViewRepresentable` whose `mouseDown(with:)` calls `window?.performDrag(with: event)`.
5. Enable states come from the observed `UndoCoordinator` and `DisplayCanvasStore`.
6. Initial position: top-left of the primary screen with a margin.
7. Tests: view-model tests. Manual: full session across two displays; first click on a toolbar button while another app is active registers.

**Do not proceed until:** a full draw, undo, redo, clear session works across two displays.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 11 · Style controls

**ID:** `TBR-2` · **Module:** TBR · **Size:** W: M / M: S · **Builds on:** Scenario 10

**Goal:** Weight, font size and opacity sliders with live readouts.

**Acceptance (both apps):**

- **Given** an existing shape, **when** a slider moves, **then** the shape does not change.
- **Given** the Text tool becomes active, **then** the first slider edits the font size range (14 to 72); **when** another tool is chosen, **then** it edits weight (1 to 20) again; each value is remembered separately.
- **Given** the opacity slider, **then** it ranges from 10 to 100 percent with a live numeric readout.

#### Windows (WPF)

**Touches:** `Drona.Wpf/Toolbar/Controls/DialSlider.xaml`, `ToolbarViewModel`.

**Implementation plan:**

1. `DialSlider`: a `Slider` with a custom template plus a numeric readout.
2. View-model properties `Weight`, `FontSize`, `Opacity`; `IsTextToolActive` swaps which of weight or font size the first slider edits (same control, different range and bound property).
3. `AppState.CurrentStyle` builds a `Style` through the clamping factory; `ToolController` copies it into each new shape at creation.
4. Horizontal layout only here (vertical in Scenario 15).
5. Tests: clamping, remapping, "existing shape unchanged".

#### macOS (Swift)

**Touches:** `DronaAnnotator/Toolbar/Controls/DialSlider.swift`, `ToolbarViewModel`.

**Implementation plan:**

1. `DialSlider` SwiftUI view: a `Slider` plus a monospaced readout.
2. Same view-model properties and text-tool remapping as Windows.
3. `AppModel.currentStyle` through `Style.make`; `ToolController` copies it into each new shape.
4. Tests: clamping, remapping, "existing shape unchanged".

**Do not proceed until:** both ranges and the remapping are covered by tests.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 12 · Click-through integration and layer order

**ID:** `OVL-2` · **Module:** OVL · **Size:** W: M / M: M · **Builds on:** Scenarios 9, 10

**Goal:** The eye button and hotkey toggle click-through on all monitors, and the overlays stay above everything they should.

**Acceptance (both apps):**

- **Given** marks on every monitor, **when** the toggle is used, **then** every monitor switches together **and** the marks stay visible in click-through.
- **Given** the user opens something that normally rises above (Windows: taskbar, Start menu; macOS: another app entering full screen, a Space change), **then** within 1 second the overlays, toolbar and dialogs are back in order above it.
- **Given** the Text tool, **when** the user types, **then** the text box receives keys; **after** commit, the overlay no longer takes focus and the previous app is active again.

#### Windows (WPF)

**Touches:** `Drona.Wpf/Composition/ModeEffects.cs`, `Drona.Windows.Interop/Windowing/TopmostWatcher.cs`.

**Implementation plan:**

1. Implement `SetClickThrough` and `SetActivatable` in `WindowController` (already declared in Spec 5.3): `SetActivatable` clears or adds `WS_EX_NOACTIVATE` and calls `SetForegroundWindow` when making a window activatable.
2. `ModeEffects : IModeEffects`: `SetOverlaysClickThrough` loops over every overlay and calls `SetClickThrough`; the other hooks delegate to services.
3. Connect the toolbar eye button and the toggle hotkey to `ModeController.Handle(ToggleClickThrough)`.
4. `TopmostWatcher`: `SetWinEventHook(EVENT_SYSTEM_FOREGROUND, ..., WINEVENT_OUTOFCONTEXT)`; **keep the callback delegate in a field** (otherwise the garbage collector frees it and the hook crashes); on each event re-run `BringAllToFront()`; also run a slow safety timer (a few seconds).
5. Text editing: when `TextEntryBox` opens call `SetActivatable(hwnd, true)`; after commit or cancel call `SetActivatable(hwnd, false)` and restore the previous foreground window.
6. Test: toggle on three monitors; click the taskbar, Start menu and system tray and watch the order recover; type in the text box; 10-minute toggling and drawing session.

#### macOS (Swift)

**Touches:** `DronaAnnotator/App/ModeEffects.swift`, `DronaAnnotator/Overlay/OverlayManager.swift`.

**Implementation plan:**

1. `ModeEffects: ModeEffects` (protocol from Core): `setOverlaysClickThrough` sets `ignoresMouseEvents` on every `OverlayPanel`.
2. Connect the eye button and toggle hotkey to `ModeController.handle(.toggleClickThrough)`.
3. Layer order: `OverlayManager.orderAll()` calls `orderFrontRegardless()` on overlays, then the toolbar, then dialogs. Call it on `NSWorkspace.activeSpaceDidChangeNotification`, on `NSWorkspace.didActivateApplicationNotification`, and after each reconcile.
4. Text editing: `OverlayPanel.allowsKey = true` and `makeKey()` while the text field is first responder; set it back and re-activate the previous app (`NSWorkspace.shared.frontmostApplication` captured before) afterwards.
5. Test: toggle on every display; switch Spaces; enter another app's full screen; type in the text field.

**Do not proceed until:** a 10-minute session of toggling and drawing on two monitors shows no stuck state.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 13 · Shortcut model, defaults, validation, scopes

**ID:** `KEY-1` · **Module:** KEY · **Size:** W: M / M: S · **Builds on:** Scenario 3

**Goal:** The complete shortcut logic, independent of the OS, giving the same answers in both apps.

**Acceptance (both apps):**

- **Given** a combo already used, **when** assigned elsewhere, **then** the validator returns `Duplicate(otherAction)` (the UI offers swap or cancel).
- **Given** a reserved combo for that OS (for example `Alt+F4` on Windows, `Cmd+Q` on macOS), **then** it is rejected.
- **Given** reset to defaults, **then** the table matches Spec 3.6 for that OS and Quick Annotate stays unassigned.
- **Given** `shortcuts.json`, **then** every default, validation case and parse/format round trip gives the expected result.
- **Given** the actions `ToggleFrozenBackground` and `RefreshBackground`, **then** they exist, are in the Drawing scope, and are unassigned by default.

**Vector format** (`shortcuts.json`):

```json
{
  "defaults": {
    "windows": { "ToolArrow": "A", "Undo": "Ctrl+Z" },
    "macos": { "ToolArrow": "A", "Undo": "Cmd+Z" }
  },
  "validation": [
    {
      "os": "windows",
      "action": "ToolPen",
      "combo": "A",
      "expect": "Duplicate:ToolArrow"
    },
    {
      "os": "windows",
      "action": "Undo",
      "combo": "Alt+F4",
      "expect": "Reserved"
    },
    { "os": "macos", "action": "Undo", "combo": "Cmd+Q", "expect": "Reserved" }
  ],
  "roundTrip": ["Ctrl+Shift+Z", "Cmd+Shift+Delete"]
}
```

#### Windows (WPF)

**Touches:** `Drona.Core/Domain/Input`, `Drona.Core/Application/Shortcuts`.

**Implementation plan:**

1. `KeyCode` enum (letters, digits, function keys, `Escape`, `Delete`, `Comma`, and the other keys used by defaults).
2. `KeyCombo.ToString()` and `Parse()` (`"Ctrl+Shift+Z"`).
3. `DefaultShortcuts.ForWindows()` (Spec 3.6); `ShortcutScopes.For(action)` (`Always` for Quick Annotate and the toggle, `Drawing` for the rest).
4. `ShortcutMap` (`Dictionary<AppAction, KeyCombo?>`) with `Get`, `Set`, `ResetToDefaults`, change event.
5. `ShortcutValidator.Validate(action, combo, reserved)` returning `Ok`, `Duplicate`, `Reserved` or `Invalid`; the Windows reserved list lives in the Windows app (Interop or Composition) and is passed in.
6. Tests read `shortcuts.json` for `os = windows`.

#### macOS (Swift)

**Touches:** `DronaCore/Sources/DronaCore/Domain/Input`, `.../Application/Shortcuts`.

**Implementation plan:**

1. Same `KeyCode`, `ModifierKeys` (`.control`, `.shift`, `.alt`, `.command`), `KeyCombo` with `description` and `init?(parsing:)` using the **same neutral strings** as Windows (`Ctrl`, `Shift`, `Alt`, `Cmd`).
2. `DefaultShortcuts.forMacOS()`; the same scopes.
3. `ShortcutMap` and `ShortcutValidator` equivalents; the macOS reserved list provided by the app.
4. Tests read `shortcuts.json` for `os = macos`.

**Do not proceed until:** the validator and scope assignment pass the shared vectors.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 14 · Global hotkey service with scoped registration

**ID:** `KEY-2` · **Module:** KEY · **Size:** W: M / M: M · **Builds on:** Scenarios 9, 13

**Goal:** Real global hotkeys that never hijack keys in other apps (decision D9).

**Acceptance (both apps):**

- **Given** a Drawing state and another app focused, **when** `A` is pressed, **then** Drona selects Arrow.
- **Given** `ClickThroughWithToolbar` (or Background), **when** `Ctrl+Z` / `Cmd+Z` or `A` is pressed in the other app, **then** the other app receives it (Drona does not).
- **Given** the toggle or Quick Annotate shortcut, **then** it works from any app in every state.
- **Given** a combo already taken by another program, **then** registration fails with a clear message and the old binding stays.
- **Given** a rebind at runtime, **then** it takes effect without restarting.
- **Given** a 10-minute session, **then** no registrations leak (the registration count returns to the expected number).

#### Windows (WPF)

**Touches:** `Drona.Windows.Interop/Hotkeys`, `Drona.Windows.Interop.Tests`.

**Implementation plan:**

1. Put the raw calls behind `IHotkeyNativeApi` (`RegisterHotKey`, `UnregisterHotKey`) so the service logic is tested with a fake that counts registrations.
2. `VirtualKeyMap`: `KeyCode` to virtual-key codes; `ModifierKeys` to `MOD_ALT (1)`, `MOD_CONTROL (2)`, `MOD_SHIFT (4)`, `MOD_WIN (8)` plus `MOD_NOREPEAT (0x4000)`.
3. `WindowsHotkeyService` uses the `MessageWindow` from Scenario 7 (handle `WM_HOTKEY = 0x0312`) and a map of hotkey id to action.
4. `Register(action, combo, scope)` stores the binding and calls `RegisterHotKey` only when the scope is active (below).
5. `SetScopeActive(scope, active)` registers or unregisters every binding in that scope. `Always` is active from startup; `Drawing` follows `ModeController` (through `IModeEffects.SetHotkeyScopeActive`).
6. On `WM_HOTKEY`, look up the action and raise `Pressed`.
7. When the shortcut editor records a combo (Scenario 19), call `SuspendAll()` / `ResumeAll()` so pressing the combo does not trigger its own action.
8. Test: count registrations after each mode change; confirm `Ctrl+Z` in Notepad works in `ClickThroughWithToolbar`; test a combo already used by another program.

**Key code:**

```cs
private HotkeyResult RegisterNow(AppAction action, KeyCombo combo)
{
    int id = _nextId++;
    uint mods = ToWin32Modifiers(combo.Modifiers) | MOD_NOREPEAT;
    if (!_api.RegisterHotKey(_window.Handle, id, mods, VirtualKeyMap.ToVk(combo.Key)))
        return Marshal.GetLastWin32Error() == 1409 ? HotkeyResult.AlreadyInUse : HotkeyResult.Failed;
    _ids[action] = id; _actions[id] = action;
    return HotkeyResult.Ok;
}
```

#### macOS (Swift)

**Touches:** `DronaAnnotator/Platform/CarbonHotkeyService.swift`, `KeyCodeMap.swift`.

**Implementation plan:**

1. Implement `CarbonHotkeyService` as in Spec 6.4.5 (`InstallEventHandler` once, `RegisterEventHotKey`, `UnregisterEventHotKey`).
2. `KeyCodeMap`: `KeyCode` to macOS virtual key codes (for example `A` = 0, `Esc` = 53) and `ModifierKeys` to Carbon bits (`cmdKey`, `shiftKey`, `optionKey`, `controlKey`).
3. Scope bookkeeping identical to Windows (`setScope(.drawing, active:)`, `suspendAll()`, `resumeAll()`).
4. Provide the macOS reserved-combo list (`Cmd+Q`, `Cmd+Space`, `Cmd+Tab`, and similar) to the validator.
5. Map `RegisterEventHotKey` failure (`eventHotKeyExistsErr`) to `alreadyInUse`.
6. Test in a normal build and in the **sandboxed** build: no Accessibility prompt ever appears; typing `A` in another app while in `ClickThroughWithToolbar` is not intercepted.

**Do not proceed until:** a 10-minute session shows no leaked or stuck registrations, and on macOS the sandboxed build passes.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 15 · Vertical layout and idle collapse

**ID:** `TBR-3` · **Module:** TBR · **Size:** W: M / M: M · **Builds on:** Scenarios 10, 11

**Goal:** Horizontal or vertical toolbar, plus the collapsed dot.

**Acceptance (both apps):**

- **Given** the layout is switched, **then** it updates immediately and (after Scenario 17) the choice is remembered.
- **Given** vertical layout, **then** the drag handle is rotated 90 degrees, the sliders are vertical, and the settings panel sits beside the bar with Weight above Opacity and a divider between.
- **Given** `ClickThroughWithToolbar` and no interaction for the idle time, **then** the toolbar collapses to a dot; **when** the pointer hovers it, **then** it expands.
- **Given** a layout change, **then** the toolbar does not jump off-screen (it keeps its top-left corner).

#### Windows (WPF)

**Touches:** `Drona.Wpf/Toolbar`.

**Implementation plan:**

1. Bind the content's `StackPanel.Orientation` to `ToolbarLayout` (one template; use two templates only if the layouts diverge).
2. Rotate the drag handle with a `LayoutTransform` (90 degrees in vertical); set `DialSlider.Orientation` to `Vertical`.
3. Keep `SizeToContent`; remember `Left/Top` before the change and restore them after the new size is measured.
4. Layout toggle action wired to `AppAction.ToggleLayout` and to the settings dialog (Scenario 19).
5. Idle collapse: a `DispatcherTimer` restarted on mouse activity; in `ClickThroughWithToolbar` dim at once and collapse to a dot after the idle time; `MouseEnter` expands.
6. Tests: view-model tests for the layout setting and collapse timer (fake clock). Visual check in both layouts and both themes after Scenario 18.

#### macOS (Swift)

**Touches:** `DronaAnnotator/Toolbar`.

**Implementation plan:**

1. In `ToolbarView`, switch between `HStack` and `VStack` (or `AnyLayout`) from the layout setting; rotate the handle with `rotationEffect`.
2. Vertical sliders: a rotated `Slider` with the correct frame and accessibility value, or a small custom vertical slider.
3. Resize the `ToolbarPanel` to the hosting view's fitting size, keeping its top-left corner.
4. Layout toggle action wired as on Windows.
5. Idle collapse: a `Timer` restarted by an `NSTrackingArea` on the panel; hover expands.
6. Tests: view-model tests. Visual check in light and dark appearance.

**Do not proceed until:** both layouts pass a visual check (in both themes after Scenario 18).

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 16 · Active tool cursor indicator

**ID:** `TBR-4` · **Module:** TBR · **Size:** W: S / M: S · **Builds on:** Scenarios 6, 13

**Goal:** A small chip near the pointer shows the active tool's current shortcut letter.

**Acceptance (both apps):**

- **Given** the default shortcuts (Arrow `A`, Rectangle `R`, Circle `C`, Pen `P`, Text `T`), **when** Pen is active in a Drawing state, **then** the chip shows `P`, the same as its shortcut, not `Q`.
- **Given** a click-through state, **then** the chip is hidden.
- **Given** the chip, **then** it never intercepts pointer input (a press passes through to the canvas) and fades in about 100 ms.

#### Windows (WPF)

**Touches:** `Drona.Wpf/Overlay/CursorIndicator.xaml`.

**Implementation plan:**

1. A small bordered `TextBlock` inside each overlay, above the canvas, `IsHitTestVisible = false`.
2. The overlay's `MouseMove` positions it a few pixels up and left of the pointer.
3. Text = first character of the active tool's current binding from `ShortcutMap`; update on tool or binding changes.
4. Opacity animation of about 100 ms; visibility bound to the mode (Drawing states only).
5. Style with the same glass tokens as the toolbar.
6. Tests: remap case, hidden in click-through, input passes through.

#### macOS (Swift)

**Touches:** `DronaAnnotator/Overlay/CursorIndicatorView.swift`.

**Implementation plan:**

1. An `NSView` subview (or a `CATextLayer` in a container) above the canvas with `hitTest` returning `nil` so it never receives events.
2. Update its frame from `mouseMoved` / `mouseDragged` (add an `NSTrackingArea` with `.mouseMoved`, `.activeAlways`, `.inVisibleRect`).
3. Same text rule and 100 ms fade (`CATransaction` with a duration or `NSAnimationContext`).
4. Hide in click-through; style with the tokens.
5. Tests: remap case; confirm events reach the canvas.

**Do not proceed until:** remap and hide behaviors pass tests.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 17 · Persistence

**ID:** `SET-1` · **Module:** SET · **Size:** W: M / M: S · **Builds on:** Scenarios 10, 13

**Goal:** Remember the user's choices safely, with the same file format in both apps.

**Acceptance (both apps):**

- **Given** changes to tool, color, sliders, layout, theme and shortcuts, **when** the app restarts, **then** all are restored.
- **Given** a corrupt `settings.json`, **then** the app starts with defaults and keeps a `settings.json.bak` copy.
- **Given** the saved toolbar display is gone, **then** the toolbar appears on the primary display, fully visible.
- **Given** the files in `shared/test-vectors/settings/`, **then** each old version migrates to the expected current result.
- **Given** the `frozenBackground` setting, **then** it defaults to the value decided in Q8 and round-trips.

#### Windows (WPF)

**Touches:** `Drona.Core/Application/Settings`, `Drona.Windows.Interop/Paths`.

**Implementation plan:**

1. `AppSettings` record matching Spec 3.11, with defaults; `JsonSettingsStore` using `System.Text.Json` (source-generated context). Read at startup; write debounced (about 500 ms after the last change).
2. Atomic write: write `settings.json.tmp`, then `File.Replace` (or move with overwrite).
3. `SettingsMigrator`: a dictionary of upgrade steps applied in order until `schemaVersion` is current.
4. Corrupt file: catch the parse error, rename to `settings.json.bak`, use defaults, log a warning.
5. Connect the persisted values: tool, color, sliders, layout, theme, shortcut overrides, toolbar position.
6. Toolbar restore: find the saved display id in `IDisplayService`, else the primary display; clamp so the toolbar is fully visible.
7. Path `%AppData%\DronaAnnotator`; test packaged and unpackaged.
8. Tests: round trip, migration vectors, corrupt file, missing display.

#### macOS (Swift)

**Touches:** `DronaCore/.../Application/Settings`, `DronaAnnotator/Platform/AppPaths.swift`.

**Implementation plan:**

1. `AppSettings: Codable` with the same field names and defaults; `SettingsStore` encodes with `JSONEncoder` (`.prettyPrinted`, `.sortedKeys`).
2. Atomic write: `data.write(to: url, options: .atomic)`; debounce with a cancelable `Task` (500 ms).
3. `SettingsMigrator` working on the decoded dictionary before decoding to the struct, with the same upgrade steps and vectors.
4. Corrupt file handling identical to Windows.
5. Path `~/Library/Application Support/DronaAnnotator` (the sandbox container in store builds).
6. Toolbar restore through `DisplayProviding`, clamped to `screen.frame`.
7. Tests: the same vectors as Windows.

**Do not proceed until:** migration from a fabricated older `schemaVersion` passes in the app you are building.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 18 · Themes: System, Light, Dark

**ID:** `SET-2` · **Module:** SET · **Size:** W: S / M: S · **Builds on:** Scenario 10

**Goal:** Toolbar and dialogs follow the chosen or OS theme, from one shared set of tokens.

**Acceptance (both apps):**

- **Given** System mode, **when** the OS theme changes, **then** the toolbar updates live.
- **Given** Light or Dark, **then** it is forced regardless of the OS.
- **Given** the 8 annotation swatches, **then** they never change with the theme.
- **Given** `tokens.json`, **then** the generated Windows and macOS token files match it (CI re-runs the generators and fails on a difference).

#### Windows (WPF)

**Touches:** `shared/tools/gen-tokens-xaml.py`, `Drona.Wpf/Themes`.

**Implementation plan:**

1. Write `gen-tokens-xaml.py`: reads `tokens.json`, writes `Tokens.Light.xaml` and `Tokens.Dark.xaml` (`ResourceDictionary` entries for brushes, sizes, fonts).
2. `Controls.xaml` references tokens with `DynamicResource`.
3. `ThemeService`: replaces the token dictionary in `Application.Resources.MergedDictionaries` for Light or Dark. System mode reads `AppsUseLightTheme` from `HKCU\...\Themes\Personalize` and listens to `SystemEvents.UserPreferenceChanged`.
4. Bundle the fonts and reference them with a pack URI; fall back to system fonts if licenses do not allow bundling.
5. Check: every control in both themes; high-contrast sanity check.
6. CI step: run the generator and `git diff --exit-code`.

#### macOS (Swift)

**Touches:** `shared/tools/gen-tokens-swift.py`, `DronaAnnotator/Themes`.

**Implementation plan:**

1. Write `gen-tokens-swift.py`: reads `tokens.json`, writes `Tokens.swift` (colors for light and dark, sizes, font names).
2. Resolve colors dynamically with `NSColor(name:nil) { appearance in ... }` so they follow the current appearance.
3. `ThemeService`: System sets `NSApp.appearance = nil`; Light sets `.aqua`; Dark sets `.darkAqua`. SwiftUI views read `Tokens`.
4. Bundle and register fonts (`ATSApplicationFontsPath` or `CTFontManagerRegisterFontsForURL`).
5. Check: both appearances; toolbar update when the system appearance changes in System mode.
6. CI step: run the generator and `git diff --exit-code`.

**Do not proceed until:** both themes pass a visual review and the generated files are in sync.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 19 · Settings dialog and shortcut editor

**ID:** `SET-3` · **Module:** SET · **Size:** W: L / M: L · **Builds on:** Scenarios 13, 14, 17, 18

**Goal:** One dialog for Shortcuts, Appearance, Layout and Drawing (the freeze-background setting). About is added in Scenario 20; there is no Screens section.

**Acceptance (both apps):**

- **Given** a rebind, **then** it takes effect immediately and survives a restart.
- **Given** a duplicate or reserved combo, **then** the editor explains the problem and offers swap or cancel.
- **Given** the editor is recording, **then** all global hotkeys are suspended, and resume afterwards.
- **Given** the dialog opens, **then** it appears above the toolbar on the toolbar's display.
- **Given** a keyboard-only pass (Tab, Enter to start recording, Esc to cancel), **then** every control is reachable.

#### Windows (WPF)

**Touches:** `Drona.Wpf/Settings`.

**Implementation plan:**

1. `SettingsWindow.xaml` with a left list or `TabControl`: Shortcuts, Appearance, Layout. Open at `OverlayLayer.Dialog`, centered on the toolbar's display.
2. `ShortcutEditorViewModel`: a row per `AppAction` (name, current combo, scope, status); selecting a row starts recording.
3. `ShortcutRecorder` control: on `PreviewKeyDown` capture `e.Key`/`e.SystemKey` plus `Keyboard.Modifiers`, convert to `KeyCode`; Esc cancels; call `IHotkeyService.SuspendAll()` on start and `ResumeAll()` on end.
4. Apply: `ShortcutValidator` first (duplicate: swap or cancel; reserved: explain), then `IHotkeyService.Register` (show a message if the OS refuses, keep the old binding), then persist (Scenario 17).
5. `AppearanceView` (System, Light, Dark radio list), `LayoutView` (Horizontal, Vertical) and `DrawingView` (Freeze background while drawing: On or Off) bound to `AppState`.
6. Entry points: toolbar gear, tray menu "Settings", and an `InputBinding` for `Ctrl+,` on Drona's own windows only.
7. Keyboard-only pass; view-model tests (duplicate, reserved, reset, swap); manual run of every rebind.

#### macOS (Swift)

**Touches:** `DronaAnnotator/Settings`.

**Implementation plan:**

1. `SettingsWindowController`: an `NSWindow` hosting `SettingsView` (SwiftUI) at the dialog level; because the app is an agent, call `NSApp.activate(ignoringOtherApps: true)` when opening.
2. `ShortcutEditorView` and `ShortcutEditorViewModel` as on Windows.
3. `ShortcutRecorder`: an `NSViewRepresentable` using a local monitor (`NSEvent.addLocalMonitorForEvents(matching: .keyDown)`) while recording; convert `keyCode` and `modifierFlags` to `KeyCombo`; Esc cancels; suspend and resume global hotkeys.
4. Same apply flow, with Carbon registration errors mapped to messages.
5. `AppearanceView`, `LayoutView` and `DrawingView` (Freeze background while drawing) bound to `AppModel`.
6. Entry points: toolbar gear, status menu "Settings", `Cmd+,` handled by the settings window or a local key equivalent only while a Drona window is key.
7. Keyboard-only pass; view-model tests; manual run of every rebind.

**Do not proceed until:** a keyboard-only pass through the dialog works and every rebind persists.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 20 · About dialog

**ID:** `SET-4` · **Module:** SET · **Size:** W: S / M: S · **Builds on:** Scenario 19

**Goal:** Name, icon, version, build, copyright, and open-source notices.

**Acceptance (both apps):**

- **Given** a release build, **then** the version and build number match the installer or bundle.
- **Given** the notices, **then** every third-party dependency, font and icon set that ships is listed.
- **Given** CI, **then** it fails if the notices file is missing or empty.
- **Given** Export diagnostics, **then** the dialog shows what will be included, a local file is written through a save dialog, it contains version, OS, display layout, recent log lines and self-check results, it contains **no** screen content, typed text, window titles or document paths (a redaction test proves it), and **nothing is sent over the network**.

#### Windows (WPF)

**Touches:** `Drona.Wpf/Settings/AboutView.xaml`, `build/`.

**Implementation plan:**

1. `AboutView` as a section of the settings window and as an entry in the tray menu.
2. Version: `AssemblyInformationalVersion`; CI passes `-p:Version=<x.y.z>` and `-p:InformationalVersion=<x.y.z>+<build>`.
3. Notices: a build script lists NuGet dependencies and licenses into a text file under `Assets/Licenses`; add fonts and icon sets by hand; show in a scrollable box.
4. Copyright line and icon from resources; CI check for the notices file.
5. **Export diagnostics:** `DiagnosticsExporter` (Spec 5.4.11) builds the file (header with version, OS and displays, then the log and the latest self-check results); show a preview of the contents; write it with `SaveFileDialog`. Add the redaction test (feed the logger a fake path, title and text and assert they never appear).

#### macOS (Swift)

**Touches:** `DronaAnnotator/Settings/AboutView.swift`, `Resources/Licenses`.

**Implementation plan:**

1. `AboutView` (SwiftUI) from `CFBundleShortVersionString` and `CFBundleVersion` (CI sets them with `agvtool` or build settings).
2. Notices: a build-phase script (or checked-in file) listing Swift packages (if any), fonts and icon sets; show in a scrollable view.
3. Add the Screen Recording explanation link and the store-specific wording.
4. CI check for the notices file.
5. **Export diagnostics:** `DiagnosticsExporter` (Spec 6.4.11) with a preview and `NSSavePanel`; add the same redaction test.

**Do not proceed until:** the notices generation runs in CI.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 21 · Background mode and Quick Annotate logic

**ID:** `TRY-1` · **Module:** TRY · **Size:** W: M / M: S · **Builds on:** Scenarios 9, 13

**Goal:** The always-running, invisible-until-needed behavior, as a shared design with OS-specific icons in Scenario 22.

**Acceptance (both apps):**

- **Given** Background, **when** Quick Annotate fires, **then** drawing starts at once with the last-used tool, color, weight and opacity and **no toolbar appears**.
- **Given** QuickDrawing, **when** Quick Annotate fires again, or Esc is pressed, **then** the app returns to Background.
- **Given** the toolbar shown from QuickDrawing then hidden, **then** the state returns to QuickDrawing.
- **Given** the app has no main window, **then** it quits only through Quit (tray or toolbar).

#### Windows (WPF)

**Touches:** `Drona.Wpf/Tray/TrayHost.cs`, `App.xaml.cs`.

**Implementation plan:**

1. `ITrayHost` (Core abstraction): `SetMenu(items)`, `Clicked` event, `SetIconState`.
2. `TrayHost` (WPF): builds the menu model (Quick Annotate, Show Toolbar, Settings, About, Quit) and maps each item and the single click to `ModeController` events or app commands.
3. In `App.xaml` set `ShutdownMode="OnExplicitShutdown"`; Quit unregisters hotkeys, closes windows and calls `Shutdown()`.
4. `AppState` already holds the last tool and style, so Quick Annotate starts with them; confirm the toolbar stays hidden.
5. Tests with a fake `ITrayHost` and `IModeEffects`.

#### macOS (Swift)

**Touches:** `DronaAnnotator/App/AppDelegate.swift`, `StatusItemController.swift` (menu model).

**Implementation plan:**

1. A `TrayHosting` protocol in Core with the same members.
2. `StatusItemController` builds the same menu model; actions map to `ModeController` events.
3. The app has no windows at launch; `applicationShouldTerminateAfterLastWindowClosed` returns false; Quit calls `NSApp.terminate(nil)` after unregistering hotkeys.
4. Quick Annotate uses the last tool and style from `AppModel`; the toolbar stays hidden.
5. Tests with a fake host.

**Do not proceed until:** all flows pass with a fake tray in tests.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 22 · Tray / status item and single instance

**ID:** `TRY-2` · **Module:** TRY · **Size:** W: M / M: M · **Builds on:** Scenario 21

**Goal:** The OS presence of the app: tray icon on Windows, menu-bar icon on macOS.

**Acceptance (both apps):**

- **Given** the app running, **then** there is no taskbar button / Dock icon and no window-switcher entry for Drona windows.
- **Given** a second launch, **then** the first instance shows its toolbar and the second exits.
- **Given** a click on the icon, **then** Quick Annotate toggles; **given** a right-click (Windows) or secondary click (macOS), **then** the menu opens.
- **Given** the icon, **then** it is legible in light and dark system appearances.

#### Windows (WPF)

**Touches:** `Drona.Wpf/Tray`, `Drona.Windows.Interop/Tray/SingleInstance.cs`.

**Implementation plan:**

1. Add `H.NotifyIcon.Wpf` (or use WinForms `NotifyIcon`); create the `TaskbarIcon` in code with icon, tooltip and a WPF `ContextMenu` from the `TrayHost` menu model; connect left-click to Quick Annotate.
2. Every Drona window has `ShowInTaskbar = false` and `WS_EX_TOOLWINDOW` (done in `Configure`).
3. Single instance: a named mutex (`Local\DronaAnnotator`). The first instance starts a background thread waiting on a named `EventWaitHandle` (`Local\DronaAnnotator.Show`); a second launch sets the event and exits; the first posts "show toolbar" to the UI thread.
4. First-run hint on Windows 11: explain how to pin the tray icon if it is in the overflow area; remember it was shown (settings).
5. Tests: platform tests for the single-instance helper; manual check of Alt+Tab, taskbar, tray click, second launch.

#### macOS (Swift)

**Touches:** `DronaAnnotator/Platform/StatusItemController.swift`, `SingleInstance.swift`.

**Implementation plan:**

1. Create the status item as in Spec 6.4.7 (template image, `sendAction(on: [.leftMouseUp, .rightMouseUp])`, left click toggles Quick Annotate, right click or control-click shows the menu).
2. Confirm `LSUIElement` and `setActivationPolicy(.accessory)` remove the Dock icon and Cmd+Tab entry.
3. Single instance: check `NSRunningApplication.runningApplications(withBundleIdentifier:)` at launch (for development runs); implement `applicationShouldHandleReopen(_:hasVisibleWindows:)` to show the toolbar.
4. Provide a monochrome template icon (light and dark menu bars).
5. Test in light and dark menu bars, with a full-screen app in front.

**Key code (macOS click handling):**

```swift
@objc func statusClicked(_ sender: NSStatusBarButton) {
    let e = NSApp.currentEvent
    if e?.type == .rightMouseUp || e?.modifierFlags.contains(.control) == true { showMenu() }
    else { mode.handle(.quickAnnotate) }
}
```

**Do not proceed until:** Quick Annotate works from the icon click and the hotkey.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 23 · Capture abstraction and export compositor

**ID:** `CAP-1` · **Module:** CAP · **Size:** W: M / M: M · **Builds on:** Scenario 6

**Goal:** Turn a captured image plus a display's shapes into a PNG, with a fake capture for tests.

**Acceptance (both apps):**

- **Given** a fake capture image and known shapes, **when** exported, **then** the PNG matches the app's own golden image (at scale 1.0 and at 1.5 on Windows, 1x and 2x on macOS).
- **Given** the export folder is unwritable, **then** the user sees a clear failure message and the app stays responsive.
- **Given** an export, **then** the file name is `Drona_yyyyMMdd_HHmmss_<display>.png` in `Pictures/Drona`, and encoding and writing run off the UI thread.
- **Given** an export, **then** success (with the path) or failure (with the reason) is shown in the toolbar.

#### Windows (WPF)

**Touches:** `Drona.Core/Application/Export`, `Drona.Wpf/Overlay` (`WpfExportCompositor`).

**Implementation plan:**

1. `CapturedImage` record: BGRA bytes, width, height, stride, display scale.
2. `ExportService` (Core): calls `IScreenCaptureService`, then `IExportCompositor`, then writes the PNG through `IAppPaths`; reports the result through an event. All I/O off the UI thread.
3. `WpfExportCompositor`: create a `BitmapSource` from the captured pixels, draw it in a `DrawingVisual`, then draw the display's shapes on top with the display's scale applied (shapes are stored in DIP), render with `RenderTargetBitmap` at `96 x scale` DPI, encode with `PngBitmapEncoder`.
4. `FakeScreenCaptureService` returning a known test image.
5. Tests: golden image at 1.0 and 1.5; unwritable folder; cancellation.
6. Enable the toolbar's "Save screenshot" button once a real capture service exists (Scenario 24).

#### macOS (Swift)

**Touches:** `DronaCore/.../Application/Export`, `DronaAnnotator/Overlay` (`LayerExportCompositor.swift`).

**Implementation plan:**

1. `CapturedImage` (a `CGImage` plus scale) and `ExportService` in Core with the same flow, using protocols `ScreenCapturing`, `ExportCompositing`, `AppPathsProviding`.
2. `LayerExportCompositor`: create a `CGContext` of the display's pixel size, draw the captured image, scale the context by the display scale, then call `render(in:)` on the display's committed root layer; make a `CGImage`; encode PNG with `CGImageDestination` off the main thread.
3. `FakeScreenCapturing` for tests.
4. Tests: golden image at 1x and 2x; unwritable folder.
5. Enable the toolbar button after Scenario 24.

**Do not proceed until:** the compositor tests pass at both scales.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 24 · Screen capture implementation and permission

**ID:** `CAP-2` · **Module:** CAP · **Size:** W: L / M: L · **Builds on:** Scenarios 8, 23

**Goal:** Fast capture of a display **without Drona's own windows**.

**Acceptance (both apps):**

- **Given** annotations on screen, **when** a capture runs, **then** the image has the underlying content and **no** Drona marks or toolbar.
- **Given** a display with **no** marks (Windows), **then** no capture exclusion is applied at all, so no flicker is possible; **and** the toolbar is captured-around by capturing **before** it is shown.
- **Given** capture time, **then** it meets the target (under 100 ms at 1080p, under 250 ms at 4K), recorded on an integrated and a discrete GPU (Windows) or on Apple Silicon and Intel (macOS).
- **Windows:** during a screen-sharing call (Teams or Zoom), any flicker seen by viewers is recorded and acceptable (or the fallback is used); protected content or a failed duplication falls back to GDI without crashing.
- **macOS:** with no permission yet, the in-app explanation appears **before** the system prompt, and declining leaves the app usable (drawing works without the frozen background; export shows a clear message); with permission granted, the capture excludes Drona's windows; it works in the sandboxed build.

#### Windows (WPF)

**Touches:** `Drona.Windows.Interop/Capture`.

**Implementation plan:**

1. Choose the DXGI binding (Vortice, or CsWin32 COM interop); add the package to the dependency table in the Spec if you add one.
2. `DxgiDesktopDuplicationCapture`: create a D3D11 device; find the output for the display; `DuplicateOutput`; `AcquireNextFrame` with a short timeout; copy to a staging texture; `Map`; copy rows to a BGRA array; `ReleaseFrame`. Throw a typed exception for access lost, protected content, output already duplicated, or a wrong adapter on hybrid-GPU laptops.
3. `GdiCapture` fallback (below), using physical coordinates (the app is PerMonitorV2).
4. `CaptureExclusion.ExcludeFromCapture(hwnd)`: returns a disposable that sets `SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE = 0x11)` and resets it to `WDA_NONE` on dispose. After setting it, wait for the compositor to apply it (about one frame; use `DwmFlush` or a short delay and verify). Fallback if unsupported: window opacity 0 for one frame. **Apply the exclusion only to the overlays of displays that currently have marks**, and capture **before** the toolbar is shown, so the common case (no marks yet) has no exclusion at all (Spec 5.4.8). Re-run the screen-share test from Scenario 2 with the real code.
5. `WindowsScreenCaptureService`: exclude all Drona windows, capture (DXGI, then GDI on failure), dispose the exclusion, return a `CapturedImage`.
6. Measure capture time at 1080p and 4K on an integrated and a discrete GPU; record it. Test with a screen-sharing call running.

**Key code (GDI fallback):**

```cs
using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
using (var g = Graphics.FromImage(bmp))
    g.CopyFromScreen(x, y, 0, 0, new Size(w, h), CopyPixelOperation.SourceCopy | CopyPixelOperation.CaptureBlt);
```

#### macOS (Swift)

**Touches:** `DronaAnnotator/Platform/ScreenCaptureService.swift`, `PermissionService.swift`.

**Implementation plan:**

1. `ScreenCaptureService` using the ScreenCaptureKit snippet in Spec 6.4.8 (`SCShareableContent`, `SCContentFilter(display:excludingWindows:)`, `SCStreamConfiguration`, `SCScreenshotManager.captureImage`). The excluded windows are Drona's panels, found by `windowNumber`.
2. `PermissionService`: `CGPreflightScreenCaptureAccess()` to check; `CGRequestScreenCaptureAccess()` to request; a state enum (granted, denied, notDetermined).
3. Permission flow before the first capture: show the in-app explanation (what, why, that nothing leaves the Mac); then request; if the system says a restart is needed, show a restart prompt; add a button that opens the Screen Recording pane of System Settings.
4. If the user declines, return a typed "no access" result; callers continue without the frozen background.
5. Measure capture time on Apple Silicon and Intel; verify units of `SCDisplay.width/height` (points) when computing pixels.
6. Test on a **clean user account** and in the sandboxed build.

**Do not proceed until:** capture time is within the target, or a mitigation is recorded; on macOS the first-run flow is tested on a clean account.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 25 · Frozen background while drawing

**ID:** `CAP-3` · **Module:** CAP · **Size:** W: M / M: M · **Builds on:** Scenarios 9, 24

**Windows implementation status (2026-10-09):** implemented with parallel display capture, per-overlay input readiness, cancellable release, transparent failure fallback, persisted snowflake setting, Refresh, and a one-time hint. Automated checks cover the lifecycle and actual WPF pixels. Hardware video, dual-4K memory recovery and timing acceptance remain pending in [Scenario 25 QA](qa/scenario25-frozen-background.md); this scenario is not yet hands-on certified. macOS remains deferred.

**Goal:** Fix the black-video problem (contract 3.8).

**Acceptance (both apps):**

- **Given** a video playing in a browser and in a media player, **when** Drawing begins, **then** the picture freezes on the captured frame instead of going black; **when** Drawing ends, **then** the live (caught-up) video returns.
- **Given** two 4K displays, **then** the extra memory is released on exit (back to baseline).
- **Given** a capture that takes long, **then** the overlay ignores pointer input until its frozen layer is ready, so no half-ready frame is drawn on.
- **Given** capture fails or permission is missing, **then** drawing still works without the frozen layer.
- **Given** the setting is Off (or the toolbar snowflake is switched off), **then** no capture happens and the overlay stays transparent; **given** Refresh background, **then** the layer is re-captured while staying in Drawing; **given** the first Drawing session, **then** a one-time hint explains that the screen is frozen and how to turn it off.

#### Windows (WPF)

**Touches:** `Drona.Wpf/Overlay/FrozenBackgroundLayer.cs`, `Drona.Wpf/Composition/FrozenBackgroundService.cs`.

**Implementation plan:**

1. `FrozenBackgroundLayer`: an `Image` under the canvas showing a `BitmapSource` created with DPI `96 x scale`, so it maps one to one to pixels.
2. `FrozenBackgroundService` implements the `IModeEffects` capture and release hooks: on entering a Drawing state, capture all displays **in parallel** on background threads; as each image is ready set it on that overlay's layer (UI thread) and mark that overlay ready; on leaving, clear the source and release the bitmap.
3. Input gate: while an overlay is not ready, ignore mouse events on it.
4. On failure or missing capture, log it and continue without the layer.
5. Verify memory returns to baseline (dispose, no long-lived references).
6. Test with a hardware-accelerated video in a browser and a media player on integrated and discrete GPUs; compare with the behavior without the layer.
7. Respect the `frozenBackground` setting; wire the toolbar snowflake and the `ToggleFrozenBackground` and `RefreshBackground` actions; show the first-use hint once (remember it in settings). Check the user experience on animated content, a live terminal and a video call, and write down what looks paused.

#### macOS (Swift)

**Touches:** `DronaAnnotator/Overlay/FrozenBackgroundView.swift`, `DronaAnnotator/App/FrozenBackgroundService.swift`.

**Implementation plan:**

1. `FrozenBackgroundView`: a layer-backed `NSView` below the canvas whose layer contents is the `CGImage`, with `contentsScale` set to the screen scale.
2. `FrozenBackgroundService` implements the capture and release hooks: capture all displays concurrently with `async let` / a task group; set each result on the main actor; mark that overlay ready; release on leaving.
3. Input gate: `OverlayCanvas` ignores `mouseDown` until its layer is ready.
4. If the permission is missing (Scenario 24), skip silently and let drawing proceed.
5. Verify memory returns to baseline.
6. Test with video in a browser and a media player (including a full-screen video).
7. Respect the `frozenBackground` setting; wire the toolbar snowflake and the two actions; show the first-use hint once. Check animated content, a live terminal and a video call.

**Do not proceed until:** capture time meets the Spec target or a mitigation is recorded.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 26 · Monitor hot-plug

**ID:** `DSP-2` · **Module:** DSP · **Size:** W: M / M: S · **Builds on:** Scenarios 8, 10

**Goal:** Overlays follow displays while the app runs.

**Acceptance (both apps):**

- **Given** the app in a Drawing state, **when** a monitor is plugged in, **then** an overlay appears on it within a second and accepts drawing.
- **Given** the monitor holding the toolbar is unplugged, **then** the toolbar moves to the primary display and stays usable.
- **Given** the monitor is plugged back in, **then** its earlier marks reappear.
- **Given** 10 plug and unplug cycles, **then** there are no stray windows and no memory growth.

#### Windows (WPF)

**Touches:** `Drona.Wpf/Overlay/OverlayManager.cs`, `Drona.Wpf/Toolbar`.

**Implementation plan:**

1. `OverlayManager` subscribes to `IDisplayService.DisplaysChanged` and calls `Reconcile` on the UI thread.
2. A new display gets its overlay in the **current** mode (`ModeController.Reapply()`); a removed display's overlay is closed but its shapes stay in `DisplayCanvasStore`.
3. `ToolbarPlacementService.EnsureVisible()`: if the toolbar's display is gone or the toolbar is off-screen, move it to the primary display.
4. Ignore changes while a toolbar drag is in progress; reconcile afterwards.
5. Tests with a fake display service (add, remove, rename, resolution change); manual repeated plug cycle in Drawing and Background.

#### macOS (Swift)

**Touches:** `DronaAnnotator/Overlay/OverlayManager.swift`, `DronaAnnotator/Toolbar`.

**Implementation plan:**

1. Reuse the `DisplaysChanged` publisher from Scenario 7; `OverlayManager.reconcile` is already idempotent (Scenario 8).
2. New displays get an overlay in the current mode (`mode.reapply()`); removed displays close their panel and keep their marks.
3. `ToolbarPlacement.ensureVisible()` moves the toolbar to the primary display when needed.
4. Handle sleep and wake (`NSWorkspace.didWakeNotification`): reconcile after wake.
5. Tests with fakes; manual plug cycles, display sleep and wake.

**Do not proceed until:** the 10-cycle test leaves no stray windows or memory growth.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 27 · Hardening, accessibility, soak

**ID:** `QA-1` · **Module:** QA · **Size:** W: L / M: L · **Builds on:** Scenarios 1 to 26

**Goal:** Make the app release-ready and, on macOS, equal in behavior to Windows.

**Acceptance (both apps):**

- **Given** the platform checklist, **then** every item passes (Spec 5.9 and `docs/qa/checklist-windows.md`; Spec 6.9 and `docs/qa/checklist-macos.md`).
- **Given** a 30-minute soak (drawing, undo, toggling, mode changes, a monitor plug and unplug), **then** there is no crash and memory stays flat.
- **Given** memory and CPU measurements, **then** they are within the budget (Spec 5.8 and 6.8) or a recorded exception exists.
- **Given** a screen reader and keyboard only, **then** the toolbar and settings are usable.
- **Given** a new user on a clean machine, **then** they can install, start, draw, undo and quit without help.

#### Windows (WPF)

**Touches:** `docs/qa/checklist-windows.md`, `docs/PARITY.md`, scripts under `windows/build`.

**Implementation plan:**

1. Turn the checks of Spec 5.9 into `docs/qa/checklist-windows.md` with a pass or fail box per item and the machine used.
2. A small PowerShell script that logs private memory and CPU every 5 seconds to a CSV; use it for every soak.
3. Run the mixed-DPI matrix, a three-monitor setup and a portrait monitor.
4. 30-minute soak with monitor plug and unplug; watch the CSV for growth.
5. Accessibility: turn on Narrator and walk the toolbar and settings; fix missing names; check keyboard-only operation; check high-contrast mode.
6. Error paths: block the export folder, hold a conflicting hotkey in another app, force a capture failure; check the messages.
7. Fresh-machine run: clean Windows 10 and 11 virtual machines: install, first run, quit.
8. Write the baseline of `docs/PARITY.md` (every behavior implemented; the macOS column stays empty until Phase 2).
9. Fix, re-run, archive the results.

#### macOS (Swift)

**Touches:** `docs/qa/checklist-macos.md`, `docs/PARITY.md`.

**Implementation plan:**

1. Turn Spec 6.9 into `docs/qa/checklist-macos.md`.
2. Walk `docs/PARITY.md` row by row on a Mac: mark each behavior same, different (with a reason) or fix.
3. Matrix: notch, Retina plus non-Retina, negative-coordinate arrangement, Spaces, other apps' full-screen windows, light and dark menu bar, display sleep and wake.
4. First-run permission flow on a clean user account; behavior after the system's periodic screen-recording reminder (verify and document).
5. Memory, CPU and 30-minute soak (Activity Monitor or `footprint`); repeat key checks in the sandboxed build.
6. Accessibility: VoiceOver walk of the toolbar and settings; keyboard-only operation.
7. Fix, re-run, archive.

**Do not proceed until:** all checklists pass and the parity table has no unexplained difference.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 28 · Packaging, signing, release

**ID:** `PKG-1` · **Module:** PKG · **Size:** W: L / M: XL · **Builds on:** Scenario 27

**Goal:** A free Windows release (Phase 1) and a paid Mac App Store release (Phase 2).

**Acceptance (both apps):**

- **Given** a clean machine of the target OS, **when** the package is installed, **then** the app starts, shows no security warning, and runs offline.
- **Given** an uninstall, **then** nothing is left running and the settings behavior is documented.
- **Given** the store submission, **then** it passes the store's checks (or the feedback is addressed and re-submitted).

#### Windows (WPF)

**Touches:** `windows/packaging`, `windows/src/Drona.Windows.Package`, `.github/workflows/release-windows.yml`.

**Implementation plan:**

1. Version stamping from `Directory.Build.props`; the release workflow injects the build number.
2. Publish per architecture (do **not** trim; trimming is not supported for WPF):

```bash
dotnet publish src/Drona.Wpf -c Release -r win-x64   --self-contained -p:PublishReadyToRun=true
dotnet publish src/Drona.Wpf -c Release -r win-arm64 --self-contained -p:PublishReadyToRun=true
```

3. **MSIX:** `Package.appxmanifest` (identity, display name, logos, the `runFullTrust` capability, **no** network capability) in `Drona.Windows.Package`; test locally with a development certificate.
4. **Store:** reserve the name in Partner Center; prepare the listing (description, screenshots, privacy policy URL, "no data collected", age rating); submit; fix certification findings.
5. **Direct installer (optional):** Inno Setup, WiX or Velopack; sign the installer and executables with `signtool` using your certificate or signing service; publish with a checksum.
6. `release-windows.yml`: build both architectures, package, sign (secrets only in CI), attach artifacts to the tag.
7. Test on clean Windows 10 and 11 machines: install, first run, offline run, Quick Annotate, uninstall.
8. Archive the QA checklist results with the release.

#### macOS (Swift)

**Touches:** `macos/scripts`, `macos/DronaAnnotator/Entitlements`, `.github/workflows/release-macos.yml`.

**Implementation plan:**

1. Fill in `Drona.MAS.entitlements` (sandbox, user-selected read-write, pictures read-write, no network) and `Drona.Direct.entitlements` (hardened runtime).
2. Archive and export (verify the export method name for your Xcode version):

```bash
xcodebuild -project macos/DronaAnnotator.xcodeproj -scheme DronaAnnotator -configuration Release \
  -archivePath build/Drona.xcarchive archive
xcodebuild -exportArchive -archivePath build/Drona.xcarchive \
  -exportOptionsPlist macos/scripts/ExportOptions-MAS.plist -exportPath build/export
```

3. Upload with Xcode or Apple's Transporter; wait for processing; fix validation messages (icon sizes, category, entitlements).
4. **TestFlight:** invite a few testers on different Macs (Apple Silicon and Intel); run the Scenario 27 checklist on their machines.
5. **App Store Connect record:** paid upfront price, screenshots, description, privacy answers (no data collected), review notes (why Screen Recording is used, that nothing is transmitted, how to test the overlay), support URL.
6. Submit; answer reviewer questions; re-submit if needed.
7. **Optional direct build:** Developer ID signing, `xcrun notarytool submit ... --wait`, `xcrun stapler staple`, wrap in a DMG.
8. After release update `docs/PARITY.md` and tag the repo.

**Do not proceed until:** v1.0 of the app you are building is published and its checklist is archived.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 29 · Launch at login

**ID:** `SET-5` · **Module:** SET · **Size:** W: M / M: S · **Builds on:** Scenarios 19, 22, 28

**Goal:** A **Launch at login** switch (Settings > General, default Off) that starts the app silently in Background after the user signs in (Spec 3.16, rules `C-LOGIN-1` to `C-LOGIN-3`). Final-feature-set scenario (Spec 1.5).

**Acceptance (both apps):**

- **Given** a fresh install, **then** Settings > General shows **Launch at login** Off and nothing is registered with the OS (`C-LOGIN-1`). The app never turns it on by itself, not even at first run.
- **Given** the user turns the switch On, **when** they sign out and back in (or restart), **then** the app starts in Background: only the tray / menu-bar icon, no toolbar, no window, no dialog (`C-LOGIN-3`). **When** they turn it Off, **then** the OS entry is removed and the next sign-in does not start the app.
- **Given** the user disabled the entry in the OS (Windows: Task Manager > Startup apps; macOS: System Settings > General > Login Items), **when** Settings opens, **then** the switch shows **Off**, a note explains it was turned off in the system settings, and a button opens that OS page. The app does **not** re-enable it silently (`C-LOGIN-2`).
- **Given** the switch is toggled, **then** it takes effect with no restart, and the page always shows the **OS's real state** (it is read each time the page opens; it is **not** stored in `settings.json`).
- **Given** the OS refuses or the feature is unavailable (policy, app not in a valid location), **then** the switch is disabled with a one-line reason; no crash, no network, no new permission.
- **Given** the app is updated or moved, **then** an enabled entry still points at the running app (Windows: self-heal of the registered path; macOS: the OS tracks the bundle).

#### Windows (WPF)

**Touches:** `Drona.Core/Abstractions/IStartupService.cs`, `Drona.Core/Application/Settings/GeneralSettingsViewModel.cs`, `Drona.Windows.Interop/Startup/` (`RegistryStartupService`, `PackagedStartupService`, `StartupServiceFactory`), `Drona.Wpf/Settings/GeneralView.xaml`, `Drona.Windows.Package/Package.appxmanifest`, `windows/packaging` (installer uninstall step).

**Implementation plan:**

1. Core: `enum StartupState { Disabled, Enabled, DisabledByUser, DisabledByPolicy, Unavailable }` and `IStartupService { StartupState GetState(); Task<StartupState> SetEnabledAsync(bool enabled); void OpenSystemSettings(); }`. `GeneralSettingsViewModel` reads the state when the page opens, calls `SetEnabledAsync`, then **re-reads** the state and shows what the OS says (never assumes success). Tests use a fake service for every state.
2. **Direct installer / unpackaged build:** `RegistryStartupService` writes `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, value `DronaAnnotator` = `"<full exe path>" --startup`. State: value present and `HKCU\...\Explorer\StartupApproved\Run` not marked disabled = `Enabled`; marked disabled (first byte odd; verify the byte layout on Windows 10 and 11) = `DisabledByUser`. Never write the `StartupApproved` key: that is the user's choice.
3. **Microsoft Store (MSIX) build:** `PackagedStartupService` uses `Windows.ApplicationModel.StartupTask.GetAsync("DronaStartup")`, `RequestEnableAsync()` and `Disable()`; map `StartupTaskState` (`Enabled`, `Disabled`, `DisabledByUser`, `DisabledByPolicy`). Add the manifest extension `desktop:StartupTask` (`TaskId="DronaStartup"`, `Enabled="false"`, `Executable="Drona.Wpf.exe"`, `EntryPoint="Windows.FullTrustApplication"`, display name "Drona Annotator"); `Enabled="false"` is what keeps the default Off. Reference the WinRT API through the Windows 10 TFM (for example `net8.0-windows10.0.19041.0`; no new package).
4. `StartupServiceFactory` picks the implementation at run time (packaged when `GetCurrentPackageFullName` succeeds, else registry); `CompositionRoot` registers it.
5. `--startup`: the app already starts in Background, so the flag only suppresses the one-time Windows 11 tray hint dialog (Spec 5.4.7) so no dialog appears at login. In the packaged build, detect the startup activation instead of a flag (verify the activation API).
6. Self-heal: at every start, if the registry entry exists and its path differs from the running exe path, rewrite it (an update to a different folder must not leave a dead entry). Do nothing if the user-disabled flag is set.
7. `GeneralView.xaml`: a new **General** section (first in the nav, Design 7.8) with the switch; when `DisabledByUser` or `DisabledByPolicy` show the note and an **Open startup settings** button (`ms-settings:startupapps`).
8. Installer (Scenario 28 script): remove the `Run` value on uninstall. MSIX removes its task on uninstall (verify).
9. Tests: view-model with the fake; `RegistryStartupService` against a temporary registry sub-key (inject the root key); path self-heal; the three tags `// contract: C-LOGIN-1`, `-2`, `-3`.
10. Hands-on (Section 4): sign out and in on Windows 10 and 11, packaged and unpackaged; disable in Task Manager and re-open Settings; uninstall and confirm nothing starts.

**Key code (registry service, sketch):**

```cs
const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
public StartupState GetState()
{
    using var run = Registry.CurrentUser.OpenSubKey(RunKey);
    if (run?.GetValue("DronaAnnotator") is not string) return StartupState.Disabled;
    return IsDisabledInStartupApproved() ? StartupState.DisabledByUser : StartupState.Enabled;
}
public Task<StartupState> SetEnabledAsync(bool on)
{
    using var run = Registry.CurrentUser.CreateSubKey(RunKey);
    if (on) run.SetValue("DronaAnnotator", $"\"{Environment.ProcessPath}\" --startup");
    else run.DeleteValue("DronaAnnotator", throwOnMissingValue: false);
    return Task.FromResult(GetState());
}
```

#### macOS (Swift)

**Touches:** `DronaCore/.../Abstractions/LoginItemControlling.swift`, `DronaAnnotator/Platform/LoginItemService.swift`, `DronaAnnotator/Settings/GeneralView.swift`.

**Implementation plan:**

1. `LoginItemControlling` protocol and `StartupState` enum in `DronaCore` with the same cases and the same `GeneralSettingsViewModel` logic and tests as Windows.
2. `LoginItemService` wraps `SMAppService.mainApp`: `register()` / `unregister()`; map `status`: `.enabled` to Enabled, `.notRegistered` to Disabled, `.requiresApproval` to DisabledByUser (note: "Approve Drona Annotator in System Settings > General > Login Items"), `.notFound` to Unavailable. Open the OS page with `SMAppService.openSystemSettingsLoginItems()`.
3. No new entitlement is needed and it works in the sandbox (macOS 13 and later; the minimum is 14). Verify in the TestFlight sandboxed build, and with the app in `/Applications` and in another folder (record what `status` returns).
4. `GeneralView` (SwiftUI `Toggle`, switch style) with the same note and button.
5. The app is already an agent (no Dock icon), so a login start shows only the status icon; confirm no Screen Recording prompt appears at login (nothing is captured until Drawing starts).
6. Tests as on Windows. Hands-on: log out and in; disable in System Settings and reopen Settings.

**Do not proceed until:** a sign-out and sign-in start in Background, turning the switch Off stops it, and a user-disabled entry is shown honestly and never re-enabled, in the app you are building.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 30 · Four-color palette and custom color dialog

**ID:** `TBR-5` · **Module:** TBR · **Size:** W: M / M: M · **Builds on:** Scenarios 3, 10, 13, 17

**Goal:** Four fixed toolbar colors, with a double-click on any color opening a native color dialog to choose a custom annotation color. No ninth cell, rainbow placeholder or custom in-toolbar picker is required. Final-feature-set scenario; this replaces the earlier picker design.

**Windows implementation status (2026-10-13):** `Swatches.All` contains Red, Orange, Yellow and Green. `ToolbarWindow.MakeSwatchButton` opens a Windows Forms `ColorDialog` on double-click; OK selects a custom color and Cancel makes no custom-color change. Core palette/parse/ink tests and the WPF build pass. Full picker focus, hotkey, mixed-DPI and persistence acceptance is not certified; remaining gaps are listed below. macOS is a deferred port plan, not implemented.

**Acceptance (both apps):**

- **Given** the toolbar, **then** exactly four fixed swatches are shown: Red `#D40007`, Orange `#C54B00`, Yellow `#FEE000` and Green `#2A7350`. Their default shortcuts are `1`, `2`, `3` and `4`; there is no separate custom-color cell.
- **Given** a swatch, **when** it is clicked once, **then** it selects that fixed color; **when** it is double-clicked, **then** the native color dialog opens initialized to that swatch's color.
- **Given** the dialog, **when** a color is confirmed, **then** it becomes the current custom color for the next annotation. **When** the dialog is cancelled, **then** no new custom color is applied; the preceding swatch click may already have selected its fixed color. Live annotation-color changes while adjusting the dialog are not required.
- **Given** a mark drawn in the custom color, **when** the custom color or the selected color changes, **then** that mark does not change (`C-TOOL-5`). Opacity, weight and the Text tool work with it exactly as with a swatch.
- **Given** a restart with a custom color selected, **then** `customColor` and the compatibility selection index `colorIndex: 8` restore it; index 8 without a valid custom value falls back to Red. Fixed swatches use indices 0 to 3.
- **Given** a custom color in Core, **then** it is normalized to uppercase `#RRGGBB` and its check ink is the higher-contrast choice of `#1A1300` and white, with ties going to dark. There is no custom cell requiring a check-mark rendering in this scenario.
- **Given** the native dialog has focus, **then** typing and navigation must not trigger drawing shortcuts; cancelling the dialog must not leave Drawing. These focus/hotkey requirements remain Windows verification and integration work, not a claim of current completion.
- **Given** a theme change, **then** the custom color itself never changes (only the picker chrome).

**Core color test cases** (retain for both ports; these do not require a custom hex field in the native dialog):

```json
{
  "parse": [
    { "input": "#ff6b00", "expected": "#FF6B00" },
    { "input": "FF6B00", "expected": "#FF6B00" },
    { "input": "#f60", "expected": "#FF6600" },
    { "input": "#GG0000", "expected": null },
    { "input": "#12345", "expected": null }
  ],
  "checkInk": [
    { "hex": "#000000", "ink": "#FFFFFF" },
    { "hex": "#808080", "ink": "#1A1300" },
    { "hex": "#777777", "ink": "#FFFFFF" },
    { "hex": "#FF6B00", "ink": "#1A1300" },
    { "hex": "#1E3A8A", "ink": "#FFFFFF" },
    { "hex": "#3E63DD", "ink": "#FFFFFF" }
  ],
  "hsvRoundTrip": [{ "hex": "#E5484D", "tolerance": 1 }]
}
```

(The four fixed swatches and the custom-color contrast rule remain independently testable. HSV helpers remain Core utilities, not evidence of an implemented custom picker panel.)

#### Windows (WPF)

**Touches:** `windows/src/Drona.Core/Domain/Style/{Swatches,SwatchColor,CustomColor,CheckInk,Hsv}.cs`, `Drona.Core/Application/Settings/AppSettings.cs`, `Drona.Wpf/Toolbar/{ToolbarWindow.xaml.cs,ToolbarViewModel.cs}`, `Drona.Wpf/Composition/SettingsBinding.cs`, Core and WPF tests.

**Current implementation:**

1. `Swatches.All` exposes four fixed `SwatchColor` values. `CustomColor.TryParse` accepts three or six hex digits with an optional `#`; `Swatches.Custom` builds a custom value with `IsCustom = true` and contrast-selected ink. `Swatches.Resolve(8, customColor)` supports the existing saved custom selection and falls back to Red if invalid.
2. `ToolbarWindow` creates four radio-button swatches. `Checked` selects a fixed color through `ToolbarViewModel.SelectColorCommand`; `MouseDoubleClick` calls `OpenColorPicker(swatch)`. The fixed cells are not rewritten with the chosen custom color.
3. `OpenColorPicker` uses `System.Windows.Forms.ColorDialog` with `AllowFullOpen`, `AnyColor` and `FullOpen` enabled. It initializes the dialog from the clicked swatch, calls `ShowDialog`, and applies `Swatches.Custom(ColorTranslator.ToHtml(dialog.Color))` only for `DialogResult.OK`. This is a native dialog, not an in-toolbar HSV/hex panel.
4. `ToolbarViewModel` applies the selected color only to the current style for subsequent shapes; committed shapes keep their original style. `SettingsBinding` stores custom selections as `colorIndex: 8` with `customColor`, and fixed selections as indices 0 to 3.
5. Existing Core tests cover four-swatch count/default keys, custom parsing, ink choice, HSV conversion and custom resolution. Build success is not proof of native focus, layer-order or mixed-DPI behavior.

**Remaining Windows checks/gaps:** remove or reconcile legacy Color 5 to 8 shortcut rows/actions; ensure named colors returned by `ColorTranslator.ToHtml` are converted to hex rather than silently falling back; verify custom restoration and the current clearing of `customColor` when a fixed swatch is selected; reconcile the shared settings schema with custom index 8. `OpenColorPicker` currently has no explicit hotkey suspension, owner/layer-order handling or foreground restoration. Test and address these before certifying this scenario. No code fixes are authorized by this documentation update.

**Key code (ink rule, sketch):**

```cs
public static string For(string hex)
{
    double dark = Contrast(hex, "#1A1300"), light = Contrast(hex, "#FFFFFF");
    return dark >= light ? "#1A1300" : "#FFFFFF";
}
```

#### macOS (Swift)

**Status:** partially implemented. Four fixed swatches, the native color panel, custom-color persistence and input suspension are connected and covered by local tests. The hands-on focus, keyboard, accessibility and display checks below remain open. The following records the port plan and acceptance requirements.

**Touches (proposed Mac files):** `macos/DronaCore/Sources/DronaCore/Domain/Style/{SwatchColor,Swatches,CustomColor,CheckInk,Hsv}.swift`, `.../Application/Settings/AppSettings.swift`, `macos/DronaAnnotator/Toolbar/Controls/ColorSwatchRow.swift`, `.../Toolbar/NativeColorDialogCoordinator.swift`, `.../Platform/CarbonHotkeyService.swift`, `.../Platform/SettingsStore.swift`, `DronaCoreTests` and `DronaAnnotatorTests`.

**Implementation plan:**

1. **Core palette:** define `SwatchColor` as a `Codable`, `Equatable`, `Sendable` value with name, normalized hex, check ink, default key and `isCustom`. `Swatches.all` contains only Red `#D40007`, Orange `#C54B00`, Yellow `#FEE000` and Green `#2A7350`; their shortcuts are `1` to `4`. Keep AppKit out of `DronaCore`.
2. **Core custom color:** implement optional-`#`, three/six-digit, case-insensitive hex parsing to uppercase `#RRGGBB`; invalid input returns no value. Port the relative-luminance contrast rule for dark `#1A1300` versus white, including ties to dark. `Swatches.resolve(index:customColor:)` uses fixed indices 0 to 3 and compatibility index 8 for custom; an invalid custom selection resolves to Red. Also port the `Hsv` helpers so the `hsvRoundTrip` case passes; they stay utilities, not a picker panel. Port the color cases above before UI work.
3. **Toolbar gestures:** build four single-select swatch controls with accessible color names and shortcut help. An AppKit-backed control (`NSViewRepresentable` when hosted in SwiftUI) handles `mouseUp` and `event.clickCount`: one click selects its fixed color; the second click opens the dialog initialized from that swatch. Avoid competing single/double SwiftUI gestures that open two dialogs. Override `mouseDown` (so `mouseUp` is delivered to the view), return `true` from `acceptsFirstMouse` (the toolbar is a non-activating panel), and open the dialog only for `clickCount == 2` so a third click cannot reopen it. There is no separate custom-color cell, and choosing a custom value does not rewrite a fixed swatch.
4. **Dialog ownership:** add an `@MainActor NativeColorDialogCoordinator` owned by the app, not recreated during SwiftUI body updates. It owns use of `NSColorPanel.shared`, configures RGB-capable controls with alpha disabled, and records the current pending color. `present` is idempotent while the panel is open: a repeated double-click only brings it to front. Because the shared panel is reused, initialize its color and replace/clear the coordinator's callbacks for each opening. This intentionally supersedes the former prohibition on a native panel.
5. **Confirmation:** provide explicit **Done** and **Cancel** controls using the panel's accessory view or an AppKit-managed confirmation surface. The color panel's ordinary change action only updates `pendingColor`; it must not modify the toolbar's current style. Done converts and commits the pending value once. Cancel, Escape and window-close discard it. Opening the chooser follows the swatch click, so cancellation does not undo an already-selected fixed swatch. Route all close paths through an idempotent `finish(confirmed:)` method.
6. **Color conversion:** create the initial `NSColor` in sRGB. On Done, call `usingColorSpace(.sRGB)`, clamp/round RGB channels to bytes and format uppercase hex; do not persist localized color names or arbitrary display-P3 components. An unconvertible color must leave the last valid annotation color unchanged and keep the dialog usable. Alpha remains controlled by the annotation opacity setting, not the chooser.
7. **Foreground and layers:** place the chooser on the toolbar's screen and above Drona's overlay/toolbar levels, using the existing window-order coordinator. Record the previous frontmost application and toolbar key eligibility before opening, allow the chooser to become key, and order it front. Because the app is an accessory app with non-activating panels, set `hidesOnDeactivate = false` (the panel otherwise vanishes when another app is frontmost), `collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]` so it appears over full-screen Spaces like the overlays, a level equal to the dialog level (status bar + 3, TECH_SPEC 6.4.3), and call `NSApp.activate(ignoringOtherApps: true)` before `makeKeyAndOrderFront`. Restore previous panel configuration and focus after closing; do not accidentally make the drawing overlays key or stop the whole app when the shared color panel closes.
8. **Input isolation:** suspend Carbon hotkeys and annotation input while the chooser is editing, using the same coordinated suspension mechanism as Settings/text entry. Resume the correct scopes in every success/cancel/error path without overwriting an outer suspension: use counted suspension tokens (`suspend(.colorDialog)` returns a token that `finish` releases exactly once). Escape closes only the chooser, not Drawing; typed letters, digits, arrows and Space go to its controls rather than tool/color actions. Verify the panel delegate, target/action and Escape behavior against the pinned AppKit SDK on the Mac.
9. **Style and persistence:** confirm through the existing toolbar color-selection action, copying color into subsequent immutable shapes only. Persist `customColor` as hex and `colorIndex: 8` when custom is selected; store indices 0 to 3 for fixed selections. Keep the latest custom value available when switching to a fixed color, rather than porting Windows' currently documented clearing behavior. Test older settings and reconcile shared schema/shortcut compatibility before shipping.
10. **Shortcuts and themes:** display only the four active palette actions in the shortcut editor; retire legacy Color 5 to 8 entries safely when loading older settings. Theme changes affect toolbar/dialog chrome only. A custom color must remain identical across forced Light, Dark and System modes.
11. **Automated checks:** XCTest the palette/default keys, parser and contrast cases, invalid custom fallback, confirm versus cancel/close, unchanged existing marks, and restart restoration. Use fake hotkey/window services to assert balanced suspension and restoration on Done, Cancel, Escape and conversion failure. UI tests cover one chooser per double-click, four controls, keyboard traversal and accessible labels.
12. **Hands-on checks:** two screens at 1x/2x, chooser opened from horizontal/vertical toolbars, another app focused beneath the overlays, keyboard-only confirmation/cancellation, colors from each chooser mode, System theme changes and text input with `A`, `R`, `1`. Check real layer order and foreground restoration; record results in `docs/qa/records/`. Do not treat a Windows build or synthetic input as Mac acceptance evidence.

**Key code (AppKit boundary, sketch):**

```swift
import AppKit

func annotationHex(from color: NSColor) -> String? {
  guard let rgb = color.usingColorSpace(.sRGB) else { return nil }
  func channel(_ component: CGFloat) -> Int {
    Int((min(1, max(0, component)) * 255).rounded())
  }
  return String(format: "#%02X%02X%02X",
          channel(rgb.redComponent),
          channel(rgb.greenComponent),
          channel(rgb.blueComponent))
}
```

**Key code (swatch gesture and dialog lifecycle, sketch; fuller version in TECH_SPEC 6.4.13):**

```swift
final class SwatchNSView: NSView {
  var onSelect: (() -> Void)?
  var onOpenDialog: (() -> Void)?
  override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
  override func mouseDown(with event: NSEvent) { /* swallow; act on mouseUp */ }
  override func mouseUp(with event: NSEvent) {
    guard bounds.contains(convert(event.locationInWindow, from: nil)) else { return }
    if event.clickCount == 1 { onSelect?() } else if event.clickCount == 2 { onOpenDialog?() }
  }
}

// In NativeColorDialogCoordinator (@MainActor): every close path ends here.
private func finish(confirmed: Bool) {
  guard isOpen else { return }
  isOpen = false
  if confirmed, let hex = pendingHex { onCommit?(hex) }   // pendingHex comes from annotationHex(from:)
  saved?.restore(NSColorPanel.shared)                      // level, behavior, accessory view, target/action
  NSColorPanel.shared.orderOut(nil)
  token?.release(); token = nil                            // balanced hotkey suspension
  previousApp?.activate(); previousApp = nil
}
```

**Mac completion gate:** chooser confirmation/cancellation, focus/scopes and custom-color persistence must pass on real Mac hardware. Contract: TECH_SPEC v0.3 section 3.2 (`C-COL-1` to `C-COL-6`); Swift detail: section 6.4.13. These Swift steps and sketches are planned work; no Mac implementation or tests have run yet.

**Do not proceed until:** four-swatches/double-click/confirm/cancel behavior, normalized color restoration and unchanged committed marks are verified, and native dialog input never triggers drawing shortcuts. Windows gaps above must be resolved or explicitly accepted; macOS remains deferred.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 31 · Eraser: shape and pixel modes (setting)

**Scope revision (2026-10-13):** Eraser replaces Select. The existing `SEL-1` planning ID/module and saved `Select`/`ToolSelect`/`shapeSelectionEnabled` identifiers are retained for compatibility, not as user-facing names. Selection, moving, resizing, a selection outline and a delete chip are no longer requirements. Both platform plans now target the two Eraser modes; macOS remains deferred.

**ID:** `SEL-1` · **Module:** SEL · **Size:** W: L / M: L · **Builds on:** Scenarios 4, 6, 12, 13, 17, 19

**Goal:** An optional **Eraser** after Text, controlled by **Enable Eraser tool** (Settings > Drawing, default **Off**) and activated by **E** in Drawing scope. Right-click offers exactly **Erase by Shape** and **Erase by Pixel**, with a leading check mark on the selected mode. Whole-shape deletion is the default; pixel mode removes only ink under a circular trail. Final-feature-set scenario.

**Windows implementation status (2026-10-13):** both modes, live setting-controlled toolbar visibility, exclusive menu checks, `E` cursor/shortcut mapping, mode persistence, transparent pixel cutouts and Undo/Redo are implemented. Release build, 29 focused WPF tests and 149 Core tests passed in the latest eraser validation; pixel tests include all five tools and exports at 100%/150%. These runs are not full hands-on certification. Real mixed-DPI input, shortcut scoping, layer order and 2,000-shape erasing performance remain to be checked. Existing unrelated legacy fifth-swatch golden-image failures remain outside this scenario's implementation work.

**Acceptance (both apps):**

- **Given** the setting is Off, **then** Eraser is hidden. Turning it On shows Eraser immediately after Text without restarting; turning it Off while Eraser is active falls back to Arrow. Ordinary drawing remains available.
- **Given** Eraser, **when** it is right-clicked, **then** the menu contains only **Erase by Shape** and **Erase by Pixel**. Exactly one entry has a leading check mark; choosing the checked entry does not leave both unchecked. Shape is the initial default; `eraserMode` remembers the choice across restarts.
- **Given** **Erase by Shape**, **when** the user left-clicks a hit shape, **then** only the topmost hit shape is removed immediately. A held left-button drag removes encountered shapes. Each removal is individually undoable; Undo restores the original shape and z-order. Empty space creates no mark, and mouse release must not erase an overlapping second shape on the same click.
- **Given** **Erase by Pixel**, **then** a 20-DIP circular eraser removes only intersecting ink, including ink in overlapping shapes beneath the trail. Connected round-ended segments fill the distance between pointer samples, so a fast drag leaves no sampling gaps.
- **Given** pixel erasing, **then** cutouts are transparent, not white or background-colored paint. Arrow, Rectangle, Ellipse, Pen and Text retain their IDs, styles, order and un-erased geometry; their remaining ink previews live.
- **Given** a completed pixel gesture, **then** one Undo restores all ink changed by that gesture and Redo reapplies it. A gesture through empty space or an unfilled shape's empty interior records no history entry. Cancelling an unfinished pixel gesture, changing tools or suspending input restores its preview changes.
- **Given** an erase on display A, **then** display B is untouched. A mark drawn later over an erased area is not affected by earlier eraser segments.
- **Given** an export, **then** the same pixel cutouts reveal the captured background at the display's scale; the eraser circle and menu are not exported.
- **Given** the default shortcut, **then** `E` activates Eraser in Drawing scope. Existing default `S` migrates to `E`; custom non-`S` or unassigned bindings are retained. The old Delete-selected shortcut is unassigned and has no editor row.
- **Given** native pointer input, shortcut scope changes and 2,000 shapes, **then** responsiveness and non-hijacking of other apps' keys must be verified on hardware. Toolbar hiding alone does not prove that the Eraser shortcut is unregistered while its setting is Off; this remains a scoping check.

**Shape-mode hit-test examples** (`hit-testing.json`, existing selection-era examples retained as a port reference; verify against the implemented hit tester rather than assuming all examples are certified):

```json
{
  "tolerance": { "base": 6, "perHalfWeight": 1 },
  "cases": [
    {
      "shapes": [
        {
          "id": "a1",
          "type": "arrow",
          "start": [100, 100],
          "end": [200, 100],
          "weight": 4
        }
      ],
      "point": [150, 104],
      "expect": "a1"
    },
    {
      "shapes": [
        {
          "id": "a1",
          "type": "arrow",
          "start": [100, 100],
          "end": [200, 100],
          "weight": 4
        }
      ],
      "point": [150, 110],
      "expect": null
    },
    {
      "shapes": [
        {
          "id": "r1",
          "type": "rect",
          "x": 100,
          "y": 100,
          "w": 100,
          "h": 50,
          "weight": 4
        }
      ],
      "point": [150, 125],
      "expect": null
    },
    {
      "shapes": [
        {
          "id": "r1",
          "type": "rect",
          "x": 100,
          "y": 100,
          "w": 100,
          "h": 50,
          "weight": 4
        }
      ],
      "point": [104, 125],
      "expect": "r1"
    },
    {
      "shapes": [
        {
          "id": "e1",
          "type": "ellipse",
          "x": 100,
          "y": 100,
          "w": 100,
          "h": 50,
          "weight": 4
        }
      ],
      "point": [150, 100],
      "expect": "e1"
    },
    {
      "shapes": [
        {
          "id": "p1",
          "type": "pen",
          "points": [
            [0, 0],
            [100, 0],
            [100, 100]
          ],
          "weight": 2
        }
      ],
      "point": [105, 50],
      "expect": "p1"
    },
    {
      "shapes": [
        {
          "id": "r1",
          "type": "rect",
          "x": 100,
          "y": 100,
          "w": 100,
          "h": 100,
          "weight": 4
        },
        {
          "id": "r2",
          "type": "rect",
          "x": 100,
          "y": 100,
          "w": 100,
          "h": 100,
          "weight": 4
        }
      ],
      "point": [100, 150],
      "expect": "r2"
    },
    {
      "shapes": [{ "id": "t1", "type": "text", "bounds": [10, 10, 80, 24] }],
      "point": [50, 20],
      "expect": "t1"
    }
  ]
}
```

(Text measurements differ by platform. These examples concern whole-shape hits only. Pixel-mode acceptance is checked with actual rendered pixels and remaining-ink geometry; `move-clamp.json` is no longer an Eraser gate.)

#### Windows (WPF)

**Touches:** `Drona.Core/Application/{ToolController,SelectionController}.cs`, `Drona.Core/Domain/Shapes/Shape.cs`, `Drona.Core/Domain/History/{DeleteShapeCommand,ErasePixelsCommand}.cs`, `Drona.Core/Domain/Input/DefaultShortcuts.cs`, `Drona.Core/Application/Settings/AppSettings.cs`, `Drona.Wpf/Rendering/{AnnotationCanvas,ShapeRenderer,ShapeVisualHost}.cs`, `Drona.Wpf/Toolbar`, `Drona.Wpf/Overlay/CursorIndicator.xaml.cs`, `Drona.Wpf/Settings/{SettingsWindow.xaml,ShortcutEditorViewModel.cs}`, `Drona.Wpf/Composition/SettingsBinding.cs`, `shared/schemas/settings.schema.json`.

**Current implementation:**

1. `ToolbarWindow` builds one Eraser radio button after Text using `ToolbarIcons.Eraser`. Its visibility follows `ToolbarViewModel.ShapeSelectionEnabled` live; disabling the setting while active selects Arrow. The Settings checkbox is **Enable Eraser tool**. Eraser has no old tool-options flyout.
2. The button's WPF `ContextMenu` contains two checkable `MenuItem`s: **Erase by Shape** and **Erase by Pixel**. Click/open/property-change handlers keep exactly one item checked. `ToolbarViewModel.EraserMode` updates the shared `ToolController.EraserMode`.
3. Shape mode routes left-click/drag hits through the existing per-display `SelectionController.PointerDown` and `DeleteSelected`, using `DeleteShapeCommand` and the original list index. It does not expose selection/move UI. The ordinary drawing-only `ToolController.BeginDrag` is never used for Eraser.
4. `Shape` stores immutable `ErasedSegments`; each `ErasedSegment` has `Start`, `End` and `Radius`. Pixel mode uses radius 10 DIP, a disk for a tap and a round-ended capsule for each movement segment. The gesture captures its chosen mode at pointer-down.
5. `ShapeRenderer.RemainingInk` derives filled geometry, widened stroke geometry and glyph geometry, then subtracts existing cutouts for accurate pixel hits. Intersections affect all touched shapes on the current display, not just the topmost one. Bounding-box checks alone are insufficient for empty interiors; clipped WPF visual hit tests were insufficient for trails beginning in an old hole.
6. `AnnotationCanvas` retains original affected shapes, updates immutable replacements for live preview, and displays a non-hit-testable 20-DIP ring. On release it submits one `ErasePixelsCommand` containing before/after shapes. Cancel, capture loss, tool change or input suspension restores the originals. Empty gestures create no command; existing shape-mode deletions are not rolled back on capture loss.
7. `ShapeRenderer.Draw` subtracts cutout geometry with transparent clipping rather than painting a background color. `ShapeVisualHost` redraws changed shapes inside their existing `DrawingVisual`, preserving order. `WpfExportCompositor` uses the same renderer, so cutouts reveal the original captured background and do not affect future marks.
8. `AppAction.ToolSelect` remains the serialized/internal compatibility action, displayed as **Eraser**, default `E`; `CursorIndicator` maps the legacy `Tool.Select` value without throwing. Settings normalization migrates the old default `S` to `E`, retains other/unassigned Eraser bindings and clears obsolete `DeleteSelected` bindings; that action has no shortcut-editor row.
9. `AppSettings`/`SettingsBinding` persist the existing `shapeSelectionEnabled` switch and `eraserMode` (`Shape` or `Pixel`, default `Shape`). Mode changes do not reset completed history. The schema defines `eraserMode`; general legacy tool/schema compatibility and Off-setting shortcut registration still require reconciliation/verification.
10. Tests cover exclusive check marks, mode restart, live tool visibility, topmost deletion/z-order Undo, transparent cutouts on all five shape kinds, continuous trails, one-step pixel Undo/Redo, cancellation/suspension, empty interiors, display isolation, future marks and exports at 100%/150%. Hands-on gates: two displays, right-click menu placement/checks, `E`/Off-setting scopes, captured input at edges, screen sharing, and performance with 2,000 shapes.

**Contract note:** the old `C-SEL-*` selection/move rules do not describe Eraser anymore. Spec/design/parity references and contract tags/vectors need an explicit Eraser reconciliation before full certification; retaining the planning ID is not proof that the old rules pass. TECH_SPEC v0.3 (3.2a, 3.14) now defines `C-ERA-1` to `C-ERA-8` and retires `C-SEL-1` to `C-SEL-5`; `shared/contract/rules.json`, the `// contract:` tags in existing tests, the vectors and `docs/PARITY.md` still have to be updated in the same change.

#### macOS (Swift)

**Status:** partially implemented. Shape and pixel erasing, persistence, scoped shortcuts, undo and transparent export are connected and covered by local tests. The hands-on display, input and performance checks below remain open. The following records the port plan and acceptance requirements.

**Touches (proposed Mac files):** `macos/DronaCore/Sources/DronaCore/Domain/Shapes/{Shape,ErasedSegment}.swift`, `.../Domain/History/{DeleteShapeCommand,ErasePixelsCommand}.swift`, `.../Application/EraserController.swift`, `.../Application/Settings/AppSettings.swift`, `macos/DronaAnnotator/Overlay/{CanvasView,ShapeLayerFactory,EraserMaskRenderer}.swift`, `.../Toolbar/EraserButton.swift`, `.../Settings/DrawingView.swift`, `.../Platform/{CarbonHotkeyService,SettingsStore}.swift`, `.../Overlay/LayerExportCompositor.swift`, Core/history/pixel/UI tests.

**Implementation plan:**

1. **Core state:** define `EraserMode: String, Codable, Sendable` with serialized values `Shape` and `Pixel`; older settings default to Shape. Keep `shapeSelectionEnabled` default false and compatibility `Select`/`ToolSelect` values for stored tool/action IDs, while all UI labels say **Eraser**. Define value-type `ErasedSegment` with display-local start/end points and radius, and an erasure-segment array on each shape. Core must not import AppKit or Core Animation.
2. **Settings and visibility:** bind **Enable Eraser tool** in Drawing settings to the app model. Show one Eraser button after Text when enabled; hide it immediately when disabled. Disabling an active Eraser cancels any unfinished pixel preview and selects Arrow. Save `eraserMode` and the enable switch through the existing debounced settings writer, without resetting completed history.
3. **Context menu:** give `EraserButton` an AppKit-backed secondary-click/control-click handler opening an `NSMenu` with exactly **Erase by Shape** and **Erase by Pixel**. Both items call one mode-selection action; use `NSMenuItem.state` `.on`/`.off` from model state when opening and after changes. Selecting the active entry keeps it checked, never toggles to no selection. Do not use a selection-tool options panel or add Delete-selected to this menu.
4. **Shortcut wiring:** register compatibility action `ToolSelect` as default `E` (`kVK_ANSI_E`, no modifiers) in Drawing scope only while Eraser is enabled. Migrate the old default `S` to `E`, retain other explicit/unassigned bindings, and clear obsolete Delete-selected assignments/editor rows. Update the cursor chip to the current Eraser binding. Recompute registration on settings/mode changes, not solely when showing the toolbar; another app must receive `E`, Delete and Backspace whenever Drona is not entitled to those keys.
5. **Pointer routing:** `CanvasView.mouseDown` handles primary-button Eraser input without calling drawing-only shape creation; `mouseDragged` follows the gesture and `mouseUp` completes it. Convert `event.locationInWindow` with the view's local conversion, then normalize to the same top-left display coordinates used by shapes. Capture display/surface ID and mode at gesture start. Keep right-click/control-click out of destructive input, and retain the existing first-click/non-activating overlay behavior.
6. **Shape mode:** scan committed shapes from topmost down using their stroked/filled arrow, outline, smoothed-pen or text hit geometry. Execute `DeleteShapeCommand` for the first hit, preserving shape value, display/surface ID and original list index. Held primary dragging repeats hits; each removed shape has its own undo entry. Mouse-up must not hit again and delete an underlying overlapping shape after a stationary click. Empty interiors create no command. Remove the old selection outline, moving and delete-chip workflow from this port.
7. **Pixel geometry:** use radius 10 logical points (20-point diameter, equivalent to 20 Windows DIP). A tap adds a disk; movement adds a capsule between previous and current points, with round caps. Broad-phase bounds reject distant shapes; exact intersection must use rendered filled ink, widened stroked paths and laid-out text glyph paths after prior cutouts. Do not hit-test unfilled interiors or text bounding boxes as if they were solid ink. Use the same pen smoothing and text layout as normal rendering.
8. **Transparent masks (choose the strategy in a short spike before building the rest).** Each affected shape's own container layer gets a `mask`; never a global eraser overlay above all shapes and never white or background-colored strokes. Only shapes that actually have erased segments carry a mask; rebuild masks inside a `CATransaction` with implicit actions disabled, with correctly aligned local bounds/origin, and verify mask orientation on a Mac. Prior masks belong only to shapes hit during those gestures. Two candidates, measured with 2,000 shapes on a 2 x 4K setup:
   - **A. Vector mask (preferred candidate).** A `CAShapeLayer` mask whose path is the padded ink bounds minus the union of all cutouts, using `CGPath.subtracting`/`union` (available at the macOS 14 minimum; verify speed on long pen strokes). Resolution-independent, tiny memory, nothing to re-rasterize at 1x/2x. Keep a running per-shape cutout union in the platform layer (not in Core), so a new segment is one `union`, not a rebuild.
   - **B. Bitmap alpha mask (fallback).** An opaque RGBA bitmap with segments cleared, at the backing scale. Its size must cover the **full ink bounds plus padding**, or Core Animation clips retained ink. A screen-sized shape at 2 x 4K is about 33 MB per mask, which conflicts with decision D14 (no full-screen bitmap except the frozen background) and the memory budget in TECH_SPEC 6.8, so cap sizes or use A for large shapes.
9. **Live preview and cursor:** update immutable shape replacements and masks inside a `CATransaction` with implicit actions disabled. Display a 20-point outline following the actual erase center; its view/layer must not intercept events and must hide when the pointer leaves, the mode changes, input is suspended or Drawing ends. At 1x/2x, scale mask pixels, not stored points. Marks behind the cutout must reveal the frozen/live background or whiteboard beneath.
10. **Gesture history:** an `@MainActor EraserController` records each affected shape's original value once per pixel gesture, preserving IDs/order. Apply segment additions for preview. On release, submit one `ErasePixelsCommand` with before/after values for every changed shape as an already-applied entry (a `record(applied:)` entry point, so it is not applied twice); Undo/Redo replace those values in their existing indices. Skip gestures with no remaining-ink intersection. Cancel restores before-values without committing a history entry; shape-mode deletions already committed remain individually undoable.
11. **Cancellation and lifecycle:** route Escape while a pixel gesture is active, tool change, disable-switch, input suspension, view/window teardown and display removal through one cancellation path. Restore preview ink before releasing mask/gesture references. Do not cancel merely on mouse exit while a valid primary drag continues; AppKit must continue tracking the drag until release or an actual interruption. After gesture cancellation, normal mode-controller Escape behavior may resume.
12. **History integration:** initially use global screen history from Scenario 4. When Scenario 32/34 is implemented, tag eraser commands with the affected display/surface and route them to that display's history or the board's own history; never combine marks from another display/surface into the gesture. Reset/clear/Undo during an unfinished gesture must cancel its preview first to prevent stale shape restoration.
13. **Export:** have `LayerExportCompositor` use the same per-shape masks in its isolated render tree, at output scale 1x/2x. Avoid exporting cursor/context-menu layers or the original unmasked shape rendering. Verify erased pixels reveal the capture's original opaque colors (or the board's white background), retained ink keeps its group opacity, and later marks across a hole are fully visible. Board routing remains dependent on Scenario 34, not a claim it already exists.
14. **Automated checks:** XCTest defaults, compatibility migration, mode persistence, exclusive menu states, default-Off behavior and registration counts with fake services. History tests cover topmost overlap, original z-order restoration, one pixel command per gesture, Redo, no-op interiors, cancellation and per-display isolation. Render bitmap tests for all five tools at 1x/2x assert alpha zero in erased ink, retained alpha/color outside the trail, no gaps between widely separated samples, correct overlap erasure, future marks and identical exported cutouts.
15. **Hands-on checks:** actual secondary-click/control-click and leading ticks; primary drag across the window/display edge; mixed Retina/non-Retina pointer alignment; `E` from another app in all modes with the setting On/Off; cancellation on a dialog/mode change; Undo/Redo after erasing overlap and text; export/paste transparency; screen-share visibility; 2,000-shape responsiveness and mask-memory recovery. Record the hardware/results in `docs/qa/records/`, update parity/contract documentation and do not mark the Mac scenario complete before these pass.

**Key code (Swift/Core Graphics boundary, sketches):**

```swift
enum EraserMode: String, Codable, Sendable {
  case shape = "Shape"
  case pixel = "Pixel"
}
```

```swift
import CoreGraphics

func clearEraserSegment(in mask: CGContext,
             start: CGPoint, end: CGPoint, radius: CGFloat) {
  mask.saveGState()
  defer { mask.restoreGState() }
  mask.setBlendMode(.clear)
  if start == end {
    mask.fillEllipse(in: CGRect(x: start.x - radius,
                   y: start.y - radius,
                   width: radius * 2, height: radius * 2))
  } else {
    mask.setLineCap(.round)
    mask.setLineWidth(radius * 2)
    mask.beginPath()
    mask.move(to: start)
    mask.addLine(to: end)
    mask.strokePath()
  }
}
```

**Candidate A (vector mask, preferred; fuller version in TECH_SPEC 6.4.14):**

```swift
import QuartzCore

func makeVectorMask(inkBounds: CGRect, segments: [ErasedSegment]) -> CAShapeLayer {
  let cutouts = segments.map(capsule).reduce(nil as CGPath?) { $0?.union($1) ?? $1 }
  let retained = CGPath(rect: inkBounds, transform: nil)
    .subtracting(cutouts ?? CGPath(rect: .zero, transform: nil))
  let mask = CAShapeLayer()
  mask.path = retained
  mask.fillColor = CGColor(gray: 0, alpha: 1)   // only alpha matters
  return mask
}

func capsule(_ s: ErasedSegment) -> CGPath {
  let r = CGFloat(s.radius)
  let a = CGPoint(x: s.start.x, y: s.start.y), b = CGPoint(x: s.end.x, y: s.end.y)
  if a == b { return CGPath(ellipseIn: CGRect(x: a.x - r, y: a.y - r, width: 2 * r, height: 2 * r), transform: nil) }
  let line = CGMutablePath(); line.move(to: a); line.addLine(to: b)
  return line.copy(strokingWithWidth: 2 * r, lineCap: .round, lineJoin: .round, miterLimit: 1)
}
```

**Candidate B (bitmap fallback):** the `clearEraserSegment` sketch above. Initialize a dedicated alpha-capable mask bitmap opaque before clearing segments; pass points transformed into the mask's local coordinates. Never run `.clear` against the composited desktop/background itself. Render the mask at the target backing scale, apply it to the individual shape container, and verify Core Animation mask orientation on a Mac.

**Mac completion gate:** the two check-marked modes, `E` scoping, transparent per-shape masks (strategy chosen and measured), gesture history/cancellation, 1x/2x exports and hardware checks must pass. Contract: TECH_SPEC v0.3 section 3.2a (`C-ERA-1` to `C-ERA-8`); Swift detail: section 6.4.14. File names and API sketches above describe planned implementation only; no Swift app changes or Mac tests are performed by this roadmap edit.

**Do not proceed until:** both menu modes and their leading checks work; shape deletion restores z-order on Undo; pixel erasure is transparent and continuous with one Undo step per gesture; export/persistence tests pass; and real input, shortcut scope and performance checks are recorded. Spec/parity reconciliation remains required. macOS remains deferred.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 32 · Per-display undo (setting)

**ID:** `CORE-4` · **Module:** CORE · **Size:** W: S / M: S · **Builds on:** Scenarios 4, 10, 17, 19, 31

**Goal:** An optional **Undo each display separately** setting (Settings > Drawing, default **Off**). Off keeps the global history of decision D5; On makes Undo, Redo and Clear all act on one display (Spec 3.3, rules `C-HIST-6` to `C-HIST-8`). Final-feature-set scenario.

**Acceptance (both apps):**

- **Given** the setting is Off (default), **then** every `history-sequences.json` case from Scenario 4 still passes unchanged (global undo).
- **Given** the setting is On and marks `s1` on A, `s2` on B, `s3` on A, **when** Undo targets A twice, **then** `s3` then `s1` are removed and `s2` on B is untouched; **when** Undo targets B, **then** `s2` is removed (`C-HIST-6`).
- **Given** the setting is On, **then** the **target display** is the display under the pointer when a shortcut is pressed, and the display that holds the toolbar when a toolbar button is clicked (the pointer is on the toolbar then). If the pointer position is unknown, the toolbar's display is used.
- **Given** the setting is On, **then** Redo restores only the target display's last undone step, and a new mark on A clears A's Redo only, never B's (`C-HIST-8`); the depth cap of 200 applies **per display**.
- **Given** the setting is On, **when** Clear all runs, **then** it clears **only the target display** and is one undo step for that display; the button's tooltip reads "Clear this display" while the setting is On.
- **Given** the user changes the setting, **then** Undo and Redo history is **reset** on every display (the marks stay on screen) and a message says so (`C-HIST-7`, M13).
- **Given** a display is unplugged and replugged, **then** its marks and its own history return with it (`C-HIST-5` extended).
- **Given** Eraser is enabled (Scenario 31), **then** whole-shape deletions and pixel-erasure gestures belong to the display of the affected shapes.
- **Given** the toolbar, **then** the Undo, Redo and Clear all enabled states reflect the toolbar's display while the setting is On.

**Vector** (`history-sequences.json`, new case; `target` names the display the action applies to):

```json
{
  "name": "per-display: undo A, B untouched",
  "perDisplayUndo": true,
  "steps": [
    { "op": "commit", "display": "A", "id": "s1" },
    { "op": "commit", "display": "B", "id": "s2" },
    { "op": "commit", "display": "A", "id": "s3" },
    { "op": "undo", "target": "A" },
    { "op": "undo", "target": "A" },
    { "op": "undo", "target": "A" },
    { "op": "redo", "target": "A" }
  ],
  "after": [
    { "A": ["s1"], "B": [] },
    { "A": ["s1"], "B": ["s2"] },
    { "A": ["s1", "s3"], "B": ["s2"] },
    { "A": ["s1"], "B": ["s2"] },
    { "A": [], "B": ["s2"] },
    { "A": [], "B": ["s2"] },
    { "A": ["s1"], "B": ["s2"] }
  ]
}
```

#### Windows (WPF)

**Touches:** `Drona.Core/Domain/History` (`IHistoryCommand`, `UndoCoordinator`, `ClearDisplayCommand`), `Drona.Core/Application/UndoTargetResolver.cs`, `Drona.Windows.Interop/Displays` (pointer to display), `Drona.Wpf/Toolbar/ToolbarViewModel.cs`, `Drona.Wpf/Settings/DrawingView.xaml`.

**Implementation plan:**

1. Add `IReadOnlySet<string> DisplayIds { get; }` to `IHistoryCommand`; `CommitShapeCommand`, `DeleteShapeCommand` and `ErasePixelsCommand` return their one display; the global `ClearAllCommand` returns every display it cleared; new `ClearDisplayCommand(store, displayId)`.
2. `UndoCoordinator` keeps **one ordered list** plus the redo stack and gets `bool PerDisplay`. Global mode is unchanged. In per-display mode: `Undo(displayId)` takes the **last command whose `DisplayIds` contains** that display; `Redo(displayId)` takes the top-most redo entry for that display; `Execute` clears only that display's redo entries and trims that display's commands to 200; `CanUndo(displayId)` and `CanRedo(displayId)` answer per display. `SetPerDisplay(bool)` clears both lists and raises `Changed`.
3. `UndoTargetResolver.Resolve(pointerDisplayId?, toolbarDisplayId)` (pure, tested). In Interop add `IPointerLocator` (`GetCursorPos`, then `MonitorFromPoint`, then the stable display id); the hotkey handler calls the resolver; the toolbar view model always passes its own display.
4. Per-display `Clear all`: `ToolbarViewModel` and the shortcut handler create `ClearDisplayCommand` when the setting is On, `ClearAllCommand` otherwise; the tooltip text switches.
5. Settings (Drawing section): switch **Undo each display separately**, stored as `perDisplayUndo` (default false). Changing it calls `SetPerDisplay`, then shows M13 (once per change).
6. Extend the history test runner for `perDisplayUndo` and `target`; add the new vector; keep every Scenario 4 vector passing.
7. Hands-on: two monitors, `Ctrl+Z` with the pointer on each; toolbar buttons from each display; unplug the second monitor and plug it back.

#### macOS (Swift)

**Touches:** `DronaCore/.../Domain/History`, `.../Application/UndoTargetResolver.swift`, `DronaAnnotator/Platform` (pointer to display), `DronaAnnotator/Toolbar`, `DronaAnnotator/Settings/DrawingView.swift`.

**Status:** partially implemented. Per-display routing, persistence and history reset are connected and covered by local tests; physical multi-monitor and reconnect checks remain open.

**Implementation plan:**

1. Same `displayIds` on `HistoryCommand`, same `UndoCoordinator` rules and `ClearDisplayCommand`; same vectors.
2. Pointer display: `NSEvent.mouseLocation` mapped to the `NSScreen` that contains it, then to the stable display UUID.
3. Settings switch and message as on Windows. Hands-on with two displays.

**Do not proceed until:** all Scenario 4 vectors and the new per-display vector pass, and switching the setting never leaves a stale Undo entry.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 33 · Copy screenshot to the clipboard

**ID:** `CAP-4` · **Module:** CAP · **Size:** W: S / M: S · **Builds on:** Scenarios 23, 24

**Goal:** A **Copy screenshot** toolbar button that puts the same image as Save screenshot on the clipboard instead of writing a file (Spec 3.9, rule `C-EXP-3`). Final-feature-set scenario.

**Acceptance (both apps):**

- **Given** the toolbar, **then** a **Copy screenshot** button sits right after Save screenshot, with the same enabled rules.
- **Given** a click, **then** the app captures the same display, with the same exclusions and compositing, as Save screenshot and puts a PNG-quality image at the display's physical resolution (screen plus that display's marks) on the clipboard. **No file is written.** The message M10 "Screenshot copied to the clipboard." appears (`C-EXP-3`).
- **Given** a paste into an image editor, a word processor and a chat app, **then** the image appears with correct colors and no black or transparent background.
- **Given** the clipboard is locked by another app, **then** the copy is retried briefly (about 3 tries over 300 ms) and, if it still fails, M11 shows the reason; the app stays responsive.
- **Given** the capture is not possible (macOS permission missing), **then** the same explanation flow and messages as Save screenshot appear; drawing is unaffected.
- **Given** the app, **then** it **never reads** the clipboard (`C-PRIV-1` extended in Spec 3.12).
- **Given** a 4K display, **then** encoding and clipboard work run off the UI thread except the final clipboard call, and memory returns to baseline afterwards.

#### Windows (WPF)

**Touches:** `Drona.Core/Abstractions/IClipboardService.cs`, `Drona.Core/Application/Export/ExportService.cs`, `Drona.Wpf/Overlay/WpfClipboardService.cs`, `Drona.Wpf/Toolbar` (button and view-model command).

**Implementation plan:**

1. Refactor `ExportService` into `ComposeAsync(display)` (capture, then compositor, returning the opaque image) plus two finishers: `SaveAsync` (PNG to `Pictures/Drona`, unchanged) and `CopyAsync` (clipboard). Both finishers share one path, so the two buttons can never differ.
2. `IClipboardService.SetImage(CapturedImage image, byte[] png)`; `WpfClipboardService` runs on an STA thread and builds a `DataObject` with the registered `PNG` format (the PNG bytes in a `MemoryStream`), and a `BitmapSource` converted to **opaque** `Bgr32` for the classic bitmap format (an alpha channel shows as black in some apps). Call `Clipboard.SetDataObject(data, copy: true)` so the image outlives the app.
3. Retry on `CLIPBRD_E_CANT_OPEN` (0x800401D0) with short waits; map to M11.
4. Toolbar: button (icon `content_copy`, tooltip "Copy screenshot"), command, enable rules shared with Save. Messages M10 and M11.
5. Dispose the large bitmaps after the call; verify memory.
6. Tests: fake clipboard; the compositor golden images from Scenario 23 still match (no new golden needed); retry logic; tag `// contract: C-EXP-3`.
7. Hands-on: paste into Paint, Word, Teams chat, a browser-based editor; with and without marks; on a second monitor at 150%.

#### macOS (Swift)

**Touches:** `DronaCore/.../Abstractions/ClipboardWriting.swift`, `DronaAnnotator/Platform/PasteboardService.swift`, `DronaAnnotator/Toolbar`.

**Status:** partially implemented. Copy shares Save's capture/composition path and publishes PNG and TIFF with retries; local fake-clipboard tests pass. Actual paste, permission, sandbox and 4K checks remain open.

**Implementation plan:**

1. Same `ExportService` split.
2. `PasteboardService`: `NSPasteboard.general.clearContents()`, then `setData(png, forType: .png)` and also write an `NSImage` so apps that only read TIFF still work. Writing needs no permission (verify there is no prompt in the sandboxed build).
3. Same button, messages and permission flow as Save screenshot (Scenario 24).
4. Tests and hands-on as on Windows (paste into Preview, Pages or Keynote, Messages).

**Do not proceed until:** the pasted image is correct in at least three different apps and no file is created.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 34 · Whiteboard mode

**ID:** `WBD-1` · **Module:** WBD · **Size:** W: L / M: M · **Builds on:** Scenarios 4, 8, 9, 10, 12, 17, 19, 23, 26, 30, 31, 32, 33

**Status:** Windows and macOS implemented with automated checks; physical checks remain open. PO override of the entry point. The original plan (a **Whiteboard** toolbar button with a chooser panel inside the toolbar) is **replaced**: the whiteboard is a **separate section of Settings**, and the board color can be changed. The behavior rules `C-WB-1` to `C-WB-6` are unchanged. Remaining gates: multiple monitors with mixed scaling, real unplugging, and pasting screenshots into other apps.

**Goal:** A **Whiteboard** section in Settings where the user picks a display from a dropdown and presses **Open board**. That display's screen is replaced by a blank board (white by default, any color the user chooses) to draw on, and the toolbar comes along to that display (Spec 3.15, rules `C-WB-1` to `C-WB-6`). Final-feature-set scenario.

**User flow:** Settings (gear or tray) → **Whiteboard** → choose a display in the dropdown → **Open board** → Settings closes and the board is open on that display with the toolbar on it. A **Board color** control (a native color dialog, four presets and a live preview) sits in the same section, and a **Board color** button appears in the toolbar while a board is shown, so the color can be changed while drawing.

**Acceptance (both apps):**

- **Given** Settings, **then** a **Whiteboard** section follows **Drawing** in the navigation. It has a **Display** dropdown listing every connected display by its friendly name, with "Primary" and (with two or more displays) "Toolbar is here" hints; an **Open board** button; a **Close board** button shown only while a board is open; and the board color control. The dropdown starts on the board's display, else the toolbar's display.
- **Given** a display chosen and **Open board** pressed, **then** a whiteboard opens on **that display only** (`C-WB-1`), Settings closes, the app is in `Drawing` (it enters `Drawing` first if it was in Background, Quick Drawing or click-through) and the toolbar moves to the board's display. A chosen display that was unplugged meanwhile gives a message, refreshes the list and opens nothing.
- **Given** a board is open, **when** another display is chosen and **Open board** is pressed, **then** the board **moves** there (only one board exists at a time, `C-WB-2`).
- **Given** a board, **then** it is an opaque surface of the **board color** exactly covering that display's overlay, beneath the marks; no screen capture, frozen background or live background runs for that display (and none is started for it when it was the only display); other displays keep their mode.
- **Given** the board color, **when** the user presses **Choose color...** (native dialog), a preset, or the toolbar's **Board color** button, **then** the open board changes color at once. The color is saved as `boardColor` (default `#FFFFFF`; an invalid stored value falls back to white) and is kept across restarts; the **marks are never saved**.
- **Given** marks drawn on the board, **then** they belong to the board, not to the screen layer. **While a board is visible** Undo, Redo and Clear all act on **the board's own history** (depth 200 per display) regardless of the per-display setting (`C-WB-3`). Eraser, if enabled, supports both shape and pixel modes on board shapes, with pixel cutouts revealing the board color. The Clear all tooltip reads "Clear whiteboard".
- **Given** the user toggles click-through (the eye), **then** the board is **hidden** (content kept) so the screen is usable, and returns when drawing resumes. **Given** Esc, Hide toolbar or Quick Annotate off (Background), **then** the board is **closed**; opening a board on that display again in the same session restores its marks (`C-WB-4`).
- **Given** the board's display is unplugged, **then** the board closes with message M15 (shown in the toolbar status) and its marks return when the display returns (`C-WB-5`); the toolbar moves to the primary display as before.
- **Given** Save or Copy screenshot while a board is shown on the display being exported, **then** the image is the board color plus its marks, with no screen capture and no permission needed (`C-WB-6`).
- **Given** a restart, **then** no board exists (session only); only the board color persists.

**Vector** (`shared/test-vectors/whiteboard.json`, excerpt; `after` is a list parallel to `steps`, each entry only lists the keys it checks):

```json
{
  "name": "settings-opened whiteboard: open, draw, click-through, close, reopen, move, unplug, hide toolbar",
  "displays": ["A", "B"],
  "steps": [
    { "op": "open", "display": "B" },
    { "op": "commit", "display": "B", "id": "w1" },
    { "op": "toggleClickThrough" },
    { "op": "toggleClickThrough" },
    { "op": "escape" },
    { "op": "open", "display": "B" },
    { "op": "open", "display": "A" },
    { "op": "removeDisplay", "display": "A" }
  ],
  "after": [
    { "board": "B", "visible": true, "mode": "Drawing" },
    { "boardShapes": { "B": ["w1"] }, "screenShapes": { "B": [] } },
    { "board": "B", "visible": false, "mode": "ClickThroughWithToolbar" },
    { "board": "B", "visible": true, "mode": "Drawing" },
    { "board": null, "visible": false, "mode": "Background" },
    { "board": "B", "visible": true, "boardShapes": { "B": ["w1"] } },
    { "board": "A", "visible": true },
    { "board": null, "visible": false }
  ]
}
```

The file also has `open` of an unknown display (nothing happens), `commit`/`undo`/`redo` that go to the board only while it is visible, `hideToolbar` and `quickAnnotate` (the board closes; opening from Quick Drawing enters `Drawing`), `removeDisplay`/`addDisplay` (the marks return), and a `color` sequence (`#1f3d2b` is stored as `#1F3D2B`, an invalid value is ignored, the color survives close and reopen).

#### Windows (WPF)

**Touches:** `Drona.Core/Application/WhiteboardController.cs`, `Drona.Core/Application/Export/ExportService.cs`, `Drona.Core/Application/Settings/AppSettings.cs` (`boardColor`), `Drona.Wpf/Overlay/WhiteboardLayer.cs`, `OverlayWindow`/`OverlayWindowFactory` (second canvas), `Drona.Wpf/Composition/FrozenBackgroundService.cs`, `SettingsBinding.cs`, `Drona.Wpf/Toolbar` (`ToolbarViewModel`, `ToolbarWindow`, `ToolbarIcons`), `Drona.Wpf/Settings` (`WhiteboardSettingsViewModel`, `SettingsWindow.xaml`, `SettingsDialogService`, `NativeColorPicker`, `HexBrushConverter`), `App.xaml.cs`.

**What was built:**

1. Core: `WhiteboardController(ModeController, connected display ids)` owns the state: `DisplayId` (the display the board is open on), `IsVisible` (open and mode `Drawing`), `Color` (a `#RRGGBB` value, default `#FFFFFF`; invalid values are ignored), and its **own** `DisplayCanvasStore` (board marks) and `UndoCoordinator` in per-display mode (one history of depth 200 per display, kept across close and reopen). `Open(displayId)` refuses an unknown display, opens or **moves** the board, and brings the app into `Drawing` (`ShowToolbar` from Background or Quick Drawing, `ToggleClickThrough` from click-through). It listens to `ModeController.ModeChanged`: Background or Quick Drawing **close** the board, click-through leaves it open but not visible. `DisplaysChanged()` closes a board whose display disappeared and raises `ClosedForRemovedDisplay`. The marks and the color survive a close.
2. Routing: `ToolbarViewModel` takes the controller. While the board is visible, Undo, Redo, Clear all (a `ClearDisplayCommand` on the board), the enable states, `HasShapes` and the screenshots use the board's history, store and display, whatever the per-display setting says. This replaces the planned separate `HistoryRouter` class.
3. Overlay: each `OverlayWindow` built with a board factory holds a **second `AnnotationCanvas`** (bound to the board store and history) and a `WhiteboardLayer` (a `Border` painted with the board color), above the screen canvas. `SetBoard(shown, color)` and `SetAnnotationsVisible(visible)` decide the surfaces: the board layer and canvas are shown only when both are true; otherwise the screen canvas is shown (or everything is hidden in click-through). Toggling swaps visibility with no rebuild.
4. Frozen background: the capture targets exclude the board's display (`App.xaml.cs` filters on `WhiteboardController.DisplayId`, set as soon as the board is armed, so no capture is made for it); when a board opens or closes, `FrozenBackgroundService.TargetsChanged()` recaptures only if the target set changed, and the board display's frozen bitmap is released and its pending state cleared (input never waits for it).
5. Settings: `WhiteboardSettingsViewModel` and a **Whiteboard** tab after Drawing (a `ComboBox` of displays, **Open board**, **Close board**, **Choose color...** with the native Windows color dialog returning `#RRGGBB`, four presets (White, Cream, Chalkboard, Black) and a live preview). After a successful open the app moves the toolbar to the board's display (`ToolbarWindow.MoveToDisplay`, placed in physical pixels) and closes Settings. The toolbar shows a **Board color** button (a color dot) only while a board is visible; it opens the same native dialog.
6. Persistence: `AppSettings.BoardColor` (`boardColor` in `settings.json`, the schema, default `#FFFFFF`, normalized to upper case, invalid values fall back to white); `SettingsBinding` loads it at start and saves changes. Marks are never saved.
7. Hot-plug (Scenario 26): `ReconcileAndReorder` calls `DisplaysChanged()` before reconciling the overlays; on removal the board closes, M15 is shown in the toolbar status, the marks stay in the board store, and the Settings dropdown is refreshed.
8. Export (Scenarios 23 and 33): `SaveAsync`/`CopyAsync` take an optional `boardBackground`; with it, `ExportService` builds an opaque solid image of the display's physical size and skips the capture service entirely, then the compositor draws the board's shapes over it. `ToolbarViewModel` passes it when the board is visible on the display being exported.
9. Tests: `whiteboard.json` runner and `WhiteboardController` tests; export from a board display (no capture, color and marks); `boardColor` default, normalization and round trip; `WhiteboardSettingsViewModel`; the Settings Whiteboard tab (dropdown, Open board, Close board, color); `ToolbarViewModel` board routing and screenshots; overlay surface rules and a **pixel-level rendering test** (board color opaque, board marks drawn, screen marks hidden, then restored); `FrozenBackgroundService.TargetsChanged`; toolbar board color button, "Clear whiteboard" tooltip and `MoveToDisplay`; tags `C-WB-1` to `C-WB-6`.
10. Hands-on (still open): two monitors with mixed scaling; open from Settings on the second display, draw, click the eye and resume, Esc, reopen, move to another display; change the board color from Settings and from the toolbar; unplug the board's display; copy and save a board screenshot and paste it elsewhere; a board on the only display.

**Differences from the original plan (all deliberate):** the entry point is Settings, not a toolbar button, so there is no `WhiteboardButton` or `DisplayChooserPanel` and no chooser inside the toolbar window; opening from Background, Quick Drawing or click-through starts `Drawing` instead of being ignored there; the board color is configurable (the original plan fixed it to white, and `tokens.json` `board.background` is now only the default); there is no `WhiteboardState` record, `HistoryRouter` class or `IModeEffects.SetWhiteboardVisible` (the controller and the app composition do this); the board uses a second canvas instead of a second `ShapeVisualHost` inside one canvas.

#### macOS (Swift)

**Status:** partially implemented. Settings, the separate board canvas and history, color persistence, display routing and capture-free board export are connected. Shared vectors and local integration tests pass. Physical display, pointer, Spaces/full-screen, unplug/replug, color-dialog and paste checks remain open.

**Touches:** same Core files; `DronaAnnotator/Overlay/WhiteboardView.swift`, `OverlayPanel` (second layer group), `DronaAnnotator/Settings` (Whiteboard section), `DronaAnnotator/Toolbar` (board color button), `ExportService`.

**Implementation plan:**

1. Same controller, vectors and tests (`whiteboard.json` is shared).
2. `WhiteboardView`: a layer-backed `NSView` whose `backgroundColor` is the board color, below the canvas; two committed-layer groups per overlay (screen and board) toggled with `isHidden`.
3. Settings Whiteboard section (SwiftUI): a `Picker` of displays (names from `NSScreen.localizedName`, same hints), **Open board**, **Close board**, and `NSColorPanel` or a SwiftUI `ColorPicker` for the board color with the same presets; store `boardColor` as `#RRGGBB`. After opening, move the toolbar panel to the board's screen and close Settings.
4. Skip capture for a board display (no Screen Recording needed for a board-only screenshot).
5. Hands-on: Spaces and full-screen apps, notch display, unplugging the board's display.

**Do not proceed until:** `whiteboard.json` passes, the board's history is separate from the screen's, a board screenshot needs no capture, and the board color changes and persists.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 35 · Live background drawing without a full freeze (setting)

**ID:** `CAP-5` · **Module:** CAP · **Size:** W: L / M: L · **Builds on:** Scenarios 19, 24, 25, 26, 34 · **Gate:** research spike first

**Status:** Windows uses spike candidate A (DXGI live mirror, all Drona windows excluded for the whole feed); a real-hardware check passed on one machine. The screen-share viewer check is not done, so the gate is open and the setting stays Off by default; B and C were not tried. macOS has a default-off ScreenCaptureKit implementation and fake-source tests, but no real streaming or hardware spike verification yet. Details are in `docs/DECISIONS.md` and `docs/PARITY.md`.

**Goal:** An optional **Live background** setting (Settings > Drawing, default **Off**) so that while drawing, the content behind the marks keeps moving and video does **not** go black, instead of being frozen (Spec 3.8a, rules `C-LIVE-1` to `C-LIVE-4`). This is the last feature scenario; it starts with a short research spike because Windows has a real conflict between live capture and screen sharing (Spec RW5, RW9).

**Acceptance (both apps):**

- **Given** Live background is Off (default), **then** behavior is exactly Scenario 25.
- **Given** Live background is On and a video plays in a browser and in a media player, **when** Drawing starts, **then** the video **keeps playing visibly** under the marks (not black, not frozen), the marks stay put and ink latency is unchanged (within one frame); **when** Drawing ends, **then** the live feed stops and CPU, GPU and memory return to baseline (`C-LIVE-2`).
- **Given** Live background and Freeze background are both On, **then** Live wins (`C-LIVE-1`): no freeze capture runs, the snowflake and Refresh are disabled with the tooltip "Live background is on", and the Freeze setting keeps its stored value.
- **Given** the live source is unavailable or fails (permission, GPU, duplication already in use, display change), **then** the app falls back to the frozen background if Freeze is On, else to a transparent overlay, shows M14 once, and drawing keeps working (`C-LIVE-3`).
- **Given** Drona's own windows, **then** they never appear in the live picture (no feedback tunnel, no doubled marks).
- **Given** a display with a whiteboard open (Scenario 34), **then** no live feed runs on it.
- **Given** display hot-plug during Drawing (Scenario 26), **then** the feed starts on a new display and stops on a removed one.
- **Given** the setting, **then** it is stored as `liveBackground` (default false) and round-trips (`C-LIVE-4`).
- **Given** DRM-protected video, **then** a black area is acceptable and documented (the OS blocks capture).
- **Given** `background-policy.json`, **then** both apps choose the same strategy (Transparent, Frozen, Live or Board) for every input combination.

**Vector** (`background-policy.json`, excerpt):

```json
{
  "cases": [
    {
      "frozen": true,
      "live": false,
      "board": false,
      "liveAvailable": true,
      "expect": "Frozen"
    },
    {
      "frozen": false,
      "live": false,
      "board": false,
      "liveAvailable": true,
      "expect": "Transparent"
    },
    {
      "frozen": true,
      "live": true,
      "board": false,
      "liveAvailable": true,
      "expect": "Live"
    },
    {
      "frozen": false,
      "live": true,
      "board": false,
      "liveAvailable": true,
      "expect": "Live"
    },
    {
      "frozen": true,
      "live": true,
      "board": false,
      "liveAvailable": false,
      "expect": "Frozen"
    },
    {
      "frozen": false,
      "live": true,
      "board": false,
      "liveAvailable": false,
      "expect": "Transparent"
    },
    {
      "frozen": true,
      "live": true,
      "board": true,
      "liveAvailable": true,
      "expect": "Board"
    }
  ]
}
```

#### Windows (WPF)

**Touches:** `Drona.Core/Application/BackgroundPolicy.cs`, `Drona.Core/Abstractions/ILiveBackgroundSource.cs`, `Drona.Windows.Interop/Capture/DxgiLiveCapture.cs`, `Drona.Wpf/Composition/LiveBackgroundService.cs`, `Drona.Wpf/Overlay/FrozenBackgroundLayer.cs` (reused), `Drona.Wpf/Toolbar` (snowflake state), `Drona.Wpf/Settings/DrawingView.xaml`, `spikes/live-background/`.

**Implementation plan:**

1. **Spike (gate, time-box about 3 days; record in `docs/DECISIONS.md`).** On the test lab (integrated and discrete GPU), measure these candidates against the acceptance list:
   - **A. Live mirror.** Under the marks, show a continuous copy of the display from DXGI Desktop Duplication (`AcquireNextFrame` loop, capped at 30 fps, only the dirty rectangles copied), with Drona's windows excluded by `WDA_EXCLUDEFROMCAPTURE` for the whole session. **Known conflict:** while the exclusion is on, people watching a Teams, Zoom or Meet share do not see Drona's marks (Spec RW5). Measure exactly what viewers see; if the marks are invisible to viewers, A is rejected for shared screens.
   - **B. A different overlay composition.** Test whether an overlay that is not a WPF layered window (a `WS_EX_NOREDIRECTIONBITMAP` window with a DirectComposition visual) keeps hardware video visible while staying transparent. If it does, no capture is needed at all, but replacing the overlay window type is a large change; record the cost before choosing it.
   - **C. Partial freeze.** Freeze only the rectangles where video is found. Expected to be fragile; try it only if A and B fail.
   - Decision rule: pick the first candidate that passes video, latency, memory and screen-share checks. If **none** passes on Windows, do **not** ship the setting on Windows; write the difference in `docs/PARITY.md` and the macOS app may still ship it.
2. Core: `BackgroundPolicy.Resolve(frozen, live, boardOpen, liveAvailable)` returning `Transparent`, `Frozen`, `Live` or `Board`, tested with `background-policy.json`; add the `liveBackground` setting (default false) to `AppSettings` and the schema.
3. `ILiveBackgroundSource { StartAsync(display, excludeWindows); event FrameReady; Stop(); }` and the Windows implementation of the chosen candidate. For A: one thread per display, `DXGI_ERROR_ACCESS_LOST` recreates the duplication, protected content leaves a black area, frames are copied into a `WriteableBitmap` using dirty rectangles (escalate to a shared D3D surface only if the measurements require it).
4. `LiveBackgroundService` replaces the capture hook of `FrozenBackgroundService` when the policy says `Live`; it reuses `FrozenBackgroundLayer` as the picture surface; the input gate waits for the **first frame** only.
5. Stop and release on leaving Drawing, on display removal, on opening a board on that display, and on any error (then fall back per `C-LIVE-3`).
6. Settings and toolbar: Drawing section switch **Live background (no freeze)** with its note; the Freeze switch stays editable but its description says Live takes priority; snowflake and **Refresh background** disabled with the tooltip while Live is on.
7. Measure and record: CPU and GPU use at 1080p30 and 4K30, memory, ink latency, battery impact on a laptop, behavior with a screen-sharing call. Targets (to validate): added CPU under about 8% and GPU under about 10% at 1080p30; memory under about two display frames; ink latency unchanged.
8. Tests: policy vectors, fallback logic with a fake source, stop-on-leave leak test; tags `C-LIVE-1` to `C-LIVE-4`. Hands-on: browser video, full-screen video, media player, animation, live terminal, video call tile, screen-share viewer.

#### macOS (Swift)

**Status:** partially implemented. The default-off setting, policy, stream lifecycle, application exclusion filter and fallback are wired and covered with fake sources. Real screen streaming, video, screen-share viewer, memory, energy and latency checks remain open; the spike is not accepted.

**Touches:** `DronaCore/.../Application/BackgroundPolicy.swift`, `DronaAnnotator/Platform/LiveCaptureService.swift`, `DronaAnnotator/App/LiveBackgroundService.swift`, `DronaAnnotator/Overlay/FrozenBackgroundView.swift` (reused), `DronaAnnotator/Settings/DrawingView.swift`.

**Implementation plan:**

1. Same policy, vectors, setting and tests as Windows.
2. `LiveCaptureService` uses a ScreenCaptureKit `SCStream` per display with `SCContentFilter(display:excludingWindows:)` (Drona's panels excluded by the filter, so there is **no** screen-share flicker issue on macOS), `minimumFrameInterval` of 1/30 s, a small `queueDepth`, `showsCursor = false`; each frame's `IOSurface` becomes the `contents` of the existing frozen-background layer.
3. Permission and explanation are the ones from Scenario 24; the wording in Design 8.5 also mentions the live view.
4. Check what the system shows during a continuous capture (a Screen Recording indicator in the menu bar on recent macOS versions; verify) and mention it in the Drawing note and App Review notes.
5. Stop on leaving Drawing; release the stream and surfaces; verify memory and energy use in Activity Monitor and Instruments.
6. Hands-on: video in Safari and a media player, full-screen video, Retina and non-Retina, two displays.

**Do not proceed until:** the spike decision is recorded, the chosen approach keeps video visible and unfrozen with unchanged ink latency, the fallback paths work, and (Windows) the effect on a shared screen is documented and accepted.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Scenario 36 · Images on the whiteboard

**ID:** `WBD-2` · **Module:** WBD · **Size:** W: M / M: M · **Builds on:** Scenarios 3, 4, 23, 31, 32, 33, 34

**Status:** product-owner addition after the earlier scope freeze; the freeze now closes after this scenario (section 8). Windows is built; macOS implementation is in progress and its acceptance gates remain open.

**Goal:** While a whiteboard is shown (Scenario 34), the user can add pictures to it (PNG, JPEG, BMP, GIF, TIFF, ICO and SVG files), then **select, move and resize** them, so the board can hold a picture to explain or annotate (Spec 3.17, rules `C-IMG-1` to `C-IMG-6`). Pictures are board objects only; they are never added to the screen layer.

**User flow:** a board is open → toolbar **Add image** (or Settings > Whiteboard > **Add image...**) → pick one or more files → each picture appears centered on the board, selected, and the toolbar's **Move and resize images** mode switches on → drag the picture to move it, drag a corner handle to resize it (the aspect ratio is kept) → switch the mode off, or choose any drawing tool, to draw over it.

**Acceptance (both apps):**

- **Given** a whiteboard is shown, **then** the toolbar has an **Add image** button and a **Move and resize images** toggle, and Settings > Whiteboard has an **Add image...** button (enabled only while a board is open). **Given** no visible board, **then** no picture can be added (`C-IMG-1`).
- **Given** **Add image**, **then** the OS file dialog lists PNG, JPEG, BMP, GIF, TIFF, ICO and SVG files and allows selecting several. A GIF shows its first frame.
- **Given** a valid file, **then** a picture appears **centered on the board's display**, at its natural size but no larger than **60%** of the board's width and height (never enlarged), aspect ratio kept, above the existing board marks (`C-IMG-2`). It is **selected** (outline and four corner handles), the **Move and resize images** mode switches on, and one Undo removes it. Several files are added with a 24 DIP cascade offset, one Undo step per picture.
- **Given** a file that is not an image, is damaged, is larger than **25 MB**, is an SVG with external references, or would be the 21st picture on that board display, **then** nothing is added and the toolbar status shows "Couldn't add the image: {reason}." The app stays responsive (the file is read and decoded off the UI thread).
- **Given** the mode is On, **when** the pointer goes down on a picture, **then** the topmost picture under the pointer is selected; dragging its body **moves** it (at least 24 DIP stay on the board); dragging a **corner handle** **resizes** it with the aspect ratio kept and the opposite corner fixed, with a smallest side of 24 DIP (`C-IMG-3`, `C-IMG-4`). Pointer-down on an empty board clears the selection. Drawing is paused while the mode is On (no marks are made).
- **Given** a move or resize gesture, **then** the picture follows the pointer live and the gesture is **one** Undo step; if the gesture is interrupted (mouse capture lost, mode turned off, board hidden, input suspended) the original rectangle is restored and nothing is recorded.
- **Given** the mode is Off, **then** marks can be drawn over pictures. Choosing any drawing tool, color or the Eraser turns the mode Off; hiding or closing the board turns it Off and clears the selection.
- **Given** the Eraser in **shape** mode, **then** it deletes a whole picture (topmost hit, one Undo step); in **pixel** mode it leaves pictures untouched. **Given** Clear all while the board is shown, **then** pictures are removed with the marks as one Undo step.
- **Given** click-through, Esc, Hide toolbar, Background or an unplugged display, **then** the pictures follow the board: hidden with it, kept in memory while the app runs and shown again when the board returns (`C-IMG-5`). A restart keeps none; nothing is written to disk.
- **Given** Save or Copy screenshot of a board display, **then** the pictures are included at the display's physical resolution (SVG drawn as vectors at that scale); the selection outline and handles are not.
- **Given** the app, **then** it **never reads the clipboard** and has no paste or drag-and-drop entry; it opens only files the user chooses in the dialog. An SVG with a `DOCTYPE`, a script, a `foreignObject`, or any link that is not an internal `#id` or an embedded `data:` image is **rejected**, and no network request is ever made (`C-IMG-6`, `C-PRIV-1`).
- **Given** memory, **then** each picture keeps its original bytes once (at most 25 MB) plus one decoded copy of at most 4096 pixels on the long side, created on the first draw and shared by every use of that picture.
- **Given** `board-images.json`, **then** both apps compute the same placement, move clamp, corner resize and handle hit for every case.

**Vector** (`board-images.json`, excerpt; rectangles are `[x, y, width, height]` in DIP, points `[x, y]`):

```json
{
  "place": [
    {
      "name": "large picture is fitted to 60% and centered",
      "board": [1920, 1080],
      "natural": [4000, 2000],
      "expected": [384, 252, 1152, 576]
    },
    {
      "name": "small picture keeps its natural size",
      "board": [1920, 1080],
      "natural": [200, 100],
      "expected": [860, 490, 200, 100]
    }
  ],
  "move": [
    {
      "name": "stays at least 24 DIP on the board (right)",
      "board": [1920, 1080],
      "rect": [100, 100, 400, 200],
      "delta": [5000, 0],
      "expected": [1896, 100, 400, 200]
    },
    {
      "name": "stays at least 24 DIP on the board (top left)",
      "board": [1920, 1080],
      "rect": [100, 100, 400, 200],
      "delta": [-5000, -5000],
      "expected": [-376, -176, 400, 200]
    }
  ],
  "resize": [
    {
      "name": "bottom right grows, aspect kept",
      "rect": [100, 100, 400, 200],
      "handle": "BottomRight",
      "pointer": [700, 500],
      "expected": [100, 100, 800, 400]
    },
    {
      "name": "top left shrinks, opposite corner fixed",
      "rect": [100, 100, 400, 200],
      "handle": "TopLeft",
      "pointer": [300, 200],
      "expected": [300, 200, 200, 100]
    },
    {
      "name": "smallest side is 24 DIP",
      "rect": [100, 100, 400, 200],
      "handle": "BottomRight",
      "pointer": [50, 50],
      "expected": [100, 100, 48, 24]
    }
  ]
}
```

#### Windows (WPF)

**Touches:** `Drona.Core/Domain/Shapes/ImageShape.cs` (`ImageAsset`, `ImageShape`), `Domain/Geometry` (`ImageGeometry`, `ShapeHitTester`, `ShapeTranslator`, `MoveClamp`), `Domain/History/ReplaceShapeCommand.cs`, `Application/ImageEditController.cs`, `ToolController`, `Drona.Wpf/Rendering` (`ImageAssetCache`, `ShapeRenderer`, `AnnotationCanvas`, a selection layer), `Drona.Wpf/Composition` (`ImageAssetLoader`, `BoardImageService`), `Drona.Wpf/Toolbar` (`ToolbarViewModel`, `ToolbarWindow`, `ToolbarIcons`), `Drona.Wpf/Settings` (`WhiteboardSettingsViewModel`, `SettingsWindow.xaml`), `App.xaml.cs`, `Directory.Packages.props` and `Drona.Wpf.csproj` (one package).

**Implementation plan:**

1. **Package:** `SharpVectors.Wpf` 1.8.6 (BSD-3-Clause, no dependencies, `net10.0-windows`) is the only new package, used **only** to turn an SVG into a WPF `DrawingGroup`. WPF decodes the raster formats natively. The notices generator lists the new license; the banned-package check is unaffected; no network code is added.
2. **Core model:** `ImageAsset(Id, FileName, Kind, Data, Width, Height)` (original bytes and natural size; `Kind` is Raster or Svg) and `ImageShape : Shape` with the asset and `Bounds`. `ShapeHitTester` hits the whole filled rectangle; `ShapeTranslator` and the move code handle it; `ImageShape` uses a style with opacity 1. `ReplaceShapeCommand(store, displayId, before, after)` replaces a shape in place (index kept) and is the one command for a move or resize gesture.
3. **Core geometry (shared vector):** `ImageGeometry.Place` (fit 60%, never enlarge, center), `ClampMove` (keep 24 DIP on the board), `Resize` (corner handle: the opposite corner is fixed; scale = the larger of the two ratios, so the picture follows the pointer's farther axis; smallest side 24 DIP; a pointer that crosses the anchor gives the smallest size) and `HitHandle`. `ImageEditController` owns the selected shape id and the gesture (begin on a body or handle, update, end returns the before and after shapes, cancel returns the original).
4. **Loading, off the UI thread:** `ImageAssetLoader.LoadAsync(path)` checks the size (25 MB), reads the bytes, detects the kind by extension **and** content, reads raster dimensions cheaply (`BitmapFrame` with delayed creation) or validates and parses the SVG. **SVG safety:** an `XmlReader` with `DtdProcessing.Prohibit` and no resolver scans the document first and rejects `DOCTYPE`, `script`, `foreignObject`, and any `href`/`xlink:href` that is not `#id` or a `data:` image; only then is the file given to SharpVectors (`IncludeRuntime = false`, text as geometry).
5. **Rendering:** `ImageAssetCache` (thread-safe, by asset id) creates one frozen `BitmapSource` (decoded with a 4096 px limit on the long side) or one frozen `DrawingGroup` per asset on first use. `ShapeRenderer` gets an `ImageShape` case that draws it into `Bounds`; because the same call is used by the export compositor, screenshots include pictures with no extra code (frozen objects are safe on its STA worker). The pixel eraser skips pictures (`RemainingInk` is empty for them).
6. **Editing UI:** `ToolController.ImageEditing` (a flag with an event, never stored in `settings.json`). The board's `AnnotationCanvas` sends pointer events to `ImageEditController` while it is On, previews by replacing the shape in the store (the same pattern as the pixel eraser) and records **one** `ReplaceShapeCommand` on release; a non-hit-testable selection layer draws the outline and four 10 DIP corner handles (14 DIP hit area). The flag turns Off when a tool or color is chosen, when the board is hidden or closed, and when input is suspended.
7. **Adding:** `BoardImageService.AddAsync(paths)` loads each file, builds the shape with `ImageGeometry.Place` (plus the cascade offset), executes a `CommitShapeCommand` on the board's history, selects the new picture, turns the edit mode On and reports errors as the status message. The toolbar button (shown only while a board is visible) and the Settings button (enabled only while a board is open, closes Settings afterwards) both call it after a `Microsoft.Win32.OpenFileDialog` (multi-select, filter for the supported types).
8. **Toolbar:** **Add image** and a **Move and resize images** toggle appear next to the **Board color** button only while a board is visible; both have tooltips and accessibility names.
9. **Tests:** `board-images.json` runner (`C-IMG-2` to `C-IMG-4`); `ImageEditController` (select topmost, move, resize, cancel); `ReplaceShapeCommand` Undo and Redo; `ShapeHitTester`; `ImageAssetLoader` (valid PNG, JPEG, BMP, GIF, TIFF, ICO, SVG; non-image, damaged, oversize; SVG with `DOCTYPE`, script, `foreignObject`, external `href`); `BoardImageService` (placement, selection, edit mode, undo, image limit, errors); toolbar and Settings buttons (visibility and enable rules); a **pixel rendering test** (picture drawn at its bounds, selection layer hidden in export) and an export test (picture in the board screenshot); eraser behavior; tags `C-IMG-1` to `C-IMG-6`.
10. **Hands-on (open until done):** add each file type on a board on the second display at 150%; drag and corner-resize with the mouse; draw over a picture; Eraser; Undo and Redo; click-through, Esc and reopen; unplug the board's display; save and copy a board screenshot with a picture and paste it elsewhere; a very large JPEG and a heavy SVG for responsiveness and memory.

#### macOS (Swift)

**Status:** in progress. The board image model, editing, asynchronous loaders, SVG safety scan, rendering, toolbar/Settings controls and screenshot integration are implemented and covered by local tests. On this Mac, 39 Core tests passed and the 134-test app suite had two skips and no failures; an unsigned universal Release build contains both architectures. Tests verify decoded assets remain available through undo/redo and are released when no longer referenced; whole-process memory recovery is not measured. Unclipped SVG moves reuse their rendered contents; clipping, resizing and backing-scale changes redraw as needed. The test host logged AppIntents service connection errors. Shared token and Windows contract checks passed, but the Windows parity hash remains stale and was not updated without Windows verification. The SVG scan conservatively rejects some valid CSS and other SVG constructs; native SVG decoding has not been verified on macOS 14. For extreme aspect ratios macOS permits a side larger than 8000 DIP to retain the required 24-DIP minimum, unlike the current Windows limit. Heavy-SVG responsiveness and the physical acceptance checks below remain unverified. These results do not close this scenario or the release gate.

**Touches:** same Core files; `DronaAnnotator/Overlay` (picture layers and a selection layer), `DronaAnnotator/Settings` (Whiteboard section), `DronaAnnotator/Toolbar`, `ExportService`.

**Implementation plan:**

1. Same model, geometry, vector (`board-images.json`) and tests.
2. Raster files through ImageIO (`CGImageSourceCreateThumbnailAtIndex` with `kCGImageSourceThumbnailMaxPixelSize` = 4096); SVG through `NSImage` (verify SVG support on macOS 14, the minimum OS; if it is not enough, record SVG as a platform difference in `docs/PARITY.md`). Apply the same SVG safety scan before decoding.
3. Each picture is a `CALayer` under the board's mark layers in list order; selection outline and four handles are a non-hit-testable layer; `NSOpenPanel` with allowed content types and multiple selection.
4. Same limits, messages, edit mode and Undo behavior; no clipboard reads, no drag and drop.
5. Hands-on: Retina and non-Retina displays, large files, Spaces.

**Do not proceed until:** `board-images.json` passes, a picture can be added, selected, moved, resized, erased and undone, and pictures appear in a board screenshot at full resolution.

**Done when:** every acceptance item above passes and the Definition of Done in section 1.3 is ticked.

---

### Final release gate for the feature-complete version (after Scenario 36)

Scenario 28 produces v1.0 from Scenarios 1 to 27. Scenarios 29 to 36 are the **last** feature scenarios (Spec 1.5). When Scenario 36 is done, in each app:

1. Re-run the Scenario 27 checklist (hardening, accessibility, 30-minute soak) with every new setting both **Off** and **On**.
2. Confirm the memory and CPU budgets of Spec 5.8 or 6.8, including the new rows for the live background, the whiteboard and whiteboard images.
3. Update `docs/PARITY.md` (and, in Phase 1, let `parity-guard.py` list the shared changes in `docs/PARITY-PENDING.md`).
4. Cut the release again with the Scenario 28 workflow. After this release there is **no further feature work**; only bug fixes, store requirements and OS-compatibility updates.

---

## 4. Verification Plan and Test Lab

**Why this section exists.** Overlay apps are hard to verify with synthetic input. Clicks sent by `SendInput` (Windows) or synthetic events (macOS) can silently fail to register in automated or sandboxed setups (integrity-level rules, focus rules, sandboxing), so a green automated run can say nothing about click-through, hit-testing, cross-monitor drag or hotkey scoping. Those must be checked by a person on real hardware, and that takes real time.

**Rules**

1. A scenario in the table below is **not done** without a **hands-on record**: `docs/qa/records/<scenario>-<os>-<date>.md` with the machine, OS build, monitors and scaling, what was done, the result, and (for visual items) a short screen recording or photo.
2. Do **not** use synthetic clicks or keystrokes as proof of acceptance. They may help during development only.
3. Use **diagnostic evidence** next to the human check: the local log and self-checks (geometry, registration counts, mode transitions) show what the app believed; the human confirms what really happened.
4. Keep the automatable parts automated (contract vectors, view models, coordinators, parsing). Keep OS-behavior parts manual.
5. **Time:** the sizes in the index are build time. Add about **25%** for the hands-on verification of the scenarios below.

**Test lab (minimum)**

| OS      | Hardware and setup                                                                                                                                                                                                                                                                                                                     |
| ------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Windows | A laptop plus **two** external monitors so you can set 100% + 150% and 125% + 175% scaling, and one monitor in portrait; an integrated-GPU and a discrete-GPU machine (or switchable graphics); Windows 10 and Windows 11 virtual machines for clean installs; Teams, Zoom and Meet, plus a **second device** to watch a shared screen |
| macOS   | An Apple Silicon Mac (ideally with a notch) plus an external display, ideally non-Retina; an Intel Mac or a TestFlight tester on one; a clean user account; a second device to watch a shared screen                                                                                                                                   |

**Scenarios that need hands-on verification**

| Scenario  | What a human must check                                                                                                                                                                                                     | Hardware                                           |
| --------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------- |
| 2 OVL-0   | Click-through on every monitor; coverage; toggling; hotkey from another app; Windows screen-share flicker; macOS Spaces, full-screen apps, first click, TestFlight                                                          | Full lab                                           |
| 7 DSP-1   | Id stability after re-plugging                                                                                                                                                                                              | 2+ monitors                                        |
| 8 OVL-1   | Exact bounds and pointer alignment                                                                                                                                                                                          | Mixed scaling                                      |
| 10 TBR-1  | Toolbar clickable in click-through; drag across monitors                                                                                                                                                                    | 2 monitors                                         |
| 12 OVL-2  | Layer order after taskbar, Start menu, Space changes; text-edit focus                                                                                                                                                       | 2+ monitors                                        |
| 14 KEY-2  | Hotkeys in other apps; scoping; no leaked registrations                                                                                                                                                                     | Another app with text input                        |
| 15 TBR-3  | Layout and collapse look                                                                                                                                                                                                    | Any                                                |
| 19 SET-3  | Keyboard-only pass                                                                                                                                                                                                          | Any                                                |
| 22 TRY-2  | Tray or status icon, Alt+Tab or Cmd+Tab, second launch                                                                                                                                                                      | Any                                                |
| 24 CAP-2  | Capture content, timing, screen-share flicker                                                                                                                                                                               | GPUs, call setup                                   |
| 25 CAP-3  | Video freeze, user impression of the freeze, memory release                                                                                                                                                                 | Video apps                                         |
| 26 DSP-2  | Plug and unplug cycles                                                                                                                                                                                                      | Real monitors                                      |
| 27 QA-1   | The whole checklist                                                                                                                                                                                                         | Full lab                                           |
| 28 PKG-1  | Clean-machine installs                                                                                                                                                                                                      | VMs, clean Macs                                    |
| 29 SET-5  | Sign-out and sign-in start in Background; disable in the OS startup settings and reopen Settings; uninstall leaves no entry                                                                                                 | Windows 10 and 11 (packaged and unpackaged); a Mac |
| 30 TBR-5  | Four swatches; native dialog on double-click; confirm/cancel, focus, shortcuts and restart on mixed-scaling displays                                                                                                        | 2 monitors                                         |
| 31 SEL-1  | Eraser right-click modes/checks; topmost shape deletion; continuous transparent pixel trails; Undo/Redo; Off-setting shortcut scopes and exports                                                                            | 2 monitors, another app with text input            |
| 32 CORE-4 | Undo with the pointer on each display; toolbar buttons from each display; unplug and replug                                                                                                                                 | 2 monitors                                         |
| 33 CAP-4  | Paste into at least three apps; clipboard locked by another app                                                                                                                                                             | Any                                                |
| 34 WBD-1  | Open from Settings on each display; the toolbar follows; Done and resume; Esc and reopen; change the board color (Settings and toolbar); unplug the board's display; screenshot of a board                                  | 2+ monitors, mixed scaling                         |
| 35 CAP-5  | Video visible and not frozen; marks visible to a screen-share viewer (Windows); ink latency; energy use                                                                                                                     | GPUs, call setup, video apps                       |
| 36 WBD-2  | Add each picture type on a board; drag and corner-resize with the mouse; draw over a picture; Eraser; Undo; hide and reopen; unplug the board's display; board screenshot with a picture; a very large JPEG and a heavy SVG | 2+ monitors, mixed scaling                         |

---

## 5. Effort Summary and Scope Options

**Planning guess (one developer, build time only, from the index sizes: S = 2, M = 5.5, L = 7.5, XL = 15 days).**

| App           | Scenario sizes        | Dev-days      | With about 25% hands-on verification |
| ------------- | --------------------- | ------------- | ------------------------------------ |
| Windows (WPF) | 5 S, 20 M, 11 L       | about 203     | about 253                            |
| macOS (Swift) | 13 S, 13 M, 9 L, 1 XL | about 180     | about 225                            |
| **Both**      |                       | **about 383** | **about 478**                        |

At a part-time pace this is long (for example, 478 days is about 3,800 hours). The numbers are rough (plus or minus 50%) and are meant for deciding scope, not for a schedule.

**Rules to keep the cost down**

- **Port, do not redesign.** The macOS app follows the finished Windows app, the contract and `docs/PARITY.md`. No new behavior is invented in Phase 2.
- **Go or no-go after Windows v1.0.** Re-estimate the macOS work from the **real** Windows velocity before committing to Phase 2.
- **Every contract change costs twice.** Add behavior only when the product needs it.

**Scope options for the product owner** (each reduces work in **both** apps; none is decided). Scenarios 29 to 36 are the final feature set and are **not** offered as options.

| Option                                                                | Scenarios  | Saves (dev-days, W + M) | Cost to the product                            |
| --------------------------------------------------------------------- | ---------- | ----------------------- | ---------------------------------------------- |
| Ship horizontal toolbar only; defer vertical layout and idle collapse | 15         | about 11                | Less flexible placement                        |
| Defer the cursor indicator                                            | 16         | about 4                 | Users check the toolbar to see the active tool |
| Ship one theme (System only) first                                    | 18         | about 4                 | No forced Light or Dark                        |
| Ship default shortcuts only; defer the shortcut editor                | part of 19 | about 8                 | No remapping                                   |
| Defer monitor hot-plug (ask the user to restart on display changes)   | 26         | about 8                 | Contradicts decision D6                        |
| Drop PNG export, keep capture for the frozen background               | part of 23 | about 6                 | No screenshot feature                          |

---

## 6. Risk Checkpoints

| When                                                                                                          | Question                                                                                                                                                                                                    | If the answer is no                                                                                                                                                                           |
| ------------------------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| End of **Scenario 2** (Windows)                                                                               | Is one of the two WPF overlay approaches both click-through-capable and smooth, within the memory budget? And does capture exclusion during a Teams, Zoom or Meet share show an acceptable (or no) flicker? | Stop. Record the decision. Consider a plain Win32/Direct2D overlay window; change the exclusion rule or the freeze design                                                                     |
| End of **Phase 0** (macOS Scenario 2, done first once Mac dev access exists, currently planned for next year) | Does the overlay cover the menu bar and Dock, does the sandboxed build run offline, did **App Review** approve it, and do the hotkey fallbacks work?                                                        | Adjust levels and ordering; adjust entitlements; answer the reviewer; if the store is blocked, decide the Mac plan (notarized download, or dropping the capture feature) before more Mac work |
| **Any time**                                                                                                  | Does Apple restrict or deprecate the Carbon hot-key API, or does review reject it?                                                                                                                          | Switch to the fallbacks in Spec 6.4.5 (key events while drawing; status-item access; Accessibility build for direct distribution)                                                             |
| End of **Scenario 6**                                                                                         | Does drawing feel immediate, and does the 2,000-shape redraw stay responsive?                                                                                                                               | Reduce redraw area, cache more, profile                                                                                                                                                       |
| End of **Scenario 24**                                                                                        | Is capture fast, and is any flicker during screen sharing (Windows) acceptable?                                                                                                                             | Use the opacity fallback or capture before showing the overlay                                                                                                                                |
| End of **Scenario 27**                                                                                        | Is memory within budget, and is parity explained?                                                                                                                                                           | Optimize first; do not release                                                                                                                                                                |
| End of **Scenario 28** (Windows v1.0)                                                                         | Using the real Windows velocity, is the macOS plan still affordable?                                                                                                                                        | Re-scope with the options in section 5, or pause Phase 2                                                                                                                                      |
| End of **Scenario 35** (Windows, final feature set)                                                           | Did the live-background spike pass on Windows: video stays visible and unfrozen, ink latency unchanged, and the marks are still visible to people watching a Teams, Zoom or Meet share?                     | Do not ship the Live background setting on Windows; record the platform difference in `docs/PARITY.md`; the macOS app may still ship it                                                       |

---

## 7. Module Cross-Reference

The scenarios above are in build order. This table groups them by module.

| Module | What it covers                              | Scenarios (number, ID)                                     |
| ------ | ------------------------------------------- | ---------------------------------------------------------- |
| SOL    | Repository, tooling, CI, parity kit         | 1 (SOL-1)                                                  |
| CORE   | Domain and application logic                | 3 (CORE-1), 4 (CORE-2), 9 (CORE-3), 32 (CORE-4)            |
| RND    | Rendering and drawing tools                 | 5 (RND-1), 6 (RND-2)                                       |
| TBR    | Toolbar and panels                          | 10 (TBR-1), 11 (TBR-2), 15 (TBR-3), 16 (TBR-4), 30 (TBR-5) |
| SEL    | Eraser: whole shapes and pixel cutouts      | 31 (SEL-1, compatibility ID)                               |
| WBD    | Whiteboard                                  | 34 (WBD-1), 36 (WBD-2)                                     |
| OVL    | Overlay windows                             | 2 (OVL-0), 8 (OVL-1), 12 (OVL-2)                           |
| DSP    | Display management                          | 7 (DSP-1), 26 (DSP-2)                                      |
| KEY    | Hotkeys and shortcuts                       | 13 (KEY-1), 14 (KEY-2)                                     |
| TRY    | Tray, background mode, Quick Annotate       | 21 (TRY-1), 22 (TRY-2)                                     |
| CAP    | Capture, frozen and live background, export | 23 (CAP-1), 24 (CAP-2), 25 (CAP-3), 33 (CAP-4), 35 (CAP-5) |
| SET    | Settings, themes, persistence, dialogs      | 17 (SET-1), 18 (SET-2), 19 (SET-3), 20 (SET-4), 29 (SET-5) |
| QA     | Quality and hardening                       | 27 (QA-1)                                                  |
| PKG    | Packaging and distribution                  | 28 (PKG-1)                                                 |

---

## 8. Scope Freeze

The former backlog is closed. Seven items were accepted and became Scenarios 29 to 35; on 2026-10-13 the product owner added an eighth, **Scenario 36 (Images on the whiteboard)**, so the freeze now closes after Scenario 36. Every other backlog item was removed and is not planned.

| Scenario  | Feature                                       | Form in the app                                    |
| --------- | --------------------------------------------- | -------------------------------------------------- |
| 29 SET-5  | Launch at login                               | Switch in Settings > General (default Off)         |
| 30 TBR-5  | Four-color palette and custom color dialog    | Double-click any of four swatches                  |
| 31 SEL-1  | Eraser: shape and pixel modes                 | Drawing setting (Off); E; right-click modes        |
| 32 CORE-4 | Per-display undo                              | Setting in Settings > Drawing (default Off)        |
| 33 CAP-4  | Copy screenshot to the clipboard              | Toolbar button                                     |
| 34 WBD-1  | Whiteboard mode                               | Settings > Whiteboard (display, Open board, color) |
| 35 CAP-5  | Live background drawing without a full freeze | Setting in Settings > Drawing (default Off)        |
| 36 WBD-2  | Images on the whiteboard                      | Toolbar and Settings > Whiteboard (Add image)      |

**Once Scenario 36 is done, there is no further feature development.** After the final release gate, work is limited to bug fixes, store and OS-compatibility requirements, and security updates. A new feature request needs a new product decision and a new roadmap version.

---

## 9. Revision History

**2026-10-13 Scenario 36 added:** **Images on the whiteboard** (`WBD-2`): on a shown whiteboard the user can add PNG, JPEG, BMP, GIF, TIFF, ICO and SVG pictures (toolbar **Add image** and Settings > Whiteboard > **Add image...**), then select, move and resize them (corner handles, aspect kept, one Undo step per gesture), erase them with the Eraser, and include them in board screenshots. Pictures live only in memory, nothing is read from the clipboard, and unsafe SVG is rejected. This is a product-owner addition after the earlier freeze: the feature set is now Scenarios 29 to 36 and the freeze (Spec 1.5, section 8), the final release gate, the effort table and the module table were updated. One new package (`SharpVectors.Wpf`, BSD-3-Clause) is needed for SVG on Windows. Rules `C-IMG-1` to `C-IMG-6` and the vector `board-images.json` are new. The section was written before the implementation; macOS stays deferred.

**2026-10-13 Scenario 34 override:** the whiteboard is opened from a **Settings > Whiteboard** section (display dropdown, **Open board**, **Close board**) instead of a toolbar button with a chooser panel, the toolbar follows the board to its display, and the **board color is configurable** (native color dialog, presets, and a toolbar **Board color** button while a board is shown; stored as `boardColor`). Rules `C-WB-1` to `C-WB-6` are unchanged. The Scenario 34 Windows section now describes what was built and how it differs from the original plan; Spec 3.5, 3.10, 3.11 and 3.15 were updated to match. macOS stays a deferred port plan. Automated checks only; the hands-on checks on several monitors are still open.

**2026-10-13 scenario revisions:** Scenario 30 is **Four-color palette and custom color dialog**: four fixed swatches and a native dialog on double-click, replacing the ninth-cell/custom-panel plan. Scenario 31 is **Eraser: shape and pixel modes (setting)**: `E`, an exclusive checked right-click menu, whole-shape deletion and transparent 20-DIP pixel erasing with Undo, replacing Select/move/delete UI. Windows sections describe implemented behavior and remaining verification gaps; Mac sections are revised deferred port plans. Related index, verification, module, scope and dependent-scenario references updated. Existing IDs retained; this documentation change does not certify incomplete acceptance or implement Mac code.

**2026-10-13 macOS plan update (Scenarios 30 and 31):** the macOS (Swift) plans were refined and mirrored into `DRONA_ANNOTATOR_TECH_SPEC.md` v0.3 (sections 3.2, 3.2a, 3.14, 6.4.13, 6.4.14). Scenario 30: added the `Hsv` port so the `hsvRoundTrip` vector passes, `clickCount == 2` and `acceptsFirstMouse` details for the swatch control, idempotent `present`, accessory-app panel setup (`hidesOnDeactivate = false`, `canJoinAllSpaces`, dialog level, activation), counted hotkey-suspension tokens, and lifecycle sketches. Scenario 31: `E` is `kVK_ANSI_E`, the pixel-gesture command is recorded as already applied, and the mask approach is now a two-candidate spike (vector `CAShapeLayer` mask preferred; bitmap mask as fallback) because screen-sized bitmap masks conflict with decision D14 and the macOS memory budget. Contract rules `C-COL-4` to `C-COL-6` are new and `C-ERA-1` to `C-ERA-8` replace `C-SEL-1` to `C-SEL-5`. No Mac code exists or was run.

**v0.7 (Native)**: Backlog closed. Seven backlog items added as Scenarios 29 to 35 (Launch at login; Custom color picker; Select, move and delete a shape as a setting; Per-display undo as a setting; Copy screenshot to the clipboard; Whiteboard mode with a display chooser; Live background drawing as a setting with a research spike). Remaining backlog items removed. Section 8 is now a scope freeze; no further features after Scenario 35. Phase 1 now covers Scenarios 1 to 35; the Scenario 28 release workflow is run again after Scenario 35 (final release gate). Section 4, 5, 6 and 7 updated. Effort recalculated.

**v0.6 (Native)**: PO decisions recorded. Phase 0 is kept but delayed to next year (no Apple Developer account yet) — it still runs before any other macOS scenario, but Windows work no longer waits on it. Frozen background stays On by default. No scope cuts accepted; full scope stays in. CI parity guards (Scenario 1) confirmed as specified, unchanged.

**v0.5 (Native)**: Added in response to developer risk review: Phase 0 (macOS feasibility spike with App Review submission before heavy Windows work); automated parity guards (vector hash pinning, phase file, contract rule IDs and coverage check) in Scenario 1; hotkey contingency (Scenario 2 macOS block, Spec 6.4.5); early Windows screen-share validation of capture exclusion and the "exclude only when marks exist" rule (Scenarios 2 and 24); local diagnostics log, self-checks and Export diagnostics (Scenarios 1 and 20); Verification Plan and Test Lab with hands-on records (section 4); effort summary and scope options (section 5); the frozen background is now a setting with a toolbar toggle, Refresh and a first-use hint (Scenarios 10, 13, 17, 19, 25).

**v0.4 (Native)**: Rewritten for two native apps: Windows in C# + WPF and macOS in Swift (AppKit and SwiftUI). Every scenario now has a shared goal and shared acceptance criteria, plus a separate Windows (WPF) block and a macOS (Swift) block. Added the shared parity kit (test vectors, schema, design tokens) and scenario 1 steps to create it. The Avalonia-specific steps, the native Objective-C shim and the macOS swizzles are removed (not needed with native Swift). Scenarios 1 to 28 follow the former Windows scenarios 1 to 28; the former macOS scenarios 29 to 38 are now the macOS (Swift) blocks inside those same 28 scenarios, so each scenario is implemented twice, in separate phases.

**v0.3**: Rewritten as one numbered list of scenarios in build order (C# + Avalonia plan).

**v0.2**: Added an implementation plan to every scenario.

**v0.1**: First version (module-wise, C# + Avalonia).

---

_End of document._
