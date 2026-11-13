import CoreMedia
import CoreVideo
import DronaCore
import Foundation
import IOSurface
import ScreenCaptureKit

struct LiveFrame: @unchecked Sendable {
    let pixelBuffer: CVPixelBuffer
    let surface: IOSurface
    let scale: Double
}

@MainActor
protocol LiveCaptureSource: AnyObject {
    func start(display: DisplayInfo, frame: @escaping @MainActor (LiveFrame) -> Void,
               failure: @escaping @MainActor (Error) -> Void) async throws
    func stop()
}

@MainActor
final class LiveCaptureService: LiveCaptureSource {
    private let resolveDisplay: (DisplayInfo) -> CGDirectDisplayID?
    private var stream: SCStream?
    private var output: LiveStreamOutput?
    private var stopped = false

    init(resolveDisplay: @escaping (DisplayInfo) -> CGDirectDisplayID?) {
        self.resolveDisplay = resolveDisplay
    }

    func start(display: DisplayInfo, frame: @escaping @MainActor (LiveFrame) -> Void,
               failure: @escaping @MainActor (Error) -> Void) async throws {
        guard let id = resolveDisplay(display) else { throw ScreenRecordingError.displayUnavailable }
        let width = (display.bounds.width * display.scale).rounded()
        let height = (display.bounds.height * display.scale).rounded()
        guard display.scale.isFinite, display.scale > 0, width.isFinite, height.isFinite,
              width > 0, height > 0, width <= Double(Int32.max), height <= Double(Int32.max) else {
            throw ScreenRecordingError.displayUnavailable
        }
        let content = try await SCShareableContent.excludingDesktopWindows(false, onScreenWindowsOnly: false)
        try Task.checkCancellation()
        guard !stopped, resolveDisplay(display) == id,
              let screen = content.displays.first(where: { $0.displayID == id }) else {
            throw ScreenRecordingError.displayUnavailable
        }
        let ownApps = content.applications.filter { $0.processID == ProcessInfo.processInfo.processIdentifier }
        guard !ownApps.isEmpty else { throw ScreenRecordingError.exclusionUnavailable }
        let filter = SCContentFilter(display: screen, excludingApplications: ownApps, exceptingWindows: [])
        let config = SCStreamConfiguration()
        config.width = Int(width)
        config.height = Int(height)
        config.pixelFormat = kCVPixelFormatType_32BGRA
        config.minimumFrameInterval = CMTime(value: 1, timescale: 30)
        config.queueDepth = 3
        config.showsCursor = false
        config.capturesAudio = false
        let output = LiveStreamOutput(scale: display.scale, frame: frame, failure: failure)
        let stream = SCStream(filter: filter, configuration: config, delegate: output)
        try stream.addStreamOutput(output, type: .screen, sampleHandlerQueue: output.queue)
        self.output = output
        self.stream = stream
        try await stream.startCapture()
        if stopped || Task.isCancelled {
            try await stream.stopCapture()
            throw CancellationError()
        }
    }

    func stop() {
        guard !stopped else { return }
        stopped = true
        output?.invalidate()
        output = nil
        guard let stream else { return }
        self.stream = nil
        Task {
            do { try await stream.stopCapture() }
            catch { NSLog("Could not stop live screen capture: %@", String(describing: error)) }
        }
    }
}

private final class LiveStreamOutput: NSObject, SCStreamOutput, SCStreamDelegate, @unchecked Sendable {
    let queue = DispatchQueue(label: "com.drona.annotator.live-capture")
    private let scale: Double
    private let frame: @MainActor (LiveFrame) -> Void
    private let failure: @MainActor (Error) -> Void
    private let lock = NSLock()
    private var latest: LiveFrame?
    private var scheduled = false
    private var valid = true

    init(scale: Double, frame: @escaping @MainActor (LiveFrame) -> Void,
         failure: @escaping @MainActor (Error) -> Void) {
        self.scale = scale
        self.frame = frame
        self.failure = failure
    }

    func invalidate() {
        lock.lock()
        valid = false
        latest = nil
        lock.unlock()
    }

    func stream(_ stream: SCStream, didOutputSampleBuffer sampleBuffer: CMSampleBuffer, of type: SCStreamOutputType) {
        guard type == .screen, sampleBuffer.isValid,
              let attachments = CMSampleBufferGetSampleAttachmentsArray(sampleBuffer, createIfNecessary: false)
                as? [[SCStreamFrameInfo: Any]],
              let status = attachments.first?[.status] as? Int, SCFrameStatus(rawValue: status) == .complete,
              let pixelBuffer = sampleBuffer.imageBuffer,
              let surfaceRef = CVPixelBufferGetIOSurface(pixelBuffer)?.takeUnretainedValue() else { return }
        let surface = unsafeBitCast(surfaceRef, to: IOSurface.self)
        let item = LiveFrame(pixelBuffer: pixelBuffer, surface: surface, scale: scale)
        lock.lock()
        guard valid else { lock.unlock(); return }
        latest = item
        let needsDelivery = !scheduled
        scheduled = true
        lock.unlock()
        if needsDelivery { Task { @MainActor [weak self] in self?.deliver() } }
    }

    func stream(_ stream: SCStream, didStopWithError error: Error) {
        Task { @MainActor [weak self] in
            guard let self else { return }
            let valid = self.lock.withLock { self.valid }
            if valid { self.failure(error) }
        }
    }

    @MainActor
    private func deliver() {
        lock.lock()
        let item = valid ? latest : nil
        latest = nil
        scheduled = false
        lock.unlock()
        if let item { frame(item) }
    }
}
