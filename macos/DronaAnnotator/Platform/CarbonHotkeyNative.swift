import Carbon.HIToolbox
import DronaCore
import Foundation

@MainActor
protocol HotkeyNative: AnyObject {
    var onPressed: ((UInt32) -> Void)? { get set }
    func register(_ combo: KeyCombo, id: UInt32) -> OSStatus
    func unregister(id: UInt32) -> OSStatus
    func stop()
}

@MainActor
final class CarbonHotkeyNative: HotkeyNative {
    private static let signature: OSType = 0x44524E41
    private var handler: EventHandlerRef?
    private var registrations: [UInt32: EventHotKeyRef] = [:]
    var onPressed: ((UInt32) -> Void)?

    init() throws {
        var type = EventTypeSpec(eventClass: OSType(kEventClassKeyboard), eventKind: UInt32(kEventHotKeyPressed))
        let context = Unmanaged.passRetained(self).toOpaque()
        let status = InstallEventHandler(GetApplicationEventTarget(), { _, event, context in
            guard let event, let context else { return OSStatus(eventNotHandledErr) }
            var identifier = EventHotKeyID()
            let status = GetEventParameter(event, EventParamName(kEventParamDirectObject),
                                           EventParamType(typeEventHotKeyID), nil,
                                           MemoryLayout<EventHotKeyID>.size, nil, &identifier)
            guard status == noErr, identifier.signature == 0x44524E41 else { return OSStatus(eventNotHandledErr) }
            let owner = Unmanaged<CarbonHotkeyNative>.fromOpaque(context).takeUnretainedValue()
            let id = identifier.id
            DispatchQueue.main.async { [weak owner] in owner?.onPressed?(id) }
            return noErr
        }, 1, &type, context, &handler)
        guard status == noErr, handler != nil else {
            Unmanaged<CarbonHotkeyNative>.fromOpaque(context).release()
            throw HotkeyFailure.install(status == noErr ? OSStatus(eventHotKeyInvalidErr) : status)
        }
    }

    func register(_ combo: KeyCombo, id: UInt32) -> OSStatus {
        guard let modifiers = KeyCodeMap.modifiers(for: combo.modifiers) else { return OSStatus(eventHotKeyInvalidErr) }
        var reference: EventHotKeyRef?
        let status = RegisterEventHotKey(KeyCodeMap.code(for: combo.key), modifiers,
                                         EventHotKeyID(signature: Self.signature, id: id),
                                         GetApplicationEventTarget(), OptionBits(kEventHotKeyExclusive), &reference)
        guard status == noErr else { return status }
        guard let reference else { return OSStatus(eventHotKeyInvalidErr) }
        registrations[id] = reference
        return noErr
    }

    func unregister(id: UInt32) -> OSStatus {
        guard let reference = registrations[id] else { return OSStatus(eventHotKeyInvalidErr) }
        let status = UnregisterEventHotKey(reference)
        if status == noErr { registrations.removeValue(forKey: id) }
        return status
    }

    func stop() {
        for id in Array(registrations.keys) {
            let status = unregister(id: id)
            if status != noErr { NSLog("Could not release hotkey %u: %d", id, status) }
        }
        if let handler {
            let status = RemoveEventHandler(handler)
            if status == noErr {
                self.handler = nil
                Unmanaged.passUnretained(self).release()
            } else {
                NSLog("Could not remove hotkey event handler: %d", status)
            }
        }
        onPressed = nil
    }
}
