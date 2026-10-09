# Drona Annotator (Native, Windows)

Always-on-top desktop annotation overlay. This repository currently targets **Windows only** (C# + WPF); macOS development is deferred (see [the roadmap](docs/DRONA_ANNOTATOR_ROADMAP.md), Phase 0).

- [Technical specification](docs/DRONA_ANNOTATOR_TECH_SPEC.md) - behavior contract and architecture
- [Roadmap](docs/DRONA_ANNOTATOR_ROADMAP.md) - the 28-scenario build plan
- [Design specification](docs/DRONA_ANNOTATOR_DESIGN.md) - UI design
- `shared/` - the parity kit (test vectors, schemas, design tokens) read by the app's own tests
- `windows/` - the Windows app (C# + WPF)
- `docs/` - decisions, parity tracking, QA records

## Settings and About

Open Settings from the toolbar gear or tray menu. Settings includes Shortcuts, Appearance, Layout, Drawing, and About. Toolbar controls and annotation input on every display are disabled while Settings/About is open and restored when it closes. Existing annotations remain visible; unfinished strokes and text entries are cancelled when the dialog opens.

Light is the default theme for new settings; Light, Dark, and System can be selected in Appearance. Existing saved choices are preserved.

About shows **Drona Annotator**, a placeholder icon, version/build information, and **Copyright &copy; 2026 Debanjan Bhattacharya. All rights reserved.** Export Diagnostics and Open-Source Notices are not displayed in About. Required third-party licence notices remain bundled with the application.

## Build, Run, and Test (Windows)

Requires the .NET SDK specified in [windows/global.json](windows/global.json). Run these commands from the repository root:

```powershell
dotnet build windows\DronaAnnotator.Windows.slnx -c Release
dotnet run --project windows\src\Drona.Wpf\Drona.Wpf.csproj -c Release
dotnet test windows\DronaAnnotator.Windows.slnx -c Release
```
