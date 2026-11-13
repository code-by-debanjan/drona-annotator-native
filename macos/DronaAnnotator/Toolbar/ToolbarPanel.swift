import AppKit
import Observation
import SwiftUI

@MainActor
final class ToolbarPanel: NSPanel {
    private let model: ToolbarViewModel
    private var barInset: CGFloat = 0

    init(model: ToolbarViewModel, screen: NSScreen?) {
        self.model = model
        let host = FirstMouseHostingView(rootView: ToolbarView(model: model))
        let size = host.fittingSize
        host.sizingOptions = []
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
        acceptsMouseMovedEvents = true
        observeSize()
    }

    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }

    private func observeSize() {
        withObservationTracking {
            _ = model.layout
            _ = model.isCollapsed
        } onChange: { [weak self] in
            Task { @MainActor [weak self] in
                self?.resizeToFit()
                self?.observeSize()
            }
        }
    }

    func resizeToFit() {
        let anchor = NSPoint(x: frame.minX + barInset, y: frame.maxY)
        let measuringView = NSHostingView(rootView: ToolbarView(model: model))
        let size = measuringView.fittingSize
        var newInset: CGFloat = 0
        if model.layout == .vertical && !model.isCollapsed {
            let screen = NSScreen.screens.first { $0.frame.contains(anchor) } ?? self.screen
            let panelWidth = max(0, size.width - 48)
            let shouldUseLeft = screen.map {
                anchor.x + size.width > $0.visibleFrame.maxX && anchor.x - panelWidth >= $0.visibleFrame.minX
            } ?? false
            model.panelOnLeft = shouldUseLeft
            if shouldUseLeft { newInset = panelWidth }
        } else {
            model.panelOnLeft = false
        }
        barInset = newInset
        setFrame(NSRect(x: anchor.x - newInset, y: anchor.y - size.height, width: size.width, height: size.height),
                 display: true)
    }
}

private final class FirstMouseHostingView: NSHostingView<ToolbarView> {
    private weak var model: ToolbarViewModel?
    private var pointerTracking: NSTrackingArea?

    required init(rootView: ToolbarView) {
        model = rootView.model
        super.init(rootView: rootView)
    }

    required init?(coder: NSCoder) {
        fatalError("FirstMouseHostingView requires a toolbar model")
    }

    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }

    override func updateTrackingAreas() {
        if let pointerTracking { removeTrackingArea(pointerTracking) }
        let area = NSTrackingArea(rect: .zero, options: [.activeAlways, .inVisibleRect, .mouseEnteredAndExited, .mouseMoved],
                                  owner: self, userInfo: nil)
        addTrackingArea(area)
        pointerTracking = area
        super.updateTrackingAreas()
    }

    override func mouseEntered(with event: NSEvent) {
        model?.pointerActivity()
        super.mouseEntered(with: event)
    }

    override func mouseMoved(with event: NSEvent) {
        model?.pointerActivity()
        super.mouseMoved(with: event)
    }

    override func mouseExited(with event: NSEvent) {
        model?.pointerExited()
        super.mouseExited(with: event)
    }
}
