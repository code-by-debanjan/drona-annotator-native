import AppKit
import DronaCore
@testable import DronaAnnotator
import XCTest

final class AnnotationCanvasViewTests: XCTestCase {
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
            let before = (canvas.layer?.sublayers?.first?.sublayers ?? []).map(ObjectIdentifier.init)
            return (store, history, canvas, before)
        }
        await MainActor.run {
            XCTAssertEqual(canvas.committedLayerAdditionCount, 50)
            canvas.begin(at: NSPoint(x: 20, y: 40))
            for x in 21...100 { canvas.update(to: NSPoint(x: x, y: 60)) }
            XCTAssertEqual(canvas.committedLayerAdditionCount, 50)
            XCTAssertEqual(canvas.layer?.sublayers?.first?.sublayers?.count, 50)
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
            let after = canvas.layer?.sublayers?.first?.sublayers ?? []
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
            XCTAssertTrue((canvas.layer?.sublayers?.last?.sublayers ?? []).isEmpty)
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
                let node = ShapeLayerFactory.makeArrow(shape, bounds: CGRect(x: 0, y: 0, width: 128, height: 80),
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
            let node = ShapeLayerFactory.makeArrow(shape, bounds: CGRect(x: 0, y: 0, width: 128, height: 80), scale: 1)
            XCTAssertEqual(node.opacity, 0.5)
            XCTAssertTrue(node.allowsGroupOpacity)
            let shaft = node.sublayers?.first as? CAShapeLayer
            let head = node.sublayers?.last as? CAShapeLayer
            XCTAssertEqual(shaft?.strokeColor?.alpha, 1)
            XCTAssertEqual(head?.fillColor?.alpha, 1)
        }
    }

    private func waitForLayerCount(_ canvas: AnnotationCanvasView, _ count: Int) async throws {
        for _ in 0..<100 {
            if await MainActor.run(body: { canvas.layer?.sublayers?.first?.sublayers?.count ?? 0 }) == count {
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
