import AppKit
import Carbon.HIToolbox
import DronaCore

@MainActor
final class SpikeDelegate: NSObject, NSApplicationDelegate {
    private var overlays: [CGDirectDisplayID: OverlayPanel] = [:]
    private var toolbar: NSPanel?
    private var statusItem: NSStatusItem?
    private var hotkey: Hotkey?
    private var log: DiagnosticLogging?
    private var drawing = false
    private var selectedTool: DrawingTool = .arrow
    private var captureInProgress = false
    private let store = DisplayCanvasStore()
    private let history = UndoCoordinator()

    func applicationDidFinishLaunching(_ notification: Notification) {
        do {
            let support = try FileManager.default.url(for: .applicationSupportDirectory, in: .userDomainMask,
                                                      appropriateFor: nil, create: true)
            log = try RollingFileDiagnosticLog(directory: support.appendingPathComponent("DronaAnnotatorSpike/logs"))
            try log?.write(level: .info, category: "startup",
                           message: "Overlay spike started; OS \(ProcessInfo.processInfo.operatingSystemVersionString)")
        } catch {
            showError("Could not start the diagnostic log: \(error)")
            NSApplication.shared.terminate(nil)
            return
        }

        makeStatusItem()
        makeToolbar()
        reconcileScreens()
        do {
            hotkey = try Hotkey { [weak self] in self?.toggleDrawing() }
            record("hotkey", "Control-Shift-A registered")
        } catch {
            showError("The global hotkey could not be registered: \(error). Use the status menu or toolbar instead.")
            record("hotkey", "Registration failed", level: .warning)
        }
        NotificationCenter.default.addObserver(self, selector: #selector(screensChanged),
                                               name: NSApplication.didChangeScreenParametersNotification, object: nil)
        NSWorkspace.shared.notificationCenter.addObserver(self, selector: #selector(reorder),
                                                         name: NSWorkspace.activeSpaceDidChangeNotification, object: nil)
    }

    func applicationWillTerminate(_ notification: Notification) {
        hotkey = nil
        NotificationCenter.default.removeObserver(self)
        NSWorkspace.shared.notificationCenter.removeObserver(self)
        overlays.values.forEach { $0.close() }
        toolbar?.close()
        record("lifecycle", "Spike stopped")
    }

    private func makeStatusItem() {
        let item = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        item.button?.title = "✎"
        item.button?.target = self
        item.button?.action = #selector(statusClicked)
        item.button?.sendAction(on: [.leftMouseUp, .rightMouseUp])
        statusItem = item
    }

    @objc private func statusClicked(_ sender: NSStatusBarButton) {
        let event = NSApp.currentEvent
        if event?.type == .rightMouseUp || event?.modifierFlags.contains(.control) == true {
            let menu = NSMenu()
            addItem("Quick Annotate", action: #selector(quickAnnotate), to: menu)
            addItem("Toggle click-through", action: #selector(toggleDrawing), to: menu)
            addItem("Show toolbar", action: #selector(showToolbar), to: menu)
            addItem("Focus overlay for key fallback", action: #selector(focusOverlay), to: menu)
            menu.addItem(.separator())
            addItem("Quit Drona Annotator Spike", action: #selector(quit), to: menu)
            statusItem?.menu = menu
            sender.performClick(nil)
            statusItem?.menu = nil
        } else {
            quickAnnotate()
        }
    }

    private func addItem(_ title: String, action: Selector, to menu: NSMenu) {
        let item = NSMenuItem(title: title, action: action, keyEquivalent: "")
        item.target = self
        menu.addItem(item)
    }

    private func makeToolbar() {
        let panel = NSPanel(contentRect: NSRect(x: 0, y: 0, width: 720, height: 54),
                            styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        panel.isFloatingPanel = true
        panel.hidesOnDeactivate = false
        panel.level = NSWindow.Level(rawValue: NSWindow.Level.statusBar.rawValue + 2)
        panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary, .ignoresCycle]
        panel.backgroundColor = NSColor.windowBackgroundColor
        panel.hasShadow = true
        panel.isMovableByWindowBackground = true
        let stack = NSStackView()
        stack.orientation = .horizontal
        stack.spacing = 8
        stack.edgeInsets = NSEdgeInsets(top: 10, left: 10, bottom: 10, right: 10)
        for (title, action) in [("Arrow", #selector(selectArrow)), ("Rectangle", #selector(selectRectangle)),
                                ("Ellipse", #selector(selectEllipse)), ("Pen", #selector(selectPen)),
                                ("Text", #selector(selectText)), ("Undo", #selector(undo)),
                                ("Draw / click-through", #selector(toggleDrawing)), ("Capture", #selector(capture))] {
            let button = FirstClickButton(title: title, target: self, action: action)
            button.setAccessibilityLabel(title)
            stack.addArrangedSubview(button)
        }
        panel.contentView = stack
        if let frame = NSScreen.main?.visibleFrame {
            panel.setFrameOrigin(NSPoint(x: frame.minX + 24, y: frame.maxY - 80))
        }
        toolbar = panel
        panel.orderFrontRegardless()
    }

    @objc private func screensChanged() {
        reconcileScreens()
    }

    private func reconcileScreens() {
        let screens = NSScreen.screens.compactMap { screen -> (CGDirectDisplayID, NSScreen)? in
            guard let number = screen.deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber else {
                record("display", "A screen has no display ID", level: .warning)
                return nil
            }
            return (CGDirectDisplayID(number.uint32Value), screen)
        }
        let current = Set(screens.map(\.0))
        for id in overlays.keys.filter({ !current.contains($0) }) {
            overlays.removeValue(forKey: id)?.close()
        }
        for (id, screen) in screens {
            if let panel = overlays[id] {
                panel.setFrame(screen.frame, display: true)
            } else {
                let canvas = CanvasView(store: store, history: history, displayID: String(id))
                canvas.tool = { [unowned self] in self.selectedTool }
                canvas.onKey = { [weak self] in self?.handleKey($0) }
                let panel = OverlayPanel(screen: screen, canvas: canvas)
                canvas.onTextEditingChange = { [weak panel] editing in
                    panel?.allowsKey = editing
                    if editing {
                        panel?.makeKey()
                    } else {
                        panel?.resignKey()
                    }
                }
                panel.ignoresMouseEvents = !drawing
                overlays[id] = panel
            }
        }
        record("display", "Overlay count: \(overlays.count)")
        reorder()
    }

    @objc private func reorder() {
        overlays.values.forEach { $0.orderFrontRegardless() }
        if toolbar?.isVisible == true { toolbar?.orderFrontRegardless() }
    }

    @objc private func selectArrow() { selectedTool = .arrow }
    @objc private func selectRectangle() { selectedTool = .rectangle }
    @objc private func selectEllipse() { selectedTool = .ellipse }
    @objc private func selectPen() { selectedTool = .pen }
    @objc private func selectText() { selectedTool = .text }
    @objc private func undo() { history.undo() }

    @objc private func toggleDrawing() {
        drawing.toggle()
        for panel in overlays.values {
            panel.ignoresMouseEvents = !drawing
            if !drawing {
                panel.allowsKey = false
                (panel.contentView as? CanvasView)?.cancelGesture()
            }
        }
        record("mode", drawing ? "Drawing" : "Click-through")
    }

    @objc private func quickAnnotate() {
        toolbar?.orderOut(nil)
        toggleDrawing()
    }

    @objc private func showToolbar() {
        toolbar?.orderFrontRegardless()
    }

    @objc private func focusOverlay() {
        guard drawing, let screen = NSScreen.main,
              let number = screen.deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber,
              let panel = overlays[CGDirectDisplayID(number.uint32Value)] else {
            showError("Turn drawing on before using the key-event fallback.")
            return
        }
        panel.allowsKey = true
        panel.makeKey()
        panel.makeFirstResponder(panel.contentView)
    }

    private func handleKey(_ event: NSEvent) {
        switch Int(event.keyCode) {
        case kVK_ANSI_A: selectArrow()
        case kVK_ANSI_R: selectRectangle()
        case kVK_ANSI_C: selectEllipse()
        case kVK_ANSI_P: selectPen()
        case kVK_ANSI_T: selectText()
        case kVK_Escape: if drawing { toggleDrawing() }
        default: break
        }
    }

    @objc private func capture() {
        guard !captureInProgress else { return }
        guard let screen = toolbar?.screen ?? NSScreen.main,
              let number = screen.deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber else {
            showError("No display is available to capture.")
            return
        }
        if !CGPreflightScreenCaptureAccess() {
            let alert = NSAlert()
            alert.messageText = "Screen Recording permission"
            alert.informativeText = "Drona uses screen capture only when you request it. Nothing leaves your Mac."
            alert.addButton(withTitle: "Continue")
            alert.addButton(withTitle: "Not now")
            alert.window.level = NSWindow.Level(rawValue: NSWindow.Level.statusBar.rawValue + 3)
            NSApp.activate(ignoringOtherApps: true)
            guard alert.runModal() == .alertFirstButtonReturn else { return }
            guard CGRequestScreenCaptureAccess() else {
                record("capture", "Screen Recording permission was not granted", level: .warning)
                showError("Screen Recording access is off. Drawing still works, but capture is unavailable.")
                return
            }
        }
        captureInProgress = true
        let windows = overlays.values.filter(\.isVisible) + [toolbar].compactMap { $0 }.filter(\.isVisible)
        let numbers = Set(windows.map { CGWindowID($0.windowNumber) })
        let id = CGDirectDisplayID(number.uint32Value)
        Task { @MainActor in
            defer { captureInProgress = false }
            do {
                let image = try await Capture.capture(displayID: id, excluding: numbers)
                let panel = NSSavePanel()
                panel.allowedContentTypes = [.png]
                panel.nameFieldStringValue = "Drona-spike.png"
                panel.level = NSWindow.Level(rawValue: NSWindow.Level.statusBar.rawValue + 3)
                NSApp.activate(ignoringOtherApps: true)
                guard panel.runModal() == .OK, let url = panel.url else { return }
                guard let data = NSBitmapImageRep(cgImage: image).representation(using: .png, properties: [:]) else {
                    throw CaptureError.encoding
                }
                try data.write(to: url, options: .atomic)
                record("capture", "Capture saved")
            } catch {
                record("capture", "Capture failed", level: .warning)
                showError("Capture failed: \(error)")
            }
        }
    }

    @objc private func quit() { NSApplication.shared.terminate(nil) }

    private func showError(_ message: String) {
        let alert = NSAlert()
        alert.messageText = "Drona Annotator Spike"
        alert.informativeText = message
        alert.window.level = NSWindow.Level(rawValue: NSWindow.Level.statusBar.rawValue + 3)
        NSApp.activate(ignoringOtherApps: true)
        alert.runModal()
    }

    private func record(_ category: String, _ message: String, level: DiagnosticLevel = .info) {
        guard let log else {
            NSLog("Spike diagnostic log is unavailable: %@", category)
            return
        }
        do {
            try log.write(level: level, category: category, message: message)
        } catch {
            NSLog("Could not write spike diagnostic log: %@", String(describing: error))
        }
    }
}

private final class FirstClickButton: NSButton {
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
}
