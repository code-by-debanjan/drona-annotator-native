import AppKit
import DronaCore

@MainActor
final class TextEntryField: NSTextField, NSTextFieldDelegate {
    var onFinish: ((String?) -> Void)?
    private var resolved = false

    init(style: Style, position: NSPoint, availableWidth: CGFloat) {
        let font = NSFont.systemFont(ofSize: style.fontSize)
        super.init(frame: NSRect(x: position.x, y: position.y, width: max(40, availableWidth),
                                 height: ceil(font.ascender - font.descender + font.leading) + 6))
        isBordered = false
        drawsBackground = false
        focusRingType = .none
        self.font = font
        textColor = NSColor(cgColor: ShapeLayerFactory.color(from: style.color.hex))
        alphaValue = style.opacity
        delegate = self
    }

    required init?(coder: NSCoder) {
        fatalError("TextEntryField requires a style and position")
    }

    func controlTextDidEndEditing(_ notification: Notification) {
        finish(commit: true)
    }

    func control(_ control: NSControl, textView: NSTextView, doCommandBy commandSelector: Selector) -> Bool {
        switch commandSelector {
        case #selector(NSResponder.insertNewline(_:)):
            finish(commit: true)
            return true
        case #selector(NSResponder.cancelOperation(_:)):
            finish(commit: false)
            return true
        default:
            return false
        }
    }

    func finish(commit: Bool) {
        guard !resolved else { return }
        resolved = true
        let text = currentEditor()?.string ?? stringValue
        onFinish?(commit && !text.isEmpty ? text : nil)
    }
}
