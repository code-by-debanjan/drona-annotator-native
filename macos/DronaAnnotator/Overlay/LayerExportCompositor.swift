import AppKit
import DronaCore

@MainActor
final class LayerExportCompositor: ExportCompositing {
    func compose(_ capture: CapturedImage, shapes: [Shape]) throws -> CGImage {
        let image = capture.image
        let scale = capture.scale
        guard scale.isFinite, scale > 0,
              let colorSpace = CGColorSpace(name: CGColorSpace.sRGB),
              let context = CGContext(data: nil, width: image.width, height: image.height, bitsPerComponent: 8,
                                      bytesPerRow: 0, space: colorSpace,
                                      bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue) else {
            throw ExportError.compositionFailed
        }
        context.draw(image, in: CGRect(x: 0, y: 0, width: image.width, height: image.height))
        // Canvas coordinates start at the top; the bitmap context starts at the bottom.
        context.translateBy(x: 0, y: CGFloat(image.height))
        context.scaleBy(x: scale, y: -scale)
        let bounds = CGRect(x: 0, y: 0, width: Double(image.width) / scale, height: Double(image.height) / scale)
        let root = CALayer()
        root.frame = bounds
        root.isGeometryFlipped = true
        for shape in shapes {
            try Task.checkCancellation()
            root.addSublayer(ShapeLayerFactory.makeContainer(shape, bounds: bounds, scale: scale))
        }
        root.render(in: context)
        guard let result = context.makeImage() else { throw ExportError.compositionFailed }
        return result
    }
}
