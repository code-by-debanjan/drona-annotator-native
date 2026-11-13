import CoreVideo
import DronaCore
import Foundation

@MainActor
final class LiveBackgroundService {
    private final class Session {
        let display: DisplayInfo
        let source: any LiveCaptureSource
        var task: Task<Void, Never>?
        var timeout: Task<Void, Never>?
        var receivedFrame = false
        init(display: DisplayInfo, source: any LiveCaptureSource) {
            self.display = display
            self.source = source
        }
    }

    private let displays: () -> [DisplayInfo]
    private let authorize: () throws -> Void
    private let makeSource: () -> any LiveCaptureSource
    private let pending: (String, Bool) -> Void
    private let setFrame: (String, LiveFrame?) -> Void
    private let firstFrameTimeout: UInt64
    var onUnavailable: ((Error) -> Void)?
    private var sessions: [String: Session] = [:]
    private var drawing = false
    private var generation = UUID()
    private(set) var isAvailable = true

    init(displays: @escaping () -> [DisplayInfo], authorize: @escaping () throws -> Void,
         makeSource: @escaping () -> any LiveCaptureSource, pending: @escaping (String, Bool) -> Void,
         setFrame: @escaping (String, LiveFrame?) -> Void, firstFrameTimeout: UInt64 = 5_000_000_000) {
        self.displays = displays
        self.authorize = authorize
        self.makeSource = makeSource
        self.pending = pending
        self.setFrame = setFrame
        self.firstFrameTimeout = firstFrameTimeout
    }

    func resetAvailability() { isAvailable = true }
    func begin() { drawing = true; reconcile() }
    func end() { drawing = false; generation = UUID(); stopAll() }

    func reconcile() {
        guard drawing, isAvailable else { return }
        generation = UUID()
        let token = generation
        let wanted = displays()
        for id in Array(sessions.keys) {
            guard let session = sessions[id] else { continue }
            if !wanted.contains(where: {
                $0.id == id && $0.bounds == session.display.bounds && $0.scale == session.display.scale
            }) {
                stop(id)
            }
        }
        let missing = wanted.filter { sessions[$0.id] == nil }
        guard !missing.isEmpty else { return }
        do {
            try authorize()
        } catch {
            if generation == token && drawing { fail(error) }
            return
        }
        guard generation == token, drawing, isAvailable else { return }
        let current = displays()
        for display in missing {
            guard current.contains(where: {
                $0.id == display.id && $0.bounds == display.bounds && $0.scale == display.scale
            }) else { continue }
            let session = Session(display: display, source: makeSource())
            sessions[display.id] = session
            pending(display.id, true)
            session.timeout = Task { @MainActor [weak self, weak session] in
                do { try await Task.sleep(nanoseconds: self?.firstFrameTimeout ?? 0) }
                catch { return }
                guard let self, let session, self.sessions[display.id] === session else { return }
                self.fail(LiveBackgroundError.firstFrameTimeout)
            }
            session.task = Task { @MainActor [weak self, weak session] in
                guard let self, let session else { return }
                do {
                    try await session.source.start(display: display, frame: { [weak self, weak session] frame in
                        guard let self, let session else { return }
                        self.receive(frame, session: session)
                    }, failure: { [weak self, weak session] error in
                        guard let self, let session, self.sessions[display.id] === session else { return }
                        self.fail(error)
                    })
                } catch {
                    guard self.sessions[display.id] === session, !(error is CancellationError) else { return }
                    self.fail(error)
                }
            }
        }
    }

    private func receive(_ frame: LiveFrame, session: Session) {
        let display = session.display
        guard sessions[display.id] === session else { return }
        guard frame.scale == display.scale,
              Double(CVPixelBufferGetWidth(frame.pixelBuffer)) == (display.bounds.width * display.scale).rounded(),
              Double(CVPixelBufferGetHeight(frame.pixelBuffer)) == (display.bounds.height * display.scale).rounded()
        else {
            fail(ExportError.invalidCapture)
            return
        }
        session.timeout?.cancel()
        session.timeout = nil
        setFrame(display.id, frame)
        if !session.receivedFrame {
            session.receivedFrame = true
            pending(display.id, false)
        }
    }

    private func fail(_ error: Error) {
        guard isAvailable else { return }
        isAvailable = false
        stopAll()
        onUnavailable?(error)
    }

    private func stop(_ id: String) {
        guard let session = sessions.removeValue(forKey: id) else { return }
        session.task?.cancel()
        session.timeout?.cancel()
        session.source.stop()
        setFrame(id, nil)
        pending(id, false)
    }

    enum LiveBackgroundError: Error, LocalizedError {
        case firstFrameTimeout
        var errorDescription: String? { "The live background did not produce a frame." }
    }

    private func stopAll() {
        for id in Array(sessions.keys) { stop(id) }
    }
}

@MainActor
final class DrawingBackgroundService {
    private let frozen: FrozenBackgroundService
    private let live: LiveBackgroundService
    private var drawing = false
    private var liveEnabled: Bool
    var onLiveFailure: ((Error, Bool) -> Void)?

    init(frozen: FrozenBackgroundService, live: LiveBackgroundService, liveEnabled: Bool) {
        self.frozen = frozen
        self.live = live
        self.liveEnabled = liveEnabled
        live.onUnavailable = { [weak self] error in
            guard let self else { return }
            let canRetryCapture: Bool
            if let captureError = error as? ScreenRecordingError {
                switch captureError {
                case .cancelled, .permissionDenied, .settingsUnavailable: canRetryCapture = false
                case .displayUnavailable, .exclusionUnavailable: canRetryCapture = true
                }
            } else {
                canRetryCapture = true
            }
            if self.drawing && canRetryCapture { self.frozen.beginDrawing() }
            self.onLiveFailure?(error, canRetryCapture)
        }
    }

    func begin() {
        guard !drawing else { return }
        drawing = true
        if liveEnabled && live.isAvailable { live.begin() }
        else { frozen.beginDrawing() }
    }

    func end() {
        drawing = false
        live.end()
        frozen.endDrawing()
    }

    func setFrozen(_ enabled: Bool) {
        frozen.setEnabled(enabled)
        if enabled && drawing && (!liveEnabled || !live.isAvailable) { frozen.beginDrawing() }
    }
    func setLive(_ enabled: Bool) {
        guard liveEnabled != enabled else { return }
        liveEnabled = enabled
        live.end()
        frozen.endDrawing()
        if enabled { live.resetAvailability() }
        if drawing {
            if enabled { live.begin() } else { frozen.beginDrawing() }
        }
    }

    func reconcile() {
        if liveEnabled && live.isAvailable { live.reconcile() }
        else { frozen.reconcile() }
    }

    func refresh() {
        if !liveEnabled { frozen.refresh() }
    }
}
