# Drona Annotator: Implementation Roadmap (Native Edition)

### Scenario-by-scenario build plan: Windows in C# + WPF, macOS in Swift

Version 0.5 (Native) · Draft · October 2026
Companion to `DRONA_ANNOTATOR_TECH_SPEC.md` (called **Spec** below). References like "Spec 5.4.3" point to its sections.

---

## 1. How to Use This Roadmap

1. **Do the scenarios in number order.** Scenario N builds only on scenarios with a smaller number.
2. **Two apps, one contract.** Drona Annotator is two separate native apps (Windows: C# + WPF; macOS: Swift). They share no source code; they share the **behavior contract** (Spec section 3) and the **parity kit** (`shared/`: JSON test vectors, settings schema, design tokens).
3. **Every scenario has the same shape:** a shared **Goal** and shared **Acceptance** criteria (both apps must pass them), then a **Windows (WPF)** block and a **macOS (Swift)** block, each with its own folders, implementation plan and checks.
4. **Three phases:**
   - **Phase 0: macOS feasibility (first macOS work, scheduled for next year).** Do the small macOS part of Scenario 1 and the **macOS (Swift)** block of **Scenario 2**, including the **App Review submission**, before any other macOS scenario. It is delayed to next year because it needs a Mac and an Apple Developer Program membership, neither of which exist yet. Windows work proceeds now and is not blocked by it; once Mac access exists, Phase 0 runs before Scenario 3 onward for macOS, and the Mac plan is decided from its result.
   - **Phase 1: Windows.** Do only the **Windows (WPF)** block of Scenarios 1 to 28. Skip the macOS blocks.
   - **Phase 2: macOS (next year).** Do the **macOS (Swift)** block of Scenario 1 (the remaining steps) and of Scenarios 3 to 28, in the same order (Scenario 2 was done in Phase 0). Use the finished Windows app, `docs/PARITY.md` and `docs/PARITY-PENDING.md` as the reference for behavior.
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
- [ ] For scenarios listed in section 4 (Verification Plan): a **hands-on record** exists in `docs/qa/records/` (machine, OS build, monitors, steps, result). Synthetic clicks or keystrokes are not accepted as proof.

### 1.4 Working agreements

- **One scenario = one branch = one pull request per platform.** Name branches `win-<id>` and `mac-<id>` (for example `win-ovl-1-overlay-per-display`).
- **Follow the numbered steps in order** and commit after each step so a failed step is easy to undo.
- **Write the tests named in the plan before or with the code.**
- **Code samples are sketches.** They show the shape of the solution and the traps to avoid. Verify API names against the SDK and library versions you pin.
- **If a step turns out wrong, change the plan** in the same pull request, so the roadmap stays true.
- **Each pull request** lists: scenario ID, which acceptance items were checked and how, memory and CPU numbers if relevant, and any parity difference recorded.
- **Windows work is done on Windows, macOS work on a Mac.**

---

## 2. Scenario Index

| #   | ID     | Scenario                                          | Builds on (#)  | Size W | Size M | Gate |
| --- | ------ | ------------------------------------------------- | -------------- | ------ | ------ | ---- |
| 1   | SOL-1  | Repository, projects, CI, parity kit              | none           | M      | S      |      |
| 2   | OVL-0  | Spike: transparent click-through overlay          | 1              | M      | L      | Yes  |
| 3   | CORE-1 | Domain: shapes, style, geometry                   | 1              | M      | M      |      |
| 4   | CORE-2 | History and global undo                           | 3              | M      | M      |      |
| 5   | RND-1  | Canvas with committed and live layers, Arrow tool | 2, 3           | L      | L      |      |
| 6   | RND-2  | All five tools, group opacity, smoothing, text    | 5              | L      | L      |      |
| 7   | DSP-1  | Display service                                   | 1              | M      | M      |      |
| 8   | OVL-1  | Overlay per display, exact bounds                 | 5, 7           | L      | M      |      |
| 9   | CORE-3 | Mode controller and state machine                 | 4              | M      | S      |      |
| 10  | TBR-1  | Toolbar window: tools, colors, actions            | 6, 8, 9        | L      | L      |      |
| 11  | TBR-2  | Style controls                                    | 10             | M      | S      |      |
| 12  | OVL-2  | Click-through integration and layer order         | 9, 10          | M      | M      |      |
| 13  | KEY-1  | Shortcut model, defaults, validation, scopes      | 3              | M      | S      |      |
| 14  | KEY-2  | Global hotkey service with scoped registration    | 9, 13          | M      | M      |      |
| 15  | TBR-3  | Vertical layout and idle collapse                 | 10, 11         | M      | M      |      |
| 16  | TBR-4  | Active tool cursor indicator                      | 6, 13          | S      | S      |      |
| 17  | SET-1  | Persistence                                       | 10, 13         | M      | S      |      |
| 18  | SET-2  | Themes: System, Light, Dark                       | 10             | S      | S      |      |
| 19  | SET-3  | Settings dialog and shortcut editor               | 13, 14, 17, 18 | L      | L      |      |
| 20  | SET-4  | About dialog                                      | 19             | S      | S      |      |
| 21  | TRY-1  | Background mode and Quick Annotate logic          | 9, 13          | M      | S      |      |
| 22  | TRY-2  | Tray / status item and single instance            | 21             | M      | M      |      |
| 23  | CAP-1  | Capture abstraction and export compositor         | 6              | M      | M      |      |
| 24  | CAP-2  | Screen capture implementation and permission      | 23, 8          | L      | L      |      |
| 25  | CAP-3  | Frozen background while drawing                   | 9, 24          | M      | M      |      |
| 26  | DSP-2  | Monitor hot-plug                                  | 8, 10          | M      | S      |      |
| 27  | QA-1   | Hardening, accessibility, soak                    | 1 to 26        | L      | L      |      |
| 28  | PKG-1  | Packaging, signing, release                       | 27             | L      | XL     |      |

Scenario 2's macOS block is done first, in Phase 0, once a Mac and an Apple Developer Program membership exist (currently planned for next year); every other macOS block follows it in Phase 2.

**Phase 0 exit (macOS feasibility):** the sandboxed spike has run from TestFlight, the App Review result is recorded in `docs/DECISIONS.md`, and the Mac distribution plan (store or notarized download) is decided.
**Phase 1 exit (Windows):** Windows v1.0 published (Scenario 28), the Windows checklist archived, `docs/PARITY.md` has the Windows baseline.
**Phase 2 exit (macOS):** macOS v1.0 live on the Mac App Store and the parity table has no unexplained difference.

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

```csharp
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

```csharp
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

```csharp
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

```csharp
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

```csharp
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

```csharp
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

```csharp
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

```csharp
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

```csharp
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

| Scenario | What a human must check                                                                                                                                            | Hardware                    |
| -------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------ | --------------------------- |
| 2 OVL-0  | Click-through on every monitor; coverage; toggling; hotkey from another app; Windows screen-share flicker; macOS Spaces, full-screen apps, first click, TestFlight | Full lab                    |
| 7 DSP-1  | Id stability after re-plugging                                                                                                                                     | 2+ monitors                 |
| 8 OVL-1  | Exact bounds and pointer alignment                                                                                                                                 | Mixed scaling               |
| 10 TBR-1 | Toolbar clickable in click-through; drag across monitors                                                                                                           | 2 monitors                  |
| 12 OVL-2 | Layer order after taskbar, Start menu, Space changes; text-edit focus                                                                                              | 2+ monitors                 |
| 14 KEY-2 | Hotkeys in other apps; scoping; no leaked registrations                                                                                                            | Another app with text input |
| 15 TBR-3 | Layout and collapse look                                                                                                                                           | Any                         |
| 19 SET-3 | Keyboard-only pass                                                                                                                                                 | Any                         |
| 22 TRY-2 | Tray or status icon, Alt+Tab or Cmd+Tab, second launch                                                                                                             | Any                         |
| 24 CAP-2 | Capture content, timing, screen-share flicker                                                                                                                      | GPUs, call setup            |
| 25 CAP-3 | Video freeze, user impression of the freeze, memory release                                                                                                        | Video apps                  |
| 26 DSP-2 | Plug and unplug cycles                                                                                                                                             | Real monitors               |
| 27 QA-1  | The whole checklist                                                                                                                                                | Full lab                    |
| 28 PKG-1 | Clean-machine installs                                                                                                                                             | VMs, clean Macs             |

---

## 5. Effort Summary and Scope Options

**Planning guess (one developer, build time only, from the index sizes: S = 2, M = 5.5, L = 7.5, XL = 15 days).**

| App           | Scenario sizes        | Dev-days      | With about 25% hands-on verification |
| ------------- | --------------------- | ------------- | ------------------------------------ |
| Windows (WPF) | 3 S, 17 M, 8 L        | about 160     | about 200                            |
| macOS (Swift) | 10 S, 10 M, 7 L, 1 XL | about 143     | about 180                            |
| **Both**      |                       | **about 300** | **about 380**                        |

At a part-time pace this is long (for example, 380 days is about 3,000 hours). The numbers are rough (plus or minus 50%) and are meant for deciding scope, not for a schedule.

**Rules to keep the cost down**

- **Port, do not redesign.** The macOS app follows the finished Windows app, the contract and `docs/PARITY.md`. No new behavior is invented in Phase 2.
- **Go or no-go after Windows v1.0.** Re-estimate the macOS work from the **real** Windows velocity before committing to Phase 2.
- **Every contract change costs twice.** Add behavior only when the product needs it.

**Scope options for the product owner** (each reduces work in **both** apps; none is decided)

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

---

## 7. Module Cross-Reference

The scenarios above are in build order. This table groups them by module.

| Module | What it covers                         | Scenarios (number, ID)                         |
| ------ | -------------------------------------- | ---------------------------------------------- |
| SOL    | Repository, tooling, CI, parity kit    | 1 (SOL-1)                                      |
| CORE   | Domain and application logic           | 3 (CORE-1), 4 (CORE-2), 9 (CORE-3)             |
| RND    | Rendering and drawing tools            | 5 (RND-1), 6 (RND-2)                           |
| TBR    | Toolbar and panels                     | 10 (TBR-1), 11 (TBR-2), 15 (TBR-3), 16 (TBR-4) |
| OVL    | Overlay windows                        | 2 (OVL-0), 8 (OVL-1), 12 (OVL-2)               |
| DSP    | Display management                     | 7 (DSP-1), 26 (DSP-2)                          |
| KEY    | Hotkeys and shortcuts                  | 13 (KEY-1), 14 (KEY-2)                         |
| TRY    | Tray, background mode, Quick Annotate  | 21 (TRY-1), 22 (TRY-2)                         |
| CAP    | Capture, frozen background, export     | 23 (CAP-1), 24 (CAP-2), 25 (CAP-3)             |
| SET    | Settings, themes, persistence, dialogs | 17 (SET-1), 18 (SET-2), 19 (SET-3), 20 (SET-4) |
| QA     | Quality and hardening                  | 27 (QA-1)                                      |
| PKG    | Packaging and distribution             | 28 (PKG-1)                                     |

---

## 8. Backlog (after v1.0 on both platforms)

| ID    | Item                                          | Notes                                                                                             |
| ----- | --------------------------------------------- | ------------------------------------------------------------------------------------------------- |
| BL-1  | Launch at login                               | Windows startup task; macOS `SMAppService`                                                        |
| BL-2  | Custom color picker                           | Model has room for it                                                                             |
| BL-3  | Stylus pressure and tilt                      | Per-OS pen input                                                                                  |
| BL-4  | Select, move and delete a shape               | Adds hit-testing                                                                                  |
| BL-5  | Per-display undo as a setting                 | Small change in the undo coordinator of each app                                                  |
| BL-6  | Copy screenshot to the clipboard              | Both compositors already exist                                                                    |
| BL-7  | Import and export shortcut settings           | JSON file; the schema already exists                                                              |
| BL-8  | Localization                                  | Resource files in both apps                                                                       |
| BL-9  | Whiteboard mode                               | A blank background instead of the screen                                                          |
| BL-10 | Hotkey contingency implementation (macOS)     | Only if triggered: key events while drawing, status-item access, Accessibility build (Spec 6.4.5) |
| BL-11 | Live-background drawing without a full freeze | Research partial or smarter freezing if the full freeze annoys users                              |

---

## 9. Revision History

**v0.6 (Native)**: PO decisions recorded. Phase 0 is kept but delayed to next year (no Apple Developer account yet) — it still runs before any other macOS scenario, but Windows work no longer waits on it. Frozen background stays On by default. No scope cuts accepted; full scope stays in. CI parity guards (Scenario 1) confirmed as specified, unchanged.

**v0.5 (Native)**: Added in response to developer risk review: Phase 0 (macOS feasibility spike with App Review submission before heavy Windows work); automated parity guards (vector hash pinning, phase file, contract rule IDs and coverage check) in Scenario 1; hotkey contingency (Scenario 2 macOS block, Spec 6.4.5); early Windows screen-share validation of capture exclusion and the "exclude only when marks exist" rule (Scenarios 2 and 24); local diagnostics log, self-checks and Export diagnostics (Scenarios 1 and 20); Verification Plan and Test Lab with hands-on records (section 4); effort summary and scope options (section 5); the frozen background is now a setting with a toolbar toggle, Refresh and a first-use hint (Scenarios 10, 13, 17, 19, 25).

**v0.4 (Native)**: Rewritten for two native apps: Windows in C# + WPF and macOS in Swift (AppKit and SwiftUI). Every scenario now has a shared goal and shared acceptance criteria, plus a separate Windows (WPF) block and a macOS (Swift) block. Added the shared parity kit (test vectors, schema, design tokens) and scenario 1 steps to create it. The Avalonia-specific steps, the native Objective-C shim and the macOS swizzles are removed (not needed with native Swift). Scenarios 1 to 28 follow the former Windows scenarios 1 to 28; the former macOS scenarios 29 to 38 are now the macOS (Swift) blocks inside those same 28 scenarios, so each scenario is implemented twice, in separate phases.

**v0.3**: Rewritten as one numbered list of scenarios in build order (C# + Avalonia plan).

**v0.2**: Added an implementation plan to every scenario.

**v0.1**: First version (module-wise, C# + Avalonia).

---

_End of document._
