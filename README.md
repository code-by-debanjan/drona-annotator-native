<div align="center">

<img src="branding/logo.png" alt="Drona Annotator logo" width="160">

# Drona Annotator

### Draw on the Windows desktop. Keep the desktop usable.

A native, always-on-top annotation app for presentations, teaching, reviews,
and live screen sharing.

**Arrow · Rectangle · Ellipse · Pen · Text · Eraser · Whiteboard**

[Download for Windows](https://github.com/code-by-debanjan/drona-annotator-native/releases/latest) ·
[Report an issue](https://github.com/code-by-debanjan/drona-annotator-native/issues) ·

</div>

---

## Meet Drona

Drona Annotator turns your Windows screen into a temporary drawing surface.
Add marks over applications and presentations, then clear or undo them without
changing the desktop underneath.

The app stays in the system tray when it is not drawing. Open the toolbar for
full controls, or use Quick Annotate to start drawing immediately with the last
selected tool and style.

| Explore | What you can do |
|---|---|
| **Shape tools** | Draw arrows, rectangles, ellipses, and smooth freehand pen strokes. |
| **Text** | Place and edit text directly on the active display. |
| **Erasers** | Remove whole shapes or erase pixels along a 20-DIP eraser path. |
| **Flexible history** | Undo, redo, and clear annotations globally or separately for each display. |
| **Whiteboard** | Draw on a blank board, change its colour, or add and edit images. |
| **Frozen background** | Keep a captured desktop view below annotations while applications continue running. |
| **Live background** | Use DXGI desktop duplication for an optional moving desktop view behind annotations. |
| **Screenshot output** | Save or copy a display screenshot with Drona's marks composited into it. |

## Download and install

### Windows x64

Open the
[latest release](https://github.com/code-by-debanjan/drona-annotator-native/releases/latest),
expand **Assets**, and choose a package:

| Download | Best for | What to do |
|---|---|---|
| **`Drona_Annotator_<version>.exe`** | Most users | Run the installer and follow the prompts. |
| **`Drona_Annotator_<version>.msi`** | Managed or MSI-based installation | Run the MSI instead of the EXE; you do not need both. |
| **`Drona_Annotator_<version>_app.tar.gz`** | Portable app files | Extract the archive and run the published executable. |

Other assets include exact tagged source archives and `SHA256SUMS.txt` for
verifying downloads.

> **Before you start**
>
> - Drona currently supports **Windows 10 2004 (build 19041) and later**, including Windows 11.
> - Packages are **unsigned**. Windows may warn about an unknown publisher.
> - Portable extraction does not change the app's settings location or remove
>   saved settings.

## Start annotating

1. Launch **Drona Annotator**. It begins in Background mode and keeps running in
   the tray.
2. Left-click the tray icon or choose **Quick Annotate** to start drawing with
   the most recently selected tool.
3. Choose **Show Toolbar** for tools, styles, undo, redo, clear, screenshot,
   freeze, settings, and display controls.
4. Press **Esc**, left-click the tray icon again, or hide the toolbar to leave
   annotation mode.

Use **Settings** to configure global or per-display undo, shortcut bindings,
toolbar layout, appearance, whiteboard behaviour, freeze, live background,
and the eraser.

## Drawing tools

| Tool | Tip |
|---|---|
| **Arrow** | Click and drag to set the start and end points. |
| **Rectangle** | Drag from one corner to the opposite corner. |
| **Ellipse** | Drag to create the ellipse. |
| **Pen** | Draw freehand; pen smoothing and opacity are configurable. |
| **Text** | Click where text should start, enter it, then commit or cancel. |
| **Eraser** | Remove a whole shape or use a pixel eraser with a circular preview. |

Shape weight, font size, and opacity are available from the toolbar. Existing
marks keep their original style; later controls affect newly created marks.

## Freeze, live background, and whiteboard

### Frozen background

Drawing and Quick Annotate freeze each display by default. The captured image
stays below annotations while applications and audio continue running.

- Click the snowflake to turn freezing on or off.
- Right-click it to refresh the captured desktop.
- Shortcuts for freeze and refresh can be assigned in Settings.
- Frozen capture is retried and reconciled as monitors are added, removed,
  resized, or changed in DPI.

### Live background

**Live background** is optional and off by default. When enabled, Drona mirrors
the desktop through DXGI desktop duplication at up to 30 frames per second.

> **Known limitation:** Drona excludes its own windows from desktop capture
> while Live background is active. Marks and the toolbar may therefore be
> invisible to people watching the desktop through Teams, Zoom, Meet, or another
> screen-sharing viewer. A DRM-protected video can also appear black.

### Whiteboard

Open **Settings → Whiteboard** to draw on a blank colour behind Drona's marks.
The board can use a Windows-native colour picker, one of four presets, or a
toolbar colour button.

The whiteboard supports:

- Per-board undo and redo
- Per-board image insertion and editing
- PNG, JPEG, BMP, GIF, TIFF, ICO, and SVG images
- Shape erasing and pixel erasing
- Board screenshots containing the board colour, images, and marks

SVG files are safety checked before loading. Scripts, DOCTYPE declarations,
foreign objects, event handlers, external resources, and network loading are
not allowed.

## Screenshot export

**Save Screenshot** writes a PNG under
`Pictures\Drona\Drona_yyyyMMdd_HHmmss_<display>.png`.
**Copy Screenshot** writes the same display image to the clipboard.

Exports include the display and Drona's marks. The toolbar and capture-time
overlays are hidden or excluded appropriately. Windows capture uses DXGI when
available and falls back to GDI when DXGI output is unavailable or unusable.

Strict hardware capture tests are opt-in:

```powershell
$env:DRONA_CAPTURE_HARDWARE_TESTS = "1"
$env:DRONA_REQUIRE_DXGI = "1"
dotnet test windows\tests\Drona.Wpf.Tests\Drona.Wpf.Tests.csproj `
  -c Release `
  --filter "FullyQualifiedName~NativeCaptureTests" `
  --logger "console;verbosity=detailed"
```

Ordinary test runs do not certify real-GPU capture.

## Your data stays local

- Annotations and temporary frozen/live frames stay in memory.
- Settings and diagnostic preferences are stored locally.
- Exported screenshots are written only to the location you choose or the
  Pictures folder under `Drona`.
- Drona does not read the clipboard for drawing or export workflows.
- The app does not include telemetry or crash reporting packages.

The logo is sourced from `branding/logo.png`. Replace it and run
`branding/Sync-Branding.ps1` to regenerate the app and installer icons.

## Current limits

- Live-background screen-share visibility has not been fully validated.
- Cold DXGI capture, some 4K scenarios, protected video, multi-GPU behaviour,
  battery use, and Teams/Zoom/Meet sharing remain under validation.
- Full release, Narrator, high-contrast, keyboard, performance, and clean-machine
  acceptance is tracked in the
  [Windows release checklist](docs/qa/checklist-windows.md).
- Capture and monitor-change evidence is recorded under
  [docs/qa](docs/qa).

## Help and documentation

| Looking for… | Start here |
|---|---|
| Hardware, keyboard, accessibility, and release checks | [Windows release checklist](docs/qa/checklist-windows.md) |
| Scenario 25 capture validation | [Frozen background QA](docs/qa/scenario25-frozen-background.md) |
| QA record template | [Template](docs/qa/records/TEMPLATE.md) |
| A bug report or feature request | [GitHub issues](https://github.com/code-by-debanjan/drona-annotator-native/issues) |

---

## For developers

Drona is a native Windows app built with **C#**, **WPF**, and Win32 interop.
Shared test vectors, schemas, and design tokens live in `shared/`.

<details>
<summary><strong>Set up, run, and test locally</strong></summary>

Install the .NET SDK specified in [windows/global.json](windows/global.json).
The prerequisites, run, and build scripts support Windows PowerShell 5.1 and
PowerShell 7+.

```powershell
dotnet build windows\DronaAnnotator.Windows.slnx -c Release
dotnet run --project windows\src\Drona.Wpf\Drona.Wpf.csproj -c Release
dotnet test windows\DronaAnnotator.Windows.slnx -c Release
python shared/tools/parity-guard.py --check
python shared/tools/check-contract-coverage.py --check
```

Repository scripts:

```powershell
.\powershell-scripts\prerequisites.ps1
.\powershell-scripts\run-app.ps1
.\powershell-scripts\build-app.ps1
```

The prerequisites script installs the .NET SDK with winget when needed and
WiX 5.0.2 as a global .NET tool.

The build script checks the SDK required by `windows/global.json`, Inno Setup 6,
WiX 5.0.2, and an archive tool. It tries to install missing requirements
(using winget and .NET tools); if installation fails, it reports which
requirement to install manually and stops before asking for a version.
Windows includes `tar`; if unavailable, the script can install and use 7-Zip.

Once ready, it prompts for a three-part version, updates the Windows project
version, publishes the app, and builds the **EXE**, **MSI**, and **app tar.gz**
in that order. Progress lines show the current, completed, and remaining work.
Outputs are placed under `artifacts/Drona_Annotator_<version>` at the repository
root. Existing output folders are not overwritten. A failed build can leave
partial output and the updated version file. Installers are unsigned;
installing requirements may need internet access and administrator approval.

</details>

<details>
<summary><strong>Build a release on GitHub</strong></summary>

Both Windows workflows run **only when manually requested**; pushes, tags, and
pull requests do not start builds.

- **Build without publishing:** open **Actions → CI (Windows) → Run workflow**.
  Enter a version, then download the `Drona_Annotator_<version>` artifact from
  the completed run.
- **Build and release:** open **Actions → Release (Windows packages) → Run workflow**.
  Enter a new version. This calls the same CI workflow, waits for validation,
  tests, and packaging, verifies the downloaded checksums, and publishes every
  generated file as a GitHub Release download.

Use `MAJOR.MINOR.PATCH`, such as `1.4.0`, without a `v` prefix, leading zeros,
or prerelease suffix. Major and minor must be at most 255; patch must be at most
65534 for the app assembly and installer versions.

The entered version is embedded in the app (including **Settings → About**) and
both installers, and used in each package filename. CI verifies the published
app's version before packaging.

Outputs include `Drona_Annotator_<version>.exe`, `.msi`, `_app.tar.gz`,
`_source.zip`, `_source.tar.gz`, installer debugging metadata when generated,
and `SHA256SUMS.txt`. The app is self-contained `win-x64`; packages are unsigned.
Build provenance is attested during packaging. The release creates a matching
`v<version>` tag; use a unique version for each new release.

</details>

<details>
<summary><strong>Project layout</strong></summary>

```text
branding/                 Source logo and branding sync tooling
docs/qa/                  Windows validation records and checklists
packaging/inno/           Inno Setup installer definition
packaging/wix/            WiX MSI definition
shared/                   Test vectors, schemas, contracts, and design tokens
windows/src/Drona.Core/   Platform-independent application and domain code
windows/src/Drona.Windows.Interop/
                          Win32 and Windows interop
windows/src/Drona.Wpf/    WPF application, UI, overlays, and composition
windows/tests/            Core, interop, WPF, and architecture tests
```

</details>

## License

Licensed under the [MIT License](LICENSE). Third-party dependencies retain their
respective licenses and notices.
