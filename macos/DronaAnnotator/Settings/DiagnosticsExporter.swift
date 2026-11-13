import AppKit
import DronaCore

enum DiagnosticsExportError: Error, LocalizedError {
    case nonLocalDestination

    var errorDescription: String? { "Choose a destination on a local disk." }
}

@MainActor
final class DiagnosticsExporter {
    private let displays: DisplayService
    private let log: RollingFileDiagnosticLog
    private let settings: SettingsStore
    private let bundle: Bundle

    init(displays: DisplayService, log: RollingFileDiagnosticLog, settings: SettingsStore, bundle: Bundle = .main) {
        self.displays = displays
        self.log = log
        self.settings = settings
        self.bundle = bundle
    }

    func report() -> String {
        let lines: [String]
        let readable: Bool
        do {
            lines = try log.recentLines()
            readable = true
        } catch {
            NSLog("Could not read diagnostic log: %@", String(describing: error))
            lines = []
            readable = false
        }
        let notices: Bool
        if let url = bundle.url(forResource: "ThirdPartyNotices", withExtension: "txt") {
            do {
                notices = !(try Data(contentsOf: url)).isEmpty
            } catch {
                NSLog("Could not read bundled notices: %@", String(describing: error))
                notices = false
            }
        } else {
            NSLog("Bundled notices are missing")
            notices = false
        }
        let checks: [DiagnosticCheck: Bool] = [
            .displayEnumeration: !displays.displays.isEmpty,
            .settingsLoaded: settings.current.schemaVersion == 1,
            .logReadable: readable,
            .noticesAvailable: notices
        ]
        return DiagnosticsReport.build(version: bundle.infoDictionary?["CFBundleShortVersionString"] as? String ?? "",
                                       build: bundle.infoDictionary?["CFBundleVersion"] as? String ?? "",
                                       os: ProcessInfo.processInfo.operatingSystemVersion,
                                       displays: displays.displays, logLines: lines, checks: checks)
    }

    static func save(_ report: String, to url: URL) throws {
        guard url.isFileURL else { throw DiagnosticsExportError.nonLocalDestination }
        let target = url.resolvingSymlinksInPath()
        let parent = target.deletingLastPathComponent()
        let values = try parent.resourceValues(forKeys: [.volumeIsLocalKey])
        guard values.volumeIsLocal == true else { throw DiagnosticsExportError.nonLocalDestination }
        try Data(report.utf8).write(to: target, options: .atomic)
    }
}
