import AppKit
import DronaCore

@MainActor
protocol ManagedOverlay: AnyObject {
    func updateFrame(_ frame: NSRect)
    func setDrawingEnabled(_ enabled: Bool)
    func setDrawingSettings(tool: DrawingTool, style: Style)
    func setEraserMode(_ mode: EraserMode)
    func cancelPixelErase() -> Bool
    func setImageEditing(_ enabled: Bool)
    func selectBoardImage(_ id: UUID)
    func cancelImageGesture() -> Bool
    func setBackgroundPending(_ pending: Bool)
    func setFrozenBackground(_ capture: CapturedImage?)
    func setLiveBackground(_ frame: LiveFrame?)
    func setWhiteboard(color: String?)
    func show()
    func close()
}

@MainActor
final class OverlayPanel: NSPanel, ManagedOverlay {
    private let canvas: AnnotationCanvasView
    private let boardCanvas: AnnotationCanvasView?
    private var showingBoard = false
    private var drawingEnabled = false
    private var backgroundPending = false
    private var allowsKey = false
    private var previousApplication: NSRunningApplication?

    init(frame: NSRect, canvas: AnnotationCanvasView, boardCanvas: AnnotationCanvasView? = nil,
         onTextEditingChange: @escaping (Bool) -> Void = { _ in }) {
        self.canvas = canvas
        self.boardCanvas = boardCanvas
        super.init(contentRect: frame, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        isReleasedWhenClosed = false
        isOpaque = false
        backgroundColor = .clear
        hasShadow = false
        isFloatingPanel = true
        hidesOnDeactivate = false
        animationBehavior = .none
        level = NSWindow.Level(rawValue: NSWindow.Level.statusBar.rawValue + 1)
        collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary, .ignoresCycle]
        if let boardCanvas {
            let container = NSView(frame: NSRect(origin: .zero, size: frame.size))
            container.wantsLayer = true
            for view in [canvas, boardCanvas] {
                view.frame = container.bounds
                view.autoresizingMask = [.width, .height]
                container.addSubview(view)
            }
            boardCanvas.isHidden = true
            contentView = container
        } else {
            contentView = canvas
        }
        setFrame(frame, display: true)
        ignoresMouseEvents = true
        let textEditingChanged: (Bool) -> Void = { [weak self] editing in
            guard let self else { return }
            if editing {
                onTextEditingChange(true)
                let frontmost = NSWorkspace.shared.frontmostApplication
                previousApplication = frontmost?.processIdentifier == ProcessInfo.processInfo.processIdentifier ? nil : frontmost
                allowsKey = true
                makeKey()
            } else {
                allowsKey = false
                resignKey()
                if NSApp.isActive, let previousApplication, !previousApplication.isTerminated,
                   !previousApplication.activate(options: []) {
                    NSLog("Could not restore the previous application after editing annotation text")
                }
                previousApplication = nil
                onTextEditingChange(false)
            }
        }
        canvas.onTextEditingChange = textEditingChanged
        boardCanvas?.onTextEditingChange = textEditingChanged
    }

    override var canBecomeKey: Bool { allowsKey }
    override var canBecomeMain: Bool { false }
    override func constrainFrameRect(_ frameRect: NSRect, to screen: NSScreen?) -> NSRect { frameRect }

    func updateFrame(_ frame: NSRect) {
        if self.frame != frame { setFrame(frame, display: true) }
    }

    func setDrawingEnabled(_ enabled: Bool) {
        drawingEnabled = enabled
        updateInput()
        if !enabled { canvas.cancel(); boardCanvas?.cancel() }
    }

    func setBackgroundPending(_ pending: Bool) {
        backgroundPending = pending
        if pending { canvas.cancel() }
        updateInput()
    }

    func setFrozenBackground(_ capture: CapturedImage?) {
        canvas.setFrozenBackground(capture)
    }

    func setLiveBackground(_ frame: LiveFrame?) {
        canvas.setLiveBackground(frame)
    }

    func setWhiteboard(color: String?) {
        guard let boardCanvas else { return }
        let visible = color != nil
        if showingBoard != visible {
            canvas.cancel()
            boardCanvas.cancel()
        }
        showingBoard = visible
        if let color { boardCanvas.layer?.backgroundColor = ShapeLayerFactory.color(from: color) }
        canvas.isHidden = visible
        boardCanvas.isHidden = !visible
        updateInput()
    }

    private func updateInput() {
        let active = drawingEnabled && (showingBoard || !backgroundPending)
        ignoresMouseEvents = !active
        canvas.setIndicatorEnabled(active && !showingBoard)
        boardCanvas?.setIndicatorEnabled(active && showingBoard)
    }

    func setDrawingSettings(tool: DrawingTool, style: Style) {
        canvas.currentTool = tool
        canvas.currentStyle = style
        boardCanvas?.currentTool = tool
        boardCanvas?.currentStyle = style
    }

    func setEraserMode(_ mode: EraserMode) { canvas.eraserMode = mode; boardCanvas?.eraserMode = mode }
    func setImageEditing(_ enabled: Bool) { boardCanvas?.imageEditing = enabled }
    func selectBoardImage(_ id: UUID) { boardCanvas?.selectImage(id) }
    func cancelImageGesture() -> Bool { boardCanvas?.cancelImageGesture() ?? false }
    func cancelPixelErase() -> Bool {
        let screen = canvas.cancelPixelErase()
        let board = boardCanvas?.cancelPixelErase() ?? false
        return screen || board
    }

    func show() {
        orderFrontRegardless()
    }

    override func close() {
        canvas.cancel()
        boardCanvas?.cancel()
        setFrozenBackground(nil)
        super.close()
    }
}
