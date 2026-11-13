import DronaCore
import Foundation
import ServiceManagement

@MainActor
struct LoginItemService: LoginItemControlling {
    func state() -> StartupState {
        Self.map(SMAppService.mainApp.status)
    }

    static func map(_ status: SMAppService.Status) -> StartupState {
        switch status {
        case .enabled: return .enabled
        case .notRegistered: return .disabled
        case .requiresApproval: return .disabledByUser
        case .notFound: return .unavailable
        @unknown default:
            NSLog("Unrecognized login item status")
            return .unavailable
        }
    }

    func setEnabled(_ enabled: Bool) throws {
        if enabled {
            try SMAppService.mainApp.register()
        } else {
            try SMAppService.mainApp.unregister()
        }
    }

    func openSystemSettings() { SMAppService.openSystemSettingsLoginItems() }
}
