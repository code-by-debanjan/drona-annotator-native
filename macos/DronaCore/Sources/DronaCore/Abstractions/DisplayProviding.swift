import Foundation

@MainActor
public protocol DisplayProviding: AnyObject {
    var displays: [DisplayInfo] { get }
    @discardableResult func observeChanges(_ handler: @escaping @MainActor () -> Void) -> UUID
    func removeObserver(_ id: UUID)
}
