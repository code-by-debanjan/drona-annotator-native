import Foundation

@MainActor
public final class SettingsStore {
    public private(set) var current: AppSettings
    private let url: URL
    private let report: (String) -> Void
    private var pending: Task<Void, Never>?
    private var dirty = false

    public init(url: URL, report: @escaping (String) -> Void) throws {
        self.url = url
        self.report = report
        if !FileManager.default.fileExists(atPath: url.path) {
            current = AppSettings()
            return
        }
        let data = try Data(contentsOf: url)
        do {
            current = try SettingsMigrator.decode(data)
        } catch {
            let backup = url.appendingPathExtension("bak")
            try data.write(to: backup, options: .atomic)
            try FileManager.default.removeItem(at: url)
            report("Corrupt settings were backed up; using defaults: \(error)")
            current = AppSettings()
        }
    }

    public func update(_ change: (inout AppSettings) -> Void) {
        change(&current)
        dirty = true
        pending?.cancel()
        pending = Task { @MainActor [weak self] in
            do {
                try await Task.sleep(nanoseconds: 500_000_000)
            } catch {
                if !Task.isCancelled { self?.report("Settings debounce failed: \(error)") }
                return
            }
            do {
                try self?.flush()
            } catch {
                self?.report("Could not save settings: \(error)")
            }
        }
    }

    public func flush() throws {
        pending?.cancel()
        pending = nil
        guard dirty else { return }
        try FileManager.default.createDirectory(at: url.deletingLastPathComponent(), withIntermediateDirectories: true)
        let encoder = JSONEncoder()
        encoder.outputFormatting = [.prettyPrinted, .sortedKeys]
        try encoder.encode(current).write(to: url, options: .atomic)
        dirty = false
    }
}
