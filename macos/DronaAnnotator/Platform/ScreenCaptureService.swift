import AppKit
import CoreVideo
import DronaCore
import ScreenCaptureKit

@MainActor
protocol DisplayCaptureBackend {
    func capture(displayID: CGDirectDisplayID, width: Int, height: Int) async throws -> CGImage
}

@MainActor
struct SystemDisplayCapture: DisplayCaptureBackend {
    func capture(displayID: CGDirectDisplayID, width: Int, height: Int) async throws -> CGImage {
        let content = try await SCShareableContent.excludingDesktopWindows(false, onScreenWindowsOnly: false)
        guard let display = content.displays.first(where: { $0.displayID == displayID }) else {
            throw ScreenRecordingError.displayUnavailable
        }
        let ownApps = content.applications.filter { $0.processID == ProcessInfo.processInfo.processIdentifier }
        guard !ownApps.isEmpty else { throw ScreenRecordingError.exclusionUnavailable }
        let filter = SCContentFilter(display: display, excludingApplications: ownApps, exceptingWindows: [])
        let configuration = SCStreamConfiguration()
        configuration.width = width
        configuration.height = height
        configuration.pixelFormat = kCVPixelFormatType_32BGRA
        configuration.showsCursor = false
        return try await SCScreenshotManager.captureImage(contentFilter: filter, configuration: configuration)
    }
}

@MainActor
final class ScreenCaptureService: ScreenCapturing {
    private let permission: any ScreenRecordingAuthorizing
    private let backend: any DisplayCaptureBackend
    private let resolveDisplay: (DisplayInfo) -> CGDirectDisplayID?

    convenience init(permission: any ScreenRecordingAuthorizing,
                     resolveDisplay: @escaping (DisplayInfo) -> CGDirectDisplayID?) {
        self.init(permission: permission, backend: SystemDisplayCapture(), resolveDisplay: resolveDisplay)
    }

    init(permission: any ScreenRecordingAuthorizing, backend: any DisplayCaptureBackend,
         resolveDisplay: @escaping (DisplayInfo) -> CGDirectDisplayID?) {
        self.permission = permission
        self.backend = backend
        self.resolveDisplay = resolveDisplay
    }

    func capture(_ display: DisplayInfo) async throws -> CapturedImage {
        guard resolveDisplay(display) != nil else { throw ScreenRecordingError.displayUnavailable }
        try permission.ensureAccess()
        try Task.checkCancellation()
        return try await captureAuthorized(display)
    }

    func captureAuthorized(_ display: DisplayInfo) async throws -> CapturedImage {
        guard let id = resolveDisplay(display) else { throw ScreenRecordingError.displayUnavailable }
        let widthValue = (display.bounds.width * display.scale).rounded()
        let heightValue = (display.bounds.height * display.scale).rounded()
        guard display.scale.isFinite, display.scale > 0, widthValue.isFinite, heightValue.isFinite,
              widthValue > 0, heightValue > 0,
              widthValue <= Double(Int32.max), heightValue <= Double(Int32.max) else {
            throw ScreenRecordingError.displayUnavailable
        }
        let width = Int(widthValue)
        let height = Int(heightValue)
        let image = try await backend.capture(displayID: id, width: width, height: height)
        return CapturedImage(image: image, scale: display.scale)
    }
}
