import DronaCore
import Foundation

@MainActor
final class BoardImageService {
    struct Loaded {
        let asset: ImageAsset
        let content: BoardImageCache.Content
    }

    private let board: WhiteboardController
    private let display: (String) -> DisplayInfo?
    private let onAdded: (String, UUID) -> Void
    private let report: (String) -> Void
    private let load: (URL) async throws -> Loaded
    private var adding = false

    init(board: WhiteboardController, display: @escaping (String) -> DisplayInfo?,
         onAdded: @escaping (String, UUID) -> Void, report: @escaping (String) -> Void,
         load: ((URL) async throws -> Loaded)? = nil) {
        self.board = board
        self.display = display
        self.onAdded = onAdded
        self.report = report
        self.load = load ?? { url in
            if url.pathExtension.lowercased() == "svg" {
                let result = try await SVGImageLoader.load(url)
                return Loaded(asset: result.asset, content: .svg(result.image))
            }
            let result = try await RasterImageLoader.load(url)
            return Loaded(asset: result.asset, content: .raster(result.thumbnail))
        }
    }

    func add(_ urls: [URL]) async {
        guard !adding else { report("Couldn't add the image: another image is still loading."); return }
        guard board.isVisible, let displayID = board.displayID else {
            report("Couldn't add the image: no whiteboard is visible.")
            return
        }
        let generation = board.presentationGeneration
        adding = true
        defer { adding = false }
        var added = 0
        for url in urls {
            guard board.isVisible, board.displayID == displayID, board.presentationGeneration == generation,
                  display(displayID) != nil else {
                report("Couldn't add the image: the whiteboard is no longer visible.")
                return
            }
            guard imageCount(displayID) < 20 else {
                report("Couldn't add the image: this whiteboard already has 20 images.")
                continue
            }
            do {
                let loaded = try await load(url)
                guard board.isVisible, board.displayID == displayID, board.presentationGeneration == generation,
                      let current = display(displayID),
                      current.bounds.width > 0, current.bounds.height > 0 else {
                    report("Couldn't add the image: the whiteboard is no longer visible.")
                    return
                }
                guard imageCount(displayID) < 20 else {
                    report("Couldn't add the image: this whiteboard already has 20 images.")
                    continue
                }
                let initial = ImageGeometry.place(naturalWidth: Double(loaded.asset.width),
                                                  naturalHeight: Double(loaded.asset.height),
                                                  boardWidth: current.bounds.width, boardHeight: current.bounds.height)
                let offset = Double(added) * ImageGeometry.cascadeOffset
                let bounds = ImageGeometry.clampMove(initial, delta: Vec2(x: offset, y: offset),
                                                     boardWidth: current.bounds.width, boardHeight: current.bounds.height)
                let image = BoardImage(asset: loaded.asset, bounds: bounds)
                BoardImageCache.shared.insert(loaded.asset, content: loaded.content)
                board.history.execute(CommitShapeCommand(store: board.store, displayID: displayID, shape: .image(image)))
                onAdded(displayID, image.id)
                added += 1
            } catch {
                report("Couldn't add the image: \(error.localizedDescription).")
            }
        }
    }

    private func imageCount(_ displayID: String) -> Int {
        board.store.shapes(for: displayID).reduce(into: 0) { count, shape in
            if case .image = shape.original { count += 1 }
        }
    }
}
