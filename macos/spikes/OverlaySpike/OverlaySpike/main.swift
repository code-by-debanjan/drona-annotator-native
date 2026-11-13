import AppKit

MainActor.assumeIsolated {
    let app = NSApplication.shared
    let delegate = SpikeDelegate()
    app.delegate = delegate
    app.setActivationPolicy(.accessory)
    app.run()
}
