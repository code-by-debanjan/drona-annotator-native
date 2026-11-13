import DronaCore
import XCTest

final class CustomColorTests: XCTestCase {
    func testNormalizationAndContrast() {
        for (input, expected) in [("#ff6b00", "#FF6B00"), ("FF6B00", "#FF6B00"), ("#f60", "#FF6600")] {
            XCTAssertEqual(CustomColor.parse(input), expected)
        }
        for input in ["#GG0000", "#12345", "１２３", ""] { XCTAssertNil(CustomColor.parse(input)) }
        for (color, ink) in [("#000000", "#FFFFFF"), ("#808080", "#1A1300"), ("#777777", "#FFFFFF"),
                             ("#FF6B00", "#1A1300"), ("#1E3A8A", "#FFFFFF"), ("#3E63DD", "#FFFFFF")] {
            XCTAssertEqual(CustomColor.checkInk(color), ink)
        }
    }

    func testCustomResolutionAndHsvRoundTrip() throws {
        XCTAssertEqual(Swatches.resolve(index: 8, customColor: "#f60").hex, "#FF6600")
        XCTAssertEqual(Swatches.resolve(index: 8, customColor: "bad!"), Swatches.all[0])
        XCTAssertEqual(Swatches.resolve(index: 7, customColor: "#ff6600"), Swatches.all[0])
        XCTAssertEqual(try XCTUnwrap(Hsv(hex: "#E5484D")).hex, "#E5484D")
        XCTAssertNil(Hsv(hex: "invalid"))
    }
}
