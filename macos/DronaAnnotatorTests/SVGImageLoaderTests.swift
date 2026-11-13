import DronaCore
@testable import DronaAnnotator
import XCTest

final class SVGImageLoaderTests: XCTestCase {
    func testLoadsLocalSVGWithInternalAndEmbeddedImages() async throws {
        let fixture = try XCTUnwrap(Bundle(for: Self.self).url(forResource: "arrow-1x", withExtension: "png"))
        let encoded = try Data(contentsOf: fixture).base64EncodedString()
        let svg = """
        <svg xmlns="http://www.w3.org/2000/svg" width="100" height="50">
          <defs><linearGradient id="g"><stop offset="0" stop-color="red"/></linearGradient></defs>
          <style type="text/css">rect { fill: url('#g'); }</style>
          <rect width="100" height="50" fill="url(#g)"/>
          <image width="10" height="10" href="data:image/png;base64,\(encoded)"/>
        </svg>
        """
        let image = try await SVGImageLoader.load(try writeSVG(svg))
        XCTAssertEqual(image.asset.kind, .svg)
        XCTAssertEqual(image.asset.width, 100)
        XCTAssertEqual(image.asset.height, 50)
        XCTAssertEqual(image.image.size.width, 100)
    }

    func testRejectsUnsafeXMLAndExternalReferencesBeforeDecode() async throws {
        let nested = Data(#"<svg xmlns="http://www.w3.org/2000/svg"><image href="https://example.invalid/x.png"/></svg>"#.utf8)
            .base64EncodedString()
        let unsafe = [
            #"<!DOCTYPE svg [<!ENTITY x SYSTEM "file:///etc/passwd">]><svg>&x;</svg>"#,
            #"<svg><script>alert(1)</script></svg>"#,
            #"<svg><foreignObject/></svg>"#,
            #"<svg><image href="https://example.invalid/x.png"/></svg>"#,
            #"<svg xmlns:xlink="http://www.w3.org/1999/xlink"><image xlink:href="file:///tmp/x.png"/></svg>"#,
            ##"<svg xml:base="https://example.invalid/"><use href="#x"/></svg>"##,
            #"<svg><style>@import "https://example.invalid/a.css";</style></svg>"#,
            #"<svg><style>@media screen { @import "https://example.invalid/a.css"; }</style></svg>"#,
            #"<svg><style>@media screen { rect { fill: url(https://example.invalid/x); } }</style></svg>"#,
            #"<svg><rect fill="url(https://example.invalid/x)"/></svg>"#,
            #"<svg><rect style="fill:u\72l(https://example.invalid/x)"/></svg>"#,
            #"<svg><rect style="fill:u/**/rl(https://example.invalid/x)"/></svg>"#,
            #"<svg><rect style="background:image-set('https://example.invalid/x' 1x)"/></svg>"#,
            #"<svg><rect style="fill:url('//example.invalid/x')"/></svg>"#,
            #"<svg><set attributeName="href" to="https://example.invalid/x"/></svg>"#,
            #"<svg><image href="data:image/svg+xml;base64,\#(nested)"/></svg>"#,
            #"<?xml-stylesheet href="https://example.invalid/x"?><svg/>"#,
            #"<svg><image href="data:image/png;base64,PHN2Zy8+"/></svg>"#,
            #"<svg><rect onload="fetch('https://example.invalid')"/></svg>"#
        ]
        for source in unsafe {
            do {
                _ = try await SVGImageLoader.load(try writeSVG(source))
                XCTFail("Accepted unsafe SVG: \(source)")
            } catch is SVGImageLoadError {
                continue
            }
        }
    }

    func testLoadsSafeCSSCommentsQuotedFontsAndEmbeddedData() async throws {
        let fixture = try XCTUnwrap(Bundle(for: Self.self).url(forResource: "arrow-1x", withExtension: "png"))
        let encoded = try Data(contentsOf: fixture).base64EncodedString()
        let svg = """
        <svg xmlns="http://www.w3.org/2000/svg" width="100" height="50">
          <style type="text/css">/* exported style */ text { font-family: 'Arial'; fill: rgb(0 0 0 / 50%); }
          rect { fill: url("data:image/png;base64,\(encoded)"); }
          @media screen { rect { opacity: 0.8; } }
          @supports (fill: red) { text { fill: red; } }</style>
          <text x="0" y="20">Hello</text><rect width="10" height="10"/>
        </svg>
        """
        let image = try await SVGImageLoader.load(try writeSVG(svg))
        XCTAssertEqual(image.asset.width, 100)
    }

    func testRejectsMalformedSVGAndEncodedDoctype() async throws {
        let dtd = #"<!DOCTYPE svg [<!ENTITY x SYSTEM "file:///etc/passwd">]><svg>&x;</svg>"#
        let samples = [
            Data("<svg><rect></svg>".utf8),
            try XCTUnwrap(dtd.data(using: .utf16LittleEndian)),
            try XCTUnwrap(dtd.data(using: .utf16BigEndian)),
            try XCTUnwrap(dtd.data(using: .utf32LittleEndian))
        ]
        for data in samples {
            let url = try directory().appendingPathComponent(UUID().uuidString + ".svg")
            try data.write(to: url)
            do {
                _ = try await SVGImageLoader.load(url)
                XCTFail("Accepted malformed SVG")
            } catch is SVGImageLoadError {
                continue
            }
        }
    }

    private func writeSVG(_ text: String) throws -> URL {
        let url = try directory().appendingPathComponent(UUID().uuidString + ".svg")
        try Data(text.utf8).write(to: url)
        return url
    }

    private func directory() throws -> URL {
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: false)
        addTeardownBlock { try FileManager.default.removeItem(at: directory) }
        return directory
    }
}
