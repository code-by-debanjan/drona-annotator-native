import AppKit
import DronaCore
@testable import DronaAnnotator
import XCTest

final class FrozenBackgroundServiceTests: XCTestCase {
    @MainActor
    func testExcludedBoardDisplayReleasesPendingAndSkipsAuthorizationWhenAlone() async throws {
        let harness = FrozenHarness()
        let service = harness.makeService()
        service.beginDrawing()
        try await wait { harness.continuations.count == 2 }
        harness.complete("A", result: .success(try image()))
        harness.complete("B", result: .success(try image()))
        try await wait { harness.hints == 1 }
        harness.displays.removeAll { $0.id == "A" }
        service.reconcile()
        XCTAssertEqual(harness.hasImage["A"], false)
        XCTAssertEqual(harness.pending["A"], false)
        try await wait { harness.continuations.count == 1 }
        harness.complete("B", result: .success(try image()))
        try await wait { harness.pending["B"] == false }
        harness.displays.removeAll()
        let authorizations = harness.authorizationCount
        service.reconcile()
        XCTAssertEqual(harness.hasImage["B"], false)
        XCTAssertEqual(harness.pending["B"], false)
        try await Task.sleep(nanoseconds: 20_000_000)
        XCTAssertEqual(harness.authorizationCount, authorizations)
        service.endDrawing()
    }

    // contract: C-FRZ-1,C-FRZ-2
    // contract: C-FRZ-3
    @MainActor
    func testParallelFramesGateInputAndLateResultsCannotReturnAfterExit() async throws {
        let harness = FrozenHarness()
        let service = harness.makeService()
        service.beginDrawing()
        XCTAssertEqual(harness.pending["A"], true)
        XCTAssertEqual(harness.pending["B"], true)
        try await wait { harness.continuations.count == 2 }
        harness.complete("A", result: .success(try image()))
        try await wait { harness.pending["A"] == false }
        XCTAssertTrue(harness.hasImage["A"] == true)
        XCTAssertTrue(harness.pending["B"] == true)
        harness.complete("B", result: .success(try image()))
        try await wait { harness.hints == 1 }
        XCTAssertEqual(harness.pending["B"], false)
        service.refresh()
        XCTAssertEqual(harness.pending["A"], true)
        XCTAssertEqual(harness.hasImage["A"], false)
        try await wait { harness.continuations.count == 2 }
        service.endDrawing()
        XCTAssertEqual(harness.pending["A"], false)
        XCTAssertEqual(harness.pending["B"], false)
        harness.complete("A", result: .success(try image()))
        harness.complete("B", result: .success(try image()))
        try await Task.sleep(nanoseconds: 50_000_000)
        XCTAssertEqual(harness.hasImage["A"], false)
        XCTAssertEqual(harness.hasImage["B"], false)
        XCTAssertEqual(harness.hints, 1)
        XCTAssertEqual(harness.errors.count, 0)
    }

    @MainActor
    func testDeniedPermissionAndCaptureFailureRestoreInput() async throws {
        let harness = FrozenHarness()
        harness.authorizationError = ScreenRecordingError.permissionDenied
        let service = harness.makeService()
        service.beginDrawing()
        try await wait { !harness.errors.isEmpty }
        XCTAssertEqual(harness.pending["A"], false)
        XCTAssertEqual(harness.pending["B"], false)
        XCTAssertTrue(harness.continuations.isEmpty)
        service.setEnabled(false)
        harness.authorizationError = nil
        service.setEnabled(true)
        try await wait { harness.continuations.count == 2 }
        harness.complete("A", result: .failure(ScreenRecordingError.exclusionUnavailable))
        harness.complete("B", result: .failure(ScreenRecordingError.exclusionUnavailable))
        try await wait { harness.pending["A"] == false && harness.pending["B"] == false }
        XCTAssertEqual(harness.errors.count, 2)
        XCTAssertEqual(harness.hasImage["A"], false)
        XCTAssertEqual(harness.hasImage["B"], false)
        XCTAssertEqual(harness.hints, 0)
        service.endDrawing()
    }

    @MainActor
    func testDisablingDuringCaptureClearsAndIgnoresLateFrames() async throws {
        let harness = FrozenHarness()
        let service = harness.makeService()
        service.beginDrawing()
        try await wait { harness.continuations.count == 2 }
        service.setEnabled(false)
        harness.complete("A", result: .success(try image()))
        harness.complete("B", result: .success(try image()))
        try await Task.sleep(nanoseconds: 50_000_000)
        XCTAssertEqual(harness.pending["A"], false)
        XCTAssertEqual(harness.pending["B"], false)
        XCTAssertEqual(harness.hasImage["A"], false)
        XCTAssertEqual(harness.hasImage["B"], false)
        XCTAssertEqual(harness.hints, 0)
        service.endDrawing()
        service.beginDrawing()
        try await Task.sleep(nanoseconds: 20_000_000)
        XCTAssertTrue(harness.continuations.isEmpty)
        service.endDrawing()
    }

    @MainActor
    func testReconcileIgnoresRenameButRecapturesForScaleChange() async throws {
        let harness = FrozenHarness()
        let service = harness.makeService()
        service.beginDrawing()
        try await wait { harness.continuations.count == 2 }
        harness.complete("A", result: .success(try image()))
        harness.complete("B", result: .success(try image()))
        try await wait { harness.hints == 1 }
        harness.displays[0] = DisplayInfo(id: "A", name: "Renamed", bounds: harness.displays[0].bounds,
                                          scale: 1, isPrimary: true)
        service.reconcile()
        XCTAssertTrue(harness.continuations.isEmpty)
        harness.displays[0] = DisplayInfo(id: "A", name: "Renamed", bounds: harness.displays[0].bounds,
                                          scale: 2, isPrimary: true)
        service.reconcile()
        XCTAssertEqual(harness.pending["A"], true)
        XCTAssertEqual(harness.hasImage["A"], false)
        try await wait { harness.continuations.count == 2 }
        service.endDrawing()
        harness.complete("A", result: .success(try image()))
        harness.complete("B", result: .success(try image()))
    }

    @MainActor
    func testNativeOverlayBlocksInputWhilePendingAndReleasesImage() throws {
        let canvas = AnnotationCanvasView(store: DisplayCanvasStore(), history: UndoCoordinator(), displayID: "A")
        let panel = OverlayPanel(frame: NSRect(x: 0, y: 0, width: 10, height: 8), canvas: canvas)
        defer { panel.close() }
        canvas.layoutSubtreeIfNeeded()
        panel.setDrawingEnabled(true)
        XCTAssertFalse(panel.ignoresMouseEvents)
        panel.setBackgroundPending(true)
        XCTAssertTrue(panel.ignoresMouseEvents)
        let capture = try image()
        panel.setFrozenBackground(capture)
        let layer = try XCTUnwrap(panel.contentView?.layer?.sublayers?.first)
        XCTAssertNotNil(layer.contents)
        let context = try XCTUnwrap(CGContext(data: nil, width: 10, height: 8, bitsPerComponent: 8,
                                             bytesPerRow: 40, space: XCTUnwrap(CGColorSpace(name: CGColorSpace.sRGB)),
                                             bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
        try XCTUnwrap(panel.contentView?.layer).render(in: context)
        let expected = try XCTUnwrap(CGContext(data: nil, width: 10, height: 8, bitsPerComponent: 8,
                                              bytesPerRow: 40, space: XCTUnwrap(CGColorSpace(name: CGColorSpace.sRGB)),
                                              bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
        expected.draw(capture.image, in: CGRect(x: 0, y: 0, width: 10, height: 8))
        let pixels = try XCTUnwrap(context.data).assumingMemoryBound(to: UInt8.self)
        let reference = try XCTUnwrap(expected.data).assumingMemoryBound(to: UInt8.self)
        for offset in [0, 7 * 40] {
            for component in 0..<4 {
                XCTAssertEqual(pixels[offset + component], reference[offset + component], accuracy: 1)
            }

        }
        panel.setBackgroundPending(false)
        XCTAssertFalse(panel.ignoresMouseEvents)
        panel.setDrawingEnabled(false)
        panel.setFrozenBackground(nil)
        XCTAssertNil(layer.contents)
        XCTAssertTrue(panel.ignoresMouseEvents)
    }

    @MainActor
    func testNativeOverlayRendersAnnotationsOverFrozenPixels() throws {
        let store = DisplayCanvasStore()
        let style = Style.make(color: Swatches.all[3], opacity: 1, weight: 2, fontSize: 24)
        store.add(.rectangle(id: UUID(), style: style, bounds: Rect2(x: 2, y: 1, width: 5, height: 5)), to: "A")
        let canvas = AnnotationCanvasView(store: store, history: UndoCoordinator(), displayID: "A")
        let panel = OverlayPanel(frame: NSRect(x: 0, y: 0, width: 10, height: 8), canvas: canvas)
        defer { panel.close() }
        let capture = try image()
        panel.setFrozenBackground(capture)
        canvas.layoutSubtreeIfNeeded()
        let color = try XCTUnwrap(CGColorSpace(name: CGColorSpace.sRGB))
        let actual = try XCTUnwrap(CGContext(data: nil, width: 10, height: 8, bitsPerComponent: 8,
                                            bytesPerRow: 40, space: color,
                                            bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
        let reference = try XCTUnwrap(CGContext(data: nil, width: 10, height: 8, bitsPerComponent: 8,
                                               bytesPerRow: 40, space: color,
                                               bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
        try XCTUnwrap(panel.contentView?.layer).render(in: actual)
        reference.draw(capture.image, in: CGRect(x: 0, y: 0, width: 10, height: 8))
        let actualBytes = try XCTUnwrap(actual.data).assumingMemoryBound(to: UInt8.self)
        let referenceBytes = try XCTUnwrap(reference.data).assumingMemoryBound(to: UInt8.self)
        let changed = (0..<80).filter { pixel in
            (0..<3).contains { abs(Int(actualBytes[pixel * 4 + $0]) - Int(referenceBytes[pixel * 4 + $0])) > 20 }
        }
        XCTAssertGreaterThan(changed.count, 5)
        XCTAssertLessThan(changed.count, 70)
    }

    @MainActor
    private func wait(_ condition: () -> Bool) async throws {
        for _ in 0..<100 {
            if condition() { return }
            try await Task.sleep(nanoseconds: 10_000_000)
        }
        XCTFail("Timed out waiting for frozen background")
    }

    private func image() throws -> CapturedImage {
        let context = try XCTUnwrap(CGContext(data: nil, width: 10, height: 8, bitsPerComponent: 8,
                                             bytesPerRow: 0, space: XCTUnwrap(CGColorSpace(name: CGColorSpace.sRGB)),
                                             bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
        context.setFillColor(NSColor.red.cgColor)
        context.fill(CGRect(x: 0, y: 0, width: 10, height: 8))
        context.setFillColor(NSColor.blue.cgColor)
        context.fill(CGRect(x: 0, y: 0, width: 10, height: 4))
        return CapturedImage(image: try XCTUnwrap(context.makeImage()), scale: 1)
    }
}

@MainActor
private final class FrozenHarness {
    var displays = ["A", "B"].map {
        DisplayInfo(id: $0, name: $0, bounds: Rect2(x: 0, y: 0, width: 10, height: 8), scale: 1, isPrimary: $0 == "A")
    }
    var pending: [String: Bool] = [:]
    var hasImage: [String: Bool] = [:]
    var continuations: [String: CheckedContinuation<CapturedImage, Error>] = [:]
    var authorizationError: Error?
    var authorizationCount = 0
    var errors: [Error] = []
    var hints = 0

    func makeService() -> FrozenBackgroundService {
        FrozenBackgroundService(enabled: true, displays: { self.displays },
                                authorize: {
                                    self.authorizationCount += 1
                                    if let error = self.authorizationError { throw error }
                                },
                                capture: { display in
                                    try await withCheckedThrowingContinuation { self.continuations[display.id] = $0 }
                                },
                                pending: { self.pending[$0] = $1 },
                                setImage: { self.hasImage[$0] = $1 != nil },
                                failure: { self.errors.append($0) },
                                firstFrame: { self.hints += 1 })
    }

    func complete(_ id: String, result: Result<CapturedImage, Error>) {
        continuations.removeValue(forKey: id)?.resume(with: result)
    }
}
