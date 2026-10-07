# Drona Annotator (Native, Windows)

Always-on-top desktop annotation overlay. This repository currently targets **Windows only** (C# + WPF); the macOS plan exists in the docs but is deferred (see `documentation/DRONA_ANNOTATOR_ROADMAP.md`, Phase 0).

- `documentation/DRONA_ANNOTATOR_TECH_SPEC.md` - behavior contract and architecture
- `documentation/DRONA_ANNOTATOR_ROADMAP.md` - the 28-scenario build plan
- `documentation/DRONA_ANNOTATOR_DESIGN.md` - UI design spec
- `shared/` - the parity kit (test vectors, schemas, design tokens) read by the app's own tests
- `windows/` - the Windows app (C# + WPF)
- `docs/` - decisions, parity tracking, QA records

## Build and test (Windows)

```powershell
cd windows
dotnet build DronaAnnotator.Windows.sln
dotnet test DronaAnnotator.Windows.sln
```
