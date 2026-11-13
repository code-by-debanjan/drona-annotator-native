import AppKit
import CoreText
import DronaCore
import ObjectiveC

@MainActor
enum ShapeLayerFactory {
    static func makeContainer(_ shape: Shape, bounds: CGRect, scale: CGFloat) -> CALayer {
        let style = shape.style
        let color = color(from: style.color.hex)
        let container = CALayer()
        container.frame = bounds
        container.autoresizingMask = [.layerWidthSizable, .layerHeightSizable]
        container.isGeometryFlipped = true
        container.opacity = Float(style.opacity)
        container.allowsGroupOpacity = true

        func shapeLayer(_ path: CGPath, filled: Bool) -> CAShapeLayer {
            let layer = CAShapeLayer()
            layer.frame = container.bounds
            layer.autoresizingMask = [.layerWidthSizable, .layerHeightSizable]
            layer.contentsScale = scale
            layer.path = path
            layer.fillColor = filled ? color : nil
            layer.strokeColor = filled ? nil : color
            layer.lineWidth = style.weight
            layer.lineCap = .round
            layer.lineJoin = .round
            return layer
        }

        switch shape.original {
        case let .arrow(_, _, start, end):
            let geometry = ArrowGeometry.compute(start: start, end: end, weight: style.weight)
            let shaft = CGMutablePath()
            shaft.move(to: point(start))
            shaft.addLine(to: point(geometry.shaftEnd))
            let head = CGMutablePath()
            head.move(to: point(end))
            head.addLine(to: point(geometry.pointA))
            head.addLine(to: point(geometry.pointB))
            head.closeSubpath()
            container.addSublayer(shapeLayer(shaft, filled: false))
            container.addSublayer(shapeLayer(head, filled: true))
        case let .rectangle(_, _, rect):
            container.addSublayer(shapeLayer(CGPath(rect: cgRect(rect), transform: nil), filled: false))
        case let .ellipse(_, _, rect):
            container.addSublayer(shapeLayer(CGPath(ellipseIn: cgRect(rect), transform: nil), filled: false))
        case let .pen(_, _, points):
            let smooth = PenSmoothing.smooth(points)
            if let start = smooth.start {
                let path = CGMutablePath()
                if smooth.segments.isEmpty && smooth.lineTo == nil {
                    let radius = style.weight / 2
                    path.addEllipse(in: CGRect(x: start.x - radius, y: start.y - radius,
                                               width: radius * 2, height: radius * 2))
                    container.addSublayer(shapeLayer(path, filled: true))
                } else {
                    path.move(to: point(start))
                    for segment in smooth.segments {
                        path.addQuadCurve(to: point(segment.end), control: point(segment.control))
                    }
                    if let end = smooth.lineTo { path.addLine(to: point(end)) }
                    container.addSublayer(shapeLayer(path, filled: false))
                }
            }
        case let .text(_, _, position, text):
            let font = NSFont.systemFont(ofSize: style.fontSize)
            let size = (text as NSString).size(withAttributes: [.font: font])
            let textLayer = CATextLayer()
            textLayer.frame = CGRect(x: position.x, y: position.y, width: ceil(size.width) + 2, height: ceil(size.height) + 2)
            textLayer.contentsScale = scale
            textLayer.font = font
            textLayer.fontSize = style.fontSize
            textLayer.foregroundColor = color
            textLayer.string = text
            textLayer.isWrapped = false
            container.addSublayer(textLayer)
        case .image(let image):
            guard let content = BoardImageCache.shared.content(for: image.asset) else {
                NSLog("Decoded board image is unavailable for rendering")
                break
            }
            let imageLayer: CALayer
            switch content {
            case .raster(let bitmap):
                let layer = CALayer()
                layer.contents = bitmap
                layer.contentsGravity = .resize
                layer.setAffineTransform(CGAffineTransform(scaleX: 1, y: -1))
                imageLayer = layer
            case .svg(let svg):
                imageLayer = SVGBoardImageLayer(image: svg)
            }
            imageLayer.contentsScale = scale
            updateImageLayer(imageLayer, image: image, boardBounds: bounds)
            container.addSublayer(imageLayer)
        case .erased:
            preconditionFailure("Unexpected nested erased shape")
        }
        if !shape.erasedSegments.isEmpty {
            var remaining = CGPath(rect: container.bounds, transform: nil)
            for segment in shape.erasedSegments {
                remaining = remaining.subtracting(eraserPath(segment))
            }
            let mask = CAShapeLayer()
            mask.frame = container.bounds
            mask.autoresizingMask = [.layerWidthSizable, .layerHeightSizable]
            mask.contentsScale = scale
            mask.path = remaining
            mask.fillColor = NSColor.white.cgColor
            container.mask = mask
        }
        return container
    }

    static func updateImageLayer(_ layer: CALayer, image: BoardImage, boardBounds: CGRect) {
        let imageRect = cgRect(image.bounds)
        let visible = imageRect.intersection(boardBounds)
        guard !visible.isNull, !visible.isEmpty else {
            layer.isHidden = true
            return
        }
        layer.isHidden = false
        layer.frame = visible
        if let svg = layer as? SVGBoardImageLayer {
            let rect = CGRect(x: imageRect.minX - visible.minX, y: imageRect.minY - visible.minY,
                              width: imageRect.width, height: imageRect.height)
            if svg.imageRect != rect {
                svg.imageRect = rect
                svg.setNeedsDisplay()
            }
            svg.displayIfNeeded()
        } else {
            layer.contentsRect = CGRect(x: (visible.minX - imageRect.minX) / imageRect.width,
                                        y: (imageRect.maxY - visible.maxY) / imageRect.height,
                                        width: visible.width / imageRect.width, height: visible.height / imageRect.height)
        }
    }

    static func eraserPath(_ segment: ErasedSegment) -> CGPath {
        let start = point(segment.start)
        let end = point(segment.end)
        if start == end {
            return CGPath(ellipseIn: CGRect(x: start.x - segment.radius, y: start.y - segment.radius,
                                            width: segment.radius * 2, height: segment.radius * 2), transform: nil)
        }
        let path = CGMutablePath()
        path.move(to: start)
        path.addLine(to: end)
        return path.copy(strokingWithWidth: segment.radius * 2, lineCap: .round, lineJoin: .round, miterLimit: 10)
    }

    static func remainingInk(_ shape: Shape, bounds: CGRect, tolerance: CGFloat = 0) -> CGPath {
        let container = makeContainer(shape.original, bounds: bounds, scale: 1)
        var ink = CGMutablePath() as CGPath
        for layer in container.sublayers ?? [] {
            if let layer = layer as? CAShapeLayer, let path = layer.path {
                let area = layer.fillColor != nil ? path :
                    path.copy(strokingWithWidth: layer.lineWidth + tolerance * 2,
                              lineCap: .round, lineJoin: .round, miterLimit: 10)
                ink = ink.union(area)
            }
        }
        if case let .text(_, style, position, text) = shape.original {
            let font = NSFont.systemFont(ofSize: style.fontSize)
            let line = CTLineCreateWithAttributedString(NSAttributedString(string: text, attributes: [.font: font]))
            let runs = CTLineGetGlyphRuns(line) as NSArray
            for case let run as CTRun in runs {
                let attributes = CTRunGetAttributes(run) as NSDictionary
                guard let runFont = attributes[kCTFontAttributeName] as? NSFont else {
                    NSLog("Could not resolve text glyph font for eraser hit testing")
                    continue
                }
                let ctFont = runFont as CTFont
                let count = CTRunGetGlyphCount(run)
                var glyphs = Array(repeating: CGGlyph(), count: count)
                var positions = Array(repeating: CGPoint.zero, count: count)
                CTRunGetGlyphs(run, CFRange(location: 0, length: count), &glyphs)
                CTRunGetPositions(run, CFRange(location: 0, length: count), &positions)
                for index in 0..<count {
                    guard let path = CTFontCreatePathForGlyph(ctFont, glyphs[index], nil) else { continue }
                    var transform = CGAffineTransform(a: 1, b: 0, c: 0, d: -1,
                                                      tx: position.x + positions[index].x,
                                                      ty: position.y + font.ascender - positions[index].y)
                    if let transformed = path.copy(using: &transform) { ink = ink.union(transformed) }
                }
            }
        }
        for segment in shape.erasedSegments { ink = ink.subtracting(eraserPath(segment)) }
        return ink
    }

    static func intersectsRemainingInk(_ shape: Shape, path: CGPath, bounds: CGRect,
                                       tolerance: CGFloat = 0) -> Bool {
        if case .image(let image) = shape.original {
            let rect = cgRect(image.bounds).insetBy(dx: -tolerance, dy: -tolerance)
            return CGPath(rect: rect, transform: nil).intersects(path)
        }
        guard inkBounds(shape).insetBy(dx: -tolerance, dy: -tolerance)
            .intersects(path.boundingBoxOfPath) else { return false }
        var candidate = path
        for segment in shape.erasedSegments {
            candidate = candidate.subtracting(eraserPath(segment))
            if candidate.isEmpty { return false }
        }
        let ink = remainingInk(shape.original, bounds: bounds, tolerance: tolerance)
        if ink.boundingBoxOfPath.intersects(candidate.boundingBoxOfPath) && ink.intersects(candidate) { return true }
        if case .text = shape.original {
            return textPixelsIntersect(shape.original, path: candidate, bounds: bounds)
        }
        return false
    }

    private static func textPixelsIntersect(_ shape: Shape, path: CGPath, bounds: CGRect) -> Bool {
        let rect = inkBounds(shape).intersection(bounds).integral
        guard !rect.isNull, !rect.isEmpty else { return false }
        let scale = 2
        let width = Int(rect.width) * scale
        let height = Int(rect.height) * scale
        guard let space = CGColorSpace(name: CGColorSpace.sRGB),
              let context = CGContext(data: nil, width: width, height: height, bitsPerComponent: 8,
                                      bytesPerRow: width * 4, space: space,
                                      bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue),
              let buffer = context.data?.assumingMemoryBound(to: UInt8.self) else {
            NSLog("Could not create a text eraser hit-test bitmap")
            return false
        }
        context.scaleBy(x: CGFloat(scale), y: CGFloat(scale))
        context.translateBy(x: -rect.minX, y: -rect.minY)
        makeContainer(shape, bounds: bounds, scale: CGFloat(scale)).render(in: context)
        let candidateBounds = path.boundingBoxOfPath
        for y in 0..<height {
            let viewY = rect.maxY - (CGFloat(y) + 0.5) / CGFloat(scale)
            guard viewY >= candidateBounds.minY, viewY <= candidateBounds.maxY else { continue }
            for x in 0..<width {
                let viewX = rect.minX + (CGFloat(x) + 0.5) / CGFloat(scale)
                guard viewX >= candidateBounds.minX, viewX <= candidateBounds.maxX,
                      buffer[(y * width + x) * 4 + 3] != 0 else { continue }
                if path.contains(CGPoint(x: viewX, y: viewY)) { return true }
            }
        }
        return false
    }

    private static func inkBounds(_ shape: Shape) -> CGRect {
        let padding = shape.style.weight / 2 + 1
        let rect: CGRect
        switch shape.original {
        case let .arrow(_, style, start, end):
            let head = ArrowGeometry.compute(start: start, end: end, weight: style.weight)
            rect = boundingRect([start, end, head.pointA, head.pointB])
        case let .rectangle(_, _, bounds), let .ellipse(_, _, bounds):
            rect = cgRect(bounds)
        case let .pen(_, _, points):
            rect = boundingRect(points)
        case let .text(_, style, position, text):
            let font = NSFont.systemFont(ofSize: style.fontSize)
            let size = (text as NSString).size(withAttributes: [.font: font])
            rect = CGRect(x: position.x, y: position.y, width: ceil(size.width) + 2, height: ceil(size.height) + 2)
        case .image(let image):
            rect = cgRect(image.bounds)
        case .erased:
            preconditionFailure("Unexpected nested erased shape")
        }
        return rect.insetBy(dx: -padding, dy: -padding)
    }

    private static func boundingRect(_ points: [Vec2]) -> CGRect {
        guard let first = points.first else { return .null }
        var minX = first.x, maxX = first.x, minY = first.y, maxY = first.y
        for point in points.dropFirst() {
            minX = min(minX, point.x)
            maxX = max(maxX, point.x)
            minY = min(minY, point.y)
            maxY = max(maxY, point.y)
        }
        return CGRect(x: minX, y: minY, width: maxX - minX, height: maxY - minY)
    }

    static func color(from hex: String) -> CGColor {
        let digits = hex.hasPrefix("#") ? String(hex.dropFirst()) : hex
        guard digits.count == 6, let rgb = UInt32(digits, radix: 16) else {
            preconditionFailure("Invalid annotation color: \(hex)")
        }
        return CGColor(srgbRed: CGFloat((rgb >> 16) & 0xff) / 255,
                       green: CGFloat((rgb >> 8) & 0xff) / 255,
                       blue: CGFloat(rgb & 0xff) / 255, alpha: 1)
    }

    private static func point(_ point: Vec2) -> CGPoint {
        CGPoint(x: point.x, y: point.y)
    }

    private static func cgRect(_ rect: Rect2) -> CGRect {
        CGRect(x: rect.x, y: rect.y, width: rect.width, height: rect.height)
    }
}

@MainActor
final class BoardImageCache {
    enum Content {
        case raster(CGImage)
        case svg(NSImage)
    }

    private final class Entry {
        let content: Content

        init(content: Content) {
            self.content = content
        }
    }

    static let shared = BoardImageCache()
    private init() {}

    func insert(_ asset: ImageAsset, content: Content) {
        // Tie the decoded image to the asset's lifetime, including references held by history.
        objc_setAssociatedObject(asset, Unmanaged.passUnretained(self).toOpaque(),
                                 Entry(content: content), .OBJC_ASSOCIATION_RETAIN_NONATOMIC)
    }

    func content(for asset: ImageAsset) -> Content? {
        (objc_getAssociatedObject(asset, Unmanaged.passUnretained(self).toOpaque()) as? Entry)?.content
    }
}

@MainActor
private final class SVGBoardImageLayer: CALayer {
    private let image: NSImage
    var imageRect = CGRect.zero

    init(image: NSImage) {
        self.image = image
        super.init()
        needsDisplayOnBoundsChange = true
    }

    override init(layer: Any) {
        guard let layer = layer as? SVGBoardImageLayer else {
            preconditionFailure("Cannot copy an unrelated layer as an SVG layer")
        }
        image = layer.image
        imageRect = layer.imageRect
        super.init(layer: layer)
    }

    required init?(coder: NSCoder) {
        fatalError("SVGBoardImageLayer requires an image")
    }

    override func draw(in context: CGContext) {
        NSGraphicsContext.saveGraphicsState()
        NSGraphicsContext.current = NSGraphicsContext(cgContext: context, flipped: true)
        image.draw(in: imageRect, from: .zero, operation: .sourceOver, fraction: 1,
                   respectFlipped: true, hints: nil)
        NSGraphicsContext.restoreGraphicsState()
    }
}
