import Foundation
import Observation

public enum StartupState: Equatable, Sendable {
    case disabled, enabled, disabledByUser, disabledByPolicy, unavailable
}

@MainActor
public protocol LoginItemControlling {
    func state() -> StartupState
    func setEnabled(_ enabled: Bool) throws
    func openSystemSettings()
}

@MainActor @Observable
public final class GeneralSettingsViewModel {
    private let service: any LoginItemControlling
    public private(set) var state: StartupState = .unavailable
    public private(set) var error: String?

    public init(service: any LoginItemControlling) {
        self.service = service
    }

    public func refresh() {
        state = service.state()
        error = nil
    }

    public func setEnabled(_ enabled: Bool) {
        state = service.state()
        guard error == nil, state == .enabled || state == .disabled,
              enabled != (state == .enabled) else { return }
        do {
            try service.setEnabled(enabled)
            state = service.state()
        } catch {
            state = service.state()
            self.error = error.localizedDescription
        }
    }

    public func openSystemSettings() { service.openSystemSettings() }
}
