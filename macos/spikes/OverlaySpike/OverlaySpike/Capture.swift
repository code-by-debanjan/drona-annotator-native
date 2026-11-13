import AppKit
import ScreenCaptureKit

enum CaptureError: Error {
    case displayNotFound
    case windowNotFound
    case encoding
}

enum Capture {
    static func capture(displayID: CGDirectDisplayID, excluding numbers: Set<CGWindowID>) async throws -> CGImage {
        let content = try await SCShareableContent.excludingDesktopWindows(false, onScreenWindowsOnly: true)
        guard let display = content.displays.first(where: { $0.displayID == displayID }) else {
            throw CaptureError.displayNotFound
        }
        let windows = content.windows.filter { numbers.contains($0.windowID) }
        guard Set(windows.map(\.windowID)) == numbers else {
            throw CaptureError.windowNotFound
        }
        let filter = SCContentFilter(display: display, excludingWindows: windows)
        let configuration = SCStreamConfiguration()
        configuration.width = CGDisplayPixelsWide(displayID)
        configuration.height = CGDisplayPixelsHigh(displayID)
        configuration.showsCursor = false
        return try await SCScreenshotManager.captureImage(contentFilter: filter, configuration: configuration)
    }
}
