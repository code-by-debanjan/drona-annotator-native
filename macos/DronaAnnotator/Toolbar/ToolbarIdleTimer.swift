import Foundation

@MainActor
protocol ToolbarIdleTiming: AnyObject {
    func restart(_ action: @escaping @MainActor () -> Void)
    func stop()
}

@MainActor
final class ToolbarIdleTimer: ToolbarIdleTiming {
    private var timer: Timer?

    func restart(_ action: @escaping @MainActor () -> Void) {
        stop()
        let timer = Timer(timeInterval: 4, repeats: false) { _ in
            MainActor.assumeIsolated { action() }
        }
        self.timer = timer
        RunLoop.main.add(timer, forMode: .common)
    }

    func stop() {
        timer?.invalidate()
        timer = nil
    }
}
