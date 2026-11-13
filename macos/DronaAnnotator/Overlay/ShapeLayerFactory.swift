import AppKit
import DronaCore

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

        switch shape {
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
        }
        return container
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
