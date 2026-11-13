# Drona Annotator: Technical Specification (Native Edition)

### Windows: C# + WPF · macOS: Swift + AppKit / SwiftUI

Version 0.3 (Native) · Draft · October 2026
Companion document: `DRONA_ANNOTATOR_ROADMAP.md` (v0.7). Version 0.2 added the final feature set (sections 1.5, 3.15, 3.16 and the rules marked in 3.14). **Version 0.3 revises Roadmap Scenarios 30 and 31:** the custom color picker becomes a **four-color palette with a native color dialog** (sections 3.2, 6.4.13), and the Select tool becomes an **Eraser with shape and pixel modes** (sections 3.2a, 6.4.14). Rules `C-SEL-1` to `C-SEL-5` are retired and replaced by `C-ERA-1` to `C-ERA-8`; rules `C-COL-4` to `C-COL-6` are new (3.14). **2026-10-13 revision (Scenario 34):** the whiteboard is opened from a **Settings > Whiteboard** section (a display dropdown and **Open board**) instead of a toolbar button, and its **board color is configurable** (sections 3.5, 3.10, 3.11, 3.15). **2026-10-13 addition (Scenario 36):** pictures can be added to a whiteboard and selected, moved and resized (section 3.17, rules `C-IMG-1` to `C-IMG-6`); this is a product-owner addition after the freeze, so the feature set is now Scenarios 29 to 36.
Replaces: the C# + Avalonia specification and the earlier Flutter specification. Feature intent is kept; the stack and architecture change (section 2).

> **2026-11-13 product decision:** distribute the macOS app through GitHub only, not the Mac App Store. App Review, App Store Connect, TestFlight, paid store distribution, and associated approval gates described below no longer apply. Signing and notarization for GitHub downloads remain undecided. The macOS GitHub Actions workflow is removed in this change; until it reaches the relevant branch, disable the existing workflow in GitHub as well. Run the corresponding checks locally. Development may continue with unavailable hardware checks open, but the checks remain required before release. See [DECISIONS.md](DECISIONS.md).

---

## 0. How to Read This Document

Drona Annotator is built as **two separate native apps** that must behave the same:

| App             | Language and UI                                               | Built                                                                                                                                                  | Lives in   |
| --------------- | ------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------ | ---------- |
| **Windows app** | C# on .NET, **WPF**                                           | Phase 1 (now)                                                                                                                                          | `windows/` |
| **macOS app**   | **Swift**, AppKit for windows and drawing, SwiftUI for panels | Phase 0 (next year, first): feasibility spike and App Review submission, before any other macOS work. Phase 2 (next year, after Phase 0): the full app | `macos/`   |

The two apps share **no source code**. They share a **contract**: a behavior specification (section 3) and a **parity kit** (section 4: JSON test vectors, a settings schema and design tokens) that both apps' tests read. That is how the two codebases stay the same in behavior.

| Label             | Meaning                                                                                             |
| ----------------- | --------------------------------------------------------------------------------------------------- |
| **Contract**      | Behavior both apps must follow. Written once, in section 3. Change it here first, then in both apps |
| **Windows (WPF)** | Windows-only design and code. Part A (section 5)                                                    |
| **macOS (Swift)** | macOS-only design and code. Part B (section 6)                                                      |

Rules:

- A developer working on one OS reads sections 1 to 4 plus their own Part (A or B). Nothing in the other Part is needed.
- Where the spec says "verify", the detail depends on the exact SDK or library version and must be confirmed in the spike for that scenario.
- Numbers marked "target" are goals to be measured, not guarantees.

---

## 1. Overview

**Drona Annotator** is an always-on-top desktop overlay that lets a user draw shapes, freehand strokes and text directly on top of whatever is on screen (any app, any window, any monitor) without modifying the underlying content. It is aimed at teachers, presenters and demo-givers.

### 1.1 Operating states

| State                          | Overlay input          | Toolbar                       | Typical use                                                                                 |
| ------------------------------ | ---------------------- | ----------------------------- | ------------------------------------------------------------------------------------------- |
| **Background**                 | Click-through          | Hidden                        | Resting state. Only the tray / menu-bar icon is visible. Existing annotations stay painted  |
| **Drawing**                    | Captures pointer input | Visible                       | Normal annotating                                                                           |
| **Quick Drawing**              | Captures pointer input | Hidden                        | Instant annotation from a global hotkey, with no UI popping up                              |
| **Click-through with toolbar** | Click-through          | Visible (dimmed or collapsed) | The user needs to click something underneath, for example to advance a slide ("Done" state) |

Annotations stay rendered in every state. Toolbar visibility is independent of the overlay input state.

### 1.2 Product goals

1. Draw instantly on any monitor, with no focus-stealing UI.
2. Use each OS's native window, input and capture APIs directly, with no cross-platform layer in between.
3. Stay light: low memory and CPU when idle (section 5.8 and 6.8).
4. Work fully offline: no network access, no accounts, no telemetry.
5. Behave the same on both OSes, proven by the shared parity kit.

### 1.3 Distribution intent

- **Windows:** free. Microsoft Store (MSIX) and/or a signed direct installer.
- **macOS:** paid upfront on the Mac App Store. No in-app purchase or license-key code (the store handles payment).

### 1.4 Out of scope (v1)

Screen or video recording, cloud sync or sharing, stylus pressure and tilt, selecting, moving, resizing, rotating or re-styling a shape after it is drawn (the Eraser removes shapes; it never selects or moves them; the one exception is a **picture added to a whiteboard**, 3.17, which can be selected, moved and resized, but not rotated, cropped or re-styled), multi-select and copy/paste of shapes, saving or reopening annotations or whiteboards, import and export of shortcut settings, localization (English only), Linux support, mobile.

### 1.5 Final feature set and scope freeze

Besides the core product, the feature set contains exactly eight additions, built as Roadmap Scenarios 29 to 36: **Launch at login**, **Four-color palette with a native custom color dialog**, **Eraser: shape and pixel modes** (a setting), **Per-display undo** (a setting), **Copy screenshot to the clipboard**, **Whiteboard mode** (a Settings section with a display dropdown and a board color) and **Live background drawing without a full freeze** (a setting), and **Images on the whiteboard** (picture files added to a board and manipulated there; available only while a board is shown). Every optional behavior is **off by default**, so a new install behaves like the core product.

**Once these are done there is no further feature development.** Later work is limited to bug fixes, store and OS-compatibility requirements and security updates. A new feature needs a new product decision and a new version of this document.

---

## 2. Key Decisions

| ID  | Decision                                                                                                                                                                                                                                                                                                                                                                                                                                                 | Notes                                                                                                                                                                                                                     |
| --- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| D1  | **Two native apps:** C# + WPF (Windows) and Swift + AppKit/SwiftUI (macOS). No shared source code                                                                                                                                                                                                                                                                                                                                                        | Chosen for direct OS access and the smallest footprint                                                                                                                                                                    |
| D2  | **Contract-first parity.** Behavior is specified once (section 3). Tests in both apps read the same JSON vectors (section 4)                                                                                                                                                                                                                                                                                                                             | Prevents the two apps drifting apart                                                                                                                                                                                      |
| D3  | **One process per app, one shared model per app.** One overlay window per display, one toolbar window, plus dialog windows                                                                                                                                                                                                                                                                                                                               | Removes the cross-engine state problems seen in the Flutter build                                                                                                                                                         |
| D4  | **All connected displays are always active.** No per-display enable/disable ("Screens" setting removed)                                                                                                                                                                                                                                                                                                                                                  | PO decision                                                                                                                                                                                                               |
| D5  | **Per-display canvases, one global undo/redo history by default** (an optional per-display mode exists, D23). Undo removes the most recent mark on any display; Redo restores it; Clear all clears every display and is one undo step                                                                                                                                                                                                                    | Confirm with PO                                                                                                                                                                                                           |
| D6  | **Monitors can be added or removed while the app runs.** Overlays are created, removed and repositioned automatically                                                                                                                                                                                                                                                                                                                                    |                                                                                                                                                                                                                           |
| D7  | **Overlays cover the entire monitor**, including taskbar (Windows) and menu bar and Dock (macOS), where the OS allows                                                                                                                                                                                                                                                                                                                                    | Exclusive-fullscreen games cannot be covered on Windows (OS limit)                                                                                                                                                        |
| D8  | **The toolbar is its own always-interactive window.** No cursor-polling workaround                                                                                                                                                                                                                                                                                                                                                                       | It can never be locked out by click-through                                                                                                                                                                               |
| D9  | **Scoped global hotkeys.** Plain-key and editing shortcuts (tool letters, colors, Undo, Redo, Clear all, Esc) are registered only while in a Drawing state. Always-on shortcuts are limited to the toggles (Quick Annotate, click-through toggle)                                                                                                                                                                                                        | Prevents Drona from hijacking `A`, `R`, `Ctrl+Z` and similar keys in other apps                                                                                                                                           |
| D10 | **No native menu bar in v1.** Entry points: toolbar gear icon, tray / menu-bar icon menu                                                                                                                                                                                                                                                                                                                                                                 |                                                                                                                                                                                                                           |
| D11 | **Esc** in a Drawing state returns to Background. **Quit** is in the tray menu and on the toolbar. The old "hold Esc to quit" is dropped                                                                                                                                                                                                                                                                                                                 | Confirm with PO                                                                                                                                                                                                           |
| D12 | **Offline.** No network code, no update checker, no telemetry. Updates come through the stores                                                                                                                                                                                                                                                                                                                                                           | No network capability or entitlement is requested                                                                                                                                                                         |
| D13 | **Settings are plain JSON** with one shared schema. No encryption (no sensitive data)                                                                                                                                                                                                                                                                                                                                                                    | Each app stores it in its own OS location                                                                                                                                                                                 |
| D14 | **Rendering is vector-based.** Shapes are stored as data. WPF draws one `DrawingVisual` per shape; macOS draws one `CALayer` group per shape. Group opacity comes from the visual or layer opacity                                                                                                                                                                                                                                                       | No full-screen bitmap is kept except the temporary frozen background                                                                                                                                                      |
| D15 | **Stable display ids:** monitor device path (Windows) and display UUID (macOS)                                                                                                                                                                                                                                                                                                                                                                           | Saved settings survive reconnecting monitors                                                                                                                                                                              |
| D16 | **Minimum OS versions:** Windows 10 version 2004 (build 19041); macOS 14 (decision, see Q4)                                                                                                                                                                                                                                                                                                                                                              | Windows 2004 is needed for capture exclusion; macOS 14 gives the one-shot screenshot API and `@Observable`                                                                                                                |
| D17 | **No third-party UI frameworks.** Only the OS toolkits (WPF; AppKit and SwiftUI)                                                                                                                                                                                                                                                                                                                                                                         | Small number of well-chosen helper libraries is allowed (sections 5.5 and 6.5)                                                                                                                                            |
| D18 | **Design tokens are shared** (`shared/design/tokens.json`) and converted by script into XAML resources and a Swift file                                                                                                                                                                                                                                                                                                                                  | One source for colors, sizes and fonts                                                                                                                                                                                    |
| D19 | **macOS feasibility is proven first among macOS work (Phase 0).** Before any other macOS scenario, build a minimal sandboxed macOS app (overlay + Carbon hotkey + ScreenCaptureKit), run it through TestFlight and submit it to App Review with manual release (Roadmap Scenario 2, macOS block). This no longer gates Windows work: Windows proceeds now; Phase 0 is scheduled for next year once a Mac and an Apple Developer Program membership exist | The business model depends on a paid Mac App Store app, so rejection must be discovered before the rest of macOS is built, even though Phase 0 itself is delayed relative to Windows                                      |
| D20 | **Local diagnostics.** A rotating local log, startup and runtime self-checks, and an opt-in "Export diagnostics" button. No network, no screen content (3.13)                                                                                                                                                                                                                                                                                            | Compensates for having no telemetry                                                                                                                                                                                       |
| D21 | **The frozen background is a setting**, with a toolbar toggle, a refresh action and a first-use hint (3.8). It is active only while a display is in a Drawing state                                                                                                                                                                                                                                                                                      | Everything behind the overlay looks paused while it is on; users must be able to turn it off                                                                                                                              |
| D22 | **The feature set is frozen** after Roadmap Scenario 36 (1.5). Optional behaviors are **settings that default to Off**: the Eraser tool, per-display undo, live background, launch at login                                                                                                                                                                                                                                                              | Keeps the default product identical to the core product and keeps test combinations small                                                                                                                                 |
| D23 | **Per-display undo is an optional setting** (`perDisplayUndo`). Off: one global history (D5). On: Undo, Redo and Clear all act on the display under the pointer (toolbar buttons: the toolbar's display); changing it resets Undo and Redo history                                                                                                                                                                                                       | See Q11 and Q12                                                                                                                                                                                                           |
| D24 | **The Whiteboard is a per-display surface with its own marks and history**, one at a time, never saved to disk (3.15)                                                                                                                                                                                                                                                                                                                                    | Opens from Settings > Whiteboard (display dropdown, Open board); the board color is configurable                                                                                                                          |
| D25 | **Launch at login reads the OS's real state** and is never stored in `settings.json` or enabled without a user action (3.16)                                                                                                                                                                                                                                                                                                                             | Windows: `Run` key (direct build) or `StartupTask` (Store build); macOS: `SMAppService`                                                                                                                                   |
| D26 | **Live background and Freeze background are mutually exclusive in effect:** when Live is On it wins and the freeze is not used. The live technique is chosen by a research spike (Roadmap Scenario 35); if none works on Windows, the setting is not shipped there                                                                                                                                                                                       | Resolved by a pure `BackgroundPolicy` function with shared vectors (3.8a)                                                                                                                                                 |
| D27 | **Custom color comes from the OS's native color dialog, opened by double-clicking one of four fixed swatches** (Red, Orange, Yellow, Green). There is no ninth cell and no in-toolbar picker                                                                                                                                                                                                                                                             | Replaces the earlier in-app picker. The dialog's look differs per OS (accepted). Its focus, hotkey suspension and layer order are verification items (3.2, 5.4.12, 6.4.13)                                                |
| D28 | **The Eraser replaces the Select tool.** An optional tool (setting **Enable Eraser tool**, default Off) with two modes: **Erase by Shape** (whole-shape deletion, the default) and **Erase by Pixel** (transparent 20 DIP cutouts stored per shape)                                                                                                                                                                                                      | Shapes stay vector data: pixel erasure is a list of erased segments on the shape, rendered as a mask. No selection, move, outline or delete chip exists for marks (3.2a); whiteboard pictures are the one exception (D29) |
| D29 | **Pictures can be added to a whiteboard and selected, moved and resized** (PNG, JPEG, BMP, GIF, TIFF, ICO, SVG). They are board objects with the board's history, never saved to disk, and only available while a board is shown (3.17)                                                                                                                                                                                                                  | A product-owner addition after the freeze (Roadmap Scenario 36). SVG needs one library on Windows (5.5); rotating, cropping and multi-select are not offered                                                              |

---

## 3. Behavior Contract (Both Apps)

Everything in this section is a requirement for **both** apps. Acceptance criteria in the roadmap check it.

### 3.1 Modes and transitions

States: `Background`, `QuickDrawing`, `Drawing`, `ClickThroughWithToolbar`. Events: `QuickAnnotate`, `ShowToolbar`, `HideToolbar`, `ToggleClickThrough`, `Escape`.

| From                               | Event                                        | To                                                                  |
| ---------------------------------- | -------------------------------------------- | ------------------------------------------------------------------- |
| Background                         | QuickAnnotate                                | QuickDrawing                                                        |
| Background                         | ShowToolbar, or ToggleClickThrough           | Drawing                                                             |
| QuickDrawing                       | QuickAnnotate, Escape, or ToggleClickThrough | Background                                                          |
| QuickDrawing                       | ShowToolbar                                  | Drawing                                                             |
| Drawing                            | ToggleClickThrough                           | ClickThroughWithToolbar                                             |
| Drawing                            | Escape                                       | Background                                                          |
| ClickThroughWithToolbar            | ToggleClickThrough                           | Drawing                                                             |
| Drawing or ClickThroughWithToolbar | HideToolbar                                  | The state before the toolbar was shown (Background or QuickDrawing) |

Effects of the state:

| State                   | Overlays      | Toolbar                                     | Drawing hotkey scope | Frozen background |
| ----------------------- | ------------- | ------------------------------------------- | -------------------- | ----------------- |
| Background              | Click-through | Hidden                                      | Off                  | Released          |
| QuickDrawing            | Take input    | Hidden                                      | On                   | Captured          |
| Drawing                 | Take input    | Visible                                     | On                   | Captured          |
| ClickThroughWithToolbar | Click-through | Visible (dimmed, then collapsed after idle) | Off                  | Released          |

With **Live background** On (3.8a) the "Frozen background" column reads "Live feed" in the two capturing states. On a display that shows a **whiteboard** (3.15) neither applies. The whiteboard itself is visible only in `Drawing`, hidden in `ClickThroughWithToolbar` and closed in `Background`.

### 3.2 Drawing tools and style

| Tool      | Interaction                                                                                                                               |
| --------- | ----------------------------------------------------------------------------------------------------------------------------------------- |
| Arrow     | Press, drag, release. Straight shaft with a filled triangular head at the end point                                                       |
| Rectangle | Press, drag, release. Axis-aligned, stroked, normalized from any drag direction                                                           |
| Ellipse   | Same bounding-box model as Rectangle                                                                                                      |
| Pen       | Continuous sampling while the button is held. Smoothed path                                                                               |
| Text      | Click to place an inline text field, type, commit on Enter or focus loss. Becomes a static shape. Empty text commits nothing; Esc cancels |

Style: **4 fixed color swatches** (Red `#D40007`, Orange `#C54B00`, Yellow `#FEE000`, Green `#2A7350`) plus an optional **custom color** chosen in the OS color dialog (below); **weight** 1 to 20 (integer); **font size** 14 to 72 (integer; replaces weight while Text is active); **opacity** 10 to 100%. Style is fixed on each shape at creation; moving a slider or changing the color later never changes existing shapes (`C-TOOL-5`).

**Group opacity:** each shape is rendered as one group and then composited with its opacity, so overlapping parts of the same stroke (or an arrow's line and head) do not double-darken.

**Geometry rules (shared test vectors check these):**

- Arrow head length `L = 3.5 x weight + 8`; head half-angle 28 degrees. The head's two base points are at distance `L` from the tip, at 180 degrees plus or minus 28 degrees from the arrow direction. The shaft ends at the midpoint of the head's base.
- Pen smoothing: drop points closer than 1.5 DIP to the previous kept point; then build quadratic segments through the midpoints of consecutive points.
- Rectangles and ellipses are stored normalized (positive width and height).

Worked example (weight 4, start (100,100), end (200,150)): `L = 22`; head point A `(187.245, 132.075)`, head point B `(178.007, 150.551)`, shaft end `(182.626, 141.313)`.

**Palette and custom color (Roadmap Scenario 30; rules `C-COL-1` to `C-COL-6`).**

- **Four fixed swatches** with default shortcuts `1` to `4`. There is no ninth cell, no rainbow placeholder and no in-toolbar picker.
- **Click** selects the swatch's fixed color. **Double-click** opens the **native OS color dialog** initialized to that swatch's color (Windows: the system color dialog; macOS: the shared color panel with explicit **Done** and **Cancel**, 6.4.13). Confirming makes the chosen color the **current custom color** for the next annotation; cancelling applies no custom color (the click before the double-click may already have selected the fixed color). Live changes while the dialog is being adjusted are not required.
- **Format.** Stored as uppercase `#RRGGBB` in the sRGB color space in both apps. Hex parsing accepts `#RRGGBB`, `RRGGBB` and `#RGB` in any case; invalid input returns no value and never replaces the last valid color. A wide-gamut result from the dialog is converted to sRGB (clamped) before use; if conversion fails the last valid color stays. Alpha is never taken from the dialog: it stays under the opacity slider.
- **Check ink.** The ink drawn on a selected color is `#1A1300` or white, whichever has the higher WCAG contrast ratio against the color (ties go to dark). There is no custom cell that needs a check mark in this scenario.
- **Focus and input isolation.** While the dialog has focus, typing and navigation must never trigger drawing shortcuts: all Drawing-scope global registrations are suspended for the dialog's whole lifetime and restored on **every** exit path (confirm, cancel, Esc, window close, error) without overwriting an outer suspension. `Esc` closes only the dialog; cancelling never leaves Drawing. The dialog opens on the toolbar's display, above the overlays and toolbar (an intentional exception to "panels inside the toolbar window", see 3.5).
- **Persistence.** `colorIndex` is 0 to 3 for the fixed swatches and 8 for the custom color (a compatibility index); `customColor` holds the value. Index 8 with no valid `customColor` falls back to Red. `customColor` stays stored when a fixed swatch is selected later, so the last custom color is not lost (the Windows build currently clears it; see the gap list in 5.4.12).
- **Themes.** A theme change never changes a custom color or a fixed swatch.
- Worked cases (`custom-color.json`): `#ff6b00` and `FF6B00` parse to `#FF6B00`; `#f60` parses to `#FF6600`; `#GG0000` and `#12345` are rejected. Check ink: `#000000` gives white, `#808080` gives `#1A1300`, `#777777` gives white, `#FF6B00` gives `#1A1300`, `#1E3A8A` gives white, `#3E63DD` gives white. HSV helpers stay in Core and round-trip `#E5484D` within 1.

#### 3.2a Eraser tool (optional setting)

(Roadmap Scenario 31; rules `C-ERA-1` to `C-ERA-8`. This replaces the earlier Select, move and delete design. The planning ID `SEL-1` and the stored names `Select`, `ToolSelect` and `shapeSelection` are kept only for compatibility; the user-facing name is **Eraser**.)

Setting **Enable Eraser tool** (stored as `shapeSelection`, default **Off**; Settings > Drawing).

- **Visibility (`C-ERA-1`).** When Off there is no Eraser button and nothing is registered for its shortcut. When On, the Eraser button appears immediately after Text without a restart. Turning the setting Off while the Eraser is active switches the tool to Arrow (cancelling any unfinished erase gesture first). Ordinary drawing is unaffected.
- **Modes (`C-ERA-2`).** Right-clicking (secondary click) the Eraser button opens a menu with exactly two entries, **Erase by Shape** and **Erase by Pixel**, each with a leading check mark on the selected one. Exactly one entry is checked at all times; choosing the checked entry keeps it checked. **Shape is the default.** The choice is stored as `eraserMode` (`Shape` or `Pixel`) and survives a restart. The mode of a gesture is fixed when the pointer goes down.
- **Erase by Shape (`C-ERA-3`).** A left click on a shape removes only the **topmost** hit shape immediately; holding the button and dragging removes each shape the pointer meets. Each removal is its own undo step and Undo restores the shape at its original z-order position. A click on empty space does nothing, and releasing the button never removes a second, overlapping shape. Hit test (unchanged from the earlier design and shared by both apps): the topmost shape whose geometry is within `6 + weight / 2` DIP of the pointer; arrow = distance to the shaft and the two head edges; rectangle = distance to its four edges (the inside of an unfilled shape does not hit); ellipse = distance to a 64-segment polyline; pen = distance to the polyline through the kept points; text = measured text bounds inflated by 4 DIP.
- **Erase by Pixel (`C-ERA-4`).** A **20 DIP** circular eraser (radius 10) removes only the ink it touches, in every shape under the trail, including shapes underneath other shapes. A tap adds a disk; each pointer movement adds a **round-ended capsule** between the previous and the current sample, so a fast drag leaves no gaps. Cutouts are **transparent**: they are never painted white or in the background color, so the frozen or live background (or the whiteboard) shows through. Arrow, Rectangle, Ellipse, Pen and Text keep their ids, styles, z-order and un-erased geometry, and their remaining ink previews live while the gesture runs. Hits are tested against the **remaining ink** (filled areas, widened strokes, text glyph outlines, minus earlier cutouts), not against bounding boxes or the empty inside of an unfilled shape.
- **History (`C-ERA-5`).** One pixel gesture is **one** undo step: Undo restores all ink the gesture changed; Redo reapplies it. A gesture that touches no ink (empty space, or the empty inside of an unfilled shape) records nothing. Cancelling an unfinished gesture, changing the tool, disabling the setting or suspending input restores the preview (no history entry). `Esc` during a held pixel gesture cancels that gesture first; otherwise `Esc` exits Drawing (D11).
- **Displays and later marks (`C-ERA-6`).** An erase on display A (or on a whiteboard) changes only that surface's shapes. A mark drawn later across an erased area is fully visible: earlier cutouts belong only to the shapes they were applied to.
- **Export (`C-ERA-7`).** Save and Copy screenshot use the same cutouts at the display's physical scale; the erased area shows the captured background (or the board's white). The eraser ring and the context menu are overlay-only and never appear in an image.
- **Shortcut (`C-ERA-8`).** Default `E` in the Drawing scope, registered only while the setting is On. A stored old default `S` migrates to `E`; any other custom or unassigned binding is kept. The former Delete-selected action is unassigned and has no row in the shortcut editor.
- **Cursor.** A non-hit-testable ring of the eraser size follows the pointer in Erase by Pixel mode and is hidden when the pointer leaves, the mode changes, input is suspended or Drawing ends.
- There is no selection, no move, no resize, no dashed outline and no delete chip. `move-clamp.json` is retired.

### 3.3 History

- **One global history.** Undo removes the most recent mark on any display; Redo restores it; a new mark clears Redo; Clear all is one undo step; depth cap 200 commands (the oldest is dropped).
- Marks of a display that is unplugged are kept for the session and return when it reconnects.
- Undo, Redo and Clear all are unavailable (disabled) when there is nothing to do.
- **Per-display undo (optional).** Setting **Undo each display separately** (`perDisplayUndo`, default **Off**). When On, Undo, Redo and Clear all act on one **target display**: the display under the pointer when a shortcut is pressed, or the display that holds the toolbar when a toolbar button is clicked (fallback when the pointer position is unknown: the toolbar's display). Undo removes the most recent step of that display; Redo restores that display's last undone step; a new mark clears only that display's Redo; the depth cap of 200 applies **per display**; Clear all clears only the target display and is one undo step for it (its tooltip reads "Clear this display"). Marks **and history** of an unplugged display return with it. Changing the setting **resets** Undo and Redo on every display (marks stay) and shows a message.
- **Whiteboard.** While a whiteboard is open and visible (3.15), Undo, Redo and Clear all act on **the whiteboard's own history** (depth 200), in either undo mode.
- **Eraser.** Erase by Shape records one command per removed shape; Erase by Pixel records **one** command per gesture holding the before and after value of every shape it changed (3.2a). Eraser commands carry the display (or board) of the shapes they affect and are routed exactly like any other command, in both undo modes.

### 3.4 Displays and overlays

- Every connected display always has an overlay window that covers the **whole monitor** (D7).
- Overlay windows are hidden from the taskbar / Dock and from the window switcher; they do not take focus except during text editing.
- **Hot-plug:** adding a display creates its overlay in the current mode; removing one closes its overlay (marks kept); changes are merged by a 300 ms debounce.
- If the display holding the toolbar disappears, the toolbar moves to the primary display.
- Display ids are stable across reconnects (D15). Names are friendly where the OS gives one, else "Display N".
- Layer order, bottom to top: overlays, toolbar, dialogs. All stay above normal windows.

### 3.5 Toolbar

- Its own window (D8). Drag handle moves it across monitors with the OS's own window drag.
- Content: drag handle, 5 tool buttons (6 when the Eraser is enabled: Eraser after Text, with a right-click menu for its two modes), 4 color swatches (double-click opens the native color dialog), Undo, Redo, Clear all, Save screenshot, **Copy screenshot**, click-through toggle (eye), freeze-background toggle (snowflake), Settings (gear), Hide toolbar, Quit; plus a **Board color** button, an **Add image** button and a **Move and resize images** toggle that are shown only while a whiteboard is visible (3.15, 3.17). Settings panel: Weight (or Font size) and Opacity sliders with live numeric readouts.
- Layout: horizontal (default) or vertical; the handle rotates 90 degrees in vertical; the panel sits below (horizontal) or beside (vertical).
- In ClickThroughWithToolbar the toolbar dims; after an idle time it collapses to a dot that expands on hover.
- A tooltip on each button shows the current shortcut. Every control has an accessibility name.
- The whiteboard has **no toolbar button and no chooser**: it is opened from Settings (3.10, 3.15), and the toolbar follows it to the board's display. The **native color dialog** (3.2, also used for the board color) is the one deliberate exception to the layer order of 3.4: it is an OS window, so each app must place it on the toolbar's display and above the overlays and toolbar, and give it keyboard focus without disturbing Drawing. The snowflake and Refresh are disabled while Live background is On (3.8a).
- The saved position stores a display id plus an offset; on restore it is clamped into a connected display.
- A small chip near the pointer shows the active tool's current shortcut letter (the remapped one) in Drawing states; it never intercepts input.

### 3.6 Shortcuts

Scopes: `Always` (Quick Annotate, click-through toggle) and `Drawing` (everything else). In `ClickThroughWithToolbar` the Drawing scope is **not** registered, so keys reach the app the user is working in.

| Action                                            | Scope                               | Windows default         | macOS default      |
| ------------------------------------------------- | ----------------------------------- | ----------------------- | ------------------ |
| Tool: Arrow, Rectangle, Ellipse, Pen, Text        | Drawing                             | `A`, `R`, `C`, `P`, `T` | same               |
| Tool: Eraser (only when the Eraser setting is On) | Drawing                             | `E`                     | `E`                |
| Color 1 to 4                                      | Drawing                             | `1` to `4`              | same               |
| Undo                                              | Drawing                             | `Ctrl+Z`                | `Cmd+Z`            |
| Redo                                              | Drawing                             | `Ctrl+Shift+Z`          | `Cmd+Shift+Z`      |
| Clear all                                         | Drawing                             | `Ctrl+Shift+Del`        | `Cmd+Shift+Delete` |
| Toggle layout                                     | Drawing                             | `Ctrl+Shift+L`          | `Cmd+Shift+L`      |
| Toggle frozen background                          | Drawing                             | unassigned              | unassigned         |
| Refresh background                                | Drawing                             | unassigned              | unassigned         |
| Exit Drawing (to Background)                      | Drawing                             | `Esc`                   | `Esc`              |
| Toggle click-through                              | Always                              | `Ctrl+Shift+A`          | `Cmd+Shift+A`      |
| Quick Annotate                                    | Always                              | unassigned              | unassigned         |
| Open Settings                                     | Only while a Drona window has focus | `Ctrl+,`                | `Cmd+,`            |

While a pixel-erase gesture is held, `Esc` cancels that gesture first (3.2a). The Eraser row is listed in the editor only while the setting is On. The former rows for Delete selected shape and Colors 5 to 8 no longer exist; older settings files are migrated (3.11).

Rules: no duplicate bindings (offer swap or cancel); reserved OS combos are rejected (Windows: `Alt+F4`, `Alt+Tab`, `Win+*`, `Ctrl+Alt+Del`; macOS: `Cmd+Q`, `Cmd+Space`, `Cmd+Tab`); reset to defaults; re-registering one action never needs a restart; if the OS refuses a combo (already taken), show a clear message and keep the old binding. While the editor records a key, all global registrations are suspended.

### 3.7 Tray / menu-bar, background mode, Quick Annotate

- Icon menu: Quick Annotate, Show Toolbar, Settings, About, Quit. A single click on the icon toggles Quick Annotate; the menu opens on right-click (Windows) or secondary click (macOS).
- Background mode has no taskbar button / Dock icon and no window switcher entry.
- Quick Annotate starts Drawing with the last-used tool and style, **without showing the toolbar**. Show Toolbar is a separate action. Hiding the toolbar again returns to the state before it was shown.
- Single instance: a second launch makes the first show its toolbar, then exits.
- There is no main window; the app only quits through Quit.

### 3.8 Frozen background (video fix)

On entering a Drawing state, when the setting **Freeze background while drawing** is On (default decided by the PO, Q8) and **Live background** (3.8a) is Off, each display that does not show a whiteboard is captured once (without Drona's own windows) and the image is shown as an opaque layer beneath the annotations. This avoids the black picture that appears when a transparent overlay covers hardware-accelerated video.

**What the user sees:** everything behind the overlay looks **paused**, not only video: animations, clocks, scrolling, live terminal output and video-call tiles all stop updating for as long as that display stays in a Drawing state. This is a deliberate, visible behavior change, which is why it is a setting and not hard-wired:

- **Setting:** Settings > Drawing > "Freeze background while drawing" (On or Off), stored as `frozenBackground`.
- **Toolbar toggle:** a snowflake button switches the same stored value. Off means the overlay stays transparent and live content keeps moving (video may go black on some GPUs).
- **Refresh:** the action "Refresh background" (Drawing scope, unassigned by default) re-captures without leaving Drawing. Leaving and re-entering Drawing (the "Done" toggle) also re-captures, so stepping through slides refreshes the picture.
- **First-use hint:** the first time Drawing starts, a one-time message explains that the screen is frozen while drawing and how to turn it off.
- Leaving Drawing releases the bitmap and shows live content again (a playing video appears caught up; sound is unaffected throughout).
- Input on a display is ignored until its frozen layer is ready. If capture is unavailable (for example permission denied on macOS), drawing still works without it.
- Drona's own windows are excluded from the capture, so existing marks are not baked into the bitmap and Undo still works on them.
- Target: capture under 100 ms at 1080p and under 250 ms at 4K.

### 3.8a Live background (optional setting)

Setting **Live background (no freeze)** (`liveBackground`, default **Off**), in Settings > Drawing. It exists for users who find the frozen picture disruptive but still need video not to go black.

- **Policy (`BackgroundPolicy.Resolve(frozen, live, boardOpen, liveAvailable)`)**, identical in both apps and covered by `shared/test-vectors/background-policy.json`: a display with a whiteboard gets `Board`; else Live On and available gives `Live`; Live On but unavailable gives `Frozen` if the freeze setting is On, else `Transparent`; Live Off gives `Frozen` if the freeze setting is On, else `Transparent`. **Live wins over Freeze**; the freeze setting keeps its stored value.
- **What the user sees:** content behind the marks keeps moving; hardware video is not black. The snowflake and Refresh are disabled with the tooltip "Live background is on".
- **How:** the technique is decided by a research spike (Roadmap Scenario 35): a continuous capture mirror shown under the marks (Drona's own windows excluded), or a different overlay composition that does not blacken video. The contract only fixes the visible result and the policy.
- **Lifecycle:** starts when a display enters a Drawing state, stops and releases everything when it leaves, when a whiteboard opens on it, on display removal, or on any error. Input waits only for the first frame.
- **Failure:** if the live source is unavailable or fails, fall back as the policy says, show one message, and keep drawing.
- **Own windows never appear** in the live picture (no feedback, no doubled marks). Protected (DRM) video may show black; this is an OS limit.
- **Windows caveat:** hiding Drona's windows from capture for the whole session would also hide the marks from people watching a screen share (RW9). If no candidate avoids that, the setting is not shipped on Windows and the difference is recorded in `docs/PARITY.md`.
- **Status (2026-10-13):** Windows builds candidate A (DXGI live mirror, `DxgiLiveCapture` and `LiveBackgroundService`); the screen-share viewer check is **not** done and viewers are expected not to see the marks, so the setting stays Off by default with that limit written in its Settings text, and the gate stays open (`docs/DECISIONS.md`, `docs/PARITY.md`).
- Targets (to validate): added CPU under about 8% and GPU under about 10% at 1080p and 30 frames per second; ink latency unchanged.

### 3.9 Export

"Save screenshot" captures the display (own windows excluded), draws that display's shapes on top at the display's physical resolution, and writes a PNG to `Pictures/Drona` named `Drona_yyyyMMdd_HHmmss_<display>.png`. Success and failure are shown in the toolbar. Encoding and writing run off the UI thread.

**Copy screenshot** uses exactly the same display choice, capture, exclusions and compositing as Save screenshot and puts the image (PNG, display's physical resolution) on the system clipboard instead of writing a file. A locked clipboard is retried briefly (about 3 tries over 300 ms) before an error message. The app never reads the clipboard.

When a **whiteboard** is open on the display, both buttons skip the screen capture: the image is the board color plus its marks, and no permission is involved (3.15).

### 3.10 Settings dialog and About

Sections, in order: **General** (Launch at login, 3.16), **Shortcuts** (full editor), **Appearance** (System, Light, Dark), **Layout** (Horizontal, Vertical), **Drawing** (Freeze background while drawing; Live background (no freeze); Enable Eraser tool; Undo each display separately: each On or Off), **Whiteboard** (display dropdown, Open board, Close board, the board color and Add image: 3.15, 3.17), **About** (name, icon, version, build, copyright, bundled open-source notices, and the **Export diagnostics** button, see 3.13). There is no Screens section. The theme affects the toolbar and dialogs, not the four annotation swatches or a custom color.

### 3.11 Persistence (`settings.json`)

Schema: `shared/schemas/settings.schema.json`. Example:

```json
{
  "schemaVersion": 1,
  "tool": "Arrow",
  "colorIndex": 0,
  "customColor": null,
  "weight": 4,
  "fontSize": 24,
  "opacity": 1.0,
  "toolbar": {
    "layout": "Horizontal",
    "displayId": "<stable id>",
    "x": 24,
    "y": 90
  },
  "theme": "System",
  "frozenBackground": true,
  "liveBackground": false,
  "shapeSelection": false,
  "eraserMode": "Shape",
  "perDisplayUndo": false,
  "boardColor": "#FFFFFF",
  "shortcuts": {
    "ToolArrow": "A",
    "Undo": "Ctrl+Z",
    "ToggleQuickAnnotate": null
  }
}
```

Rules: writes are debounced (about 500 ms) and atomic (temp file, then replace). Unknown fields are ignored; missing fields take defaults; older `schemaVersion` values are migrated. A corrupt file is renamed `settings.json.bak` and defaults are used. `colorIndex` is 0 to 3 for the four fixed swatches and 8 for the custom color (with no valid `customColor`, Red is used); any other value, including 4 to 7 from the earlier eight-swatch palette, resolves to Red. `customColor` is `#RRGGBB` or null and is kept when a fixed swatch is selected. `shapeSelection` is the stored name of **Enable Eraser tool** (kept for compatibility). `eraserMode` is `Shape` or `Pixel`; missing or unknown values mean `Shape`. Stored tool and action ids `Select` and `ToolSelect` mean Eraser. When older shortcut maps are loaded, a stored default `S` for the Eraser migrates to `E`, other Eraser bindings are kept, and `DeleteSelected` and `Color5` to `Color8` entries are dropped. The new boolean settings default to false. `boardColor` is the whiteboard's color as `#RRGGBB` (default `#FFFFFF`, stored in upper case; any other value means white); the board itself and its marks are never stored. **Launch at login is not stored** (3.16). Modifiers are stored as `Ctrl`, `Shift`, `Alt`, `Cmd` in both apps (macOS shows `Cmd` and `Option` with symbols in the UI only).

### 3.12 Privacy and offline

No network code or permission. No telemetry. Frozen backgrounds live only in memory. A PNG is written, or an image is placed on the clipboard, only when the user asks for it; the app never reads the clipboard. Whiteboards and all marks live only in memory. Pictures added to a whiteboard (3.17) are read only from files the user picks, live only in memory, and are never written anywhere; an unsafe SVG that could reach another resource is rejected. Logs and diagnostics are local, and are shared only if the user chooses to export and send them (3.13); they never contain screen content or typed text.

### 3.13 Diagnostics (local only)

Because there is no telemetry, field bugs are found only through user reports. Local diagnostics make those reports useful, without any network access.

- **Log:** a rotating local file (for example 5 files of 1 MB) in the app-data folder.
- **Logged:** app version and build; OS version and CPU architecture; the display list at start and after every change (with a short hash instead of the raw device identifier); every mode transition; hotkey registration results (action name and success or error code, never key presses); capture timings and failures; capture-exclusion on and off events; memory samples every 60 seconds; unhandled exceptions with stack traces.
- **Never logged:** screen content, typed text, window titles of other apps, file names or paths of the user's documents, key presses.
- **Self-checks** (run at start, after display changes, and every few minutes): each overlay rectangle equals its display rectangle (tolerance 1 pixel); the overlay count equals the display count; the number of active hotkey registrations equals what the current mode expects; no unexpected leftover windows. A failure is written as a warning with the expected and actual values. In debug builds a failure is an assertion.
- **Export:** Settings > About > **Export diagnostics...** shows what will be included, then writes one file through a save dialog. The user sends it by hand. Nothing is uploaded.

### 3.14 Contract rule index

Each rule below has a stable ID. Tests in both apps tag themselves with the IDs they cover by a comment line `// contract: C-XXXX-N` (the same text in C# and Swift). A CI check fails if any rule has no test in a platform that is active (4.4). The machine-readable list is `shared/contract/rules.json`.

| ID        | Rule                                                                                                                                            | Section |
| --------- | ----------------------------------------------------------------------------------------------------------------------------------------------- | ------- |
| C-MODE-1  | The transition table                                                                                                                            | 3.1     |
| C-MODE-2  | The effects of each state (overlay input, toolbar, hotkey scope, frozen background)                                                             | 3.1     |
| C-MODE-3  | Hiding the toolbar returns to the state before it was shown                                                                                     | 3.1     |
| C-TOOL-1  | Arrow geometry (head length `3.5 x weight + 8`, 28 degrees, shaft end)                                                                          | 3.2     |
| C-TOOL-2  | Rectangles and ellipses are normalized                                                                                                          | 3.2     |
| C-TOOL-3  | Pen smoothing (1.5 DIP decimation, quadratic midpoints)                                                                                         | 3.2     |
| C-TOOL-4  | Style ranges are clamped                                                                                                                        | 3.2     |
| C-TOOL-5  | Style is fixed on each shape at creation (a later color change, including a custom color, never changes it)                                     | 3.2     |
| C-TOOL-6  | Group opacity (no double-darkening)                                                                                                             | 3.2     |
| C-TOOL-7  | Text commits on Enter or focus loss; empty commits nothing; Esc cancels                                                                         | 3.2     |
| C-COL-1   | Custom color parsing and formatting (`#RRGGBB`, `RRGGBB`, `#RGB`; invalid input rejected)                                                       | 3.2     |
| C-COL-2   | The custom color and its selection persist (`colorIndex` 8; fixed swatches 0 to 3); a missing value falls back to Red                           | 3.2     |
| C-COL-3   | The check-mark ink is the one with the higher contrast ratio (ties go to dark)                                                                  | 3.2     |
| C-COL-4   | Exactly four fixed swatches with the listed hex values and default shortcuts `1` to `4`; no custom cell                                         | 3.2     |
| C-COL-5   | Click selects a fixed color; double-click opens the native dialog; Done applies a custom color, Cancel applies none                             | 3.2     |
| C-COL-6   | Native dialog input never triggers drawing shortcuts; suspension is balanced on every exit; cancel stays in Drawing                             | 3.2     |
| C-ERA-1   | The Eraser and its shortcut exist only while the setting is On; Off while active falls back to Arrow                                            | 3.2a    |
| C-ERA-2   | Right-click menu has exactly two entries, exactly one checked; default Shape; `eraserMode` persists                                             | 3.2a    |
| C-ERA-3   | Shape mode removes only the topmost hit per click (drag removes each met); per-shape undo restores z-order                                      | 3.2a    |
| C-ERA-4   | Pixel mode: 20 DIP circle, continuous capsules, all touched shapes, transparent cutouts, ids/styles/order kept                                  | 3.2a    |
| C-ERA-5   | One pixel gesture is one undo step; empty gestures record nothing; cancel and suspend restore the preview                                       | 3.2a    |
| C-ERA-6   | An erase affects only its own display or board; later marks over an erased area are unaffected                                                  | 3.2a    |
| C-ERA-7   | Exports and copies include the cutouts; the eraser ring and menu are never exported                                                             | 3.2a    |
| C-ERA-8   | Default `E`; old default `S` migrates; Delete-selected is unassigned with no editor row                                                         | 3.2a    |
| C-HIST-1  | Undo removes the most recent mark on any display                                                                                                | 3.3     |
| C-HIST-2  | A new mark clears Redo                                                                                                                          | 3.3     |
| C-HIST-3  | Clear all is one undo step                                                                                                                      | 3.3     |
| C-HIST-4  | Depth cap of 200 commands                                                                                                                       | 3.3     |
| C-HIST-5  | Marks of an unplugged display return when it reconnects                                                                                         | 3.3     |
| C-HIST-6  | With per-display undo On, Undo, Redo and Clear all act on the target display only                                                               | 3.3     |
| C-HIST-7  | Changing the per-display undo setting resets Undo and Redo (marks stay)                                                                         | 3.3     |
| C-HIST-8  | Per display: Redo cleared per display, depth cap 200 per display, history returns with the display                                              | 3.3     |
| C-DISP-1  | One overlay per display covers the whole monitor                                                                                                | 3.4     |
| C-DISP-2  | Hot-plug creates and removes overlays, debounced 300 ms                                                                                         | 3.4     |
| C-DISP-3  | The toolbar moves to the primary display if its display disappears                                                                              | 3.4     |
| C-DISP-4  | Display ids are stable; names fall back to "Display N"                                                                                          | 3.4     |
| C-DISP-5  | Layer order: overlays, toolbar, dialogs                                                                                                         | 3.4     |
| C-TBR-1   | The toolbar is its own window and never click-through                                                                                           | 3.5     |
| C-TBR-2   | Horizontal and vertical layouts                                                                                                                 | 3.5     |
| C-TBR-3   | Idle collapse in click-through with toolbar                                                                                                     | 3.5     |
| C-TBR-4   | The saved toolbar position is clamped into a connected display                                                                                  | 3.5     |
| C-TBR-5   | The cursor chip shows the remapped letter and never intercepts input                                                                            | 3.5     |
| C-KEY-1   | The Drawing scope is registered only in Drawing states                                                                                          | 3.6     |
| C-KEY-2   | Default bindings per OS                                                                                                                         | 3.6     |
| C-KEY-3   | Duplicate and reserved combos are rejected                                                                                                      | 3.6     |
| C-KEY-4   | Recording a shortcut suspends all global registrations                                                                                          | 3.6     |
| C-KEY-5   | Rebinding needs no restart; an OS refusal keeps the old binding                                                                                 | 3.6     |
| C-TRY-1   | Icon click toggles Quick Annotate; the menu has the five items                                                                                  | 3.7     |
| C-TRY-2   | Quick Annotate starts drawing with the last style and no toolbar                                                                                | 3.7     |
| C-TRY-3   | Single instance                                                                                                                                 | 3.7     |
| C-FRZ-1   | Frozen background is captured on entering Drawing and released on leaving (when the setting is On)                                              | 3.8     |
| C-FRZ-2   | Input is ignored until the frozen layer is ready                                                                                                | 3.8     |
| C-FRZ-3   | If capture fails, drawing still works                                                                                                           | 3.8     |
| C-FRZ-4   | The setting, the toolbar toggle and Refresh work as described                                                                                   | 3.8     |
| C-LIVE-1  | `BackgroundPolicy` picks Board, Live, Frozen or Transparent as in 3.8a; Live wins over Freeze                                                   | 3.8a    |
| C-LIVE-2  | The live feed excludes Drona's windows and is released on leaving Drawing                                                                       | 3.8a    |
| C-LIVE-3  | If the live source fails or is unavailable, fall back per the policy and keep drawing                                                           | 3.8a    |
| C-LIVE-4  | `liveBackground` defaults to Off and round-trips; snowflake and Refresh are disabled while On                                                   | 3.8a    |
| C-EXP-1   | Export file name, folder and off-UI-thread writing                                                                                              | 3.9     |
| C-EXP-2   | Export draws the shapes at the display's physical resolution                                                                                    | 3.9     |
| C-EXP-3   | Copy screenshot puts the same image Save would write on the clipboard and writes no file                                                        | 3.9     |
| C-SET-1   | The settings sections: General, Shortcuts, Appearance, Layout, Drawing, Whiteboard, About (no Screens section)                                  | 3.10    |
| C-SET-2   | Persistence is atomic, debounced and migrates old versions; corrupt files are backed up                                                         | 3.11    |
| C-SET-3   | Themes (System, Light, Dark); the swatches never change                                                                                         | 3.10    |
| C-SET-4   | The new settings (`liveBackground`, `shapeSelection`, `eraserMode`, `perDisplayUndo`, `customColor`, `boardColor`) default and round-trip       | 3.11    |
| C-LOGIN-1 | Launch at login is Off by default and is never turned on without a user action                                                                  | 3.16    |
| C-LOGIN-2 | The switch shows the OS's real state; a user-disabled entry is shown as Off and never re-enabled                                                | 3.16    |
| C-LOGIN-3 | A login start is silent: Background only, no toolbar, no window                                                                                 | 3.16    |
| C-WB-1    | A whiteboard opens on exactly the chosen display; other displays are unaffected                                                                 | 3.15    |
| C-WB-2    | Only one whiteboard exists at a time; choosing another display moves it                                                                         | 3.15    |
| C-WB-3    | The whiteboard has its own marks and history; Undo, Redo, Clear all act on it while it is open                                                  | 3.15    |
| C-WB-4    | Visible only in Drawing; hidden in click-through; closed in Background; content kept for the session                                            | 3.15    |
| C-WB-5    | A removed display closes its whiteboard; the marks return with the display                                                                      | 3.15    |
| C-WB-6    | Screenshots of a whiteboard display use the board and its marks, with no screen capture                                                         | 3.15    |
| C-IMG-1   | A picture can be added only while a whiteboard is visible; one Undo step; an unsupported, damaged or too large file adds nothing                | 3.17    |
| C-IMG-2   | A new picture is centered, fitted to at most 60% of the board and never enlarged, aspect ratio kept                                             | 3.17    |
| C-IMG-3   | Pointer-down selects the topmost picture; dragging moves it, keeping at least 24 DIP on the board; one Undo step per gesture                    | 3.17    |
| C-IMG-4   | A corner handle resizes with the aspect ratio kept and the opposite corner fixed; smallest side 24 DIP                                          | 3.17    |
| C-IMG-5   | Pictures follow the board: hidden in click-through, kept when it closes, removed by Clear all and the Eraser, in board screenshots, never saved | 3.17    |
| C-IMG-6   | Unsafe SVG (DOCTYPE, script, foreignObject, external link) is rejected; no network access; the clipboard is never read                          | 3.17    |
| C-DIAG-1  | The local log records what is listed and never content                                                                                          | 3.13    |
| C-DIAG-2  | The self-checks run and write warnings                                                                                                          | 3.13    |
| C-DIAG-3  | Export diagnostics writes a redacted local file and sends nothing                                                                               | 3.13    |
| C-PRIV-1  | No network code or permission                                                                                                                   | 3.12    |

**Retired in v0.3:** `C-SEL-1` to `C-SEL-5` (Select tool) are replaced by `C-ERA-1` to `C-ERA-8`. `shared/contract/rules.json` and the `// contract:` tags in existing tests must change in the same pull request, otherwise the coverage check in 4.4 fails or silently loses coverage.

### 3.15 Whiteboard

(Placed after the rule index so existing section numbers stay stable. Rules `C-WB-1` to `C-WB-6`.)

- **Entry:** a **Whiteboard** section in Settings (3.10), after Drawing. It has a **Display** dropdown listing every connected display by its friendly name (3.4), with "Primary" and (with two or more displays) "Toolbar is here" hints, an **Open board** button, and a **Close board** button shown only while a board is open. **Open board** opens the board on the chosen display only, closes Settings, brings the app into `Drawing` if it was in Background, Quick Drawing or click-through (so the toolbar is available) and moves the toolbar to the board's display. Choosing another display and pressing **Open board** again **moves** the board. A chosen display that has been unplugged is refused with a message and the list is refreshed. There is no board without the toolbar: Hide toolbar closes it.
- **Board color:** the color of the board, white (`#FFFFFF`) by default and the same in both themes. It is changed in the Settings section (**Choose color...** opens the native color dialog, four presets, and a live preview) or, while a board is visible, with the toolbar's **Board color** button (the same native dialog). It applies to the open board at once, is used by screenshots, and is stored as `boardColor` (3.11).
- **Surface:** an opaque layer of the board color (default `#FFFFFF`, 3.11) exactly covering that display's overlay, beneath the marks. No capture, frozen background or live background runs for that display (none is started for it, and input never waits for one); other displays keep their own mode.
- **Marks and history:** the board has its own marks per display and its own history (depth 200). While a board is open and visible, Undo, Redo and Clear all act on it (3.3). The Eraser works on board shapes, and its commands go to the board's history. **Pictures** can also be added to a board (3.17).
- **Visibility:** visible in `Drawing`; **hidden** (content kept) in `ClickThroughWithToolbar` so the screen is usable; **closed** on the way to `Background` (Esc, Hide toolbar, Quick Annotate off). Opening a board on the same display later in the same session restores its marks.
- **Hot-plug:** if the board's display is removed the board closes with a message; its marks return when the display returns (the toolbar moves to the primary display as in 3.4).
- **Export:** Save and Copy screenshot for a display that has a visible board use the board color plus its marks and need no screen capture or permission.
- **Never saved:** a board exists only in memory and disappears when the app quits. Only the board color is stored (`boardColor`, 3.11).
- Test vectors: `shared/test-vectors/whiteboard.json` (open, draw, toggle click-through, Esc, reopen, move, unplug and replug, hide toolbar, Quick Drawing, board color).

### 3.16 Launch at login

(Rules `C-LOGIN-1` to `C-LOGIN-3`.)

- A switch in Settings > General, **default Off**. The app never enables it by itself (not at first run, not after an update).
- The switch always shows the **OS's real state**, read each time the page opens. It is not stored in `settings.json`. States: Disabled, Enabled, Disabled by the user in the OS (shown as Off, with a note and a button that opens the OS startup page), Disabled by policy, Unavailable (switch disabled with a reason). The app never re-enables an entry the user turned off.
- A login start is silent: Background mode, only the tray or menu-bar icon, no toolbar, no window, no dialog (the one-time Windows 11 tray hint is skipped).
- Windows: direct build uses the per-user `Run` registry key (and reads the `StartupApproved` state); the Store (MSIX) build uses a manifest `StartupTask` (`Enabled="false"` by default). macOS: `SMAppService.mainApp`. No network, no new permission, no extra entitlement.

### 3.17 Images on the whiteboard

(Placed after 3.16 so existing section numbers stay stable. Rules `C-IMG-1` to `C-IMG-6`; Roadmap Scenario 36.)

- **What:** picture files added to a **whiteboard** (3.15) as board objects: PNG, JPEG, BMP, GIF (first frame), TIFF, ICO and SVG. A picture is an `ImageShape` in the board's ordered shape list, so it has the board's history, z-order, Clear all and Eraser behavior. It is never added to the screen layer, and there is no picture without a visible board.
- **Adding:** the toolbar's **Add image** button (shown only while a board is visible) and Settings > Whiteboard > **Add image...** (enabled only while a board is open; Settings closes afterwards) open the OS file dialog (several files allowed, a filter for the supported types). The file is read and decoded **off the UI thread**. A new picture is **centered** on the board's display at its natural size but at most **60%** of the board's width and height (never enlarged), aspect ratio kept, on top of the existing marks, and **selected**; several files are cascaded by 24 DIP. Each picture is one Undo step. On success the toolbar status shows "Added {name}." (one file) or "Added {n} pictures." (several); a file that fails never stops the others. Nothing is added, and the toolbar status shows "Couldn't add the image: {reason}.", when the file is not an image, is damaged, is over **25 MB**, is an unsafe SVG, or would be the **21st** picture on that board display.
- **Select, move, resize:** a toolbar toggle, **Move and resize images**, turns the **image edit mode** on (it also turns on after adding). While it is on, drawing is paused: pointer-down on a picture selects the topmost picture under the pointer (the whole filled rectangle is hit) and shows an outline with four corner handles (10 DIP, 14 DIP hit area); pointer-down on an empty board clears the selection. Dragging the body **moves** the picture, keeping at least 24 DIP of it on the board. Dragging a corner handle **resizes** it: the opposite corner stays fixed and the aspect ratio is kept (the scale is the larger of the two ratios, so the picture follows the pointer's farther axis); the smallest side is 24 DIP; a pointer that crosses the fixed corner gives the smallest size. The picture follows the pointer live; the gesture is **one** Undo step; an interrupted gesture (mouse capture lost, mode off, board hidden, input suspended) restores the original rectangle and records nothing. The mode is **not stored**: it turns off when a drawing tool, a color or the Eraser is chosen, and when the board is hidden or closed.
- **With other tools:** with the mode off, marks can be drawn over pictures. The Eraser in **shape** mode deletes a whole picture (topmost hit, one Undo step); in **pixel** mode it leaves pictures untouched. Clear all removes pictures with the marks (one Undo step). Rotating, cropping, re-styling and multi-select are not offered.
- **Visibility:** pictures follow the board (3.15): hidden in click-through, kept in memory when the board closes (Esc, Hide toolbar, Background) or its display is unplugged, shown again when the board returns. A restart keeps none; **nothing is written to disk**.
- **Export:** Save and Copy screenshot of a board display include the pictures at the display's physical resolution (SVG is drawn as vectors at that scale) through the same composition path as the marks; the selection outline and handles are overlay-only and never appear in an image.
- **Safety and privacy:** the app opens only files the user chooses in the dialog. It **never reads the clipboard** and has no paste or drag-and-drop entry (3.12). An SVG is scanned with a DTD-prohibiting XML reader **before** it is parsed: a `DOCTYPE`, a `script` or `foreignObject` element, or any `href` or `xlink:href` that is not an internal `#id` or an embedded `data:` image is rejected, so no external resource can be loaded and no network request is made.
- **Memory:** each picture keeps its original bytes once (at most 25 MB) plus one decoded copy, created on the first draw and shared by every use: a raster is decoded with at most 4096 pixels on its long side; an SVG is kept as a frozen drawing. Everything is released when the app quits.
- **Limits:** 25 MB per file; 20 pictures per board display; decode cap 4096 px; smallest side 24 DIP; placement fraction 0.6; cascade 24 DIP.
- Test vectors: `shared/test-vectors/board-images.json` (placement, move clamp, corner resize).

---

## 4. Parity Kit (Shared Folder)

### 4.1 Repository layout

```
DronaAnnotator/
├── README.md
├── docs/                         # TECH_SPEC.md, ROADMAP.md, DESIGN.md, DECISIONS.md, PARITY.md, PARITY-PENDING.md (generated), qa/ (checklists, records/)
├── shared/                       # THE CONTRACT: no app code
│   ├── contract/
│   │   └── rules.json            # machine-readable list of the rule IDs in 3.14
│   ├── phase.json                # {"windows": "active", "macos": "pending"}: which apps are being built
│   ├── schemas/
│   │   └── settings.schema.json
│   ├── test-vectors/
│   │   ├── geometry.json
│   │   ├── pen-smoothing.json
│   │   ├── history-sequences.json
│   │   ├── mode-transitions.json
│   │   ├── shortcuts.json
│   │   ├── hit-testing.json         # Eraser, Erase by Shape hits (3.2a)
│   │   ├── eraser-segments.json     # proposed: segment generation and no-op rules (3.2a)
│   │   ├── custom-color.json        # parse, check ink, HSV; four fixed swatches (3.2)
│   │   ├── whiteboard.json          # 3.15
│   │   ├── board-images.json        # 3.17
│   │   ├── background-policy.json   # 3.8a
│   │   └── settings/             # v0.json, v1.json, corrupt.json (migration inputs and expected outputs)
│   ├── design/
│   │   └── tokens.json           # colors, sizes, fonts, light and dark sets
│   └── tools/
│       ├── gen-tokens-xaml.py    # tokens.json -> windows/.../Tokens.Light.xaml, Tokens.Dark.xaml
│       ├── gen-tokens-swift.py   # tokens.json -> macos/.../Tokens.swift
│       ├── parity-guard.py       # vector hash pinning and phase rules (4.3)
│       └── check-contract-coverage.py   # every rule ID in rules.json has a test per active app (4.3)
├── windows/                      # WINDOWS APP (C# + WPF), section 5.2
└── macos/                        # MACOS APP (Swift), section 6.2
```

### 4.2 Test vectors (read by both apps' unit tests)

| File                     | Content                                                                                                                                                                                                | Used to check                              |
| ------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ | ------------------------------------------ |
| `geometry.json`          | Arrow head points, rectangle normalization, style clamping                                                                                                                                             | Same numbers in both apps (tolerance 0.01) |
| `pen-smoothing.json`     | Input points and the expected kept points and segment control points                                                                                                                                   | Same decimation and smoothing              |
| `history-sequences.json` | Sequences of commit, delete, erase pixels, undo, redo, clear across displays, with the expected shape ids per display after each step; cases with `perDisplayUndo` and a `target` display              | Global and per-display undo behavior       |
| `hit-testing.json`       | Shapes in z-order, a pointer point and the expected topmost shape id (or none), for Erase by Shape. `move-clamp.json` is retired                                                                       | Eraser shape-mode hit test                 |
| `custom-color.json`      | Hex parse and format cases, check-mark ink cases (including the four fixed swatches), HSV round trip                                                                                                   | Palette and custom color                   |
| `eraser-segments.json`   | **Proposed (add when `C-ERA` rules are reconciled).** Pointer samples and the expected erased segments (a tap is a disk, a move is a capsule, radius 10), plus no-op gestures that must record nothing | Pixel-mode segment generation              |
| `whiteboard.json`        | Steps (open, draw, toggle click-through, Esc, reopen, move, unplug and replug, hide toolbar, board color) with the expected board state after each                                                     | Whiteboard rules                           |
| `board-images.json`      | Placement, move clamp and corner resize cases with the expected rectangles                                                                                                                             | Whiteboard picture rules                   |
| `background-policy.json` | Inputs (freeze, live, board, live available) and the expected strategy                                                                                                                                 | `BackgroundPolicy`                         |
| `mode-transitions.json`  | The table in 3.1 plus the effects                                                                                                                                                                      | Mode controller                            |
| `shortcuts.json`         | Duplicate, reserved and parse/format cases; defaults per OS                                                                                                                                            | Shortcut model                             |
| `settings/*`             | Old settings files and the expected migrated result                                                                                                                                                    | Migration                                  |

Example entries:

```json
// geometry.json (excerpt)
{
  "arrowHead": [
    { "start": [100, 100], "end": [200, 150], "weight": 4,
      "expected": { "headLength": 22.0, "pointA": [187.245, 132.075],
                    "pointB": [178.007, 150.551], "shaftEnd": [182.626, 141.313] } },
    { "start": [0, 0], "end": [100, 0], "weight": 1,
      "expected": { "headLength": 11.5, "pointA": [89.846, -5.399],
                    "pointB": [89.846, 5.399], "shaftEnd": [89.846, 0.0] } }
  ],
  "rectNormalize": [
    { "a": [200, 150], "b": [100, 100], "expected": { "x": 100, "y": 100, "width": 100, "height": 50 } }
  ],
  "styleClamp": [
    { "input": { "opacity": 0.01, "weight": 99, "fontSize": 3 },
      "expected": { "opacity": 0.1, "weight": 20, "fontSize": 14 } }
  ]
}

// mode-transitions.json (excerpt)
{ "transitions": [
    { "from": "Background", "event": "QuickAnnotate", "to": "QuickDrawing" },
    { "from": "Drawing", "event": "ToggleClickThrough", "to": "ClickThroughWithToolbar" } ],
  "effects": {
    "Background":   { "clickThrough": true,  "toolbar": false, "drawingScope": false, "frozenBackground": false },
    "QuickDrawing": { "clickThrough": false, "toolbar": false, "drawingScope": true,  "frozenBackground": true  } } }
```

### 4.3 How the kit is used

- **Windows:** `Drona.Core.Tests` loads files with a helper that finds `shared/test-vectors` by walking up from the test assembly.
- **macOS:** `DronaCoreTests` loads the same files by locating the repo root from `#filePath`.
- **Tokens:** run the two generator scripts after editing `tokens.json`; commit the generated files.
- **Changing behavior:** edit section 3 (and the vectors) first, then update both apps. A pull request that changes a vector must touch both apps' tests, or state why only one platform is affected in `docs/PARITY.md`.
- **Parity table:** `docs/PARITY.md` lists every behavior with the status in each app and any intentional difference (for example `Ctrl` versus `Cmd`, tray versus menu-bar icon).
- Visual output (pixels) is **not** compared across apps. WPF and Core Graphics anti-aliasing differ; each app keeps its own golden images.

### 4.4 Automated parity guards (CI, not just review)

Parity is enforced by CI jobs, not by a pull-request convention:

1. **Vector hash pinning (`parity-guard.py`).** CI computes a hash of `shared/test-vectors/**`, `shared/schemas/**` and `shared/design/tokens.json`. Each active app records the hash it last verified in a small file (`windows/tests/.verified-vectors`, `macos/DronaCore/Tests/.verified-vectors`). A pull request that changes any shared file **fails** unless the verified-hash file of **every active app** is updated in the same pull request, and CI has run **both** apps' test suites against the new files (the workflows already trigger on `shared/**`). Updating the hash is a conscious act: you ran the tests and read the change. (Requiring test _code_ to change would be wrong: the tests read the vectors, so a data change normally needs no code change.)
2. **Phase file (`shared/phase.json`).** While macOS is `pending` (Phase 1), the guard does not require a macOS hash. Instead it appends each shared change to `docs/PARITY-PENDING.md`. That file becomes the **macOS catch-up list** when Phase 2 starts. When macOS becomes `active`, the guard requires its hash file too.
3. **Contract coverage (`check-contract-coverage.py`).** Every rule ID in `shared/contract/rules.json` (3.14) must be referenced by a `// contract: C-XXXX-N` comment in at least one test of **each active app**. Removing a test, or adding a rule without tests, fails CI.
4. **Behavior changes go through the spec.** A pull request that adds or changes a rule must update section 3.14 and `rules.json`; the coverage check then forces tests in both apps.
5. **Windows-only changes** to platform code need no guard; changes to anything the contract describes do.

---

## 5. PART A: Windows App (C# + WPF)

Everything in this part applies to the Windows app only. It lives in `windows/`.

### 5.1 Stack and versions

- **Runtime:** the current .NET LTS at project start (verify and pin in `global.json`), C# latest language version.
- **UI:** WPF (`UseWPF`), MVVM with `CommunityToolkit.Mvvm`, dependency injection with `Microsoft.Extensions.DependencyInjection`.
- **OS support:** Windows 10 version 2004 (build 19041) or later, x64 and ARM64. Build 19041 is required for `WDA_EXCLUDEFROMCAPTURE` (capture self-exclusion).
- **Win32 access:** P/Invoke through `Microsoft.Windows.CsWin32` (source generated) or hand-written `DllImport`s.
- **Not used:** WinUI 3 (overlay behavior still needs Win32 calls, and WPF is the more proven base for overlay windows), WinForms (except possibly `NotifyIcon`, section 5.4.7).

### 5.2 Solution structure

```
windows/
├── DronaAnnotator.Windows.sln
├── global.json
├── Directory.Build.props
├── Directory.Packages.props                 # central package versions
├── .editorconfig
│
├── src/
│   ├── Drona.Core/                          # pure C#: no WPF, no Win32, no System.Drawing
│   │   ├── Domain/
│   │   │   ├── Shapes/                      # Shape, ArrowShape, RectShape, EllipseShape, PenShape, TextShape, ErasedSegment
│   │   │   ├── Style/                       # Style, SwatchColor, Swatches (4 fixed), CustomColor, Hsv, CheckInk
│   │   │   ├── Geometry/                    # Vec2, Rect2, ArrowGeometry, PenSmoothing, ShapeHitTester (Erase by Shape),
│   │   │   │                                #   ShapeTranslator, MoveClamp (legacy: no UI path since Scenario 31)
│   │   │   ├── History/                     # IHistoryCommand, CommitShapeCommand, ClearAllCommand, ClearDisplayCommand,
│   │   │   │                                #   DeleteShapeCommand, ErasePixelsCommand, UndoCoordinator (MoveShapeCommand: legacy)
│   │   │   ├── Boards/                      # WhiteboardState
│   │   │   ├── Input/                       # AppAction, KeyCode, KeyCombo, ModifierKeys, DefaultShortcuts
│   │   │   └── Displays/                    # DisplayInfo, PixelRect
│   │   ├── Application/
│   │   │   ├── AppState.cs
│   │   │   ├── ModeController.cs
│   │   │   ├── ToolController.cs
│   │   │   ├── DisplayCanvasStore.cs
│   │   │   ├── Shortcuts/                   # ShortcutMap, ShortcutValidator
│   │   │   ├── Settings/                    # AppSettings, ISettingsStore, JsonSettingsStore, SettingsMigrator
│   │   │   ├── Export/                      # ExportService (compose, save, copy)
│   │   │   ├── SelectionController.cs (kept name; drives Erase by Shape), HistoryRouter.cs, UndoTargetResolver.cs, BackgroundPolicy.cs
│   │   │   └── Settings/GeneralSettingsViewModel.cs
│   │   └── Abstractions/                    # IStartupService, IClipboardService, ILiveBackgroundSource, IPointerLocator,
│   │                                        # IDisplayService, IWindowController, IHotkeyService, IScreenCaptureService,
│   │                                        # IAppPaths, ITrayHost, ISingleInstance, IModeEffects, IExportCompositor, IDiagnosticLog
│   │
│   ├── Drona.Windows.Interop/               # Win32 and DXGI only: no WPF types
│   │   ├── Native/                          # NativeMethods.txt (CsWin32) or DllImports, constants, IWindowMessageSource
│   │   ├── Windowing/                       # WindowStyles, WindowController (Win32), TopmostWatcher
│   │   ├── Displays/                        # WindowsDisplayService, DisplayConfigNames
│   │   ├── Hotkeys/                         # WindowsHotkeyService, VirtualKeyMap
│   │   ├── Capture/                         # DxgiDesktopDuplicationCapture, GdiCapture, CaptureExclusion, DxgiLiveCapture
│   │   ├── Startup/                         # RegistryStartupService, PackagedStartupService, StartupServiceFactory
│   │   ├── Tray/                            # SingleInstance
│   │   └── Paths/                           # WindowsAppPaths
│   │
│   ├── Drona.Wpf/                           # the WPF application (WinExe)
│   │   ├── App.xaml / App.xaml.cs
│   │   ├── app.manifest                     # PerMonitorV2, asInvoker
│   │   ├── Composition/                     # CompositionRoot, MessageWindow (HwndSource), ModeEffects, FrozenBackgroundService,
│   │   │                                    # LiveBackgroundService, WpfClipboardService
│   │   ├── Overlay/                         # OverlayWindow.xaml, OverlayManager, FrozenBackgroundLayer, SelectionLayer (legacy), WhiteboardLayer,
│   │   │                                    # TextEntryBox, CursorIndicator
│   │   ├── Rendering/                       # AnnotationCanvas, ShapeVisualHost, LiveLayer, ShapeRenderer
│   │   ├── Toolbar/                         # ToolbarWindow.xaml, ToolbarViewModel, Controls/ (incl. ColorSwatchRow, EraserButton,
│   │   │                                    # board color button)
│   │   ├── Settings/                        # SettingsWindow.xaml, GeneralView, ShortcutEditor, AppearanceView, LayoutView,
│   │   │                                    # DrawingView, AboutView
│   │   ├── Tray/                            # TrayHost
│   │   ├── Themes/                          # Tokens.Light.xaml, Tokens.Dark.xaml (generated), Controls.xaml
│   │   ├── Assets/                          # Fonts/, Icons/, Licenses/
│   │   └── Resources/Strings.resx
│   │
│   └── Drona.Windows.Package/               # MSIX packaging project (Microsoft Store)
│
├── tests/
│   ├── Drona.Core.Tests/                    # reads shared/test-vectors
│   ├── Drona.Windows.Interop.Tests/         # Windows-only: key maps, display parsing, hotkey logic with fakes
│   ├── Drona.Wpf.Tests/                     # STA UI tests, render checks, view-model tests
│   └── Drona.Architecture.Tests/            # dependency rules (5.3)
│
├── packaging/                               # MSIX manifest, installer script, signing scripts
├── build/                                   # version stamping, license generation
├── spikes/                                  # throwaway spikes (not part of the solution)
└── .github/workflows/ (repo root)           # ci-windows.yml, release-windows.yml
```

### 5.3 Architecture

**Layers and dependency rules (enforced by an architecture test):**

1. `Drona.Core` references nothing except the .NET base libraries.
2. `Drona.Windows.Interop` references `Drona.Core` only (plus OS libraries). It has no WPF types.
3. `Drona.Wpf` references `Drona.Core` and `Drona.Windows.Interop`.
4. Win32 calls appear only in `Drona.Windows.Interop` (the WPF project calls them through interfaces defined in Core).

**Runtime window model (one process):**

```
Process: Drona Annotator (Windows)
 ├─ OverlayWindow (display A)   layer 0   transparent, topmost, covers the monitor
 ├─ OverlayWindow (display B)   layer 0
 ├─ ToolbarWindow               layer 1   always interactive, draggable, topmost
 ├─ SettingsWindow / dialogs    layer 2   normal windows, topmost while open
 ├─ Tray icon
 └─ Hidden message-only window  (hotkeys, display-change messages)
```

- All windows are created and touched on the **UI (Dispatcher) thread**. Capture, PNG encoding and settings writes run on background threads and return to the UI thread through `Dispatcher`.
- `AppState` (an `ObservableObject`) is the single source of truth. Overlays, toolbar and dialogs bind to it, so there is no cross-window synchronization code.
- Platform events (hotkey pressed, displays changed) become `AppAction`s or `DisplaysChanged` events on the UI thread.

**Testability seams (interfaces in `Drona.Core.Abstractions`):**

```csharp
public sealed record DisplayInfo(string Id, string Name, PixelRect Bounds, double Scale, bool IsPrimary);
public enum OverlayLayer { Overlay = 0, Toolbar = 1, Dialog = 2 }
public enum HotkeyScope { Always, Drawing }

public interface IDisplayService { IReadOnlyList<DisplayInfo> GetDisplays(); event EventHandler DisplaysChanged; }

public interface IWindowController
{
    void Configure(nint hwnd, OverlayLayer layer);            // styles for each window kind
    void SetBounds(nint hwnd, DisplayInfo display);           // exact monitor rectangle, physical pixels
    void SetClickThrough(nint hwnd, bool enabled);
    void SetActivatable(nint hwnd, bool activatable);         // true only while the Text tool edits
    void BringToFront(nint hwnd, OverlayLayer layer);
    IDisposable ExcludeFromCapture(nint hwnd);
}

public interface IHotkeyService
{
    HotkeyResult Register(AppAction action, KeyCombo combo, HotkeyScope scope);
    void Unregister(AppAction action);
    void SetScopeActive(HotkeyScope scope, bool active);
    event EventHandler<AppAction> Pressed;
}

public interface IScreenCaptureService
{
    Task<CapturedImage> CaptureAsync(DisplayInfo display, IReadOnlyCollection<nint> excludeWindows, CancellationToken ct);
}

// Added by Roadmap Scenarios 29 to 36
public enum StartupState { Disabled, Enabled, DisabledByUser, DisabledByPolicy, Unavailable }
public interface IStartupService { StartupState GetState(); Task<StartupState> SetEnabledAsync(bool enabled); void OpenSystemSettings(); }
public interface IClipboardService { void SetImage(CapturedImage image, byte[] png); }          // never reads the clipboard
public interface IPointerLocator { string? GetDisplayIdUnderPointer(); }                       // for per-display undo
public interface ILiveBackgroundSource
{
    Task StartAsync(DisplayInfo display, CancellationToken ct);   // the caller keeps its own windows excluded from capture; completes after the first full picture
    event EventHandler<LiveFrame>? FrameReady;                    // LiveFrame(Width, Height, Stride, Pixels, Changed); the handler copies Changed before returning
    event Action<Exception>? Failed;                              // a running feed can no longer continue
    void Stop();
}
public enum BackgroundStrategy { Transparent, Frozen, Live, Board }
```

### 5.4 Module notes (Windows implementation)

#### 5.4.1 Core (`Drona.Core`)

- Shapes are immutable records; `Style` is created through a clamping factory.
- `UndoCoordinator`: one global command list (depth cap 200) plus a redo stack; commands `CommitShapeCommand` and `ClearAllCommand`.
- `ModeController`: a transition table loaded from code that is verified against `shared/test-vectors/mode-transitions.json`; side effects go through an `IModeEffects` interface.
- `ShortcutMap` and `ShortcutValidator`, `JsonSettingsStore` with `SettingsMigrator`.

#### 5.4.2 Rendering (WPF)

- **One `DrawingVisual` per shape**, held in a `ShapeVisualHost : FrameworkElement` that exposes a `VisualCollection`. Adding a shape adds one visual; Undo removes one visual. The rest are untouched, so nothing is re-rendered on a commit.
- **Group opacity:** draw the shape with fully opaque pens and brushes, then set `DrawingVisual.Opacity` to the style opacity (verify that your WPF version applies it as a group). This gives the "no double-darkening" behavior from the contract.
- A separate **live visual** (`LiveLayer`) holds only the in-progress shape and is redrawn on every mouse move.
- Shapes: arrow = round-capped shaft plus a filled `StreamGeometry` head; rectangle and ellipse = stroked, no fill; pen = `StreamGeometry` with quadratic segments from `PenSmoothing`; text = `FormattedText` with the bundled font and the current `pixelsPerDip`.
- **Freeze** (`Freeze()`) all pens and brushes.
- **Erased ink:** `ShapeRenderer.Draw` subtracts each shape's `ErasedSegments` with **transparent clipping**, never by painting a background color; `ShapeVisualHost` redraws only the changed shape inside its existing `DrawingVisual`, so z-order is preserved, and the export compositor uses the same renderer so cutouts reveal the captured background.
- Input: `MouseDown` (capture the mouse), `MouseMove`, `MouseUp`, `LostMouseCapture` on the canvas; **WPF hit-testing on shapes stays off** (`IsHitTestVisible = false` on the visual host). When the optional Eraser is enabled (3.2a), Erase by Shape uses the geometry-based `ShapeHitTester` in `Drona.Core`, so both apps give the same answers; Erase by Pixel works on remaining-ink geometry (5.4.12).
- Text tool: place a `TextBox`; commit on Enter or focus loss.

#### 5.4.3 Overlay windows (WPF + Win32)

- **Overlay window XAML:** `WindowStyle="None"`, `AllowsTransparency="True"`, `Background="Transparent"`, `ShowInTaskbar="False"`, `Topmost="True"`, `ResizeMode="NoResize"`, `ShowActivated="False"`. `AllowsTransparency` makes WPF use a layered window, which is also what makes click-through work.
- **After `SourceInitialized`:** get the HWND (`WindowInteropHelper`) and apply, through `IWindowController.Configure`: `WS_EX_TOOLWINDOW` (no taskbar entry, hidden from Alt+Tab), `WS_EX_NOACTIVATE` (does not steal focus), `WS_EX_TOPMOST`.
- **Click-through:** add or remove `WS_EX_TRANSPARENT`, then `SetWindowPos(... SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED)`. It only passes input to windows beneath when the window is layered, which `AllowsTransparency` provides. If a layered window is ever created some other way, call `SetLayeredWindowAttributes(hwnd, 0, 255, LWA_ALPHA)` once so it is not blank.
- **Rendering mode risk (spike, Scenario 2):** layered windows can render in software on some systems. Compare (A) `AllowsTransparency` and (B) a DWM glass window (no `AllowsTransparency`, `WindowChrome` with `GlassFrameThickness = -1`, `HwndSource.CompositionTarget.BackgroundColor = Transparent`, plus `WS_EX_LAYERED | WS_EX_TRANSPARENT` for click-through) for CPU, GPU and smoothness while drawing. Choose the one that is both click-through-capable and smooth, and record it.
- **Exact bounds:** apply `rcMonitor` in **physical pixels** with `SetWindowPos(hwnd, HWND_TOPMOST, x, y, w, h, SWP_NOACTIVATE)`. Do **not** rely on `Window.Left/Top/Width/Height` (device-independent units), because mixed DPI makes WPF resize the window to the wrong size. Create each overlay at the target display's position before showing it, then apply exact bounds after `SourceInitialized`. Re-apply on `DpiChanged` and on every `DisplaysChanged`.
- **Topmost maintenance:** the taskbar and Start menu are also topmost and can climb above the overlay. Use `SetWinEventHook(EVENT_SYSTEM_FOREGROUND, ..., WINEVENT_OUTOFCONTEXT)`; store the callback delegate in a field (otherwise the garbage collector frees it); on each event re-assert the order overlays < toolbar < dialogs; add a slow safety timer (a few seconds).
- **Text editing exception:** `SetActivatable(hwnd, true)` clears `WS_EX_NOACTIVATE` and activates the window; after commit set it back and return focus to the previous foreground window.
- Exclusive-fullscreen apps and some games bypass the compositor; no overlay can cover them (document it).

#### 5.4.4 Displays

- `EnumDisplayMonitors` + `GetMonitorInfo`: `rcMonitor` (physical bounds), primary flag, GDI device name. Scale: `GetDpiForMonitor(MDT_EFFECTIVE_DPI) / 96`.
- **Stable id and friendly name:** `QueryDisplayConfig` + `DisplayConfigGetDeviceInfo` (monitor device path as the id, friendly name for the UI); fall back to the GDI name and "Display N".
- Change detection: the hidden message-only window receives `WM_DISPLAYCHANGE` (and settings-change messages); debounce 300 ms, then raise `DisplaysChanged`.

#### 5.4.5 Hotkeys

- A hidden **message-only** window created with `HwndSource` (`ParentWindow = HWND_MESSAGE`, i.e. `-3`; verify) with an `AddHook` callback handling `WM_HOTKEY` (`0x0312`). The class (`MessageWindow`) lives in `Drona.Wpf/Composition`; the Interop services use it through the small `IWindowMessageSource` interface, so Interop stays free of WPF types.
- `RegisterHotKey(hwnd, id, modifiers | MOD_NOREPEAT, vk)`; `UnregisterHotKey` for a single action without a restart. `MOD_ALT = 1`, `MOD_CONTROL = 2`, `MOD_SHIFT = 4`, `MOD_WIN = 8`, `MOD_NOREPEAT = 0x4000`.
- `SetScopeActive(Drawing, true)` registers every Drawing-scope binding; `false` unregisters them all (decision D9). `Always` registers at startup.
- Error `ERROR_HOTKEY_ALREADY_REGISTERED` (1409) returns `AlreadyInUse`; the editor shows it and keeps the old binding.
- `KeyCode` maps to virtual-key codes in one table (`VirtualKeyMap`). Some combos (for example `Ctrl+Alt+Del`, `Win+L`) cannot be registered; list them as reserved.

#### 5.4.6 Toolbar and dialogs (WPF)

- `ToolbarWindow`: borderless, `AllowsTransparency` for rounded glass, `Topmost`, `SizeToContent`, `WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE`; never click-through.
- Drag: call `DragMove()` from the handle's `MouseLeftButtonDown` so the OS moves it across monitors; handle `DpiChanged` so the size stays right after crossing between monitors of different scale.
- Vertical layout: orientation bound to `ToolbarLayout`; handle rotated with a `LayoutTransform`; sliders with `Orientation="Vertical"`.
- Idle collapse: a `DispatcherTimer` restarted on pointer activity.
- Tooltips from `ShortcutMap`; `AutomationProperties.Name` on every control (WPF supplies UI Automation).
- Dialogs open at layer 2, centered on the toolbar's display.

#### 5.4.7 Tray and single instance

- WPF has no built-in tray icon. Use `H.NotifyIcon.Wpf` (or the WinForms `NotifyIcon`): left click toggles Quick Annotate, right click opens the menu.
- All windows have `ShowInTaskbar = false` and `WS_EX_TOOLWINDOW`.
- Single instance: a named mutex; a second launch signals the first (named `EventWaitHandle` or pipe) to show the toolbar, then exits. `ShutdownMode` is `OnExplicitShutdown`.
- Windows 11 may place a new tray icon in the overflow area; show a one-time hint about pinning it.

#### 5.4.8 Capture, frozen background, export

- **Primary capture:** DXGI Desktop Duplication (through Vortice or CsWin32 COM interop): create a D3D11 device, `DuplicateOutput` for the display, `AcquireNextFrame`, copy to a staging texture, map as BGRA. Handle failures (protected content, hybrid-GPU adapter mismatch, duplication already in use).
- **Fallback:** GDI: `Graphics.CopyFromScreen` (`System.Drawing.Common`) with `CopyPixelOperation.SourceCopy | CaptureBlt`, physical coordinates.
- **Self-exclusion:** `SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE = 0x11)` for the few milliseconds of the capture, then back to `WDA_NONE`. Temporary on purpose: a permanent exclusion would hide the annotations from screen-sharing apps. **Flicker risk (high priority, because annotating during a screen share is a core use case):** while the exclusion is on, viewers can briefly see the screen without the marks. Rules to keep it rare and short: (1) apply it **only to the overlay of a display that currently has marks**, so the common first capture (no marks yet) has no exclusion at all; (2) capture **before** the toolbar is shown, so the toolbar needs no exclusion; (3) keep the exclusion to about one compositor frame. **Validate it in Scenario 2** against Teams and Zoom (and Meet), watching the shared stream from a second device, and test the opacity-0 fallback the same way. macOS has no equivalent: ScreenCaptureKit excludes windows through the filter without changing what is visible.
- **Frozen background:** an `Image` under the canvas showing a `BitmapSource` created with DPI `96 x scale`, so WPF lays it out one-to-one with pixels; released when leaving Drawing.
- **Export:** a `DrawingVisual` drawing the captured bitmap, then the display's shapes at the display's scale, rendered with `RenderTargetBitmap` and encoded with `PngBitmapEncoder` on a background thread.
- No permission prompt is needed on Windows.

#### 5.4.9 Settings, themes, persistence, About

- Persistence per the contract (3.11); path `%AppData%\DronaAnnotator\settings.json`; export folder `Pictures\Drona`. Packaged (MSIX) apps see redirected app data: use `Environment.GetFolderPath` and test both packaged and unpackaged.
- Themes: `Tokens.Light.xaml` and `Tokens.Dark.xaml` (generated from `tokens.json`) swapped in `Application.Resources.MergedDictionaries`; System mode reads `AppsUseLightTheme` from the registry and listens to `SystemEvents.UserPreferenceChanged`. (Newer WPF versions also have a `ThemeMode` property; evaluate it, but keep your own tokens.)
- Fonts (Space Grotesk, IBM Plex Mono) bundled and referenced with a pack URI; check their licenses.
- About: assembly informational version (`1.0.0+<build>` from CI); open-source notices generated at build time.

#### 5.4.10 Packaging and distribution

| Channel                | Format                                         | Signing                                                      | Notes                                                                             |
| ---------------------- | ---------------------------------------------- | ------------------------------------------------------------ | --------------------------------------------------------------------------------- |
| Microsoft Store (free) | MSIX (`Drona.Windows.Package`)                 | Signed by the Store                                          | `runFullTrust` capability; **no** network capability; privacy policy URL required |
| Direct download        | Signed installer (Inno Setup, WiX or Velopack) | Code-signing certificate (verify current options and prices) | Unsigned builds trigger SmartScreen warnings                                      |

- Publish `win-x64` and `win-arm64`, self-contained and ready-to-run. **Do not trim**: trimming is not supported for WPF.
- Example: `dotnet publish src/Drona.Wpf -c Release -r win-x64 --self-contained -p:PublishReadyToRun=true`.

#### 5.4.11 Diagnostics

- Implement `IDiagnosticLog` with `Microsoft.Extensions.Logging` and a small rolling-file provider (or a local-only file sink) writing to `%AppData%\DronaAnnotator\logs`.
- A `SelfChecks` service runs at start, after `DisplaysChanged` and on a slow timer: compares each overlay's `GetWindowRect` with its display rectangle, counts overlays and hotkey registrations, and writes warnings (3.13).
- `DiagnosticsExporter` builds the text or zip file (header with version, OS, displays, then the log) and writes it through `SaveFileDialog`; a redaction test proves no paths, titles or content are included.

#### 5.4.12 Final feature set (Roadmap Scenarios 29 to 36)

- **Launch at login (3.16).** `IStartupService` has two implementations chosen at run time (`GetCurrentPackageFullName`): `RegistryStartupService` writes `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\DronaAnnotator` (`"<exe>" --startup`) and reads `...\Explorer\StartupApproved\Run` to detect a user-disabled entry (never written by the app); `PackagedStartupService` uses `Windows.ApplicationModel.StartupTask` with the manifest extension `desktop:StartupTask` (`Enabled="false"`). The installer removes the `Run` value on uninstall. A path self-heal runs at start. `ms-settings:startupapps` opens the OS page.
- **Palette and custom color (3.2, Scenario 30).** `Swatches.All` holds the four fixed colors. `ToolbarWindow.MakeSwatchButton` creates radio-style swatches: `Checked` selects the fixed color through `ToolbarViewModel.SelectColorCommand`; `MouseDoubleClick` calls `OpenColorPicker(swatch)`, which shows a Windows Forms `ColorDialog` (`AllowFullOpen`, `AnyColor`, `FullOpen`) initialized from the swatch and applies `Swatches.Custom(...)` only for `DialogResult.OK`. The custom value is copied into subsequent shapes only (`C-TOOL-5`) and stored as `colorIndex: 8` plus `customColor`. **Status (2026-10-13, per Roadmap):** Core palette, parse and ink tests and the WPF build pass; focus, hotkey, mixed-DPI and persistence acceptance is **not** certified. **Gaps to close before certification:** (1) `OpenColorPicker` has no hotkey suspension, owner or layer-order handling, or foreground restoration: add `IHotkeyService.SuspendAll()` and `SetActivatable(toolbarHwnd, true)` around `ShowDialog` and restore the previous foreground window (`C-COL-6`); (2) `ColorTranslator.ToHtml` can return a named color, which must be converted to `#RRGGBB` instead of silently falling back; (3) keep `customColor` when a fixed swatch is selected (it is cleared today); (4) remove or reconcile legacy Color 5 to 8 shortcut rows and actions; (5) reconcile the shared settings schema with custom index 8.
- **Eraser (3.2a, Scenario 31).** `ToolbarWindow` builds one Eraser radio button after Text; its visibility follows the live `shapeSelection` setting (**Enable Eraser tool**) and disabling it while active selects Arrow. A WPF `ContextMenu` holds two checkable items, **Erase by Shape** and **Erase by Pixel**, kept exclusive; `ToolbarViewModel.EraserMode` drives `ToolController.EraserMode`. _Shape mode_ sends left-click and drag hits through the per-display `SelectionController.PointerDown` and `DeleteSelected` (compatibility names) using `DeleteShapeCommand` and the original list index; the drawing-only `ToolController.BeginDrag` is never used. _Pixel mode_ stores immutable `ErasedSegment`s (`Start`, `End`, `Radius` = 10 DIP; a disk for a tap, a round-ended capsule per movement) on each affected `Shape`; `ShapeRenderer.RemainingInk` builds filled, widened-stroke and glyph geometry minus existing cutouts for exact hits (bounding boxes and clipped WPF visual hit tests proved insufficient). `AnnotationCanvas` keeps the original shapes, previews immutable replacements, shows a non-hit-testable 20 DIP ring, and on release submits **one** `ErasePixelsCommand` (before and after shapes); cancel, capture loss, tool change or input suspension restores the originals, and empty gestures record nothing. `AppAction.ToolSelect` stays as the serialized action, displayed as Eraser, default `E`; settings normalization migrates `S` to `E` and clears `DeleteSelected`. **Status:** both modes, live visibility, exclusive checks, mode persistence, transparent cutouts, Undo and Redo are implemented; a release build, 29 focused WPF tests and 149 Core tests passed in the latest validation (not full hands-on certification). **Still to verify:** mixed-DPI input, shortcut scoping (hiding the button does not prove `E` is unregistered while the setting is Off), layer order, 2,000-shape performance; reconcile contract tags and vectors (`C-SEL` to `C-ERA`).
- **Per-display undo (3.3).** `IHistoryCommand.DisplayIds`; one ordered list in `UndoCoordinator` filtered by display; `UndoTargetResolver` + `IPointerLocator` (`GetCursorPos`, `MonitorFromPoint`).
- **Copy screenshot (3.9).** `ExportService` is split into compose and two finishers (save, copy). `WpfClipboardService` (STA thread) builds a `DataObject` with the registered `PNG` format and an **opaque** `Bgr32` bitmap, calls `Clipboard.SetDataObject(data, true)` and retries on `CLIPBRD_E_CANT_OPEN`.
- **Whiteboard (3.15).** `WhiteboardController` (Core) holds the open display, the board color, and the board's own `DisplayCanvasStore` and per-display `UndoCoordinator`; it follows `ModeController` (closed in Background and Quick Drawing, hidden in click-through). Each `OverlayWindow` has a second `AnnotationCanvas` for the board and a `WhiteboardLayer` painted with the board color, shown instead of the screen canvas; `ToolbarViewModel` routes Undo, Redo, Clear all, enable states and screenshots to the board while it is visible; the frozen service skips the board display (`TargetsChanged`); `ExportService` takes a `boardBackground` and skips the capture. The entry is a Settings section (`WhiteboardSettingsViewModel`, native color dialog) and the toolbar moves to the board's display. **Status:** implemented and covered by automated tests (including a pixel rendering test); the hands-on checks on several monitors are not done.
- **Whiteboard pictures (3.17, Scenario 36).** `ImageAsset` and `ImageShape` (Core) sit in the board's `DisplayCanvasStore`; `ImageGeometry` (placement, move clamp, corner resize, handle hit; shared vector `board-images.json`) and `ImageEditController` (selection and gesture) are pure; `ReplaceShapeCommand` is the one command for a move or resize. `ImageAssetLoader` reads and validates a file off the UI thread (size, kind by extension and content, an XML scan that prohibits DTDs and rejects unsafe SVG elements and links), then SharpVectors turns a safe SVG into a frozen `DrawingGroup`. `ImageAssetCache` makes one frozen `BitmapSource` (decoded at most 4096 px on the long side) or drawing per asset; `ShapeRenderer` draws `ImageShape`, so screenshots include pictures. `ToolController.ImageEditing` (not stored) switches the board's `AnnotationCanvas` between drawing and editing; a non-hit-testable layer shows the outline and handles. `BoardImageService` adds files (placement, cascade, limits, selection, status messages); the toolbar and Settings buttons call it after a file dialog.
- **Live background (3.8a).** `BackgroundPolicy` (pure, Core) selects the strategy; `LiveBackgroundService` runs the candidate chosen by the Scenario 35 spike (for example `DxgiLiveCapture`: one thread per display, `AcquireNextFrame` capped at 30 fps, dirty rectangles copied into a `WriteableBitmap`, access-lost recreation). Excluding Drona's windows for the whole session is the known cost (RW9).

### 5.5 Dependencies (Windows)

| Package                                                        | Purpose                                                                                                          |
| -------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------- |
| `CommunityToolkit.Mvvm`                                        | MVVM helpers                                                                                                     |
| `Microsoft.Extensions.DependencyInjection`                     | Dependency injection                                                                                             |
| `H.NotifyIcon.Wpf` (or WinForms `NotifyIcon`)                  | Tray icon                                                                                                        |
| `Vortice.Direct3D11` 3.8.3 (`Vortice.DXGI` transitively)       | DXGI Desktop Duplication; SharpGen runtime dependencies are included in generated notices                        |
| Native Win32 GDI P/Invoke                                      | GDI capture fallback (no additional System.Drawing package)                                                      |
| `Microsoft.Windows.CsWin32` (optional)                         | Generated Win32 P/Invoke                                                                                         |
| Logging: `Microsoft.Extensions.Logging` + a local file sink    | Local logs only                                                                                                  |
| Tests: `xunit`, `Shouldly`, `NSubstitute`, `NetArchTest.Rules` | Tests                                                                                                            |
| `SharpVectors.Wpf` 1.8.6 (BSD-3-Clause)                        | SVG files to WPF drawings for whiteboard pictures (3.17); no dependencies; raster formats use WPF's own decoders |
| _(none other new for Scenarios 29 to 36)_                      | Startup, clipboard and live capture use Win32, WinRT (Windows 10 TFM) and the packages above                     |

No networking, analytics, crash-reporting or update packages. A CI step fails if one appears.

### 5.6 Build, run, CI (Windows)

```bash
cd windows
dotnet build DronaAnnotator.Windows.sln -c Release
dotnet test  DronaAnnotator.Windows.sln -c Release
dotnet run --project src/Drona.Wpf
```

- `ci-windows.yml` on `windows-latest`, triggered by changes under `windows/**` or `shared/**`: build, test, banned-package check; on tags: publish both architectures, package MSIX, sign (secrets in repository secrets only).

### 5.7 Testing (Windows)

| Level               | What                                                                               | Project                        |
| ------------------- | ---------------------------------------------------------------------------------- | ------------------------------ |
| Unit                | History, geometry, shortcuts, modes, settings, using the shared vectors            | `Drona.Core.Tests`             |
| Architecture        | Dependency rules                                                                   | `Drona.Architecture.Tests`     |
| Interop (automated) | Key maps, display parsing, hotkey logic with a fake native API                     | `Drona.Windows.Interop.Tests`  |
| WPF                 | View models; render checks (golden images with `RenderTargetBitmap`); STA UI tests | `Drona.Wpf.Tests`              |
| Manual              | Overlay, click-through, mixed DPI, hotkeys, capture, packaging                     | `docs/qa/checklist-windows.md` |
| Soak                | 30 minutes of drawing and toggling on 2 to 3 monitors; memory flat                 | Before each release            |

### 5.8 Performance and memory budget (Windows, targets to validate in the spikes)

| Measure                                               | Target                                                                                                                                                               |
| ----------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Idle in Background, 2 x 1080p                         | Total private memory under about 90 MB                                                                                                                               |
| Idle in Background, 2 x 4K                            | Under about 130 MB                                                                                                                                                   |
| Drawing with frozen background, 2 x 1080p             | Under about 160 MB                                                                                                                                                   |
| Drawing with frozen background, 2 x 4K                | Under about 260 MB (one frozen 4K bitmap is about 33 MB)                                                                                                             |
| CPU while idle                                        | Under 1%                                                                                                                                                             |
| Pointer to ink latency                                | Within one frame (16 ms at 60 Hz)                                                                                                                                    |
| Start to tray icon                                    | Under 2 s                                                                                                                                                            |
| Capture for the frozen background                     | Under 100 ms at 1080p, under 250 ms at 4K                                                                                                                            |
| Installer size (self-contained)                       | Under about 110 MB                                                                                                                                                   |
| Drawing with Live background, 2 x 1080p, 30 fps       | Added CPU under about 8% and GPU under about 10% versus Drawing without it; memory under about 2 display frames more; ink latency unchanged (the spike validates)    |
| Whiteboard open                                       | No extra bitmap while drawing; memory changes only with its marks (a board screenshot builds one transient display-sized solid image)                                |
| Whiteboard pictures                                   | Original bytes (at most 25 MB each, at most 20 per board display) plus one decoded copy of at most 4096 px on the long side, created on first draw; released on exit |
| Eraser pointer move to updated preview (2,000 shapes) | Under 5 ms (to validate in Scenario 31)                                                                                                                              |

### 5.9 Windows risks and checks before release

| ID   | Risk                                                                                                                                                                                                                                  | Mitigation                                                                                                                                                                                                                |
| ---- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| RW1  | A layered (`AllowsTransparency`) overlay may render in software and feel slow                                                                                                                                                         | Spike (Scenario 2) compares it with the DWM glass approach                                                                                                                                                                |
| RW2  | Mixed-DPI sizing and placement                                                                                                                                                                                                        | Exact bounds with `SetWindowPos` in physical pixels; re-apply on `DpiChanged`; test matrix                                                                                                                                |
| RW3  | Video hardware overlay shows black under a transparent window                                                                                                                                                                         | Frozen background (or the optional Live background, see RW9); behavior varies by GPU                                                                                                                                      |
| RW4  | Taskbar or Start menu rises above the overlay                                                                                                                                                                                         | `SetWinEventHook` plus safety timer                                                                                                                                                                                       |
| RW5  | **High priority.** Temporary capture exclusion could flicker on a shared screen, and annotating during a screen share is a core use case                                                                                              | Exclude only when the display has marks; capture before showing the toolbar; validate with Teams, Zoom and Meet in **Scenario 2**, not later; test the opacity fallback the same way                                      |
| RW6  | Hotkey combo already taken by another app                                                                                                                                                                                             | Clear message; old binding kept                                                                                                                                                                                           |
| RW7  | `H.NotifyIcon.Wpf` behavior differences                                                                                                                                                                                               | Fall back to WinForms `NotifyIcon`                                                                                                                                                                                        |
| RW8  | Installer size (self-contained WPF, no trimming)                                                                                                                                                                                      | Accept; check the target                                                                                                                                                                                                  |
| RW9  | **High priority.** Live background needs a continuous capture with Drona's windows excluded, which would also hide the marks from people watching a screen share; the alternative (a different overlay composition) is a large change | Research spike first (Roadmap Scenario 35, three candidates, decision in `docs/DECISIONS.md`); if none passes, the setting is not shipped on Windows and the difference is recorded in `docs/PARITY.md`                   |
| RW10 | **SVG files are untrusted input parsed by a third-party library** (external links, entities, huge or deeply nested documents)                                                                                                         | Scan the XML first with DTD processing prohibited and reject unsafe elements and links (3.17); cap the file at 25 MB; parse off the UI thread; a malformed or heavy file must fail with a message and never crash the app |
| RW10 | Launch at login differs between the Store build (`StartupTask`, can be disabled by the user or by policy) and the direct build (`Run` key and `StartupApproved`)                                                                      | Two implementations behind `IStartupService`; always read the real OS state; never override the user's choice; test packaged and unpackaged                                                                               |
| RW11 | The native `ColorDialog` is an OS window: it can fall behind the overlays, lose focus, or let drawing keys leak into it                                                                                                               | Suspend all Drawing hotkeys and make the toolbar activatable around the dialog, restore the foreground window, test on two monitors with mixed DPI (`C-COL-6`)                                                            |
| RW12 | Eraser pixel hits on remaining ink and per-shape cutouts may be slow with 2,000 shapes; `E` could stay registered while the setting is Off                                                                                            | Bounding-box broad phase, redraw only changed visuals, benchmark; register `E` only while the setting is On and recompute on every settings change                                                                        |

**Checks before release:** overlay visible and transparent on every monitor; click-through works on every monitor; exact bounds on mixed-DPI setups; taskbar covered and stays covered after clicking it; scoped hotkeys do not leak into other apps in click-through mode; frozen background fixes the video black screen in a browser and a media player; no visible flicker when capturing during screen sharing; memory within budget.

---

## 6. PART B: macOS App (Swift)

Everything in this part applies to the macOS app only. It lives in `macos/`. **The feasibility spike (Scenario 2, macOS block) is done first among macOS work, in Phase 0, together with an App Review submission (decision D19). Phase 0 is scheduled for next year, once a Mac and an Apple Developer Program membership exist; Windows work is unaffected by the delay. The full app is built in Phase 2, after Phase 0.**

### 6.1 Stack and versions

- **Language and tools:** Swift with the current Xcode toolchain (verify; Swift 6 language mode is optional), `@MainActor` for UI types.
- **App lifecycle:** **AppKit** (`NSApplication` + `AppDelegate`), not the SwiftUI `App` lifecycle. The app has no main window and needs full control of windows and the status item.
- **UI:** AppKit for overlay windows, the canvas and the status item; **SwiftUI** (hosted in `NSHostingView` / `NSHostingController`) for the toolbar content and the settings dialog.
- **State:** the Observation framework (`@Observable`, macOS 14).
- **System frameworks:** AppKit, SwiftUI, Core Animation (`QuartzCore`), Core Graphics, **ScreenCaptureKit** (capture), **Carbon HIToolbox** (global hotkeys), UniformTypeIdentifiers.
- **OS support:** macOS 14 or later (decision D16; see Q4), Apple Silicon and Intel (Xcode "Standard Architectures" produces both).
- **Not used:** Catalyst, a native shim in Objective-C (everything is reachable from Swift), any private API.

### 6.2 Project structure

```
macos/
├── DronaAnnotator.xcodeproj
├── DronaCore/                               # Swift Package: Foundation only (no AppKit, no SwiftUI)
│   ├── Package.swift
│   ├── Sources/DronaCore/
│   │   ├── Domain/
│   │   │   ├── Shapes/                      # Shape (enum with associated values), ArrowShape, ..., ErasedSegment
│   │   │   ├── Style/                       # Style, SwatchColor, Swatches (4 fixed), CustomColor, Hsv, CheckInk
│   │   │   ├── Geometry/                    # Vec2, Rect2, ArrowGeometry, PenSmoothing
│   │   │   ├── History/                     # HistoryCommand, CommitShapeCommand, ClearAllCommand, ClearDisplayCommand,
│   │   │   │                                #   DeleteShapeCommand, ErasePixelsCommand, UndoCoordinator
│   │   │   ├── Boards/                      # WhiteboardState
│   │   │   ├── Input/                       # AppAction, KeyCode, KeyCombo, ModifierKeys, DefaultShortcuts
│   │   │   └── Displays/                    # DisplayInfo
│   │   ├── Application/
│   │   │   ├── AppModel.swift               # @MainActor @Observable single source of truth
│   │   │   ├── ModeController.swift
│   │   │   ├── ToolController.swift
│   │   │   ├── DisplayCanvasStore.swift
│   │   │   ├── Shortcuts/                   # ShortcutMap, ShortcutValidator
│   │   │   ├── Settings/                    # AppSettings (Codable), SettingsStore, SettingsMigrator
│   │   │   ├── Export/                      # ExportService (compose, save, copy)
│   │   │   └── EraserController, HistoryRouter, UndoTargetResolver, BackgroundPolicy, GeneralSettingsViewModel
│   │   └── Abstractions/                    # LoginItemControlling, ClipboardWriting, LiveBackgroundSourcing, DisplayProviding, HotkeyRegistering, ScreenCapturing, AppPathsProviding,
│   │                                        # TrayHosting, ModeEffects, ExportCompositing, DiagnosticLogging
│   └── Tests/DronaCoreTests/                # reads shared/test-vectors
│
├── DronaAnnotator/                          # the app target
│   ├── App/                                 # main.swift, AppDelegate.swift, CompositionRoot.swift
│   ├── Overlay/                             # OverlayPanel.swift, OverlayManager.swift, CanvasView.swift, EraserMaskRenderer.swift, EraserCursorView.swift, WhiteboardView.swift,
│   │                                        # ShapeLayerFactory.swift, LiveLayer.swift, FrozenBackgroundView.swift,
│   │                                        # TextEntryField.swift, CursorIndicatorView.swift
│   ├── Toolbar/                             # ToolbarPanel.swift, ToolbarView.swift (SwiftUI), ToolbarViewModel.swift, NativeColorDialogCoordinator.swift, Controls/ (ColorSwatchRow, EraserButton)
│   ├── Settings/                            # SettingsWindowController.swift, GeneralView.swift, DrawingView.swift, ShortcutEditorView.swift,
│   │                                        # ShortcutRecorder.swift, AppearanceView.swift, LayoutView.swift, AboutView.swift
│   ├── Platform/                            # DisplayService.swift, CarbonHotkeyService.swift,
│   │                                        # ScreenCaptureService.swift, PermissionService.swift,
│   │                                        # StatusItemController.swift, AppPaths.swift, SingleInstance.swift
│   ├── Themes/                              # Tokens.swift (generated), Assets.xcassets (colors, icons)
│   ├── Resources/                           # Fonts/, Licenses/, Info.plist
│   └── Entitlements/                        # Drona.MAS.entitlements, Drona.Direct.entitlements
│
├── DronaAnnotatorTests/                     # app-level tests (view models, platform logic with fakes)
├── DronaAnnotatorUITests/                   # optional, limited for overlay apps
├── scripts/                                 # archive.sh, export-mas.sh, notarize.sh
└── (CI workflow lives at the repo root: .github/workflows/ci-macos.yml, release-macos.yml)
```

### 6.3 Architecture

**Layers and dependency rules (checked in CI):**

1. `DronaCore` imports only `Foundation`. CI fails if a file in `DronaCore/Sources` imports `AppKit`, `SwiftUI`, `Cocoa` or `ScreenCaptureKit`.
2. The app target depends on `DronaCore`; platform services conform to the protocols defined in `DronaCore/Abstractions`.
3. System-framework calls (Carbon, ScreenCaptureKit, `NSScreen`, `NSStatusItem`) appear only in `DronaAnnotator/Platform` and `DronaAnnotator/Overlay`.

**Runtime window model (one process, agent app with no Dock icon):**

```
Process: Drona Annotator (macOS)
 ├─ OverlayPanel (display A)   level statusBar+1   borderless, non-activating, covers the screen
 ├─ OverlayPanel (display B)
 ├─ ToolbarPanel               level statusBar+2   non-activating, draggable
 ├─ SettingsWindow             level statusBar+3   normal window hosting SwiftUI
 └─ NSStatusItem               the menu-bar icon
```

- Everything UI runs on the main actor. Capture runs with `async/await` off the main actor; results hop back with `await MainActor.run`.
- `AppModel` (`@MainActor @Observable`) is the single source of truth. SwiftUI views and AppKit controllers observe it.
- Protocols for platform services let tests substitute fakes.

### 6.4 Module notes (macOS implementation)

#### 6.4.1 Core (`DronaCore`)

- `Shape` is an enum with associated values (or a protocol with structs); all are `Codable`, `Equatable`, `Sendable`.
- `UndoCoordinator` (`@MainActor` final class): one global command list (depth cap 200) plus a redo stack; commands as a small protocol with `apply()` and `revert()`.
- `ModeController` driven by the same table as `shared/test-vectors/mode-transitions.json`; side effects through a `ModeEffects` protocol.
- Settings are `Codable` structs; the migrator works on `[String: Any]` / `JSONSerialization` or on versioned types.
- **Palette and Eraser types (Scenarios 30 and 31).** `SwatchColor`, `Swatches.all` (four fixed colors), `CustomColor.parse`, `CheckInk.for` and `Hsv` live in `DronaCore` with no AppKit. `EraserMode` (`Shape`, `Pixel`) and the value type `ErasedSegment` (`start`, `end`, `radius`, display-local points) are `Codable`, `Equatable`, `Sendable`; every `Shape` carries an `erasedSegments` array. `DeleteShapeCommand` and `ErasePixelsCommand` (before and after values for every shape a gesture changed) implement the same `HistoryCommand` protocol. The migrator maps stored `Select`/`ToolSelect` to the Eraser, default `S` to `E`, and drops `DeleteSelected` and `Color5` to `Color8`.

#### 6.4.2 Rendering (Core Animation)

- `CanvasView: NSView`, layer-backed. It owns a **committed root layer** and a **live root layer**.
- **One container `CALayer` per shape** (sublayers: `CAShapeLayer` for strokes and fills, `CATextLayer` for text). Adding a shape adds one container; Undo removes one. Nothing else is redrawn.
- **Group opacity:** set the container's `opacity` to the style opacity (`allowsGroupOpacity` is on by default on macOS; verify), with fully opaque stroke and fill colors inside. Overlaps do not double-darken.
- Arrow: a stroked shaft layer plus a filled head layer inside one container. Pen: a `CAShapeLayer` with a path built from `PenSmoothing`, round caps and joins. Rectangle and ellipse: stroked, no fill. Text: `CATextLayer` with `contentsScale = backingScaleFactor`.
- During mouse drag, update the live container inside `CATransaction.begin(); CATransaction.setDisableActions(true); ...; CATransaction.commit()` so Core Animation does not animate the change.
- Input: `mouseDown`, `mouseDragged`, `mouseUp` on `CanvasView`; `acceptsFirstMouse` returns true; no hit-testing on shapes.
- **Erased ink (Eraser, Erase by Pixel).** A shape with erased segments gets a **mask on its own container layer** (`container.mask`), never a global eraser layer and never a painted background color, so cutouts are transparent, z-order and group opacity are kept, and later marks across a hole stay fully visible. Only shapes that actually have segments carry a mask. The mask strategy (vector `CAShapeLayer` or bitmap) is decided in the Scenario 31 spike; see 6.4.14 for the trade-off with the memory budget in 6.8 and decision D14.
- Sketch:

```swift
func addCommitted(_ shape: Shape) {
    let node = ShapeLayerFactory.makeContainer(for: shape, scale: window?.backingScaleFactor ?? 2)
    node.opacity = Float(shape.style.opacity)          // group opacity
    committedRoot.addSublayer(node)
    layersById[shape.id] = node
}
func removeCommitted(id: UUID) { layersById.removeValue(forKey: id)?.removeFromSuperlayer() }
```

#### 6.4.3 Overlay windows (AppKit panels)

`OverlayPanel` is an `NSPanel` subclass. Being a non-activating panel is what lets the first click on the toolbar work without stealing focus, and a subclass can override the frame constraint directly (no swizzling or private API).

```swift
final class OverlayPanel: NSPanel {
    var allowsKey = false                                   // true only while the Text tool edits

    init(screen: NSScreen) {
        super.init(contentRect: screen.frame,
                   styleMask: [.borderless, .nonactivatingPanel],
                   backing: .buffered, defer: false)
        isOpaque = false
        backgroundColor = .clear
        hasShadow = false
        isFloatingPanel = true
        hidesOnDeactivate = false
        animationBehavior = .none
        level = NSWindow.Level(rawValue: NSWindow.Level.statusBar.rawValue + 1)   // above the menu bar
        collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary, .ignoresCycle]
        setFrame(screen.frame, display: true)
    }
    override var canBecomeKey: Bool { allowsKey }
    override var canBecomeMain: Bool { false }
    override func constrainFrameRect(_ frameRect: NSRect, to screen: NSScreen?) -> NSRect { frameRect }
}
```

- **Levels:** the main menu is at level 24 and status items at 25. Overlay = status bar + 1, toolbar = +2, dialogs = +3. Tune in the spike (Scenario 2) if a gap shows.
- **Frame:** `NSScreen.frame` in global points (AppKit origin bottom-left; use it directly, no conversion).
- **Click-through:** `ignoresMouseEvents = true/false`. A click-through window also receives no hover events.
- **Text editing:** set `allowsKey = true` and `makeKey()` (a non-activating panel can become key without activating the app), then restore.
- **Agent app:** `NSApp.setActivationPolicy(.accessory)` (and `LSUIElement = YES`): no Dock icon, no app menu, not in Cmd+Tab.
- **Re-ordering:** after Space changes, other apps entering full screen, and app activation, call `orderFrontRegardless()` on overlays, toolbar and dialogs in layer order (observe `NSWorkspace.activeSpaceDidChangeNotification` and `NSApplication.didChangeScreenParametersNotification`).

#### 6.4.4 Displays

- `NSScreen.screens`; `localizedName` for the name; `deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")]` gives the `CGDirectDisplayID`; the **stable id** is the UUID from `CGDisplayCreateUUIDFromDisplayID`.
- Bounds in **points**, top-left origin (flipped using the primary screen's height) plus `backingScaleFactor`. Only platform code interprets units.
- `NSApplication.didChangeScreenParametersNotification` triggers a 300 ms debounce, then `DisplaysChanged`.

#### 6.4.5 Hotkeys (Carbon)

Carbon `RegisterEventHotKey` needs **no Accessibility permission** and is the usual approach for apps that run in the sandbox (verify in the store spike). Do **not** use `NSEvent.addGlobalMonitorForEvents`: it needs the Accessibility permission and is restricted in the sandbox.

```swift
import Carbon.HIToolbox

final class CarbonHotkeyService {
    private var refs: [UInt32: EventHotKeyRef] = [:]
    private var actions: [UInt32: AppAction] = [:]
    private var nextId: UInt32 = 1
    var onPressed: ((AppAction) -> Void)?

    init() {
        var spec = EventTypeSpec(eventClass: OSType(kEventClassKeyboard), eventKind: UInt32(kEventHotKeyPressed))
        InstallEventHandler(GetApplicationEventTarget(), { _, event, userData in
            var id = EventHotKeyID()
            GetEventParameter(event, EventParamName(kEventParamDirectObject), EventParamType(typeEventHotKeyID),
                              nil, MemoryLayout<EventHotKeyID>.size, nil, &id)
            let me = Unmanaged<CarbonHotkeyService>.fromOpaque(userData!).takeUnretainedValue()
            DispatchQueue.main.async { if let a = me.actions[id.id] { me.onPressed?(a) } }
            return noErr
        }, 1, &spec, Unmanaged.passUnretained(self).toOpaque(), nil)
    }

    func register(_ action: AppAction, keyCode: UInt32, modifiers: UInt32) -> Bool {   // Carbon modifier bits
        let id = nextId; nextId += 1
        var ref: EventHotKeyRef?
        let status = RegisterEventHotKey(keyCode, modifiers, EventHotKeyID(signature: 0x44524E41, id: id),
                                         GetApplicationEventTarget(), 0, &ref)
        guard status == noErr, let r = ref else { return false }
        refs[id] = r; actions[id] = action
        return true
    }
    func unregister(id: UInt32) {
        if let r = refs.removeValue(forKey: id) { UnregisterEventHotKey(r) }
        actions[id] = nil
    }
}
```

- Scoped registration (D9): `Always` registers at startup; `setScope(.drawing, active:)` registers or unregisters every Drawing binding.
- A `KeyCodeMap` converts `KeyCode` to macOS virtual key codes (for example `A` = 0, `Esc` = 53) and `ModifierKeys` to `cmdKey`, `shiftKey`, `optionKey`, `controlKey`.
- Evaluate the open-source `KeyboardShortcuts` package (MIT) as a time saver for storage and the recorder UI; it must still support scoped enable/disable and the validator rules from the contract.

**Contingency if Carbon hotkeys are restricted or rejected.** Carbon's hot-key API is old and Apple could deprecate or restrict it. All hotkey code sits behind the `HotkeyRegistering` protocol so it can be replaced. Fallbacks, in order:

1. **Drawing scope without global keys.** While a display is in a Drawing state, the toolbar or overlay panel can be key (a non-activating panel can become key) and handle keys with ordinary `keyDown` handling or a local key monitor. No global registration and no permission. Cost: keys go to Drona instead of the app underneath while drawing (clicks already do). The Text tool already needs this.
2. **Always scope through the status item.** Quick Annotate and the click-through toggle stay reachable from the status-item click and menu, so the app stays usable with no global hotkey at all.
3. **Accessibility-permission global monitor** (`NSEvent.addGlobalMonitorForEvents`): only for a direct (non-store) build, with an in-app explanation. It needs the Accessibility permission and is restricted in the sandbox.

Scenario 2 (macOS block) tries fallbacks 1 and 2 so they are known to work before they are needed. Windows has no equivalent concern (`RegisterHotKey` is a current API).

#### 6.4.6 Toolbar and dialogs

- `ToolbarPanel`: `NSPanel` (borderless, non-activating, floating) hosting a SwiftUI `ToolbarView` through `NSHostingView`. It never becomes click-through.
- Drag: the handle forwards `mouseDown` to `window.performDrag(with: event)`, so the OS moves the panel across displays.
- Layout: SwiftUI switches between `HStack` and `VStack` from the layout setting; the handle is rotated with `rotationEffect`; sliders use a rotated or vertical slider style.
- Idle collapse: a `Timer` restarted by `NSTrackingArea` activity.
- **Settings window:** a normal `NSWindow` with `NSHostingController(rootView: SettingsView())` at the dialog level. Because the app is an agent, call `NSApp.activate(ignoringOtherApps: true)` when opening it so it can take keyboard focus.
- Shortcut recorder: a SwiftUI wrapper around a view that captures `keyDown` with a local `NSEvent` monitor while recording; suspend all global hotkeys during recording.
- Accessibility: SwiftUI `accessibilityLabel` on every control; tooltips via `.help(...)`.
- **Swatches and Eraser button** are AppKit-backed controls hosted in `ToolbarView` (`NSViewRepresentable`), because they need `NSEvent.clickCount` (double-click opens the color dialog) and secondary-click handling (the Eraser mode menu). Details in 6.4.13 and 6.4.14.
- The **native color dialog** (`NSColorPanel`) is the one OS window the toolbar opens besides the Settings window; it is owned by `NativeColorDialogCoordinator` (6.4.13).

#### 6.4.7 Status item and single instance

```swift
statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
statusItem.button?.image = NSImage(named: "StatusIcon")        // monochrome template image
statusItem.button?.image?.isTemplate = true
statusItem.button?.sendAction(on: [.leftMouseUp, .rightMouseUp])
statusItem.button?.target = self
statusItem.button?.action = #selector(statusClicked(_:))

@objc func statusClicked(_ sender: NSStatusBarButton) {
    let e = NSApp.currentEvent
    if e?.type == .rightMouseUp || e?.modifierFlags.contains(.control) == true { showMenu() }
    else { mode.handle(.quickAnnotate) }
}
```

- Menu: Quick Annotate, Show Toolbar, Settings, About, Quit.
- Single instance: LaunchServices starts one instance per bundle when launched normally; also check `NSRunningApplication.runningApplications(withBundleIdentifier:)` at startup for development runs; handle `applicationShouldHandleReopen` by showing the toolbar.

#### 6.4.8 Capture, frozen background, export

- **ScreenCaptureKit** (macOS 14 one-shot API). Exclude Drona's own windows by window number:

```swift
func capture(_ display: DisplayInfo, excluding numbers: Set<Int>) async throws -> CGImage {
    let content = try await SCShareableContent.excludingDesktopWindows(false, onScreenWindowsOnly: true)
    guard let scDisplay = content.displays.first(where: { $0.displayID == display.cgDisplayID })
    else { throw CaptureError.displayNotFound }
    let ours = content.windows.filter { numbers.contains(Int($0.windowID)) }
    let filter = SCContentFilter(display: scDisplay, excludingWindows: ours)
    let cfg = SCStreamConfiguration()
    cfg.width  = Int(Double(scDisplay.width)  * display.scale)      // points to pixels (verify units)
    cfg.height = Int(Double(scDisplay.height) * display.scale)
    cfg.pixelFormat = kCVPixelFormatType_32BGRA
    cfg.showsCursor = false
    return try await SCScreenshotManager.captureImage(contentFilter: filter, configuration: cfg)
}
```

- **Permission:** Screen Recording. Check with `CGPreflightScreenCaptureAccess()`, request with `CGRequestScreenCaptureAccess()`. Show an in-app explanation **before** the system prompt (also helps App Review). A permission change may need an app restart; handle that message. Provide a button that opens the Screen Recording pane of System Settings. Newer macOS versions also remind users periodically about screen-capture access; verify and document.
- **Frozen background:** a layer-backed view under the canvas with the `CGImage` as the layer contents (`contentsScale` set); released when leaving Drawing.
- **Export:** create a `CGContext` of the display's pixel size, draw the captured image, scale the context by the display scale, call `render(in:)` on the display's committed root layer, create a `CGImage`, encode PNG (`NSBitmapImageRep` or `CGImageDestination`) off the main thread, write to `Pictures/Drona`.

#### 6.4.9 Settings, themes, persistence, About

- Persistence per the contract (3.11) with `Codable`; path `~/Library/Application Support/DronaAnnotator/settings.json` (inside the sandbox container in store builds); atomic write with `Data.write(to:options:.atomic)`.
- Themes: `Tokens.swift` (generated from `tokens.json`) plus colors in `Assets.xcassets` with light and dark variants; System follows the OS (`NSApp.appearance = nil`), Light and Dark set `NSApp.appearance`.
- Fonts bundled and registered (`ATSApplicationFontsPath` or `CTFontManager`); check licenses.
- About: `CFBundleShortVersionString` and `CFBundleVersion`; notices generated at build time.

#### 6.4.10 Sandbox, entitlements, packaging, distribution

- **Mac App Store build entitlements:** `com.apple.security.app-sandbox`; `com.apple.security.files.user-selected.read-write`; `com.apple.security.assets.pictures.read-write` (export folder). **No** network entitlements. Native Swift needs no JIT entitlement.
- **Direct build (optional):** hardened runtime, Developer ID signing, notarization.
- Flow: `xcodebuild archive`, then export for App Store Connect; upload with Xcode or Transporter; TestFlight first; an Apple Developer Program membership is required.
- App Store Connect: paid upfront price, privacy answers ("no data collected"), review notes explaining the Screen Recording use and the overlay behavior.

#### 6.4.11 Diagnostics

- `DiagnosticLogging` protocol in `DronaCore`; the app implements it with a small rolling file writer in `Application Support/DronaAnnotator/logs` (plus `os.Logger` for the Console during development).
- A `SelfChecks` service compares each `OverlayPanel.frame` with its `NSScreen.frame`, counts overlays and hotkey registrations, and writes warnings (3.13).
- `DiagnosticsExporter` writes the file through `NSSavePanel`; a redaction test proves no paths, titles or content are included.

#### 6.4.12 Final feature set (Roadmap Scenarios 29 to 36)

- **Launch at login (3.16).** `LoginItemService` wraps `SMAppService.mainApp` (`register`, `unregister`, `status`; `.requiresApproval` is shown as "needs approval in System Settings"; `openSystemSettingsLoginItems()` opens the page). No entitlement is needed and it works in the sandbox; verify in the TestFlight build and from `/Applications` and from another folder.
- **Four-color palette and native color dialog (3.2, Scenario 30).** Four fixed swatches; double-click opens the shared `NSColorPanel` with explicit Done and Cancel. This **supersedes** the earlier in-toolbar SwiftUI picker and the rule against `NSColorPanel`. Full plan and sketches in 6.4.13.
- **Eraser (3.2a, Scenario 31).** Replaces the Select tool: Erase by Shape and Erase by Pixel, `E` shortcut, per-shape transparent masks, one undo step per pixel gesture. Full plan and sketches in 6.4.14. There is no selection layer, drag-move, delete chip, open/closed-hand cursor or Delete-selected hotkey any more.
- **Per-display undo (3.3).** Pointer display from `NSEvent.mouseLocation` mapped to `NSScreen` and the stable display UUID.
- **Copy screenshot (3.9).** `PasteboardService`: `NSPasteboard.general.clearContents()`, `setData(png, forType: .png)` and an `NSImage` for TIFF-only readers; writing needs no permission (verify in the sandbox). Same permission flow as Save screenshot.
- **Whiteboard (3.15).** A layer-backed `WhiteboardView` (board color) below the canvas; two committed-layer groups per overlay; capture skipped for a board display; opened from a Settings Whiteboard section (display picker, Open board, board color) as on Windows.
- **Whiteboard pictures (3.17, Scenario 36).** Implemented locally but not fully accepted; see [parity](PARITY.md). Raster files use ImageIO (`CGImageSourceCreateThumbnailAtIndex`, `kCGImageSourceThumbnailMaxPixelSize` 4096); SVG uses `NSImage` after a conservative safety scan. Verify SVG support on macOS 14. Picture layers follow board shape order; a non-hit-testable selection layer shows the outline and corner handles; `NSOpenPanel` filters supported types. The model and `board-images.json` vector are shared; extreme-aspect-ratio resizing differs from the current Windows cap as recorded in parity.
- **Live background (3.8a).** `LiveCaptureService` uses an `SCStream` per display with `SCContentFilter(display:excludingWindows:)` (no screen-share flicker issue on macOS), `minimumFrameInterval` 1/30 s, a small `queueDepth`, `showsCursor = false`; each frame's `IOSurface` becomes the `contents` of the frozen-background layer. A system recording indicator may appear during continuous capture (verify; mention it in the Drawing note and the review notes).

#### 6.4.13 Four-color palette and native color dialog (Roadmap Scenario 30)

**Status:** deferred port plan. No Mac code exists; nothing here has run on a Mac. Behavior is the contract in 3.2 (`C-COL-1` to `C-COL-6`); this section is how Swift meets it.

**Files (proposed):** `DronaCore/.../Domain/Style/{SwatchColor,Swatches,CustomColor,CheckInk,Hsv}.swift`, `.../Application/Settings/AppSettings.swift`, `DronaAnnotator/Toolbar/Controls/ColorSwatchRow.swift`, `.../Toolbar/NativeColorDialogCoordinator.swift`, `.../Platform/{CarbonHotkeyService,SettingsStore}.swift`, tests in `DronaCoreTests` and `DronaAnnotatorTests`.

1. **Core palette.** `SwatchColor` is a `Codable`, `Equatable`, `Sendable` value (name, normalized hex, check ink, default key, `isCustom`). `Swatches.all` is exactly Red `#D40007`, Orange `#C54B00`, Yellow `#FEE000`, Green `#2A7350` with keys `1` to `4`. `CustomColor.parse` accepts an optional `#`, three or six digits, any case, and returns an uppercase `#RRGGBB` or `nil`. `CheckInk.for` implements the WCAG contrast rule (dark `#1A1300` unless white has strictly higher contrast). `Swatches.resolve(index:customColor:)` maps 0 to 3 to fixed swatches, 8 to the custom value, and everything else (or an invalid custom value) to Red. Port the cases of `custom-color.json` first, including `Hsv` so the `hsvRoundTrip` vector passes (utilities only; there is no picker panel).

```swift
public enum Swatches {
    public static let all: [SwatchColor] = [
        .fixed("Red",    "#D40007", key: "1"),
        .fixed("Orange", "#C54B00", key: "2"),
        .fixed("Yellow", "#FEE000", key: "3"),
        .fixed("Green",  "#2A7350", key: "4"),
    ]
    public static func resolve(index: Int, customColor: String?) -> SwatchColor {
        switch index {
        case 0...3: return all[index]
        case 8:     return customColor.flatMap(CustomColor.parse).map(SwatchColor.custom) ?? all[0]
        default:    return all[0]                  // includes legacy 4...7
        }
    }
}
```

2. **Swatch gestures.** Each swatch is a small `NSView` (wrapped with `NSViewRepresentable`) that overrides `mouseDown` (without calling `super`, so `mouseUp` is delivered to it) and `mouseUp`, and reads `event.clickCount`. Count 1 selects the fixed color; count 2 opens the dialog. Do **not** stack SwiftUI `onTapGesture(count: 1)` and `(count: 2)` on the same view: they delay or double-fire. `acceptsFirstMouse` returns `true` (the toolbar is a non-activating panel). Set an accessibility role of radio button, the color name as label, and the shortcut in `.help`.

```swift
final class SwatchNSView: NSView {
    var onSelect: (() -> Void)?
    var onOpenDialog: (() -> Void)?
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
    override func mouseDown(with event: NSEvent) { /* swallow; handle on mouseUp */ }
    override func mouseUp(with event: NSEvent) {
        guard bounds.contains(convert(event.locationInWindow, from: nil)) else { return }
        switch event.clickCount {
        case 1:  onSelect?()
        case 2:  onOpenDialog?()
        default: break                 // a third click must not reopen the dialog
        }
    }
}
```

3. **One coordinator owns the shared panel.** `NSColorPanel.shared` is a process-wide singleton, so an `@MainActor NativeColorDialogCoordinator` is created once by `CompositionRoot` (never inside a SwiftUI `body`). `present(initialHex:onCommit:)` is **idempotent while open** (a second double-click only brings the panel to front), so a click burst cannot open two choosers. Because the panel is reused, every opening re-initializes its color and **replaces** target, action, accessory view and callbacks; every close restores what it saved.

4. **Explicit Done and Cancel.** The panel's change action only updates `pendingColor`; it never touches the toolbar's current style. Done and Cancel are buttons in the panel's `accessoryView` (Done: Return key equivalent; Cancel: Escape key equivalent, verify that Escape reaches the button on the pinned SDK). Done, Cancel, Escape and the window's close button all call one idempotent `finish(confirmed:)`.

5. **Panel and window setup (agent app).** Set `showsAlpha = false`, `mode = .RGB`, and, because the app is an accessory app with non-activating panels: `hidesOnDeactivate = false` (otherwise the panel disappears when another app is frontmost), `level` = the dialog level of 6.4.3 (status bar + 3, above overlays and toolbar), `collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]` so it shows over full-screen Spaces like the overlays do, and place it on the toolbar's screen via the existing window-order coordinator. Record the frontmost application first, call `NSApp.activate(ignoringOtherApps: true)` so the panel can take keyboard focus, then `makeKeyAndOrderFront`. On close restore the saved panel configuration and give focus back to the recorded application; never make an overlay key, and never terminate or hide the whole app when the shared panel closes.

6. **Input isolation.** On open the coordinator takes a **suspension token** from the hotkey service (`suspend(.colorDialog)`) and releases it inside `finish` on every path, including conversion failure. Tokens are counted, so an outer suspension (Settings, text entry, shortcut recorder) is never overwritten. While the dialog is up, `A`, `R`, `1`, arrows and Space belong to its controls, `Esc` closes only the dialog, and Drawing is never left.

7. **Conversion.** Create the initial `NSColor` in sRGB from the swatch hex. On Done, `usingColorSpace(.sRGB)`, clamp each channel to 0...1, round to bytes, and format uppercase hex; never persist localized color names or Display P3 components. If conversion returns `nil`, keep the last valid color and leave the dialog usable. Alpha is ignored (opacity stays on the slider).

```swift
func annotationHex(from color: NSColor) -> String? {
    guard let rgb = color.usingColorSpace(.sRGB) else { return nil }
    func byte(_ c: CGFloat) -> Int { Int((min(1, max(0, c)) * 255).rounded()) }
    return String(format: "#%02X%02X%02X", byte(rgb.redComponent), byte(rgb.greenComponent), byte(rgb.blueComponent))
}
```

```swift
@MainActor
final class NativeColorDialogCoordinator: NSObject {
    private let hotkeys: HotkeySuspending          // returns a counted token
    private let layering: WindowLayering           // dialog level, screen placement, ordering
    private var token: SuspensionToken?
    private var saved: SavedPanelState?
    private var previousApp: NSRunningApplication?
    private var pendingHex: String?
    private var onCommit: ((String) -> Void)?
    private var isOpen = false

    func present(initialHex: String, onCommit: @escaping (String) -> Void) {
        guard !isOpen else { NSColorPanel.shared.orderFrontRegardless(); return }
        isOpen = true
        self.onCommit = onCommit
        pendingHex = nil
        previousApp = NSWorkspace.shared.frontmostApplication
        token = hotkeys.suspend(.colorDialog)

        let panel = NSColorPanel.shared
        saved = SavedPanelState(panel)             // level, behavior, accessoryView, target/action, alpha, mode
        panel.showsAlpha = false
        panel.mode = .RGB
        panel.hidesOnDeactivate = false
        panel.level = layering.dialogLevel
        panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]
        panel.accessoryView = makeDoneCancelView()
        panel.color = NSColor(annotationHex: initialHex) ?? .red
        panel.setTarget(self)
        panel.setAction(#selector(colorChanged(_:)))
        NotificationCenter.default.addObserver(self, selector: #selector(panelClosed),
                                               name: NSWindow.willCloseNotification, object: panel)
        layering.place(panel, onScreenOfToolbar: true)
        NSApp.activate(ignoringOtherApps: true)
        panel.makeKeyAndOrderFront(nil)
    }

    @objc private func colorChanged(_ panel: NSColorPanel) { pendingHex = annotationHex(from: panel.color) }
    @objc private func donePressed()  { finish(confirmed: true) }
    @objc private func cancelPressed() { finish(confirmed: false) }
    @objc private func panelClosed()  { finish(confirmed: false) }

    private func finish(confirmed: Bool) {                 // idempotent: every close path ends here
        guard isOpen else { return }
        isOpen = false
        NotificationCenter.default.removeObserver(self, name: NSWindow.willCloseNotification, object: NSColorPanel.shared)
        if confirmed, let hex = pendingHex ?? annotationHex(from: NSColorPanel.shared.color) { onCommit?(hex) }
        saved?.restore(NSColorPanel.shared)
        NSColorPanel.shared.orderOut(nil)
        token?.release(); token = nil
        previousApp?.activate(); previousApp = nil
        onCommit = nil; pendingHex = nil
    }
}
```

8. **Style and persistence.** `onCommit` goes through the toolbar's normal color-selection action, which copies the color into **subsequent** immutable shapes only. Persist `customColor` as hex and `colorIndex: 8`; store 0 to 3 for fixed swatches. **Keep the last `customColor` when a fixed swatch is chosen** (the contract says so; do not port the Windows clearing). Old settings: indices 4 to 7 resolve to Red, `Color5` to `Color8` shortcut entries are dropped, and the shortcut editor lists only the four active color actions.
9. **Themes.** Theme changes restyle the toolbar and the dialog chrome only; a custom color is identical in forced Light, Dark and System.
10. **Automated checks.** `DronaCoreTests`: palette and default keys, parser, contrast, invalid-custom fallback, index resolution (`custom-color.json`). `DronaAnnotatorTests` with fake hotkey and window services: Done applies once, Cancel/Escape/close apply nothing, suspension tokens are balanced on every path (including conversion failure), an already-open request does not open a second panel, committed marks never change. UI tests: four controls, keyboard traversal, accessible labels, one dialog per double-click.
11. **Hands-on checks (record in `docs/qa/records/`):** two displays at 1x and 2x; dialog opened from horizontal and vertical toolbars; another app focused underneath; over a full-screen Space; keyboard-only Done and Cancel; each of the panel's color modes; System theme change; text entry with `A`, `R`, `1`. A Windows build or synthetic input is not Mac evidence.

**Mac completion gate:** confirm and cancel behavior, focus and hotkey scopes, layer order, and `customColor` persistence pass on real hardware.

#### 6.4.14 Eraser: shape and pixel modes (Roadmap Scenario 31)

**Status:** deferred port plan. No Mac code exists. Behavior is the contract in 3.2a (`C-ERA-1` to `C-ERA-8`).

**Files (proposed):** `DronaCore/.../Domain/Shapes/{Shape,ErasedSegment}.swift`, `.../Domain/History/{DeleteShapeCommand,ErasePixelsCommand}.swift`, `.../Application/EraserController.swift`, `.../Application/Settings/AppSettings.swift`, `DronaAnnotator/Overlay/{CanvasView,ShapeLayerFactory,EraserMaskRenderer,EraserCursorView}.swift`, `.../Toolbar/Controls/EraserButton.swift`, `.../Settings/DrawingView.swift`, `.../Platform/{CarbonHotkeyService,SettingsStore}.swift`, `.../Overlay/LayerExportCompositor.swift`.

1. **State.** `EraserMode: String, Codable, Sendable` with raw values `Shape` and `Pixel`; missing or unknown means Shape. `shapeSelection` (default false) is the stored switch; `Select`/`ToolSelect` are stored compatibility ids, every visible label says **Eraser**. `ErasedSegment` uses display-local top-left points like all shapes. `DronaCore` imports neither AppKit nor Core Animation.
2. **Visibility.** **Enable Eraser tool** in Drawing settings is bound to the app model; the Eraser button appears after Text when On and disappears immediately when Off. Turning it Off while active cancels any unfinished pixel gesture, then selects Arrow. Both values go through the debounced settings writer and never reset completed history.
3. **Mode menu.** `EraserButton` is an AppKit-backed control that opens an `NSMenu` on secondary click **and** on control-click, with exactly **Erase by Shape** and **Erase by Pixel**. Both call one `chooseMode` action; `NSMenuItem.state` is set from the model each time the menu opens (`.on` for the current mode, `.off` for the other), so choosing the checked entry keeps it checked and the two can never both be off. Verify placement of the pop-up menu above the overlay level.

```swift
final class EraserButtonView: NSView {
    var currentMode: () -> EraserMode = { .shape }
    var onChooseMode: ((EraserMode) -> Void)?
    var onSelectTool: (() -> Void)?

    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
    override func mouseDown(with event: NSEvent) {
        event.modifierFlags.contains(.control) ? showMenu(event) : onSelectTool?()
    }
    override func rightMouseDown(with event: NSEvent) { showMenu(event) }

    private func showMenu(_ event: NSEvent) {
        let menu = NSMenu()
        for (title, mode) in [("Erase by Shape", EraserMode.shape), ("Erase by Pixel", .pixel)] {
            let item = NSMenuItem(title: title, action: #selector(choose(_:)), keyEquivalent: "")
            item.target = self
            item.representedObject = mode.rawValue
            item.state = (currentMode() == mode) ? .on : .off
            menu.addItem(item)
        }
        NSMenu.popUpContextMenu(menu, with: event, for: self)
    }
    @objc private func choose(_ item: NSMenuItem) {
        if let raw = item.representedObject as? String, let m = EraserMode(rawValue: raw) { onChooseMode?(m) }
    }
}
```

4. **Shortcut `E`.** Register compatibility action `ToolSelect` as `E` (`kVK_ANSI_E`, no modifiers) in the **Drawing scope only while the setting is On**. Recompute registration whenever the setting, the mode or the scope changes, not only when the toolbar is shown, so another app always receives `E` when Drona is not entitled to it. Migrate stored `S` to `E`, keep other custom or unassigned bindings, drop `DeleteSelected` (no editor row), and show the current binding in the cursor chip.
5. **Pointer routing.** `CanvasView.mouseDown`, `mouseDragged` and `mouseUp` drive the Eraser without calling the drawing-only shape-creation path. Convert `event.locationInWindow` with the view's own conversion, then to the top-left display coordinates shapes use. Capture the display or board id and the mode at pointer-down. Secondary and control clicks never erase. Keep `acceptsFirstMouse` and the non-activating panel behavior. AppKit keeps delivering `mouseDragged` until `mouseUp` even outside the window, so do not cancel on mouse exit.
6. **Erase by Shape.** Scan committed shapes of that display from the top using the shared hit rule (3.2a): stroked/filled arrow, outline, smoothed pen and text hit geometry. Execute `DeleteShapeCommand` for the first hit, keeping the shape value, display or board id and original list index. Held dragging repeats; each removal has its own undo entry. Track the id removed on pointer-down so `mouseUp` cannot remove a second shape under a stationary click. Empty interiors never hit.
7. **Pixel geometry.** Radius is 10 points (a 20-point diameter, the same as 20 Windows DIP). A tap adds a disk; movement adds a capsule between the previous and current points. A broad phase rejects shapes whose padded ink bounds miss the segment; the exact test uses **remaining ink**: the filled area, the widened stroke and the laid-out glyph outlines, minus earlier cutouts. With macOS 14 as the minimum, `CGPath` boolean operations are available (`union`, `subtracting`, `intersects`; verify behavior and speed on complex paths), together with `copy(strokingWithWidth:lineCap:lineJoin:miterLimit:)` for widened strokes and CoreText glyph paths for text. Use the same pen smoothing and text layout as normal rendering. Never treat an unfilled interior or a text bounding box as solid ink.
8. **Transparent masks (decide in the Scenario 31 spike).** Each affected shape's own container layer gets a `mask`; there is never a global eraser overlay and never a white or background-colored stroke. Two candidates, measured with 2,000 shapes on a 2 x 4K setup:
   - **A. Vector mask (preferred candidate).** A `CAShapeLayer` mask whose path is `paddedInkBounds` minus the union of all cutout capsules (`CGPath.subtracting`). Resolution-independent, trivial memory, no re-rasterization at 1x/2x. Keep a running per-shape cutout union in the platform layer (not in Core) so each new segment is one `union`, not a rebuild. Watch for the cost of boolean ops on long pen strokes.
   - **B. Bitmap alpha mask (fallback).** An RGBA bitmap (opaque, then segments cleared) sized to the **full ink bounds plus padding**, at `backingScaleFactor`. The mask frame must cover **all** retained ink, otherwise Core Animation clips it. A screen-sized shape at 2 x 4K costs about 33 MB per mask, which conflicts with decision D14 ("no full-screen bitmap except the frozen background") and the budget in 6.8, so cap sizes or fall back to A for large shapes.
     Whatever is chosen: only shapes that have segments get a mask, masks are rebuilt in a `CATransaction` with implicit actions disabled, and mask orientation and origin must be verified on a Mac.

```swift
import QuartzCore

enum EraserMaskRenderer {
    /// Candidate A: retained area = padded ink bounds minus the union of all cutouts.
    static func makeVectorMask(inkBounds: CGRect, segments: [ErasedSegment]) -> CAShapeLayer {
        let cutouts = segments.map(capsule).reduce(nil as CGPath?) { $0?.union($1) ?? $1 }
        let retained = CGPath(rect: inkBounds, transform: nil)
            .subtracting(cutouts ?? CGPath(rect: .zero, transform: nil))
        let mask = CAShapeLayer()
        mask.path = retained
        mask.fillColor = CGColor(gray: 0, alpha: 1)       // alpha is what matters
        return mask
    }

    private static func capsule(_ s: ErasedSegment) -> CGPath {
        let r = CGFloat(s.radius), a = CGPoint(x: s.start.x, y: s.start.y), b = CGPoint(x: s.end.x, y: s.end.y)
        if a == b { return CGPath(ellipseIn: CGRect(x: a.x - r, y: a.y - r, width: 2 * r, height: 2 * r), transform: nil) }
        let line = CGMutablePath(); line.move(to: a); line.addLine(to: b)
        return line.copy(strokingWithWidth: 2 * r, lineCap: .round, lineJoin: .round, miterLimit: 1)
    }
}

/// Candidate B (fallback): clear one segment inside an alpha-capable mask bitmap that was first filled opaque.
func clearEraserSegment(in mask: CGContext, start: CGPoint, end: CGPoint, radius: CGFloat) {
    mask.saveGState(); defer { mask.restoreGState() }
    mask.setBlendMode(.clear)
    if start == end {
        mask.fillEllipse(in: CGRect(x: start.x - radius, y: start.y - radius, width: 2 * radius, height: 2 * radius))
    } else {
        mask.setLineCap(.round); mask.setLineWidth(2 * radius)
        mask.beginPath(); mask.move(to: start); mask.addLine(to: end); mask.strokePath()
    }
}
```

Never run `.clear` against the composited background; only against the dedicated mask bitmap. 9. **Live preview and cursor.** Update immutable shape replacements and masks inside `CATransaction.setDisableActions(true)`. `EraserCursorView` draws a 20-point ring that follows the erase center, is not hit-testable, and hides when the pointer leaves, the mode changes, input is suspended or Drawing ends. Marks behind a cutout show the frozen or live background, or the whiteboard, beneath. 10. **Gesture and history.** An `@MainActor EraserController` (Core, no AppKit) records each affected shape's original value **once** per pixel gesture and applies segment additions for the preview. On pointer-up it hands **one** `ErasePixelsCommand` (before and after for every changed shape) to the coordinator as an **already-applied** command (`record(applied:)`, so it is not applied twice); Undo and Redo replace those values at their existing indices. Gestures that intersect no remaining ink record nothing.

```swift
@MainActor
final class EraserController {
    private enum Gesture {
        case shape(removed: Set<UUID>)
        case pixel(surface: SurfaceID, last: Vec2, before: [UUID: Shape], after: [UUID: Shape])
    }
    private var gesture: Gesture?

    func pointerDown(_ p: Vec2, surface: SurfaceID, mode: EraserMode) {
        switch mode {
        case .shape:
            gesture = .shape(removed: [])
            deleteTopmost(at: p, surface: surface)
        case .pixel:
            gesture = .pixel(surface: surface, last: p, before: [:], after: [:])
            erase(from: p, to: p)
        }
    }
    func pointerDragged(_ p: Vec2) {
        guard let g = gesture else { return }
        switch g {
        case .shape:                     deleteTopmost(at: p, surface: currentSurface)   // skips ids already removed
        case .pixel(_, let last, _, _):  erase(from: last, to: p)
        }
    }
    func pointerUp() {
        defer { gesture = nil }
        if case .pixel(let surface, _, let before, let after) = gesture, !after.isEmpty {
            history.record(applied: ErasePixelsCommand(surface: surface, before: before, after: after))
        }
    }
    func cancel() {                       // Esc during a gesture, tool change, setting Off, suspension, teardown
        if case .pixel(_, _, let before, _) = gesture { store.restore(before.values) }
        gesture = nil                     // shape-mode removals already committed stay individually undoable
    }
}
```

11. **Cancellation and lifecycle.** Escape during a held pixel gesture, a tool change, disabling the setting, input suspension, view or window teardown and display removal all go through `cancel()` (restore preview ink before releasing masks). After the gesture is cancelled, the normal mode-controller Escape behavior resumes. Reset, Clear and Undo during an unfinished gesture cancel it first so stale shapes are never restored.
12. **History routing.** Tag Eraser commands with the affected display or board id (Scenarios 32 and 34): they go to that display's history (per-display undo On) or the board's own history, and never combine marks from another surface into one gesture. Until those scenarios exist, use the global history of Scenario 4.
13. **Export.** `LayerExportCompositor` applies the same per-shape masks in its isolated render tree at output scale 1x/2x and excludes the cursor ring and menu. Erased pixels must reveal the capture's original opaque colors (or the board's white), retained ink keeps its group opacity, and later marks across a hole are fully visible.
14. **Automated checks.** `DronaCoreTests`: defaults and migration (`S` to `E`, dropped `DeleteSelected`), `eraserMode` persistence, hit-testing vectors, `ErasePixelsCommand` Undo and Redo, one command per gesture, no-op interiors, cancellation, per-surface isolation, and (proposed) `eraser-segments.json`. `DronaAnnotatorTests` with fakes: exclusive menu states, default-Off behavior, **registration counts for `E`** across setting and scope changes. Bitmap tests render all five tools at 1x and 2x and assert zero alpha in erased ink, unchanged alpha and color elsewhere, no gaps between widely spaced samples, overlap erasure, later marks, and identical exported cutouts.
15. **Hands-on checks (record in `docs/qa/records/`):** secondary-click and control-click with leading ticks; primary drag across the window and display edge; mixed Retina and non-Retina alignment; `E` from another app with the setting On and Off; cancellation by dialog or mode change; Undo and Redo after erasing overlaps and text; export and paste transparency; screen-share visibility; 2,000-shape responsiveness and mask memory recovery.

**Mac completion gate:** both check-marked modes, `E` scoping, transparent per-shape masks, gesture history and cancellation, 1x/2x exports and the hardware checks pass. The roadmap's Scenario 31 gate also requires spec and parity reconciliation of the retired `C-SEL` rules.

### 6.5 Dependencies (macOS)

No third-party dependency is required. Optional: `KeyboardShortcuts` (MIT), SwiftLint (development tool only). No networking, analytics or crash-reporting packages.

### 6.6 Build, run, CI (macOS)

```bash
swift test --package-path macos/DronaCore
xcodebuild -project macos/DronaAnnotator.xcodeproj -scheme DronaAnnotator -destination 'platform=macOS' build test
```

- `ci-macos.yml` on `macos-latest`, triggered by changes under `macos/**` or `shared/**`: the two commands above plus the "no UI import in DronaCore" check. On tags: archive, export, upload (secrets in repository secrets only).

### 6.7 Testing (macOS)

| Level     | What                                                                          | Where                              |
| --------- | ----------------------------------------------------------------------------- | ---------------------------------- |
| Unit      | History, geometry, shortcuts, modes, settings, using the shared vectors       | `DronaCoreTests`                   |
| App logic | View models, hotkey scope logic, display parsing with fakes                   | `DronaAnnotatorTests`              |
| Visual    | Golden images of rendered layers (own goldens, not shared with Windows)       | `DronaAnnotatorTests`              |
| UI        | Limited for overlay apps                                                      | `DronaAnnotatorUITests` (optional) |
| Manual    | Overlay, Spaces, full-screen apps, hotkeys, permission flow, TestFlight build | `docs/qa/checklist-macos.md`       |
| Soak      | 30 minutes, 2 to 3 displays, memory flat                                      | Before each release                |

**Scenarios 30 and 31:** palette, parser and contrast cases run in `DronaCoreTests` against `custom-color.json`; Eraser history, migration and hit-testing run against `hit-testing.json` and `history-sequences.json`; coordinator, suspension-token and `E` registration tests use fakes in `DronaAnnotatorTests`; mask rendering uses own golden bitmaps at 1x and 2x. Real input, focus, layer order and performance are manual (`docs/qa/checklist-macos.md`).

### 6.8 Performance and memory budget (macOS, targets to validate in the spikes)

| Measure                                         | Target                                                                                                                                                      |
| ----------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Idle in Background, 2 x 1080p                   | Total memory footprint under about 60 MB                                                                                                                    |
| Idle in Background, 2 x 4K                      | Under about 90 MB                                                                                                                                           |
| Drawing with frozen background, 2 x 1080p       | Under about 120 MB                                                                                                                                          |
| Drawing with frozen background, 2 x 4K          | Under about 200 MB                                                                                                                                          |
| CPU while idle                                  | Under 1%                                                                                                                                                    |
| Pointer to ink latency                          | Within one frame                                                                                                                                            |
| Capture for the frozen background               | Under 100 ms at 1080p, under 250 ms at 4K                                                                                                                   |
| App size                                        | Under about 20 MB                                                                                                                                           |
| Drawing with Live background, 2 x 1080p, 30 fps | Added CPU under about 8%, memory under about 2 display frames more, ink latency unchanged; check energy impact                                              |
| Whiteboard open                                 | No extra bitmap                                                                                                                                             |
| Eraser, 2,000 shapes, pixel mode                | Pointer move to updated preview within one frame; no full-screen mask bitmap kept; memory returns to baseline after Undo or Clear (validate in Scenario 31) |

### 6.9 macOS risks and checks before release

| ID   | Risk                                                                                                                                                                              | Mitigation                                                                                                                                                                                                                                                                                                                                                                                                                                                                 |
| ---- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| RM1  | Overlay does not cover the menu bar or Dock, or stops covering after Space changes                                                                                                | Level above the menu bar; override `constrainFrameRect`; re-order on Space and activation notifications (Scenario 2)                                                                                                                                                                                                                                                                                                                                                       |
| RM2  | **Mac App Store review of an always-on-top overlay with screen capture is the biggest unknown, and the business model depends on it**                                             | **Phase 0:** a minimal but real sandboxed app (overlay, a few drawing tools, Carbon hotkey, ScreenCaptureKit) goes through TestFlight and is **submitted to App Review with manual release**, still before any other macOS scenario, once a Mac and an Apple Developer Program membership exist (next year). Clear review notes. Similar annotation apps are on the store, which suggests feasibility, but each review is independent and later updates are reviewed again |
| RM3  | Screen Recording permission friction and periodic reminders                                                                                                                       | Explain before the prompt; work without capture if declined; document                                                                                                                                                                                                                                                                                                                                                                                                      |
| RM4  | Carbon hotkeys and the sandbox                                                                                                                                                    | Verify in the sandboxed build (Scenario 2); no Accessibility permission                                                                                                                                                                                                                                                                                                                                                                                                    |
| RM5  | Non-activating panel behavior for text editing                                                                                                                                    | `allowsKey` toggling; verify typing works while another app is active                                                                                                                                                                                                                                                                                                                                                                                                      |
| RM6  | Mixed Retina and non-Retina displays                                                                                                                                              | Points-based frames; test the matrix                                                                                                                                                                                                                                                                                                                                                                                                                                       |
| RM7  | Notch screens and auto-hiding menu bar                                                                                                                                            | Use `NSScreen.frame`, not `visibleFrame`; test                                                                                                                                                                                                                                                                                                                                                                                                                             |
| RM8  | Learning curve and maintenance of a second app by one developer                                                                                                                   | Contract and shared vectors; follow the same scenario order                                                                                                                                                                                                                                                                                                                                                                                                                |
| RM9  | Carbon hotkeys are a legacy API with no guaranteed future                                                                                                                         | Behind `HotkeyRegistering`; documented fallbacks in 6.4.5, tried in the Phase 0 spike                                                                                                                                                                                                                                                                                                                                                                                      |
| RM10 | Continuous capture for the live background may show a system recording indicator and uses more energy                                                                             | Opt-in setting, default Off; explain in the Drawing note and in the review notes; measure energy                                                                                                                                                                                                                                                                                                                                                                           |
| RM11 | `SMAppService` behavior depends on app location and user approval                                                                                                                 | Handle every `status`; test in `/Applications` and elsewhere and in the sandboxed build; never re-enable a user-disabled item                                                                                                                                                                                                                                                                                                                                              |
| RM12 | The shared `NSColorPanel` is process-wide and can sit under the overlays, hide on deactivation in an accessory app, lose keyboard focus, or leak drawing keys                     | `NativeColorDialogCoordinator` (6.4.13): `hidesOnDeactivate = false`, dialog level, `canJoinAllSpaces`, counted hotkey suspension released on every path, saved and restored panel state; hands-on checks over full-screen Spaces and with another app focused                                                                                                                                                                                                             |
| RM13 | Per-shape erase masks may cost too much memory or CPU (bitmap masks on large shapes; boolean path operations on long pen strokes), and a registered `E` could outlive the setting | Spike chooses vector or bitmap masks (6.4.14, item 8) against the budget in 6.8; masks only on erased shapes; `E` registered only while the setting is On and recomputed on every settings or scope change                                                                                                                                                                                                                                                                 |

**Checks before release:** overlay on every display, over other apps' full-screen Spaces, covering the menu bar and Dock; click-through works; first click on the toolbar registers; no Dock icon or app-switcher entry; Carbon hotkeys work in the sandboxed build without Accessibility permission; Screen Recording prompt appears once, with the explanation first; notch screens; external displays with negative coordinates; Retina and non-Retina mix; light and dark menu-bar icon; TestFlight build installs and runs offline; the color dialog opens above the overlays on the toolbar's display, takes keyboard focus and returns focus to the previous app; Done, Cancel and Esc each leave Drawing intact; the Eraser right-click menu shows exactly one check; `E` reaches other apps while the Eraser setting is Off.

---

## 7. Cross-Cutting

### 7.1 Security, privacy, permissions

- **Offline by design:** no network code or permission in any build (the MSIX declares no network capability; the sandboxed Mac build has no network entitlement). No telemetry, no accounts.
- **Screen content:** frozen and live backgrounds live only in memory. A PNG is written only when the user presses Save screenshot, and an image is placed on the clipboard only when the user presses Copy screenshot. The app never reads the clipboard. Whiteboards live only in memory.
- **Logs:** local only; never contain screen content, typed text or document paths.
- **Permissions:** Windows needs none. macOS needs Screen Recording (explained first), also for the live background; Launch at login needs the user's approval in the OS only if the OS asks for it. No Accessibility permission is needed.
- **Signing:** Windows (Store or code-signing certificate); macOS (Apple Distribution / Developer ID).

### 7.2 Shared risks

| ID  | Risk                                                                                                                                                                                                                                                                                   | Mitigation                                                                                                                                                                                                                                                                 |
| --- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| RS1 | The two apps drift apart in behavior (very likely over a one-year gap)                                                                                                                                                                                                                 | Contract rule IDs and the coverage check, vector hash pinning, `parity-guard.py`, and `docs/PARITY-PENDING.md` as the macOS catch-up list (4.4). Both apps' tests run on every `shared/` change once macOS is active                                                       |
| RS2 | **Effort and maintenance of two native apps by one developer.** Planning guess: about 203 dev-days for Windows and about 180 for macOS before verification time (including Scenarios 29 to 36), roughly 25% more with hands-on verification; every later feature and fix is done twice | Scope options (roadmap section 5); a "port, do not redesign" rule for macOS; a go or no-go re-estimate after Windows v1.0 using real velocity; keep the contract small                                                                                                     |
| RS3 | Ambiguity in the contract                                                                                                                                                                                                                                                              | Resolve in section 3 first (and 3.14), then implement in both apps                                                                                                                                                                                                         |
| RS4 | **Hands-on verification cost.** Synthetic input is unreliable for overlay, hit-testing and hotkey checks; many acceptance items need a human on real hardware                                                                                                                          | Verification plan and test lab (roadmap section 4); diagnostic self-checks as evidence; about 25% time added                                                                                                                                                               |
| RS5 | **The frozen background is a visible behavior change** (everything behind the overlay looks paused while drawing)                                                                                                                                                                      | A setting, a toolbar toggle, Refresh, and a first-use hint (3.8); PO decision Q8                                                                                                                                                                                           |
| RS6 | **macOS feasibility would be discovered a year late**                                                                                                                                                                                                                                  | Phase 0 still runs before the rest of macOS is built (D19), so feasibility is known before Scenario 3 onward for macOS; Phase 0 itself is delayed to next year (no Apple Developer account yet), and Windows work (which needs no Mac) proceeds now in the meantime        |
| RS7 | No telemetry, so field bugs are found only through user reports                                                                                                                                                                                                                        | Local diagnostics, self-checks and an opt-in Export diagnostics (3.13)                                                                                                                                                                                                     |
| RS8 | **The last features add settings that multiply test combinations** (Eraser, per-display undo, live versus frozen background, whiteboard, whiteboard pictures)                                                                                                                          | Every setting defaults to Off; the policy and routing functions (`BackgroundPolicy`, `HistoryRouter`, `UndoTargetResolver`) are pure and covered by shared vectors; the final release gate re-runs the checklist with each setting Off and On (Roadmap, after Scenario 36) |

### 7.3 Open questions for the product owner

| ID  | Question                                                                                                                                                             | Default if unanswered                                                                                                         |
| --- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------- |
| Q1  | Confirm global undo across displays (D5)?                                                                                                                            | Yes                                                                                                                           |
| Q2  | Confirm Esc exits Drawing and Quit is tray-only (D11)?                                                                                                               | Yes                                                                                                                           |
| Q3  | Windows channel: Microsoft Store, direct installer, or both?                                                                                                         | Both                                                                                                                          |
| Q4  | Minimum macOS version (14 is simplest)?                                                                                                                              | macOS 14                                                                                                                      |
| Q5  | "Launch at login" in v1?                                                                                                                                             | **Decided:** Yes, as a switch that is Off by default (Roadmap Scenario 29)                                                    |
| Q6  | App icon, final name styling, copyright holder text?                                                                                                                 | Placeholders                                                                                                                  |
| Q7  | Fonts: keep Space Grotesk and IBM Plex Mono (check licenses) or use system fonts?                                                                                    | Keep, if licenses allow                                                                                                       |
| Q8  | Is a hard freeze of the whole screen while drawing acceptable as the **default**, given the Off switch (3.8)? Or should the default be Off and the freeze be opt-in? | **Decided:** On, with the Off switch and the first-use hint                                                                   |
| Q9  | Keep Phase 0 (macOS spike + App Review submission) as the first macOS work, even though no Apple Developer account exists yet to run it immediately?                 | **Decided:** Yes, keep Phase 0, delayed to next year, still before any other macOS scenario; Windows proceeds now, unaffected |
| Q10 | Which scope options does the PO accept to reduce the cost of two apps (roadmap section 5)?                                                                           | **Decided:** None — keep full scope; revisit after Windows v1.0 using real velocity                                           |
| Q11 | With per-display undo On, should Clear all clear only the target display (tooltip "Clear this display")?                                                             | Yes                                                                                                                           |
| Q12 | Should changing the per-display undo setting reset the Undo and Redo history (with a message)?                                                                       | Yes                                                                                                                           |
| Q13 | Whiteboard: white by default (the same in both themes) with a user-chosen board color, one board at a time, never saved?                                             | Yes                                                                                                                           |
| Q14 | When Live background and Freeze background are both On, does Live win?                                                                                               | Yes                                                                                                                           |
| Q15 | ~~Default Delete-shape key~~ **Retired in v0.3:** the Select tool and its Delete-selected shortcut no longer exist (the Eraser replaces them)                        | n/a                                                                                                                           |
| Q16 | How is a selected custom color shown in the toolbar, now that there is no custom cell? (design owner)                                                                | Decide before Scenario 30 is certified; no check mark is required by the contract                                             |
| Q17 | Should `Esc` during a held pixel-erase gesture cancel the gesture instead of exiting Drawing?                                                                        | Yes (proposed in 3.2a; confirm against the Windows build)                                                                     |
| Q18 | Do saved `colorIndex` values 4 to 7 (old eight-swatch palette) resolve to Red?                                                                                       | Yes (proposed in 3.11)                                                                                                        |
| Q19 | Stored name of the Eraser switch: `shapeSelection` (this spec) or `shapeSelectionEnabled` (named in the Roadmap's Windows notes)?                                    | Reconcile in `settings.schema.json` before certification; this spec uses `shapeSelection`                                     |
| Q20 | Whiteboard pictures: PNG, JPEG, BMP, GIF, TIFF, ICO and SVG, memory only, selected, moved and resized with the aspect ratio kept, no clipboard or drag and drop?     | Yes (product owner, 2026-10-13; Roadmap Scenario 36)                                                                          |

---

## 8. Appendices

### A. Windows `app.manifest` (sketch)

```xml
<assembly xmlns="urn:schemas-microsoft-com:asm.v1" manifestVersion="1.0">
  <trustInfo xmlns="urn:schemas-microsoft-com:asm.v2">
    <security><requestedPrivileges>
      <requestedExecutionLevel level="asInvoker" uiAccess="false"/>
    </requestedPrivileges></security>
  </trustInfo>
  <application xmlns="urn:schemas-microsoft-com:asm.v3">
    <windowsSettings>
      <dpiAwareness xmlns="http://schemas.microsoft.com/SMI/2016/WindowsSettings">PerMonitorV2</dpiAwareness>
      <longPathAware xmlns="http://schemas.microsoft.com/SMI/2016/WindowsSettings">true</longPathAware>
    </windowsSettings>
  </application>
  <compatibility xmlns="urn:schemas-microsoft-com:compatibility.v1">
    <application><supportedOS Id="{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}"/></application> <!-- Windows 10 and 11 -->
  </compatibility>
</assembly>
```

### B. macOS `Info.plist` essentials and entitlements (sketch)

```xml
<key>CFBundleIdentifier</key><string>com.drona.annotator</string>
<key>CFBundleName</key><string>Drona Annotator</string>
<key>LSUIElement</key><true/>
<key>LSMinimumSystemVersion</key><string>14.0</string>
<key>LSApplicationCategoryType</key><string>public.app-category.education</string>
<key>NSHumanReadableCopyright</key><string>© ...</string>
```

Mac App Store entitlements (`Drona.MAS.entitlements`):

```xml
<key>com.apple.security.app-sandbox</key><true/>
<key>com.apple.security.files.user-selected.read-write</key><true/>
<key>com.apple.security.assets.pictures.read-write</key><true/>
```

### C. `tokens.json` shape (sketch)

```json
{
  "colors": {
    "light": { "surface": "#F5F6FA", "ink": "#1C1F26", "accent": "#E8A317" },
    "dark": { "surface": "#1B1E27", "ink": "#E8EAF0", "accent": "#E8A317" }
  },
  "swatches": [
    { "name": "Red", "hex": "#D40007", "key": "1" },
    { "name": "Orange", "hex": "#C54B00", "key": "2" },
    { "name": "Yellow", "hex": "#FEE000", "key": "3" },
    { "name": "Green", "hex": "#2A7350", "key": "4" }
  ],
  "checkInk": { "dark": "#1A1300", "light": "#FFFFFF" },
  "eraser": { "radius": 10 },
  "sizes": { "toolbarHeight": 48, "buttonSize": 32, "radius": 12 },
  "fonts": { "ui": "Space Grotesk", "mono": "IBM Plex Mono" }
}
```

(The four swatch values, the check inks and the eraser radius are final per Roadmap Scenarios 30 and 31; the other values are placeholders until the design owner supplies the final tokens.)

---

_End of document._
