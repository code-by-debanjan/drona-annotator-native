# Drona Annotator: UI Design Specification

**Version:** 0.2 (Native)
**Companion to:** `DRONA_ANNOTATOR_TECH_SPEC.md` (native edition, with the PO decisions) and `DRONA_ANNOTATOR_ROADMAP.md` (v0.7)
**Audience:** Developers building the Windows app (C# + WPF) and the macOS app (Swift), and the person owning the design
**Source:** The look of the current Flutter build (pill toolbar, 28 px radius, 32 px buttons, 20 px icons, glass surface and glass border tokens, amber accent, Space Grotesk and IBM Plex Mono), extended for the native apps and the decisions in the Spec.

> **How to use this file.** It describes every visible part of the app: windows, colors in both themes, fonts, sizes, states, motion, copy and accessibility. The numbers here are the **source of truth** for `shared/design/tokens.json` (Appendix A), which the generator scripts turn into WPF resource dictionaries and a Swift tokens file (Spec 4.1). If you change a number here, change `tokens.json` in the same pull request.
>
> **Units.** All sizes are device-independent: **DIP** on Windows (WPF) and **points** on macOS. They are written as "px" below. They are the same numbers in both apps.
>
> **Items marked "Proposal"** are not in the behavior contract. They need a product-owner decision before anyone builds them (section 14).

---

## 1. Design Principles

1. **Quiet and out of the way.** The user is presenting or teaching. The app is a small floating bar over their content. It never opens a window unless asked, and it never takes focus without a reason.
2. **The screen is the hero.** The toolbar is as small as it can be while keeping 32 px targets. Everything else (settings, about) lives in a separate dialog.
3. **Readable over anything.** The toolbar floats over arbitrary content, so its surface is a dense glass (92% opaque on Windows, 80% plus blur on macOS) and every text and icon pair passes contrast on the worst backdrop (section 11).
4. **One accent.** Amber marks "active" and "selected" everywhere: the active tool, the frozen-background toggle when on, the Whiteboard button while a board is open, the selection outline, the selected swatch ring, focus-adjacent highlights, primary buttons. Nothing else is amber.
5. **Annotation colors never change with the theme.** The 8 swatches are fixed, and so is the custom color the user picks. The theme only changes the app's own chrome.
6. **Native where it counts.** Windows uses custom-templated WPF controls that follow the tokens. macOS uses native SwiftUI and AppKit controls (switches, pickers, menus) tinted with the accent. The toolbar itself is custom on both, so it looks the same.
7. **State is always visible.** Active tool, selected color, frozen on or off, click-through on or off: each has a distinct, non-color-only cue (section 11).
8. **Sentence case everywhere.** "Freeze background while drawing", not "Freeze Background While Drawing". "Quick Annotate" stays capitalized because it is the feature name. No ALL CAPS.
9. **Accessible by default.** Every icon-only button has an accessible name and a tooltip, every control is reachable by keyboard, text is never below 11 px, and the app follows the OS settings for reduced motion, reduced transparency and high contrast.

---

## 2. App Anatomy

### 2.1 Windows (the app's own windows)

| Window | Layer | Content | Interactive in click-through? |
|---|---|---|---|
| Overlay (one per display) | 0 (bottom) | Frozen or live background (optional) or a whiteboard, marks, selection outline and delete chip (optional), cursor chip, text entry box | No (click-through) in Background and Click-through states |
| Toolbar (one) | 1 | Toolbar pill, settings panel, messages | **Always** |
| Dialogs (Settings, About, permission, diagnostics preview) | 2 (top) | Normal windows | Yes |
| Tray / menu-bar icon | n/a | Icon and menu | Yes |

All three layers sit above ordinary windows (Spec 3.4).

### 2.2 The four states, as the user sees them

```
BACKGROUND            QUICK DRAWING           DRAWING                       CLICK-THROUGH WITH TOOLBAR
(only the tray icon)  (no toolbar)            (toolbar shown)               (toolbar dimmed, then a dot)

 desktop as normal     desktop (frozen)        desktop (frozen)              desktop (live, usable)
 + old marks           + old marks             + old marks                   + old marks
 + tray icon           + new marks             + new marks                   + dimmed toolbar (60%)
                       + cursor chip           + cursor chip                 after 4 s idle: 24 px dot
                                               + toolbar pill + panel
```

### 2.3 Horizontal toolbar, top to bottom

```
┌──────────────────────────────────────────────────────────────────────────────────────────────┐
│ ⠿ │ ↗  ▭  ○  ✎  T (⬚) │ ● ● ● ● ● ● ● ● ◐ │ ↶  ↷  🗑  📷  ⧉ │ 👁  ❄  ▱ │ ⚙  ―  ✕ │   ← toolbar pill, 48 px high
└──────────────────────────────────────────────────────────────────────────────────────────────┘
   (⬚) Select tool, only when shape selection is On · ◐ custom color · ⧉ Copy screenshot · ▱ Whiteboard
   8 px gap
┌──────────────────────────────────────────────────────────────┐
│  Weight  ──●─────────────  4 px   │   Opacity  ───────────●  100%  │      ← settings panel, 44 px high
└──────────────────────────────────────────────────────────────┘
   8 px gap
┌───────────────────────────────────────────┐
│ ✓  Saved screenshot to Pictures/Drona.  ✕ │                                ← message (only when needed)
└───────────────────────────────────────────┘
```

Groups, left to right: **drag handle** · **tools** (Arrow, Rectangle, Ellipse, Pen, Text, and Select when enabled) · **colors** (8 swatches plus the custom color cell) · **history and capture** (Undo, Redo, Clear all, Save screenshot, Copy screenshot) · **mode** (click-through eye, freeze snowflake, Whiteboard) · **app** (Settings, Hide toolbar, Quit). Groups are separated by a 1 px divider.

### 2.4 Vertical toolbar

Same groups, top to bottom. The settings panel sits **beside** the bar (to the right if there is room, otherwise to the left), with Weight stacked above Opacity and vertical sliders.

---

## 3. Design Tokens

All names use a dotted form (`color.surface.glass`). Section 12 shows how they map to WPF resource keys and Swift names.

### 3.1 Color: dark theme

| Token | Value | Use |
|---|---|---|
| `color.surface.glass` | `#14161C` (alpha: Windows 0.92, macOS 0.80 with blur) | Toolbar, settings panel |
| `color.surface.glassSolid` | `#1B1E27` (alpha 1.0) | Replaces glass when "reduce transparency" or high contrast is on |
| `color.surface.dialog` | `#1B1E27` | Dialog windows, messages |
| `color.surface.raised` | `#232733` | Cards, tooltips, keycaps, menu |
| `color.surface.sunken` | `#14161C` | Input fields, wells, the preview box |
| `color.border.glass` | `rgba(255,255,255,0.12)` | Toolbar and panel outline |
| `color.border.default` | `rgba(255,255,255,0.10)` | Dialog borders, row dividers |
| `color.border.strong` | `rgba(255,255,255,0.22)` | Input borders, secondary buttons |
| `color.divider` | `rgba(255,255,255,0.14)` | Toolbar group dividers |
| `color.ink.primary` | `#ECEEF3` | Text, icons |
| `color.ink.secondary` | `#B4B9C6` | Labels, descriptions |
| `color.ink.disabled` | `rgba(236,238,243,0.38)` | Disabled text and icons |
| `color.ink.onAccent` | `#1A1300` | Text and icons on amber |
| `color.accent` | `#F5A524` | Active tool fill, primary button, slider fill, selection ring |
| `color.accent.hover` | `#FFB84D` | Accent hover |
| `color.accent.pressed` | `#D98E04` | Accent pressed |
| `color.accent.soft` | `rgba(245,165,36,0.18)` | Selected row background |
| `color.accent.border` | `#F5A524` | Outline of an active control (same as fill, so invisible) |
| `color.accent.text` | `#F5A524` | Links and accent text on dialogs |
| `color.hover` | `rgba(255,255,255,0.08)` | Hover background |
| `color.pressed` | `rgba(255,255,255,0.14)` | Pressed background |
| `color.focus.ring` | `#6EA8FE` | Keyboard focus ring |
| `color.status.danger` | `#FF6B6B` | Errors, Clear all hover tint |
| `color.status.dangerSoft` | `rgba(255,107,107,0.16)` | Error message background |
| `color.status.success` | `#4CC38A` | Success |
| `color.status.info` | `#6EA8FE` | Information |
| `color.slider.track` | `rgba(255,255,255,0.18)` | Slider track |
| `color.slider.thumb` | `#FFFFFF` (border `rgba(0,0,0,0.25)`) | Slider thumb |
| `color.swatch.border` | `rgba(255,255,255,0.45)` | 1 px outline of every swatch |
| `color.shadow` | `rgba(0,0,0,0.45)` | Shadows |

### 3.2 Color: light theme (warm white, darker ink, same amber)

| Token | Value | Use |
|---|---|---|
| `color.surface.glass` | `#FAF7F2` (alpha: Windows 0.92, macOS 0.80 with blur) | Toolbar, settings panel |
| `color.surface.glassSolid` | `#FCFAF6` (alpha 1.0) | Reduced-transparency and high-contrast fallback |
| `color.surface.dialog` | `#FCFAF6` | Dialog windows, messages |
| `color.surface.raised` | `#F3EFE8` | Cards, tooltips, keycaps, menu |
| `color.surface.sunken` | `#EFEAE1` | Inputs, wells, preview box |
| `color.border.glass` | `rgba(28,31,38,0.12)` | Toolbar and panel outline |
| `color.border.default` | `rgba(28,31,38,0.12)` | Dialog borders, row dividers |
| `color.border.strong` | `rgba(28,31,38,0.28)` | Input borders, secondary buttons |
| `color.divider` | `rgba(28,31,38,0.14)` | Toolbar group dividers |
| `color.ink.primary` | `#1C1F26` | Text, icons |
| `color.ink.secondary` | `#4B5262` | Labels, descriptions |
| `color.ink.disabled` | `rgba(28,31,38,0.38)` | Disabled |
| `color.ink.onAccent` | `#1C1F26` | Text and icons on amber |
| `color.accent` | `#F5A524` | Active tool fill, primary button, slider fill |
| `color.accent.hover` | `#E89A12` | Accent hover (darker, so it stays visible on a light surface) |
| `color.accent.pressed` | `#D98E04` | Accent pressed |
| `color.accent.soft` | `rgba(245,165,36,0.22)` | Selected row background |
| `color.accent.border` | `#8A5A00` | **1 px outline of an active control.** Needed because amber on warm white is only 1.9:1 |
| `color.accent.text` | `#8A5A00` | Links and accent text (5.7:1 on the dialog surface) |
| `color.hover` | `rgba(28,31,38,0.06)` | Hover background |
| `color.pressed` | `rgba(28,31,38,0.12)` | Pressed background |
| `color.focus.ring` | `#1D4ED8` | Keyboard focus ring |
| `color.status.danger` | `#B42318` | Errors |
| `color.status.dangerSoft` | `rgba(180,35,24,0.10)` | Error message background |
| `color.status.success` | `#067647` | Success |
| `color.status.info` | `#1D4ED8` | Information |
| `color.slider.track` | `rgba(28,31,38,0.16)` | Slider track |
| `color.slider.thumb` | `#FFFFFF` (border `rgba(28,31,38,0.35)`) | Slider thumb |
| `color.swatch.border` | `rgba(28,31,38,0.55)` | 1 px outline of every swatch |
| `color.shadow` | `rgba(0,0,0,0.20)` | Shadows |

### 3.3 Annotation swatches (fixed, same in both themes and both apps)

| # | Name | Hex | Default key | Notes |
|---|---|---|---|---|
| 1 | Red | `#E5484D` | `1` | **Default color** of a new install |
| 2 | Orange | `#F76B15` | `2` | |
| 3 | Yellow | `#F5D90A` | `3` | |
| 4 | Green | `#30A46C` | `4` | |
| 5 | Cyan | `#00A2C7` | unassigned | |
| 6 | Blue | `#3E63DD` | unassigned | |
| 7 | Purple | `#8E4EC6` | unassigned | |
| 8 | White | `#FFFFFF` | unassigned | Hard to see on white pages (see Proposal P1, section 14) |

Swatch drawing rules:
- A swatch is a **20 px circle** inside a 24 × 32 cell. Every swatch has a **1 px outline** in `color.swatch.border`, so Yellow and White stay visible on the light toolbar (outline contrast 3.7:1 in light, 3.4 to 4.2:1 in dark).
- **Selected:** a 2 px ring in `color.ink.primary` drawn directly outside the circle (24 px outer diameter, the full width of the cell), **plus a check mark** inside the circle, so the selection does not rely on color. The check ink is chosen per swatch for contrast: **dark `#1A1300`** on Red, Orange, Yellow, Green, Cyan and White; **white** on Blue and Purple (`swatch.checkInk` in Appendix A).
- Hover: the circle grows to 22 px (100 ms). Pressed: 18 px.
- The color of a mark is the swatch hex exactly, at the mark's opacity.

### 3.3a Custom color cell

A ninth cell after White, same size as the other swatches (24 × 32 cell, 20 px circle, 1 px outline in `color.swatch.border`), separated from them by 4 px extra space.
- **Empty (never set):** the circle shows a **rainbow ring** (conic gradient, 3 px thick) with a small `add` mark in `ink.secondary` inside. Tooltip "Custom color".
- **Set:** the circle is filled with the custom color; the rainbow ring stays as a 2 px outer hint so the cell reads as "editable".
- **Selected:** the same 2 px ring in `color.ink.primary` and a check mark. The check ink is **dark `#1A1300` or white, whichever has the higher contrast ratio** with the color (ties go to dark); this is the rule that gives the 8 fixed swatches their inks, so it is also applied to the custom color (`swatch.checkInk` stays in the table for the 8).
- **Behavior:** click when empty or already selected opens the color picker panel (4.17); click when set and not selected only selects it. Keyboard: roving focus like the others; Space or Enter does the same as a click.
- Hover and pressed sizes as in 3.3. The custom color is never affected by the theme.

### 3.4 Surfaces by platform

| | Windows (WPF) | macOS (Swift) |
|---|---|---|
| Toolbar and panel surface | `surface.glass` at **alpha 0.92**, no blur (blur on layered windows is not reliable) | `surface.glass` at **alpha 0.80** over an `NSVisualEffectView` (material `hudWindow`, blending behind window) |
| Reduce transparency (OS setting) | Alpha 1.0, `surface.glassSolid` | Alpha 1.0, `surface.glassSolid`, no blur |
| High contrast (OS setting) | Use system colors (`SystemColors`): window, window text, highlight; borders 2 px | "Increase contrast": borders from 1 px to 2 px at `border.strong`; text uses `ink.primary` everywhere |
| Dialogs | Opaque `surface.dialog` | Opaque `surface.dialog` (or the system window background) |
| Menus (tray) | Custom-styled WPF menu with tokens (section 8) | Native `NSMenu` (not restyled) |

### 3.5 Typography

**Families (bundled, SIL Open Font License; verify the license text before shipping):**
- **UI:** Space Grotesk, weights **Regular 400, Medium 500, SemiBold 600**.
- **Numbers, version and keys:** IBM Plex Mono, weights **Regular 400, Medium 500**.

> The earlier spec bundled only Space Grotesk Regular and Medium and IBM Plex Mono Medium. Add Space Grotesk SemiBold and IBM Plex Mono Regular.

**Fallback stacks:**

| | UI | Mono |
|---|---|---|
| Windows | `Space Grotesk`, `Segoe UI Variable Text`, `Segoe UI`, sans-serif | `IBM Plex Mono`, `Cascadia Mono`, `Consolas`, monospace |
| macOS | `Space Grotesk`, system UI font (SF Pro), sans-serif | `IBM Plex Mono`, `SF Mono`, `Menlo`, monospace |

**Type scale** (size / line height in px, same on both OSes):

| Role | Size / line | Weight | Family | Use |
|---|---|---|---|---|
| `type.caption` | 11 / 16 | Regular | UI | Scope tags, small helper text. **Minimum size in the app** |
| `type.label` | 12 / 16 | Medium | UI | Slider labels, tooltips, small buttons, nav labels |
| `type.body` | 13 / 20 | Regular | UI | Dialog text, rows, messages |
| `type.bodyStrong` | 13 / 20 | SemiBold | UI | Row titles |
| `type.button` | 13 / 20 | Medium | UI | Buttons |
| `type.title` | 16 / 24 | SemiBold | UI | Section titles in Settings, dialog titles |
| `type.heading` | 20 / 28 | SemiBold | UI | App name in About |
| `type.readout` | 12 / 16 | Medium | Mono | Slider values |
| `type.keycap` | 11 / 16 | Medium | Mono | Shortcut keycaps |
| `type.chip` | 12 / 20 | Medium | Mono | Cursor chip letter |
| `type.version` | 12 / 16 | Regular | Mono | Version and build text |
| `type.diag` | 12 / 18 | Regular | Mono | Diagnostics preview text |
| `type.mark` | user size 14 to 72 / 1.2 x size | Medium | UI | Text annotations on the screen |

Rules: letter spacing 0 (titles and heading -0.01 em); never use ALL CAPS; numbers in readouts use tabular figures (mono guarantees it); text selection color is `accent.soft` with `ink.primary` text.

### 3.6 Spacing, radius, borders

| Scale | Values (px) |
|---|---|
| Spacing | 2, 4, 6, 8, 10, 12, 16, 20, 24, 32 |
| Radius | `xs` 4 (keycap), `s` 6 (tooltip, chip), `m` 8 (inputs, buttons), `l` 10 (toolbar buttons), `xl` 12 (cards), `2xl` 14 (messages), `3xl` 22 (settings panel), `pill` 28 (toolbar), `full` 999 (swatch, dot, switch) |
| Border width | 1 (hairline, everywhere); 2 for selected cards and focus rings; 2 in high-contrast mode |

### 3.7 Elevation

| Level | Use | Shadow (dark / light) |
|---|---|---|
| `e0` | Flat (dialog content) | none |
| `e1` | Tooltip, cursor chip | `0 2px 8px` at 0.30 / 0.14 black |
| `e2` | Toolbar, settings panel, messages | `0 8px 24px` at `color.shadow` |
| `e3` | Dialog windows | The OS window shadow (do not draw one) |

On Windows the shadow of a layered toolbar window needs transparent margin around the pill (16 px on every side). Check in the spike that the margin does not catch clicks; if it does, drop the shadow and keep the 1 px border. macOS windows draw the shadow themselves (`hasShadow = true` on the toolbar panel; overlay panels have none).

### 3.8 Motion

| Token | Value | Use |
|---|---|---|
| `motion.instant` | 0 ms | Reduce-motion replacement |
| `motion.fast` | 100 ms | Hover and pressed color, cursor chip fade, tooltip fade, swatch grow |
| `motion.base` | 150 ms | Active tool change, toggle state, toast out, panel appear |
| `motion.slow` | 200 ms | Layout switch crossfade, collapse to dot and expand, toast in (slide 8 px up plus fade) |
| `motion.hint` | 250 ms | First-use hint appear |
| `easing.standard` | `cubic-bezier(0.2, 0, 0, 1)` | Default |
| `easing.decelerate` | `cubic-bezier(0, 0, 0.2, 1)` | Things entering |
| `easing.accelerate` | `cubic-bezier(0.4, 0, 1, 1)` | Things leaving |

Timers (not animations): tooltip appears after **500 ms** of hover; toolbar **dims at once** in Click-through with toolbar and **collapses to a dot after 4 s** without pointer activity; messages auto-dismiss after 4 s (success), 6 s (info), 8 s (error).

**Reduced motion** (Windows: `SystemParameters.ClientAreaAnimation` off; macOS: `accessibilityDisplayShouldReduceMotion`): no slides or scales; all transitions become `motion.instant` except opacity fades, which stay at `motion.fast`.

### 3.9 Icons

- **Set:** Material Symbols **Rounded**, weight 400, grade 0, fill 0 (outlined), optical size 20. This is the set the current app already uses, so the look carries over. License: Apache 2.0.
- **Delivery:** export each icon as SVG into `shared/design/icons/`; the generator turns them into WPF `Geometry` resources and macOS asset-catalog PDFs (so both apps draw identical shapes). **macOS does not use SF Symbols in the toolbar**, to keep the two apps visually identical.
- **Size:** 20 px in a 32 px button. Color `ink.primary` (or `ink.disabled`, or `ink.onAccent` on an amber fill).

| Where | Icon (Material Symbols name) | Accessible name |
|---|---|---|
| Drag handle | `drag_indicator` (6 dots) | Move toolbar |
| Arrow tool | `north_east` | Arrow |
| Rectangle tool | `rectangle` | Rectangle |
| Ellipse tool | `circle` | Ellipse |
| Pen tool | `gesture` | Pen |
| Text tool | `title` | Text |
| Select tool (only when enabled) | `arrow_selector_tool` | Select |
| Undo | `undo` | Undo |
| Redo | `redo` | Redo |
| Clear all | `delete` | Clear all |
| Save screenshot | `photo_camera` | Save screenshot |
| Copy screenshot | `content_copy` | Copy screenshot |
| Click-through (Drawing) | `visibility` | Done: use your apps |
| Click-through (Click-through) | `visibility_off` | Resume drawing |
| Freeze background | `ac_unit` | Freeze background |
| Whiteboard | `edit_square` | Whiteboard |
| Custom color (empty) | `add` (inside a rainbow ring) | Custom color |
| Delete chip (selected shape) | `delete` | Delete shape |
| Display chooser: current display | `check` | Selected |
| Settings | `settings` | Settings |
| Hide toolbar | `remove` | Hide toolbar |
| Quit | `close` | Quit |
| Message: info / success / error / close | `info`, `check_circle`, `error`, `close` | n/a |
| Settings nav | `tune` (General), `keyboard` (Shortcuts), `palette` (Appearance), `view_sidebar` (Layout), `brush` (Drawing), `info` (About) | Section names |
| Shortcut row: clear | `backspace` | Clear shortcut |
| Check mark in cards and swatches | `check` | Selected |

Verify each Material Symbols name exists in the exported set when the SVGs are generated (`arrow_selector_tool`, `edit_square` and `content_copy` are the newest additions); if one is missing, pick the nearest outlined symbol and update this table and `tokens.json` together.

Tray and status-bar glyphs and the app icon are custom (section 8 and Appendix B).

### 3.10 Control sizes

| Control | Size | Notes |
|---|---|---|
| Icon button (toolbar) | **32 × 32**, radius 10, icon 20 | Minimum pointer target in the app |
| Swatch cell | 24 × 32 (circle 20) | Horizontal toolbar; 32 × 24 in the vertical toolbar |
| Drag handle | 24 × 32 | Cursor: grab, then grabbing while dragging |
| Divider | 1 × 24 with 8 px margin each side | Vertical toolbar: 24 × 1 |
| Gap inside a group | 2 px | Between buttons |
| Toolbar pill | height **48**, padding 10 (sides) and 8 (top, bottom), radius 28 | Width follows content (about 881; about 915 with the Select tool) |
| Settings panel | height **44**, padding 8 × 12, radius 22 | Width about 585 |
| Slider | length 160 (horizontal) or 120 (vertical), track 4, thumb 16, hit area 32 | Thumb has a 2 px accent ring on focus |
| Collapsed dot | 24 × 24 circle, hit area 32 × 32 | `accent` fill at 85% with `border.glass` |
| Cursor chip | min 20 × 20, height 20, radius 6, padding 0 6 | Offset: chip's bottom-right corner 6 px up and left of the pointer hotspot |
| Tooltip | height 28, padding 6 × 10, radius 6 | Max width 280 |
| Keycap | height 20, padding 0 6, radius 4 | Mono 11 |
| Message (toast) | min height 40, padding 10 × 14, radius 14, max width 440 | Icon 20, text 13/20 |
| Button (dialogs) | height 32, padding 0 14, radius 8 | Mono not used; `type.button` |
| Text field | height 32, padding 0 10, radius 8 | Border `border.strong` |
| Switch | 36 × 20 track, 16 thumb | macOS: native switch |
| Color picker panel | 240 wide, padding 12, radius 14 | Square 216 × 140, hue slider 216 × 16, hex field 96 × 32 (4.17) |
| Display chooser panel | min 240 wide, rows 36 high, radius 14 | Inside the toolbar window (4.18) |
| Selection outline | 1 px dashed `accent`, 6 px outside the shape's bounds | Delete chip 32 × 32 at its top-right (4.19) |
| Card (theme and layout choices) | Theme 128 × 92; layout 168 × 104; radius 12 | Selected: 2 px accent ring (light: `accent.border`) and a check |
| Settings window | **640 × 480** content, min 560 × 420 | Nav width 176, content padding 24 |
| Dialog (small) | 440 wide, auto height | Permission, tray hint |
| Diagnostics preview | 520 × 440 | Preview box 240 high |
| App icon | 1024 master; 16 to 256 (Windows ICO), 16 to 512 @1x/@2x (macOS) | Appendix B |
| Tray icon (Windows) | 16 base, assets 16/20/24/32 | Two variants for light and dark taskbar |
| Status icon (macOS) | 18 pt template (36 px @2x) | Template image |

---

## 4. Component Library

Each component lists its states. A state not listed does not exist.

### 4.1 Icon button (toolbar)
32 × 32, radius 10, icon 20.

| State | Background | Icon | Other |
|---|---|---|---|
| Default | transparent | `ink.primary` | |
| Hover | `color.hover` | `ink.primary` | Tooltip after 500 ms |
| Pressed | `color.pressed` | `ink.primary` | |
| Disabled | transparent | `ink.disabled` | No hover, no tooltip action |
| Focus (keyboard) | unchanged | unchanged | 2 px `focus.ring`, 2 px outside the button |

**Clear all** has one extra rule: on hover the icon turns `status.danger` (a hint that it is destructive; there is no confirmation because Undo restores it).

### 4.2 Tool button and toggle button (active state)
Used by the tools (five, or six with Select) and by the freeze toggle and the Whiteboard button.

| State | Background | Icon | Border |
|---|---|---|---|
| Inactive | as Icon button | `ink.primary` | none |
| **Active (selected tool, or freeze on)** | `color.accent` | `ink.onAccent` | Light theme: 1 px `accent.border`. Dark theme: none |
| Active, hover | `accent.hover` | `ink.onAccent` | same |
| Active, pressed | `accent.pressed` | `ink.onAccent` | same |
| Active, focus | as Active | as Active | plus the focus ring |

Exactly one tool is active at a time. The freeze toggle is active while freezing is on; the Whiteboard button is active while a whiteboard is open. While Live background is on the freeze toggle is disabled (4.1 disabled look) and its tooltip says so. Active state is also exposed to screen readers (`IsChecked` / selected trait).

### 4.3 Color swatch
See 3.3 and 3.3a (custom color cell). Group behavior: single-select; arrow keys move between swatches (roving focus); Space or Enter selects.

### 4.4 Drag handle
24 × 32 with the `drag_indicator` icon in `ink.secondary`. Cursor: grab; while dragging: grabbing. No hover background. Keyboard: not focusable (the toolbar can be moved with the OS keyboard shortcuts for window moving); the handle has the accessible name "Move toolbar".

### 4.5 Divider
1 px line in `color.divider`, 24 px long, 8 px margin on both sides (horizontal toolbar). In the vertical toolbar it is 24 px wide, 1 px high, with 8 px margin above and below.

### 4.6 Slider (DialSlider)
Label (`type.label`, `ink.secondary`) · track · value readout (`type.readout`, `ink.primary`, right aligned, width 44).

| Part | Style |
|---|---|
| Track | 4 px, radius 2, `color.slider.track` |
| Filled part | `color.accent` |
| Thumb | 16 px circle, `color.slider.thumb`, 1 px border (see tokens), `e1` shadow |
| Hover | Thumb grows to 18 px (100 ms) |
| Pressed or dragging | Readout turns `accent.text`; thumb 18 px |
| Focus | 2 px `focus.ring` around the thumb |
| Disabled | Track and thumb at `ink.disabled`; no accent fill |

Keyboard: Left/Down decrease by 1, Right/Up increase by 1, PageUp/PageDown by 5 (weight, size) or 10 (opacity), Home/End to the ends. Readout formats: weight "4 px", font size "24 px", opacity "100%". Ranges: weight 1 to 20; font size 14 to 72; opacity 10 to 100.

### 4.7 Tooltip and keycap
Tooltip: `surface.raised`, 1 px `border.default`, radius 6, `e1`, text `type.label`. Content: the name, then the current shortcut as a keycap, for example "Arrow  [A]". Tooltips show the **current (remapped)** binding and the OS spelling (`Ctrl+Z` on Windows, `⌘Z` on macOS). Not shown for disabled buttons beyond the name.

Keycap: `surface.sunken`, 1 px `border.default`, radius 4, `type.keycap`, `ink.secondary`. One keycap per key part ("Ctrl", "Shift", "Z").

### 4.8 Cursor chip
Shows the active tool's current shortcut letter (the remapped one) next to the pointer in Drawing states.
- Surface `surface.glass`, 1 px `border.glass`, radius 6, `e1`; text `type.chip` in `ink.primary`; size 20 high, min 20 wide.
- Position: the chip's bottom-right corner is 6 px up and left of the pointer hotspot. It follows the pointer without lag.
- Appears with a `motion.fast` fade when a Drawing state starts or the tool changes; hidden in click-through states.
- **Never intercepts input** (not hit-testable).
- If the tool has no letter (unassigned), the chip shows the tool's first letter in `ink.secondary`.

### 4.9 Text entry box (Text tool)
An inline text field at the click point while the user types:
- No background (the text shows in its final color over the screen), a **1 px dashed outline** in `color.accent` (dark) or `color.accent.border` (light), radius 4, padding 2 × 4, minimum width 40.
- Font: `type.mark` at the current font size, color = the current swatch at the current opacity; caret color = the swatch color.
- Enter or clicking elsewhere commits; Esc cancels; empty text commits nothing. The outline disappears on commit.

### 4.10 Message (toast)
Used for export results, capture or settings problems, and the first-use hint.
- `surface.dialog`, 1 px `border.default`, radius 14, `e2`; padding 10 × 14; leading icon 20 (`info` in `status.info`, `check_circle` in `status.success`, `error` in `status.danger`); text `type.body`; optional action (text button in `accent.text`, `type.button`); close icon button 24 × 24.
- Errors use `status.dangerSoft` as the background.
- Enter: slide up 8 px plus fade, `motion.slow`. Exit: fade, `motion.base`. One message at a time; a new one replaces the old.
- Placement: see 5.8.

### 4.11 Buttons (dialogs)
Height 32, padding 0 14, radius 8, `type.button`.

| Kind | Normal | Hover | Pressed | Disabled |
|---|---|---|---|---|
| **Primary** | `accent` fill, `ink.onAccent` text | `accent.hover` | `accent.pressed` | `ink.disabled` text on `color.hover` |
| **Secondary** | transparent, 1 px `border.strong`, `ink.primary` text | `color.hover` | `color.pressed` | `ink.disabled` |
| **Text** | no fill, `accent.text` text | underline | underline, `accent.pressed` | `ink.disabled` |
| **Danger text** | no fill, `status.danger` | underline | | |

One Primary button per dialog. Light theme Primary adds a 1 px `accent.border`. Focus: 2 px `focus.ring`, 2 px outside.

### 4.12 Switch
36 × 20 track, 16 px thumb. Off: track `color.slider.track`, thumb white. On: track `color.accent`, thumb white (light theme adds a 1 px `accent.border` on the track). Label on the left, switch on the right. Toggle animation `motion.base`. macOS uses the native switch with the accent tint.

### 4.13 Choice card (Appearance and Layout)
Radius 12, `surface.raised`, 1 px `border.default`, a small preview drawing on top, a label under it (`type.label`).
- Hover: `border.strong`. Selected: 2 px ring in `accent` (light: `accent.border`) and a 16 px circle with a `check` icon at the top-right (`accent` fill, `ink.onAccent` check). Focus: focus ring.
- Radio-group behavior (arrow keys move the selection).

### 4.14 Shortcut row and recorder
- Row height 40; divider below in `border.default`. Columns: action name (flex, `type.body`), scope tag (width 96, `type.caption`, `ink.secondary`: "Always" or "While drawing"), shortcut field (width 168), clear button (32).
- **Shortcut field:** shows keycaps for the current combo, or "Not set" in `ink.secondary` when unassigned. Click or press Enter to record.
- **Recording state:** the field shows "Press the keys…" in `accent.text`, a 2 px accent border, and a subtle 1 s pulse (opacity 100% to 70%; none when reduced motion). Esc cancels. All global hotkeys are suspended while recording (Spec 3.6).
- **Conflict state:** the field border turns `status.danger` and an inline message under the row explains it (section 10) with two text buttons: "Swap" and "Cancel" (for a duplicate).
- **Reserved state:** inline message, no buttons; the previous binding stays.
- **OS refused state:** inline message "Another app is using {combo}…"; the previous binding stays.

### 4.15 Dialog frame
Standard OS window with the OS title bar, `surface.dialog` content, radius from the OS (Windows 11: 8; macOS: system). Title: "Drona Annotator Settings" (Windows) and "Settings" (macOS). Dialogs open centered on the toolbar's display, above the toolbar. Close on Esc where it does not conflict with recording.

### 4.16 Scrollbar
Windows: custom 8 px thin bar (`color.slider.track` thumb, grows to 12 px on hover). macOS: native overlay scrollbars.

### 4.17 Color picker panel
Opened from the custom color cell (3.3a). It is a **panel inside the toolbar window** (same surface and placement rules as the settings panel and messages, 5.8), never a separate pop-up window, so it can never fall under the overlays.
- **Surface:** `surface.glass`, 1 px `border.glass`, radius 14, `e2`, padding 12, 240 wide.
- **Parts, top to bottom (8 px gaps):** saturation/brightness **square** 216 × 140 (radius 8, thumb: 14 px circle with 2 px white ring and 1 px dark outline); **hue slider** 216 × 16 (rainbow track, same thumb); a row with a **preview circle** (28 px, 1 px outline) and the **hex field** (`type.readout`, 96 × 32, shows `#RRGGBB`, uppercase); a **Done** primary button (right aligned).
- **Live:** changing the square, the hue or a valid hex changes the current color at once. An invalid hex shows the field in the error state (`status.danger` border and the text "Enter a color like #E5484D") and keeps the last valid color.
- **Keyboard:** Tab order square, hue, hex, Done. In the square, arrow keys move by 1% (Shift: 10%); in the hue slider, arrow keys move by 1 degree (Shift: 10). Square and slider expose their values to screen readers ("Saturation 80 percent, brightness 90 percent", "Hue 356 degrees").
- **Closing:** Done, a click outside, or `Esc`. **Esc closes only the panel** and never exits Drawing. While the panel is open, global shortcuts are suspended so typing in the hex field is safe.
- Vertical layout: the panel opens beside the bar (to the right, else to the left).

### 4.18 Display chooser panel (Whiteboard)
Opened from the Whiteboard button. A panel inside the toolbar window, `surface.glass` like 4.17, min 240 wide, radius 14, padding 4.
- **Rows** (36 high, radius 8, hover `color.hover`): the display's friendly name (`type.body`) with a small caption to the right (`type.caption`, `ink.secondary`): "Primary" and/or "Toolbar is here". A tiny **display shape icon** shows its landscape or portrait aspect.
- **When a board is open:** the current display has a `check` icon and "Open" as its caption; a separator and a **Close whiteboard** row are added at the bottom.
- With **one display** the panel is skipped and the board opens at once.
- Keyboard: arrow keys move, Enter chooses, Esc closes the panel only. Accessible name "Choose a display for the whiteboard".

### 4.19 Selection outline and delete chip (Select tool)
Overlay-only visuals (never in an exported or copied image).
- **Outline:** a 1 px **dashed** rectangle (4 on, 3 off) in `color.accent`, radius 2, drawn 6 px outside the selected shape's bounds, on top of a 1 px solid **halo** in `selection.halo` (`rgba(20,22,28,0.55)`, the same halo idea as Proposal P1). The two-tone line stays visible over any screen content and on the white whiteboard (amber alone is only about 2:1 on white). It does not intercept input. No resize handles (the shape can only be moved).
- **Delete chip:** a 32 × 32 icon button (`delete` icon, 20 px) at the outline's top-right corner, offset 4 px outside; surface `surface.glass`, 1 px `border.glass`, radius 10, `e1`; hover `color.hover`, icon turns `status.danger` on hover (as Clear all, 4.1). Tooltip "Delete shape" plus the Delete key as a keycap. It is clamped inside the display. Accessible name "Delete shape".
- **Cursor:** the system move cursor (Windows: size-all; macOS: open hand, closed hand while dragging) over a selectable shape and while dragging; the arrow elsewhere.

---

## 5. Toolbar and Settings Panel

### 5.1 Horizontal toolbar: measurements

Order, with widths (px). Total width about **881** × **48** (about 915 when the Select tool is shown).

| # | Group | Contents | Width |
|---|---|---|---|
| | Padding left | | 10 |
| 1 | Drag handle | handle | 24 |
| | Divider | 1 + 8 + 8 | 17 |
| 2 | Tools | Arrow, Rectangle, Ellipse, Pen, Text (5 × 32, gaps 2); **+ Select (6 × 32) when shape selection is On, 202** | 168 (202) |
| | Divider | | 17 |
| 3 | Colors | 8 swatches + the custom cell (9 × 24) | 216 |
| | Divider | | 17 |
| 4 | History and capture | Undo, Redo, Clear all, Save screenshot, Copy screenshot (5 × 32, gaps 2) | 168 |
| | Divider | | 17 |
| 5 | Mode | Click-through eye, Freeze snowflake, Whiteboard (3 × 32, gaps 2) | 100 |
| | Divider | | 17 |
| 6 | App | Settings, Hide toolbar, Quit (3 × 32, gaps 2) | 100 |
| | Padding right | | 10 |
| | **Total** | | **881** (915 with the Select tool) |

Vertical padding 8, so the pill is 8 + 32 + 8 = **48** high. Radius 28. Fill `surface.glass`, 1 px `border.glass`, shadow `e2`.

### 5.2 Vertical toolbar
Same groups stacked top to bottom, same items and spacing. The handle icon is rotated 90 degrees, dividers are 24 wide and 1 high with 8 px margin above and below, and swatch cells are 32 wide and 24 high. Size: **48 wide × 881 high** (915 with the Select tool; the same sum as the horizontal width). Radius 28.

**Tall-list rule.** If the display's height minus 48 is less than the bar's height (881, or 915 with Select), switch to **compact wrap**: every group uses **2 columns** (tools 3 rows, swatches 5 rows, history 3 rows, mode 2 rows, app 2 rows). Compact size is about **82 wide × 581 high**.

### 5.3 Settings panel (Weight, Opacity)
- **Horizontal layout:** a pill below the toolbar, 8 px gap, left edges aligned. Height 44, radius 22, padding 8 × 12. Two groups side by side with a divider: [Weight (or Size) label · slider 160 · readout 44] · divider · [Opacity label · slider 160 · readout 44]. Width about 585.
- **Vertical layout:** a panel beside the bar (8 px gap), 56 wide, height about 365: Weight stacked above Opacity, each as label (above), vertical slider 120, readout (below), with a horizontal divider between. The sliders' tracks are vertical (drag up and down).
- When the **Text** tool is active the first slider is labeled **Size** (range 14 to 72), else **Weight** (1 to 20). Each remembers its own value.
- The panel is part of the toolbar window: it appears and disappears with the toolbar.

### 5.4 Toolbar states

| State | Look |
|---|---|
| **Drawing** | Full toolbar and panel at full opacity |
| **Click-through with toolbar** | **Dimmed** to 60% opacity at once (`motion.base`); the eye button shows `visibility_off`; hover or focus returns it to 100% |
| **Collapsed** | After 4 s without pointer activity in click-through: pill and panel fade out while a **24 px dot** (accent at 85%) fades in at the pill's left end; hover or focus expands back (`motion.slow`) |
| **Dragging** | Cursor grabbing; shadow `e2` stays; the pill follows the pointer; it may cross to other displays |
| **Hidden** | In Background and Quick Drawing |
| **Whiteboard open** | The Whiteboard button shows the active (amber) state; in click-through the board is hidden and the button stays active |
| **Live background on** | The snowflake is disabled (tooltip "Live background is on") |

### 5.5 Position
- **Default position:** x 24, y 90 from the top-left of the primary display (the persisted default).
- The saved position is a display id plus an offset. On restore it is clamped so the whole pill is visible on a connected display. If the display is gone, the toolbar goes to the primary display (Spec 3.4).
- A layout change keeps the pill's top-left corner fixed.

### 5.6 Toolbar tooltips
| Control | Tooltip |
|---|---|
| Arrow, Rectangle, Ellipse, Pen, Text | "{Tool}" + keycap of its shortcut |
| Swatch | "{Color name}" + keycap if assigned |
| Custom color cell | "Custom color" (and the hex value once set, for example "Custom color #E5484D") |
| Select (only when enabled) | "Select" + keycap |
| Undo, Redo, Clear all | "Undo", "Redo", "Clear all" + keycap ("Clear this display" while per-display undo is on) |
| Save screenshot | "Save screenshot" |
| Copy screenshot | "Copy screenshot" |
| Eye (Drawing) | "Done: use your apps" + keycap |
| Eye (Click-through) | "Resume drawing" + keycap |
| Snowflake | "Freeze background: on" or "Freeze background: off"; "Live background is on" (disabled) while Live background is on |
| Whiteboard | "Whiteboard" (none open) or "Whiteboard: open on {display}" |
| Settings | "Settings" + keycap (`Ctrl+,` / `⌘,`) |
| Hide toolbar | "Hide toolbar" |
| Quit | "Quit Drona Annotator" |

### 5.7 Toolbar keyboard order
Tab order: tools group (arrow keys inside), color group including the custom cell (arrow keys inside), history and capture, mode (including Whiteboard), app. An open color picker or display chooser panel follows the button that opened it. The handle is skipped. Esc in the toolbar does not close it (Esc is the "exit Drawing" shortcut).

### 5.8 Message placement
- With the toolbar visible: below the settings panel (or below the pill if the panel is hidden), 8 px gap, left-aligned to the pill, max width equal to the pill's width.
- With the toolbar hidden (Quick Drawing): the first-use hint appears **bottom center** of the active display, 24 px above the bottom edge.

---

## 6. What Appears on the Screen (Overlay Visuals)

### 6.1 Marks
- All marks: round line caps and joins, anti-aliased, color exactly the swatch, drawn as one group at the mark's opacity (no double-darkening where a stroke crosses itself).
- **Arrow:** shaft with a round cap and a filled triangular head. Head length `3.5 × weight + 8`, half-angle 28 degrees (Spec 3.2). The shaft ends at the middle of the head's base.
- **Rectangle and ellipse:** stroked, no fill, corners mitered for the rectangle with a small radius equal to half the weight.
- **Pen:** smoothed path (quadratic segments through midpoints).
- **Text:** `type.mark` (Space Grotesk Medium) at the chosen size, baseline-aligned at the click point, no background, no shadow (see Proposal P1).
- **Defaults of a new install:** Arrow, Red, weight 4, opacity 100%, font size 24.

### 6.2 Cursor
| Where | Cursor |
|---|---|
| Over the overlay with Arrow, Rectangle, Ellipse or Pen | System crosshair |
| Over the overlay with Text | System I-beam |
| Over the toolbar | System arrow; buttons use the arrow (not a hand); the handle uses grab and grabbing |
| In click-through states | Not controlled by Drona |

### 6.3 Frozen background
No chrome. The captured picture fills the display exactly (1 pixel of the image per screen pixel). Nothing marks it as frozen except the first-use hint (below) and the **amber snowflake** on the toolbar. Leaving Drawing removes it with no animation. It is not used on a display that shows a whiteboard, and it is replaced by the live view when Live background is on (6.8).

### 6.4 First-use hint (message)
The first time a Drawing state starts with freezing on (and Live background off): a message "The screen is frozen while you draw. Click the eye to use your apps again. You can turn this off in Settings > Drawing." with actions **Got it** (primary text button) and **Turn off freeze** (text button). It auto-dismisses after 10 s, and never shows again once dismissed.

### 6.5 Drawing cue in Quick Drawing (Proposal P2)
Not in the contract. When Quick Drawing starts there is no toolbar, so the only cue is the crosshair and the chip. Proposal: a 2 px `accent` frame around the display edge for 1.5 s, fading out. Needs approval (section 14).

### 6.6 Selection (Select tool)
Only with the optional Select tool. A selected shape shows the two-tone dashed outline and the delete chip of 4.19; the shape itself is not recolored or dimmed. While dragging, the outline moves with the shape and the chip hides until release. The outline and chip are not part of exported or copied screenshots.

### 6.7 Whiteboard
A solid `board.background` (`#FFFFFF`, the same in both themes) fills the chosen display's overlay exactly, beneath the marks. No border, no label, no corner badge: the toolbar's active Whiteboard button is the only indicator. Marks look as in 6.1; the cursor as in 6.2. Opening, hiding (click-through) and closing happen with no animation. The White swatch is invisible on a board (see Proposal P1).

### 6.8 Live background
No chrome. The display looks like the live screen, with the marks on top; the first frame is shown before input is accepted. If the live view cannot start, message M14 explains and the overlay falls back to the frozen picture (if freezing is on) or to a transparent overlay. Protected (DRM) video may show black; this is an OS limit.

---

## 7. Settings Dialog

### 7.1 Frame
**640 × 480** client area (min 560 × 420), opened at the dialog layer, centered on the toolbar's display, with the OS title bar. Left **navigation** (176 wide, `surface.raised`) and right **content** (`surface.dialog`, padding 24). Nav items are 36 high, radius 8, icon 20 plus label `type.label`; selected item: `accent.soft` background with a 3 px accent bar on the left; hover: `color.hover`.

Nav order: **General**, **Shortcuts**, **Appearance**, **Layout**, **Drawing**, **About**. (No Screens section.) The dialog opens on the last used section, and on General the first time. Opening the dialog from "About" in the tray menu selects About.

Every section starts with a title (`type.title`) and a one-line description (`type.body`, `ink.secondary`), then 16 px, then the content.

### 7.2 Shortcuts
- Description: "Click a shortcut, then press the new keys. Shortcuts that type or edit only work while you are drawing."
- A list grouped with small sub-headers (`type.label`, `ink.secondary`): **Tools** (Arrow, Rectangle, Ellipse, Pen, Text, and Select when shape selection is On), **Colors** (Color 1 to Color 8), **Editing** (Undo, Redo, Clear all, and Delete shape when shape selection is On), **Mode** (Quick Annotate, Toggle click-through, Exit drawing), **Layout and background** (Toggle layout, Toggle frozen background, Refresh background).
- Each row as in 4.14. At the bottom, left: a Text button **Reset to defaults**. It restores the default table at once and shows the message "Shortcuts reset to defaults."
- Scope tags: Quick Annotate and Toggle click-through are "Always"; everything else is "While drawing".

### 7.3 Appearance
Three choice cards (128 × 92): **System** (preview split diagonally: left light, right dark), **Light**, **Dark**. A caption under the cards: "System follows your device's light or dark setting." The theme changes the toolbar and dialogs, never the annotation colors.

### 7.4 Layout
Two choice cards (168 × 104) with a mini drawing of the pill: **Horizontal** (pill with the panel below) and **Vertical** (tall pill with the panel beside). Caption: "You can also switch with {shortcut} while drawing."

### 7.5 Drawing
Four switch rows (component 4.12), each with a label, a description under it (`type.body`, `ink.secondary`) and 16 px between rows. The quiet note under the first row is `type.caption`, `ink.secondary`.

| Row | Label | Description | Default |
|---|---|---|---|
| 1 | **Freeze background while drawing** | While you draw, the screen behind your marks is captured and held still, so videos do not go black. Turn this off to keep live content moving; some videos may turn black. | **On** (PO decision) |
| 2 | **Live background (no freeze)** | Keep the screen behind your marks moving while you draw, without videos going black. Uses more processor and graphics power, and on a Mac macOS may show a recording indicator. | Off |
| 3 | **Allow selecting and moving shapes** | Adds a Select tool. Click a shape to select it, drag to move it, press Delete to remove it. | Off |
| 4 | **Undo each display separately** | Undo, Redo and Clear all then affect only the display your pointer is on. Changing this resets the undo history. | Off |

Under row 1: "Only active while you are drawing. Click Done (the eye) to use your apps again." When row 2 is on, this note changes to "Live background is on, so the screen will not be frozen." and row 1 stays editable (its value is kept). If the live view is not available on this computer (decided by the Scenario 35 spike), row 2 is disabled with the reason.

### 7.6 About
Centered column: app icon 72 × 72; name **Drona Annotator** (`type.heading`); "Version 1.0.0 (build 123)" (`type.version`); "© {year} {holder}" (`type.caption`); a sentence "Drona Annotator works offline and collects no data." (`type.body`, `ink.secondary`). Below, two secondary buttons: **Open-source notices** (expands a scrollable box, 200 high, `surface.sunken`, `type.diag`, with each package, license name and license text) and **Export diagnostics…**.

### 7.7 Export diagnostics dialog
440 to 520 wide, title "Export diagnostics". Body: "This file helps us understand a problem. It contains the app version, your operating system, your display layout and recent app events. It does not contain screen content, text you typed, window titles or file paths. Nothing is sent anywhere; you choose whether to share it." Then a label "What will be included" and a **preview box** (240 high, `surface.sunken`, 1 px `border.default`, radius 8, `type.diag`, scrollable, selectable). Buttons: **Cancel** (secondary), **Export…** (primary), which opens the OS save dialog with the name `Drona_diagnostics_yyyyMMdd_HHmm.txt`. After saving, a message: "Diagnostics saved."

### 7.8 General
(Placed last in this section to keep earlier numbers stable; it is the **first** item in the navigation.)

One switch row: label **Launch at login**, description "Start Drona Annotator quietly when you sign in. Only its icon appears; nothing opens." Default **Off**. The switch always shows the **operating system's real state**; it is read each time the page opens and is not stored by the app.

| State | What the page shows |
|---|---|
| Off | Switch off, no note |
| On | Switch on, no note |
| Turned off by the user in the OS | Switch off and a note: "Turned off in {Windows Startup settings / System Settings > Login Items}. Turn it on there to use this option." with a Text button **Open startup settings** (Windows) or **Open Login Items** (macOS). The app never re-enables it by itself. |
| Needs approval (macOS) | Switch off and a note: "Approve Drona Annotator in System Settings > General > Login Items." with the same button |
| Blocked by policy or unavailable | Switch disabled and a note: "Launch at login isn't available here: {reason}." |
| The OS refused a change | Message M12 inline under the switch |

---

---

## 8. Tray, Menu Bar, App Icon, System Dialogs

### 8.1 Tray icon (Windows) and status icon (macOS)
Glyph: a diagonal arrow with an open head pointing north-east (the Arrow tool), drawn with round caps (Appendix B). One glyph, two states:

| State | Windows tray (16 px base; assets 16, 20, 24, 32) | macOS status item (18 pt template; 36 px at 2x) |
|---|---|---|
| **Idle** (Background) | Glyph only. White (`#FFFFFF`) on a dark taskbar, `#1C1F26` on a light taskbar (two asset sets, chosen by the taskbar theme) | Outline glyph, **template image** (the system colors it for light and dark menu bars) |
| **Drawing** (any Drawing state) | Same glyph plus a **5 px amber dot** (`#F5A524`) at the bottom-right | Heavier glyph inside a filled circle (still a template image, so it stays monochrome) |

Behavior:
- **Single click** toggles Quick Annotate. **Right click** (Windows) or **secondary or control click** (macOS) opens the menu.
- Tooltip (Windows): "Drona Annotator", or "Drona Annotator: drawing" while a Drawing state is active.
- Never show a badge count or a flashing icon.

### 8.2 Tray menu (Windows, custom-styled)
Container: `surface.raised`, 1 px `border.default`, radius 8, padding 4, shadow `e1`, min width 220. Item: height 32, padding 0 12, text `type.body`; shortcut hint right-aligned in `type.caption`, `ink.secondary`; hover `color.hover`; disabled `ink.disabled`; separator 1 px `color.divider` with 4 px margin.

Items, in order:

| Item | Notes |
|---|---|
| Quick Annotate | Check mark while a Quick Drawing session is active; shows its shortcut if assigned |
| Show toolbar | Disabled while the toolbar is visible |
| (separator) | |
| Settings… | `Ctrl+,` |
| About Drona Annotator | Opens Settings on the About section |
| (separator) | |
| Quit Drona Annotator | |

### 8.3 Status menu (macOS, native)
A native `NSMenu`, not restyled. Same items and order. Key equivalents shown by the system: `⌘,` for Settings. Quit uses the standard "Quit Drona Annotator" title.

### 8.4 First-run tray hint (Windows 11 only, once)
Small dialog, 440 wide: title "Drona Annotator is running"; body "It lives in the background. If you can't see its icon, open the hidden icons (the arrow in the taskbar) and drag it onto the taskbar."; one Primary button **Got it**. Remembered in settings.

### 8.5 Screen Recording dialogs (macOS)
1. **Explanation** (before the system prompt), 440 wide: app icon 40; title "Drona Annotator needs Screen Recording permission"; body "Drona Annotator uses Screen Recording only to freeze or show the screen while you draw, and to save or copy screenshots. Nothing leaves your Mac."; buttons **Not now** (secondary) and **Continue** (primary).
2. **Declined:** message M05 (section 9); drawing still works.
3. **Restart needed:** dialog "Restart to finish turning on Screen Recording" with **Later** (secondary) and **Restart now** (primary), plus a text button **Open System Settings**.

### 8.6 App icon
A dark rounded square (`#14161C`), a **red ring** (`#E5484D`) and an **amber arrow** (`#F5A524`) with round ends that points into the ring: "an arrow circling what matters". Flat, no gradient. Master SVG in Appendix B (1024 canvas).
- **Windows:** full-bleed rounded square (radius 22.5% of the side); ICO with 16, 24, 32, 48, 64, 128, 256. At 16 and 24 px drop the ring's thickness to keep the arrow readable (separate small masters).
- **macOS:** the standard icon template (body 824 × 824 inside the 1024 canvas, corner radius about 185); `.icns` or asset catalog sizes 16 to 512 at 1x and 2x.

---

## 9. Messages (Toasts and Hints)

All messages use the component in 4.10 and the placement in 5.8. One at a time.

| ID | When | Type | Text | Action | Auto-dismiss |
|---|---|---|---|---|---|
| M01 | First Drawing session with freezing on | Info | The screen is frozen while you draw. Click the eye to use your apps again. You can turn this off in Settings > Drawing. | **Got it**, **Turn off freeze** | 10 s, never again once dismissed |
| M02 | Screenshot saved | Success | Saved screenshot to Pictures/Drona. | **Show in folder** (Windows) / **Show in Finder** (macOS) | 4 s |
| M03 | Screenshot failed | Error | Couldn't save the screenshot: {reason}. | none | 8 s |
| M04 | Capture failed when drawing starts | Info | Couldn't freeze this display. Drawing still works. | none | 6 s |
| M05 | Screen Recording permission declined (macOS) | Info | Screen Recording is off. You can still draw, but the screen won't freeze and screenshots are unavailable. | **Open System Settings** | 8 s |
| M06 | Settings file was damaged | Info | Your settings file was damaged. Drona Annotator started with defaults and kept a copy as settings.json.bak. | none | 8 s |
| M07 | A shortcut could not be registered at startup | Error | Another app is using {combo}. Pick a different shortcut in Settings > Shortcuts. | **Open Settings** | 8 s |
| M08 | Shortcuts reset | Success | Shortcuts reset to defaults. | none | 4 s |
| M09 | Diagnostics saved | Success | Diagnostics saved. | **Show in folder** / **Show in Finder** | 4 s |
| M10 | Screenshot copied | Success | Screenshot copied to the clipboard. | none | 4 s |
| M11 | Copy failed | Error | Couldn't copy the screenshot: {reason}. | none | 8 s |
| M12 | Launch at login could not be changed (shown inline in Settings, not as a toast) | Error | Couldn't change Launch at login: {reason}. | **Open startup settings** | stays until the page closes |
| M13 | Per-display undo setting changed | Info | Undo history was reset because you changed this setting. | none | 6 s |
| M14 | Live background unavailable | Info | Live background isn't available on this display. Drawing still works. (Followed by "Using the frozen screen instead." when freezing is on.) | none | 6 s |
| M15 | Whiteboard closed because its display was removed | Info | The whiteboard closed because its display was disconnected. Your marks will return with the display. | none | 6 s |

---

## 10. UI Copy (All Strings)

Sentence case. `{curly}` marks values filled in at run time. Where Windows and macOS differ, both are shown.

### 10.1 Toolbar
See the tooltip table in 5.6. Accessible names are in the icon table in 3.9.

### 10.2 Tray and status menu
Quick Annotate · Show toolbar · Settings… · About Drona Annotator · Quit Drona Annotator. Tooltip: "Drona Annotator" and "Drona Annotator: drawing".

### 10.3 Settings: navigation, titles, descriptions

| Area | Title | Description |
|---|---|---|
| Nav labels | General · Shortcuts · Appearance · Layout · Drawing · About | |
| General | General | Startup behavior. |
| Shortcuts | Shortcuts | Click a shortcut, then press the new keys. Shortcuts that edit only work while you are drawing. |
| Appearance | Appearance | Choose how the toolbar and dialogs look. Annotation colors never change. |
| Layout | Layout | Choose how the toolbar is arranged. |
| Drawing | Drawing | Options that apply while you draw. |
| About | About | |

### 10.4 Shortcuts section

| Item | Text |
|---|---|
| Group labels | Tools · Colors · Editing · Mode · Layout and background |
| Action names | Arrow · Rectangle · Ellipse · Pen · Text · Select (when enabled) · Color 1: Red · Color 2: Orange · Color 3: Yellow · Color 4: Green · Color 5: Cyan · Color 6: Blue · Color 7: Purple · Color 8: White · Undo · Redo · Clear all · Delete shape (when enabled) · Quick Annotate · Toggle click-through · Exit drawing · Toggle layout · Toggle frozen background · Refresh background |
| Scope tags | Always · While drawing |
| Empty field | Not set |
| Recording | Press the keys… |
| Duplicate | {combo} is already used by {action}. |
| Duplicate buttons | Swap · Cancel |
| Reserved | {combo} is reserved by {Windows or macOS} and can't be used. |
| Refused by the OS | Another app is using {combo}. Your previous shortcut is still active. |
| Reset button | Reset to defaults |
| Clear button (accessible name) | Clear shortcut |

### 10.5 General, Appearance, Layout, Drawing

| Item | Text |
|---|---|
| Cards | System · Light · Dark |
| Appearance caption | System follows your device's light or dark setting. |
| Cards | Horizontal · Vertical |
| Layout caption | You can also switch with {shortcut} while drawing. (Hidden if the shortcut is not set.) |
| Switch label | Freeze background while drawing |
| Switch description | While you draw, the screen behind your marks is captured and held still, so videos do not go black. Turn this off to keep live content moving; some videos may turn black. |
| Note | Only active while you are drawing. Click Done (the eye) to use your apps again. |
| Note when Live background is on | Live background is on, so the screen will not be frozen. |
| Switch label and description (Live) | Live background (no freeze) · Keep the screen behind your marks moving while you draw, without videos going black. Uses more processor and graphics power, and on a Mac macOS may show a recording indicator. |
| Switch label and description (Select) | Allow selecting and moving shapes · Adds a Select tool. Click a shape to select it, drag to move it, press Delete to remove it. |
| Switch label and description (Undo) | Undo each display separately · Undo, Redo and Clear all then affect only the display your pointer is on. Changing this resets the undo history. |
| General switch label and description | Launch at login · Start Drona Annotator quietly when you sign in. Only its icon appears; nothing opens. |
| General notes | Turned off in {Windows Startup settings / System Settings > Login Items}. Turn it on there to use this option. · Approve Drona Annotator in System Settings > General > Login Items. · Launch at login isn't available here: {reason}. |
| General buttons | Open startup settings (Windows) · Open Login Items (macOS) |

### 10.6 About and diagnostics

| Item | Text |
|---|---|
| Name | Drona Annotator |
| Version line | Version {version} (build {build}) |
| Copyright | © {year} {holder} |
| Privacy line | Drona Annotator works offline and collects no data. |
| Buttons | Open-source notices · Export diagnostics… |
| Diagnostics title | Export diagnostics |
| Diagnostics body | This file helps us understand a problem. It contains the app version, your operating system, your display layout and recent app events. It does not contain screen content, text you typed, window titles or file paths. Nothing is sent anywhere; you choose whether to share it. |
| Preview label | What will be included |
| Diagnostics buttons | Cancel · Export… |
| Save dialog file name | Drona_diagnostics_{yyyyMMdd_HHmm}.txt |

### 10.7 System dialogs
Texts for the tray hint, the Screen Recording dialogs and the first-use hint are in 8.4, 8.5 and section 9.

### 10.8 OS-specific wording

| Concept | Windows | macOS |
|---|---|---|
| Modifier keys in tooltips and keycaps | Ctrl, Shift, Alt (text keycaps) | ⌃ ⇧ ⌥ ⌘ (symbols); `Cmd` is stored as `Cmd` in the settings file |
| File manager | Show in folder | Show in Finder |
| System settings | n/a | Open System Settings |
| Where the icon lives | Taskbar (hidden icons) | Menu bar |
| Settings window title | Drona Annotator Settings | Settings |

### 10.9 Color picker, display chooser, selection

| Item | Text |
|---|---|
| Custom color cell | Custom color · Custom color {hex} |
| Picker labels | Saturation and brightness · Hue · Hex color · Done |
| Picker readouts (screen reader) | Saturation {n} percent, brightness {n} percent · Hue {n} degrees |
| Hex field placeholder and error | #RRGGBB · Enter a color like #E5484D |
| Chooser title (accessible name) | Choose a display for the whiteboard |
| Chooser captions | Primary · Toolbar is here · Open |
| Chooser close row | Close whiteboard |
| Whiteboard tooltips | Whiteboard · Whiteboard: open on {display} |
| Delete chip | Delete shape |
| Select tool | Select |
| Copy screenshot | Copy screenshot |

---

## 11. Accessibility

### 11.1 Contrast (WCAG 2.2)
Text needs 4.5:1; icons, borders and other UI parts need 3:1. The toolbar is translucent, so every pair is checked on the **worst backdrop** (the surface blended over pure white and over pure black; the lower value is shown).

| Pair | Windows (alpha 0.92) | macOS (alpha 0.80) | Requirement |
|---|---|---|---|
| Dark: `ink.primary` on `surface.glass` | 12.5 | 8.3 | 4.5 |
| Dark: `ink.secondary` on `surface.glass` | 7.4 | 4.9 | 4.5 |
| Dark: `accent` fill against `surface.glass` | 7.1 | 4.7 | 3 |
| Dark: `focus.ring` against `surface.glass` | 6.0 | 4.0 | 3 |
| Light: `ink.primary` on `surface.glass` | 12.9 | 9.7 | 4.5 |
| Light: `ink.secondary` on `surface.glass` | 6.1 | 4.6 | 4.5 |
| Light: `accent.border` against `surface.glass` | 4.6 | 3.5 | 3 |
| Light: `focus.ring` against `surface.glass` | 5.2 | 3.9 | 3 |
| Light: `accent` fill against `surface.glass` | 1.9 | 1.9 | (fails alone; the 1 px `accent.border` carries it) |

| Pair (dialogs, opaque surfaces) | Dark | Light | Requirement |
|---|---|---|---|
| `ink.primary` on `surface.dialog` | 14.3 | 15.8 | 4.5 |
| `ink.secondary` on `surface.dialog` | 8.5 | 7.5 | 4.5 |
| `ink.secondary` on `surface.raised` | 7.6 | 6.8 | 4.5 |
| `accent.text` on `surface.dialog` | 8.2 | 5.7 | 4.5 |
| `status.danger` on `surface.dialog` | 6.0 | 6.3 | 4.5 |
| `status.success` on `surface.dialog` | 7.5 | 5.5 | 4.5 |
| `focus.ring` against `surface.dialog` | 6.9 | 6.4 | 3 |
| `ink.onAccent` on `accent` | 9.1 | 8.1 | 4.5 |
| Swatch outline against the toolbar | 3.4 to 4.2 | 3.7 | 3 |

### 11.2 Not color alone
- **Active tool:** amber fill **and** a dark icon (and a 1 px border in the light theme).
- **Freeze on:** amber fill on the snowflake; the tooltip says "on" or "off".
- **Click-through:** the eye icon changes between `visibility` and `visibility_off`, and the toolbar dims.
- **Selected swatch:** ring **and** check mark.
- **Errors:** an icon and text, not only red.
- **Selected shape:** a dashed two-tone outline **and** the delete chip, not color alone.
- **Whiteboard open:** the amber active button **and** the tooltip text ("open on {display}") **and** the board itself.
- **Custom color:** ring and check mark when selected; the rainbow ring marks the cell as editable; an invalid hex shows an icon and text.
- **Live background on:** the snowflake is disabled and its tooltip says why.

### 11.3 Targets, focus, keyboard
- Every pointer target is at least **32 × 32 px** (the collapsed dot's hit area is 32 × 32 too).
- Focus ring: 2 px, 2 px outside the control, `focus.ring`, never removed.
- The toolbar's Tab order is in 5.7; groups use arrow keys. Dialogs follow normal OS tab order. Esc closes a dialog unless a shortcut is being recorded (then it cancels the recording).
- Sliders support keyboard control as in 4.6.

### 11.4 Screen readers
Every control has an accessible name (3.9), a role (button, toggle button, slider, radio, switch) and, where relevant, a state (selected, checked, on, off). Sliders expose value and range ("Weight, 4, from 1 to 20"). Messages are announced when they appear (a live region on Windows, an accessibility announcement on macOS). The overlay itself is not accessible content (it is the user's screen); the cursor chip is hidden from assistive technology.

### 11.5 System settings the app follows
| Setting | Windows | macOS | Behavior |
|---|---|---|---|
| Light or dark | Apps theme | Appearance | Used when Appearance is System |
| Reduce motion | Animation effects off | Reduce motion | See 3.8 |
| Reduce transparency | Transparency effects off | Reduce transparency | `surface.glassSolid`, alpha 1, no blur |
| High contrast | High contrast themes | Increase contrast | See 3.4 |
| Text size | n/a (fixed sizes) | n/a | Sizes are fixed in v1 |

### 11.6 Gap and proposal
A keyboard-only or screen-reader user cannot easily move focus to the toolbar, because it is a non-activating, always-on-top window that is not in the window switcher. See Proposal P4.

---

## 12. Platform Notes and Token Mapping

### 12.1 Naming map

| Token | WPF resource key | Swift |
|---|---|---|
| `color.surface.glass` | `Color.Surface.Glass` (and brush `Brush.Surface.Glass`) | `Tokens.Color.surfaceGlass` (a dynamic `NSColor`) |
| `color.ink.primary` | `Color.Ink.Primary` | `Tokens.Color.inkPrimary` |
| `type.body` | `Type.Body` (FontFamily, FontSize, FontWeight) | `Tokens.Type.body` (a `Font`) |
| `radius.pill` | `Radius.Pill` (`CornerRadius`) | `Tokens.Radius.pill` (`CGFloat`) |
| `sizes.toolbar.height` | `Size.Toolbar.Height` | `Tokens.Size.Toolbar.height` |
| `motion.fast` | `Motion.Fast` (`Duration`) | `Tokens.Motion.fast` (`TimeInterval`) |

`shared/tools/gen-tokens-xaml.py` writes `Tokens.Light.xaml` and `Tokens.Dark.xaml`; `gen-tokens-swift.py` writes `Tokens.swift` (colors resolve by appearance). CI regenerates both and fails on any difference.

### 12.2 Windows (WPF)
- **Custom-templated controls (all follow the tokens):** Button, ToggleButton, Slider, RadioButton and choice cards, CheckBox if used, TextBox, ScrollBar, ContextMenu and MenuItem (tray menu), ToolTip, the nav list (ListBox).
- **Dialog windows:** standard OS title bar; set the **dark title bar** to match the theme (`DWMWA_USE_IMMERSIVE_DARK_MODE`); on Windows 11 ask for rounded corners (`DWMWA_WINDOW_CORNER_PREFERENCE`).
- **Toolbar window:** `AllowsTransparency`, borderless, rounded clip of 28; shadow only if the spike shows it is cheap and does not catch clicks.
- **Fonts:** embedded and referenced by pack URI; fallback stack in 3.5.
- **DPI:** all sizes are DIP; icons are vector geometry, so they stay sharp at any scale.
- **Tray:** `H.NotifyIcon.Wpf` (or WinForms `NotifyIcon`) with the two glyph asset sets.

### 12.3 macOS (Swift)
- **Native controls** (SwiftUI): Toggle (switch style), Picker or custom cards for Appearance and Layout, Button styles, TextField; tint with the accent (`Tokens.Color.accent`). Menus and the status menu are native.
- **Toolbar panel:** `NSPanel`, non-activating, `hasShadow = true`, content in an `NSVisualEffectView` (material `hudWindow`) plus the 0.80 glass tint, corner radius 28 through a layer mask.
- **Settings window:** titled, closable, resizable down to 560 × 420; traffic lights in the standard place; content in `surface.dialog`.
- **Appearance:** `NSApp.appearance = nil / .aqua / .darkAqua`.
- **Fonts:** registered at launch; fallback to the system font.
- **Retina:** icons are vector (PDF) so they stay sharp; the status icon is a template PDF.

### 12.4 Where the two apps look different on purpose
Window frames and corner radii of dialogs (OS), the tray menu (custom on Windows, native on macOS), switches and system pickers, scrollbars, modifier-key glyphs, and the glass blur (macOS only). Everything inside the toolbar and the marks look the same.

---

## 13. Default State of a New Install

| Item | Value |
|---|---|
| Mode | Background (tray or status icon only) |
| Tool | Arrow |
| Color | Red (`#E5484D`) |
| Weight | 4 px |
| Font size | 24 px |
| Opacity | 100% |
| Toolbar layout | Horizontal |
| Toolbar position | x 24, y 90 on the primary display |
| Theme | System |
| Freeze background while drawing | **On** (PO decision) |
| Shortcuts | The defaults in Spec 3.6 (Quick Annotate unassigned) |
| Custom color | Not set (the cell shows the rainbow ring) |
| Launch at login | Off (read from the OS) |
| Allow selecting and moving shapes | Off |
| Undo each display separately | Off |
| Live background (no freeze) | Off |
| Whiteboard | None open (never saved) |
| First-use hints | Not yet shown (freeze hint; Windows 11 tray hint) |

---

## 14. Proposals Needing Product-Owner Decisions

None of these are in the behavior contract. Each would add or change a rule in Spec 3 (and a rule ID in 3.14), so each costs work in **both** apps.

| ID | Proposal | Why | Cost |
|---|---|---|---|
| P1 | **Make white marks visible on white pages.** Draw the White swatch (and optionally all text) with a 1 px halo of `rgba(20,22,28,0.55)`. Alternative: replace White with Black | White is invisible on white slides, documents and the whiteboard | Small rendering change in both apps; one new rule |
| P2 | **Cue for Quick Drawing:** a 2 px amber frame around the display edge for 1.5 s when it starts | With no toolbar, the user may not realize the screen now captures clicks | Small |
| P3 | **Refresh button** beside the snowflake (shown only while freezing is on) | "Refresh background" has no default shortcut, so it is hard to find | Adds 34 px to the toolbar width |
| P4 | **"Focus toolbar" action** (unassigned by default) that makes the toolbar the key window | Keyboard and screen-reader users cannot reach the toolbar today | Small, but touches window activation |
| P5 | **Always-scope shortcuts must include a modifier key** (reject plain letters for Quick Annotate and the click-through toggle) | A plain letter registered globally would block typing it in every app | One validation rule |
| P6 | **Quit confirmation when marks exist** ("Your marks will be lost.") | Marks are not saved between sessions | Small dialog |

---

## 15. Assets and Deliverables Checklist

| Asset | Location | Notes |
|---|---|---|
| `tokens.json` | `shared/design/tokens.json` | Appendix A; generators read it |
| Icon SVGs (one per icon in 3.9) | `shared/design/icons/*.svg` | Material Symbols Rounded, weight 400, 20 px optical size; names as in the icon table |
| Tray glyph assets | `windows/src/Drona.Wpf/Assets/Tray/` and `macos/DronaAnnotator/Resources/` | Windows: 4 sizes x 2 themes x 2 states; macOS: template PDF idle and active |
| App icon | `windows/.../Assets/app.ico`, `macos/.../Assets.xcassets/AppIcon` | From Appendix B |
| Fonts + license files | `windows/.../Assets/Fonts/`, `macos/.../Resources/Fonts/` | Space Grotesk 400/500/600, IBM Plex Mono 400/500 (OFL texts included in the notices) |
| New icon SVGs (Scenarios 29 to 35) | `shared/design/icons/` | `arrow_selector_tool`, `content_copy`, `edit_square`, `tune`; check the names exist (3.9) |
| Generated token files | `Tokens.Light.xaml`, `Tokens.Dark.xaml`, `Tokens.swift` | Committed; CI re-generates and diffs |
| This document | `docs/DESIGN.md` | Update with every visual change |

---

## 16. Appendices

### Appendix A: `tokens.json`

```json
{
  "version": "0.1",
  "notes": "Colors are '#RRGGBB' or 'rgba(r,g,b,a)'. Sizes are DIP (Windows) or points (macOS). Source of truth: DRONA_ANNOTATOR_DESIGN.md.",
  "colors": {
    "dark": {
      "surface.glass": "#14161C",
      "surface.glassSolid": "#1B1E27",
      "surface.dialog": "#1B1E27",
      "surface.raised": "#232733",
      "surface.sunken": "#14161C",
      "border.glass": "rgba(255,255,255,0.12)",
      "border.default": "rgba(255,255,255,0.10)",
      "border.strong": "rgba(255,255,255,0.22)",
      "divider": "rgba(255,255,255,0.14)",
      "ink.primary": "#ECEEF3",
      "ink.secondary": "#B4B9C6",
      "ink.disabled": "rgba(236,238,243,0.38)",
      "ink.onAccent": "#1A1300",
      "accent": "#F5A524",
      "accent.hover": "#FFB84D",
      "accent.pressed": "#D98E04",
      "accent.soft": "rgba(245,165,36,0.18)",
      "accent.border": "#F5A524",
      "accent.text": "#F5A524",
      "hover": "rgba(255,255,255,0.08)",
      "pressed": "rgba(255,255,255,0.14)",
      "focus.ring": "#6EA8FE",
      "status.danger": "#FF6B6B",
      "status.dangerSoft": "rgba(255,107,107,0.16)",
      "status.success": "#4CC38A",
      "status.info": "#6EA8FE",
      "slider.track": "rgba(255,255,255,0.18)",
      "slider.thumb": "#FFFFFF",
      "slider.thumbBorder": "rgba(0,0,0,0.25)",
      "swatch.border": "rgba(255,255,255,0.45)",
      "shadow": "rgba(0,0,0,0.45)"
    },
    "light": {
      "surface.glass": "#FAF7F2",
      "surface.glassSolid": "#FCFAF6",
      "surface.dialog": "#FCFAF6",
      "surface.raised": "#F3EFE8",
      "surface.sunken": "#EFEAE1",
      "border.glass": "rgba(28,31,38,0.12)",
      "border.default": "rgba(28,31,38,0.12)",
      "border.strong": "rgba(28,31,38,0.28)",
      "divider": "rgba(28,31,38,0.14)",
      "ink.primary": "#1C1F26",
      "ink.secondary": "#4B5262",
      "ink.disabled": "rgba(28,31,38,0.38)",
      "ink.onAccent": "#1C1F26",
      "accent": "#F5A524",
      "accent.hover": "#E89A12",
      "accent.pressed": "#D98E04",
      "accent.soft": "rgba(245,165,36,0.22)",
      "accent.border": "#8A5A00",
      "accent.text": "#8A5A00",
      "hover": "rgba(28,31,38,0.06)",
      "pressed": "rgba(28,31,38,0.12)",
      "focus.ring": "#1D4ED8",
      "status.danger": "#B42318",
      "status.dangerSoft": "rgba(180,35,24,0.10)",
      "status.success": "#067647",
      "status.info": "#1D4ED8",
      "slider.track": "rgba(28,31,38,0.16)",
      "slider.thumb": "#FFFFFF",
      "slider.thumbBorder": "rgba(28,31,38,0.35)",
      "swatch.border": "rgba(28,31,38,0.55)",
      "shadow": "rgba(0,0,0,0.20)"
    }
  },
  "swatches": [
    { "name": "Red",    "hex": "#E5484D", "checkInk": "#1A1300", "defaultKey": "1" },
    { "name": "Orange", "hex": "#F76B15", "checkInk": "#1A1300", "defaultKey": "2" },
    { "name": "Yellow", "hex": "#F5D90A", "checkInk": "#1A1300", "defaultKey": "3" },
    { "name": "Green",  "hex": "#30A46C", "checkInk": "#1A1300", "defaultKey": "4" },
    { "name": "Cyan",   "hex": "#00A2C7", "checkInk": "#1A1300", "defaultKey": null },
    { "name": "Blue",   "hex": "#3E63DD", "checkInk": "#FFFFFF", "defaultKey": null },
    { "name": "Purple", "hex": "#8E4EC6", "checkInk": "#FFFFFF", "defaultKey": null },
    { "name": "White",  "hex": "#FFFFFF", "checkInk": "#1A1300", "defaultKey": null }
  ],
  "fixed": {
    "board.background": "#FFFFFF",
    "selection.halo": "rgba(20,22,28,0.55)",
    "checkInk.dark": "#1A1300",
    "checkInk.light": "#FFFFFF",
    "checkInkRule": "higher WCAG contrast ratio of the two inks; ties go to dark",
    "customColor.placeholderRing": 3
  },
  "surfaceAlpha": { "windows": 0.92, "macos": 0.80, "solid": 1.0 },
  "typography": {
    "families": {
      "ui": { "name": "Space Grotesk", "weights": [400, 500, 600],
              "fallbackWindows": ["Segoe UI Variable Text", "Segoe UI", "sans-serif"],
              "fallbackMacos": ["system-ui", "sans-serif"] },
      "mono": { "name": "IBM Plex Mono", "weights": [400, 500],
                "fallbackWindows": ["Cascadia Mono", "Consolas", "monospace"],
                "fallbackMacos": ["SF Mono", "Menlo", "monospace"] }
    },
    "scale": {
      "caption":    { "size": 11, "line": 16, "weight": 400, "family": "ui" },
      "label":      { "size": 12, "line": 16, "weight": 500, "family": "ui" },
      "body":       { "size": 13, "line": 20, "weight": 400, "family": "ui" },
      "bodyStrong": { "size": 13, "line": 20, "weight": 600, "family": "ui" },
      "button":     { "size": 13, "line": 20, "weight": 500, "family": "ui" },
      "title":      { "size": 16, "line": 24, "weight": 600, "family": "ui" },
      "heading":    { "size": 20, "line": 28, "weight": 600, "family": "ui" },
      "readout":    { "size": 12, "line": 16, "weight": 500, "family": "mono" },
      "keycap":     { "size": 11, "line": 16, "weight": 500, "family": "mono" },
      "chip":       { "size": 12, "line": 20, "weight": 500, "family": "mono" },
      "version":    { "size": 12, "line": 16, "weight": 400, "family": "mono" },
      "diag":       { "size": 12, "line": 18, "weight": 400, "family": "mono" },
      "mark":       { "sizeMin": 14, "sizeMax": 72, "lineFactor": 1.2, "weight": 500, "family": "ui" }
    }
  },
  "spacing": [2, 4, 6, 8, 10, 12, 16, 20, 24, 32],
  "radius": { "xs": 4, "s": 6, "m": 8, "l": 10, "xl": 12, "2xl": 14, "3xl": 22, "pill": 28, "full": 999 },
  "border": { "hairline": 1, "selected": 2, "focus": 2, "highContrast": 2 },
  "elevation": {
    "e1": { "y": 2, "blur": 8,  "alphaDark": 0.30, "alphaLight": 0.14 },
    "e2": { "y": 8, "blur": 24, "alphaDark": 0.45, "alphaLight": 0.20 }
  },
  "motion": {
    "durationMs": { "instant": 0, "fast": 100, "base": 150, "slow": 200, "hint": 250 },
    "easing": { "standard": [0.2, 0, 0, 1], "decelerate": [0, 0, 0.2, 1], "accelerate": [0.4, 0, 1, 1] },
    "timersMs": { "tooltipDelay": 500, "collapseIdle": 4000, "toastSuccess": 4000, "toastInfo": 6000, "toastError": 8000, "firstUseHint": 10000, "hotplugDebounce": 300 },
    "dimOpacity": 0.60
  },
  "sizes": {
    "iconButton": 32, "icon": 20, "swatchCell": [24, 32], "swatchCircle": 20, "swatchRingOuter": 24,
    "dragHandle": [24, 32], "divider": { "length": 24, "margin": 8, "thickness": 1 }, "groupGap": 2,
    "toolbar": { "height": 48, "paddingX": 10, "paddingY": 8, "radius": 28, "width": 881, "widthWithSelect": 915, "verticalWidth": 48, "verticalHeight": 881, "verticalHeightWithSelect": 915, "compactWidth": 82, "compactHeight": 581 },
    "panel": { "height": 44, "paddingX": 12, "paddingY": 8, "radius": 22, "width": 585, "verticalWidth": 56, "verticalHeight": 365, "gap": 8 },
    "slider": { "length": 160, "verticalLength": 120, "track": 4, "thumb": 16, "thumbHover": 18, "hitArea": 32, "labelWidth": 52, "readoutWidth": 44 },
    "collapsedDot": { "diameter": 24, "hitArea": 32, "alpha": 0.85 },
    "cursorChip": { "height": 20, "minWidth": 20, "radius": 6, "paddingX": 6, "offset": 6 },
    "tooltip": { "height": 28, "paddingX": 10, "paddingY": 6, "radius": 6, "maxWidth": 280 },
    "keycap": { "height": 20, "paddingX": 6, "radius": 4 },
    "toast": { "minHeight": 40, "paddingX": 14, "paddingY": 10, "radius": 14, "maxWidth": 440, "icon": 20 },
    "button": { "height": 32, "paddingX": 14, "radius": 8 },
    "textField": { "height": 32, "paddingX": 10, "radius": 8 },
    "switch": { "width": 36, "height": 20, "thumb": 16 },
    "colorPicker": { "width": 240, "padding": 12, "radius": 14, "squareWidth": 216, "squareHeight": 140, "hueHeight": 16, "hexWidth": 96, "thumb": 14 },
    "displayChooser": { "minWidth": 240, "rowHeight": 36, "radius": 14, "padding": 4 },
    "selection": { "outlineOffset": 6, "dash": [4, 3], "chip": 32, "chipOffset": 4 },
    "card": { "themeWidth": 128, "themeHeight": 92, "layoutWidth": 168, "layoutHeight": 104, "radius": 12 },
    "settingsWindow": { "width": 640, "height": 480, "minWidth": 560, "minHeight": 420, "navWidth": 176, "padding": 24, "navItemHeight": 36 },
    "shortcutRow": { "height": 40, "scopeWidth": 96, "fieldWidth": 168 },
    "smallDialogWidth": 440,
    "diagnosticsDialog": { "width": 520, "height": 440, "previewHeight": 240 },
    "defaultToolbarPosition": { "x": 24, "y": 90 }
  },
  "icons": {
    "set": "Material Symbols Rounded", "weight": 400, "grade": 0, "fill": 0, "opticalSize": 20,
    "names": {
      "dragHandle": "drag_indicator", "arrow": "north_east", "rectangle": "rectangle", "ellipse": "circle",
      "pen": "gesture", "text": "title", "undo": "undo", "redo": "redo", "clearAll": "delete",
      "screenshot": "photo_camera", "clickThroughDrawing": "visibility", "clickThroughActive": "visibility_off",
      "freeze": "ac_unit", "settings": "settings", "hideToolbar": "remove", "quit": "close",
      "info": "info", "success": "check_circle", "error": "error", "close": "close", "check": "check",
      "navShortcuts": "keyboard", "navAppearance": "palette", "navLayout": "view_sidebar", "navDrawing": "brush", "navAbout": "info",
      "clearShortcut": "backspace",
      "select": "arrow_selector_tool", "copyScreenshot": "content_copy", "whiteboard": "edit_square",
      "customColor": "add", "deleteShape": "delete", "navGeneral": "tune"
    }
  }
}
```

### Appendix B: App icon and tray glyph (SVG)

**App icon** (1024 canvas; Windows full-bleed, macOS inside the 824 body):

```svg
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 1024">
  <rect width="1024" height="1024" rx="230" fill="#14161C"/>
  <circle cx="620" cy="404" r="250" fill="none" stroke="#E5484D" stroke-width="44"/>
  <line x1="290" y1="734" x2="566" y2="458" stroke="#F5A524" stroke-width="72" stroke-linecap="round"/>
  <polygon points="700,324 650.5,543.2 480.8,373.5" fill="#F5A524" stroke="#F5A524" stroke-width="20" stroke-linejoin="round"/>
</svg>
```

**Tray / status glyph** (16 canvas, monochrome; use `currentColor`; the amber dot only on Windows in the Drawing state):

```svg
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round">
  <path d="M3 13 L10.2 5.8"/>
  <path d="M5.8 4.2 H11.8 V10.2"/>
</svg>
<!-- Windows Drawing state adds: <circle cx="12.5" cy="12.5" r="2.5" fill="#F5A524" stroke="none"/> -->
```

---

*End of document.*
