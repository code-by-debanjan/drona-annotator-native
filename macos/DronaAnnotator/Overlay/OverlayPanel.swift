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

    init(frame: NSRect, canvas: AnnotationCanvasView) {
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
            self?.allowsKey = editing
            if editing {
                self?.makeKey()
            } else {
                self?.resignKey()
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
        if !enabled { canvas.cancel() }
    }

    func setDrawingSettings(tool: DrawingTool, style: Style) {
        canvas.currentTool = tool
        canvas.currentStyle = style
    }

    func show() {
        orderFrontRegardless()
    }
}
