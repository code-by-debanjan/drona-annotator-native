import AppKit
import CoreVideo
import DronaCore
import IOSurface
@testable import DronaAnnotator
import XCTest

final class FrozenBackgroundServiceTests: XCTestCase {
    @MainActor
    func testLiveWinsAndFailureFallsBackToFrozenWithoutStaleFrames() async throws {
        let harness = FrozenHarness()
        var sources: [String: FakeLiveSource] = [:]
        var liveFrames: [String: LiveFrame] = [:]
        var livePending: [String: Bool] = [:]
        var liveAuthorizations = 0
        let frozen = harness.makeService()
        let live = LiveBackgroundService(displays: { harness.displays }, authorize: { liveAuthorizations += 1 },
                                         makeSource: { FakeLiveSource(registry: { sources[$0] = $1 }) },
                                         pending: { livePending[$0] = $1 },
                                         setFrame: { id, frame in liveFrames[id] = frame })
        let service = DrawingBackgroundService(frozen: frozen, live: live, liveEnabled: true)
        var failures = 0
        service.onLiveFailure = { _, _ in failures += 1 }
        service.begin()
        XCTAssertEqual(liveAuthorizations, 1)
        XCTAssertEqual(harness.authorizationCount, 0)
        try await wait { sources.count == 2 }
        let a = try XCTUnwrap(sources["A"])
        let b = try XCTUnwrap(sources["B"])
        a.emit(try liveFrame())
        XCTAssertNotNil(liveFrames["A"])
        XCTAssertEqual(livePending["A"], false)
        harness.displays.removeAll { $0.id == "B" }
        service.reconcile()
        XCTAssertEqual(b.stops, 1)
        b.emit(try liveFrame())
        XCTAssertNil(liveFrames["B"])
        a.fail(ScreenRecordingError.displayUnavailable)
        XCTAssertEqual(failures, 1)
        XCTAssertFalse(live.isAvailable)
        XCTAssertNil(liveFrames["A"])
        XCTAssertEqual(a.stops, 1)
        a.emit(try liveFrame())
        a.fail(ScreenRecordingError.displayUnavailable)
        XCTAssertNil(liveFrames["A"])
        XCTAssertEqual(failures, 1)
        try await wait { harness.continuations.count == 1 }
        harness.complete("A", result: .success(try image()))
        try await wait { harness.pending["A"] == false }
        service.end()
        XCTAssertEqual(harness.hasImage["A"], false)
    }

    @MainActor
    func testLiveTimeoutFallsBackToTransparentAndCanBeRetried() async throws {
        let harness = FrozenHarness()
        harness.displays.removeAll { $0.id == "B" }
        var sources: [String: FakeLiveSource] = [:]
        var pending: [String: Bool] = [:]
        let frozen = harness.makeService()
        frozen.setEnabled(false)
        let live = LiveBackgroundService(displays: { harness.displays }, authorize: {},
                                         makeSource: { FakeLiveSource(registry: { sources[$0] = $1 }) },
                                         pending: { pending[$0] = $1 }, setFrame: { _, _ in },
                                         firstFrameTimeout: 20_000_000)
        let service = DrawingBackgroundService(frozen: frozen, live: live, liveEnabled: true)
        var failures = 0
        service.onLiveFailure = { _, _ in failures += 1 }
        service.begin()
        try await wait { failures == 1 }
        XCTAssertEqual(pending["A"], false)
        XCTAssertEqual(harness.authorizationCount, 0)
        XCTAssertEqual(sources["A"]?.stops, 1)
        service.setLive(false)
        service.setLive(true)
        try await wait { sources["A"]?.stops == 0 }
        try XCTUnwrap(sources["A"]).emit(liveFrame())
        try await Task.sleep(nanoseconds: 50_000_000)
        XCTAssertTrue(live.isAvailable)
        XCTAssertEqual(failures, 1)
        service.end()
        XCTAssertEqual(sources["A"]?.stops, 1)
    }

    @MainActor
    func testLiveAuthorizationReentrancyDoesNotStartAfterExit() {
        let harness = FrozenHarness()
        var created = 0
        var service: LiveBackgroundService?
        service = LiveBackgroundService(displays: { harness.displays },
                                        authorize: { service?.end() },
                                        makeSource: { created += 1; return FakeLiveSource(registry: { _, _ in }) },
                                        pending: { _, _ in }, setFrame: { _, _ in })
        service?.begin()
        XCTAssertEqual(created, 0)
    }

    @MainActor
    func testDeniedLivePermissionDoesNotImmediatelyPromptAgainForFreeze() async throws {
        let harness = FrozenHarness()
        harness.displays.removeAll { $0.id == "B" }
        let frozen = harness.makeService()
        let live = LiveBackgroundService(displays: { harness.displays },
                                         authorize: { throw ScreenRecordingError.permissionDenied },
                                         makeSource: { FakeLiveSource(registry: { _, _ in }) },
                                         pending: { _, _ in }, setFrame: { _, _ in })
        let service = DrawingBackgroundService(frozen: frozen, live: live, liveEnabled: true)
        var fallbackAttempted: Bool?
        service.onLiveFailure = { _, attempted in fallbackAttempted = attempted }
        service.begin()
        XCTAssertEqual(fallbackAttempted, false)
        XCTAssertEqual(harness.authorizationCount, 0)
        service.setFrozen(false)
        service.setFrozen(true)
        try await wait { harness.continuations.count == 1 }
        harness.complete("A", result: .success(try image()))
        try await wait { harness.pending["A"] == false }
        service.end()
    }

    @MainActor
    func testBoardOnlyLiveSessionDoesNotAuthorizeOrStart() {
        let harness = FrozenHarness()
        harness.displays.removeAll()
        var authorizations = 0
        var sources = 0
        let live = LiveBackgroundService(displays: { harness.displays }, authorize: { authorizations += 1 },
                                         makeSource: { sources += 1; return FakeLiveSource(registry: { _, _ in }) },
                                         pending: { _, _ in }, setFrame: { _, _ in })
        live.begin()
        XCTAssertEqual(authorizations, 0)
        XCTAssertEqual(sources, 0)
        live.end()
    }

    @MainActor
    func testLiveSurfaceIsDisplayedAndReleased() throws {
        let canvas = AnnotationCanvasView(store: DisplayCanvasStore(), history: UndoCoordinator(), displayID: "A")
        let frame = try liveFrame()
        canvas.setLiveBackground(frame)
        let layer = try XCTUnwrap(canvas.layer?.sublayers?.first)
        XCTAssertTrue((layer.contents as? IOSurface) === frame.surface)
        canvas.setLiveBackground(nil)
        XCTAssertNil(layer.contents)
    }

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

    private func liveFrame() throws -> LiveFrame {
        var buffer: CVPixelBuffer?
        let attributes = [kCVPixelBufferIOSurfacePropertiesKey: [:]] as CFDictionary
        XCTAssertEqual(CVPixelBufferCreate(nil, 10, 8, kCVPixelFormatType_32BGRA, attributes, &buffer), kCVReturnSuccess)
        let pixelBuffer = try XCTUnwrap(buffer)
        let surface = try XCTUnwrap(CVPixelBufferGetIOSurface(pixelBuffer)?.takeUnretainedValue())
        return LiveFrame(pixelBuffer: pixelBuffer, surface: unsafeBitCast(surface, to: IOSurface.self), scale: 1)
    }
}

@MainActor
private final class FakeLiveSource: LiveCaptureSource {
    private let registry: (String, FakeLiveSource) -> Void
    private var frame: (@MainActor (LiveFrame) -> Void)?
    private var failure: (@MainActor (Error) -> Void)?
    private(set) var stops = 0
    init(registry: @escaping (String, FakeLiveSource) -> Void) { self.registry = registry }
    func start(display: DisplayInfo, frame: @escaping @MainActor (LiveFrame) -> Void,
               failure: @escaping @MainActor (Error) -> Void) async throws {
        self.frame = frame
        self.failure = failure
        registry(display.id, self)
    }
    func stop() { stops += 1 }
    func emit(_ value: LiveFrame) { frame?(value) }
    func fail(_ error: Error) { failure?(error) }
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
