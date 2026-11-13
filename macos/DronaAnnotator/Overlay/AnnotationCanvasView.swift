import AppKit
import DronaCore
import Observation

enum DrawingTool: CaseIterable {
    case arrow, rectangle, ellipse, pen, text
}

@MainActor
final class AnnotationCanvasView: NSView {
    private struct Gesture {
        let id: UUID
        let tool: DrawingTool
        let style: Style
        let start: Vec2
        var points: [Vec2]
    }

    private let store: DisplayCanvasStore
    private let history: UndoCoordinator
    private let displayID: String
    private let committedRoot = CALayer()
    private let liveRoot = CALayer()
    private var layers: [UUID: (shape: Shape, layer: CALayer)] = [:]
    private var inProgress: Gesture?
    private var textEntry: TextEntryField?
    private(set) var committedLayerAdditionCount = 0
    var acceptsPointerEvents = true
    var currentTool: DrawingTool = .arrow
    var currentStyle = Style.make(color: Swatches.all[0], opacity: 1, weight: 4, fontSize: 24)
    var onTextEditingChange: ((Bool) -> Void)?

    init(store: DisplayCanvasStore, history: UndoCoordinator, displayID: String) {
        self.store = store
        self.history = history
        self.displayID = displayID
        super.init(frame: .zero)
        wantsLayer = true
        committedRoot.isGeometryFlipped = true
        liveRoot.isGeometryFlipped = true
        layer?.addSublayer(committedRoot)
        layer?.addSublayer(liveRoot)
        observeStore()
    }

    required init?(coder: NSCoder) {
        fatalError("AnnotationCanvasView requires a store and history")
    }

    override var isFlipped: Bool { true }
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
    override func hitTest(_ point: NSPoint) -> NSView? {
        let hit = super.hitTest(point)
        return acceptsPointerEvents || hit !== self ? hit : nil
    }

    override func layout() {
        super.layout()
        withoutAnimation {
            committedRoot.frame = bounds
            liveRoot.frame = bounds
        }
    }

    override func viewDidChangeBackingProperties() {
        super.viewDidChangeBackingProperties()
        let scale = window?.backingScaleFactor ?? 1
        for entry in layers.values {
            entry.layer.sublayers?.forEach { $0.contentsScale = scale }
        }
        liveRoot.sublayers?.forEach { $0.sublayers?.forEach { $0.contentsScale = scale } }
    }

    override func mouseDown(with event: NSEvent) {
        begin(at: convert(event.locationInWindow, from: nil))
    }

    override func mouseDragged(with event: NSEvent) {
        update(to: convert(event.locationInWindow, from: nil))
    }

    override func mouseUp(with event: NSEvent) {
        end(at: convert(event.locationInWindow, from: nil))
    }

    func begin(at point: NSPoint) {
        textEntry?.finish(commit: true)
        if currentTool == .text {
            beginText(at: point)
            return
        }
        let start = Vec2(x: point.x, y: point.y)
        inProgress = Gesture(id: UUID(), tool: currentTool, style: currentStyle, start: start, points: [start])
        update(to: point)
    }

    func update(to point: NSPoint) {
        guard var progress = inProgress else { return }
        let end = Vec2(x: point.x, y: point.y)
        if progress.tool == .pen, progress.points.last != end {
            progress.points.append(end)
            inProgress = progress
        }
        let shape = makeShape(progress, end: end)
        withoutAnimation {
            liveRoot.sublayers?.forEach { $0.removeFromSuperlayer() }
            liveRoot.addSublayer(ShapeLayerFactory.makeContainer(shape, bounds: liveRoot.bounds,
                                                                scale: window?.backingScaleFactor ?? 1))
        }
    }

    func end(at point: NSPoint) {
        update(to: point)
        guard let progress = inProgress else { return }
        inProgress = nil
        let shape = makeShape(progress, end: Vec2(x: point.x, y: point.y))
        history.execute(CommitShapeCommand(store: store, displayID: displayID, shape: shape))
        withoutAnimation { liveRoot.sublayers?.forEach { $0.removeFromSuperlayer() } }
    }

    func cancel() {
        inProgress = nil
        textEntry?.finish(commit: false)
        withoutAnimation { liveRoot.sublayers?.forEach { $0.removeFromSuperlayer() } }
    }

    private func makeShape(_ gesture: Gesture, end: Vec2) -> Shape {
        switch gesture.tool {
        case .arrow:
            return .arrow(id: gesture.id, style: gesture.style, start: gesture.start, end: end)
        case .rectangle:
            return .rectangle(id: gesture.id, style: gesture.style, bounds: Rect2.fromPoints(gesture.start, end))
        case .ellipse:
            return .ellipse(id: gesture.id, style: gesture.style, bounds: Rect2.fromPoints(gesture.start, end))
        case .pen:
            return .pen(id: gesture.id, style: gesture.style, points: gesture.points)
        case .text:
            preconditionFailure("Text does not use a drag gesture")
        }
    }

    private func beginText(at point: NSPoint) {
        guard let window else {
            NSLog("Cannot edit annotation text without an overlay window")
            return
        }
        let style = currentStyle
        let field = TextEntryField(style: style, position: point, availableWidth: bounds.maxX - point.x)
        textEntry = field
        field.onFinish = { [weak self, weak field] text in
            guard let self, let field else { return }
            self.textEntry = nil
            field.removeFromSuperview()
            self.onTextEditingChange?(false)
            if let text {
                let shape = Shape.text(id: UUID(), style: style, position: Vec2(x: point.x, y: point.y), text: text)
                self.history.execute(CommitShapeCommand(store: self.store, displayID: self.displayID, shape: shape))
            }
        }
        addSubview(field)
        onTextEditingChange?(true)
        if !window.makeFirstResponder(field) {
            NSLog("Could not focus the annotation text field")
            NSSound.beep()
            field.finish(commit: false)
        }
    }

    private func observeStore() {
        let shapes = withObservationTracking {
            store.shapes(for: displayID)
        } onChange: { [weak self] in
            Task { @MainActor [weak self] in self?.observeStore() }
        }
        sync(shapes)
    }

    private func sync(_ shapes: [Shape]) {
        withoutAnimation {
            let ids = Set(shapes.map(\.id))
            for id in layers.keys.filter({ !ids.contains($0) }) {
                layers.removeValue(forKey: id)?.layer.removeFromSuperlayer()
            }
            for (index, shape) in shapes.enumerated() {
                if let existing = layers[shape.id], existing.shape != shape {
                    existing.layer.removeFromSuperlayer()
                    layers.removeValue(forKey: shape.id)
                }
                if layers[shape.id] == nil {
                    let node = ShapeLayerFactory.makeContainer(shape, bounds: committedRoot.bounds,
                                                               scale: window?.backingScaleFactor ?? 1)
                    committedRoot.insertSublayer(node, at: UInt32(index))
                    layers[shape.id] = (shape, node)
                    committedLayerAdditionCount += 1
                }
            }
        }
    }

    private func withoutAnimation(_ changes: () -> Void) {
        CATransaction.begin()
        CATransaction.setDisableActions(true)
        changes()
        CATransaction.commit()
    }
}
