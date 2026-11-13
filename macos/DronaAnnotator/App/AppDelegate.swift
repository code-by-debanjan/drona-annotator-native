import AppKit
import DronaCore

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate {
    private var log: DiagnosticLogging?
    private var overlayManager: OverlayManager?
    private let store = DisplayCanvasStore()
    private let history = UndoCoordinator()

    func applicationDidFinishLaunching(_ notification: Notification) {
        do {
            let support = try FileManager.default.url(
                for: .applicationSupportDirectory, in: .userDomainMask,
                appropriateFor: nil, create: true
            )
            let directory = support.appendingPathComponent("DronaAnnotator/logs", isDirectory: true)
            let logger = try RollingFileDiagnosticLog(directory: directory)
            let version = Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String ?? "unknown"
            let build = Bundle.main.infoDictionary?["CFBundleVersion"] as? String ?? "unknown"
            try logger.write(
                level: .info, category: "startup",
                message: "version=\(version) build=\(build) os=\(ProcessInfo.processInfo.operatingSystemVersionString) architecture=\(architecture)"
            )
            log = logger
            let displays = DisplayService()
            overlayManager = OverlayManager(
                displays: displays,
                frameForDisplay: { displays.screen(for: $0)?.frame },
                makePanel: { [store, history] id, frame in
                    OverlayPanel(frame: frame, canvas: AnnotationCanvasView(store: store, history: history, displayID: id))
                }
            )
        } catch {
            NSLog("Drona Annotator could not initialize its diagnostic log: %@", String(describing: error))
            NSApplication.shared.terminate(nil)
        }
    }

    func applicationWillTerminate(_ notification: Notification) {
        overlayManager?.stop()
        overlayManager = nil
    }

    private var architecture: String {
        #if arch(arm64)
        return "arm64"
        #elseif arch(x86_64)
        return "x86_64"
        #else
        return "unknown"
        #endif
    }
}
