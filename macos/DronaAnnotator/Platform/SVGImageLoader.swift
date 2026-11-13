import AppKit
import DronaCore
import Foundation
import ImageIO
import UniformTypeIdentifiers

enum SVGImageLoadError: LocalizedError {
    case unsafeOrInvalid, unsupported

    var errorDescription: String? {
        switch self {
        case .unsafeOrInvalid: return "the SVG is damaged or contains unsafe content"
        case .unsupported: return "SVG decoding is unavailable on this macOS version"
        }
    }
}

struct LoadedSVGImage {
    let asset: ImageAsset
    let image: NSImage
}

enum SVGImageLoader {
    static func load(_ url: URL) async throws -> LoadedSVGImage {
        let task = Task.detached(priority: .userInitiated) {
            guard url.pathExtension.lowercased() == "svg" else { throw RasterImageLoadError.unsupportedType }
            let data = try RasterImageLoader.readLocalFile(url)
            guard SVGValidator.validate(data) else { throw SVGImageLoadError.unsafeOrInvalid }
            try Task.checkCancellation()
            guard let image = NSImage(data: data) else { throw SVGImageLoadError.unsupported }
            let size = image.size
            guard size.width.isFinite, size.height.isFinite, size.width > 0, size.height > 0,
                  size.width < Double(Int.max / 2), size.height < Double(Int.max / 2) else {
                throw SVGImageLoadError.unsafeOrInvalid
            }
            try Task.checkCancellation()
            let asset = ImageAsset(fileName: url.lastPathComponent, kind: .svg, data: data,
                                   width: max(1, Int(ceil(size.width))), height: max(1, Int(ceil(size.height))))
            return LoadedSVGImage(asset: asset, image: image)
        }
        return try await withTaskCancellationHandler {
            try await task.value
        } onCancel: {
            task.cancel()
        }
    }
}

private final class SVGValidator: NSObject, XMLParserDelegate {
    private final class Budget {
        var pixels = 0
    }

    private let budget: Budget
    private let depth: Int
    private var valid = true
    private var sawRoot = false
    private var elementDepth = 0
    private var styleDepth: Int?
    private var style = ""
    private var embeddedSVGs: [Data] = []
    private static let forbiddenElements: Set<String> = [
        "script", "foreignobject", "iframe", "audio", "video", "link",
        "animate", "animatemotion", "animatetransform", "set", "mpath"
    ]

    private init(budget: Budget, depth: Int) {
        self.budget = budget
        self.depth = depth
    }

    static func validate(_ data: Data) -> Bool {
        validate(data, budget: Budget(), depth: 0)
    }

    private static func validate(_ data: Data, budget: Budget, depth: Int) -> Bool {
        guard depth <= 4, let text = xmlText(data), !text.contains("\0"),
              text.range(of: "<!DOCTYPE", options: .caseInsensitive) == nil,
              text.range(of: "<!ENTITY", options: .caseInsensitive) == nil else { return false }
        let validator = SVGValidator(budget: budget, depth: depth)
        let parser = XMLParser(data: data)
        parser.shouldResolveExternalEntities = false
        parser.delegate = validator
        guard parser.parse(), validator.valid, validator.sawRoot, validator.elementDepth == 0 else { return false }
        return validator.embeddedSVGs.allSatisfy { validate($0, budget: budget, depth: depth + 1) }
    }

    private static func xmlText(_ data: Data) -> String? {
        let prefix = Array(data.prefix(4))
        let encoding: String.Encoding
        if prefix == [0, 0, 0xFE, 0xFF] || prefix == [0, 0, 0, 0x3C] {
            encoding = .utf32BigEndian
        } else if prefix == [0xFF, 0xFE, 0, 0] || prefix == [0x3C, 0, 0, 0] {
            encoding = .utf32LittleEndian
        } else if prefix.starts(with: [0xFE, 0xFF]) || (prefix.count == 4 && prefix[0] == 0 && prefix[1] == 0x3C) {
            encoding = .utf16BigEndian
        } else if prefix.starts(with: [0xFF, 0xFE]) || (prefix.count == 4 && prefix[0] == 0x3C && prefix[1] == 0) {
            encoding = .utf16LittleEndian
        } else {
            encoding = .utf8
        }
        return String(data: data, encoding: encoding)
    }

    func parser(_ parser: XMLParser, didStartElement elementName: String, namespaceURI: String?,
                qualifiedName qName: String?, attributes attributeDict: [String: String]) {
        elementDepth += 1
        let name = Self.localName(elementName)
        if elementDepth == 1 {
            guard !sawRoot, name == "svg" else { reject(parser); return }
            sawRoot = true
        }
        guard !Self.forbiddenElements.contains(name), styleDepth == nil else { reject(parser); return }
        if name == "style" {
            styleDepth = elementDepth
            style = ""
        }
        for (rawName, value) in attributeDict {
            let lower = rawName.lowercased()
            if lower == "xmlns" || lower.hasPrefix("xmlns:") { continue }
            let name = Self.localName(rawName)
            if name.hasPrefix("on") || lower == "xml:base" || name == "src" || name == "srcset" {
                reject(parser)
                return
            }
            if Self.localName(elementName) == "style", name == "type", value.lowercased() == "text/css" {
                continue
            }
            if name == "href" {
                guard safeReference(value) else { reject(parser); return }
            } else if !safeCSS(value) {
                reject(parser)
                return
            }
        }
    }

    func parser(_ parser: XMLParser, didEndElement elementName: String, namespaceURI: String?, qualifiedName qName: String?) {
        if styleDepth == elementDepth {
            guard safeCSS(style) else { reject(parser); return }
            styleDepth = nil
            style = ""
        }
        elementDepth -= 1
    }

    func parser(_ parser: XMLParser, foundCharacters string: String) {
        if styleDepth != nil { style += string }
    }

    func parser(_ parser: XMLParser, foundCDATA CDATABlock: Data) {
        guard styleDepth != nil else { return }
        guard let text = String(data: CDATABlock, encoding: .utf8) else { reject(parser); return }
        style += text
    }

    func parser(_ parser: XMLParser, foundProcessingInstructionWithTarget target: String, data: String?) {
        reject(parser)
    }

    func parser(_ parser: XMLParser, resolveExternalEntityName name: String, systemID: String?) -> Data? {
        reject(parser)
        return nil
    }

    private func reject(_ parser: XMLParser) {
        valid = false
        parser.abortParsing()
    }

    private static func localName(_ name: String) -> String {
        String(name.split(separator: ":").last ?? Substring(name)).lowercased()
    }

    private func safeCSS(_ value: String) -> Bool {
        guard !value.contains("\\"), let text = Self.withoutCSSComments(value) else { return false }
        let lower = text.lowercased()
        let atRules = lower.replacingOccurrences(of: #"@(?:media|supports)\b"#, with: "",
                                                  options: .regularExpression)
        guard !atRules.contains("@"), !lower.contains("image-set"),
              !lower.contains("cross-fade"), !lower.contains("expression"),
              lower.range(of: #"\b(?:image|src|paint)\s*\("#, options: .regularExpression) == nil else { return false }
        var cursor = text.startIndex
        let pattern = #"(?i)\burl\s*\("#
        while let match = text.range(of: pattern, options: .regularExpression, range: cursor..<text.endIndex) {
            guard Self.noExternalScheme(text[cursor..<match.lowerBound]) else { return false }
            var start = match.upperBound
            while start < text.endIndex && text[start].isWhitespace { text.formIndex(after: &start) }
            guard start < text.endIndex else { return false }
            let quote: Character? = text[start] == "\"" || text[start] == "'" ? text[start] : nil
            if quote != nil { text.formIndex(after: &start) }
            let end: String.Index
            if let quote {
                guard let closing = text[start...].firstIndex(of: quote) else { return false }
                end = closing
                cursor = text.index(after: closing)
                while cursor < text.endIndex && text[cursor].isWhitespace { text.formIndex(after: &cursor) }
                guard cursor < text.endIndex && text[cursor] == ")" else { return false }
            } else {
                guard let closing = text[start...].firstIndex(of: ")") else { return false }
                end = closing
                cursor = closing
                guard !text[start..<end].contains("("), !text[start..<end].contains("\""),
                      !text[start..<end].contains("'") else { return false }
            }
            guard safeReference(String(text[start..<end])) else { return false }
            text.formIndex(after: &cursor)
        }
        return Self.noExternalScheme(text[cursor...])
    }

    private static func noExternalScheme(_ text: Substring) -> Bool {
        text.range(of: #"(?i)\b(?:https?|file|ftp|data|javascript)\s*:"#, options: .regularExpression) == nil
    }

    private static func withoutCSSComments(_ text: String) -> String? {
        var result = ""
        var index = text.startIndex
        var quote: Character?
        while index < text.endIndex {
            let char = text[index]
            let next = text.index(after: index)
            if quote == nil, char == "/", next < text.endIndex, text[next] == "*" {
                guard let end = text.range(of: "*/", range: text.index(after: next)..<text.endIndex) else { return nil }
                index = end.upperBound
                continue
            }
            if char == "\"" || char == "'" {
                if quote == nil { quote = char }
                else if quote == char { quote = nil }
            }
            result.append(char)
            index = next
        }
        return quote == nil ? result : nil
    }

    private func safeReference(_ raw: String) -> Bool {
        let value = raw.trimmingCharacters(in: .whitespacesAndNewlines)
        if value.hasPrefix("#") {
            return value.count > 1 && value.dropFirst().rangeOfCharacter(from: .whitespacesAndNewlines) == nil &&
                !value.dropFirst().contains("/") && !value.dropFirst().contains("#")
        }
        guard value.lowercased().hasPrefix("data:"), let comma = value.firstIndex(of: ",") else { return false }
        let header = value[value.index(value.startIndex, offsetBy: 5)..<comma].lowercased().split(separator: ";")
        guard let media = header.first, header.dropFirst().allSatisfy({ $0 == "base64" || $0 == "charset=utf-8" }),
              header.filter({ $0 == "base64" }).count <= 1,
              let encoded = Self.percentDecode(value[value.index(after: comma)...]) else { return false }
        let bytes: Data
        if header.contains("base64") {
            guard let string = String(data: encoded, encoding: .utf8),
                  let decoded = Data(base64Encoded: string) else { return false }
            bytes = decoded
        } else {
            bytes = encoded
        }
        guard !bytes.isEmpty else { return false }
        if media == "image/svg+xml" {
            guard depth < 4 else { return false }
            embeddedSVGs.append(bytes)
            return true
        }
        let types: [Substring: String] = [
            "image/png": UTType.png.identifier, "image/jpeg": UTType.jpeg.identifier,
            "image/gif": UTType.gif.identifier, "image/bmp": UTType.bmp.identifier,
            "image/tiff": UTType.tiff.identifier, "image/x-icon": UTType.ico.identifier,
            "image/vnd.microsoft.icon": UTType.ico.identifier
        ]
        guard let expected = types[media],
              expected != UTType.png.identifier || RasterImageLoader.validPNG(bytes),
              expected != UTType.jpeg.identifier || RasterImageLoader.validJPEG(bytes),
              expected != UTType.bmp.identifier || RasterImageLoader.validBMP(bytes),
              expected != UTType.ico.identifier || RasterImageLoader.validICO(bytes),
              let source = CGImageSourceCreateWithData(bytes as CFData, nil),
              (CGImageSourceGetType(source) as String?) == expected,
              CGImageSourceGetCount(source) > 0,
              CGImageSourceGetStatus(source) == .statusComplete else { return false }
        for index in 0..<CGImageSourceGetCount(source) {
            guard CGImageSourceGetStatusAtIndex(source, index) == .statusComplete,
                  let properties = CGImageSourceCopyPropertiesAtIndex(source, index, nil) as? [CFString: Any],
                  let width = properties[kCGImagePropertyPixelWidth] as? Int,
                  let height = properties[kCGImagePropertyPixelHeight] as? Int,
                  width > 0, height > 0, width <= 4096, height <= 4096 else { return false }
            let pixels = width * height
            guard budget.pixels <= 4096 * 4096 - pixels else { return false }
            budget.pixels += pixels
        }
        return true
    }

    private static func percentDecode(_ value: Substring) -> Data? {
        let input = Array(value.utf8)
        var result = Data()
        var index = 0
        func digit(_ byte: UInt8) -> UInt8? {
            switch byte {
            case 48...57: return byte - 48
            case 65...70: return byte - 65 + 10
            case 97...102: return byte - 97 + 10
            default: return nil
            }
        }
        while index < input.count {
            if input[index] == 37 {
                guard index + 2 < input.count, let high = digit(input[index + 1]), let low = digit(input[index + 2]) else {
                    return nil
                }
                result.append(high * 16 + low)
                index += 3
            } else {
                result.append(input[index])
                index += 1
            }
        }
        return result
    }
}
