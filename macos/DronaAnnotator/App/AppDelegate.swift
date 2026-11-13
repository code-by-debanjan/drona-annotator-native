import AppKit
import DronaCore

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate {
    private var log: DiagnosticLogging?
    private var overlayManager: OverlayManager?
    private var modeController: ModeController?
    private var toolbar: ToolbarPanel?
    private var statusItem: NSStatusItem?
    private let store = DisplayCanvasStore()
    private let history = UndoCoordinator()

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
            let overlays = OverlayManager(
                displays: displays,
                frameForDisplay: { displays.screen(for: $0)?.frame },
                makePanel: { [store, history] id, frame in
                    OverlayPanel(frame: frame, canvas: AnnotationCanvasView(store: store, history: history, displayID: id))
                }
            )
            overlayManager = overlays
            let effects = AppModeEffects(overlays: overlays)
            let mode = ModeController(effects: effects)
            modeController = mode
            let model = ToolbarViewModel(store: store, history: history, mode: mode,
                                         onSelectionChanged: { [weak overlays] tool, style in
                                             overlays?.setDrawingSettings(tool: tool, style: style)
                                         }, onQuit: { NSApp.terminate(nil) })
            let panel = ToolbarPanel(model: model, screen: NSScreen.screens.first)
            toolbar = panel
            effects.toolbar = panel
            overlays.orderOtherWindows = { [weak panel] in
                if let panel, panel.isVisible { panel.orderFrontRegardless() }
            }
            mode.reapply()
            makeStatusItem()
        } catch {
            NSLog("Drona Annotator could not initialize its diagnostic log: %@", String(describing: error))
            NSApplication.shared.terminate(nil)
        }
    }

    func applicationWillTerminate(_ notification: Notification) {
        if let statusItem { NSStatusBar.system.removeStatusItem(statusItem) }
        statusItem = nil
        toolbar?.close()
        toolbar = nil
        modeController = nil
        overlayManager?.stop()
        overlayManager = nil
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
