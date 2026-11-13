import DronaCore
import Foundation

@MainActor
final class FrozenBackgroundService {
    private let displays: () -> [DisplayInfo]
    private let authorize: () throws -> Void
    private let capture: (DisplayInfo) async throws -> CapturedImage
    private let pending: (String, Bool) -> Void
    private let setImage: (String, CapturedImage?) -> Void
    private let failure: (Error) -> Void
    private let firstFrame: () -> Void
    private var drawing = false
    private var enabled: Bool
    private var generation = UUID()
    private var snapshot: [DisplayInfo] = []
    private var authorizationTask: Task<Void, Never>?
    private var tasks: [String: Task<Void, Never>] = [:]
    private var hasFrame = false
    private var reportedFailure = false

    init(enabled: Bool, displays: @escaping () -> [DisplayInfo], authorize: @escaping () throws -> Void,
         capture: @escaping (DisplayInfo) async throws -> CapturedImage,
         pending: @escaping (String, Bool) -> Void, setImage: @escaping (String, CapturedImage?) -> Void,
         failure: @escaping (Error) -> Void, firstFrame: @escaping () -> Void) {
        self.enabled = enabled
        self.displays = displays
        self.authorize = authorize
        self.capture = capture
        self.pending = pending
        self.setImage = setImage
        self.failure = failure
        self.firstFrame = firstFrame
    }

    func beginDrawing() {
        guard !drawing else { return }
        drawing = true
        if enabled { startCapture() }
    }

    func endDrawing() {
        drawing = false
        clear()
    }

    func setEnabled(_ value: Bool) {
        guard enabled != value else { return }
        enabled = value
        if enabled && drawing { startCapture() }
        if !enabled { clear() }
    }

    func refresh() {
        if drawing && enabled { startCapture() }
    }

    func reconcile() {
        guard drawing && enabled else { return }
        let current = displays()
        guard current.count != snapshot.count || current.contains(where: { display in
            !snapshot.contains(where: { $0.id == display.id && $0.bounds == display.bounds && $0.scale == display.scale })
        }) else { return }
        startCapture()
    }

    private func clear() {
        generation = UUID()
        authorizationTask?.cancel()
        authorizationTask = nil
        tasks.values.forEach { $0.cancel() }
        tasks.removeAll()
        let ids = Set((snapshot + displays()).map(\.id))
        for id in ids {
            setImage(id, nil)
            pending(id, false)
        }
        snapshot = []
    }

    private func startCapture() {
        clear()
        snapshot = displays()
        guard !snapshot.isEmpty else { return }
        let token = generation
        hasFrame = false
        reportedFailure = false
        for display in snapshot { pending(display.id, true) }
        authorizationTask = Task { @MainActor [weak self] in
            guard let self else { return }
            do {
                try self.authorize()
                try Task.checkCancellation()
            } catch {
                guard token == self.generation else { return }
                for display in self.snapshot { self.pending(display.id, false) }
                if !(error is CancellationError) { self.failure(error) }
                self.authorizationTask = nil
                return
            }
            guard token == self.generation, self.drawing, self.enabled else { return }
            self.authorizationTask = nil
            for display in self.snapshot {
                self.tasks[display.id] = Task { @MainActor [weak self] in
                    guard let self else { return }
                    do {
                        let image = try await self.capture(display)
                        try Task.checkCancellation()
                        guard image.matches(display) else { throw ExportError.invalidCapture }
                        self.finish(display: display, image: image, error: nil, generation: token)
                    } catch {
                        self.finish(display: display, image: nil, error: error, generation: token)
                    }
                }
            }
        }
    }

    private func finish(display: DisplayInfo, image: CapturedImage?, error: Error?, generation token: UUID) {
        guard token == generation, drawing, enabled else { return }
        tasks.removeValue(forKey: display.id)
        if displays().contains(where: { $0.id == display.id && $0.bounds == display.bounds && $0.scale == display.scale }) {
            setImage(display.id, image)
            pending(display.id, false)
            if image != nil { hasFrame = true }
            if let error, !(error is CancellationError), !reportedFailure {
                reportedFailure = true
                failure(error)
            }
        }
        if tasks.isEmpty && hasFrame { firstFrame() }
    }
}
