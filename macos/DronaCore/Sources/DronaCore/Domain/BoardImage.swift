import Foundation

public enum ImageKind: String, Codable, Sendable {
    case raster, svg
}

public final class ImageAsset: Codable, Equatable, Sendable {
    public let id: UUID
    public let fileName: String
    public let kind: ImageKind
    public let data: Data
    public let width: Int
    public let height: Int

    public init(id: UUID = UUID(), fileName: String, kind: ImageKind, data: Data, width: Int, height: Int) {
        precondition(width > 0 && height > 0 && !data.isEmpty, "Invalid image asset")
        self.id = id
        self.fileName = fileName
        self.kind = kind
        self.data = data
        self.width = width
        self.height = height
    }

    public static func == (lhs: ImageAsset, rhs: ImageAsset) -> Bool {
        lhs.id == rhs.id && lhs.fileName == rhs.fileName && lhs.kind == rhs.kind &&
            lhs.data == rhs.data && lhs.width == rhs.width && lhs.height == rhs.height
    }
}

public struct BoardImage: Codable, Equatable, Sendable {
    public let id: UUID
    public let asset: ImageAsset
    public let bounds: Rect2

    public init(id: UUID = UUID(), asset: ImageAsset, bounds: Rect2) {
        precondition(bounds.width > 0 && bounds.height > 0, "Invalid image bounds")
        self.id = id
        self.asset = asset
        self.bounds = bounds
    }

    public func replacingBounds(_ bounds: Rect2) -> BoardImage {
        BoardImage(id: id, asset: asset, bounds: bounds)
    }
}
