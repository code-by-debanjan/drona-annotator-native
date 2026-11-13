import AppKit
import DronaCore

@MainActor
final class PasteboardService: ClipboardWriting {
    func write(png: Data, tiff: Data) -> Bool {
        let item = NSPasteboardItem()
        guard item.setData(png, forType: .png), item.setData(tiff, forType: .tiff) else { return false }
        let pasteboard = NSPasteboard.general
        pasteboard.clearContents()
        return pasteboard.writeObjects([item])
    }
}
