import AppKit
import DronaCore
@testable import DronaAnnotator
import XCTest

final class AnnotationCanvasViewTests: XCTestCase {
    @MainActor
    func testMovingAnUnclippedSVGReusesItsRenderedContents() throws {
        let data = Data(#"<svg xmlns="http://www.w3.org/2000/svg" width="100" height="100"><rect width="100" height="100" fill="red"/></svg>"#.utf8)
        let asset = ImageAsset(fileName: "test.svg", kind: .svg, data: data, width: 100, height: 100)
        let imageContent = CountingSVGImage(size: NSSize(width: 100, height: 100))
        BoardImageCache.shared.insert(asset, content: .svg(imageContent))
        let image = BoardImage(asset: asset, bounds: Rect2(x: 20, y: 20, width: 100, height: 100))
        let bounds = CGRect(x: 0, y: 0, width: 500, height: 400)
        let container = ShapeLayerFactory.makeContainer(.image(image), bounds: bounds, scale: 2)
        let layer = try XCTUnwrap(container.sublayers?.first)
        XCTAssertEqual(imageContent.drawCount, 1)
        let moved = image.replacingBounds(Rect2(x: 60, y: 80, width: 100, height: 100))
        ShapeLayerFactory.updateImageLayer(layer, image: moved, boardBounds: bounds)
        XCTAssertEqual(imageContent.drawCount, 1)
        let clipped = image.replacingBounds(Rect2(x: -20, y: 80, width: 100, height: 100))
        ShapeLayerFactory.updateImageLayer(layer, image: clipped, boardBounds: bounds)
        XCTAssertEqual(imageContent.drawCount, 2)
        let moreClipped = image.replacingBounds(Rect2(x: -40, y: 80, width: 100, height: 100))
        ShapeLayerFactory.updateImageLayer(layer, image: moreClipped, boardBounds: bounds)
        XCTAssertEqual(imageContent.drawCount, 3)
        let resized = image.replacingBounds(Rect2(x: 60, y: 80, width: 150, height: 150))
        ShapeLayerFactory.updateImageLayer(layer, image: resized, boardBounds: bounds)
        XCTAssertEqual(imageContent.drawCount, 4)
        let clippedRight = image.replacingBounds(Rect2(x: 450, y: 80, width: 100, height: 100))
        ShapeLayerFactory.updateImageLayer(layer, image: clippedRight, boardBounds: bounds)
        XCTAssertEqual(imageContent.drawCount, 5)
        let moreClippedRight = image.replacingBounds(Rect2(x: 470, y: 80, width: 100, height: 100))
        ShapeLayerFactory.updateImageLayer(layer, image: moreClippedRight, boardBounds: bounds)
        XCTAssertEqual(imageContent.drawCount, 6)
    }

    @MainActor
    func testSVGRedrawsWhenBackingScaleChanges() throws {
        let data = Data(#"<svg xmlns="http://www.w3.org/2000/svg" width="100" height="100"/>"#.utf8)
        let asset = ImageAsset(fileName: "test.svg", kind: .svg, data: data, width: 100, height: 100)
        let imageContent = CountingSVGImage(size: NSSize(width: 100, height: 100))
        BoardImageCache.shared.insert(asset, content: .svg(imageContent))
        let image = BoardImage(asset: asset, bounds: Rect2(x: 10, y: 10, width: 100, height: 100))
        let store = DisplayCanvasStore()
        store.add(.image(image), to: "A")
        let canvas = AnnotationCanvasView(store: store, history: UndoCoordinator(), displayID: "A")
        let window = TestBackingScaleWindow(contentRect: NSRect(x: 0, y: 0, width: 200, height: 200),
                                            styleMask: [.borderless], backing: .buffered, defer: false)
        window.isReleasedWhenClosed = false
        defer { window.close() }
        window.contentView = canvas
        canvas.layout()
        let layer = try XCTUnwrap(canvas.committedRoot.sublayers?.first?.sublayers?.first)
        let before = imageContent.drawCount
        XCTAssertGreaterThan(before, 0)
        window.testScale = 2
        canvas.viewDidChangeBackingProperties()
        XCTAssertEqual(layer.contentsScale, 2)
        XCTAssertEqual(imageContent.drawCount, before + 1)
        canvas.viewDidChangeBackingProperties()
        XCTAssertEqual(imageContent.drawCount, before + 1)
    }

    private final class CountingSVGImage: NSImage {
        var drawCount = 0

        override func draw(in dstRect: NSRect, from srcRect: NSRect, operation: NSCompositingOperation,
                           fraction: CGFloat, respectFlipped: Bool, hints: [NSImageRep.HintKey: Any]? = nil) {
            drawCount += 1
        }
    }

    private final class TestBackingScaleWindow: NSWindow {
        var testScale: CGFloat = 1
        override var backingScaleFactor: CGFloat { testScale }
    }

    @MainActor
    func testDecodedImageIsReleasedWithItsAssetWithoutAnotherCacheAccess() {
        var asset: ImageAsset? = ImageAsset(fileName: "test.svg", kind: .svg, data: Data([1]), width: 1, height: 1)
        weak var weakAsset = asset
        weak var weakImage: NSImage?
        autoreleasepool {
            let image = NSImage(size: NSSize(width: 1, height: 1))
            weakImage = image
            BoardImageCache.shared.insert(asset!, content: .svg(image))
        }
        XCTAssertNotNil(weakImage)
        asset = nil
        XCTAssertNil(weakAsset)
        XCTAssertNil(weakImage)
    }

    @MainActor
    func testDecodedImageSurvivesUndoAndIsReleasedWhenRedoIsDiscarded() {
        let store = DisplayCanvasStore()
        let history = UndoCoordinator()
        weak var weakImage: NSImage?
        autoreleasepool {
            let asset = ImageAsset(fileName: "test.svg", kind: .svg, data: Data([1]), width: 1, height: 1)
            let image = NSImage(size: NSSize(width: 1, height: 1))
            weakImage = image
            BoardImageCache.shared.insert(asset, content: .svg(image))
            let shape = Shape.image(BoardImage(asset: asset, bounds: Rect2(x: 0, y: 0, width: 10, height: 10)))
            history.execute(CommitShapeCommand(store: store, displayID: "A", shape: shape))
        }
        history.undo()
        XCTAssertNotNil(weakImage)
        autoreleasepool {
            history.redo()
            guard case .image(let image) = store.shapes(for: "A").first else {
                XCTFail("Expected image after redo")
                return
            }
            XCTAssertNotNil(BoardImageCache.shared.content(for: image.asset))
            history.undo()
        }
        let style = Style.make(color: Swatches.all[0], opacity: 1, weight: 4, fontSize: 24)
        let mark = Shape.arrow(id: UUID(), style: style, start: Vec2(x: 0, y: 0), end: Vec2(x: 1, y: 1))
        history.execute(CommitShapeCommand(store: store, displayID: "A", shape: mark))
        XCTAssertNil(weakImage)
    }

    @MainActor
    func testBoardImageMoveResizeUndoAndInterruptedGesture() throws {
        let store = DisplayCanvasStore()
        let history = UndoCoordinator()
        let asset = ImageAsset(fileName: "test.png", kind: .raster, data: Data([1]), width: 100, height: 100)
        let context = try XCTUnwrap(CGContext(data: nil, width: 1, height: 1, bitsPerComponent: 8,
                                               bytesPerRow: 0, space: CGColorSpaceCreateDeviceRGB(),
                                               bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
        BoardImageCache.shared.insert(asset, content: .raster(try XCTUnwrap(context.makeImage())))
        let image = BoardImage(asset: asset, bounds: Rect2(x: 50, y: 40, width: 100, height: 100))
        store.add(.image(image), to: "A")
        let canvas = AnnotationCanvasView(store: store, history: history, displayID: "A")
        canvas.frame = NSRect(x: 0, y: 0, width: 400, height: 300)
        canvas.imageEditing = true
        canvas.begin(at: NSPoint(x: 80, y: 80))
        canvas.update(to: NSPoint(x: 100, y: 95))
        guard case .image(let preview) = store.shapes(for: "A").first else {
            XCTFail("Expected image")
            return
        }
        XCTAssertEqual(preview.bounds, Rect2(x: 70, y: 55, width: 100, height: 100))
        canvas.end(at: NSPoint(x: 100, y: 95))
        history.undo()
        XCTAssertEqual(store.shapes(for: "A"), [.image(image)])
        history.redo()
        canvas.begin(at: NSPoint(x: 170, y: 155))
        canvas.update(to: NSPoint(x: 220, y: 205))
        canvas.imageEditing = false
        XCTAssertEqual(store.shapes(for: "A"), [.image(preview)])
        history.undo()
        XCTAssertEqual(store.shapes(for: "A"), [.image(image)])
        XCTAssertFalse(history.canUndo)
        canvas.imageEditing = true
        canvas.begin(at: NSPoint(x: 300, y: 250))
        canvas.end(at: NSPoint(x: 330, y: 260))
        XCTAssertEqual(store.shapes(for: "A"), [.image(image)])
        XCTAssertFalse(history.canUndo)
        let screenCanvas = AnnotationCanvasView(store: DisplayCanvasStore(), history: UndoCoordinator(), displayID: "A")
        let panel = OverlayPanel(frame: NSRect(x: 0, y: 0, width: 400, height: 300),
                                 canvas: screenCanvas, boardCanvas: canvas)
        defer { panel.close() }
        panel.setWhiteboard(color: "#FFFFFF")
        panel.setDrawingEnabled(true)
        canvas.begin(at: NSPoint(x: 80, y: 80))
        canvas.update(to: NSPoint(x: 100, y: 95))
        XCTAssertNotEqual(store.shapes(for: "A"), [.image(image)])
        panel.setDrawingEnabled(false)
        XCTAssertEqual(store.shapes(for: "A"), [.image(image)])
        XCTAssertFalse(history.canUndo)
    }

    @MainActor
    func testBoardImageDrawsAtBoundsAndEraserModesDiffer() throws {
        let context = try XCTUnwrap(CGContext(data: nil, width: 4, height: 4, bitsPerComponent: 8,
                                               bytesPerRow: 0, space: CGColorSpaceCreateDeviceRGB(),
                                               bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
        context.setFillColor(NSColor.red.cgColor)
        context.fill(CGRect(x: 0, y: 0, width: 4, height: 4))
        let asset = ImageAsset(fileName: "red.png", kind: .raster, data: Data([1]), width: 4, height: 4)
        BoardImageCache.shared.insert(asset, content: .raster(try XCTUnwrap(context.makeImage())))
        let image = BoardImage(asset: asset, bounds: Rect2(x: 30, y: 20, width: 40, height: 40))
        let shape = Shape.image(image)
        let drawn = try pixels(shape)
        XCTAssertEqual(alpha(drawn, x: 50, y: 40), 255)
        XCTAssertEqual(alpha(drawn, x: 10, y: 10), 0)
        let store = DisplayCanvasStore()
        let history = UndoCoordinator()
        let canvas = AnnotationCanvasView(store: store, history: history, displayID: "A")
        canvas.frame = NSRect(x: 0, y: 0, width: 128, height: 80)
        store.add(shape, to: "A")
        canvas.currentTool = .eraser
        canvas.eraserMode = .pixel
        canvas.begin(at: NSPoint(x: 50, y: 40))
        canvas.end(at: NSPoint(x: 50, y: 40))
        XCTAssertEqual(store.shapes(for: "A"), [shape])
        XCTAssertFalse(history.canUndo)
        canvas.eraserMode = .shape
        canvas.begin(at: NSPoint(x: 50, y: 40))
        canvas.end(at: NSPoint(x: 50, y: 40))
        XCTAssertTrue(store.shapes(for: "A").isEmpty)
        history.undo()
        XCTAssertEqual(store.shapes(for: "A"), [shape])
    }

    func testLiveDragDoesNotRebuildCommittedLayersAndReleasePositionIsStored() async throws {
        let (store, history, canvas, before) = await MainActor.run {
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            let style = Style.make(color: Swatches.all[0], opacity: 1, weight: 4, fontSize: 24)
            for index in 0..<50 {
                store.add(.arrow(id: UUID(), style: style, start: Vec2(x: 0, y: Double(index)),
                                 end: Vec2(x: 100, y: Double(index))), to: "A")
            }
            let canvas = AnnotationCanvasView(store: store, history: history, displayID: "A")
            canvas.frame = NSRect(x: 0, y: 0, width: 300, height: 200)
            canvas.layoutSubtreeIfNeeded()
            let before = (canvas.committedRoot.sublayers ?? []).map(ObjectIdentifier.init)
            return (store, history, canvas, before)
        }
        await MainActor.run {
            XCTAssertEqual(canvas.committedLayerAdditionCount, 50)
            canvas.begin(at: NSPoint(x: 20, y: 40))
            for x in 21...100 { canvas.update(to: NSPoint(x: x, y: 60)) }
            XCTAssertEqual(canvas.committedLayerAdditionCount, 50)
            XCTAssertEqual(canvas.committedRoot.sublayers?.count, 50)
            canvas.end(at: NSPoint(x: 130, y: 75))
            guard case let .arrow(_, _, start, end) = store.shapes(for: "A").last else {
                XCTFail("Expected a committed arrow")
                return
            }
            XCTAssertEqual(start, Vec2(x: 20, y: 40))
            XCTAssertEqual(end, Vec2(x: 130, y: 75))
        }
        try await waitForLayerCount(canvas, 51)
        await MainActor.run {
            XCTAssertEqual(canvas.committedLayerAdditionCount, 51)
            history.undo()
        }
        try await waitForLayerCount(canvas, 50)
        await MainActor.run {
            let after = canvas.committedRoot.sublayers ?? []
            XCTAssertEqual(after.count, 50)
            XCTAssertEqual(before, after.map(ObjectIdentifier.init))
            XCTAssertEqual(canvas.committedLayerAdditionCount, 51)
        }
    }

    func testCancelledGestureDoesNotCommit() async {
        await MainActor.run {
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            let canvas = AnnotationCanvasView(store: store, history: history, displayID: "A")
            canvas.begin(at: NSPoint(x: 2, y: 3))
            canvas.update(to: NSPoint(x: 7, y: 9))
            canvas.cancel()
            canvas.end(at: NSPoint(x: 12, y: 15))
            XCTAssertFalse(store.hasAnyShapes)
            XCTAssertFalse(history.canUndo)
            XCTAssertTrue((canvas.liveRoot.sublayers ?? []).isEmpty)
        }
    }

    // contract: C-TBR-5
    func testCursorIndicatorTracksRemappingAndNeverInterceptsDrawing() async throws {
        let state = try await MainActor.run {
            _ = NSApplication.shared
            let shortcuts = ShortcutMap()
            let store = DisplayCanvasStore()
            let canvas = AnnotationCanvasView(store: store, history: UndoCoordinator(), displayID: "A", shortcuts: shortcuts)
            let panel = OverlayPanel(frame: NSRect(x: 0, y: 0, width: 200, height: 150), canvas: canvas)
            panel.setDrawingEnabled(true)
            canvas.currentTool = .pen
            @MainActor func event(_ type: NSEvent.EventType, _ point: NSPoint) throws -> NSEvent {
                try XCTUnwrap(NSEvent.mouseEvent(with: type, location: canvas.convert(point, to: nil), modifierFlags: [],
                                                timestamp: 0, windowNumber: panel.windowNumber, context: nil,
                                                eventNumber: 1, clickCount: 1, pressure: 1))
            }
            canvas.mouseMoved(with: try event(.mouseMoved, NSPoint(x: 100, y: 100)))
            XCTAssertEqual(canvas.cursorIndicator.text, "P")
            XCTAssertFalse(canvas.cursorIndicator.isHidden)
            XCTAssertEqual(canvas.cursorIndicator.frame.origin, NSPoint(x: 74, y: 74))
            XCTAssertEqual(canvas.cursorIndicator.animation(forKey: "fadeIn")?.duration, 0.1)
            let throughChip = NSPoint(x: 80, y: 80)
            XCTAssertTrue(canvas.hitTest(throughChip) === canvas)
            canvas.mouseDown(with: try event(.leftMouseDown, throughChip))
            canvas.mouseDragged(with: try event(.leftMouseDragged, NSPoint(x: 100, y: 95)))
            canvas.mouseUp(with: try event(.leftMouseUp, NSPoint(x: 100, y: 95)))
            guard case .pen = store.shapes(for: "A").first else {
                XCTFail("Expected a pen mark through the indicator")
                return (panel, canvas, shortcuts)
            }
            shortcuts.set(.toolPen, combo: KeyCombo(modifiers: .cmd, key: .q))
            return (panel, canvas, shortcuts)
        }
        await Task.yield()
        await MainActor.run {
            let (_, canvas, shortcuts) = state
            XCTAssertEqual(canvas.cursorIndicator.text, "Q")
            XCTAssertFalse(canvas.cursorIndicator.isHidden)
            shortcuts.set(.toolPen, combo: nil)
        }
        await Task.yield()
        await MainActor.run {
            let (panel, canvas, _) = state
            defer { panel.close() }
            XCTAssertEqual(canvas.cursorIndicator.text, "")
            XCTAssertTrue(canvas.cursorIndicator.isHidden)
            canvas.currentTool = .text
            XCTAssertEqual(canvas.cursorIndicator.text, "T")
            XCTAssertFalse(canvas.cursorIndicator.isHidden)
            canvas.begin(at: NSPoint(x: 100, y: 80))
            XCTAssertTrue(canvas.cursorIndicator.isHidden)
            canvas.cancel()
            XCTAssertFalse(canvas.cursorIndicator.isHidden)
            panel.setDrawingEnabled(false)
            XCTAssertTrue(panel.ignoresMouseEvents)
            XCTAssertTrue(canvas.cursorIndicator.isHidden)
        }
    }

    // contract: C-TOOL-1
    func testArrowMatchesGoldenImagesAtBothScales() async throws {
        try await MainActor.run {
            let style = Style.make(color: Swatches.all[0], opacity: 1, weight: 4, fontSize: 24)
            let shape = Shape.arrow(id: UUID(), style: style, start: Vec2(x: 20, y: 20), end: Vec2(x: 100, y: 55))
            for scale in [1, 2] {
                let width = 128 * scale
                let height = 80 * scale
                let node = ShapeLayerFactory.makeContainer(shape, bounds: CGRect(x: 0, y: 0, width: 128, height: 80),
                                                       scale: CGFloat(scale))
                let colorSpace = try XCTUnwrap(CGColorSpace(name: CGColorSpace.sRGB))
                let context = try XCTUnwrap(CGContext(data: nil, width: width, height: height, bitsPerComponent: 8,
                                                      bytesPerRow: width * 4, space: colorSpace,
                                                      bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
                context.scaleBy(x: CGFloat(scale), y: CGFloat(scale))
                node.render(in: context)
                try assertGolden(context, scale: scale)
            }
        }
    }

    func testMouseEventsCommitAtReleaseAndRenderArrow() async throws {
        let (window, canvas, store) = try await MainActor.run {
            _ = NSApplication.shared
            let store = DisplayCanvasStore()
            let canvas = AnnotationCanvasView(store: store, history: UndoCoordinator(), displayID: "A")
            let window = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 128, height: 80),
                                  styleMask: [.borderless], backing: .buffered, defer: false)
            window.isReleasedWhenClosed = false
            window.contentView = canvas
            canvas.frame = NSRect(x: 0, y: 0, width: 128, height: 80)
            canvas.layoutSubtreeIfNeeded()
            @MainActor func event(_ type: NSEvent.EventType, _ point: NSPoint) throws -> NSEvent {
                let location = canvas.convert(point, to: nil)
                let number = window.windowNumber
                return try XCTUnwrap(NSEvent.mouseEvent(with: type, location: location,
                                                       modifierFlags: [], timestamp: 0, windowNumber: number,
                                                       context: nil, eventNumber: 1, clickCount: 1, pressure: 1))
            }
            canvas.mouseDown(with: try event(.leftMouseDown, NSPoint(x: 20, y: 20)))
            canvas.mouseDragged(with: try event(.leftMouseDragged, NSPoint(x: 70, y: 40)))
            canvas.mouseUp(with: try event(.leftMouseUp, NSPoint(x: 100, y: 55)))
            return (window, canvas, store)
        }
        try await waitForLayerCount(canvas, 1)
        try await MainActor.run {
            defer { window.close() }
            guard case let .arrow(_, _, start, end) = store.shapes(for: "A").first else {
                return XCTFail("Expected an arrow from the mouse events")
            }
            XCTAssertEqual(start, Vec2(x: 20, y: 20))
            XCTAssertEqual(end, Vec2(x: 100, y: 55))
            let colorSpace = try XCTUnwrap(CGColorSpace(name: CGColorSpace.sRGB))
            let context = try XCTUnwrap(CGContext(data: nil, width: 128, height: 80, bitsPerComponent: 8,
                                                  bytesPerRow: 128 * 4, space: colorSpace,
                                                  bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
            try XCTUnwrap(canvas.layer).render(in: context)
            try assertGolden(context, scale: 1)
        }
    }

    func testArrowUsesGroupOpacity() async {
        await MainActor.run {
            let style = Style.make(color: Swatches.all[0], opacity: 0.5, weight: 4, fontSize: 24)
            let shape = Shape.arrow(id: UUID(), style: style, start: Vec2(x: 20, y: 20), end: Vec2(x: 100, y: 55))
            let node = ShapeLayerFactory.makeContainer(shape, bounds: CGRect(x: 0, y: 0, width: 128, height: 80), scale: 1)
            XCTAssertEqual(node.opacity, 0.5)
            XCTAssertTrue(node.allowsGroupOpacity)
            let shaft = node.sublayers?.first as? CAShapeLayer
            let head = node.sublayers?.last as? CAShapeLayer
            XCTAssertEqual(shaft?.strokeColor?.alpha, 1)
            XCTAssertEqual(head?.fillColor?.alpha, 1)
        }
    }

    // contract: C-TOOL-2,C-TOOL-3,C-TOOL-5
    func testOtherDragToolsCommitGeometryAndPreserveStyle() async {
        await MainActor.run {
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            let canvas = AnnotationCanvasView(store: store, history: history, displayID: "A")
            let original = canvas.currentStyle
            for tool in [DrawingTool.rectangle, .ellipse, .pen] {
                canvas.currentTool = tool
                canvas.begin(at: NSPoint(x: 80, y: 70))
                canvas.currentStyle = Style.make(color: Swatches.all[1], opacity: 1, weight: 8, fontSize: 24)
                canvas.update(to: NSPoint(x: 60, y: 40))
                canvas.end(at: NSPoint(x: 20, y: 10))
                canvas.currentStyle = original
            }
            let shapes = store.shapes(for: "A")
            XCTAssertEqual(shapes.count, 3)
            XCTAssertTrue(shapes.allSatisfy { $0.style == original })
            if case let .rectangle(_, _, bounds) = shapes[0] {
                XCTAssertEqual(bounds, Rect2(x: 20, y: 10, width: 60, height: 60))
            } else { XCTFail("Expected rectangle") }
            if case let .ellipse(_, _, bounds) = shapes[1] {
                XCTAssertEqual(bounds, Rect2(x: 20, y: 10, width: 60, height: 60))
            } else { XCTFail("Expected ellipse") }
            if case let .pen(_, _, points) = shapes[2] {
                XCTAssertEqual(points, [Vec2(x: 80, y: 70), Vec2(x: 60, y: 40), Vec2(x: 20, y: 10)])
            } else { XCTFail("Expected pen") }
            history.undo()
            XCTAssertEqual(store.shapes(for: "A").count, 2)
        }
    }

    // contract: C-TOOL-2,C-TOOL-3
    func testRectangleEllipsePenAndTextRenderPixels() async throws {
        try await MainActor.run {
            let style = Style.make(color: Swatches.all[0], opacity: 1, weight: 4, fontSize: 24)
            let bounds = Rect2(x: 20, y: 15, width: 80, height: 50)
            let rectangle = Shape.rectangle(id: UUID(), style: style, bounds: bounds)
            let ellipse = Shape.ellipse(id: UUID(), style: style, bounds: bounds)
            let dot = Shape.pen(id: UUID(), style: style, points: [Vec2(x: 40, y: 40)])
            let text = Shape.text(id: UUID(), style: style, position: Vec2(x: 20, y: 20), text: "Drona")
            let rectPixels = try pixels(rectangle)
            XCTAssertGreaterThan(alpha(rectPixels, x: 20, y: 40), 240)
            XCTAssertEqual(alpha(rectPixels, x: 60, y: 40), 0)
            let ellipsePixels = try pixels(ellipse)
            XCTAssertGreaterThan(alpha(ellipsePixels, x: 60, y: 15), 200)
            XCTAssertEqual(alpha(ellipsePixels, x: 60, y: 40), 0)
            XCTAssertGreaterThan(alpha(try pixels(dot), x: 40, y: 40), 200)
            let textPixels = try pixels(text)
            XCTAssertGreaterThan(stride(from: 3, to: textPixels.count, by: 4).filter { textPixels[$0] > 0 }.count, 20)
        }
    }

    func testPixelMaskIsTransparentAndKeepsOtherInk() async throws {
        try await MainActor.run {
            let style = Style.make(color: Swatches.all[0], opacity: 1, weight: 6, fontSize: 24)
            let line = Shape.pen(id: UUID(), style: style, points: [Vec2(x: 10, y: 25), Vec2(x: 110, y: 25)])
            let erased = line.addingErasedSegments([
                ErasedSegment(start: Vec2(x: 40, y: 25), end: Vec2(x: 60, y: 25), radius: 10),
                ErasedSegment(start: Vec2(x: 55, y: 25), end: Vec2(x: 65, y: 25), radius: 10)
            ])
            let original = try pixels(line)
            let result = try pixels(erased)
            XCTAssertGreaterThan(alpha(original, x: 50, y: 54), 200)
            XCTAssertEqual(alpha(result, x: 50, y: 54), 0)
            XCTAssertEqual(alpha(result, x: 60, y: 54), 0)
            XCTAssertGreaterThan(alpha(result, x: 95, y: 54), 200)
        }
    }

    func testPixelMasksCutAllShapeTypesAtBothScales() async throws {
        try await MainActor.run {
            let style = Style.make(color: Swatches.all[0], opacity: 1, weight: 6, fontSize: 24)
            let bounds = Rect2(x: 20, y: 15, width: 80, height: 50)
            let shapes: [Shape] = [
                .arrow(id: UUID(), style: style, start: Vec2(x: 20, y: 25), end: Vec2(x: 100, y: 55)),
                .rectangle(id: UUID(), style: style, bounds: bounds),
                .ellipse(id: UUID(), style: style, bounds: bounds),
                .pen(id: UUID(), style: style, points: [Vec2(x: 10, y: 25), Vec2(x: 110, y: 25)]),
                .text(id: UUID(), style: style, position: Vec2(x: 20, y: 20), text: "Drona")
            ]
            for shape in shapes {
                let base = try pixels(shape)
                let index = try XCTUnwrap((0..<(128 * 80)).first { base[$0 * 4 + 3] > 240 })
                let x = index % 128
                let y = index / 128
                let center = Vec2(x: Double(x) + 0.5, y: 79.5 - Double(y))
                let erased = shape.addingErasedSegments([ErasedSegment(start: center, end: center, radius: 10)])
                for scale in [1, 2] {
                    let result = try pixels(erased, scale: scale)
                    let offset = ((y * scale) * 128 * scale + x * scale) * 4 + 3
                    XCTAssertEqual(result[offset], 0, "\(shape.original) at \(scale)x")
                    XCTAssertTrue(stride(from: 3, to: result.count, by: 4).contains { result[$0] > 200 })
                }
            }
        }
    }

    func testEraserHitGeometryRespectsOutlinesAndExistingCutouts() async throws {
        try await MainActor.run {
            let style = Style.make(color: Swatches.all[0], opacity: 1, weight: 4, fontSize: 24)
            let rectangle = Shape.rectangle(id: UUID(), style: style, bounds: Rect2(x: 20, y: 15, width: 80, height: 50))
            let bounds = CGRect(x: 0, y: 0, width: 128, height: 80)
            let interior = ShapeLayerFactory.eraserPath(ErasedSegment(start: Vec2(x: 60, y: 40),
                                                                       end: Vec2(x: 60, y: 40), radius: 10))
            let edge = ErasedSegment(start: Vec2(x: 20, y: 40), end: Vec2(x: 20, y: 40), radius: 10)
            let edgePath = ShapeLayerFactory.eraserPath(edge)
            XCTAssertFalse(ShapeLayerFactory.remainingInk(rectangle, bounds: bounds).intersects(interior))
            XCTAssertTrue(ShapeLayerFactory.remainingInk(rectangle, bounds: bounds).intersects(edgePath))
            let erased = rectangle.addingErasedSegments([edge])
            XCTAssertFalse(ShapeLayerFactory.intersectsRemainingInk(erased, path: edgePath, bounds: bounds))
            let text = Shape.text(id: UUID(), style: style, position: Vec2(x: 20, y: 20), text: "Drona")
            let ink = ShapeLayerFactory.remainingInk(text, bounds: bounds)
            XCTAssertFalse(ink.isEmpty)
            let image = try pixels(text)
            var covered = 0
            var opaque = 0
            for y in 0..<80 {
                for x in 0..<128 where alpha(image, x: x, y: y) > 240 {
                    opaque += 1
                    if ink.contains(CGPoint(x: Double(x) + 0.5, y: 79.5 - Double(y))) { covered += 1 }
                }
            }
            XCTAssertGreaterThan(opaque, 10)
            XCTAssertGreaterThan(Double(covered) / Double(opaque), 0.7)
        }
    }

    func testEraserGesturesUndoAndCancelOnCurrentDisplay() async {
        await MainActor.run {
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            let canvas = AnnotationCanvasView(store: store, history: history, displayID: "A")
            canvas.frame = NSRect(x: 0, y: 0, width: 128, height: 80)
            let style = canvas.currentStyle
            let lower = Shape.pen(id: UUID(), style: style, points: [Vec2(x: 10, y: 25), Vec2(x: 100, y: 25)])
            let upper = Shape.pen(id: UUID(), style: style, points: [Vec2(x: 10, y: 25), Vec2(x: 100, y: 25)])
            store.restore([lower, upper], for: "A")
            store.restore([lower], for: "B")
            canvas.currentTool = .eraser
            canvas.begin(at: NSPoint(x: 40, y: 25))
            canvas.end(at: NSPoint(x: 40, y: 25))
            XCTAssertEqual(store.shapes(for: "A"), [lower])
            history.undo()
            XCTAssertEqual(store.shapes(for: "A"), [lower, upper])
            canvas.eraserMode = .pixel
            canvas.begin(at: NSPoint(x: 40, y: 25))
            canvas.update(to: NSPoint(x: 70, y: 25))
            XCTAssertEqual(store.shapes(for: "A").map(\.erasedSegments.count), [2, 2])
            canvas.cancel()
            XCTAssertEqual(store.shapes(for: "A"), [lower, upper])
            canvas.begin(at: NSPoint(x: 40, y: 25))
            canvas.end(at: NSPoint(x: 70, y: 25))
            let erased = store.shapes(for: "A")
            XCTAssertEqual(erased.map(\.erasedSegments.count), [2, 2])
            history.undo()
            XCTAssertEqual(store.shapes(for: "A"), [lower, upper])
            history.redo()
            XCTAssertEqual(store.shapes(for: "A"), erased)
            XCTAssertEqual(store.shapes(for: "B"), [lower])
            canvas.begin(at: NSPoint(x: 40, y: 25))
            canvas.end(at: NSPoint(x: 40, y: 25))
            XCTAssertEqual(store.shapes(for: "A"), erased)
            history.undo()
            XCTAssertEqual(store.shapes(for: "A"), [lower, upper])
        }
    }

    func testPixelEraseInteriorIsNoOpAndToolChangeCancelsPreview() async {
        await MainActor.run {
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            let canvas = AnnotationCanvasView(store: store, history: history, displayID: "A")
            canvas.frame = NSRect(x: 0, y: 0, width: 128, height: 80)
            let rectangle = Shape.rectangle(id: UUID(), style: canvas.currentStyle,
                                            bounds: Rect2(x: 10, y: 10, width: 100, height: 60))
            store.restore([rectangle], for: "A")
            canvas.currentTool = .eraser
            canvas.eraserMode = .pixel
            canvas.begin(at: NSPoint(x: 60, y: 40))
            canvas.end(at: NSPoint(x: 60, y: 40))
            XCTAssertEqual(store.shapes(for: "A"), [rectangle])
            XCTAssertFalse(history.canUndo)
            canvas.begin(at: NSPoint(x: 10, y: 40))
            XCTAssertFalse(store.shapes(for: "A")[0].erasedSegments.isEmpty)
            canvas.currentTool = .pen
            XCTAssertEqual(store.shapes(for: "A"), [rectangle])
            XCTAssertFalse(history.canUndo)
        }
    }

    func testEraserHitsRenderedColorGlyphs() async throws {
        try await MainActor.run {
            let style = Style.make(color: Swatches.all[0], opacity: 1, weight: 4, fontSize: 24)
            for position in [Vec2(x: 20, y: 10), Vec2(x: 40, y: 35)] {
                let shape = Shape.text(id: UUID(), style: style, position: position, text: "😀")
                let image = try pixels(shape)
                let index = try XCTUnwrap((0..<(128 * 80)).first { image[$0 * 4 + 3] > 200 })
                let point = Vec2(x: Double(index % 128) + 0.5, y: 79.5 - Double(index / 128))
                let segment = ErasedSegment(start: point, end: point, radius: 3)
                XCTAssertTrue(ShapeLayerFactory.intersectsRemainingInk(shape, path: ShapeLayerFactory.eraserPath(segment),
                                                                       bounds: CGRect(x: 0, y: 0, width: 128, height: 80)))
            }
        }
    }

    func testSelfOverlappingPenUsesGroupOpacity() async throws {
        try await MainActor.run {
            let style = Style.make(color: Swatches.all[0], opacity: 0.5, weight: 8, fontSize: 24)
            let first = (0...44).map { Vec2(x: 20 + Double($0) * 2, y: 20 + Double($0) * 40 / 44) }
            let middle = (1...44).map { Vec2(x: 108 - Double($0) * 2, y: 60) }
            let last = (1...44).map { Vec2(x: 20 + Double($0) * 2, y: 60 - Double($0) * 40 / 44) }
            let shape = Shape.pen(id: UUID(), style: style, points: first + middle + last)
            let image = try pixels(shape)
            let single = alpha(image, x: 40, y: 29)
            let overlap = alpha(image, x: 64, y: 40)
            XCTAssertTrue((120...135).contains(single), "Single stroke alpha \(single)")
            XCTAssertLessThanOrEqual(abs(single - overlap), 2)
        }
    }

    func testUndoAmongTwoThousandMixedShapesKeepsOtherLayers() async throws {
        let (history, canvas, before) = await MainActor.run {
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            let canvas = AnnotationCanvasView(store: store, history: history, displayID: "A")
            let style = canvas.currentStyle
            let bounds = Rect2(x: 20, y: 10, width: 60, height: 40)
            for index in 0..<2000 {
                let shape: Shape
                switch index % 4 {
                case 0: shape = .rectangle(id: UUID(), style: style, bounds: bounds)
                case 1: shape = .ellipse(id: UUID(), style: style, bounds: bounds)
                case 2: shape = .pen(id: UUID(), style: style, points: [Vec2(x: 10, y: 10), Vec2(x: 50, y: 50)])
                default: shape = .text(id: UUID(), style: style, position: Vec2(x: 20, y: 20), text: "A")
                }
                history.execute(CommitShapeCommand(store: store, displayID: "A", shape: shape))
            }
            return (history, canvas, 2000)
        }
        try await waitForLayerCount(canvas, before)
        let original = await MainActor.run {
            (canvas.committedRoot.sublayers ?? []).dropLast().map(ObjectIdentifier.init)
        }
        await MainActor.run { history.undo() }
        try await waitForLayerCount(canvas, before - 1)
        await MainActor.run {
            let remaining = (canvas.committedRoot.sublayers ?? []).map(ObjectIdentifier.init)
            XCTAssertEqual(original, remaining)
            XCTAssertEqual(canvas.committedLayerAdditionCount, 2000)
        }
    }

    func testTextCommitCancelAndFocusLoss() async throws {
        try await MainActor.run {
            _ = NSApplication.shared
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            let canvas = AnnotationCanvasView(store: store, history: history, displayID: "A")
            canvas.currentTool = .text
            let window = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 200, height: 100),
                                  styleMask: [.borderless], backing: .buffered, defer: false)
            window.isReleasedWhenClosed = false
            defer { window.close() }
            window.contentView = canvas
            var editing: [Bool] = []
            canvas.onTextEditingChange = { editing.append($0) }

            canvas.begin(at: NSPoint(x: 10, y: 12))
            var field = try XCTUnwrap(canvas.subviews.first as? TextEntryField)
            let editor = try XCTUnwrap(field.currentEditor())
            editor.string = "Hello"
            XCTAssertTrue(field.control(field, textView: NSTextView(), doCommandBy: #selector(NSResponder.insertNewline(_:))))
            guard case let .text(_, _, position, text) = store.shapes(for: "A").first else {
                return XCTFail("Expected committed text")
            }
            XCTAssertEqual(position, Vec2(x: 10, y: 12))
            XCTAssertEqual(text, "Hello")
            XCTAssertEqual(editing, [true, false])

            canvas.begin(at: NSPoint(x: 20, y: 20))
            field = try XCTUnwrap(canvas.subviews.first as? TextEntryField)
            field.finish(commit: true)
            XCTAssertEqual(store.shapes(for: "A").count, 1)

            canvas.begin(at: NSPoint(x: 30, y: 30))
            field = try XCTUnwrap(canvas.subviews.first as? TextEntryField)
            try XCTUnwrap(field.currentEditor()).string = "discard"
            XCTAssertTrue(field.control(field, textView: NSTextView(), doCommandBy: #selector(NSResponder.cancelOperation(_:))))
            XCTAssertEqual(store.shapes(for: "A").count, 1)

            canvas.begin(at: NSPoint(x: 40, y: 40))
            field = try XCTUnwrap(canvas.subviews.first as? TextEntryField)
            try XCTUnwrap(field.currentEditor()).string = "focus loss"
            field.controlTextDidEndEditing(Notification(name: NSControl.textDidEndEditingNotification))
            XCTAssertEqual(store.shapes(for: "A").count, 2)
            history.undo()
            XCTAssertEqual(store.shapes(for: "A").count, 1)
        }
    }

    @MainActor
    private func pixels(_ shape: Shape, scale: Int = 1) throws -> [UInt8] {
        let width = 128 * scale
        let height = 80 * scale
        let context = try XCTUnwrap(CGContext(data: nil, width: width, height: height, bitsPerComponent: 8,
                                              bytesPerRow: width * 4,
                                              space: try XCTUnwrap(CGColorSpace(name: CGColorSpace.sRGB)),
                                              bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
        context.scaleBy(x: CGFloat(scale), y: CGFloat(scale))
        ShapeLayerFactory.makeContainer(shape, bounds: CGRect(x: 0, y: 0, width: 128, height: 80),
                                        scale: CGFloat(scale)).render(in: context)
        let buffer = try XCTUnwrap(context.data).assumingMemoryBound(to: UInt8.self)
        return Array(UnsafeBufferPointer(start: buffer, count: width * height * 4))
    }

    private func alpha(_ pixels: [UInt8], x: Int, y: Int) -> Int {
        Int(pixels[(y * 128 + x) * 4 + 3])
    }

    private func waitForLayerCount(_ canvas: AnnotationCanvasView, _ count: Int) async throws {
        for _ in 0..<100 {
            if await MainActor.run(body: { canvas.committedRoot.sublayers?.count ?? 0 }) == count {
                return
            }
            try await Task.sleep(nanoseconds: 10_000_000)
        }
        XCTFail("Timed out waiting for \(count) committed layers")
    }

    @MainActor
    private func assertGolden(_ context: CGContext, scale: Int) throws {
        let width = 128 * scale
        let height = 80 * scale
        let colorSpace = try XCTUnwrap(CGColorSpace(name: CGColorSpace.sRGB))
        let actual = try XCTUnwrap(context.data).assumingMemoryBound(to: UInt8.self)
        let url = try XCTUnwrap(Bundle(for: Self.self).url(forResource: "arrow-\(scale)x", withExtension: "png"))
        let image = try XCTUnwrap(NSImage(contentsOf: url)?.cgImage(forProposedRect: nil, context: nil, hints: nil))
        let reference = try XCTUnwrap(CGContext(data: nil, width: width, height: height, bitsPerComponent: 8,
                                                bytesPerRow: width * 4, space: colorSpace,
                                                bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
        reference.draw(image, in: CGRect(x: 0, y: 0, width: width, height: height))
        let expected = try XCTUnwrap(reference.data).assumingMemoryBound(to: UInt8.self)
        var differentPixels = 0
        for pixel in 0..<(width * height) {
            if (0..<4).contains(where: { abs(Int(actual[pixel * 4 + $0]) - Int(expected[pixel * 4 + $0])) > 20 }) {
                differentPixels += 1
            }
        }
        XCTAssertLessThanOrEqual(differentPixels, width * height / 200, "Scale \(scale)x")
    }
}
