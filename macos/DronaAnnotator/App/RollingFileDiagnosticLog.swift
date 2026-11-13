import DronaCore
import Foundation

final class RollingFileDiagnosticLog: DiagnosticLogging {
    private struct WriteAndCloseError: Error {
        let writeError: Error
        let closeError: Error
    }

    private let directory: URL
    private let maxBytes: UInt64
    private let maxFiles: Int
    private let lock = NSLock()
    private let fileManager: FileManager

    init(directory: URL, maxBytes: UInt64 = 1_048_576, maxFiles: Int = 5, fileManager: FileManager = .default) throws {
        precondition(maxBytes > 0 && maxFiles > 0)
        self.directory = directory
        self.maxBytes = maxBytes
        self.maxFiles = maxFiles
        self.fileManager = fileManager
        try fileManager.createDirectory(at: directory, withIntermediateDirectories: true)
    }

    func write(level: DiagnosticLevel, category: String, message: String) throws {
        lock.lock()
        defer { lock.unlock() }

        let line = "\(ISO8601DateFormatter().string(from: Date())) [\(level.rawValue)] \(category): \(message)\n"
        let data = Data(line.utf8)
        let current = fileURL(0)
        if fileManager.fileExists(atPath: current.path) {
            let attributes = try fileManager.attributesOfItem(atPath: current.path)
            guard let size = (attributes[.size] as? NSNumber)?.uint64Value else {
                throw CocoaError(.fileReadUnknown)
            }
            if size > 0 && (size >= maxBytes || UInt64(data.count) > maxBytes - size) {
                try rotate()
            }
        }
        if !fileManager.fileExists(atPath: current.path) {
            guard fileManager.createFile(atPath: current.path, contents: nil) else {
                throw CocoaError(.fileWriteUnknown)
            }
        }
        let handle = try FileHandle(forWritingTo: current)
        do {
            try handle.seekToEnd()
            try handle.write(contentsOf: data)
        } catch let writeError {
            do {
                try handle.close()
            } catch let closeError {
                throw WriteAndCloseError(writeError: writeError, closeError: closeError)
            }
            throw writeError
        }
        try handle.close()
    }

    func recentLines(limit: Int = 100) throws -> [String] {
        precondition(limit > 0)
        lock.lock()
        defer { lock.unlock() }
        let content = try String(contentsOf: fileURL(0), encoding: .utf8)
        return content.split(whereSeparator: \.isNewline).suffix(limit).map(String.init)
    }

    private func fileURL(_ index: Int) -> URL {
        directory.appendingPathComponent(index == 0 ? "drona.log" : "drona.log.\(index)")
    }

    private func rotate() throws {
        if maxFiles == 1 {
            try fileManager.removeItem(at: fileURL(0))
            return
        }
        let oldest = fileURL(maxFiles - 1)
        if fileManager.fileExists(atPath: oldest.path) {
            try fileManager.removeItem(at: oldest)
        }
        for index in stride(from: maxFiles - 2, through: 0, by: -1) {
            let source = fileURL(index)
            if fileManager.fileExists(atPath: source.path) {
                try fileManager.moveItem(at: source, to: fileURL(index + 1))
            }
        }
    }
}
