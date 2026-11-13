import AppKit
import QuartzCore

@MainActor
final class CursorIndicatorLayer: CALayer {
    private let textLayer = CATextLayer()
    private(set) var text = ""

    override init() {
        super.init()
        bounds = CGRect(x: 0, y: 0, width: 20, height: 20)
        anchorPoint = .zero
        isGeometryFlipped = true
        cornerRadius = 6
        borderWidth = 1
        isHidden = true
        textLayer.alignmentMode = .center
        let font = NSFont.monospacedSystemFont(ofSize: 12, weight: .medium)
        textLayer.font = font
        textLayer.fontSize = font.pointSize
        textLayer.frame = CGRect(x: 0, y: 2, width: 20, height: 16)
        addSublayer(textLayer)
        updateAppearance()
    }

    required init?(coder: NSCoder) {
        fatalError("CursorIndicatorLayer does not support decoding")
    }

    override init(layer: Any) {
        super.init(layer: layer)
    }

    func updateAppearance() {
        backgroundColor = Tokens.color("surface.glass").withAlphaComponent(0.8).cgColor
        borderColor = Tokens.color("border.glass").cgColor
        textLayer.foregroundColor = Tokens.color("ink.primary").cgColor
    }

    func updateScale(_ scale: CGFloat) {
        contentsScale = scale
        textLayer.contentsScale = scale
    }

    func setText(_ text: String) {
        guard self.text != text else { return }
        self.text = text
        textLayer.string = text
        if !isHidden && !text.isEmpty { fadeIn() }
    }

    func setVisible(_ visible: Bool) {
        guard isHidden == visible else { return }
        isHidden = !visible
        if visible {
            fadeIn()
        } else {
            removeAnimation(forKey: "fadeIn")
        }
    }

    private func fadeIn() {
        let animation = CABasicAnimation(keyPath: "opacity")
        animation.fromValue = 0
        animation.toValue = 1
        animation.duration = 0.1
        add(animation, forKey: "fadeIn")
    }
}
