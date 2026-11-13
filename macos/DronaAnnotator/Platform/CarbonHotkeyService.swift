import Carbon.HIToolbox
import DronaCore
import Observation

enum HotkeyFailure: Error, Equatable, CustomStringConvertible {
    case install(OSStatus)
    case alreadyInUse
    case invalid
    case reserved
    case duplicate(AppAction)
    case register(OSStatus)
    case unregister(OSStatus)
    case identifiersExhausted
    case stopped

    var description: String {
        switch self {
        case .install(let status): "Could not install the macOS hotkey handler (error \(status))."
        case .alreadyInUse: "The shortcut is already in use by another application."
        case .invalid: "The shortcut is not supported on macOS."
        case .reserved: "The shortcut is reserved by macOS."
        case .duplicate(let action): "The shortcut is already assigned to \(action.rawValue)."
        case .register(let status): "macOS could not register the shortcut (error \(status))."
        case .unregister(let status): "macOS could not release the shortcut (error \(status))."
        case .identifiersExhausted: "The hotkey identifier limit was reached."
        case .stopped: "The hotkey service has stopped."
        }
    }
}

@MainActor @Observable
final class CarbonHotkeyService {
    private struct Registration {
        let id: UInt32
        let combo: KeyCombo
    }

    private let native: any HotkeyNative
    let map: ShortcutMap
    private let supportedActions: Set<AppAction>
    private var disabledActions: Set<AppAction> = []
    private var registrations: [AppAction: Registration] = [:]
    private var orphanedIDs: Set<UInt32> = []
    private var nextID: UInt32 = 1
    private var alwaysActive = false
    private var drawingActive = false
    private var manualSuspended = false
    private var suspensionTokens: Set<UUID> = []
    private var suspended: Bool { manualSuspended || !suspensionTokens.isEmpty }
    var isSafelySuspended: Bool { suspended && registrations.isEmpty && orphanedIDs.isEmpty }
    private var stopped = false
    var onPressed: ((AppAction) -> Void)?
    var onFailure: ((AppAction, HotkeyFailure) -> Void)?

    init(native: any HotkeyNative, map: ShortcutMap, supportedActions: Set<AppAction>) {
        self.native = native
        self.map = map
        self.supportedActions = supportedActions
        native.onPressed = { [weak self] id in self?.receive(id) }
    }

    func start() {
        guard !stopped else { return }
        alwaysActive = true
        reconcile()
    }

    func setScope(_ scope: HotkeyScope, active: Bool) {
        guard !stopped else { return }
        switch scope {
        case .always: alwaysActive = active
        case .drawing: drawingActive = active
        }
        reconcile()
    }

    func suspendAll() {
        guard !stopped, !manualSuspended else { return }
        manualSuspended = true
        reconcile()
    }

    func resumeAll() {
        guard !stopped, manualSuspended else { return }
        manualSuspended = false
        reconcile()
    }

    func suspend() -> UUID {
        let token = UUID()
        suspensionTokens.insert(token)
        reconcile()
        return token
    }

    func resume(_ token: UUID) {
        guard suspensionTokens.remove(token) != nil else {
            NSLog("Unknown hotkey suspension token")
            return
        }
        reconcile()
    }

    func isRegistered(_ action: AppAction) -> Bool {
        registrations[action] != nil && shouldRegister(action)
    }

    func setAction(_ action: AppAction, enabled: Bool) {
        guard supportedActions.contains(action) else {
            NSLog("Cannot change an unsupported hotkey action: %@", action.rawValue)
            return
        }
        if enabled { disabledActions.remove(action) } else { disabledActions.insert(action) }
        reconcile()
    }

    @discardableResult
    func setBinding(_ action: AppAction, combo: KeyCombo?) -> Result<Void, HotkeyFailure> {
        guard !stopped else { return .failure(.stopped) }
        guard supportedActions.contains(action) else { return .failure(.invalid) }
        if map.get(action) == combo {
            if let combo, shouldRegister(action), registrations[action] == nil {
                switch register(combo) {
                case .success(let registration): registrations[action] = registration
                case .failure(let failure): return .failure(failure)
                }
            }
            return .success(())
        }
        if let combo {
            guard KeyCodeMap.modifiers(for: combo.modifiers) != nil else { return .failure(.invalid) }
            switch ShortcutValidator.validate(action, combo: combo, map: map, isReserved: MacReservedShortcuts.contains) {
            case .ok: break
            case .invalid: return .failure(.invalid)
            case .reserved: return .failure(.reserved)
            case .duplicate(let other): return .failure(.duplicate(other))
            }
        }

        var candidate: Registration?
        if let combo {
            switch register(combo) {
            case .success(let registration): candidate = registration
            case .failure(let failure): return .failure(failure)
            }
        }
        if let old = registrations[action] {
            let status = native.unregister(id: old.id)
            if status != noErr {
                if let candidate { releaseCandidate(candidate, action: action) }
                let failure = HotkeyFailure.unregister(status)
                onFailure?(action, failure)
                return .failure(failure)
            }
            registrations.removeValue(forKey: action)
        }
        if let candidate {
            if shouldRegister(action) {
                registrations[action] = candidate
            } else {
                let status = native.unregister(id: candidate.id)
                if status != noErr {
                    orphanedIDs.insert(candidate.id)
                    let failure = HotkeyFailure.unregister(status)
                    onFailure?(action, failure)
                    return .failure(failure)
                }
            }
        }
        map.set(action, combo: combo)
        return .success(())
    }

    @discardableResult
    func swapBindings(_ first: AppAction, _ second: AppAction) -> Result<Void, HotkeyFailure> {
        guard !stopped else { return .failure(.stopped) }
        guard suspended, registrations.isEmpty, orphanedIDs.isEmpty, first != second,
              supportedActions.contains(first), supportedActions.contains(second) else {
            return .failure(.invalid)
        }
        let firstCombo = map.get(first)
        let secondCombo = map.get(second)
        guard firstCombo != secondCombo else { return .failure(.invalid) }
        for (action, combo) in [(first, secondCombo), (second, firstCombo)] {
            guard let combo else { continue }
            guard KeyCodeMap.modifiers(for: combo.modifiers) != nil else { return .failure(.invalid) }
            if MacReservedShortcuts.contains(combo) { return .failure(.reserved) }
            if let other = AppAction.allCases.first(where: { $0 != first && $0 != second && map.get($0) == combo }) {
                return .failure(.duplicate(other))
            }
            switch register(combo) {
            case .failure(let failure):
                return .failure(failure)
            case .success(let registration):
                let status = native.unregister(id: registration.id)
                if status != noErr {
                    orphanedIDs.insert(registration.id)
                    let failure = HotkeyFailure.unregister(status)
                    onFailure?(action, failure)
                    return .failure(failure)
                }
            }
        }
        map.set(first, combo: secondCombo)
        map.set(second, combo: firstCombo)
        return .success(())
    }

    @discardableResult
    func resetBindings() -> Result<Void, HotkeyFailure> {
        guard !stopped else { return .failure(.stopped) }
        guard suspended, registrations.isEmpty, orphanedIDs.isEmpty else { return .failure(.invalid) }
        let defaults = DefaultShortcuts.macOS
        let actions = AppAction.allCases.filter { supportedActions.contains($0) }
        for action in actions {
            guard let combo = defaults[action] else { continue }
            guard KeyCodeMap.modifiers(for: combo.modifiers) != nil else { return .failure(.invalid) }
            if MacReservedShortcuts.contains(combo) { return .failure(.reserved) }
            if let other = AppAction.allCases.first(where: {
                $0 != action && (supportedActions.contains($0) ? defaults[$0] : map.get($0)) == combo
            }) {
                return .failure(.duplicate(other))
            }
            switch register(combo) {
            case .failure(let failure): return .failure(failure)
            case .success(let registration):
                let status = native.unregister(id: registration.id)
                if status != noErr {
                    orphanedIDs.insert(registration.id)
                    let failure = HotkeyFailure.unregister(status)
                    onFailure?(action, failure)
                    return .failure(failure)
                }
            }
        }
        for action in actions { map.set(action, combo: defaults[action]) }
        return .success(())
    }

    func stop() {
        guard !stopped else { return }
        stopped = true
        for (action, registration) in registrations {
            let status = native.unregister(id: registration.id)
            if status != noErr {
                NSLog("Could not release %@ hotkey: %d", action.rawValue, status)
            }
        }
        registrations.removeAll()
        for id in orphanedIDs {
            let status = native.unregister(id: id)
            if status != noErr { NSLog("Could not release temporary hotkey %u: %d", id, status) }
        }
        orphanedIDs.removeAll()
        native.onPressed = nil
        native.stop()
    }

    private func shouldRegister(_ action: AppAction) -> Bool {
        guard !stopped, !suspended, supportedActions.contains(action), !disabledActions.contains(action) else { return false }
        switch ShortcutScopes.scope(for: action) {
        case .always: return alwaysActive
        case .drawing: return drawingActive
        }
    }

    private func reconcile() {
        for action in AppAction.allCases where supportedActions.contains(action) {
            if shouldRegister(action), let combo = map.get(action) {
                guard registrations[action] == nil else { continue }
                switch register(combo) {
                case .success(let registration): registrations[action] = registration
                case .failure(let failure): onFailure?(action, failure)
                }
            } else if let registration = registrations[action] {
                let status = native.unregister(id: registration.id)
                if status == noErr {
                    registrations.removeValue(forKey: action)
                } else {
                    onFailure?(action, .unregister(status))
                }
            }
        }
    }

    private func register(_ combo: KeyCombo) -> Result<Registration, HotkeyFailure> {
        guard nextID < UInt32.max else { return .failure(.identifiersExhausted) }
        let id = nextID
        nextID += 1
        let status = native.register(combo, id: id)
        switch status {
        case noErr: return .success(Registration(id: id, combo: combo))
        case OSStatus(eventHotKeyExistsErr): return .failure(.alreadyInUse)
        case OSStatus(eventHotKeyInvalidErr): return .failure(.invalid)
        default: return .failure(.register(status))
        }
    }

    private func releaseCandidate(_ registration: Registration, action: AppAction) {
        let status = native.unregister(id: registration.id)
        if status != noErr {
            orphanedIDs.insert(registration.id)
            onFailure?(action, .unregister(status))
        }
    }

    private func receive(_ id: UInt32) {
        guard let (action, registration) = registrations.first(where: { $0.value.id == id }),
              shouldRegister(action), map.get(action) == registration.combo else { return }
        onPressed?(action)
    }
}
