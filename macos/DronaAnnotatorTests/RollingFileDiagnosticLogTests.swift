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
}
