import Foundation

public protocol DiagnosticLogging {
    func write(level: DiagnosticLevel, category: String, message: String) throws
}

public enum DiagnosticLevel: String {
    case info = "INFO"
    case warning = "WARN"
    case error = "ERROR"
}
