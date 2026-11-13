import AppKit
import DronaCore
import ImageIO
@testable import DronaAnnotator
import XCTest

final class ExportServiceTests: XCTestCase {
    @MainActor
    func testSVGImageAppearsInBoardCompositionAtDisplayScale() throws {
        let data = Data(#"<svg xmlns="http://www.w3.org/2000/svg" width="10" height="10"><rect width="10" height="10" fill="red"/></svg>"#.utf8)
        let svg = try XCTUnwrap(NSImage(data: data))
        let asset = ImageAsset(fileName: "red.svg", kind: .svg, data: data, width: 10, height: 10)
        BoardImageCache.shared.insert(asset, content: .svg(svg))
        let shape = Shape.image(BoardImage(asset: asset, bounds: Rect2(x: 20, y: 10, width: 40, height: 40)))
        let background = try context(width: 256, height: 160)
        background.setFillColor(NSColor.white.cgColor)
        background.fill(CGRect(x: 0, y: 0, width: 256, height: 160))
        let capture = CapturedImage(image: try XCTUnwrap(background.makeImage()), scale: 2)
        let output = try LayerExportCompositor().compose(capture, shapes: [shape])
        let bitmap = try context(width: 256, height: 160)
        bitmap.draw(output, in: CGRect(x: 0, y: 0, width: 256, height: 160))
        let bytes = try XCTUnwrap(bitmap.data).assumingMemoryBound(to: UInt8.self)
        var red = 0
        for pixel in 0..<(256 * 160) where bytes[pixel * 4] > 200 && bytes[pixel * 4 + 1] < 30 {
            red += 1
        }
        XCTAssertGreaterThan(red, 6000)
    }

    @MainActor
    func testBoardImagesExportWithCorrectTopAndBottomOrientation() throws {
        let source = try context(width: 10, height: 10)
        source.setFillColor(NSColor.blue.cgColor)
        source.fill(CGRect(x: 0, y: 0, width: 10, height: 5))
        source.setFillColor(NSColor.red.cgColor)
        source.fill(CGRect(x: 0, y: 5, width: 10, height: 5))
        let raster = ImageAsset(fileName: "test.png", kind: .raster, data: Data([1]), width: 10, height: 10)
        BoardImageCache.shared.insert(raster, content: .raster(try XCTUnwrap(source.makeImage())))
        let data = Data(#"<svg xmlns="http://www.w3.org/2000/svg" width="10" height="10"><rect width="10" height="5" fill="red"/><rect y="5" width="10" height="5" fill="blue"/></svg>"#.utf8)
        let svg = ImageAsset(fileName: "test.svg", kind: .svg, data: data, width: 10, height: 10)
        BoardImageCache.shared.insert(svg, content: .svg(try XCTUnwrap(NSImage(data: data))))
        let shapes: [Shape] = [
            .image(BoardImage(asset: raster, bounds: Rect2(x: 10, y: 10, width: 40, height: 40))),
            .image(BoardImage(asset: svg, bounds: Rect2(x: 70, y: 10, width: 40, height: 40)))
        ]
        let background = try context(width: 256, height: 160)
        background.setFillColor(NSColor.white.cgColor)
        background.fill(CGRect(x: 0, y: 0, width: 256, height: 160))
        let output = try LayerExportCompositor().compose(
            CapturedImage(image: try XCTUnwrap(background.makeImage()), scale: 2), shapes: shapes
        )
        let bitmap = NSBitmapImageRep(cgImage: output)
        for x in [60, 180] {
            let top = try XCTUnwrap(bitmap.colorAt(x: x, y: 130)?.usingColorSpace(.deviceRGB))
            let bottom = try XCTUnwrap(bitmap.colorAt(x: x, y: 80)?.usingColorSpace(.deviceRGB))
            XCTAssertGreaterThan(top.redComponent, 0.9, "top at \(x)")
            XCTAssertLessThan(top.blueComponent, 0.1, "top at \(x)")
            XCTAssertGreaterThan(bottom.blueComponent, 0.9, "bottom at \(x)")
            XCTAssertLessThan(bottom.redComponent, 0.1, "bottom at \(x)")
        }
        let cropped: [Shape] = [
            .image(BoardImage(asset: raster, bounds: Rect2(x: 10, y: -20, width: 40, height: 40))),
            .image(BoardImage(asset: svg, bounds: Rect2(x: 70, y: -20, width: 40, height: 40)))
        ]
        let croppedOutput = try LayerExportCompositor().compose(
            CapturedImage(image: try XCTUnwrap(background.makeImage()), scale: 2), shapes: cropped
        )
        let croppedBitmap = NSBitmapImageRep(cgImage: croppedOutput)
        for x in [60, 180] {
            let visible = try XCTUnwrap(croppedBitmap.colorAt(x: x, y: 140)?.usingColorSpace(.deviceRGB))
            XCTAssertGreaterThan(visible.blueComponent, 0.9, "cropped at \(x)")
            XCTAssertLessThan(visible.redComponent, 0.1, "cropped at \(x)")
        }
        for shape in cropped {
            let layer = ShapeLayerFactory.makeContainer(shape, bounds: CGRect(x: 0, y: 0, width: 128, height: 80), scale: 2)
            XCTAssertEqual(layer.sublayers?.first?.frame.height, 20)
        }
    }

    @MainActor
    func testBoardImagesExportCorrectlyWhenClippedOnEveryEdge() throws {
        let source = try context(width: 10, height: 10)
        for (color, rect) in [
            (NSColor.red, CGRect(x: 0, y: 5, width: 5, height: 5)),
            (NSColor.green, CGRect(x: 5, y: 5, width: 5, height: 5)),
            (NSColor.blue, CGRect(x: 0, y: 0, width: 5, height: 5)),
            (NSColor.yellow, CGRect(x: 5, y: 0, width: 5, height: 5))
        ] {
            source.setFillColor(color.cgColor)
            source.fill(rect)
        }
        let raster = ImageAsset(fileName: "test.png", kind: .raster, data: Data([1]), width: 10, height: 10)
        BoardImageCache.shared.insert(raster, content: .raster(try XCTUnwrap(source.makeImage())))
        let data = Data(##"<svg xmlns="http://www.w3.org/2000/svg" width="10" height="10"><rect width="5" height="5" fill="#ff0000"/><rect x="5" width="5" height="5" fill="#00ff00"/><rect y="5" width="5" height="5" fill="#0000ff"/><rect x="5" y="5" width="5" height="5" fill="#ffff00"/></svg>"##.utf8)
        let svg = ImageAsset(fileName: "test.svg", kind: .svg, data: data, width: 10, height: 10)
        BoardImageCache.shared.insert(svg, content: .svg(try XCTUnwrap(NSImage(data: data))))
        let background = try context(width: 256, height: 160)
        background.setFillColor(NSColor.white.cgColor)
        background.fill(CGRect(x: 0, y: 0, width: 256, height: 160))
        let capture = CapturedImage(image: try XCTUnwrap(background.makeImage()), scale: 2)
        let rectangles = [
            Rect2(x: -20, y: 10, width: 40, height: 40),
            Rect2(x: 108, y: 10, width: 40, height: 40),
            Rect2(x: 10, y: -20, width: 40, height: 40),
            Rect2(x: 70, y: 60, width: 40, height: 40)
        ]
        let samples = [
            (10, 130, 130, 110), (10, 90, 130, 70),
            (236, 130, 100, 110), (236, 90, 100, 70),
            (30, 150, 90, 70), (70, 150, 130, 70),
            (150, 10, 90, 90), (190, 10, 130, 90)
        ]
        for asset in [raster, svg] {
            let shapes = rectangles.map { Shape.image(BoardImage(asset: asset, bounds: $0)) }
            let output = try LayerExportCompositor().compose(capture, shapes: shapes)
            let bitmap = NSBitmapImageRep(cgImage: output)
            let reference = Shape.image(BoardImage(asset: asset, bounds: Rect2(x: 40, y: 20, width: 40, height: 40)))
            let referenceBitmap = NSBitmapImageRep(cgImage: try LayerExportCompositor().compose(capture, shapes: [reference]))
            for (x, y, referenceX, referenceY) in samples {
                let color = try XCTUnwrap(bitmap.colorAt(x: x, y: y)?.usingColorSpace(.sRGB))
                let expected = try XCTUnwrap(referenceBitmap.colorAt(x: referenceX, y: referenceY)?.usingColorSpace(.sRGB))
                let components = [expected.redComponent, expected.greenComponent, expected.blueComponent]
                XCTAssertGreaterThan((components.max() ?? 0) - (components.min() ?? 0), 0.5)
                XCTAssertEqual(color.redComponent, expected.redComponent, accuracy: 0.05, "\(asset.kind) at \(x),\(y)")
                XCTAssertEqual(color.greenComponent, expected.greenComponent, accuracy: 0.05, "\(asset.kind) at \(x),\(y)")
                XCTAssertEqual(color.blueComponent, expected.blueComponent, accuracy: 0.05, "\(asset.kind) at \(x),\(y)")
            }
        }
    }

    // contract: C-WB-6
    @MainActor
    func testBoardExportSkipsCaptureAndIncludesColorAndMarks() async throws {
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        defer { try? FileManager.default.removeItem(at: directory) }
        let display = DisplayInfo(id: "A", name: "Board", bounds: Rect2(x: 0, y: 0, width: 128, height: 80),
                                  scale: 2, isPrimary: true)
        let style = Style.make(color: Swatches.all[0], opacity: 1, weight: 6, fontSize: 24)
        let shape = Shape.pen(id: UUID(), style: style, points: [Vec2(x: 10, y: 25), Vec2(x: 110, y: 25)])
        let capture = ForbiddenCapture()
        let service = ExportService(capture: capture, compositor: LayerExportCompositor(),
                                    paths: TestPaths(directory: directory))
        let file = try await service.save(display: display, shapes: [shape], boardBackground: "#1F3D2B")
        let clipboard = FakeClipboard(failures: 0)
        try await service.copy(display: display, shapes: [shape], clipboard: clipboard, boardBackground: "#1F3D2B")
        XCTAssertEqual(capture.calls, 0)
        for data in [try Data(contentsOf: file), try XCTUnwrap(clipboard.png), try XCTUnwrap(clipboard.tiff)] {
            let source = try XCTUnwrap(CGImageSourceCreateWithData(data as CFData, nil))
            let image = try XCTUnwrap(CGImageSourceCreateImageAtIndex(source, 0, nil))
            XCTAssertEqual(image.width, 256)
            XCTAssertEqual(image.height, 160)
            let bitmap = try context(width: 256, height: 160)
            bitmap.draw(image, in: CGRect(x: 0, y: 0, width: 256, height: 160))
            let bytes = try XCTUnwrap(bitmap.data).assumingMemoryBound(to: UInt8.self)
            XCTAssertEqual(Array(UnsafeBufferPointer(start: bytes, count: 4)), [31, 61, 43, 255])
            var markedPixels = 0
            for pixel in 0..<(256 * 160) where bytes[pixel * 4] > 150 && bytes[pixel * 4 + 1] < 30 {
                markedPixels += 1
            }
            XCTAssertGreaterThan(markedPixels, 100)
        }
    }

    // contract: C-EXP-3
    @MainActor
    func testCopyUsesComposedImageRetriesAndDoesNotWriteFile() async throws {
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        defer { try? FileManager.default.removeItem(at: directory) }
        let background = try context(width: 256, height: 160)
        background.setFillColor(NSColor.blue.cgColor)
        background.fill(CGRect(x: 0, y: 0, width: 256, height: 160))
        let capture = CapturedImage(image: try XCTUnwrap(background.makeImage()), scale: 2)
        let display = DisplayInfo(id: "A", name: "Screen", bounds: Rect2(x: 0, y: 0, width: 128, height: 80),
                                  scale: 2, isPrimary: true)
        let style = Style.make(color: Swatches.all[0], opacity: 1, weight: 4, fontSize: 24)
        let shape = Shape.rectangle(id: UUID(), style: style, bounds: Rect2(x: 20, y: 10, width: 60, height: 40))
        let compositor = LayerExportCompositor()
        let exporter = ExportService(capture: FakeCapture(capture), compositor: compositor, paths: TestPaths(directory: directory))
        let clipboard = FakeClipboard(failures: 2)
        try await exporter.copy(display: display, shapes: [shape], clipboard: clipboard)
        XCTAssertEqual(clipboard.calls, 3)
        XCTAssertFalse(FileManager.default.fileExists(atPath: directory.path))
        let expected = try compositor.compose(capture, shapes: [shape])
        let expectedContext = try context(width: 256, height: 160)
        expectedContext.draw(expected, in: CGRect(x: 0, y: 0, width: 256, height: 160))
        let expectedBytes = try XCTUnwrap(expectedContext.data).assumingMemoryBound(to: UInt8.self)
        for data in [try XCTUnwrap(clipboard.png), try XCTUnwrap(clipboard.tiff)] {
            let source = try XCTUnwrap(CGImageSourceCreateWithData(data as CFData, nil))
            let image = try XCTUnwrap(CGImageSourceCreateImageAtIndex(source, 0, nil))
            XCTAssertEqual(image.width, 256)
            XCTAssertEqual(image.height, 160)
            let decoded = try context(width: 256, height: 160)
            decoded.draw(image, in: CGRect(x: 0, y: 0, width: 256, height: 160))
            let bytes = try XCTUnwrap(decoded.data).assumingMemoryBound(to: UInt8.self)
            XCTAssertTrue(UnsafeBufferPointer(start: bytes, count: 256 * 160 * 4)
                .elementsEqual(UnsafeBufferPointer(start: expectedBytes, count: 256 * 160 * 4)))
        }
        let failing = FakeClipboard(failures: 3)
        do {
            try await exporter.copy(display: display, shapes: [], clipboard: failing)
            XCTFail("Expected clipboard failure")
        } catch {
            XCTAssertEqual(error.localizedDescription, ExportError.clipboardUnavailable.localizedDescription)
        }
        XCTAssertEqual(failing.calls, 3)
        XCTAssertFalse(FileManager.default.fileExists(atPath: directory.path))
    }

    @MainActor
    func testExportRevealsCapturedBackgroundThroughPixelErase() throws {
        let style = Style.make(color: Swatches.all[0], opacity: 1, weight: 6, fontSize: 24)
        let line = Shape.pen(id: UUID(), style: style, points: [Vec2(x: 10, y: 25), Vec2(x: 110, y: 25)])
        let erased = line.addingErasedSegments([
            ErasedSegment(start: Vec2(x: 40, y: 25), end: Vec2(x: 60, y: 25), radius: 10)
        ])
        for scale in [1, 2] {
            let width = 128 * scale
            let height = 80 * scale
            let background = try context(width: width, height: height)
            background.setFillColor(NSColor.blue.cgColor)
            background.fill(CGRect(x: 0, y: 0, width: width, height: height))
            let capture = CapturedImage(image: try XCTUnwrap(background.makeImage()), scale: Double(scale))
            let compositor = LayerExportCompositor()
            let original = try compositor.compose(capture, shapes: [line])
            let result = try compositor.compose(capture, shapes: [erased])
            let before = try context(width: width, height: height)
            let after = try context(width: width, height: height)
            before.draw(original, in: CGRect(x: 0, y: 0, width: width, height: height))
            after.draw(result, in: CGRect(x: 0, y: 0, width: width, height: height))
            let originalBytes = try XCTUnwrap(before.data).assumingMemoryBound(to: UInt8.self)
            let resultBytes = try XCTUnwrap(after.data).assumingMemoryBound(to: UInt8.self)
            var revealed = 0
            var retained = 0
            for pixel in 0..<(width * height) {
                let offset = pixel * 4
                if originalBytes[offset] > 150 && originalBytes[offset + 2] < 100 {
                    if resultBytes[offset] < 30 && resultBytes[offset + 2] > 200 { revealed += 1 }
                    if resultBytes[offset] > 150 && resultBytes[offset + 2] < 100 { retained += 1 }
                }
            }
            XCTAssertGreaterThan(revealed, 20 * scale * scale)
            XCTAssertGreaterThan(retained, 20 * scale * scale)
        }
    }

    // contract: C-EXP-1,C-EXP-2
    @MainActor
    func testPngMatchesGoldenOnAsymmetricBackgroundAtBothScales() async throws {
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        defer { try? FileManager.default.removeItem(at: directory) }
        let style = Style.make(color: Swatches.all[0], opacity: 1, weight: 4, fontSize: 24)
        let shape = Shape.arrow(id: UUID(), style: style, start: Vec2(x: 20, y: 20), end: Vec2(x: 100, y: 55))
        for scale in [1, 2] {
            let width = 128 * scale
            let height = 80 * scale
            let background = try context(width: width, height: height)
            background.setFillColor(NSColor.white.cgColor)
            background.fill(CGRect(x: 0, y: 0, width: width, height: height))
            background.setFillColor(NSColor.blue.cgColor)
            background.fill(CGRect(x: 0, y: 0, width: width, height: height / 3))
            let capture = CapturedImage(image: try XCTUnwrap(background.makeImage()), scale: Double(scale))
            let display = DisplayInfo(id: "A", name: "Monitor / \(scale)x", bounds: Rect2(x: 0, y: 0, width: 128, height: 80),
                                      scale: Double(scale), isPrimary: true)
            let service = ExportService(capture: FakeCapture(capture), compositor: LayerExportCompositor(),
                                        paths: TestPaths(directory: directory), clock: { Date(timeIntervalSince1970: 0) })
            let output = try await service.save(display: display, shapes: [shape])
            XCTAssertNotNil(output.lastPathComponent.range(of: "^Drona_[0-9]{8}_[0-9]{6}_Monitor___\(scale)x\\.png$",
                                                            options: .regularExpression))
            let source = try XCTUnwrap(CGImageSourceCreateWithURL(output as CFURL, nil))
            let image = try XCTUnwrap(CGImageSourceCreateImageAtIndex(source, 0, nil))
            XCTAssertEqual(image.width, width)
            XCTAssertEqual(image.height, height)
            let actual = try context(width: width, height: height)
            actual.draw(image, in: CGRect(x: 0, y: 0, width: width, height: height))
            let expected = try context(width: width, height: height)
            expected.draw(capture.image, in: CGRect(x: 0, y: 0, width: width, height: height))
            let goldenURL = try XCTUnwrap(Bundle(for: Self.self).url(forResource: "arrow-\(scale)x", withExtension: "png"))
            let golden = try XCTUnwrap(NSImage(contentsOf: goldenURL)?.cgImage(forProposedRect: nil, context: nil, hints: nil))
            expected.draw(golden, in: CGRect(x: 0, y: 0, width: width, height: height))
            let actualBytes = try XCTUnwrap(actual.data).assumingMemoryBound(to: UInt8.self)
            let expectedBytes = try XCTUnwrap(expected.data).assumingMemoryBound(to: UInt8.self)
            var different = 0
            for pixel in 0..<(width * height) {
                if (0..<4).contains(where: { abs(Int(actualBytes[pixel * 4 + $0]) - Int(expectedBytes[pixel * 4 + $0])) > 20 }) {
                    different += 1
                }
            }
            XCTAssertLessThanOrEqual(different, width * height / 200, "Scale \(scale)x")
        }
    }

    @MainActor
    func testExportFailureAndExistingFileAreNotHidden() async throws {
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
        defer { try? FileManager.default.removeItem(at: directory) }
        let image = try XCTUnwrap(context(width: 128, height: 80).makeImage())
        let capture = CapturedImage(image: image, scale: 1)
        let display = DisplayInfo(id: "A", name: "Screen", bounds: Rect2(x: 0, y: 0, width: 128, height: 80),
                                  scale: 1, isPrimary: true)
        let blocker = directory.appendingPathComponent("not-a-directory")
        try Data().write(to: blocker)
        let failure = ExportService(capture: FakeCapture(capture), compositor: LayerExportCompositor(),
                                    paths: TestPaths(directory: blocker), clock: { Date(timeIntervalSince1970: 0) })
        do {
            _ = try await failure.save(display: display, shapes: [])
            XCTFail("Expected a file-system error")
        } catch { XCTAssertFalse(error is CancellationError) }

        let service = ExportService(capture: FakeCapture(capture), compositor: LayerExportCompositor(),
                                    paths: TestPaths(directory: directory), clock: { Date(timeIntervalSince1970: 0) })
        let original = try await service.save(display: display, shapes: [])
        let bytes = try Data(contentsOf: original)
        do {
            _ = try await service.save(display: display, shapes: [])
            XCTFail("Expected an existing-file error")
        } catch { XCTAssertEqual(try Data(contentsOf: original), bytes) }
        let files = try FileManager.default.contentsOfDirectory(atPath: directory.path)
        XCTAssertFalse(files.contains { $0.hasSuffix(".tmp") })
    }

    @MainActor
    func testMismatchedCaptureAndCancellationDoNotWrite() async throws {
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        defer { try? FileManager.default.removeItem(at: directory) }
        let image = try XCTUnwrap(context(width: 10, height: 10).makeImage())
        let service = ExportService(capture: FakeCapture(CapturedImage(image: image, scale: 1)),
                                    compositor: LayerExportCompositor(), paths: TestPaths(directory: directory))
        let display = DisplayInfo(id: "A", name: "Screen", bounds: Rect2(x: 0, y: 0, width: 128, height: 80),
                                  scale: 1, isPrimary: true)
        do {
            _ = try await service.save(display: display, shapes: [])
            XCTFail("Expected mismatched capture")
        } catch ExportError.invalidCapture {
        } catch { XCTFail("Unexpected error: \(error)") }
        let task = Task { try await service.save(display: display, shapes: []) }
        task.cancel()
        do {
            _ = try await task.value
            XCTFail("Expected cancellation")
        } catch is CancellationError {
        } catch { XCTFail("Unexpected error: \(error)") }
        XCTAssertFalse(FileManager.default.fileExists(atPath: directory.path))
    }

    private func context(width: Int, height: Int) throws -> CGContext {
        try XCTUnwrap(CGContext(data: nil, width: width, height: height, bitsPerComponent: 8, bytesPerRow: width * 4,
                                space: XCTUnwrap(CGColorSpace(name: CGColorSpace.sRGB)),
                                bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
    }
}

@MainActor
private struct FakeCapture: ScreenCapturing {
    let captured: CapturedImage
    init(_ captured: CapturedImage) { self.captured = captured }
    func capture(_ display: DisplayInfo) async throws -> CapturedImage { captured }
}

@MainActor
private final class ForbiddenCapture: ScreenCapturing {
    private(set) var calls = 0
    func capture(_ display: DisplayInfo) async throws -> CapturedImage {
        calls += 1
        throw ExportError.invalidCapture
    }
}

private struct TestPaths: AppPathsProviding {
    let directory: URL
    func exportsDirectory() throws -> URL {
        if Thread.isMainThread { throw CocoaError(.fileWriteUnknown) }
        return directory
    }

}

@MainActor
private final class FakeClipboard: ClipboardWriting {
    private var failures: Int
    private(set) var calls = 0
    private(set) var png: Data?
    private(set) var tiff: Data?
    init(failures: Int) { self.failures = failures }
    func write(png: Data, tiff: Data) -> Bool {
        calls += 1
        if failures > 0 { failures -= 1; return false }
        self.png = png
        self.tiff = tiff
        return true
    }
}
