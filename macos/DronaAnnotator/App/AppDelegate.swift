import AppKit
import DronaCore

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate {
    private var log: DiagnosticLogging?
    private var overlayManager: OverlayManager?
    private var modeController: ModeController?
    private var modeEffects: AppModeEffects?
    private var hotkeys: CarbonHotkeyService?
    private var toolbar: ToolbarPanel?
    private var statusItem: NSStatusItem?
    private let store = DisplayCanvasStore()
    private let history = UndoCoordinator()
    private var hotkeyErrors: [String] = []
    private var hotkeyErrorScheduled = false
    private var mustQuitForHotkeyError = false
    private var terminating = false

    func applicationDidFinishLaunching(_ notification: Notification) {
        do {
            let support = try FileManager.default.url(
                for: .applicationSupportDirectory, in: .userDomainMask,
                appropriateFor: nil, create: true
            )
            let directory = support.appendingPathComponent("DronaAnnotator/logs", isDirectory: true)
            let logger = try RollingFileDiagnosticLog(directory: directory)
            let version = Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String ?? "unknown"
            let build = Bundle.main.infoDictionary?["CFBundleVersion"] as? String ?? "unknown"
            try logger.write(
                level: .info, category: "startup",
                message: "version=\(version) build=\(build) os=\(ProcessInfo.processInfo.operatingSystemVersionString) architecture=\(architecture)"
            )
            log = logger
            let displays = DisplayService()
            let shortcuts = ShortcutMap()
            let overlays = OverlayManager(
                displays: displays,
                frameForDisplay: { displays.screen(for: $0)?.frame },
                makePanel: { [weak self, store, history, shortcuts] id, frame in
                    OverlayPanel(frame: frame, canvas: AnnotationCanvasView(store: store, history: history,
                                                                           displayID: id, shortcuts: shortcuts),
                                 onTextEditingChange: { [weak self] editing in
                                     self?.modeEffects?.setTextEditing(editing, displayID: id)
                                 })
                }
            )
            overlayManager = overlays
            let effects = AppModeEffects(overlays: overlays)
            modeEffects = effects
            let mode = ModeController(effects: effects)
            modeController = mode
            effects.mode = mode
            let hotkeyService: CarbonHotkeyService?
            do {
                let native = try CarbonHotkeyNative()
                let supported: Set<AppAction> = [.toolArrow, .toolRectangle, .toolEllipse, .toolPen, .toolText,
                    .selectColor1, .selectColor2, .selectColor3, .selectColor4, .undo, .redo, .clearAll,
                    .exitDrawing, .toggleClickThrough, .quickAnnotate, .toggleLayout]
                hotkeyService = CarbonHotkeyService(native: native, map: shortcuts, supportedActions: supported)
            } catch {
                hotkeyService = nil
                reportHotkeyFailure("Global shortcuts could not be initialized: \(error)", requiresQuit: false)
            }
            hotkeys = hotkeyService
            effects.hotkeys = hotkeyService
            let model = ToolbarViewModel(store: store, history: history, mode: mode,
                                         onSelectionChanged: { [weak overlays] tool, style in
                                             overlays?.setDrawingSettings(tool: tool, style: style)
                                         }, onQuit: { NSApp.terminate(nil) }, shortcuts: shortcuts,
                                         isShortcutRegistered: { [weak hotkeyService] in
                                             hotkeyService?.isRegistered($0) ?? false
                                         })
            hotkeyService?.onPressed = { [weak model] action in model?.handleShortcut(action) }
            hotkeyService?.onFailure = { [weak self] action, failure in
                let requiresQuit: Bool
                if case .unregister = failure { requiresQuit = true } else { requiresQuit = false }
                self?.reportHotkeyFailure("\(action.rawValue): \(failure.description)", requiresQuit: requiresQuit)
            }
            let panel = ToolbarPanel(model: model, screen: NSScreen.screens.first)
            toolbar = panel
            effects.toolbar = panel
            overlays.orderOtherWindows = { [weak panel] in
                if let panel, panel.isVisible { panel.orderFrontRegardless() }
            }
            makeStatusItem()
            hotkeyService?.start()
            mode.reapply()
        } catch {
            NSLog("Drona Annotator could not initialize its diagnostic log: %@", String(describing: error))
            NSApplication.shared.terminate(nil)
        }
    }

    func applicationWillTerminate(_ notification: Notification) {
        terminating = true
        hotkeys?.stop()
        hotkeys = nil
        if let statusItem { NSStatusBar.system.removeStatusItem(statusItem) }
        statusItem = nil
        toolbar?.close()
        toolbar = nil
        modeController = nil
        overlayManager?.stop()
        overlayManager = nil
        modeEffects = nil
    }

    private func makeStatusItem() {
        let item = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        item.button?.title = "D"
        let menu = NSMenu()
        for (title, action) in [("Quick Annotate", #selector(quickAnnotate)),
                                ("Show toolbar", #selector(showToolbar)), ("Quit", #selector(quit))] {
            let entry = NSMenuItem(title: title, action: action, keyEquivalent: "")
            entry.target = self
            menu.addItem(entry)
        }
        item.menu = menu
        statusItem = item
    }

    @objc private func quickAnnotate() { modeController?.handle(.quickAnnotate) }
    @objc private func showToolbar() { modeController?.handle(.showToolbar) }
    @objc private func quit() { NSApplication.shared.terminate(nil) }

    private func reportHotkeyFailure(_ message: String, requiresQuit: Bool) {
        NSLog("%@", message)
        guard !terminating else { return }
        if !hotkeyErrors.contains(message) { hotkeyErrors.append(message) }
        mustQuitForHotkeyError = mustQuitForHotkeyError || requiresQuit
        guard !hotkeyErrorScheduled else { return }
        hotkeyErrorScheduled = true
        DispatchQueue.main.async { [weak self] in self?.showHotkeyErrors() }
    }

    private func showHotkeyErrors() {
        guard !terminating, !hotkeyErrors.isEmpty else {
            hotkeyErrorScheduled = false
            return
        }
        let previous = NSWorkspace.shared.frontmostApplication
        let alert = NSAlert()
        alert.messageText = "Drona Annotator shortcuts"
        let quit = mustQuitForHotkeyError
        alert.informativeText = hotkeyErrors.joined(separator: "\n") +
            (quit ? "\nDrona will quit to ensure shortcuts are released." :
                "\nUse the toolbar or menu while these shortcuts are unavailable.")
        hotkeyErrors.removeAll()
        mustQuitForHotkeyError = false
        alert.window.level = NSWindow.Level(rawValue: NSWindow.Level.statusBar.rawValue + 3)
        NSApp.activate(ignoringOtherApps: true)
        alert.runModal()
        hotkeyErrorScheduled = false
        if quit {
            NSApp.terminate(nil)
        } else {
            if NSApp.isActive, let previous, previous.processIdentifier != ProcessInfo.processInfo.processIdentifier,
               !previous.isTerminated, !previous.activate(options: []) {
                NSLog("Could not restore the previous application after reporting hotkey errors")
            }
            if !hotkeyErrors.isEmpty {
                hotkeyErrorScheduled = true
                DispatchQueue.main.async { [weak self] in self?.showHotkeyErrors() }
            }
        }
    }

    private var architecture: String {
        #if arch(arm64)
        return "arm64"
        #elseif arch(x86_64)
        return "x86_64"
        #else
        return "unknown"
        #endif
    }
}
