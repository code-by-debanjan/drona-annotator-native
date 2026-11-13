import AppKit
import XCTest

final class OverlayPanelTests: XCTestCase {
    func testOverlayConfigurationAndClickThrough() throws {
        _ = NSApplication.shared
        let screen = try XCTUnwrap(NSScreen.screens.first, "A display is required for overlay tests.")
        let panel = OverlayPanel(screen: screen, canvas: CanvasView())
        defer { panel.close() }

        XCTAssertEqual(panel.frame, screen.frame)
        XCTAssertFalse(panel.isOpaque)
        XCTAssertFalse(panel.hasShadow)
        XCTAssertTrue(panel.ignoresMouseEvents)
        XCTAssertEqual(panel.level.rawValue, NSWindow.Level.statusBar.rawValue + 1)
        XCTAssertTrue(panel.collectionBehavior.contains(.canJoinAllSpaces))
        XCTAssertTrue(panel.collectionBehavior.contains(.fullScreenAuxiliary))
        XCTAssertFalse(panel.canBecomeKey)

        panel.ignoresMouseEvents = false
        panel.allowsKey = true
        XCTAssertFalse(panel.ignoresMouseEvents)
        XCTAssertTrue(panel.canBecomeKey)
    }
}
