# Drona Annotator (Native, Windows)

Always-on-top desktop annotation overlay. The Windows app uses C# + WPF. A macOS project foundation is being prepared for the Phase 0 feasibility spike; it is not yet a functional annotator (see [the roadmap](docs/DRONA_ANNOTATOR_ROADMAP.md)).

- [Technical specification](docs/DRONA_ANNOTATOR_TECH_SPEC.md) - behavior contract and architecture
- [Roadmap](docs/DRONA_ANNOTATOR_ROADMAP.md) - the 36-scenario build plan
- [Design specification](docs/DRONA_ANNOTATOR_DESIGN.md) - UI design
- `shared/` - the parity kit (test vectors, schemas, design tokens) read by the app's own tests
- `windows/` - the Windows app (C# + WPF)
- `macos/` - the macOS project foundation (Swift + AppKit)
- `docs/` - decisions, parity tracking, QA records

## Background and Quick Annotate

The app starts in Background mode with the toolbar hidden and annotation input off. It stays running in the tray until Quit is selected.

Only one instance runs in each Windows session. Launching Drona again shows the existing instance's toolbar and exits the new launch. If Settings/About is already open, it is brought forward instead.

- Left-click the tray icon or choose **Quick Annotate** to draw with the last selected tool and style without showing the toolbar.
- Left-click again, choose **Quick Annotate** again, or press **Esc** to return to Background.
- Choose **Show Toolbar** from the tray menu for the full controls. Hiding a toolbar opened from Quick Annotate returns to toolbar-free drawing.
- The tray menu also provides **Settings**, **About**, and **Quit**. A Quick Annotate shortcut can be assigned in Settings; it is unassigned by default.

The tray icon follows the Windows taskbar appearance and marks active Quick Annotate mode. On Windows 11, a one-time hint explains how to move the icon out of the overflow area; that preference is remembered.

## Settings and About

Open Settings from the toolbar gear or tray menu. Settings includes Shortcuts, Appearance, Layout, Drawing, and About. Toolbar controls and annotation input on every display are disabled while Settings/About is open and restored when it closes. Existing annotations remain visible; unfinished strokes and text entries are cancelled when the dialog opens.

Light is the default theme for new settings; Light, Dark, and System can be selected in Appearance. Existing saved choices are preserved.

Enable **Eraser tool** in Settings > Drawing to show Eraser after Text. Press **E** in Drawing mode to activate it. Right-click Eraser to choose **Erase by Shape** (default, removes whole shapes) or **Erase by Pixel** (a 20-DIP circular eraser removes only the ink beneath its trail). The active mode has a leading check mark and is remembered after restart. Pixel erasing previews live, stays transparent over the background, appears in exports, and uses one Undo step per drag; cancelling an unfinished pixel drag restores its ink. Shape removals are individually undoable. The previous Select setting and saved tool choice are retained for compatibility, and its old default shortcut **S** migrates to **E**.

Turn on **Undo each display separately** in Settings > Drawing (default Off) to give each display its own Undo, Redo and Clear all. Shortcuts act on the display under the pointer; toolbar buttons act on the display that holds the toolbar (also used when the pointer position is unknown), and the Undo/Redo/Clear enabled states follow that display. Clear all then clears only that display, is one Undo step for it, and its tooltip reads **Clear this display**. A new mark clears only that display's Redo, and the 200-step depth cap applies per display. Changing the setting resets Undo and Redo on every display (marks stay) and shows a note under the switch. The choice is stored as `perDisplayUndo`.

Open **Settings > Whiteboard** to draw on a blank board instead of the screen: pick a monitor in the **Display** dropdown and press **Open board**. The board opens on that display only, Settings closes, and the toolbar moves onto that display (Drona enters Drawing if it was not already). Open again with another display to move the board; **Close board** closes it. Change the **board color** in the same section (**Choose color...** opens the Windows color dialog, plus four presets) or, while a board is shown, with the toolbar's **Board color** button; the color is remembered as `boardColor`, default white. The board has its own marks and Undo/Redo/Clear all (**Clear whiteboard**), is hidden while the eye (click-through) is on, and closes on Esc, Hide toolbar or when its display is unplugged; its marks are kept until you quit and are never saved. No screen capture runs for that display, and Save/Copy screenshot of it use the board color plus its marks.

While a board is open, **Settings > Whiteboard > Add image...** (or the toolbar's **Add image** button) adds PNG, JPEG, BMP, GIF, TIFF, ICO or SVG pictures to it. A new picture is centered, shrunk to fit at most 60% of the board, selected and ready to edit: drag it to move it, or drag a corner handle to resize it (the aspect ratio is kept). The toolbar's **Move and resize images** button turns this edit mode on or off; it also ends when you pick a tool or color. Each picture is one Undo step, the Eraser (shape mode) deletes a whole picture, and Clear whiteboard removes pictures with the marks. A board holds up to 20 pictures of at most 25 MB each; unsafe or damaged files are refused with a message in the toolbar. Pictures are screenshotted with the board and, like board marks, are never saved. SVG files are checked first: scripts, external links and DOCTYPEs are not allowed, and nothing is ever loaded from the network.

About shows **Drona Annotator**, the Drona logo, version/build information, and **Copyright &copy; 2026 Debanjan Bhattacharya. All rights reserved.** Export Diagnostics and Open-Source Notices are not displayed in About. Required third-party licence notices remain bundled with the application.

**Logo:** the one source is `branding/logo.png` (square, 512 px or more, transparent background). Replace it and run `branding/Sync-Branding.ps1`: that rewrites the About and window icon (`Drona.png`) and the exe/installer icon (`Drona.ico`), which the tray icon also uses. The release pipeline runs the sync itself, and `packaging/store/Build-Store.ps1` cuts the Store logos from the same file. `build/Generate-PlaceholderIcon.ps1` writes a placeholder logo if none exists.

## Frozen Background

Drawing and Quick Annotate freeze each display by default. The captured image sits below annotations; underlying applications and audio continue running. Leaving drawing clears the images and returns to the live desktop.

Use the toolbar snowflake or Settings > Drawing to turn freezing off; the preference is remembered. Right-click the snowflake for **Refresh background**, or assign Refresh/Toggle Freeze shortcuts in Settings. A hint appears once after the first successful capture.

Displays capture in parallel, with input blocked on each display until its frame or transparent fallback is ready. Esc and tray exit remain available during capture. Failed capture leaves drawing available without a frozen image. Video playback, dual-4K memory recovery, capture timing, and screen-sharing acceptance remain pending in [Scenario 25 QA](docs/qa/scenario25-frozen-background.md).

### Live background (optional)

**Settings > Drawing > Live background (no freeze)** (off by default, stored as `liveBackground`) keeps the screen behind your marks moving while you draw, so videos do not go black. It replaces the freeze while it is on: the snowflake and Refresh are disabled (tooltip "Live background is on") and the Freeze setting keeps its value. Each display shows a live copy of the desktop (DXGI desktop duplication, at most 30 frames per second, only changed areas copied); input waits only for the first picture. The feed stops and its memory is released when Drawing ends, when a whiteboard opens on that display, and on any error; if the live view cannot start or stops, Drona falls back to the frozen screen (if Freeze is on) or a transparent overlay, shows "Live background isn't available on this display. Drawing still works." once, and keeps working (turn the setting off and on to retry). **Trade-off:** all Drona windows are hidden from capture while the feed runs, so people watching a Teams, Zoom or Meet share will not see your marks or the toolbar, and a protected (DRM) video may show black. This has not been checked against a real screen share yet; see [DECISIONS](docs/DECISIONS.md) and [parity status](docs/PARITY.md).

## Monitor Changes

Connected displays receive overlays in the current mode. Disconnecting a display closes its overlay but retains its annotations for reconnection. A missing or off-screen toolbar moves inside the primary display without making a hidden toolbar visible. Display updates wait until a toolbar drag finishes.

Active frozen backgrounds recapture after monitor, resolution, or DPI changes; frames from the previous geometry are ignored. Closed overlays release their timer, frozen image, and shared-store subscriptions. Automated tests cover ten add/remove cycles in Drawing and Background, including collection of removed overlays and retained annotations. Physical plug/unplug latency and process-memory measurements remain pending; see [parity status](docs/PARITY.md).

## Screenshot Export

The export pipeline and PNG compositor are implemented and tested at 100% and 150% scaling. Encoding and file writes run off the UI thread, with success/failure feedback in the toolbar. Exports use `Pictures\Drona\Drona_yyyyMMdd_HHmmss_<display>.png`.

**Save Screenshot is enabled.** Windows capture uses desktop duplication where supported and falls back to GDI on unavailable, protected, resized, or empty output. The toolbar is hidden before capture; capture affinity excludes overlays with annotations or frozen images, with a temporary-opacity fallback if unsupported. Existing files are not overwritten if two exports produce the same timestamped name.

**Copy screenshot** (next to Save) puts the same image on the clipboard instead of writing a file: the display's physical resolution, screen plus that display's marks, as a `PNG` format and an opaque bitmap so pasted colors are correct with no black or transparent background. The toolbar shows "Screenshot copied to the clipboard." or "Couldn't copy the screenshot: {reason}."; a clipboard locked by another app is retried about 3 times over 300 ms first. Drona only writes the clipboard and never reads it.

Strict live validation on Intel Iris Xe at 1080p/150% now verifies correct DXGI pixels without fallback and exclusion of a layered WPF window. The initial duplication frame had no desktop presentation; acquisition now retries within a bounded budget before falling back. Initial DXGI captures measured 101-161 ms; repeat captures measured 57-97 ms. GDI repeats measured 29-40 ms. The cold-DXGI 100 ms target remains unmet. Unsupported outputs still use cached GDI fallback. 4K, integrated/discrete GPU comparison, protected-video behavior, and Teams/Zoom/Meet flicker checks remain pending. macOS capture/permission work remains deferred.

The native check is opt-in: set `DRONA_CAPTURE_HARDWARE_TESTS=1` and `DRONA_REQUIRE_DXGI=1`, then run the WPF test project with `--filter FullyQualifiedName~NativeCaptureTests --logger "console;verbosity=detailed"`. Strict mode fails if DXGI falls back; ordinary unit-test runs are not hardware-certification evidence.

## Hardening And Release QA

Tray **Show Toolbar** explicitly brings keyboard focus to controls after capture. Tab/Shift+Tab cycle inside the toolbar, Close has a focus indicator, and keyboard-opened Settings returns focus to the toolbar. Shortcut recorders expose their current value and help through UI Automation; clear buttons announce the action they clear. Normal drawing and mouse-only toolbar use remain non-activating.

Hotkey conflicts at scope activation/resume are reported through the tray and Settings. Stale hotkey messages are ignored after suspension or scope exit. Existing bindings remain saved when Windows rejects registration.

The [Windows release checklist](docs/qa/checklist-windows.md) defines hardware, Narrator, keyboard, high-contrast, error-path, performance, soak and fresh-machine acceptance. Use [windows/build/Measure-DronaSoak.ps1](windows/build/Measure-DronaSoak.ps1) for local five-second private-memory/CPU CSV and JSON evidence. Reports remain **Unreviewed**; a short sampler test or an idle 30-minute recording is not a completed mixed-workload soak. Scenario 27 release acceptance remains pending until the checklist evidence is signed off. macOS remains deferred.

## Build, Run, and Test (Windows)

Requires the .NET SDK specified in [windows/global.json](windows/global.json). Run these commands from the repository root:

```powershell
dotnet build windows\DronaAnnotator.Windows.slnx -c Release
dotnet run --project windows\src\Drona.Wpf\Drona.Wpf.csproj -c Release
dotnet test windows\DronaAnnotator.Windows.slnx -c Release
```

### Cross-platform scripts

Install PowerShell 7 first. On macOS, if [Homebrew](https://brew.sh/) is installed, run:

```sh
brew install powershell
pwsh --version
```

Alternatively, install the [macOS package from Microsoft](https://learn.microsoft.com/powershell/scripting/install/install-powershell-on-macos). For Windows, see [PowerShell installation](https://learn.microsoft.com/powershell/scripting/install/installing-powershell).

Then run these from the repository root on Windows or macOS:

```powershell
pwsh -File ./prerequisites.ps1
pwsh -File ./run-app.ps1
pwsh -File ./build-app.ps1
```

On Windows, prerequisites uses winget to install the .NET SDK and Inno Setup if missing, and installs WiX 5.0.2 as a global .NET tool. On macOS, install full Xcode from the Mac App Store, open it to complete setup and accept its license, and select it with `sudo xcode-select -s /Applications/Xcode.app/Contents/Developer`; the script checks Xcode but cannot install it automatically.

The build script prompts for a three-part version and updates both Windows and macOS project versions, including when building only one platform. It produces x64 EXE and MSI installers on Windows or a universal DMG on macOS under `artifacts/Drona_Annotator_<version>`. Existing output directories are never overwritten; move or remove an old output directory to rebuild the same version. A failed build can leave partial output and the updated version files. Packages are unsigned; macOS builds are also unnotarized and may be blocked by Gatekeeper. These local packages are not release-ready.

## macOS foundation

The macOS 14+ project is an AppKit accessory app with a Foundation-only Swift package and local diagnostic logging. The main app does not yet implement overlays, capture, or drawing. A separate experimental feasibility spike lives in `macos/spikes/OverlaySpike`; it is not a finished or approved app. macOS remains `pending` in the parity kit until its shared contract tests are implemented and verified.

The macOS app is intended for GitHub distribution, not the Mac App Store. The macOS GitHub Actions workflow is removed in this change; disable any existing GitHub workflow until this change is merged. Validate locally:

```bash
swift test --package-path macos/DronaCore
xcodebuild -project macos/DronaAnnotator.xcodeproj -scheme DronaAnnotator -destination 'platform=macOS' CODE_SIGNING_ALLOWED=NO build test
xcodebuild -project macos/spikes/OverlaySpike/OverlaySpike.xcodeproj -scheme OverlaySpike -destination 'platform=macOS' CODE_SIGNING_ALLOWED=NO build test
python3 macos/scripts/check-core-imports.py
python3 shared/tools/check-contract-coverage.py --check
```
