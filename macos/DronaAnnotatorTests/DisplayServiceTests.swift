import AppKit
import DronaCore
@testable import DronaAnnotator
import XCTest

final class DisplayServiceTests: XCTestCase {
    func testPointerDisplayResolutionUsesGlobalScreenFrames() async {
        await MainActor.run {
            let a = DisplayInfo(id: "A", name: "A", bounds: Rect2(x: 0, y: 0, width: 100, height: 100),
                                scale: 2, isPrimary: true)
            let b = DisplayInfo(id: "B", name: "B", bounds: Rect2(x: -100, y: 0, width: 100, height: 100),
                                scale: 1, isPrimary: false)
            let frames = ["A": NSRect(x: 0, y: 0, width: 100, height: 100),
                          "B": NSRect(x: -100, y: 40, width: 100, height: 100)]
            XCTAssertEqual(DisplayService.displayID(at: NSPoint(x: -50, y: 80), displays: [a, b]) { frames[$0] }, "B")
            XCTAssertEqual(DisplayService.displayID(at: NSPoint(x: 50, y: 50), displays: [a, b]) { frames[$0] }, "A")
            XCTAssertNil(DisplayService.displayID(at: NSPoint(x: 200, y: 200), displays: [a, b]) { frames[$0] })
        }
    }

    // contract: C-DISP-4
    func testOrderingCoordinatesAndFallbackIdentifiers() async {
        await MainActor.run {
            let source = FakeScreens([
                snapshot(number: 7, uuid: nil, name: " ", frame: CGRect(x: -1920, y: 200, width: 1920, height: 1080), scale: 1),
                snapshot(number: 3, uuid: "primary-uuid", name: "Built-in", frame: CGRect(x: 0, y: 0, width: 1440, height: 900), scale: 2, primary: true),
                snapshot(number: nil, uuid: nil, name: "", frame: CGRect(x: 1440, y: -600, width: 800, height: 600), scale: 1),
            ])
            let service = DisplayService(provider: source, notifications: NotificationCenter())
            XCTAssertEqual(service.displays.map(\.id), ["primary-uuid", "display-number-7", "display-index-3"])
            XCTAssertEqual(service.displays.map(\.name), ["Built-in", "Display 2", "Display 3"])
            XCTAssertEqual(service.displays.map(\.isPrimary), [true, false, false])
            XCTAssertEqual(service.displays[0].bounds, Rect2(x: 0, y: 0, width: 1440, height: 900))
            XCTAssertEqual(service.displays[1].bounds, Rect2(x: -1920, y: -380, width: 1920, height: 1080))
            XCTAssertEqual(service.displays[2].bounds, Rect2(x: 1440, y: 900, width: 800, height: 600))
            XCTAssertEqual(service.displays.map(\.scale), [2, 1, 1])
        }
    }

    func testDuplicateIdentifiersDoNotReplaceDisplays() async {
        await MainActor.run {
            let source = FakeScreens([
                snapshot(number: 1, uuid: "same", name: "A", primary: true),
                snapshot(number: 2, uuid: "same", name: "B"),
                snapshot(number: 3, uuid: "same-duplicate-2", name: "C"),
            ])
            let service = DisplayService(provider: source, notifications: NotificationCenter())
            XCTAssertEqual(service.displays.count, 3)
            XCTAssertEqual(Set(service.displays.map(\.id)).count, 3)
        }
    }

    func testMissingPrimaryAndEmptyScreenList() async {
        await MainActor.run {
            let source = FakeScreens([
                snapshot(number: nil, uuid: nil, name: "First"),
                snapshot(number: nil, uuid: nil, name: "Second"),
            ])
            let service = DisplayService(provider: source, notifications: NotificationCenter())
            XCTAssertEqual(service.displays.map(\.isPrimary), [true, false])
            let empty = DisplayService(provider: FakeScreens([]), notifications: NotificationCenter())
            XCTAssertTrue(empty.displays.isEmpty)
        }
    }

    func testSystemScreensCanBeResolvedFromTheirIdentifiers() async {
        await MainActor.run {
            let first = DisplayService()
            let second = DisplayService()
            XCTAssertEqual(first.displays.map(\.id), second.displays.map(\.id))
            for display in first.displays {
                XCTAssertNotNil(first.screen(for: display.id))
            }
        }
    }

    // contract: C-DISP-2
    func testBurstIsDebouncedAndRemovedObserverIsNotCalled() async throws {
        let changed = expectation(description: "debounced change")
        changed.assertForOverFulfill = true
        let (source, center, service, counter) = await MainActor.run {
            let source = FakeScreens([snapshot(number: 1, uuid: "a", name: "A", primary: true)])
            let center = NotificationCenter()
            let service = DisplayService(provider: source, notifications: center)
            let counter = Counter()
            service.observeChanges {
                counter.value += 1
                changed.fulfill()
            }
            let removed = service.observeChanges { XCTFail("Removed observer was called") }
            service.removeObserver(removed)
            center.post(name: NSApplication.didChangeScreenParametersNotification, object: nil)
            center.post(name: NSApplication.didChangeScreenParametersNotification, object: nil)
            return (source, center, service, counter)
        }
        try await Task.sleep(nanoseconds: 180_000_000)
        await MainActor.run {
            XCTAssertEqual(counter.value, 0)
            source.values = [snapshot(number: 2, uuid: "b", name: "B", primary: true)]
            center.post(name: NSApplication.didChangeScreenParametersNotification, object: nil)
        }
        try await Task.sleep(nanoseconds: 180_000_000)
        await MainActor.run { XCTAssertEqual(counter.value, 0) }
        await fulfillment(of: [changed], timeout: 1)
        await MainActor.run {
            XCTAssertEqual(counter.value, 1)
            XCTAssertEqual(service.displays.map(\.id), ["b"])
        }
        try await Task.sleep(nanoseconds: 350_000_000)
        await MainActor.run { XCTAssertEqual(counter.value, 1) }
    }

    func testWakeRefreshesScreensAndNotifiesObservers() async {
        let changed = expectation(description: "wake refresh")
        let (source, workspace, service) = await MainActor.run {
            let source = FakeScreens([snapshot(number: 1, uuid: "a", name: "A", primary: true)])
            let workspace = NotificationCenter()
            let service = DisplayService(provider: source, notifications: NotificationCenter(),
                                         workspaceNotifications: workspace)
            service.observeChanges { changed.fulfill() }
            return (source, workspace, service)
        }
        await MainActor.run {
            source.values = [snapshot(number: 2, uuid: "b", name: "B", primary: true)]
            workspace.post(name: NSWorkspace.didWakeNotification, object: nil)
        }
        await fulfillment(of: [changed], timeout: 1)
        await MainActor.run { XCTAssertEqual(service.displays.map(\.id), ["b"]) }
    }

    @MainActor
    private func snapshot(number: CGDirectDisplayID?, uuid: String?, name: String,
                          frame: CGRect = CGRect(x: 0, y: 0, width: 100, height: 100),
                          scale: CGFloat = 1, primary: Bool = false) -> ScreenSnapshot {
        ScreenSnapshot(number: number, uuid: uuid, name: name, frame: frame, scale: scale,
                       isPrimary: primary, screen: nil)
    }
}

@MainActor
private final class FakeScreens: ScreenProviding {
    var values: [ScreenSnapshot]
    init(_ values: [ScreenSnapshot]) { self.values = values }
    func screens() -> [ScreenSnapshot] { values }
}

@MainActor
private final class Counter { var value = 0 }
