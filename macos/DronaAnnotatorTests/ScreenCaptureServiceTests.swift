import AppKit
import DronaCore
@testable import DronaAnnotator
import XCTest

final class ScreenCaptureServiceTests: XCTestCase {
    @MainActor
    func testPermissionExplainsBeforeRequestAndHonorsDecline() throws {
        var calls: [String] = []
        var granted = false
        let permission = ScreenRecordingPermission(
            preflight: { calls.append("check"); return granted },
            request: { calls.append("request"); granted = true; return true },
            explain: { calls.append("explain"); return .continueRequest },
            openSettings: { XCTFail("Unexpected settings"); return true }
        )
        try permission.ensureAccess()
        XCTAssertEqual(calls, ["check", "explain", "request", "check"])
        calls.removeAll()
        try permission.ensureAccess()
        XCTAssertEqual(calls, ["check"])

        let declined = ScreenRecordingPermission(preflight: { false },
                                                   request: { XCTFail("Requested without consent"); return true },
                                                   explain: { .notNow }, openSettings: { true })
        XCTAssertThrowsError(try declined.ensureAccess()) { XCTAssertTrue($0 is ScreenRecordingError) }
        let denied = ScreenRecordingPermission(preflight: { false }, request: { false },
                                                explain: { .continueRequest }, openSettings: { true })
        XCTAssertThrowsError(try denied.ensureAccess()) { XCTAssertEqual($0.localizedDescription, ScreenRecordingError.permissionDenied.localizedDescription) }
        let settings = ScreenRecordingPermission(preflight: { false }, request: { XCTFail("Unexpected request"); return true },
                                                  explain: { .settings }, openSettings: { false })
        XCTAssertThrowsError(try settings.ensureAccess()) { XCTAssertEqual($0.localizedDescription, ScreenRecordingError.settingsUnavailable.localizedDescription) }
    }

    @MainActor
    func testCaptureChecksPermissionAndUsesDisplayBackingDimensions() async throws {
        let image = try makeImage(width: 200, height: 160)
        let backend = FakeDisplayCapture(image: image)
        let permission = FakePermission()
        let display = DisplayInfo(id: "A", name: "Screen", bounds: Rect2(x: 0, y: 0, width: 100, height: 80),
                                  scale: 2, isPrimary: true)
        let service = ScreenCaptureService(permission: permission, backend: backend, resolveDisplay: { _ in 123 })
        let result = try await service.capture(display)
        XCTAssertEqual(permission.calls, 1)
        XCTAssertEqual(backend.calls, 1)
        XCTAssertEqual(backend.id, 123)
        XCTAssertEqual(backend.width, 200)
        XCTAssertEqual(backend.height, 160)
        XCTAssertEqual(result.scale, 2)

        permission.error = ScreenRecordingError.permissionDenied
        do {
            _ = try await service.capture(display)
            XCTFail("Expected permission failure")
        } catch { XCTAssertEqual(error.localizedDescription, ScreenRecordingError.permissionDenied.localizedDescription) }
        XCTAssertEqual(backend.calls, 1)
    }

    @MainActor
    func testDisplayRemovalAndExclusionFailureAreReported() async throws {
        let backend = FakeDisplayCapture(image: try makeImage(width: 100, height: 80))
        let permission = FakePermission()
        let display = DisplayInfo(id: "A", name: "Screen", bounds: Rect2(x: 0, y: 0, width: 100, height: 80),
                                  scale: 1, isPrimary: true)
        var resolutions = 0
        let removed = ScreenCaptureService(permission: permission, backend: backend, resolveDisplay: { _ in
            resolutions += 1
            return resolutions == 1 ? 123 : nil
        })
        do {
            _ = try await removed.capture(display)
            XCTFail("Expected disconnected display")
        } catch { XCTAssertEqual(error.localizedDescription, ScreenRecordingError.displayUnavailable.localizedDescription) }
        XCTAssertEqual(backend.calls, 0)
        backend.error = ScreenRecordingError.exclusionUnavailable
        let service = ScreenCaptureService(permission: permission, backend: backend, resolveDisplay: { _ in 123 })
        do {
            _ = try await service.capture(display)
            XCTFail("Expected exclusion failure")
        } catch { XCTAssertEqual(error.localizedDescription, ScreenRecordingError.exclusionUnavailable.localizedDescription) }
    }

    @MainActor
    func testDeniedCaptureDoesNotWriteOrCompose() async throws {
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        defer { try? FileManager.default.removeItem(at: directory) }
        let backend = FakeDisplayCapture(image: try makeImage(width: 100, height: 80))
        let permission = FakePermission()
        permission.error = ScreenRecordingError.permissionDenied
        let capture = ScreenCaptureService(permission: permission, backend: backend, resolveDisplay: { _ in 123 })
        let exporter = ExportService(capture: capture, compositor: LayerExportCompositor(), paths: CaptureTestPaths(directory: directory))
        let display = DisplayInfo(id: "A", name: "Screen", bounds: Rect2(x: 0, y: 0, width: 100, height: 80),
                                  scale: 1, isPrimary: true)
        do {
            _ = try await exporter.save(display: display, shapes: [])
            XCTFail("Expected permission failure")
        } catch { XCTAssertEqual(error.localizedDescription, ScreenRecordingError.permissionDenied.localizedDescription) }
        let clipboard = UnusedClipboard()
        do {
            try await exporter.copy(display: display, shapes: [], clipboard: clipboard)
            XCTFail("Expected permission failure")
        } catch { XCTAssertEqual(error.localizedDescription, ScreenRecordingError.permissionDenied.localizedDescription) }
        XCTAssertFalse(clipboard.called)
        XCTAssertEqual(backend.calls, 0)
        XCTAssertFalse(FileManager.default.fileExists(atPath: directory.path))
    }

    private func makeImage(width: Int, height: Int) throws -> CGImage {
        let context = try XCTUnwrap(CGContext(data: nil, width: width, height: height, bitsPerComponent: 8,
                                             bytesPerRow: 0, space: XCTUnwrap(CGColorSpace(name: CGColorSpace.sRGB)),
                                             bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
        return try XCTUnwrap(context.makeImage())
    }
}

@MainActor
private final class UnusedClipboard: ClipboardWriting {
    var called = false
    func write(png: Data, tiff: Data) -> Bool { called = true; return true }
}

private struct CaptureTestPaths: AppPathsProviding {
    let directory: URL
    func exportsDirectory() throws -> URL { directory }
}

@MainActor
private final class FakePermission: ScreenRecordingAuthorizing {
    var calls = 0
    var error: Error?
    func ensureAccess() throws {
        calls += 1
        if let error { throw error }
    }
}

@MainActor
private final class FakeDisplayCapture: DisplayCaptureBackend {
    let image: CGImage
    var calls = 0
    var id: CGDirectDisplayID = 0
    var width = 0
    var height = 0
    var error: Error?
    init(image: CGImage) { self.image = image }
    func capture(displayID: CGDirectDisplayID, width: Int, height: Int) async throws -> CGImage {
        calls += 1
        self.id = displayID
        self.width = width
        self.height = height
        if let error { throw error }
        return image
    }
}
