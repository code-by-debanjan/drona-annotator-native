import AppKit
import DronaCore

final class AppDelegate: NSObject, NSApplicationDelegate {
    private var log: DiagnosticLogging?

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
        } catch {
            NSLog("Drona Annotator could not initialize its diagnostic log: %@", String(describing: error))
            NSApplication.shared.terminate(nil)
        }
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
