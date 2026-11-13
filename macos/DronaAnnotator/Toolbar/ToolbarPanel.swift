import AppKit
import DronaCore
import Observation
import SwiftUI

@MainActor
final class ToolbarPanel: NSPanel {
    private let model: ToolbarViewModel
    private var barInset: CGFloat = 0
    private var dragging = false
    private var visibilityCheckPending = false
    private var forceRecoveryPending = false
    private var allowsKey = false
    private var previousApplication: NSRunningApplication?
    private var focusAttempt = UUID()
    var onDragEnded: (() -> Void)?
    var onKeyboardFocusChanged: ((Bool) -> Void)?

    init(model: ToolbarViewModel, screen: NSScreen?, placement: ToolbarSettings? = nil) {
        self.model = model
        let host = FirstMouseHostingView(rootView: ToolbarView(model: model))
        let size = host.fittingSize
        host.sizingOptions = []
        let visible = screen?.visibleFrame ?? NSRect(x: 0, y: 0, width: size.width + 48, height: size.height + 90)
        let frame = Self.restoredFrame(size: size, visible: visible, placement: placement ?? ToolbarSettings())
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

    override var canBecomeKey: Bool { allowsKey }
    override var canBecomeMain: Bool { false }
    var barAnchor: NSPoint { NSPoint(x: frame.minX + barInset, y: frame.maxY) }

    func beginKeyboardFocus() {
        guard !allowsKey else { return }
        let front = NSWorkspace.shared.frontmostApplication
        previousApplication = front?.processIdentifier == ProcessInfo.processInfo.processIdentifier ? nil : front
        allowsKey = true
        model.setKeyboardFocused(true)
        onKeyboardFocusChanged?(true)
        let attempt = UUID()
        focusAttempt = attempt
        NSApp.activate(ignoringOtherApps: true)
        makeKeyAndOrderFront(nil)
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.5) { [weak self] in
            guard let self, focusAttempt == attempt, allowsKey, !isKeyWindow else { return }
            NSLog("Could not focus the toolbar")
            model.showStatus("Could not focus the toolbar.")
            endKeyboardFocus()
        }
    }

    override func becomeKey() {
        super.becomeKey()
        if allowsKey, let contentView {
            if !makeFirstResponder(contentView) { NSLog("Could not focus toolbar controls") }
            selectNextKeyView(nil)
        }
    }

    func endKeyboardFocus() {
        guard allowsKey else { return }
        let previous = previousApplication
        resignKey()
        finishKeyboardFocus()
        if NSApp.isActive, let previous, !previous.isTerminated, !previous.activate(options: []) {
            NSLog("Could not restore the previous application after toolbar focus")
        }
    }

    override func resignKey() {
        super.resignKey()
        finishKeyboardFocus()
    }

    override func cancelOperation(_ sender: Any?) {
        endKeyboardFocus()
    }

    private func finishKeyboardFocus() {
        guard allowsKey else { return }
        allowsKey = false
        focusAttempt = UUID()
        previousApplication = nil
        model.setKeyboardFocused(false)
        onKeyboardFocusChanged?(false)
    }

    static func resolveDisplay(savedID: String, displays: [DisplayInfo]) -> DisplayInfo? {
        displays.first { $0.id == savedID } ?? displays.first { $0.isPrimary } ?? displays.first
    }

    static func restoredFrame(size: NSSize, visible: NSRect, placement: ToolbarSettings) -> NSRect {
        let x = min(max(visible.minX + placement.x, visible.minX), max(visible.minX, visible.maxX - size.width))
        let top = min(max(visible.maxY - placement.y, visible.minY + size.height), visible.maxY)
        return NSRect(x: x, y: top - size.height, width: size.width, height: size.height)
    }

    static func visibleFrame(for frame: NSRect, visibleScreens: [NSRect], forcePrimary: Bool = false) -> NSRect? {
        guard let primary = visibleScreens.first else { return nil }
        guard forcePrimary || !visibleScreens.contains(where: { $0.contains(frame) }) else { return frame }
        return restoredFrame(size: frame.size, visible: primary, placement: ToolbarSettings())
    }

    func ensureVisible(forcePrimary: Bool = false) {
        if dragging {
            visibilityCheckPending = true
            forceRecoveryPending = forceRecoveryPending || forcePrimary
            return
        }
        guard let recovered = Self.visibleFrame(for: frame, visibleScreens: NSScreen.screens.map(\.visibleFrame),
                                                forcePrimary: forcePrimary) else {
            NSLog("Cannot recover toolbar placement without an available display")
            return
        }
        if recovered != frame {
            barInset = 0
            setFrame(recovered, display: true)
            resizeToFit()
        }
    }

    func move(to screen: NSScreen) {
        barInset = 0
        setFrame(Self.restoredFrame(size: frame.size, visible: screen.visibleFrame, placement: ToolbarSettings()),
                 display: true)
        resizeToFit()
    }

    func drag(with event: NSEvent) {
        dragging = true
        performDrag(with: event)
        dragging = false
        resizeToFit()
        if visibilityCheckPending {
            visibilityCheckPending = false
            let forcePrimary = forceRecoveryPending
            forceRecoveryPending = false
            ensureVisible(forcePrimary: forcePrimary)
        }
        onDragEnded?()
    }

    private func observeSize() {
        withObservationTracking {
            _ = model.layout
            _ = model.isCollapsed
            _ = model.exportMessage
            _ = model.eraserEnabled
            _ = model.boardVisible
        } onChange: { [weak self] in
            Task { @MainActor [weak self] in
                self?.resizeToFit()
                self?.observeSize()
            }
        }
    }

    func resizeToFit() {
        let anchor = barAnchor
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
