import DronaCore
import Foundation
import XCTest

final class ImageGeometryTests: XCTestCase {
    func testImageEditingSelectsTopmostAndCancelsOrCommitsOneGesture() async {
        await MainActor.run {
            let asset = ImageAsset(fileName: "test.png", kind: .raster, data: Data([1]), width: 100, height: 100)
            let first = BoardImage(asset: asset, bounds: Rect2(x: 100, y: 100, width: 100, height: 100))
            let top = BoardImage(asset: asset, bounds: Rect2(x: 120, y: 120, width: 100, height: 100))
            let editor = ImageEditController()
            XCTAssertTrue(editor.pointerDown(images: [first, top], point: Vec2(x: 150, y: 150)))
            XCTAssertEqual(editor.selectedID, top.id)
            XCTAssertEqual(editor.pointerMove(Vec2(x: 180, y: 160), boardWidth: 400, boardHeight: 300)?.bounds,
                           Rect2(x: 150, y: 130, width: 100, height: 100))
            XCTAssertFalse(editor.pointerDown(images: [first, top], point: Vec2(x: 300, y: 250)))
            XCTAssertEqual(editor.cancel(), top)
            XCTAssertFalse(editor.isDragging)
            XCTAssertTrue(editor.pointerDown(images: [first, top], point: Vec2(x: 220, y: 220)))
            let resize = editor.pointerUp(Vec2(x: 270, y: 270), boardWidth: 400, boardHeight: 300)
            XCTAssertEqual(resize?.before, top)
            XCTAssertEqual(resize?.after.bounds, Rect2(x: 120, y: 120, width: 150, height: 150))
            XCTAssertFalse(editor.isDragging)
            XCTAssertFalse(editor.pointerDown(images: [first, top], point: Vec2(x: 300, y: 250)))
            XCTAssertNil(editor.selectedID)
        }
    }

    func testMoveOnSmallBoardOrWithSmallImageKeepsMaximumPossibleVisible() {
        let tinyBoard = ImageGeometry.clampMove(Rect2(x: 0, y: 0, width: 100, height: 100),
                                                 delta: Vec2(x: 1000, y: -1000),
                                                 boardWidth: 10, boardHeight: 12)
        XCTAssertEqual(tinyBoard, Rect2(x: 0, y: -88, width: 100, height: 100))
        let tinyImage = ImageGeometry.clampMove(Rect2(x: 10, y: 10, width: 5, height: 8),
                                                 delta: Vec2(x: -1000, y: 1000),
                                                 boardWidth: 100, boardHeight: 100)
        XCTAssertEqual(tinyImage, Rect2(x: 0, y: 92, width: 5, height: 8))
    }

    func testResizeKeepsMinimumSideForExtremeAspectRatios() {
        let result = ImageGeometry.resize(Rect2(x: 10, y: 20, width: 4000, height: 1),
                                          handle: .bottomRight, pointer: Vec2(x: 10, y: 20))
        XCTAssertEqual(result, Rect2(x: 10, y: 20, width: 96000, height: 24))
    }

    // contract: C-IMG-2,C-IMG-3,C-IMG-4
    func testSharedImageGeometryVectors() throws {
        let data = try Data(contentsOf: SharedVectors.url("board-images.json"))
        let vectors = try JSONDecoder().decode(ImageVectors.self, from: data)
        for row in vectors.place {
            let result = ImageGeometry.place(naturalWidth: row.natural[0], naturalHeight: row.natural[1],
                                             boardWidth: row.board[0], boardHeight: row.board[1])
            assertRect(result, row.expected, name: row.name)
        }
        for row in vectors.move {
            let result = ImageGeometry.clampMove(rect(row.rect), delta: point(row.delta),
                                                 boardWidth: row.board[0], boardHeight: row.board[1])
            assertRect(result, row.expected, name: row.name)
        }
        for row in vectors.resize {
            let result = ImageGeometry.resize(rect(row.rect), handle: try XCTUnwrap(ImageHandle(rawValue: row.handle)),
                                              pointer: point(row.pointer))
            assertRect(result, row.expected, name: row.name)
        }
        for row in vectors.hit {
            XCTAssertEqual(ImageGeometry.hitHandle(rect(row.rect), point: point(row.point)).rawValue,
                           row.expected, row.name)
        }
    }

    private func rect(_ values: [Double]) -> Rect2 {
        Rect2(x: values[0], y: values[1], width: values[2], height: values[3])
    }

    private func point(_ values: [Double]) -> Vec2 { Vec2(x: values[0], y: values[1]) }

    private func assertRect(_ actual: Rect2, _ expected: [Double], name: String) {
        for (value, wanted) in zip([actual.x, actual.y, actual.width, actual.height], expected) {
            XCTAssertEqual(value, wanted, accuracy: 0.0001, name)
        }
    }
}

private struct ImageVectors: Decodable {
    struct Place: Decodable { let name: String; let board, natural, expected: [Double] }
    struct Move: Decodable { let name: String; let board, rect, delta, expected: [Double] }
    struct Resize: Decodable { let name, handle: String; let rect, pointer, expected: [Double] }
    struct Hit: Decodable { let name, expected: String; let rect, point: [Double] }
    let place: [Place]
    let move: [Move]
    let resize: [Resize]
    let hit: [Hit]
}
