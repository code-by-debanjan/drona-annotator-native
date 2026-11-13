import AppKit
import SwiftUI

@MainActor
final class ToolbarPanel: NSPanel {
    init(model: ToolbarViewModel, screen: NSScreen?) {
        let host = FirstMouseHostingView(rootView: ToolbarView(model: model))
        let size = host.fittingSize
        let visible = screen?.visibleFrame ?? NSRect(x: 0, y: 0, width: size.width + 48, height: size.height + 90)
        let frame = NSRect(x: visible.minX + 24, y: visible.maxY - 90 - size.height,
                           width: size.width, height: size.height)
        super.init(contentRect: frame, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        isReleasedWhenClosed = false
        isOpaque = false
        backgroundColor = .clear
        hasShadow = true
        isFloatingPanel = true
        hidesOnDeactivate = false
        animationBehavior = .none
        level = NSWindow.Level(rawValue: NSWindow.Level.statusBar.rawValue + 2)
        collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary, .ignoresCycle]
        contentView = host
        ignoresMouseEvents = false
    }

    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }
}

private final class FirstMouseHostingView: NSHostingView<ToolbarView> {
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
}
