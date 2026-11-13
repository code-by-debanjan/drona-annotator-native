import AppKit
import CoreGraphics
import DronaCore

@MainActor
struct ScreenSnapshot {
    let number: CGDirectDisplayID?
    let uuid: String?
    let name: String
    let frame: CGRect
    let scale: CGFloat
    let isPrimary: Bool
    let screen: NSScreen?
}

@MainActor
protocol ScreenProviding {
    func screens() -> [ScreenSnapshot]
}

@MainActor
struct SystemScreens: ScreenProviding {
    func screens() -> [ScreenSnapshot] {
        NSScreen.screens.enumerated().map { index, screen in
            let number = (screen.deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber)
                .map { CGDirectDisplayID($0.uint32Value) }
            let uuid = number.flatMap { CGDisplayCreateUUIDFromDisplayID($0)?.takeRetainedValue() }
                .map { CFUUIDCreateString(nil, $0) as String }
            return ScreenSnapshot(number: number, uuid: uuid, name: screen.localizedName, frame: screen.frame,
                                  scale: screen.backingScaleFactor, isPrimary: index == 0, screen: screen)
        }
    }
}

@MainActor
final class DisplayService: NSObject, DisplayProviding {
    private let provider: any ScreenProviding
    private let notifications: NotificationCenter
    private let workspaceNotifications: NotificationCenter
    private var debounceTask: Task<Void, Never>?
    private var handlers: [UUID: @MainActor () -> Void] = [:]
    private var screensByID: [String: NSScreen] = [:]
    private(set) var displays: [DisplayInfo] = []

    convenience override init() {
        self.init(provider: SystemScreens())
    }

    init(provider: any ScreenProviding, notifications: NotificationCenter = .default,
         workspaceNotifications: NotificationCenter = NSWorkspace.shared.notificationCenter) {
        self.provider = provider
        self.notifications = notifications
        self.workspaceNotifications = workspaceNotifications
        super.init()
        refresh()
        notifications.addObserver(self, selector: #selector(screenParametersChanged),
                                  name: NSApplication.didChangeScreenParametersNotification, object: nil)
        workspaceNotifications.addObserver(self, selector: #selector(screenParametersChanged),
                                           name: NSWorkspace.didWakeNotification, object: nil)
    }

    deinit {
        debounceTask?.cancel()
        notifications.removeObserver(self)
        workspaceNotifications.removeObserver(self)
    }

    @discardableResult
    func observeChanges(_ handler: @escaping @MainActor () -> Void) -> UUID {
        let id = UUID()
        handlers[id] = handler
        return id
    }

    func removeObserver(_ id: UUID) {
        handlers.removeValue(forKey: id)
    }

    func screen(for id: String) -> NSScreen? {
        screensByID[id]
    }

    func displayID(at point: NSPoint) -> String? {
        Self.displayID(at: point, displays: displays) { [screensByID] in screensByID[$0]?.frame }
    }

    static func displayID(at point: NSPoint, displays: [DisplayInfo], frame: (String) -> NSRect?) -> String? {
        displays.first { frame($0.id)?.contains(point) == true }?.id
    }

    @objc private func screenParametersChanged() {
        debounceTask?.cancel()
        debounceTask = Task { @MainActor [weak self] in
            do {
                try await Task.sleep(nanoseconds: 300_000_000)
            } catch {
                if !Task.isCancelled { NSLog("Display change debounce failed: %@", String(describing: error)) }
                return
            }
            guard let self else { return }
            self.refresh()
            for handler in Array(self.handlers.values) { handler() }
        }
    }

    private func refresh() {
        let snapshots = provider.screens()
        guard !snapshots.isEmpty else {
            displays = []
            screensByID = [:]
            return
        }
        let reportedPrimaryIndex = snapshots.firstIndex(where: \.isPrimary)
        let primaryIndex = reportedPrimaryIndex ?? 0
        let primary = snapshots[primaryIndex]
        if reportedPrimaryIndex == nil {
            NSLog("No primary display was reported; using the first display")
        }
        let ordered = snapshots.enumerated().sorted {
            if ($0.offset == primaryIndex) != ($1.offset == primaryIndex) { return $0.offset == primaryIndex }
            return $0.offset < $1.offset
        }
        var known = Set<String>()
        var newDisplays: [DisplayInfo] = []
        var newScreens: [String: NSScreen] = [:]
        for (displayIndex, entry) in ordered.enumerated() {
            let (index, snapshot) = entry
            var id: String
            if let uuid = snapshot.uuid, !uuid.isEmpty {
                id = uuid
            } else if let number = snapshot.number {
                NSLog("A display has no stable UUID; its temporary display number is being used")
                id = "display-number-\(number)"
            } else {
                NSLog("A display has no stable UUID or display number; its temporary index is being used")
                id = "display-index-\(index + 1)"
            }
            if known.contains(id) {
                NSLog("Duplicate display identifier; using a temporary unique identifier")
                let base = id
                var suffix = index + 1
                repeat {
                    id = "\(base)-duplicate-\(suffix)"
                    suffix += 1
                } while known.contains(id)
            }
            known.insert(id)
            let name = snapshot.name.trimmingCharacters(in: .whitespacesAndNewlines)
            let frame = snapshot.frame
            newDisplays.append(DisplayInfo(id: id, name: name.isEmpty ? "Display \(displayIndex + 1)" : name,
                                           bounds: Rect2(x: frame.minX, y: primary.frame.maxY - frame.maxY,
                                                         width: frame.width, height: frame.height),
                                           scale: snapshot.scale, isPrimary: index == primaryIndex))
            if let screen = snapshot.screen { newScreens[id] = screen }
        }
        displays = newDisplays
        screensByID = newScreens
    }
}
