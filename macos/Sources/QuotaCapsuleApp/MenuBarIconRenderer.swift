import AppKit
import Foundation

public enum MenuBarIconRenderer {
    /// 生成 Retina 2x 抗锯齿 Menu Bar 动态额度进度圆环图标
    public static func renderIcon(percent: Int?, size: CGFloat = 18) -> NSImage {
        let image = NSImage(size: NSSize(width: size, height: size))
        image.lockFocus()
        defer { image.unlockFocus() }

        guard let ctx = NSGraphicsContext.current?.cgContext else { return image }
        ctx.setAllowsAntialiasing(true)
        ctx.setShouldAntialias(true)

        let center = CGPoint(x: size / 2.0, y: size / 2.0)
        let radius = (size - 4.0) / 2.0
        let lineW: CGFloat = max(2.0, size * 0.13)

        // 深色底座微圆
        ctx.setFillColor(NSColor(calibratedRed: 0.067, green: 0.086, blue: 0.118, alpha: 0.92).cgColor)
        ctx.addArc(center: center, radius: radius + 1.5, startAngle: 0, endAngle: .pi * 2, clockwise: false)
        ctx.fillPath()

        // 灰蓝底轨
        ctx.setStrokeColor(NSColor(calibratedRed: 0.58, green: 0.64, blue: 0.72, alpha: 0.35).cgColor)
        ctx.setLineWidth(lineW)
        ctx.addArc(center: center, radius: radius, startAngle: 0, endAngle: .pi * 2, clockwise: false)
        ctx.strokePath()

        let arcColor: NSColor
        let dotColor: NSColor
        let pct = percent ?? -1
        if pct < 0 {
            arcColor = NSColor(calibratedRed: 0.376, green: 0.647, blue: 0.980, alpha: 0.9)
            dotColor = NSColor(calibratedRed: 0.58, green: 0.64, blue: 0.72, alpha: 1.0)
        } else if pct < 20 {
            arcColor = NSColor(calibratedRed: 0.973, green: 0.443, blue: 0.443, alpha: 1.0)
            dotColor = arcColor
        } else if pct < 50 {
            arcColor = NSColor(calibratedRed: 0.984, green: 0.749, blue: 0.141, alpha: 1.0)
            dotColor = arcColor
        } else {
            arcColor = NSColor(calibratedRed: 0.204, green: 0.827, blue: 0.600, alpha: 1.0)
            dotColor = NSColor(calibratedRed: 0.376, green: 0.647, blue: 0.980, alpha: 1.0)
        }

        // 顺时针进度弧（从顶部 12 点开始）
        if pct < 0 || pct >= 100 {
            ctx.setStrokeColor(arcColor.cgColor)
            ctx.setLineWidth(lineW)
            ctx.addArc(center: center, radius: radius, startAngle: 0, endAngle: .pi * 2, clockwise: false)
            ctx.strokePath()
        } else if pct > 0 {
            let startAngle = CGFloat.pi / 2.0
            let sweep = CGFloat(pct) / 100.0 * CGFloat.pi * 2.0
            let endAngle = startAngle - sweep
            ctx.setStrokeColor(arcColor.cgColor)
            ctx.setLineWidth(lineW)
            ctx.setLineCap(.round)
            ctx.addArc(center: center, radius: radius, startAngle: startAngle, endAngle: endAngle, clockwise: true)
            ctx.strokePath()
        }

        // 中心状态星点
        let dotR = max(2.2, size * 0.14)
        ctx.setFillColor(dotColor.cgColor)
        ctx.addArc(center: center, radius: dotR, startAngle: 0, endAngle: .pi * 2, clockwise: false)
        ctx.fillPath()

        image.isTemplate = false
        return image
    }
}
