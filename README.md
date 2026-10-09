# Drona Annotator (Native, Windows)

Always-on-top desktop annotation overlay. This repository currently targets **Windows only** (C# + WPF); macOS development is deferred (see [the roadmap](docs/DRONA_ANNOTATOR_ROADMAP.md), Phase 0).

- [Technical specification](docs/DRONA_ANNOTATOR_TECH_SPEC.md) - behavior contract and architecture
- [Roadmap](docs/DRONA_ANNOTATOR_ROADMAP.md) - the 28-scenario build plan
- [Design specification](docs/DRONA_ANNOTATOR_DESIGN.md) - UI design
- `shared/` - the parity kit (test vectors, schemas, design tokens) read by the app's own tests
- `windows/` - the Windows app (C# + WPF)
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

About shows **Drona Annotator**, a placeholder icon, version/build information, and **Copyright &copy; 2026 Debanjan Bhattacharya. All rights reserved.** Export Diagnostics and Open-Source Notices are not displayed in About. Required third-party licence notices remain bundled with the application.

## Screenshot Export

The export pipeline and PNG compositor are implemented and tested at 100% and 150% scaling. Encoding and file writes run off the UI thread, with success/failure feedback in the toolbar. Exports use `Pictures\Drona\Drona_yyyyMMdd_HHmmss_<display>.png`.

**Save Screenshot is enabled.** Windows capture uses desktop duplication where supported and falls back to GDI on unavailable, protected, resized, or empty output. The toolbar is hidden before capture; capture affinity is applied only to marked overlays, with a temporary-opacity fallback if unsupported. Existing files are not overwritten if two exports produce the same timestamped name.

Live validation on the current 1080p/150% display measured GDI capture at 58-63 ms and verified exclusion of a layered WPF window. Cold DXGI setup took 563 ms and returned empty frames on this machine; those frames fall back safely, and unsupported outputs are remembered until display configuration changes to avoid repeating that cost. The cold-DXGI timing target is not met here. 4K, integrated/discrete GPU comparison, and Teams/Zoom/Meet flicker checks remain pending. macOS capture/permission work remains deferred.

## Build, Run, and Test (Windows)

Requires the .NET SDK specified in [windows/global.json](windows/global.json). Run these commands from the repository root:

```powershell
dotnet build windows\DronaAnnotator.Windows.slnx -c Release
dotnet run --project windows\src\Drona.Wpf\Drona.Wpf.csproj -c Release
dotnet test windows\DronaAnnotator.Windows.slnx -c Release
```
