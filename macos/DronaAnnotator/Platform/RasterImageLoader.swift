import DronaCore
import Foundation
import ImageIO
import UniformTypeIdentifiers
import zlib

enum RasterImageLoadError: LocalizedError, Equatable {
    case nonLocalFile, tooLarge, unsupportedType, invalidImage

    var errorDescription: String? {
        switch self {
        case .nonLocalFile: return "the file is not a local regular file"
        case .tooLarge: return "the file is larger than 25 MB"
        case .unsupportedType: return "the file type is not supported"
        case .invalidImage: return "the image is damaged or does not match its file type"
        }
    }
}

struct LoadedRasterImage {
    let asset: ImageAsset
    let thumbnail: CGImage
}

enum RasterImageLoader {
    static let maximumFileBytes = 25 * 1024 * 1024
    static let maximumDecodedSide = 4096
    private static let types: [String: String] = [
        "png": UTType.png.identifier,
        "jpg": UTType.jpeg.identifier, "jpeg": UTType.jpeg.identifier,
        "bmp": UTType.bmp.identifier, "gif": UTType.gif.identifier,
        "tif": UTType.tiff.identifier, "tiff": UTType.tiff.identifier,
        "ico": UTType.ico.identifier
    ]

    static func load(_ url: URL) async throws -> LoadedRasterImage {
        let task = Task.detached(priority: .userInitiated) { try loadFile(url) }
        return try await withTaskCancellationHandler {
            try await task.value
        } onCancel: {
            task.cancel()
        }
    }

    private static func loadFile(_ url: URL) throws -> LoadedRasterImage {
        try Task.checkCancellation()
        guard url.isFileURL, let expectedType = types[url.pathExtension.lowercased()] else {
            throw url.isFileURL ? RasterImageLoadError.unsupportedType : RasterImageLoadError.nonLocalFile
        }
        let data = try readLocalFile(url)
        if expectedType == UTType.png.identifier, !validPNG(data) {
            throw RasterImageLoadError.invalidImage
        }
        if expectedType == UTType.jpeg.identifier, !validJPEG(data) {
            throw RasterImageLoadError.invalidImage
        }
        if expectedType == UTType.bmp.identifier, !validBMP(data) {
            throw RasterImageLoadError.invalidImage
        }
        if expectedType == UTType.ico.identifier, !validICO(data) {
            throw RasterImageLoadError.invalidImage
        }
        guard let source = CGImageSourceCreateWithData(data as CFData, nil),
              (CGImageSourceGetType(source) as String?) == expectedType,
              CGImageSourceGetCount(source) > 0,
              CGImageSourceGetStatus(source) == .statusComplete,
              CGImageSourceGetStatusAtIndex(source, 0) == .statusComplete,
              let properties = CGImageSourceCopyPropertiesAtIndex(source, 0, nil) as? [CFString: Any],
              let width = properties[kCGImagePropertyPixelWidth] as? Int,
              let height = properties[kCGImagePropertyPixelHeight] as? Int,
              width > 0, height > 0 else {
            throw RasterImageLoadError.invalidImage
        }
        let options: [CFString: Any] = [
            kCGImageSourceCreateThumbnailFromImageAlways: true,
            kCGImageSourceCreateThumbnailWithTransform: true,
            kCGImageSourceThumbnailMaxPixelSize: maximumDecodedSide,
            kCGImageSourceShouldCacheImmediately: true
        ]
        guard let thumbnail = CGImageSourceCreateThumbnailAtIndex(source, 0, options as CFDictionary),
              thumbnail.width > 0, thumbnail.height > 0,
              max(thumbnail.width, thumbnail.height) <= maximumDecodedSide else {
            throw RasterImageLoadError.invalidImage
        }
        try Task.checkCancellation()
        let orientation = properties[kCGImagePropertyOrientation] as? Int ?? 1
        let rotated = (5...8).contains(orientation)
        let asset = ImageAsset(fileName: url.lastPathComponent, kind: .raster, data: data,
                               width: rotated ? height : width, height: rotated ? width : height)
        return LoadedRasterImage(asset: asset, thumbnail: thumbnail)
    }

    static func readLocalFile(_ url: URL) throws -> Data {
        guard url.isFileURL else { throw RasterImageLoadError.nonLocalFile }
        let file = url.resolvingSymlinksInPath()
        let values = try file.resourceValues(forKeys: [.volumeIsLocalKey, .isRegularFileKey, .fileSizeKey])
        guard values.volumeIsLocal == true, values.isRegularFile == true else {
            throw RasterImageLoadError.nonLocalFile
        }
        if let size = values.fileSize, size > maximumFileBytes { throw RasterImageLoadError.tooLarge }

        let handle = try FileHandle(forReadingFrom: file)
        defer {
            do { try handle.close() }
            catch { NSLog("Could not close the selected image file: %@", error.localizedDescription) }
        }
        var data = Data()
        while true {
            try Task.checkCancellation()
            let count = min(1024 * 1024, maximumFileBytes + 1 - data.count)
            guard let chunk = try handle.read(upToCount: count), !chunk.isEmpty else { break }
            data.append(chunk)
            if data.count > maximumFileBytes { throw RasterImageLoadError.tooLarge }
        }
        try Task.checkCancellation()
        return data
    }

    static func validPNG(_ data: Data) -> Bool {
        let signature: [UInt8] = [137, 80, 78, 71, 13, 10, 26, 10]
        guard data.count >= signature.count, data.prefix(signature.count).elementsEqual(signature) else { return false }
        return data.withUnsafeBytes { (bytes: UnsafeRawBufferPointer) in
            guard let base = bytes.baseAddress?.assumingMemoryBound(to: UInt8.self) else { return false }
            func integer(at offset: Int) -> UInt32 {
                (UInt32(base[offset]) << 24) | (UInt32(base[offset + 1]) << 16) |
                    (UInt32(base[offset + 2]) << 8) | UInt32(base[offset + 3])
            }
            var offset = signature.count
            var first = true
            while offset <= bytes.count - 12 {
                let length = Int(integer(at: offset))
                guard length <= bytes.count - offset - 12 else { return false }
                let type = integer(at: offset + 4)
                guard !first || (type == 0x49484452 && length == 13) else { return false }
                let actual = crc32(0, base.advanced(by: offset + 4), uInt(length + 4))
                guard UInt32(actual) == integer(at: offset + 8 + length) else { return false }
                offset += length + 12
                first = false
                if type == 0x49454E44 { return length == 0 && offset == bytes.count }
            }
            return false
        }
    }

    static func validJPEG(_ data: Data) -> Bool {
        return data.withUnsafeBytes { (bytes: UnsafeRawBufferPointer) in
            guard bytes.count >= 4, bytes[0] == 0xFF, bytes[1] == 0xD8 else { return false }
            var offset = 2
            var inScan = false
            var sawScan = false
            while offset < bytes.count {
                if inScan && bytes[offset] != 0xFF {
                    offset += 1
                    continue
                }
                guard bytes[offset] == 0xFF else { return false }
                while offset < bytes.count && bytes[offset] == 0xFF { offset += 1 }
                guard offset < bytes.count else { return false }
                let marker = bytes[offset]
                offset += 1
                if inScan && marker == 0 { continue }
                if marker == 0xD9 { return sawScan }
                if (0xD0...0xD7).contains(marker) || marker == 0x01 {
                    guard inScan else { return false }
                    continue
                }
                inScan = false
                guard marker != 0, marker != 0xD8, offset + 2 <= bytes.count else { return false }
                let length = Int(bytes[offset]) * 256 + Int(bytes[offset + 1])
                guard length >= 2, length <= bytes.count - offset else { return false }
                offset += length
                if marker == 0xDA {
                    inScan = true
                    sawScan = true
                }
            }
            return false
        }
    }

    static func validBMP(_ data: Data) -> Bool {
        return data.withUnsafeBytes { (bytes: UnsafeRawBufferPointer) in
            guard bytes.count >= 14, bytes[0] == 0x42, bytes[1] == 0x4D else { return false }
            func integer(at offset: Int) -> Int {
                Int(bytes[offset]) | Int(bytes[offset + 1]) << 8 |
                    Int(bytes[offset + 2]) << 16 | Int(bytes[offset + 3]) << 24
            }
            let size = integer(at: 2)
            let pixels = integer(at: 10)
            return size >= 14 && size <= bytes.count && pixels >= 14 && pixels < size
        }
    }

    static func validICO(_ data: Data) -> Bool {
        return data.withUnsafeBytes { (bytes: UnsafeRawBufferPointer) in
            guard bytes.count >= 6, bytes[0] == 0, bytes[1] == 0, bytes[2] == 1, bytes[3] == 0 else {
                return false
            }
            let count = Int(bytes[4]) | Int(bytes[5]) << 8
            guard count > 0, count <= (bytes.count - 6) / 16 else { return false }
            let directoryEnd = 6 + count * 16
            func integer(at offset: Int) -> Int {
                Int(bytes[offset]) | Int(bytes[offset + 1]) << 8 |
                    Int(bytes[offset + 2]) << 16 | Int(bytes[offset + 3]) << 24
            }
            for index in 0..<count {
                let entry = 6 + index * 16
                let length = integer(at: entry + 8)
                let offset = integer(at: entry + 12)
                guard length > 0, offset >= directoryEnd, offset <= bytes.count,
                      length <= bytes.count - offset else { return false }
            }
            return true
        }
    }
}
