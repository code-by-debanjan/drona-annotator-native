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
    case invalidCapture, compositionFailed, encodingFailed, picturesUnavailable

    public var errorDescription: String? {
        switch self {
        case .invalidCapture: return "The captured image does not match the selected display."
        case .compositionFailed: return "Could not compose the screenshot."
        case .encodingFailed: return "Could not encode the screenshot as PNG."
        case .picturesUnavailable: return "The Pictures folder is unavailable."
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

    public func save(display: DisplayInfo, shapes: [Shape]) async throws -> URL {
        try Task.checkCancellation()
        let captured = try await capture.capture(display)
        try Task.checkCancellation()
        guard captured.matches(display) else { throw ExportError.invalidCapture }
        let composed = try compositor.compose(captured, shapes: shapes)
        guard composed.width == captured.image.width, composed.height == captured.image.height else {
            throw ExportError.compositionFailed
        }
        try Task.checkCancellation()
        let image = CapturedImage(image: composed, scale: captured.scale)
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

    private nonisolated static func encodeAndWrite(_ image: CGImage, name: String, date: Date,
                                                    paths: any AppPathsProviding) throws -> URL {
        try Task.checkCancellation()
        let data = NSMutableData()
        guard let destination = CGImageDestinationCreateWithData(data, UTType.png.identifier as CFString, 1, nil) else {
            throw ExportError.encodingFailed
        }
        CGImageDestinationAddImage(destination, image, nil)
        guard CGImageDestinationFinalize(destination) else { throw ExportError.encodingFailed }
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
        try (data as Data).write(to: temporary, options: .withoutOverwriting)
        try Task.checkCancellation()
        try FileManager.default.moveItem(at: temporary, to: output)
        return output
    }
}
