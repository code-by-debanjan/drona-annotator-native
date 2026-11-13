import AppKit
import DronaCore

@MainActor
protocol ManagedOverlay: AnyObject {
    func updateFrame(_ frame: NSRect)
    func setDrawingEnabled(_ enabled: Bool)
    func setDrawingSettings(tool: DrawingTool, style: Style)
    func show()
    func close()
}

@MainActor
final class OverlayPanel: NSPanel, ManagedOverlay {
    private let canvas: AnnotationCanvasView
    private var allowsKey = false
    private var previousApplication: NSRunningApplication?

    init(frame: NSRect, canvas: AnnotationCanvasView, onTextEditingChange: @escaping (Bool) -> Void = { _ in }) {
        self.canvas = canvas
        super.init(contentRect: frame, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        isReleasedWhenClosed = false
        isOpaque = false
        backgroundColor = .clear
        hasShadow = false
        isFloatingPanel = true
        hidesOnDeactivate = false
        animationBehavior = .none
        level = NSWindow.Level(rawValue: NSWindow.Level.statusBar.rawValue + 1)
        collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary, .ignoresCycle]
        contentView = canvas
        setFrame(frame, display: true)
        ignoresMouseEvents = true
        canvas.onTextEditingChange = { [weak self] editing in
            guard let self else { return }
            if editing {
                onTextEditingChange(true)
                let frontmost = NSWorkspace.shared.frontmostApplication
                previousApplication = frontmost?.processIdentifier == ProcessInfo.processInfo.processIdentifier ? nil : frontmost
                allowsKey = true
                makeKey()
            } else {
                allowsKey = false
                resignKey()
                if NSApp.isActive, let previousApplication, !previousApplication.isTerminated,
                   !previousApplication.activate(options: []) {
                    NSLog("Could not restore the previous application after editing annotation text")
                }
                previousApplication = nil
                onTextEditingChange(false)
            }
        }
    }

    override var canBecomeKey: Bool { allowsKey }
    override var canBecomeMain: Bool { false }
    override func constrainFrameRect(_ frameRect: NSRect, to screen: NSScreen?) -> NSRect { frameRect }

    func updateFrame(_ frame: NSRect) {
        if self.frame != frame { setFrame(frame, display: true) }
    }

    func setDrawingEnabled(_ enabled: Bool) {
        ignoresMouseEvents = !enabled
        canvas.setIndicatorEnabled(enabled)
        if !enabled { canvas.cancel() }
    }

    func setDrawingSettings(tool: DrawingTool, style: Style) {
        canvas.currentTool = tool
        canvas.currentStyle = style
    }

    func show() {
        orderFrontRegardless()
    }

    override func close() {
        canvas.cancel()
        super.close()
    }
}
