import AppKit
import DronaCore

final class OverlayPanel: NSPanel {
    var allowsKey = false

    init(screen: NSScreen, canvas: CanvasView) {
        super.init(contentRect: screen.frame, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        isOpaque = false
        backgroundColor = .clear
        hasShadow = false
        isFloatingPanel = true
        hidesOnDeactivate = false
        animationBehavior = .none
        level = NSWindow.Level(rawValue: NSWindow.Level.statusBar.rawValue + 1)
        collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary, .ignoresCycle]
        contentView = canvas
        setFrame(screen.frame, display: true)
        ignoresMouseEvents = true
    }

    override var canBecomeKey: Bool { allowsKey }
    override var canBecomeMain: Bool { false }
    override func constrainFrameRect(_ frameRect: NSRect, to screen: NSScreen?) -> NSRect { frameRect }
}

final class CanvasView: NSView {
    var tool: () -> DrawingTool = { .arrow }
    var onKey: ((NSEvent) -> Void)?
    var onTextEditingChange: ((Bool) -> Void)?
    private let canvas: AnnotationCanvasView

    convenience init() {
        self.init(store: DisplayCanvasStore(), history: UndoCoordinator(), displayID: "spike")
    }

    init(store: DisplayCanvasStore, history: UndoCoordinator, displayID: String) {
        canvas = AnnotationCanvasView(store: store, history: history, displayID: displayID)
        super.init(frame: .zero)
        canvas.acceptsPointerEvents = false
        canvas.autoresizingMask = [.width, .height]
        canvas.onTextEditingChange = { [weak self] editing in self?.onTextEditingChange?(editing) }
        addSubview(canvas)
    }

    required init?(coder: NSCoder) {
        fatalError("CanvasView requires a store and history")
    }

    override var isFlipped: Bool { true }
    override var acceptsFirstResponder: Bool { true }
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }

    override func draw(_ dirtyRect: NSRect) {
        super.draw(dirtyRect)
        NSColor.systemRed.withAlphaComponent(0.8).setFill()
        NSBezierPath(ovalIn: NSRect(x: 24, y: 24, width: 20, height: 20)).fill()
    }

    override func mouseDown(with event: NSEvent) {
        canvas.currentTool = tool()
        canvas.begin(at: convert(event.locationInWindow, from: nil))
    }

    override func mouseDragged(with event: NSEvent) {
        canvas.update(to: convert(event.locationInWindow, from: nil))
    }

    override func mouseUp(with event: NSEvent) {
        canvas.end(at: convert(event.locationInWindow, from: nil))
    }

    override func keyDown(with event: NSEvent) {
        onKey?(event)
    }

    func cancelGesture() {
        canvas.cancel()
    }
}
