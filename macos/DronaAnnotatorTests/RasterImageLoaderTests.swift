import AppKit
import ImageIO
import UniformTypeIdentifiers
@testable import DronaAnnotator
import XCTest

final class RasterImageLoaderTests: XCTestCase {
    func testSupportedFormatsLoadFirstFrameAndBoundDecodedDimensions() async throws {
        let directory = try makeDirectory()
        let context = try XCTUnwrap(CGContext(data: nil, width: 5000, height: 2, bitsPerComponent: 8,
                                               bytesPerRow: 0, space: CGColorSpaceCreateDeviceRGB(),
                                               bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
        context.setFillColor(NSColor.red.cgColor)
        context.fill(CGRect(x: 0, y: 0, width: 5000, height: 2))
        let image = try XCTUnwrap(context.makeImage())
        let iconContext = try XCTUnwrap(CGContext(data: nil, width: 16, height: 16, bitsPerComponent: 8,
                                                   bytesPerRow: 0, space: CGColorSpaceCreateDeviceRGB(),
                                                   bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
        iconContext.setFillColor(NSColor.red.cgColor)
        iconContext.fill(CGRect(x: 0, y: 0, width: 16, height: 16))
        let icon = try XCTUnwrap(iconContext.makeImage())
        let formats: [(String, UTType)] = [
            ("png", .png), ("jpg", .jpeg), ("bmp", .bmp), ("gif", .gif),
            ("tiff", .tiff), ("ico", .ico)
        ]
        for (ext, type) in formats {
            let url = directory.appendingPathComponent("image.\(ext)")
            let destination = try XCTUnwrap(CGImageDestinationCreateWithURL(url as CFURL, type.identifier as CFString, 1, nil))
            CGImageDestinationAddImage(destination, ext == "ico" ? icon : image, nil)
            XCTAssertTrue(CGImageDestinationFinalize(destination), ext)
            let loaded = try await RasterImageLoader.load(url)
            XCTAssertEqual(loaded.asset.width, ext == "ico" ? 16 : 5000, ext)
            XCTAssertEqual(loaded.asset.height, ext == "ico" ? 16 : 2, ext)
            XCTAssertLessThanOrEqual(max(loaded.thumbnail.width, loaded.thumbnail.height), 4096, ext)
            let bytes = try Data(contentsOf: url)
            let truncated = directory.appendingPathComponent("truncated.\(ext)")
            try Data(bytes.prefix(bytes.count / 2)).write(to: truncated)
            try await assertError(.invalidImage, for: truncated)
        }
    }

    func testRejectsWrongTypeDamageOversizeAndNonFileURL() async throws {
        let directory = try makeDirectory()
        let fixture = try XCTUnwrap(Bundle(for: Self.self).url(forResource: "arrow-1x", withExtension: "png"))
        let bytes = try Data(contentsOf: fixture)
        let wrongType = directory.appendingPathComponent("wrong.jpg")
        try bytes.write(to: wrongType)
        try await assertError(.invalidImage, for: wrongType)
        let damaged = directory.appendingPathComponent("damaged.png")
        try Data([1, 2, 3]).write(to: damaged)
        try await assertError(.invalidImage, for: damaged)
        let truncated = directory.appendingPathComponent("truncated.png")
        try Data(bytes.prefix(bytes.count / 2)).write(to: truncated)
        try await assertError(.invalidImage, for: truncated)
        var corruptBytes = bytes
        corruptBytes[20] ^= 1
        let corrupt = directory.appendingPathComponent("corrupt.png")
        try corruptBytes.write(to: corrupt)
        try await assertError(.invalidImage, for: corrupt)
        let unsupported = directory.appendingPathComponent("image.svg")
        try bytes.write(to: unsupported)
        try await assertError(.unsupportedType, for: unsupported)
        let oversized = directory.appendingPathComponent("large.png")
        XCTAssertTrue(FileManager.default.createFile(atPath: oversized.path, contents: nil))
        let file = try FileHandle(forWritingTo: oversized)
        try file.truncate(atOffset: UInt64(RasterImageLoader.maximumFileBytes + 1))
        try file.close()
        try await assertError(.tooLarge, for: oversized)
        try await assertError(.nonLocalFile, for: try XCTUnwrap(URL(string: "https://example.invalid/a.png")))
    }

    func testAnimatedGIFUsesFirstFrame() async throws {
        let directory = try makeDirectory()
        let url = directory.appendingPathComponent("animated.gif")
        let context = try XCTUnwrap(CGContext(data: nil, width: 4, height: 4, bitsPerComponent: 8,
                                               bytesPerRow: 0, space: CGColorSpaceCreateDeviceRGB(),
                                               bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
        let destination = try XCTUnwrap(CGImageDestinationCreateWithURL(url as CFURL, UTType.gif.identifier as CFString, 2, nil))
        for color in [NSColor.red, NSColor.blue] {
            context.setFillColor(color.cgColor)
            context.fill(CGRect(x: 0, y: 0, width: 4, height: 4))
            CGImageDestinationAddImage(destination, try XCTUnwrap(context.makeImage()), nil)
        }
        XCTAssertTrue(CGImageDestinationFinalize(destination))
        let loaded = try await RasterImageLoader.load(url)
        let color = try XCTUnwrap(NSBitmapImageRep(cgImage: loaded.thumbnail).colorAt(x: 0, y: 0))
        XCTAssertGreaterThan(color.redComponent, 0.9)
        XCTAssertLessThan(color.blueComponent, 0.1)
    }

    private func makeDirectory() throws -> URL {
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: false)
        addTeardownBlock { try FileManager.default.removeItem(at: directory) }
        return directory
    }

    private func assertError(_ expected: RasterImageLoadError, for url: URL) async throws {
        do {
            _ = try await RasterImageLoader.load(url)
            XCTFail("Expected \(expected) for \(url)")
        } catch let error as RasterImageLoadError {
            XCTAssertEqual(error, expected)
        }
    }
}
