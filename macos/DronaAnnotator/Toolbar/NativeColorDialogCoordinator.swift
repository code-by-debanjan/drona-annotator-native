import AppKit
import DronaCore

@MainActor
final class NativeColorDialogCoordinator: NSObject, NSWindowDelegate {
    private let overlays: OverlayManager
    private let hotkeys: CarbonHotkeyService?
    private weak var toolbar: ToolbarPanel?
    private let apply: (String) -> Void
    private var selectedApply: ((String) -> Void)?
    private let show: (NSColorPanel) -> Void
    private let report: (String) -> Void
    private var panel: NSColorPanel?
    private var overlayToken: UUID?
    private var hotkeyToken: UUID?
    private var previousApplication: NSRunningApplication?
    private weak var previousKeyWindow: NSWindow?
    private weak var previousDelegate: (any NSWindowDelegate)?
    private var previousAccessory: NSView?
    private var previousColor: NSColor?
    private var previousFrame: NSRect = .zero
    private var previousLevel: NSWindow.Level = .normal
    private var previousBehavior: NSWindow.CollectionBehavior = []
    private var previousHidesOnDeactivate = true
    private var previousShowsAlpha = false
    private var previousMode: NSColorPanel.Mode = .none
    private var toolbarWasKey = false
    var isPresented: Bool { panel != nil }

    init(overlays: OverlayManager, hotkeys: CarbonHotkeyService?, toolbar: ToolbarPanel,
         show: ((NSColorPanel) -> Void)? = nil, report: @escaping (String) -> Void = { NSLog("%@", $0) },
         apply: @escaping (String) -> Void) {
        self.overlays = overlays
        self.hotkeys = hotkeys
        self.toolbar = toolbar
        self.apply = apply
        self.report = report
        self.show = show ?? { panel in
            NSApp.activate(ignoringOtherApps: true)
            panel.makeKeyAndOrderFront(nil)
        }
    }

    func present(color: SwatchColor, apply: ((String) -> Void)? = nil) {
        if let panel {
            show(panel)
            return
        }
        guard let initialColor = NSColor(cgColor: ShapeLayerFactory.color(from: color.hex)) else {
            NSLog("Could not convert the initial annotation color")
            return
        }
        let panel = NSColorPanel.shared
        self.panel = panel
        selectedApply = apply
        previousDelegate = panel.delegate
        previousAccessory = panel.accessoryView
        previousColor = panel.color
        previousFrame = panel.frame
        previousLevel = panel.level
        previousBehavior = panel.collectionBehavior
        previousHidesOnDeactivate = panel.hidesOnDeactivate
        previousShowsAlpha = panel.showsAlpha
        previousMode = panel.mode
        let front = NSWorkspace.shared.frontmostApplication
        previousApplication = front?.processIdentifier == ProcessInfo.processInfo.processIdentifier ? nil : front
        previousKeyWindow = NSApp.keyWindow
        toolbarWasKey = toolbar?.isKeyWindow == true
        overlayToken = overlays.suspendInput()
        hotkeyToken = hotkeys?.suspend()
        if let hotkeys, !hotkeys.isSafelySuspended {
            if let token = hotkeyToken { hotkeys.resume(token) }
            if let token = overlayToken { overlays.resumeInput(token) }
            hotkeyToken = nil
            overlayToken = nil
            self.panel = nil
            selectedApply = nil
            previousKeyWindow = nil
            previousApplication = nil
            report("Could not safely suspend shortcuts for the color dialog.")
            return
        }
        panel.delegate = self
        panel.level = NSWindow.Level(rawValue: NSWindow.Level.statusBar.rawValue + 3)
        panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]
        panel.hidesOnDeactivate = false
        panel.showsAlpha = false
        panel.mode = .RGB
        panel.color = initialColor
        panel.accessoryView = makeAccessory()
        if let visible = toolbar?.screen?.visibleFrame {
            panel.setFrameOrigin(NSPoint(x: visible.midX - panel.frame.width / 2,
                                         y: visible.midY - panel.frame.height / 2))
        }
        show(panel)
    }

    func orderFrontIfVisible() {
        if let panel, panel.isVisible { panel.orderFrontRegardless() }
    }

    func windowShouldClose(_ sender: NSWindow) -> Bool {
        finish(confirmed: false)
        return false
    }

    @objc private func done() { finish(confirmed: true) }
    @objc private func cancel() { finish(confirmed: false) }

    func finish(confirmed: Bool) {
        guard let panel else { return }
        if confirmed {
            guard let hex = Self.annotationHex(panel.color) else {
                NSSound.beep()
                report("Could not convert the selected color to sRGB.")
                return
            }
            (selectedApply ?? apply)(hex)
        }
        self.panel = nil
        selectedApply = nil
        panel.orderOut(nil)
        panel.delegate = previousDelegate
        panel.accessoryView = previousAccessory
        if let previousColor { panel.color = previousColor }
        panel.level = previousLevel
        panel.collectionBehavior = previousBehavior
        panel.hidesOnDeactivate = previousHidesOnDeactivate
        panel.showsAlpha = previousShowsAlpha
        if previousMode != .none { panel.mode = previousMode }
        panel.setFrame(previousFrame, display: false)
        if let token = overlayToken { overlays.resumeInput(token) }
        if let token = hotkeyToken { hotkeys?.resume(token) }
        overlayToken = nil
        hotkeyToken = nil
        previousAccessory = nil
        previousColor = nil
        if toolbarWasKey, toolbar?.isVisible == true {
            toolbar?.beginKeyboardFocus()
        } else if let window = previousKeyWindow, window.isVisible {
            window.makeKeyAndOrderFront(nil)
        } else if NSApp.isActive, let previousApplication, !previousApplication.isTerminated,
                  !previousApplication.activate(options: []) {
            NSLog("Could not restore the previous application after the color dialog")
        }
        toolbarWasKey = false
        previousKeyWindow = nil
        previousApplication = nil
    }

    static func annotationHex(_ color: NSColor) -> String? {
        guard let rgb = color.usingColorSpace(.sRGB),
              rgb.redComponent.isFinite, rgb.greenComponent.isFinite, rgb.blueComponent.isFinite else { return nil }
        func channel(_ value: CGFloat) -> Int { Int((min(1, max(0, value)) * 255).rounded()) }
        return String(format: "#%02X%02X%02X", channel(rgb.redComponent), channel(rgb.greenComponent),
                      channel(rgb.blueComponent))
    }

    private func makeAccessory() -> NSView {
        let view = NSView(frame: NSRect(x: 0, y: 0, width: 220, height: 36))
        let cancel = NSButton(title: "Cancel", target: self, action: #selector(cancel))
        cancel.keyEquivalent = "\u{1b}"
        cancel.frame = NSRect(x: 40, y: 4, width: 80, height: 28)
        let done = NSButton(title: "Done", target: self, action: #selector(done))
        done.keyEquivalent = "\r"
        done.frame = NSRect(x: 130, y: 4, width: 80, height: 28)
        view.addSubview(cancel)
        view.addSubview(done)
        return view
    }
}
