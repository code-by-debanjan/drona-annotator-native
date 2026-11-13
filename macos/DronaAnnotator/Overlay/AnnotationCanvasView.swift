import AppKit
import DronaCore
import Observation

@MainActor
final class AnnotationCanvasView: NSView {
    private let store: DisplayCanvasStore
    private let history: UndoCoordinator
    private let displayID: String
    private let committedRoot = CALayer()
    private let liveRoot = CALayer()
    private var layers: [UUID: (shape: Shape, layer: CALayer)] = [:]
    private var inProgress: (id: UUID, style: Style, start: Vec2)?
    private(set) var committedLayerAdditionCount = 0
    var acceptsPointerEvents = true
    var currentStyle = Style.make(color: Swatches.all[0], opacity: 1, weight: 4, fontSize: 24)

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
        acceptsPointerEvents ? super.hitTest(point) : nil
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
        let start = Vec2(x: point.x, y: point.y)
        inProgress = (UUID(), currentStyle, start)
        update(to: point)
    }

    func update(to point: NSPoint) {
        guard let progress = inProgress else { return }
        let shape = Shape.arrow(id: progress.id, style: progress.style, start: progress.start,
                                end: Vec2(x: point.x, y: point.y))
        withoutAnimation {
            liveRoot.sublayers?.forEach { $0.removeFromSuperlayer() }
            liveRoot.addSublayer(ShapeLayerFactory.makeArrow(shape, bounds: liveRoot.bounds,
                                                             scale: window?.backingScaleFactor ?? 1))
        }
    }

    func end(at point: NSPoint) {
        guard let progress = inProgress else { return }
        inProgress = nil
        let shape = Shape.arrow(id: progress.id, style: progress.style, start: progress.start,
                                end: Vec2(x: point.x, y: point.y))
        history.execute(CommitShapeCommand(store: store, displayID: displayID, shape: shape))
        withoutAnimation { liveRoot.sublayers?.forEach { $0.removeFromSuperlayer() } }
    }

    func cancel() {
        inProgress = nil
        withoutAnimation { liveRoot.sublayers?.forEach { $0.removeFromSuperlayer() } }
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
                    guard case .arrow = shape else {
                        preconditionFailure("Only arrows are supported by this canvas")
                    }
                    let node = ShapeLayerFactory.makeArrow(shape, bounds: committedRoot.bounds,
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
