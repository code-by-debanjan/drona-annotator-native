# Drona Annotator: Technical Specification (Native Edition)

### Windows: C# + WPF · macOS: Swift + AppKit / SwiftUI

Version 0.2 (Native) · Draft · October 2026
Companion document: `DRONA_ANNOTATOR_ROADMAP.md` (v0.7). Version 0.2 adds the final feature set (sections 1.5, 3.15, 3.16 and the rules marked in 3.14).
Replaces: the C# + Avalonia specification and the earlier Flutter specification. Feature intent is kept; the stack and architecture change (section 2).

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

Screen or video recording, cloud sync or sharing, stylus pressure and tilt, resizing, rotating or re-styling a shape after it is drawn, multi-select and copy/paste of shapes, saving or reopening annotations or whiteboards, import and export of shortcut settings, localization (English only), Linux support, mobile.

### 1.5 Final feature set and scope freeze

Besides the core product, the feature set contains exactly seven additions, built as Roadmap Scenarios 29 to 35: **Launch at login**, **Custom color picker**, **Select, move and delete a shape** (a setting), **Per-display undo** (a setting), **Copy screenshot to the clipboard**, **Whiteboard mode** (a button with a display chooser) and **Live background drawing without a full freeze** (a setting). Every optional behavior is **off by default**, so a new install behaves like the core product.

**Once these are done there is no further feature development.** Later work is limited to bug fixes, store and OS-compatibility requirements and security updates. A new feature needs a new product decision and a new version of this document.

---

## 2. Key Decisions

| ID  | Decision                                                                                                                                                                                                                                                                                                                                                                                                                                                 | Notes                                                                                                                                                                                |
| --- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| D1  | **Two native apps:** C# + WPF (Windows) and Swift + AppKit/SwiftUI (macOS). No shared source code                                                                                                                                                                                                                                                                                                                                                        | Chosen for direct OS access and the smallest footprint                                                                                                                               |
| D2  | **Contract-first parity.** Behavior is specified once (section 3). Tests in both apps read the same JSON vectors (section 4)                                                                                                                                                                                                                                                                                                                             | Prevents the two apps drifting apart                                                                                                                                                 |
| D3  | **One process per app, one shared model per app.** One overlay window per display, one toolbar window, plus dialog windows                                                                                                                                                                                                                                                                                                                               | Removes the cross-engine state problems seen in the Flutter build                                                                                                                    |
| D4  | **All connected displays are always active.** No per-display enable/disable ("Screens" setting removed)                                                                                                                                                                                                                                                                                                                                                  | PO decision                                                                                                                                                                          |
| D5  | **Per-display canvases, one global undo/redo history by default** (an optional per-display mode exists, D23). Undo removes the most recent mark on any display; Redo restores it; Clear all clears every display and is one undo step                                                                                                                                                                                                                    | Confirm with PO                                                                                                                                                                      |
| D6  | **Monitors can be added or removed while the app runs.** Overlays are created, removed and repositioned automatically                                                                                                                                                                                                                                                                                                                                    |                                                                                                                                                                                      |
| D7  | **Overlays cover the entire monitor**, including taskbar (Windows) and menu bar and Dock (macOS), where the OS allows                                                                                                                                                                                                                                                                                                                                    | Exclusive-fullscreen games cannot be covered on Windows (OS limit)                                                                                                                   |
| D8  | **The toolbar is its own always-interactive window.** No cursor-polling workaround                                                                                                                                                                                                                                                                                                                                                                       | It can never be locked out by click-through                                                                                                                                          |
| D9  | **Scoped global hotkeys.** Plain-key and editing shortcuts (tool letters, colors, Undo, Redo, Clear all, Esc) are registered only while in a Drawing state. Always-on shortcuts are limited to the toggles (Quick Annotate, click-through toggle)                                                                                                                                                                                                        | Prevents Drona from hijacking `A`, `R`, `Ctrl+Z` and similar keys in other apps                                                                                                      |
| D10 | **No native menu bar in v1.** Entry points: toolbar gear icon, tray / menu-bar icon menu                                                                                                                                                                                                                                                                                                                                                                 |                                                                                                                                                                                      |
| D11 | **Esc** in a Drawing state returns to Background. **Quit** is in the tray menu and on the toolbar. The old "hold Esc to quit" is dropped                                                                                                                                                                                                                                                                                                                 | Confirm with PO                                                                                                                                                                      |
| D12 | **Offline.** No network code, no update checker, no telemetry. Updates come through the stores                                                                                                                                                                                                                                                                                                                                                           | No network capability or entitlement is requested                                                                                                                                    |
| D13 | **Settings are plain JSON** with one shared schema. No encryption (no sensitive data)                                                                                                                                                                                                                                                                                                                                                                    | Each app stores it in its own OS location                                                                                                                                            |
| D14 | **Rendering is vector-based.** Shapes are stored as data. WPF draws one `DrawingVisual` per shape; macOS draws one `CALayer` group per shape. Group opacity comes from the visual or layer opacity                                                                                                                                                                                                                                                       | No full-screen bitmap is kept except the temporary frozen background                                                                                                                 |
| D15 | **Stable display ids:** monitor device path (Windows) and display UUID (macOS)                                                                                                                                                                                                                                                                                                                                                                           | Saved settings survive reconnecting monitors                                                                                                                                         |
| D16 | **Minimum OS versions:** Windows 10 version 2004 (build 19041); macOS 14 (decision, see Q4)                                                                                                                                                                                                                                                                                                                                                              | Windows 2004 is needed for capture exclusion; macOS 14 gives the one-shot screenshot API and `@Observable`                                                                           |
| D17 | **No third-party UI frameworks.** Only the OS toolkits (WPF; AppKit and SwiftUI)                                                                                                                                                                                                                                                                                                                                                                         | Small number of well-chosen helper libraries is allowed (sections 5.5 and 6.5)                                                                                                       |
| D18 | **Design tokens are shared** (`shared/design/tokens.json`) and converted by script into XAML resources and a Swift file                                                                                                                                                                                                                                                                                                                                  | One source for colors, sizes and fonts                                                                                                                                               |
| D19 | **macOS feasibility is proven first among macOS work (Phase 0).** Before any other macOS scenario, build a minimal sandboxed macOS app (overlay + Carbon hotkey + ScreenCaptureKit), run it through TestFlight and submit it to App Review with manual release (Roadmap Scenario 2, macOS block). This no longer gates Windows work: Windows proceeds now; Phase 0 is scheduled for next year once a Mac and an Apple Developer Program membership exist | The business model depends on a paid Mac App Store app, so rejection must be discovered before the rest of macOS is built, even though Phase 0 itself is delayed relative to Windows |
| D20 | **Local diagnostics.** A rotating local log, startup and runtime self-checks, and an opt-in "Export diagnostics" button. No network, no screen content (3.13)                                                                                                                                                                                                                                                                                            | Compensates for having no telemetry                                                                                                                                                  |
| D21 | **The frozen background is a setting**, with a toolbar toggle, a refresh action and a first-use hint (3.8). It is active only while a display is in a Drawing state                                                                                                                                                                                                                                                                                      | Everything behind the overlay looks paused while it is on; users must be able to turn it off                                                                                         |
| D22 | **The feature set is frozen** after Roadmap Scenario 35 (1.5). Optional behaviors are **settings that default to Off**: shape selection, per-display undo, live background, launch at login                                                                                                                                                                                                                                                              | Keeps the default product identical to the core product and keeps test combinations small                                                                                            |
| D23 | **Per-display undo is an optional setting** (`perDisplayUndo`). Off: one global history (D5). On: Undo, Redo and Clear all act on the display under the pointer (toolbar buttons: the toolbar's display); changing it resets Undo and Redo history                                                                                                                                                                                                       | See Q11 and Q12                                                                                                                                                                      |
| D24 | **The Whiteboard is a per-display surface with its own marks and history**, one at a time, never saved to disk (3.15)                                                                                                                                                                                                                                                                                                                                    | Opens from a toolbar button with a display chooser                                                                                                                                   |
| D25 | **Launch at login reads the OS's real state** and is never stored in `settings.json` or enabled without a user action (3.16)                                                                                                                                                                                                                                                                                                                             | Windows: `Run` key (direct build) or `StartupTask` (Store build); macOS: `SMAppService`                                                                                              |
| D26 | **Live background and Freeze background are mutually exclusive in effect:** when Live is On it wins and the freeze is not used. The live technique is chosen by a research spike (Roadmap Scenario 35); if none works on Windows, the setting is not shipped there                                                                                                                                                                                       | Resolved by a pure `BackgroundPolicy` function with shared vectors (3.8a)                                                                                                            |
| D27 | **Custom color is one extra swatch (a ninth cell) with an in-app picker**, not an OS color dialog                                                                                                                                                                                                                                                                                                                                                        | Same look and same behavior in both apps; avoids window-level problems with system panels                                                                                            |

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

Style: **8 fixed color swatches plus one custom color** (below); **weight** 1 to 20 (integer); **font size** 14 to 72 (integer; replaces weight while Text is active); **opacity** 10 to 100%. Style is fixed on each shape at creation; moving a slider later never changes existing shapes.

**Group opacity:** each shape is rendered as one group and then composited with its opacity, so overlapping parts of the same stroke (or an arrow's line and head) do not double-darken.

**Geometry rules (shared test vectors check these):**

- Arrow head length `L = 3.5 x weight + 8`; head half-angle 28 degrees. The head's two base points are at distance `L` from the tip, at 180 degrees plus or minus 28 degrees from the arrow direction. The shaft ends at the midpoint of the head's base.
- Pen smoothing: drop points closer than 1.5 DIP to the previous kept point; then build quadratic segments through the midpoints of consecutive points.
- Rectangles and ellipses are stored normalized (positive width and height).

Worked example (weight 4, start (100,100), end (200,150)): `L = 22`; head point A `(187.245, 132.075)`, head point B `(178.007, 150.551)`, shaft end `(182.626, 141.313)`.

**Custom color.** A ninth cell after the 8 swatches holds one user-defined color, chosen in an in-app picker (saturation/brightness square, hue slider, hex field) that opens **inside the toolbar window**. Hex input accepts `#RRGGBB`, `RRGGBB` and `#RGB` in any case and is stored as `#RRGGBB` (uppercase); invalid input never replaces the last valid color. The custom color uses the sRGB color space in both apps. The check mark in a selected cell uses the dark ink `#1A1300` or white, whichever has the **higher WCAG contrast ratio** against the color (ties go to dark); this rule reproduces the inks of the 8 fixed swatches. Like every color it is copied into each shape at creation. While the picker is open all global hotkeys are suspended so typing in the hex field never triggers a shortcut, and `Esc` closes only the picker.

#### 3.2a Select tool (optional setting)

Setting **Allow selecting and moving shapes** (`shapeSelection`, default **Off**). When Off there is no Select tool, no Select or Delete shortcut and nothing registered for them.

When On: a sixth tool, **Select**, appears after Text.

- **Hit test:** the topmost shape (last drawn) whose geometry is within `6 + weight / 2` DIP of the pointer. Arrow: distance to the shaft and the two head edges. Rectangle: distance to its four edges (the inside is **not** selectable, because the shape is unfilled). Ellipse: distance to a 64-segment polyline. Pen: distance to the polyline through the kept points. Text: the measured text bounds inflated by 4 DIP.
- **Select:** press selects (a dashed outline in the accent color and a small delete chip appear); pressing empty space clears the selection and draws nothing.
- **Move:** dragging moves the shape by the pointer delta. It stays on its display, and at least 24 DIP of its bounds stay inside that display. Style and size never change. One drag is **one** undo step.
- **Delete:** the Delete shortcut or the delete chip removes the selected shape. Undo restores it at its original z-order position.
- **Esc** with a selection clears the selection and stays in Drawing; with no selection it exits Drawing (D11). The selection also clears on tool change, leaving Drawing, Undo, Redo, Clear all and opening or closing a whiteboard.
- Turning the setting Off while Select is active switches the tool to Arrow and clears the selection; earlier move and delete steps stay undoable.
- The outline and the delete chip are overlay-only: they are never in an exported or copied image.

### 3.3 History

- **One global history.** Undo removes the most recent mark on any display; Redo restores it; a new mark clears Redo; Clear all is one undo step; depth cap 200 commands (the oldest is dropped).
- Marks of a display that is unplugged are kept for the session and return when it reconnects.
- Undo, Redo and Clear all are unavailable (disabled) when there is nothing to do.
- **Per-display undo (optional).** Setting **Undo each display separately** (`perDisplayUndo`, default **Off**). When On, Undo, Redo and Clear all act on one **target display**: the display under the pointer when a shortcut is pressed, or the display that holds the toolbar when a toolbar button is clicked (fallback when the pointer position is unknown: the toolbar's display). Undo removes the most recent step of that display; Redo restores that display's last undone step; a new mark clears only that display's Redo; the depth cap of 200 applies **per display**; Clear all clears only the target display and is one undo step for it (its tooltip reads "Clear this display"). Marks **and history** of an unplugged display return with it. Changing the setting **resets** Undo and Redo on every display (marks stay) and shows a message.
- **Whiteboard.** While a whiteboard is open and visible (3.15), Undo, Redo and Clear all act on **the whiteboard's own history** (depth 200), in either undo mode.

### 3.4 Displays and overlays

- Every connected display always has an overlay window that covers the **whole monitor** (D7).
- Overlay windows are hidden from the taskbar / Dock and from the window switcher; they do not take focus except during text editing.
- **Hot-plug:** adding a display creates its overlay in the current mode; removing one closes its overlay (marks kept); changes are merged by a 300 ms debounce.
- If the display holding the toolbar disappears, the toolbar moves to the primary display.
- Display ids are stable across reconnects (D15). Names are friendly where the OS gives one, else "Display N".
- Layer order, bottom to top: overlays, toolbar, dialogs. All stay above normal windows.

### 3.5 Toolbar

- Its own window (D8). Drag handle moves it across monitors with the OS's own window drag.
- Content: drag handle, 5 tool buttons (6 when shape selection is enabled), 8 color swatches plus the custom color cell, Undo, Redo, Clear all, Save screenshot, **Copy screenshot**, click-through toggle (eye), freeze-background toggle (snowflake), **Whiteboard**, Settings (gear), Hide toolbar, Quit. Settings panel: Weight (or Font size) and Opacity sliders with live numeric readouts.
- Layout: horizontal (default) or vertical; the handle rotates 90 degrees in vertical; the panel sits below (horizontal) or beside (vertical).
- In ClickThroughWithToolbar the toolbar dims; after an idle time it collapses to a dot that expands on hover.
- A tooltip on each button shows the current shortcut. Every control has an accessibility name.
- The color picker and the whiteboard display chooser are **panels inside the toolbar window** (not separate pop-up windows), so the layer order of 3.4 is never disturbed. The snowflake and Refresh are disabled while Live background is On (3.8a).
- The saved position stores a display id plus an offset; on restore it is clamped into a connected display.
- A small chip near the pointer shows the active tool's current shortcut letter (the remapped one) in Drawing states; it never intercepts input.

### 3.6 Shortcuts

Scopes: `Always` (Quick Annotate, click-through toggle) and `Drawing` (everything else). In `ClickThroughWithToolbar` the Drawing scope is **not** registered, so keys reach the app the user is working in.

| Action                                         | Scope                                              | Windows default         | macOS default      |
| ---------------------------------------------- | -------------------------------------------------- | ----------------------- | ------------------ |
| Tool: Arrow, Rectangle, Ellipse, Pen, Text     | Drawing                                            | `A`, `R`, `C`, `P`, `T` | same               |
| Tool: Select (only when shape selection is On) | Drawing                                            | `S`                     | `S`                |
| Delete selected shape                          | Drawing, registered only while a shape is selected | `Delete`                | `Backspace`        |
| Color 1 to 4                                   | Drawing                                            | `1` to `4`              | same               |
| Colors 5 to 8                                  | Drawing                                            | unassigned              | unassigned         |
| Undo                                           | Drawing                                            | `Ctrl+Z`                | `Cmd+Z`            |
| Redo                                           | Drawing                                            | `Ctrl+Shift+Z`          | `Cmd+Shift+Z`      |
| Clear all                                      | Drawing                                            | `Ctrl+Shift+Del`        | `Cmd+Shift+Delete` |
| Toggle layout                                  | Drawing                                            | `Ctrl+Shift+L`          | `Cmd+Shift+L`      |
| Toggle frozen background                       | Drawing                                            | unassigned              | unassigned         |
| Refresh background                             | Drawing                                            | unassigned              | unassigned         |
| Exit Drawing (to Background)                   | Drawing                                            | `Esc`                   | `Esc`              |
| Toggle click-through                           | Always                                             | `Ctrl+Shift+A`          | `Cmd+Shift+A`      |
| Quick Annotate                                 | Always                                             | unassigned              | unassigned         |
| Open Settings                                  | Only while a Drona window has focus                | `Ctrl+,`                | `Cmd+,`            |

With a selection, `Esc` first clears it (3.2a). Rows for Select and Delete selected shape are listed in the editor only while the setting is On.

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
- Targets (to validate): added CPU under about 8% and GPU under about 10% at 1080p and 30 frames per second; ink latency unchanged.

### 3.9 Export

"Save screenshot" captures the display (own windows excluded), draws that display's shapes on top at the display's physical resolution, and writes a PNG to `Pictures/Drona` named `Drona_yyyyMMdd_HHmmss_<display>.png`. Success and failure are shown in the toolbar. Encoding and writing run off the UI thread.

**Copy screenshot** uses exactly the same display choice, capture, exclusions and compositing as Save screenshot and puts the image (PNG, display's physical resolution) on the system clipboard instead of writing a file. A locked clipboard is retried briefly (about 3 tries over 300 ms) before an error message. The app never reads the clipboard.

When a **whiteboard** is open on the display, both buttons skip the screen capture: the image is the white board plus its marks, and no permission is involved (3.15).

### 3.10 Settings dialog and About

Sections, in order: **General** (Launch at login, 3.16), **Shortcuts** (full editor), **Appearance** (System, Light, Dark), **Layout** (Horizontal, Vertical), **Drawing** (Freeze background while drawing; Live background (no freeze); Allow selecting and moving shapes; Undo each display separately: each On or Off), **About** (name, icon, version, build, copyright, bundled open-source notices, and the **Export diagnostics** button, see 3.13). There is no Screens section. The theme affects the toolbar and dialogs, not the 8 annotation swatches.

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
  "perDisplayUndo": false,
  "shortcuts": {
    "ToolArrow": "A",
    "Undo": "Ctrl+Z",
    "ToggleQuickAnnotate": null
  }
}
```

Rules: writes are debounced (about 500 ms) and atomic (temp file, then replace). Unknown fields are ignored; missing fields take defaults; older `schemaVersion` values are migrated. A corrupt file is renamed `settings.json.bak` and defaults are used. `colorIndex` is 0 to 7 for the swatches and 8 for the custom color (with no valid `customColor`, Red is used). `customColor` is `#RRGGBB` or null. The new boolean settings default to false. **Launch at login is not stored** (3.16). Modifiers are stored as `Ctrl`, `Shift`, `Alt`, `Cmd` in both apps (macOS shows `Cmd` and `Option` with symbols in the UI only).

### 3.12 Privacy and offline

No network code or permission. No telemetry. Frozen backgrounds live only in memory. A PNG is written, or an image is placed on the clipboard, only when the user asks for it; the app never reads the clipboard. Whiteboards and all marks live only in memory. Logs and diagnostics are local, and are shared only if the user chooses to export and send them (3.13); they never contain screen content or typed text.

### 3.13 Diagnostics (local only)

Because there is no telemetry, field bugs are found only through user reports. Local diagnostics make those reports useful, without any network access.

- **Log:** a rotating local file (for example 5 files of 1 MB) in the app-data folder.
- **Logged:** app version and build; OS version and CPU architecture; the display list at start and after every change (with a short hash instead of the raw device identifier); every mode transition; hotkey registration results (action name and success or error code, never key presses); capture timings and failures; capture-exclusion on and off events; memory samples every 60 seconds; unhandled exceptions with stack traces.
- **Never logged:** screen content, typed text, window titles of other apps, file names or paths of the user's documents, key presses.
- **Self-checks** (run at start, after display changes, and every few minutes): each overlay rectangle equals its display rectangle (tolerance 1 pixel); the overlay count equals the display count; the number of active hotkey registrations equals what the current mode expects; no unexpected leftover windows. A failure is written as a warning with the expected and actual values. In debug builds a failure is an assertion.
- **Export:** Settings > About > **Export diagnostics...** shows what will be included, then writes one file through a save dialog. The user sends it by hand. Nothing is uploaded.

### 3.14 Contract rule index

Each rule below has a stable ID. Tests in both apps tag themselves with the IDs they cover by a comment line `// contract: C-XXXX-N` (the same text in C# and Swift). A CI check fails if any rule has no test in a platform that is active (4.4). The machine-readable list is `shared/contract/rules.json`.

| ID        | Rule                                                                                                          | Section |
| --------- | ------------------------------------------------------------------------------------------------------------- | ------- |
| C-MODE-1  | The transition table                                                                                          | 3.1     |
| C-MODE-2  | The effects of each state (overlay input, toolbar, hotkey scope, frozen background)                           | 3.1     |
| C-MODE-3  | Hiding the toolbar returns to the state before it was shown                                                   | 3.1     |
| C-TOOL-1  | Arrow geometry (head length `3.5 x weight + 8`, 28 degrees, shaft end)                                        | 3.2     |
| C-TOOL-2  | Rectangles and ellipses are normalized                                                                        | 3.2     |
| C-TOOL-3  | Pen smoothing (1.5 DIP decimation, quadratic midpoints)                                                       | 3.2     |
| C-TOOL-4  | Style ranges are clamped                                                                                      | 3.2     |
| C-TOOL-5  | Style is fixed on each shape at creation                                                                      | 3.2     |
| C-TOOL-6  | Group opacity (no double-darkening)                                                                           | 3.2     |
| C-TOOL-7  | Text commits on Enter or focus loss; empty commits nothing; Esc cancels                                       | 3.2     |
| C-COL-1   | Custom color parsing and formatting (`#RRGGBB`, `RRGGBB`, `#RGB`; invalid input rejected)                     | 3.2     |
| C-COL-2   | The custom color and its selection persist (`colorIndex` 8); a missing value falls back to Red                | 3.2     |
| C-COL-3   | The check-mark ink is the one with the higher contrast ratio (ties go to dark)                                | 3.2     |
| C-SEL-1   | The Select tool and its shortcuts exist only while `shapeSelection` is On                                     | 3.2a    |
| C-SEL-2   | Hit test: topmost shape within `6 + weight / 2` DIP; unfilled shapes are selectable only by outline           | 3.2a    |
| C-SEL-3   | Move keeps style and size, stays on its display (24 DIP inside), one drag is one undo step                    | 3.2a    |
| C-SEL-4   | Delete is undoable and restores the original z-order position                                                 | 3.2a    |
| C-SEL-5   | Esc clears a selection first; the selection clears on tool change, mode change, Undo, Redo, Clear             | 3.2a    |
| C-HIST-1  | Undo removes the most recent mark on any display                                                              | 3.3     |
| C-HIST-2  | A new mark clears Redo                                                                                        | 3.3     |
| C-HIST-3  | Clear all is one undo step                                                                                    | 3.3     |
| C-HIST-4  | Depth cap of 200 commands                                                                                     | 3.3     |
| C-HIST-5  | Marks of an unplugged display return when it reconnects                                                       | 3.3     |
| C-HIST-6  | With per-display undo On, Undo, Redo and Clear all act on the target display only                             | 3.3     |
| C-HIST-7  | Changing the per-display undo setting resets Undo and Redo (marks stay)                                       | 3.3     |
| C-HIST-8  | Per display: Redo cleared per display, depth cap 200 per display, history returns with the display            | 3.3     |
| C-DISP-1  | One overlay per display covers the whole monitor                                                              | 3.4     |
| C-DISP-2  | Hot-plug creates and removes overlays, debounced 300 ms                                                       | 3.4     |
| C-DISP-3  | The toolbar moves to the primary display if its display disappears                                            | 3.4     |
| C-DISP-4  | Display ids are stable; names fall back to "Display N"                                                        | 3.4     |
| C-DISP-5  | Layer order: overlays, toolbar, dialogs                                                                       | 3.4     |
| C-TBR-1   | The toolbar is its own window and never click-through                                                         | 3.5     |
| C-TBR-2   | Horizontal and vertical layouts                                                                               | 3.5     |
| C-TBR-3   | Idle collapse in click-through with toolbar                                                                   | 3.5     |
| C-TBR-4   | The saved toolbar position is clamped into a connected display                                                | 3.5     |
| C-TBR-5   | The cursor chip shows the remapped letter and never intercepts input                                          | 3.5     |
| C-KEY-1   | The Drawing scope is registered only in Drawing states                                                        | 3.6     |
| C-KEY-2   | Default bindings per OS                                                                                       | 3.6     |
| C-KEY-3   | Duplicate and reserved combos are rejected                                                                    | 3.6     |
| C-KEY-4   | Recording a shortcut suspends all global registrations                                                        | 3.6     |
| C-KEY-5   | Rebinding needs no restart; an OS refusal keeps the old binding                                               | 3.6     |
| C-TRY-1   | Icon click toggles Quick Annotate; the menu has the five items                                                | 3.7     |
| C-TRY-2   | Quick Annotate starts drawing with the last style and no toolbar                                              | 3.7     |
| C-TRY-3   | Single instance                                                                                               | 3.7     |
| C-FRZ-1   | Frozen background is captured on entering Drawing and released on leaving (when the setting is On)            | 3.8     |
| C-FRZ-2   | Input is ignored until the frozen layer is ready                                                              | 3.8     |
| C-FRZ-3   | If capture fails, drawing still works                                                                         | 3.8     |
| C-FRZ-4   | The setting, the toolbar toggle and Refresh work as described                                                 | 3.8     |
| C-LIVE-1  | `BackgroundPolicy` picks Board, Live, Frozen or Transparent as in 3.8a; Live wins over Freeze                 | 3.8a    |
| C-LIVE-2  | The live feed excludes Drona's windows and is released on leaving Drawing                                     | 3.8a    |
| C-LIVE-3  | If the live source fails or is unavailable, fall back per the policy and keep drawing                         | 3.8a    |
| C-LIVE-4  | `liveBackground` defaults to Off and round-trips; snowflake and Refresh are disabled while On                 | 3.8a    |
| C-EXP-1   | Export file name, folder and off-UI-thread writing                                                            | 3.9     |
| C-EXP-2   | Export draws the shapes at the display's physical resolution                                                  | 3.9     |
| C-EXP-3   | Copy screenshot puts the same image Save would write on the clipboard and writes no file                      | 3.9     |
| C-SET-1   | The settings sections: General, Shortcuts, Appearance, Layout, Drawing, About (no Screens section)            | 3.10    |
| C-SET-2   | Persistence is atomic, debounced and migrates old versions; corrupt files are backed up                       | 3.11    |
| C-SET-3   | Themes (System, Light, Dark); the swatches never change                                                       | 3.10    |
| C-SET-4   | The new settings (`liveBackground`, `shapeSelection`, `perDisplayUndo`, `customColor`) default and round-trip | 3.11    |
| C-LOGIN-1 | Launch at login is Off by default and is never turned on without a user action                                | 3.16    |
| C-LOGIN-2 | The switch shows the OS's real state; a user-disabled entry is shown as Off and never re-enabled              | 3.16    |
| C-LOGIN-3 | A login start is silent: Background only, no toolbar, no window                                               | 3.16    |
| C-WB-1    | A whiteboard opens on exactly the chosen display; other displays are unaffected                               | 3.15    |
| C-WB-2    | Only one whiteboard exists at a time; choosing another display moves it                                       | 3.15    |
| C-WB-3    | The whiteboard has its own marks and history; Undo, Redo, Clear all act on it while it is open                | 3.15    |
| C-WB-4    | Visible only in Drawing; hidden in click-through; closed in Background; content kept for the session          | 3.15    |
| C-WB-5    | A removed display closes its whiteboard; the marks return with the display                                    | 3.15    |
| C-WB-6    | Screenshots of a whiteboard display use the board and its marks, with no screen capture                       | 3.15    |
| C-DIAG-1  | The local log records what is listed and never content                                                        | 3.13    |
| C-DIAG-2  | The self-checks run and write warnings                                                                        | 3.13    |
| C-DIAG-3  | Export diagnostics writes a redacted local file and sends nothing                                             | 3.13    |
| C-PRIV-1  | No network code or permission                                                                                 | 3.12    |

### 3.15 Whiteboard

(Placed after the rule index so existing section numbers stay stable. Rules `C-WB-1` to `C-WB-6`.)

- **Entry:** a **Whiteboard** button in the toolbar's mode group. With two or more displays it opens a chooser inside the toolbar window listing every connected display by its friendly name (3.4), with "Primary" and "Toolbar is here" hints; with one display the board opens at once. While a board is open the button is active; the chooser then also offers **Close whiteboard**, and choosing another display **moves** the board. There is no board in Quick Drawing (no toolbar).
- **Surface:** an opaque white (`board.background`, the same in both themes) layer exactly covering that display's overlay, beneath the marks. No capture, frozen background or live background runs for that display; other displays keep their own mode.
- **Marks and history:** the board has its own marks per display and its own history (depth 200). While a board is open and visible, Undo, Redo and Clear all act on it (3.3). The Select tool works on board shapes.
- **Visibility:** visible in `Drawing`; **hidden** (content and selection kept) in `ClickThroughWithToolbar` so the screen is usable; **closed** on the way to `Background` (Esc, Hide toolbar, Quick Annotate off). Opening a board on the same display later in the same session restores its marks.
- **Hot-plug:** if the board's display is removed the board closes with a message; its marks return when the display returns (the toolbar moves to the primary display as in 3.4).
- **Export:** Save and Copy screenshot for a display that has a board use the white board plus its marks and need no screen capture or permission.
- **Never saved:** a board exists only in memory and disappears when the app quits.
- Test vectors: `shared/test-vectors/whiteboard.json` (open, draw, toggle click-through, Esc, reopen, move).

### 3.16 Launch at login

(Rules `C-LOGIN-1` to `C-LOGIN-3`.)

- A switch in Settings > General, **default Off**. The app never enables it by itself (not at first run, not after an update).
- The switch always shows the **OS's real state**, read each time the page opens. It is not stored in `settings.json`. States: Disabled, Enabled, Disabled by the user in the OS (shown as Off, with a note and a button that opens the OS startup page), Disabled by policy, Unavailable (switch disabled with a reason). The app never re-enables an entry the user turned off.
- A login start is silent: Background mode, only the tray or menu-bar icon, no toolbar, no window, no dialog (the one-time Windows 11 tray hint is skipped).
- Windows: direct build uses the per-user `Run` registry key (and reads the `StartupApproved` state); the Store (MSIX) build uses a manifest `StartupTask` (`Enabled="false"` by default). macOS: `SMAppService.mainApp`. No network, no new permission, no extra entitlement.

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
│   │   ├── hit-testing.json         # Select tool (3.2a)
│   │   ├── move-clamp.json
│   │   ├── custom-color.json        # parse, check ink, HSV (3.2)
│   │   ├── whiteboard.json          # 3.15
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

| File                     | Content                                                                                                                                                                           | Used to check                              |
| ------------------------ | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------ |
| `geometry.json`          | Arrow head points, rectangle normalization, style clamping                                                                                                                        | Same numbers in both apps (tolerance 0.01) |
| `pen-smoothing.json`     | Input points and the expected kept points and segment control points                                                                                                              | Same decimation and smoothing              |
| `history-sequences.json` | Sequences of commit, move, delete, undo, redo, clear across displays, with the expected shape ids per display after each step; cases with `perDisplayUndo` and a `target` display | Global and per-display undo behavior       |
| `hit-testing.json`       | Shapes in z-order, a pointer point and the expected shape id (or none); the clamp cases of `move-clamp.json`                                                                      | Select tool hit test and move limits       |
| `custom-color.json`      | Hex parse and format cases, check-mark ink cases (including the 8 fixed swatches), HSV round trip                                                                                 | Custom color                               |
| `whiteboard.json`        | Steps (open, draw, toggle click-through, Esc, reopen, move) with the expected board state after each                                                                              | Whiteboard rules                           |
| `background-policy.json` | Inputs (freeze, live, board, live available) and the expected strategy                                                                                                            | `BackgroundPolicy`                         |
| `mode-transitions.json`  | The table in 3.1 plus the effects                                                                                                                                                 | Mode controller                            |
| `shortcuts.json`         | Duplicate, reserved and parse/format cases; defaults per OS                                                                                                                       | Shortcut model                             |
| `settings/*`             | Old settings files and the expected migrated result                                                                                                                               | Migration                                  |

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
│   │   │   ├── Shapes/                      # Shape, ArrowShape, RectShape, EllipseShape, PenShape, TextShape
│   │   │   ├── Style/                       # Style, SwatchColor, Swatches, CustomColor, Hsv, CheckInk, CustomColor, Hsv, CheckInk
│   │   │   ├── Geometry/                    # Vec2, Rect2, ArrowGeometry, PenSmoothing, ShapeHitTester, ShapeTranslator, MoveClamp, ShapeHitTester, ShapeTranslator, MoveClamp
│   │   │   ├── History/                     # IHistoryCommand, CommitShapeCommand, ClearAllCommand, ClearDisplayCommand,
│   │   │   │                                #   MoveShapeCommand, DeleteShapeCommand, UndoCoordinator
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
│   │   │   ├── SelectionController.cs, HistoryRouter.cs, UndoTargetResolver.cs, BackgroundPolicy.cs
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
│   │   ├── Overlay/                         # OverlayWindow.xaml, OverlayManager, FrozenBackgroundLayer, SelectionLayer, WhiteboardLayer,
│   │   │                                    # TextEntryBox, CursorIndicator
│   │   ├── Rendering/                       # AnnotationCanvas, ShapeVisualHost, LiveLayer, ShapeRenderer
│   │   ├── Toolbar/                         # ToolbarWindow.xaml, ToolbarViewModel, Controls/ (incl. ColorPickerPanel,
│   │   │                                    # DisplayChooserPanel, WhiteboardButton)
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

// Added by Roadmap Scenarios 29 to 35
public enum StartupState { Disabled, Enabled, DisabledByUser, DisabledByPolicy, Unavailable }
public interface IStartupService { StartupState GetState(); Task<StartupState> SetEnabledAsync(bool enabled); void OpenSystemSettings(); }
public interface IClipboardService { void SetImage(CapturedImage image, byte[] png); }          // never reads the clipboard
public interface IPointerLocator { string? GetDisplayIdUnderPointer(); }                       // for per-display undo
public interface ILiveBackgroundSource
{
    Task StartAsync(DisplayInfo display, IReadOnlyCollection<nint> excludeWindows, CancellationToken ct);
    event EventHandler<LiveFrame> FrameReady;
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
- Input: `MouseDown` (capture the mouse), `MouseMove`, `MouseUp`, `LostMouseCapture` on the canvas; **WPF hit-testing on shapes stays off** (`IsHitTestVisible = false` on the visual host). When the optional Select tool is enabled (3.2a) it uses the geometry-based `ShapeHitTester` in `Drona.Core`, so both apps give the same answers.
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

#### 5.4.12 Final feature set (Roadmap Scenarios 29 to 35)

- **Launch at login (3.16).** `IStartupService` has two implementations chosen at run time (`GetCurrentPackageFullName`): `RegistryStartupService` writes `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\DronaAnnotator` (`"<exe>" --startup`) and reads `...\Explorer\StartupApproved\Run` to detect a user-disabled entry (never written by the app); `PackagedStartupService` uses `Windows.ApplicationModel.StartupTask` with the manifest extension `desktop:StartupTask` (`Enabled="false"`). The installer removes the `Run` value on uninstall. A path self-heal runs at start. `ms-settings:startupapps` opens the OS page.
- **Custom color (3.2).** `ColorPickerPanel` lives inside `ToolbarWindow` (no WPF `Popup`, which is a separate top-level window and would fight the layer order of 5.4.3). While it is open: `SetActivatable(toolbarHwnd, true)` and `IHotkeyService.SuspendAll()`; on close the reverse and focus returns to the previous foreground window.
- **Select tool (3.2a).** Core hit-testing and `SelectionController`; during a drag a `TranslateTransform` on the shape's `DrawingVisual`, one rebuild on release; `SelectionLayer` (dashed outline plus delete chip) above the shapes and below the cursor chip. `DeleteSelected` is registered through `IHotkeyService.Register` only while a shape is selected, so the key is never taken from other apps.
- **Per-display undo (3.3).** `IHistoryCommand.DisplayIds`; one ordered list in `UndoCoordinator` filtered by display; `UndoTargetResolver` + `IPointerLocator` (`GetCursorPos`, `MonitorFromPoint`).
- **Copy screenshot (3.9).** `ExportService` is split into compose and two finishers (save, copy). `WpfClipboardService` (STA thread) builds a `DataObject` with the registered `PNG` format and an **opaque** `Bgr32` bitmap, calls `Clipboard.SetDataObject(data, true)` and retries on `CLIPBRD_E_CANT_OPEN`.
- **Whiteboard (3.15).** Each `OverlayWindow` has two `ShapeVisualHost` elements (screen, board) and a solid `WhiteboardLayer`; `HistoryRouter` picks the active `UndoCoordinator`; the frozen and live services skip a board display; the display chooser is a panel in the toolbar window.
- **Live background (3.8a).** `BackgroundPolicy` (pure, Core) selects the strategy; `LiveBackgroundService` runs the candidate chosen by the Scenario 35 spike (for example `DxgiLiveCapture`: one thread per display, `AcquireNextFrame` capped at 30 fps, dirty rectangles copied into a `WriteableBitmap`, access-lost recreation). Excluding Drona's windows for the whole session is the known cost (RW9).

### 5.5 Dependencies (Windows)

| Package                                                        | Purpose                                                                                      |
| -------------------------------------------------------------- | -------------------------------------------------------------------------------------------- |
| `CommunityToolkit.Mvvm`                                        | MVVM helpers                                                                                 |
| `Microsoft.Extensions.DependencyInjection`                     | Dependency injection                                                                         |
| `H.NotifyIcon.Wpf` (or WinForms `NotifyIcon`)                  | Tray icon                                                                                    |
| `Vortice.Direct3D11` 3.8.3 (`Vortice.DXGI` transitively)       | DXGI Desktop Duplication; SharpGen runtime dependencies are included in generated notices    |
| Native Win32 GDI P/Invoke                                      | GDI capture fallback (no additional System.Drawing package)                                  |
| `Microsoft.Windows.CsWin32` (optional)                         | Generated Win32 P/Invoke                                                                     |
| Logging: `Microsoft.Extensions.Logging` + a local file sink    | Local logs only                                                                              |
| Tests: `xunit`, `Shouldly`, `NSubstitute`, `NetArchTest.Rules` | Tests                                                                                        |
| _(none new for Scenarios 29 to 35)_                            | Startup, clipboard and live capture use Win32, WinRT (Windows 10 TFM) and the packages above |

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

| Measure                                         | Target                                                                                                                                                            |
| ----------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Idle in Background, 2 x 1080p                   | Total private memory under about 90 MB                                                                                                                            |
| Idle in Background, 2 x 4K                      | Under about 130 MB                                                                                                                                                |
| Drawing with frozen background, 2 x 1080p       | Under about 160 MB                                                                                                                                                |
| Drawing with frozen background, 2 x 4K          | Under about 260 MB (one frozen 4K bitmap is about 33 MB)                                                                                                          |
| CPU while idle                                  | Under 1%                                                                                                                                                          |
| Pointer to ink latency                          | Within one frame (16 ms at 60 Hz)                                                                                                                                 |
| Start to tray icon                              | Under 2 s                                                                                                                                                         |
| Capture for the frozen background               | Under 100 ms at 1080p, under 250 ms at 4K                                                                                                                         |
| Installer size (self-contained)                 | Under about 110 MB                                                                                                                                                |
| Drawing with Live background, 2 x 1080p, 30 fps | Added CPU under about 8% and GPU under about 10% versus Drawing without it; memory under about 2 display frames more; ink latency unchanged (the spike validates) |
| Whiteboard open                                 | No extra bitmap; memory changes only with its marks                                                                                                               |
| Pointer to selected shape (2,000 shapes)        | Under 5 ms                                                                                                                                                        |

### 5.9 Windows risks and checks before release

| ID   | Risk                                                                                                                                                                                                                                  | Mitigation                                                                                                                                                                                              |
| ---- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| RW1  | A layered (`AllowsTransparency`) overlay may render in software and feel slow                                                                                                                                                         | Spike (Scenario 2) compares it with the DWM glass approach                                                                                                                                              |
| RW2  | Mixed-DPI sizing and placement                                                                                                                                                                                                        | Exact bounds with `SetWindowPos` in physical pixels; re-apply on `DpiChanged`; test matrix                                                                                                              |
| RW3  | Video hardware overlay shows black under a transparent window                                                                                                                                                                         | Frozen background (or the optional Live background, see RW9); behavior varies by GPU                                                                                                                    |
| RW4  | Taskbar or Start menu rises above the overlay                                                                                                                                                                                         | `SetWinEventHook` plus safety timer                                                                                                                                                                     |
| RW5  | **High priority.** Temporary capture exclusion could flicker on a shared screen, and annotating during a screen share is a core use case                                                                                              | Exclude only when the display has marks; capture before showing the toolbar; validate with Teams, Zoom and Meet in **Scenario 2**, not later; test the opacity fallback the same way                    |
| RW6  | Hotkey combo already taken by another app                                                                                                                                                                                             | Clear message; old binding kept                                                                                                                                                                         |
| RW7  | `H.NotifyIcon.Wpf` behavior differences                                                                                                                                                                                               | Fall back to WinForms `NotifyIcon`                                                                                                                                                                      |
| RW8  | Installer size (self-contained WPF, no trimming)                                                                                                                                                                                      | Accept; check the target                                                                                                                                                                                |
| RW9  | **High priority.** Live background needs a continuous capture with Drona's windows excluded, which would also hide the marks from people watching a screen share; the alternative (a different overlay composition) is a large change | Research spike first (Roadmap Scenario 35, three candidates, decision in `docs/DECISIONS.md`); if none passes, the setting is not shipped on Windows and the difference is recorded in `docs/PARITY.md` |
| RW10 | Launch at login differs between the Store build (`StartupTask`, can be disabled by the user or by policy) and the direct build (`Run` key and `StartupApproved`)                                                                      | Two implementations behind `IStartupService`; always read the real OS state; never override the user's choice; test packaged and unpackaged                                                             |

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
│   │   │   ├── Shapes/                      # Shape (enum with associated values), ArrowShape, ...
│   │   │   ├── Style/                       # Style, SwatchColor, Swatches
│   │   │   ├── Geometry/                    # Vec2, Rect2, ArrowGeometry, PenSmoothing
│   │   │   ├── History/                     # HistoryCommand, CommitShapeCommand, ClearAllCommand, ClearDisplayCommand,
│   │   │   │                                #   MoveShapeCommand, DeleteShapeCommand, UndoCoordinator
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
│   │   │   └── SelectionController, HistoryRouter, UndoTargetResolver, BackgroundPolicy, GeneralSettingsViewModel
│   │   └── Abstractions/                    # LoginItemControlling, ClipboardWriting, LiveBackgroundSourcing, DisplayProviding, HotkeyRegistering, ScreenCapturing, AppPathsProviding,
│   │                                        # TrayHosting, ModeEffects, ExportCompositing, DiagnosticLogging
│   └── Tests/DronaCoreTests/                # reads shared/test-vectors
│
├── DronaAnnotator/                          # the app target
│   ├── App/                                 # main.swift, AppDelegate.swift, CompositionRoot.swift
│   ├── Overlay/                             # OverlayPanel.swift, OverlayManager.swift, CanvasView.swift, SelectionLayer.swift, WhiteboardView.swift,
│   │                                        # ShapeLayerFactory.swift, LiveLayer.swift, FrozenBackgroundView.swift,
│   │                                        # TextEntryField.swift, CursorIndicatorView.swift
│   ├── Toolbar/                             # ToolbarPanel.swift, ToolbarView.swift (SwiftUI), ToolbarViewModel.swift, Controls/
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

#### 6.4.2 Rendering (Core Animation)

- `CanvasView: NSView`, layer-backed. It owns a **committed root layer** and a **live root layer**.
- **One container `CALayer` per shape** (sublayers: `CAShapeLayer` for strokes and fills, `CATextLayer` for text). Adding a shape adds one container; Undo removes one. Nothing else is redrawn.
- **Group opacity:** set the container's `opacity` to the style opacity (`allowsGroupOpacity` is on by default on macOS; verify), with fully opaque stroke and fill colors inside. Overlaps do not double-darken.
- Arrow: a stroked shaft layer plus a filled head layer inside one container. Pen: a `CAShapeLayer` with a path built from `PenSmoothing`, round caps and joins. Rectangle and ellipse: stroked, no fill. Text: `CATextLayer` with `contentsScale = backingScaleFactor`.
- During mouse drag, update the live container inside `CATransaction.begin(); CATransaction.setDisableActions(true); ...; CATransaction.commit()` so Core Animation does not animate the change.
- Input: `mouseDown`, `mouseDragged`, `mouseUp` on `CanvasView`; `acceptsFirstMouse` returns true; no hit-testing on shapes.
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

#### 6.4.12 Final feature set (Roadmap Scenarios 29 to 35)

- **Launch at login (3.16).** `LoginItemService` wraps `SMAppService.mainApp` (`register`, `unregister`, `status`; `.requiresApproval` is shown as "needs approval in System Settings"; `openSystemSettingsLoginItems()` opens the page). No entitlement is needed and it works in the sandbox; verify in the TestFlight build and from `/Applications` and from another folder.
- **Custom color (3.2).** A SwiftUI panel inside `ToolbarView` (not `NSColorPanel` or `ColorPicker`, whose separate panel can sit under the overlay). sRGB everywhere. While open: the toolbar panel's `allowsKey = true` and the Carbon service's `suspendAll()`.
- **Select tool (3.2a).** Same Core logic; the dragged layer moves with `CATransaction.setDisableActions(true)`; `SelectionLayer` is a dashed `CAShapeLayer`; the delete chip is a small `NSButton` in the canvas view; cursors `openHand` and `closedHand`. `DeleteSelected` (default `Backspace`, `kVK_Delete`) is registered only while a selection exists.
- **Per-display undo (3.3).** Pointer display from `NSEvent.mouseLocation` mapped to `NSScreen` and the stable display UUID.
- **Copy screenshot (3.9).** `PasteboardService`: `NSPasteboard.general.clearContents()`, `setData(png, forType: .png)` and an `NSImage` for TIFF-only readers; writing needs no permission (verify in the sandbox). Same permission flow as Save screenshot.
- **Whiteboard (3.15).** A layer-backed `WhiteboardView` (white) below the canvas; two committed-layer groups per overlay; capture skipped for a board display.
- **Live background (3.8a).** `LiveCaptureService` uses an `SCStream` per display with `SCContentFilter(display:excludingWindows:)` (no screen-share flicker issue on macOS), `minimumFrameInterval` 1/30 s, a small `queueDepth`, `showsCursor = false`; each frame's `IOSurface` becomes the `contents` of the frozen-background layer. A system recording indicator may appear during continuous capture (verify; mention it in the Drawing note and the review notes).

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

### 6.8 Performance and memory budget (macOS, targets to validate in the spikes)

| Measure                                         | Target                                                                                                         |
| ----------------------------------------------- | -------------------------------------------------------------------------------------------------------------- |
| Idle in Background, 2 x 1080p                   | Total memory footprint under about 60 MB                                                                       |
| Idle in Background, 2 x 4K                      | Under about 90 MB                                                                                              |
| Drawing with frozen background, 2 x 1080p       | Under about 120 MB                                                                                             |
| Drawing with frozen background, 2 x 4K          | Under about 200 MB                                                                                             |
| CPU while idle                                  | Under 1%                                                                                                       |
| Pointer to ink latency                          | Within one frame                                                                                               |
| Capture for the frozen background               | Under 100 ms at 1080p, under 250 ms at 4K                                                                      |
| App size                                        | Under about 20 MB                                                                                              |
| Drawing with Live background, 2 x 1080p, 30 fps | Added CPU under about 8%, memory under about 2 display frames more, ink latency unchanged; check energy impact |
| Whiteboard open                                 | No extra bitmap                                                                                                |

### 6.9 macOS risks and checks before release

| ID   | Risk                                                                                                                                  | Mitigation                                                                                                                                                                                                                                                                                                                                                                                                                                                                 |
| ---- | ------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| RM1  | Overlay does not cover the menu bar or Dock, or stops covering after Space changes                                                    | Level above the menu bar; override `constrainFrameRect`; re-order on Space and activation notifications (Scenario 2)                                                                                                                                                                                                                                                                                                                                                       |
| RM2  | **Mac App Store review of an always-on-top overlay with screen capture is the biggest unknown, and the business model depends on it** | **Phase 0:** a minimal but real sandboxed app (overlay, a few drawing tools, Carbon hotkey, ScreenCaptureKit) goes through TestFlight and is **submitted to App Review with manual release**, still before any other macOS scenario, once a Mac and an Apple Developer Program membership exist (next year). Clear review notes. Similar annotation apps are on the store, which suggests feasibility, but each review is independent and later updates are reviewed again |
| RM3  | Screen Recording permission friction and periodic reminders                                                                           | Explain before the prompt; work without capture if declined; document                                                                                                                                                                                                                                                                                                                                                                                                      |
| RM4  | Carbon hotkeys and the sandbox                                                                                                        | Verify in the sandboxed build (Scenario 2); no Accessibility permission                                                                                                                                                                                                                                                                                                                                                                                                    |
| RM5  | Non-activating panel behavior for text editing                                                                                        | `allowsKey` toggling; verify typing works while another app is active                                                                                                                                                                                                                                                                                                                                                                                                      |
| RM6  | Mixed Retina and non-Retina displays                                                                                                  | Points-based frames; test the matrix                                                                                                                                                                                                                                                                                                                                                                                                                                       |
| RM7  | Notch screens and auto-hiding menu bar                                                                                                | Use `NSScreen.frame`, not `visibleFrame`; test                                                                                                                                                                                                                                                                                                                                                                                                                             |
| RM8  | Learning curve and maintenance of a second app by one developer                                                                       | Contract and shared vectors; follow the same scenario order                                                                                                                                                                                                                                                                                                                                                                                                                |
| RM9  | Carbon hotkeys are a legacy API with no guaranteed future                                                                             | Behind `HotkeyRegistering`; documented fallbacks in 6.4.5, tried in the Phase 0 spike                                                                                                                                                                                                                                                                                                                                                                                      |
| RM10 | Continuous capture for the live background may show a system recording indicator and uses more energy                                 | Opt-in setting, default Off; explain in the Drawing note and in the review notes; measure energy                                                                                                                                                                                                                                                                                                                                                                           |
| RM11 | `SMAppService` behavior depends on app location and user approval                                                                     | Handle every `status`; test in `/Applications` and elsewhere and in the sandboxed build; never re-enable a user-disabled item                                                                                                                                                                                                                                                                                                                                              |

**Checks before release:** overlay on every display, over other apps' full-screen Spaces, covering the menu bar and Dock; click-through works; first click on the toolbar registers; no Dock icon or app-switcher entry; Carbon hotkeys work in the sandboxed build without Accessibility permission; Screen Recording prompt appears once, with the explanation first; notch screens; external displays with negative coordinates; Retina and non-Retina mix; light and dark menu-bar icon; TestFlight build installs and runs offline.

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
| RS2 | **Effort and maintenance of two native apps by one developer.** Planning guess: about 197 dev-days for Windows and about 175 for macOS before verification time (including Scenarios 29 to 35), roughly 25% more with hands-on verification; every later feature and fix is done twice | Scope options (roadmap section 5); a "port, do not redesign" rule for macOS; a go or no-go re-estimate after Windows v1.0 using real velocity; keep the contract small                                                                                                     |
| RS3 | Ambiguity in the contract                                                                                                                                                                                                                                                              | Resolve in section 3 first (and 3.14), then implement in both apps                                                                                                                                                                                                         |
| RS4 | **Hands-on verification cost.** Synthetic input is unreliable for overlay, hit-testing and hotkey checks; many acceptance items need a human on real hardware                                                                                                                          | Verification plan and test lab (roadmap section 4); diagnostic self-checks as evidence; about 25% time added                                                                                                                                                               |
| RS5 | **The frozen background is a visible behavior change** (everything behind the overlay looks paused while drawing)                                                                                                                                                                      | A setting, a toolbar toggle, Refresh, and a first-use hint (3.8); PO decision Q8                                                                                                                                                                                           |
| RS6 | **macOS feasibility would be discovered a year late**                                                                                                                                                                                                                                  | Phase 0 still runs before the rest of macOS is built (D19), so feasibility is known before Scenario 3 onward for macOS; Phase 0 itself is delayed to next year (no Apple Developer account yet), and Windows work (which needs no Mac) proceeds now in the meantime        |
| RS7 | No telemetry, so field bugs are found only through user reports                                                                                                                                                                                                                        | Local diagnostics, self-checks and an opt-in Export diagnostics (3.13)                                                                                                                                                                                                     |
| RS8 | **The last features add settings that multiply test combinations** (selection, per-display undo, live versus frozen background, whiteboard)                                                                                                                                            | Every setting defaults to Off; the policy and routing functions (`BackgroundPolicy`, `HistoryRouter`, `UndoTargetResolver`) are pure and covered by shared vectors; the final release gate re-runs the checklist with each setting Off and On (Roadmap, after Scenario 35) |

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
| Q13 | Whiteboard: white only (the same in both themes), one board at a time, never saved?                                                                                  | Yes                                                                                                                           |
| Q14 | When Live background and Freeze background are both On, does Live win?                                                                                               | Yes                                                                                                                           |
| Q15 | Default Delete-shape key: `Delete` on Windows and `Backspace` on macOS?                                                                                              | Yes                                                                                                                           |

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
    "#E5484D",
    "#F76B15",
    "#F5D90A",
    "#30A46C",
    "#00A2C7",
    "#3E63DD",
    "#8E4EC6",
    "#FFFFFF"
  ],
  "sizes": { "toolbarHeight": 48, "buttonSize": 32, "radius": 12 },
  "fonts": { "ui": "Space Grotesk", "mono": "IBM Plex Mono" }
}
```

(Values are placeholders; the design owner supplies the final tokens.)

---

_End of document._
