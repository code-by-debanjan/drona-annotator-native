import Foundation

enum SharedVectors {
    static func url(_ file: String, from source: String = #filePath) throws -> URL {
        var directory = URL(fileURLWithPath: source).deletingLastPathComponent()
        while true {
            let vectors = directory.appendingPathComponent("shared/test-vectors", isDirectory: true)
            if FileManager.default.fileExists(atPath: vectors.path) {
                return vectors.appendingPathComponent(file)
            }
            let parent = directory.deletingLastPathComponent()
            guard parent.path != directory.path else {
                throw CocoaError(.fileNoSuchFile)
            }
            directory = parent
        }
    }
}
