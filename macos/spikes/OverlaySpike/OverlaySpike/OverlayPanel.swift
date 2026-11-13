import AppKit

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
    private var paths: [NSBezierPath] = []
    private var activePath: NSBezierPath?
    private var start: NSPoint?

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
        start = point
        activePath = makePath()
        activePath?.move(to: point)
        needsDisplay = true
    }

    override func mouseDragged(with event: NSEvent) {
        update(to: convert(event.locationInWindow, from: nil))
    }

    override func mouseUp(with event: NSEvent) {
        update(to: convert(event.locationInWindow, from: nil))
        if let activePath {
            paths.append(activePath)
        }
        activePath = nil
        start = nil
        needsDisplay = true
    }

    override func keyDown(with event: NSEvent) {
        onKey?(event)
    }

    private func update(to point: NSPoint) {
        guard let start, let path = activePath else { return }
        switch tool() {
        case .pen:
            path.line(to: point)
        case .arrow:
            path.removeAllPoints()
            path.move(to: start)
            path.line(to: point)
            let angle = atan2(point.y - start.y, point.x - start.x)
            let length: CGFloat = 18
            let spread: CGFloat = .pi / 6
            path.move(to: point)
            path.line(to: NSPoint(x: point.x - length * cos(angle - spread), y: point.y - length * sin(angle - spread)))
            path.move(to: point)
            path.line(to: NSPoint(x: point.x - length * cos(angle + spread), y: point.y - length * sin(angle + spread)))
        }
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
