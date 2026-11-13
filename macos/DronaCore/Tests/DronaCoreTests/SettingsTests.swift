import Foundation
import XCTest
@testable import DronaCore

final class SettingsTests: XCTestCase {
    // contract: C-SET-2
    func testSharedSettingsVectorsMigrate() throws {
        for name in ["v0.json", "v1.json"] {
            let settings = try SettingsMigrator.decode(Data(contentsOf: SharedVectors.url("settings/\(name)")))
            XCTAssertEqual(settings.schemaVersion, 1)
            XCTAssertEqual(settings.fontSize, 24)
            XCTAssertTrue(settings.frozenBackground)
            XCTAssertEqual(settings.toolbar.y, 90)
            XCTAssertEqual(settings.shortcuts["ToolArrow"]!, "A")
        }
        XCTAssertThrowsError(try SettingsMigrator.decode(Data(#"{"schemaVersion":-1}"#.utf8)))
        let partial = try SettingsMigrator.decode(Data(#"{"toolStyles":{"Text":{"opacity":0.4}},"fontSize":36}"#.utf8))
        XCTAssertEqual(partial.toolStyles["Text"], ToolStyleSetting(weight: 36, opacity: 0.4))
    }

    func testDebouncedSaveUsesLatestUpdate() async throws {
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
        defer { try? FileManager.default.removeItem(at: directory) }
        let file = directory.appendingPathComponent("settings.json")
        let store = try await MainActor.run {
            let store = try SettingsStore(url: file) { _ in XCTFail("Unexpected warning") }
            store.update { $0.weight = 9 }
            store.update { $0.weight = 12 }
            XCTAssertFalse(FileManager.default.fileExists(atPath: file.path))
            return store
        }
        try await Task.sleep(nanoseconds: 1_000_000_000)
        let restored = try SettingsMigrator.decode(Data(contentsOf: file))
        XCTAssertEqual(restored.weight, 12)
        try await MainActor.run { try store.flush() }
    }

    func testCorruptSettingsAreBackedUpAndSaveRoundTrips() async throws {
        try await MainActor.run {
            let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
            try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
            defer { try? FileManager.default.removeItem(at: directory) }
            let file = directory.appendingPathComponent("settings.json")
            let corrupt = try Data(contentsOf: SharedVectors.url("settings/corrupt.json"))
            try corrupt.write(to: file)
            var messages: [String] = []
            let store = try SettingsStore(url: file) { messages.append($0) }
            XCTAssertEqual(try Data(contentsOf: file.appendingPathExtension("bak")), corrupt)
            XCTAssertEqual(messages.count, 1)
            XCTAssertTrue(store.current.frozenBackground)
            store.update {
                $0.tool = "Text"
                $0.toolbar.layout = "Vertical"
                $0.fontSize = 48
                $0.frozenBackground = false
                $0.liveBackground = true
                $0.shortcuts.updateValue(nil, forKey: "ToolArrow")
                $0.shortcuts["ToolPen"] = "Cmd+Q"
            }
            try store.flush()
            let restored = try SettingsStore(url: file) { _ in XCTFail("Unexpected warning") }
            XCTAssertEqual(restored.current, store.current)
            XCTAssertTrue(restored.current.liveBackground)
            XCTAssertEqual(try Data(contentsOf: file.appendingPathExtension("bak")), corrupt)
        }
    }
}
