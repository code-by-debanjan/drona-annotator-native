import Foundation
import XCTest

final class SharedVectorsTests: XCTestCase {
    func testFindsSharedGeometryVectors() throws {
        let url = try SharedVectors.url("geometry.json")
        let contents = try Data(contentsOf: url)
        let json = try XCTUnwrap(JSONSerialization.jsonObject(with: contents) as? [String: Any])
        XCTAssertNotNil(json["arrowHead"])
    }
}
