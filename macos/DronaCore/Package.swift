// swift-tools-version: 5.9
import PackageDescription

let package = Package(
    name: "DronaCore",
    platforms: [.macOS(.v14)],
    products: [.library(name: "DronaCore", targets: ["DronaCore"])],
    targets: [
        .target(name: "DronaCore"),
        .testTarget(name: "DronaCoreTests", dependencies: ["DronaCore"]),
    ]
)
