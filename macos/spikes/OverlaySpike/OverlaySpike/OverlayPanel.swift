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

enum SpikeTool {
    case arrow
    case pen
}

final class CanvasView: NSView {
    var tool: () -> SpikeTool = { .arrow }
    var onKey: ((NSEvent) -> Void)?
    private let arrows: AnnotationCanvasView
    private var paths: [NSBezierPath] = []
    private var activePath: NSBezierPath?
    private var activeTool: SpikeTool?

    convenience init() {
        self.init(store: DisplayCanvasStore(), history: UndoCoordinator(), displayID: "spike")
    }

    init(store: DisplayCanvasStore, history: UndoCoordinator, displayID: String) {
        arrows = AnnotationCanvasView(store: store, history: history, displayID: displayID)
        super.init(frame: .zero)
        arrows.acceptsPointerEvents = false
        arrows.autoresizingMask = [.width, .height]
        addSubview(arrows)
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
        NSColor.systemRed.setStroke()
        for path in paths {
            path.stroke()
        }
        activePath?.stroke()
    }

    override func mouseDown(with event: NSEvent) {
        let point = convert(event.locationInWindow, from: nil)
        activeTool = tool()
        if activeTool == .arrow {
            arrows.begin(at: point)
        } else {
            activePath = makePath()
            activePath?.move(to: point)
            needsDisplay = true
        }
    }

    override func mouseDragged(with event: NSEvent) {
        let point = convert(event.locationInWindow, from: nil)
        if activeTool == .arrow {
            arrows.update(to: point)
        } else {
            activePath?.line(to: point)
            needsDisplay = true
        }
    }

    override func mouseUp(with event: NSEvent) {
        let point = convert(event.locationInWindow, from: nil)
        if activeTool == .arrow {
            arrows.end(at: point)
        } else if let activePath {
            activePath.line(to: point)
            paths.append(activePath)
        }
        activePath = nil
        activeTool = nil
        needsDisplay = true
    }

    override func keyDown(with event: NSEvent) {
        onKey?(event)
    }

    func cancelGesture() {
        arrows.cancel()
        activePath = nil
        activeTool = nil
        needsDisplay = true
    }

    private func makePath() -> NSBezierPath {
        let path = NSBezierPath()
        path.lineWidth = 4
        path.lineCapStyle = .round
        path.lineJoinStyle = .round
        return path
    }
}
