import AppKit
import DronaCore
import SwiftUI

@MainActor
struct ToolbarView: View {
    @Bindable var model: ToolbarViewModel

    var body: some View {
        VStack(alignment: .leading, spacing: 4) {
            Group {
                if model.isCollapsed {
                    Button { model.pointerActivity() } label: {
                        Circle()
                            .fill(Color(nsColor: Tokens.color("accent")).opacity(0.85))
                            .frame(width: 24, height: 24)
                            .frame(width: 32, height: 32)
                    }
                    .buttonStyle(.plain)
                    .accessibilityLabel("Expand toolbar")
                    .help("Move the pointer over the dot to expand the toolbar")
                } else if model.layout == .horizontal {
                    VStack(alignment: .leading, spacing: 8) {
                        toolbar
                        settingsPanel
                    }
                } else {
                    HStack(alignment: .top, spacing: 8) {
                        if model.panelOnLeft { settingsPanel }
                        toolbar
                        if !model.panelOnLeft { settingsPanel }
                    }
                }
            }
            if !model.isCollapsed && !model.exportMessage.isEmpty {
                Text(model.exportMessage)
                    .font(.caption)
                    .padding(6)
                    .frame(maxWidth: 450, alignment: .leading)
                    .background(Color(nsColor: Tokens.color("surface.glass")), in: RoundedRectangle(cornerRadius: 6))
                    .accessibilityLabel(model.exportMessage)
            }
        }
        .opacity(model.isCollapsed || !model.isDimmed ? 1 : 0.6)
        .foregroundStyle(Color(nsColor: Tokens.color("ink.primary")))
    }

    private var settingsPanel: some View {
        let vertical = model.layout == .vertical
        let layout = vertical ? AnyLayout(VStackLayout(spacing: 8)) : AnyLayout(HStackLayout(spacing: 16))
        return layout {
            DialSlider(label: model.sizeLabel,
                       value: Binding(get: { model.sizeValue }, set: { model.setSize($0) }),
                       range: model.sizeRange, suffix: "", vertical: vertical)
            Divider().frame(width: vertical ? 32 : 1, height: vertical ? 1 : 24)
            DialSlider(label: "Opacity",
                       value: Binding(get: { model.opacity * 100 }, set: { model.setOpacity($0 / 100) }),
                       range: 10...100, suffix: "%", vertical: vertical)
        }
        .padding(.horizontal, vertical ? 6 : 12)
        .padding(.vertical, 8)
        .background(Color(nsColor: Tokens.color("surface.glass")).opacity(0.8), in: Capsule())
        .background(.regularMaterial, in: Capsule())
        .overlay(Capsule().strokeBorder(Color(nsColor: Tokens.color("border.glass")), lineWidth: 1))
    }

    private var toolbar: some View {
        let vertical = model.layout == .vertical
        let layout = vertical ? AnyLayout(VStackLayout(spacing: 4)) : AnyLayout(HStackLayout(spacing: 4))
        return layout {
            WindowDragHandle()
                .frame(width: 24, height: 32)
                .rotationEffect(.degrees(vertical ? 90 : 0))
                .frame(width: vertical ? 32 : 24, height: vertical ? 24 : 32)
                .accessibilityLabel("Move toolbar")
                .help("Drag to move toolbar")
            toolButton(.arrow, "Arrow", "arrow.up.right", .toolArrow)
            toolButton(.rectangle, "Rectangle", "rectangle", .toolRectangle)
            toolButton(.ellipse, "Ellipse", "circle", .toolEllipse)
            toolButton(.pen, "Pen", "pencil.tip", .toolPen)
            toolButton(.text, "Text", "textformat", .toolText)
            if model.eraserEnabled {
                EraserButton(selected: model.tool == .eraser, mode: model.eraserMode,
                             tooltip: model.tooltip("Eraser", action: .toolSelect),
                             select: { model.selectTool(.eraser) }, setMode: { model.setEraserMode($0) })
                    .frame(width: 32, height: 32)
            }
            Divider().frame(width: vertical ? 24 : 1, height: vertical ? 1 : 24)
            ForEach(Swatches.all.indices, id: \.self) { index in
                let swatch = Swatches.all[index]
                ColorSwatchButton(color: swatch, selected: model.colorIndex == index,
                                  tooltip: model.tooltip(swatch.name, action: colorAction(index)),
                                  select: { model.selectColor(index) },
                                  open: { model.onOpenColorDialog?(index) })
                .frame(width: vertical ? 32 : 24, height: vertical ? 24 : 32)
            }
            Divider().frame(width: vertical ? 24 : 1, height: vertical ? 1 : 24)
            actionButton("Undo", "arrow.uturn.backward", .undo, disabled: !model.canUndo, action: model.undo)
            actionButton("Redo", "arrow.uturn.forward", .redo, disabled: !model.canRedo, action: model.redo)
            actionButton(model.clearLabel, "trash", .clearAll, disabled: !model.canClear, action: model.clear)
            if model.boardVisible {
                Button { model.onOpenBoardColorDialog?() } label: {
                    Circle()
                        .fill(Color(nsColor: NSColor(cgColor: ShapeLayerFactory.color(from: model.boardColor)) ?? .white))
                        .overlay(Circle().strokeBorder(.secondary, lineWidth: 1))
                        .frame(width: 20, height: 20)
                        .frame(width: 32, height: 32)
                }
                .buttonStyle(.plain)
                .accessibilityLabel("Board color")
                .help("Board color")
                actionButton("Add image", "photo.badge.plus", nil, action: model.addImage)
                Button { model.setImageEditing(!model.imageEditing) } label: {
                    Image(systemName: "arrow.up.left.and.arrow.down.right")
                        .frame(width: 32, height: 32)
                        .background(model.imageEditing ? Color(nsColor: Tokens.color("accent.soft")) : .clear,
                                    in: RoundedRectangle(cornerRadius: 6))
                }
                .buttonStyle(.plain)
                .accessibilityLabel("Move and resize images")
                .accessibilityValue(model.imageEditing ? "On" : "Off")
                .help("Move and resize images")
            }
            if model.onExportScreenshot == nil {
                unavailableButton("Save screenshot", "camera", nil)
            } else {
                actionButton("Save screenshot", "camera", nil, disabled: model.isExporting, action: model.saveScreenshot)
            }
            if model.onCopyScreenshot == nil {
                unavailableButton("Copy screenshot", "doc.on.doc", nil)
            } else {
                actionButton("Copy screenshot", "doc.on.doc", nil, disabled: model.isExporting, action: model.copyScreenshot)
            }
            actionButton(model.clickThrough ? "Resume drawing" : "Click through", model.clickThrough ? "eye.slash" : "eye",
                         .toggleClickThrough, action: model.toggleClickThrough)
            Button { model.toggleFrozen() } label: {
                Image(systemName: "snowflake")
                    .frame(width: 32, height: 32)
                    .background(model.frozen ? Color(nsColor: Tokens.color("accent.soft")) : .clear,
                                in: RoundedRectangle(cornerRadius: 6))
            }
            .buttonStyle(.plain)
            .disabled(model.liveBackground)
            .accessibilityLabel("Frozen background")
            .accessibilityValue(model.frozen ? "On" : "Off")
            .help(model.liveBackground ? "Live background is on" :
                model.tooltip(model.frozen ? "Turn frozen background off" : "Turn frozen background on",
                              action: .toggleFrozenBackground))
            if model.liveBackground {
                Button {} label: { Image(systemName: "arrow.clockwise").frame(width: 32, height: 32) }
                    .buttonStyle(.plain)
                    .disabled(true)
                    .accessibilityLabel("Refresh frozen background")
                    .help("Live background is on")
            } else {
                actionButton("Refresh frozen background", "arrow.clockwise", .refreshBackground,
                             disabled: !model.frozen || model.clickThrough, action: model.refreshFrozen)
            }
            actionButton("Settings", "gearshape", .openSettings, action: model.openSettings)
            actionButton("Hide toolbar", "minus", nil, action: model.hide)
            actionButton("Quit", "xmark", nil, action: model.quit)
        }
        .padding(.horizontal, vertical ? 8 : 10)
        .padding(.vertical, vertical ? 10 : 8)
        .background(Color(nsColor: Tokens.color("surface.glass")).opacity(0.8), in: Capsule())
        .background(.regularMaterial, in: Capsule())
        .overlay(Capsule().strokeBorder(Color(nsColor: Tokens.color("border.glass")), lineWidth: 1))
    }

    private func toolButton(_ tool: DrawingTool, _ label: String, _ symbol: String, _ action: AppAction) -> some View {
        Button { model.selectTool(tool) } label: {
            Image(systemName: symbol)
                .frame(width: 32, height: 32)
                .background(model.tool == tool ? Color(nsColor: Tokens.color("accent.soft")) : .clear,
                            in: RoundedRectangle(cornerRadius: 6))
        }
        .buttonStyle(.plain)
        .accessibilityLabel(label)
        .help(model.tooltip(label, action: action))
    }

    private func actionButton(_ label: String, _ symbol: String, _ shortcut: AppAction?,
                              disabled: Bool = false, action: @escaping () -> Void) -> some View {
        Button(action: action) {
            Image(systemName: symbol).frame(width: 32, height: 32)
        }
        .buttonStyle(.plain)
        .disabled(disabled)
        .accessibilityLabel(label)
        .help(model.tooltip(label, action: shortcut))
    }

    private func unavailableButton(_ label: String, _ symbol: String, _ shortcut: AppAction?) -> some View {
        Button {} label: { Image(systemName: symbol).frame(width: 32, height: 32) }
            .buttonStyle(.plain)
            .disabled(true)
            .accessibilityLabel(label)
            .help("\(model.tooltip(label, action: shortcut)) - not available yet")
    }

    private func colorAction(_ index: Int) -> AppAction {
        [.selectColor1, .selectColor2, .selectColor3, .selectColor4][index]
    }
}

struct EraserButton: NSViewRepresentable {
    let selected: Bool
    let mode: EraserMode
    let tooltip: String
    let select: () -> Void
    let setMode: (EraserMode) -> Void

    func makeNSView(context: Context) -> Button {
        let button = Button()
        button.isBordered = false
        button.image = NSImage(systemSymbolName: "eraser", accessibilityDescription: "Eraser")
        button.target = button
        button.action = #selector(Button.selectTool)
        button.setAccessibilityLabel("Eraser")
        return button
    }

    func updateNSView(_ button: Button, context: Context) {
        button.select = select
        button.setMode = setMode
        button.mode = mode
        button.toolTip = tooltip
        button.setAccessibilityValue(selected ? "Selected" : "Not selected")
        button.contentTintColor = selected ? Tokens.color("accent") : Tokens.color("ink.primary")
    }

    final class Button: NSButton {
        var select: (() -> Void)?
        var setMode: ((EraserMode) -> Void)?
        var mode: EraserMode = .shape
        override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
        @objc func selectTool() { select?() }
        @objc private func chooseMode(_ sender: NSMenuItem) {
            setMode?(sender.tag == 0 ? .shape : .pixel)
        }
        override func rightMouseDown(with event: NSEvent) { showModeMenu(event) }
        override func mouseDown(with event: NSEvent) {
            if event.modifierFlags.contains(.control) { showModeMenu(event) }
            else { super.mouseDown(with: event) }
        }
        private func showModeMenu(_ event: NSEvent) {
            NSMenu.popUpContextMenu(makeModeMenu(), with: event, for: self)
        }
        func makeModeMenu() -> NSMenu {
            let menu = NSMenu()
            for (index, itemMode) in [EraserMode.shape, .pixel].enumerated() {
                let item = NSMenuItem(title: index == 0 ? "Erase by Shape" : "Erase by Pixel",
                                      action: #selector(chooseMode(_:)), keyEquivalent: "")
                item.target = self
                item.tag = index
                item.state = mode == itemMode ? .on : .off
                menu.addItem(item)
            }
            return menu
        }
    }
}

struct ColorSwatchButton: NSViewRepresentable {
    let color: SwatchColor
    let selected: Bool
    let tooltip: String
    let select: () -> Void
    let open: () -> Void

    func makeNSView(context: Context) -> SwatchButton {
        let button = SwatchButton()
        button.isBordered = false
        button.imagePosition = .imageOnly
        button.target = button
        button.action = #selector(SwatchButton.selectColor)
        return button
    }

    func updateNSView(_ button: SwatchButton, context: Context) {
        button.select = select
        button.open = open
        button.toolTip = tooltip
        button.setAccessibilityLabel(color.name)
        button.setAccessibilityValue(selected ? "Selected" : "Not selected")
        guard let fill = NSColor(cgColor: ShapeLayerFactory.color(from: color.hex)) else {
            preconditionFailure("Invalid swatch color")
        }
        button.image = NSImage(size: NSSize(width: 24, height: 24), flipped: false) { rect in
            fill.setFill()
            NSBezierPath(ovalIn: rect.insetBy(dx: 2, dy: 2)).fill()
            if selected {
                NSColor.labelColor.setStroke()
                let path = NSBezierPath(ovalIn: rect.insetBy(dx: 3, dy: 3))
                path.lineWidth = 2
                path.stroke()
            }
            return true
        }
    }

    final class SwatchButton: NSButton {
        var select: (() -> Void)?
        var open: (() -> Void)?
        override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
        override func mouseDown(with event: NSEvent) {}
        override func mouseUp(with event: NSEvent) {
            guard bounds.contains(convert(event.locationInWindow, from: nil)) else { return }
            if event.clickCount == 1 { select?() }
            if event.clickCount == 2 { open?() }
        }
        @objc func selectColor() { select?() }
    }
}

private struct WindowDragHandle: NSViewRepresentable {
    func makeNSView(context: Context) -> DragHandle { DragHandle() }
    func updateNSView(_ view: DragHandle, context: Context) {}

    final class DragHandle: NSView {
        override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
        override func mouseDown(with event: NSEvent) {
            (window as? ToolbarPanel)?.drag(with: event)
        }
        override func draw(_ dirtyRect: NSRect) {
            NSColor.secondaryLabelColor.setFill()
            for x in [8, 14] {
                for y in [10, 16, 22] {
                    NSBezierPath(ovalIn: NSRect(x: x, y: y, width: 3, height: 3)).fill()
                }
            }
        }
    }
}
