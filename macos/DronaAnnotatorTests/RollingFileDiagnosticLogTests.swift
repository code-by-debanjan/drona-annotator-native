import DronaCore
import Foundation
import XCTest
@testable import DronaAnnotator

final class RollingFileDiagnosticLogTests: XCTestCase {
    func testWritesAndRotatesWithinFileLimit() throws {
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        defer { try? FileManager.default.removeItem(at: directory) }
        let log = try RollingFileDiagnosticLog(directory: directory, maxBytes: 1, maxFiles: 2)

        try log.write(level: .info, category: "startup", message: "first")
        try log.write(level: .warning, category: "startup", message: "second")
        try log.write(level: .error, category: "startup", message: "third")

        let current = try String(contentsOf: directory.appendingPathComponent("drona.log"), encoding: .utf8)
        let previous = try String(contentsOf: directory.appendingPathComponent("drona.log.1"), encoding: .utf8)
        XCTAssertTrue(current.contains("[ERROR] startup: third"))
        XCTAssertTrue(previous.contains("[WARN] startup: second"))
        XCTAssertFalse(FileManager.default.fileExists(atPath: directory.appendingPathComponent("drona.log.2").path))
    }

    func testInitializationReportsInvalidDirectory() throws {
        let file = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        try Data().write(to: file)
        defer { try? FileManager.default.removeItem(at: file) }
        XCTAssertThrowsError(try RollingFileDiagnosticLog(directory: file.appendingPathComponent("logs")))
    }

    @MainActor
    func testDiagnosticsExportWritesLocalAndRejectsRemote() throws {
        let destination = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        defer { try? FileManager.default.removeItem(at: destination) }
        try DiagnosticsExporter.save("preview\n", to: destination)
        XCTAssertEqual(try String(contentsOf: destination, encoding: .utf8), "preview\n")
        XCTAssertThrowsError(try DiagnosticsExporter.save("preview", to: URL(string: "https://example.com/report")!))
    }

    func testApplicationBundlesNonemptyNotices() throws {
        let url = try XCTUnwrap(Bundle(for: AppDelegate.self).url(forResource: "ThirdPartyNotices", withExtension: "txt"))
        XCTAssertFalse(try Data(contentsOf: url).isEmpty)
    }

    func testRealLogMessagesAreOmittedFromDiagnostics() throws {
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        defer { try? FileManager.default.removeItem(at: directory) }
        let log = try RollingFileDiagnosticLog(directory: directory)
        try log.write(level: .warning, category: "settings", message: "/Users/private/file.txt window-title typed-text")
        let report = DiagnosticsReport.build(version: "1.0", build: "1",
                                             os: .init(majorVersion: 15, minorVersion: 0, patchVersion: 0),
                                             displays: [], logLines: try log.recentLines(), checks: [.logReadable: true])
        XCTAssertTrue(report.contains("[WARN] settings: [message omitted]"))
        for secret in ["/Users/private/file.txt", "window-title", "typed-text"] {
            XCTAssertFalse(report.contains(secret))
        }
    }
}
