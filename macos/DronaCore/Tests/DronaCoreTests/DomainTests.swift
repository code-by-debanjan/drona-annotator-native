import DronaCore
import Foundation
import Observation
import XCTest

final class DomainTests: XCTestCase {
    // contract: C-TOOL-1
    func testArrowGeometryMatchesSharedVectors() throws {
        let vectors = try load(GeometryVectors.self, "geometry.json")
        for test in vectors.arrowHead {
            let actual = ArrowGeometry.compute(start: try point(test.start), end: try point(test.end), weight: test.weight)
            XCTAssertEqual(actual.headLength, test.expected.headLength, accuracy: 0.01)
            try assertPoint(actual.pointA, test.expected.pointA)
            try assertPoint(actual.pointB, test.expected.pointB)
            try assertPoint(actual.shaftEnd, test.expected.shaftEnd)
        }
        let zero = ArrowGeometry.compute(start: Vec2(x: 0, y: 0), end: Vec2(x: 0, y: 0), weight: 4)
        XCTAssertTrue(zero.pointA.x.isFinite && zero.pointA.y.isFinite)
        XCTAssertEqual(zero.headLength, 22)
    }

    // contract: C-TOOL-2
    func testRectangleNormalizationMatchesSharedVectors() throws {
        let vectors = try load(GeometryVectors.self, "geometry.json")
        for test in vectors.rectNormalize {
            let actual = Rect2.fromPoints(try point(test.a), try point(test.b))
            XCTAssertEqual(actual.x, test.expected.x, accuracy: 0.01)
            XCTAssertEqual(actual.y, test.expected.y, accuracy: 0.01)
            XCTAssertEqual(actual.width, test.expected.width, accuracy: 0.01)
            XCTAssertEqual(actual.height, test.expected.height, accuracy: 0.01)
        }
    }

    // contract: C-TOOL-4
    func testStyleClampsAndUsesWindowsRounding() throws {
        let vectors = try load(GeometryVectors.self, "geometry.json")
        for test in vectors.styleClamp {
            let style = Style.make(color: Swatches.all[0], opacity: test.input.opacity,
                                   weight: test.input.weight, fontSize: test.input.fontSize)
            XCTAssertEqual(style.opacity, test.expected.opacity, accuracy: 0.01)
            XCTAssertEqual(style.weight, test.expected.weight, accuracy: 0.01)
            XCTAssertEqual(style.fontSize, test.expected.fontSize, accuracy: 0.01)
        }
        let style = Style.make(color: Swatches.all[0], opacity: 2, weight: 4.5, fontSize: 15.5)
        XCTAssertEqual(style.opacity, 1)
        XCTAssertEqual(style.weight, 4)
        XCTAssertEqual(style.fontSize, 16)
    }

    // contract: C-TOOL-3
    func testPenSmoothingMatchesSharedVectors() throws {
        let vectors = try load(PenVectors.self, "pen-smoothing.json")
        for test in vectors.cases {
            let actual = PenSmoothing.smooth(try test.points.map(point), minDistance: test.minDistance)
            XCTAssertEqual(actual.keptPoints.count, test.expected.keptPoints.count, test.description)
            for (point, expected) in zip(actual.keptPoints, test.expected.keptPoints) {
                try assertPoint(point, expected)
            }
            if let expected = test.expected.start {
                try assertPoint(try XCTUnwrap(actual.start), expected)
            } else {
                XCTAssertNil(actual.start)
            }
            XCTAssertEqual(actual.segments.count, test.expected.segments.count, test.description)
            for (segment, expected) in zip(actual.segments, test.expected.segments) {
                try assertPoint(segment.control, expected.control)
                try assertPoint(segment.end, expected.end)
            }
            if let expected = test.expected.lineTo {
                try assertPoint(try XCTUnwrap(actual.lineTo), expected)
            } else {
                XCTAssertNil(actual.lineTo)
            }
        }
        XCTAssertEqual(PenSmoothing.smooth([]).keptPoints, [])
        XCTAssertEqual(PenSmoothing.smooth([Vec2(x: 0, y: 0), Vec2(x: 1.5, y: 0)]).keptPoints.count, 2)
    }

    // contract: C-TOOL-5
    func testShapesKeepTheirStyleAndRoundTrip() throws {
        let original = Style.make(color: Swatches.all[0], opacity: 0.5, weight: 4, fontSize: 24)
        let changed = Style.make(color: Swatches.all[1], opacity: 1, weight: 8, fontSize: 30)
        let start = Vec2(x: 1, y: 2)
        let end = Vec2(x: 3, y: 4)
        let bounds = Rect2.fromPoints(start, end)
        let shapes: [Shape] = [
            .arrow(id: UUID(), style: original, start: start, end: end),
            .rectangle(id: UUID(), style: original, bounds: bounds),
            .ellipse(id: UUID(), style: original, bounds: bounds),
            .pen(id: UUID(), style: original, points: [start, end]),
            .text(id: UUID(), style: original, position: start, text: "example"),
        ]
        XCTAssertNotEqual(original, changed)
        XCTAssertTrue(shapes.allSatisfy { $0.style == original })
        let encoded = try JSONEncoder().encode(shapes)
        XCTAssertEqual(try JSONDecoder().decode([Shape].self, from: encoded), shapes)
    }

    // contract: C-KEY-2
    func testShortcutDefaultsAndRoundTripsMatchSharedVectors() throws {
        let vectors = try load(ShortcutVectors.self, "shortcuts.json")
        for (name, value) in vectors.defaults.macos {
            let action = try XCTUnwrap(AppAction(rawValue: name))
            XCTAssertEqual(DefaultShortcuts.macOS[action], try KeyCombo.parse(value))
        }
        for value in vectors.roundTrip {
            let combo = try KeyCombo.parse(value)
            XCTAssertEqual(combo.description, value)
            XCTAssertEqual(try JSONDecoder().decode(KeyCombo.self, from: JSONEncoder().encode(combo)), combo)
        }
        XCTAssertThrowsError(try KeyCombo.parse("Cmd+"))
        XCTAssertThrowsError(try KeyCombo.parse("A+Z"))
    }

    // contract: C-KEY-3
    func testShortcutValidationAndScopesMatchSharedVectors() async throws {
        let vectors = try load(ShortcutVectors.self, "shortcuts.json")
        try await MainActor.run {
            let map = ShortcutMap()
            let reserved = try KeyCombo.parse("Cmd+Q")
            for test in vectors.validation where test.os == "macos" {
                let action = try XCTUnwrap(AppAction(rawValue: test.action))
                let combo = try KeyCombo.parse(test.combo)
                let result = ShortcutValidator.validate(action, combo: combo, map: map, isReserved: { $0 == reserved })
                let expected: ShortcutValidationResult
                if test.expect == "Reserved" {
                    expected = .reserved
                } else if test.expect == "Ok" {
                    expected = .ok
                } else if test.expect == "Invalid" {
                    expected = .invalid
                } else if test.expect.hasPrefix("Duplicate:") {
                    let name = String(test.expect.dropFirst("Duplicate:".count))
                    expected = .duplicate(try XCTUnwrap(AppAction(rawValue: name)))
                } else {
                    XCTFail("Unknown shortcut validation expectation: \(test.expect)")
                    continue
                }
                XCTAssertEqual(result, expected, test.combo)
            }
            XCTAssertEqual(ShortcutValidator.validate(.toolPen, combo: KeyCombo(key: .a), map: map, isReserved: { _ in false }),
                           .duplicate(.toolArrow))
            XCTAssertEqual(ShortcutValidator.validate(.toolArrow, combo: KeyCombo(key: .a), map: map, isReserved: { _ in false }),
                           .ok)
            XCTAssertEqual(ShortcutValidator.validate(.toolPen, combo: KeyCombo(modifiers: ModifierKeys(rawValue: 128), key: .f1),
                                                       map: map, isReserved: { _ in false }), .invalid)
            for action in AppAction.allCases {
                let expected: HotkeyScope = [.quickAnnotate, .toggleClickThrough, .focusToolbar].contains(action)
                    ? .always : .drawing
                XCTAssertEqual(ShortcutScopes.scope(for: action), expected)
            }
            XCTAssertNil(map.get(.quickAnnotate))
            XCTAssertNil(map.get(.toggleFrozenBackground))
            XCTAssertNil(map.get(.refreshBackground))
            XCTAssertNil(map.get(.focusToolbar))
            XCTAssertEqual(try KeyCombo.parse("Cmd+F20").description, "Cmd+F20")
        }
    }

    func testShortcutMapChangeAndReset() async {
        let changed = expectation(description: "shortcut bindings changed")
        await MainActor.run {
            let map = ShortcutMap()
            withObservationTracking {
                _ = map.get(.toolArrow)
            } onChange: {
                changed.fulfill()
            }
            map.set(.toolArrow, combo: nil)
            XCTAssertNil(map.get(.toolArrow))
            map.set(.quickAnnotate, combo: KeyCombo(key: .f1))
            XCTAssertNotNil(map.get(.quickAnnotate))
            map.resetToDefaults()
            XCTAssertEqual(map.bindings, DefaultShortcuts.macOS)
            XCTAssertNil(map.get(.quickAnnotate))
        }
        await fulfillment(of: [changed], timeout: 1)
    }

    private func load<T: Decodable>(_ type: T.Type, _ name: String) throws -> T {
        try JSONDecoder().decode(type, from: Data(contentsOf: SharedVectors.url(name)))
    }

    private func point(_ values: [Double]) throws -> Vec2 {
        guard values.count == 2 else { throw VectorError.invalidPoint }
        return Vec2(x: values[0], y: values[1])
    }

    private func assertPoint(_ actual: Vec2, _ expected: [Double], file: StaticString = #filePath, line: UInt = #line) throws {
        let value = try point(expected)
        XCTAssertEqual(actual.x, value.x, accuracy: 0.01, file: file, line: line)
        XCTAssertEqual(actual.y, value.y, accuracy: 0.01, file: file, line: line)
    }

    private enum VectorError: Error { case invalidPoint }
}

private struct GeometryVectors: Decodable {
    struct Arrow: Decodable {
        struct Expected: Decodable { let headLength: Double; let pointA, pointB, shaftEnd: [Double] }
        let start, end: [Double]
        let weight: Double
        let expected: Expected
    }
    struct Rectangle: Decodable {
        struct Expected: Decodable { let x, y, width, height: Double }
        let a, b: [Double]
        let expected: Expected
    }
    struct Clamp: Decodable {
        struct Values: Decodable { let opacity, weight, fontSize: Double }
        let input, expected: Values
    }
    let arrowHead: [Arrow]
    let rectNormalize: [Rectangle]
    let styleClamp: [Clamp]
}

private struct PenVectors: Decodable {
    struct Case: Decodable {
        struct Expected: Decodable {
            struct Segment: Decodable { let control, end: [Double] }
            let keptPoints: [[Double]]
            let start: [Double]?
            let segments: [Segment]
            let lineTo: [Double]?
        }
        let description: String
        let points: [[Double]]
        let minDistance: Double
        let expected: Expected
    }
    let cases: [Case]
}

private struct ShortcutVectors: Decodable {
    struct Defaults: Decodable { let macos: [String: String] }
    struct Validation: Decodable { let os, action, combo, expect: String }
    let defaults: Defaults
    let validation: [Validation]
    let roundTrip: [String]
}
