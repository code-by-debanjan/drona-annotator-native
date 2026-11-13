import AppKit

@MainActor
final class SingleInstance: NSObject {
    struct Process: Equatable {
        let pid: pid_t
        let launchDate: Date?
    }

    private let bundleIdentifier: String
    private let current: Process
    private let center: DistributedNotificationCenter
    private let showToolbar: () -> Void
    private let secondaryFinished: (Bool) -> Void
    private let requestID = UUID().uuidString
    private var target: pid_t?
    private var timer: Timer?
    private var attempts = 0
    private var ready = false
    private var pending: Set<String> = []
    private var handled: [String: Date] = [:]
    private let requestName = Notification.Name("com.drona.annotator.showToolbar.request")
    private let replyName = Notification.Name("com.drona.annotator.showToolbar.reply")

    init(bundleIdentifier: String, current: Process, center: DistributedNotificationCenter = .default(),
         showToolbar: @escaping () -> Void, secondaryFinished: @escaping (Bool) -> Void) {
        self.bundleIdentifier = bundleIdentifier
        self.current = current
        self.center = center
        self.showToolbar = showToolbar
        self.secondaryFinished = secondaryFinished
        super.init()
        center.addObserver(self, selector: #selector(receiveRequest(_:)), name: requestName,
                           object: bundleIdentifier, suspensionBehavior: .deliverImmediately)
        center.addObserver(self, selector: #selector(receiveReply(_:)), name: replyName,
                           object: bundleIdentifier, suspensionBehavior: .deliverImmediately)
    }

    static func primary(current: Process, others: [Process]) -> Process {
        ([current] + others.filter { $0.pid != current.pid }).min {
            switch ($0.launchDate, $1.launchDate) {
            case let (a?, b?) where a != b: return a < b
            case (nil, .some): return true
            case (.some, nil): return false
            default: return $0.pid < $1.pid
            }
        } ?? current
    }

    func start(others: [Process]) -> Bool {
        let primary = Self.primary(current: current, others: others)
        guard primary.pid != current.pid else { return true }
        target = primary.pid
        sendRequest()
        timer = Timer.scheduledTimer(withTimeInterval: 0.25, repeats: true) { [weak self] _ in
            MainActor.assumeIsolated { self?.sendRequest() }
        }
        return false
    }

    func markReady() {
        ready = true
        let requests = pending
        pending.removeAll()
        for id in requests { handleRequest(id) }
    }

    func stop() {
        timer?.invalidate()
        timer = nil
        center.removeObserver(self)
    }

    private func sendRequest() {
        guard let target else { return }
        guard attempts < 40 else {
            stop()
            secondaryFinished(false)
            return
        }
        attempts += 1
        center.postNotificationName(requestName, object: bundleIdentifier,
                                    userInfo: ["target": target, "id": requestID], deliverImmediately: true)
    }

    @objc private func receiveRequest(_ notification: Notification) {
        guard target == nil, let pid = notification.userInfo?["target"] as? NSNumber,
              pid.int32Value == current.pid, let id = notification.userInfo?["id"] as? String,
              UUID(uuidString: id) != nil else { return }
        if ready {
            handleRequest(id)
        } else if pending.count < 256 {
            pending.insert(id)
        } else {
            NSLog("Too many pending requests to show the toolbar")
        }
    }

    private func handleRequest(_ id: String) {
        let now = Date()
        handled = handled.filter { now.timeIntervalSince($0.value) < 15 }
        if handled[id] == nil {
            guard handled.count < 256 else {
                NSLog("Too many requests to show the toolbar")
                return
            }
            handled[id] = now
            showToolbar()
        }
        center.postNotificationName(replyName, object: bundleIdentifier,
                                    userInfo: ["id": id, "target": current.pid], deliverImmediately: true)
    }

    @objc private func receiveReply(_ notification: Notification) {
        guard let target, let pid = notification.userInfo?["target"] as? NSNumber,
              pid.int32Value == target, let id = notification.userInfo?["id"] as? String,
              id == requestID else { return }
        stop()
        secondaryFinished(true)
    }
}
