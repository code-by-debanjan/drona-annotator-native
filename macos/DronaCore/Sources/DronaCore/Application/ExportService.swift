import CoreGraphics
import Foundation
import ImageIO
import UniformTypeIdentifiers

public struct CapturedImage: @unchecked Sendable {
    public let image: CGImage
    public let scale: Double

    public init(image: CGImage, scale: Double) {
        self.image = image
        self.scale = scale
    }

    public func matches(_ display: DisplayInfo) -> Bool {
        let width = display.bounds.width * display.scale
        let height = display.bounds.height * display.scale
        return display.scale.isFinite && display.scale > 0 && scale == display.scale &&
            width.isFinite && height.isFinite && width > 0 && height > 0 &&
            width.rounded() == Double(image.width) && height.rounded() == Double(image.height)
    }
}

@MainActor
public protocol ScreenCapturing {
    func capture(_ display: DisplayInfo) async throws -> CapturedImage
}

@MainActor
public protocol ExportCompositing {
    func compose(_ capture: CapturedImage, shapes: [Shape]) throws -> CGImage
}

@MainActor
public protocol ClipboardWriting {
    func write(png: Data, tiff: Data) -> Bool
}

public protocol AppPathsProviding: Sendable {
    func exportsDirectory() throws -> URL
}

public struct DefaultAppPaths: AppPathsProviding {
    public init() {}

    public func exportsDirectory() throws -> URL {
        guard let pictures = FileManager.default.urls(for: .picturesDirectory, in: .userDomainMask).first else {
            throw ExportError.picturesUnavailable
        }
        return pictures.appendingPathComponent("Drona", isDirectory: true)
    }
}

public enum ExportError: Error, LocalizedError {
    case invalidCapture, compositionFailed, encodingFailed, picturesUnavailable, clipboardUnavailable

    public var errorDescription: String? {
        switch self {
        case .invalidCapture: return "The captured image does not match the selected display."
        case .compositionFailed: return "Could not compose the screenshot."
        case .encodingFailed: return "Could not encode the screenshot as PNG."
        case .picturesUnavailable: return "The Pictures folder is unavailable."
        case .clipboardUnavailable: return "The clipboard could not accept the screenshot."
        }
    }
}

@MainActor
public final class ExportService {
    private let capture: any ScreenCapturing
    private let compositor: any ExportCompositing
    private let paths: any AppPathsProviding
    private let clock: @Sendable () -> Date

    public init(capture: any ScreenCapturing, compositor: any ExportCompositing,
                paths: any AppPathsProviding, clock: @escaping @Sendable () -> Date = { Date() }) {
        self.capture = capture
        self.compositor = compositor
        self.paths = paths
        self.clock = clock
    }

    public func save(display: DisplayInfo, shapes: [Shape], boardBackground: String? = nil) async throws -> URL {
        let image = try await compose(display: display, shapes: shapes, boardBackground: boardBackground)
        let paths = self.paths
        let date = clock()
        let name = display.name
        let worker = Task.detached(priority: .userInitiated) {
            try Self.encodeAndWrite(image.image, name: name, date: date, paths: paths)
        }
        return try await withTaskCancellationHandler {
            try await worker.value
        } onCancel: {
            worker.cancel()
        }
    }

    public func copy(display: DisplayInfo, shapes: [Shape], clipboard: any ClipboardWriting,
                     boardBackground: String? = nil) async throws {
        let image = try await compose(display: display, shapes: shapes, boardBackground: boardBackground)
        let worker = Task.detached(priority: .userInitiated) {
            let png = try Self.encode(image.image, type: .png)
            let tiff = try Self.encode(image.image, type: .tiff)
            return (png, tiff)
        }
        let (png, tiff) = try await withTaskCancellationHandler {
            try await worker.value
        } onCancel: {
            worker.cancel()
        }
        for attempt in 0..<3 {
            try Task.checkCancellation()
            if clipboard.write(png: png, tiff: tiff) { return }
            if attempt < 2 { try await Task.sleep(nanoseconds: 150_000_000) }
        }
        throw ExportError.clipboardUnavailable
    }

    private func compose(display: DisplayInfo, shapes: [Shape], boardBackground: String?) async throws -> CapturedImage {
        try Task.checkCancellation()
        let captured: CapturedImage
        if let boardBackground {
            captured = try Self.boardImage(display: display, color: boardBackground)
        } else {
            captured = try await capture.capture(display)
        }
        try Task.checkCancellation()
        guard captured.matches(display) else { throw ExportError.invalidCapture }
        let composed = try compositor.compose(captured, shapes: shapes)
        guard composed.width == captured.image.width, composed.height == captured.image.height else {
            throw ExportError.compositionFailed
        }
        try Task.checkCancellation()
        return CapturedImage(image: composed, scale: captured.scale)
    }

    private static func boardImage(display: DisplayInfo, color: String) throws -> CapturedImage {
        let width = display.bounds.width * display.scale
        let height = display.bounds.height * display.scale
        guard display.scale.isFinite, display.scale > 0,
              width.isFinite, height.isFinite, width > 0, height > 0,
              width.rounded() < Double(Int.max), height.rounded() < Double(Int.max),
              let hex = CustomColor.parse(color), let rgb = UInt32(hex.dropFirst(), radix: 16),
              let space = CGColorSpace(name: CGColorSpace.sRGB),
              let context = CGContext(data: nil, width: Int(width.rounded()), height: Int(height.rounded()),
                                      bitsPerComponent: 8, bytesPerRow: 0, space: space,
                                      bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue) else {
            throw ExportError.compositionFailed
        }
        context.setFillColor(red: CGFloat((rgb >> 16) & 255) / 255,
                             green: CGFloat((rgb >> 8) & 255) / 255,
                             blue: CGFloat(rgb & 255) / 255, alpha: 1)
        context.fill(CGRect(x: 0, y: 0, width: context.width, height: context.height))
        guard let image = context.makeImage() else { throw ExportError.compositionFailed }
        return CapturedImage(image: image, scale: display.scale)
    }

    private nonisolated static func encodeAndWrite(_ image: CGImage, name: String, date: Date,
                                                    paths: any AppPathsProviding) throws -> URL {
        let data = try encode(image, type: .png)
        try Task.checkCancellation()
        let directory = try paths.exportsDirectory()
        try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
        let formatter = DateFormatter()
        formatter.locale = Locale(identifier: "en_US_POSIX")
        formatter.dateFormat = "yyyyMMdd_HHmmss"
        var sanitized = ""
        for character in name.prefix(64) {
            let safe = character.isLetter || character.isNumber || character == "-" || character == "_"
                ? String(character) : "_"
            guard sanitized.utf8.count + safe.utf8.count <= 120 else { break }
            sanitized += safe
        }
        let safeName = sanitized.trimmingCharacters(in: CharacterSet(charactersIn: "_"))
        let fileName = "Drona_\(formatter.string(from: date))_\(safeName.isEmpty ? "Display" : safeName).png"
        let output = directory.appendingPathComponent(fileName)
        let temporary = directory.appendingPathComponent(".\(UUID().uuidString).tmp")
        defer {
            if FileManager.default.fileExists(atPath: temporary.path) {
                do { try FileManager.default.removeItem(at: temporary) }
                catch { NSLog("Could not remove temporary screenshot: %@", String(describing: error)) }
            }
        }
        try data.write(to: temporary, options: .withoutOverwriting)
        try Task.checkCancellation()
        try FileManager.default.moveItem(at: temporary, to: output)
        return output
    }

    private nonisolated static func encode(_ image: CGImage, type: UTType) throws -> Data {
        try Task.checkCancellation()
        let data = NSMutableData()
        guard let destination = CGImageDestinationCreateWithData(data, type.identifier as CFString, 1, nil) else {
            throw ExportError.encodingFailed
        }
        CGImageDestinationAddImage(destination, image, nil)
        guard CGImageDestinationFinalize(destination) else { throw ExportError.encodingFailed }
        try Task.checkCancellation()
        return data as Data
    }
}
