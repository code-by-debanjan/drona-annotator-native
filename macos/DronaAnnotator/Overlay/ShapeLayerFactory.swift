import AppKit
import DronaCore

enum ShapeLayerFactory {
    static func makeArrow(_ shape: Shape, bounds: CGRect, scale: CGFloat) -> CALayer {
        guard case let .arrow(_, style, start, end) = shape else {
            preconditionFailure("Only arrows are supported by this renderer")
        }
        let geometry = ArrowGeometry.compute(start: start, end: end, weight: style.weight)
        let color = color(from: style.color.hex)
        let container = CALayer()
        container.frame = bounds
        container.autoresizingMask = [.layerWidthSizable, .layerHeightSizable]
        container.isGeometryFlipped = true
        container.opacity = Float(style.opacity)
        container.allowsGroupOpacity = true

        let shaftPath = CGMutablePath()
        shaftPath.move(to: CGPoint(x: start.x, y: start.y))
        shaftPath.addLine(to: CGPoint(x: geometry.shaftEnd.x, y: geometry.shaftEnd.y))
        let shaft = CAShapeLayer()
        shaft.frame = container.bounds
        shaft.autoresizingMask = [.layerWidthSizable, .layerHeightSizable]
        shaft.contentsScale = scale
        shaft.path = shaftPath
        shaft.fillColor = nil
        shaft.strokeColor = color
        shaft.lineWidth = style.weight
        shaft.lineCap = .round
        shaft.lineJoin = .round

        let headPath = CGMutablePath()
        headPath.move(to: CGPoint(x: end.x, y: end.y))
        headPath.addLine(to: CGPoint(x: geometry.pointA.x, y: geometry.pointA.y))
        headPath.addLine(to: CGPoint(x: geometry.pointB.x, y: geometry.pointB.y))
        headPath.closeSubpath()
        let head = CAShapeLayer()
        head.frame = container.bounds
        head.autoresizingMask = [.layerWidthSizable, .layerHeightSizable]
        head.contentsScale = scale
        head.path = headPath
        head.fillColor = color
        container.addSublayer(shaft)
        container.addSublayer(head)
        return container
    }

    private static func color(from hex: String) -> CGColor {
        let digits = hex.hasPrefix("#") ? String(hex.dropFirst()) : hex
        guard digits.count == 6, let rgb = UInt32(digits, radix: 16) else {
            preconditionFailure("Invalid annotation color: \(hex)")
        }
        return CGColor(srgbRed: CGFloat((rgb >> 16) & 0xff) / 255,
                       green: CGFloat((rgb >> 8) & 0xff) / 255,
                       blue: CGFloat(rgb & 0xff) / 255, alpha: 1)
    }
}
