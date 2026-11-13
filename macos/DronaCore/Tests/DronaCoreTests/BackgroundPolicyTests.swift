import DronaCore
import Foundation
import XCTest

final class BackgroundPolicyTests: XCTestCase {
    // contract: C-LIVE-1,C-LIVE-3
    func testSharedBackgroundPolicyVectors() throws {
        let data = try Data(contentsOf: SharedVectors.url("background-policy.json"))
        let vectors = try JSONDecoder().decode(BackgroundVectors.self, from: data)
        for item in vectors.cases {
            XCTAssertEqual(BackgroundPolicy.resolve(frozen: item.frozen, live: item.live,
                                                    board: item.board, liveAvailable: item.liveAvailable).rawValue,
                           item.expect)
        }
    }
}

private struct BackgroundVectors: Decodable {
    struct Case: Decodable {
        let frozen, live, board, liveAvailable: Bool
        let expect: String
    }
    let cases: [Case]
}
