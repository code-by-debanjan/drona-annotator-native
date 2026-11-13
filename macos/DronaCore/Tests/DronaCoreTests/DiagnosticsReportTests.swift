import Foundation
import XCTest
@testable import DronaCore

final class DiagnosticsReportTests: XCTestCase {
    // contract: C-DIAG-3,C-PRIV-1
    func testReportOmitsFreeformLogContentAndDisplayIdentity() {
        let display = DisplayInfo(id: "secret-id", name: "private-name",
                                  bounds: Rect2(x: -100, y: 0, width: 100, height: 200),
                                  scale: 2, isPrimary: false)
        let log = [
            "2026-01-02T03:04:05Z [WARN] settings: /Users/private/document.docx typed secret",
            "2026-01-02T03:04:06Z [ERROR] private-title: confidential text",
            "invalid [INFO] startup: private"
        ]
        let report = DiagnosticsReport.build(version: "1.2.3", build: "7", os: .init(majorVersion: 15, minorVersion: 1, patchVersion: 0),
                                             displays: [display], logLines: log, checks: [.settingsLoaded: true])
        for secret in ["secret-id", "private-name", "/Users/private", "document.docx", "typed secret",
                       "private-title", "confidential text"] {
            XCTAssertFalse(report.contains(secret))
        }
        XCTAssertTrue(report.contains("Version: 1.2.3"))
        XCTAssertTrue(report.contains("Display 1: -100.0,0.0 100.0x200.0"))
        XCTAssertTrue(report.contains("[WARN] settings: [message omitted]"))
        XCTAssertTrue(report.contains("[ERROR] other: [message omitted]"))
        XCTAssertTrue(report.contains("Settings loaded: PASS"))
        let unsafe = DiagnosticsReport.build(version: "/private/path", build: "secret",
                                             os: .init(majorVersion: 1, minorVersion: 0, patchVersion: 0),
                                             displays: [], logLines: [], checks: [:])
        XCTAssertFalse(unsafe.contains("/private/path"))
        XCTAssertFalse(unsafe.contains("secret"))
    }
}
