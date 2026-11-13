import DronaCore
import XCTest

final class LoginItemTests: XCTestCase {
    // contract: C-LOGIN-1,C-LOGIN-2,C-LOGIN-3
    func testReadsSystemStateAndDoesNotRegisterAutomatically() async {
        await MainActor.run {
            let service = FakeLoginItem()
            let model = GeneralSettingsViewModel(service: service)
            model.refresh()
            XCTAssertEqual(model.state, .disabled)
            XCTAssertTrue(service.requests.isEmpty)
            model.setEnabled(true)
            XCTAssertEqual(model.state, .enabled)
            XCTAssertEqual(service.requests, [true])
            model.setEnabled(false)
            XCTAssertEqual(model.state, .disabled)
            XCTAssertEqual(service.requests, [true, false])
        }
    }

    func testApprovalPolicyAndUnavailableStatesDoNotRegister() async {
        await MainActor.run {
            let service = FakeLoginItem()
            let model = GeneralSettingsViewModel(service: service)
            model.refresh()
            for state in [StartupState.disabledByUser, .disabledByPolicy, .unavailable] {
                service.current = state
                model.setEnabled(true)
                XCTAssertEqual(model.state, state)
            }
            XCTAssertTrue(service.requests.isEmpty)
            model.openSystemSettings()
            XCTAssertEqual(service.opened, 1)
        }
    }

    func testFailureIsReportedAndSystemStateIsReread() async {
        await MainActor.run {
            let service = FakeLoginItem()
            let model = GeneralSettingsViewModel(service: service)
            model.refresh()
            service.fail = true
            model.setEnabled(true)
            XCTAssertEqual(model.state, .disabled)
            XCTAssertNotNil(model.error)
            model.setEnabled(true)
            XCTAssertEqual(service.requests, [true])
            service.current = .disabledByUser
            model.refresh()
            XCTAssertNil(model.error)
            XCTAssertEqual(model.state, .disabledByUser)
        }
    }

    func testRegistrationMayRequireApproval() async {
        await MainActor.run {
            let service = FakeLoginItem()
            service.afterEnable = .disabledByUser
            let model = GeneralSettingsViewModel(service: service)
            model.refresh()
            model.setEnabled(true)
            XCTAssertEqual(model.state, .disabledByUser)
            model.refresh()
            XCTAssertEqual(service.requests, [true])
        }
    }
}

@MainActor
private final class FakeLoginItem: LoginItemControlling {
    var current: StartupState = .disabled
    var requests: [Bool] = []
    var opened = 0
    var fail = false
    var afterEnable: StartupState?
    func state() -> StartupState { current }
    func setEnabled(_ enabled: Bool) throws {
        requests.append(enabled)
        if fail { throw CocoaError(.fileWriteNoPermission) }
        current = enabled ? (afterEnable ?? .enabled) : .disabled
    }
    func openSystemSettings() { opened += 1 }
}
