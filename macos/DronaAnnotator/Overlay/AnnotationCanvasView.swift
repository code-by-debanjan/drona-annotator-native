import AppKit
import DronaCore
import Observation

enum DrawingTool: CaseIterable {
    case arrow, rectangle, ellipse, pen, text, eraser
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
    private let shortcuts: ShortcutMap
    private let frozenRoot = CALayer()
    private var liveFrame: LiveFrame?
    let committedRoot = CALayer()
    let liveRoot = CALayer()
    private let imageSelectionRoot = CALayer()
    private let imageOutline = CAShapeLayer()
    private let imageHandles = CAShapeLayer()
    private let imageEditor = ImageEditController()
    let cursorIndicator = CursorIndicatorLayer()
    private let eraserCursor = CAShapeLayer()
    private var layers: [UUID: (shape: Shape, layer: CALayer)] = [:]
    private var inProgress: Gesture?
    private struct EraseGesture {
        let mode: EraserMode
        var previous: Vec2
        var before: [UUID: Shape] = [:]
    }
    private var eraseGesture: EraseGesture?
    private var textEntry: TextEntryField?
    private var pointerTracking: NSTrackingArea?
    private var pointerInside = false
    private var indicatorEnabled = false
    private(set) var committedLayerAdditionCount = 0
    var acceptsPointerEvents = true
    var imageEditing = false {
        didSet {
            guard oldValue != imageEditing else { return }
            cancel()
            if !imageEditing { imageEditor.clear() }
            updateImageSelection()
        }
    }
    var currentTool: DrawingTool = .arrow {
        didSet {
            if oldValue != currentTool { cancel() }
            updateIndicatorText()
        }
    }
    var eraserMode: EraserMode = .shape {
        didSet { updateIndicatorVisibility() }
    }
    var currentStyle = Style.make(color: Swatches.all[0], opacity: 1, weight: 4, fontSize: 24)
    var onTextEditingChange: ((Bool) -> Void)?

    init(store: DisplayCanvasStore, history: UndoCoordinator, displayID: String, shortcuts: ShortcutMap? = nil) {
        self.store = store
        self.history = history
        self.displayID = displayID
        self.shortcuts = shortcuts ?? ShortcutMap()
        super.init(frame: .zero)
        wantsLayer = true
        frozenRoot.setAffineTransform(CGAffineTransform(scaleX: 1, y: -1))
        committedRoot.isGeometryFlipped = true
        liveRoot.isGeometryFlipped = true
        layer?.addSublayer(frozenRoot)
        layer?.addSublayer(committedRoot)
        layer?.addSublayer(liveRoot)
        imageSelectionRoot.isGeometryFlipped = true
        imageOutline.fillColor = nil
        imageOutline.strokeColor = NSColor.controlAccentColor.cgColor
        imageOutline.lineWidth = 2
        imageHandles.fillColor = NSColor.white.cgColor
        imageHandles.strokeColor = NSColor.controlAccentColor.cgColor
        imageHandles.lineWidth = 1
        imageSelectionRoot.addSublayer(imageOutline)
        imageSelectionRoot.addSublayer(imageHandles)
        layer?.addSublayer(imageSelectionRoot)
        layer?.addSublayer(cursorIndicator)
        eraserCursor.path = CGPath(ellipseIn: CGRect(x: 0, y: 0, width: 20, height: 20), transform: nil)
        eraserCursor.bounds = CGRect(x: 0, y: 0, width: 20, height: 20)
        eraserCursor.strokeColor = NSColor.labelColor.cgColor
        eraserCursor.fillColor = NSColor.clear.cgColor
        eraserCursor.lineWidth = 1
        eraserCursor.isHidden = true
        layer?.addSublayer(eraserCursor)
        observeStore()
        observeShortcuts()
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
            frozenRoot.frame = bounds
            committedRoot.frame = bounds
            liveRoot.frame = bounds
            imageSelectionRoot.frame = bounds
            imageOutline.frame = bounds
            imageHandles.frame = bounds
            for entry in layers.values {
                if case .image(let image) = entry.shape, let imageLayer = entry.layer.sublayers?.first {
                    ShapeLayerFactory.updateImageLayer(imageLayer, image: image, boardBounds: committedRoot.bounds)
                }
            }
        }
    }

    override func viewDidChangeBackingProperties() {
        super.viewDidChangeBackingProperties()
        let scale = window?.backingScaleFactor ?? 1
        for entry in layers.values {
            entry.layer.sublayers?.forEach {
                let changed = $0.contentsScale != scale
                $0.contentsScale = scale
                if changed, case .image(let image) = entry.shape, image.asset.kind == .svg {
                    $0.setNeedsDisplay()
                }
            }
            if case .image(let image) = entry.shape, let imageLayer = entry.layer.sublayers?.first {
                ShapeLayerFactory.updateImageLayer(imageLayer, image: image, boardBounds: committedRoot.bounds)
            }
        }
        liveRoot.sublayers?.forEach { $0.sublayers?.forEach { $0.contentsScale = scale } }
        cursorIndicator.updateScale(scale)
    }

    override func viewDidChangeEffectiveAppearance() {
        super.viewDidChangeEffectiveAppearance()
        effectiveAppearance.performAsCurrentDrawingAppearance { cursorIndicator.updateAppearance() }
    }

    override func viewDidMoveToWindow() {
        super.viewDidMoveToWindow()
        window?.acceptsMouseMovedEvents = true
        cursorIndicator.updateScale(window?.backingScaleFactor ?? 1)
    }

    override func updateTrackingAreas() {
        if let pointerTracking { removeTrackingArea(pointerTracking) }
        let area = NSTrackingArea(rect: .zero, options: [.activeAlways, .inVisibleRect, .mouseEnteredAndExited, .mouseMoved],
                                  owner: self, userInfo: nil)
        addTrackingArea(area)
        pointerTracking = area
        super.updateTrackingAreas()
    }

    override func mouseEntered(with event: NSEvent) {
        updatePointer(at: convert(event.locationInWindow, from: nil))
    }

    override func mouseMoved(with event: NSEvent) {
        if imageEditor.isDragging && NSEvent.pressedMouseButtons & 1 == 0 {
            cancel()
        }
        updatePointer(at: convert(event.locationInWindow, from: nil))
    }

    override func mouseExited(with event: NSEvent) {
        pointerInside = false
        updateIndicatorVisibility()
    }

    override func mouseDown(with event: NSEvent) {
        guard currentTool != .eraser || !event.modifierFlags.contains(.control) else { return }
        let point = convert(event.locationInWindow, from: nil)
        updatePointer(at: point)
        begin(at: point)
    }

    override func mouseDragged(with event: NSEvent) {
        let point = convert(event.locationInWindow, from: nil)
        updatePointer(at: point)
        update(to: point)
    }

    override func mouseUp(with event: NSEvent) {
        end(at: convert(event.locationInWindow, from: nil))
    }

    func begin(at point: NSPoint) {
        textEntry?.finish(commit: true)
        if imageEditing {
            _ = imageEditor.pointerDown(images: boardImages(), point: Vec2(x: point.x, y: point.y))
            updateImageSelection()
            return
        }
        if currentTool == .eraser {
            let start = Vec2(x: point.x, y: point.y)
            eraseGesture = EraseGesture(mode: eraserMode, previous: start)
            erase(from: start, to: start)
            return
        }
        if currentTool == .text {
            beginText(at: point)
            return
        }
        let start = Vec2(x: point.x, y: point.y)
        inProgress = Gesture(id: UUID(), tool: currentTool, style: currentStyle, start: start, points: [start])
        update(to: point)
    }

    func update(to point: NSPoint) {
        if imageEditing {
            guard bounds.width > 0, bounds.height > 0,
                  let preview = imageEditor.pointerMove(Vec2(x: point.x, y: point.y),
                                                        boardWidth: bounds.width, boardHeight: bounds.height) else { return }
            store.replace(.image(preview), in: displayID)
            sync(store.shapes(for: displayID))
            return
        }
        if let gesture = eraseGesture {
            let end = Vec2(x: point.x, y: point.y)
            if end != gesture.previous { erase(from: gesture.previous, to: end) }
            return
        }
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
        if imageEditing {
            guard bounds.width > 0, bounds.height > 0,
                  let change = imageEditor.pointerUp(Vec2(x: point.x, y: point.y),
                                                      boardWidth: bounds.width, boardHeight: bounds.height) else { return }
            store.replace(.image(change.after), in: displayID)
            if change.before != change.after {
                history.record(applied: ReplaceShapeCommand(store: store, displayID: displayID,
                                                           before: .image(change.before), after: .image(change.after)))
            }
            sync(store.shapes(for: displayID))
            return
        }
        if let gesture = eraseGesture {
            if gesture.mode == .pixel { update(to: point) }
            guard let finished = eraseGesture else { return }
            eraseGesture = nil
            let before = store.shapes(for: displayID).compactMap { finished.before[$0.id] }
            if !before.isEmpty {
                let after = store.shapes(for: displayID).filter { finished.before[$0.id] != nil }
                history.record(applied: ErasePixelsCommand(store: store, displayID: displayID,
                                                           before: before, after: after))
            }
            return
        }
        update(to: point)
        guard let progress = inProgress else { return }
        inProgress = nil
        let shape = makeShape(progress, end: Vec2(x: point.x, y: point.y))
        history.execute(CommitShapeCommand(store: store, displayID: displayID, shape: shape))
        withoutAnimation { liveRoot.sublayers?.forEach { $0.removeFromSuperlayer() } }
    }

    func cancel() {
        if let original = imageEditor.cancel(), store.shapes(for: displayID).contains(where: { $0.id == original.id }) {
            store.replace(.image(original), in: displayID)
            sync(store.shapes(for: displayID))
        }
        if let gesture = eraseGesture {
            eraseGesture = nil
            for original in gesture.before.values { store.replace(original, in: displayID) }
        }
        inProgress = nil
        textEntry?.finish(commit: false)
        withoutAnimation { liveRoot.sublayers?.forEach { $0.removeFromSuperlayer() } }
    }

    @discardableResult
    func cancelImageGesture() -> Bool {
        guard imageEditor.isDragging else { return false }
        cancel()
        return true
    }

    func selectImage(_ id: UUID) {
        cancel()
        imageEditor.select(id)
        updateImageSelection()
    }

    @discardableResult
    func cancelPixelErase() -> Bool {
        guard eraseGesture?.mode == .pixel else { return false }
        cancel()
        return true
    }

    func setIndicatorEnabled(_ enabled: Bool) {
        indicatorEnabled = enabled
        if !enabled { pointerInside = false }
        updateIndicatorVisibility()
    }

    func setFrozenBackground(_ capture: CapturedImage?) {
        withoutAnimation {
            frozenRoot.contents = capture?.image
            frozenRoot.contentsScale = capture?.scale ?? 1
            liveFrame = nil
        }
    }

    func setLiveBackground(_ frame: LiveFrame?) {
        withoutAnimation {
            frozenRoot.contents = frame?.surface
            frozenRoot.contentsScale = frame?.scale ?? 1
            liveFrame = frame
        }
    }

    private func updatePointer(at point: NSPoint) {
        pointerInside = bounds.contains(point)
        withoutAnimation {
            cursorIndicator.position = CGPoint(x: max(bounds.minX, point.x - 26),
                                               y: max(bounds.minY, point.y - 26))
            eraserCursor.position = point
        }
        updateIndicatorVisibility()
    }

    private func observeShortcuts() {
        withObservationTracking {
            _ = shortcuts.bindings
        } onChange: { [weak self] in
            Task { @MainActor [weak self] in self?.observeShortcuts() }
        }
        updateIndicatorText()
    }

    private func updateIndicatorText() {
        let action: AppAction
        switch currentTool {
        case .arrow: action = .toolArrow
        case .rectangle: action = .toolRectangle
        case .ellipse: action = .toolEllipse
        case .pen: action = .toolPen
        case .text: action = .toolText
        case .eraser: action = .toolSelect
        }
        cursorIndicator.setText(shortcuts.get(action).flatMap { $0.key.rawValue.first }.map(String.init) ?? "")
        updateIndicatorVisibility()
    }

    private func updateIndicatorVisibility() {
        cursorIndicator.setVisible(indicatorEnabled && pointerInside && textEntry == nil && !cursorIndicator.text.isEmpty)
        withoutAnimation {
            eraserCursor.isHidden = !(indicatorEnabled && pointerInside && currentTool == .eraser && eraserMode == .pixel)
        }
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
        case .eraser:
            preconditionFailure("Eraser does not create shapes")
        }
    }

    private func erase(from start: Vec2, to end: Vec2) {
        guard var gesture = eraseGesture else { return }
        let radius = gesture.mode == .pixel ? 10.0 : 0.1
        let segment = ErasedSegment(start: start, end: end, radius: radius)
        let path = ShapeLayerFactory.eraserPath(segment)
        let shapes = store.shapes(for: displayID)
        if gesture.mode == .shape {
            for (index, shape) in shapes.enumerated().reversed() {
                guard ShapeLayerFactory.intersectsRemainingInk(shape, path: path, bounds: bounds, tolerance: 6) else { continue }
                history.execute(DeleteShapeCommand(store: store, displayID: displayID, shape: shape, index: index))
                break
            }
        } else {
            for shape in shapes {
                if case .image = shape.original { continue }
                guard ShapeLayerFactory.intersectsRemainingInk(shape, path: path, bounds: bounds) else { continue }
                if gesture.before[shape.id] == nil { gesture.before[shape.id] = shape }
                store.replace(shape.addingErasedSegments([segment]), in: displayID)
            }
        }
        gesture.previous = end
        eraseGesture = gesture
    }

    private func beginText(at point: NSPoint) {
        guard let window else {
            NSLog("Cannot edit annotation text without an overlay window")
            return
        }
        let style = currentStyle
        let field = TextEntryField(style: style, position: point, availableWidth: bounds.maxX - point.x)
        textEntry = field
        updateIndicatorVisibility()
        field.onFinish = { [weak self, weak field] text in
            guard let self, let field else { return }
            self.textEntry = nil
            field.removeFromSuperview()
            self.onTextEditingChange?(false)
            self.updateIndicatorVisibility()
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
                    if case .image(let before) = existing.shape, case .image(let after) = shape,
                       before.asset === after.asset, let imageLayer = existing.layer.sublayers?.first {
                        ShapeLayerFactory.updateImageLayer(imageLayer, image: after, boardBounds: committedRoot.bounds)
                        layers[shape.id] = (shape, existing.layer)
                    } else {
                        existing.layer.removeFromSuperlayer()
                        layers.removeValue(forKey: shape.id)
                    }
                }
                if layers[shape.id] == nil {
                    let node = ShapeLayerFactory.makeContainer(shape, bounds: committedRoot.bounds,
                                                               scale: window?.backingScaleFactor ?? 1)
                    committedRoot.insertSublayer(node, at: UInt32(index))
                    layers[shape.id] = (shape, node)
                    committedLayerAdditionCount += 1
                }
            }
            updateImageSelection()
        }
    }

    private func boardImages() -> [BoardImage] {
        store.shapes(for: displayID).compactMap {
            if case .image(let image) = $0 { return image }
            return nil
        }
    }

    private func updateImageSelection() {
        let selected = boardImages().first { $0.id == imageEditor.selectedID }
        if selected == nil, !imageEditor.isDragging { imageEditor.clear() }
        guard imageEditing, let rect = selected?.bounds else {
            imageOutline.path = nil
            imageHandles.path = nil
            return
        }
        let bounds = CGRect(x: rect.x, y: rect.y, width: rect.width, height: rect.height)
        imageOutline.path = CGPath(rect: bounds, transform: nil)
        let handles = CGMutablePath()
        let half = ImageGeometry.handleSize / 2
        for point in [CGPoint(x: bounds.minX, y: bounds.minY), CGPoint(x: bounds.maxX, y: bounds.minY),
                      CGPoint(x: bounds.minX, y: bounds.maxY), CGPoint(x: bounds.maxX, y: bounds.maxY)] {
            handles.addRect(CGRect(x: point.x - half, y: point.y - half,
                                   width: ImageGeometry.handleSize, height: ImageGeometry.handleSize))
        }
        imageHandles.path = handles
    }

    private func withoutAnimation(_ changes: () -> Void) {
        CATransaction.begin()
        CATransaction.setDisableActions(true)
        changes()
        CATransaction.commit()
    }
}
