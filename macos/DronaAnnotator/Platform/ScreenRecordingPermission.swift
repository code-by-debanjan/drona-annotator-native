import AppKit
import CoreGraphics

enum ScreenRecordingError: Error, LocalizedError {
    case cancelled, permissionDenied, settingsUnavailable, displayUnavailable, exclusionUnavailable

    var errorDescription: String? {
        switch self {
        case .cancelled: return "Screen capture was cancelled."
        case .permissionDenied:
            return "Screen Recording permission is required. If you just enabled it, restart Drona Annotator."
        case .settingsUnavailable: return "Could not open Screen Recording settings."
        case .displayUnavailable: return "The selected display is no longer available."
        case .exclusionUnavailable: return "Could not exclude Drona windows from screen capture."
        }
    }
}

@MainActor
protocol ScreenRecordingAuthorizing {
    func ensureAccess() throws
}

@MainActor
final class ScreenRecordingPermission: ScreenRecordingAuthorizing {
    enum Decision { case continueRequest, notNow, settings }

    private let preflight: () -> Bool
    private let request: () -> Bool
    private let explain: @MainActor () -> Decision
    private let openSettings: @MainActor () -> Bool

    init(preflight: @escaping () -> Bool = CGPreflightScreenCaptureAccess,
         request: @escaping () -> Bool = CGRequestScreenCaptureAccess,
         explain: @escaping @MainActor () -> Decision = ScreenRecordingPermission.explain,
         openSettings: @escaping @MainActor () -> Bool = ScreenRecordingPermission.openSettings) {
        self.preflight = preflight
        self.request = request
        self.explain = explain
        self.openSettings = openSettings
    }

    func ensureAccess() throws {
        guard !preflight() else { return }
        switch explain() {
        case .notNow: throw ScreenRecordingError.cancelled
        case .settings:
            guard openSettings() else { throw ScreenRecordingError.settingsUnavailable }
            throw ScreenRecordingError.permissionDenied
        case .continueRequest:
            guard request(), preflight() else { throw ScreenRecordingError.permissionDenied }
        }
    }

    private static func explain() -> Decision {
        let previous = NSWorkspace.shared.frontmostApplication
        let alert = NSAlert()
        alert.messageText = "Allow Screen Recording"
        alert.informativeText = "Drona needs Screen Recording access to save screenshots and show frozen or live backgrounds while drawing. You can turn these backgrounds off in Settings. Nothing is uploaded, and you can continue drawing without permission."
        alert.addButton(withTitle: "Continue")
        alert.addButton(withTitle: "Not now")
        alert.addButton(withTitle: "Open System Settings")
        alert.window.level = NSWindow.Level(rawValue: NSWindow.Level.statusBar.rawValue + 3)
        NSApp.activate(ignoringOtherApps: true)
        let response = alert.runModal()
        if NSApp.isActive, let previous, previous.processIdentifier != ProcessInfo.processInfo.processIdentifier,
           !previous.isTerminated, !previous.activate(options: []) {
            NSLog("Could not restore the previous application after the capture explanation")
        }
        switch response {
        case .alertFirstButtonReturn: return .continueRequest
        case .alertThirdButtonReturn: return .settings
        default: return .notNow
        }
    }

    static func openSettings() -> Bool {
        guard let url = URL(string: "x-apple.systempreferences:com.apple.preference.security?Privacy_ScreenCapture") else {
            return false
        }
        return NSWorkspace.shared.open(url)
    }
}
