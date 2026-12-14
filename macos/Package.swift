// swift-tools-version: 5.9
import PackageDescription

let package = Package(
    name: "QuotaCapsuleMac",
    platforms: [
        .macOS(.v13)
    ],
    products: [
        .library(name: "QuotaCapsuleCore", targets: ["QuotaCapsuleCore"]),
        .executable(name: "QuotaCapsule", targets: ["QuotaCapsuleApp"])
    ],
    targets: [
        .target(
            name: "QuotaCapsuleCore",
            path: "Sources/QuotaCapsuleCore"
        ),
        .executableTarget(
            name: "QuotaCapsuleApp",
            dependencies: ["QuotaCapsuleCore"],
            path: "Sources/QuotaCapsuleApp"
        ),
        .testTarget(
            name: "QuotaCapsuleTests",
            dependencies: ["QuotaCapsuleCore"],
            path: "Tests/QuotaCapsuleTests"
        )
    ]
)
