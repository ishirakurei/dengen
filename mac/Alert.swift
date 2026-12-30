import AppKit
/** Low battery warning: once per discharge at 10%, closes on a click or when the charger is connected. */
final class AlertFace: Face {
    override var zoom: CGFloat { 1 }
    var ends = 0.0, est = -1
    /** counts down between macOS's own estimates; follows a new estimate only when it is clearly different */
    func sync() { let m = S.bat.minutes, now = ProcessInfo.processInfo.systemUptime; if m <= 0 { return }; if m != est { est = m; if abs(ends - now - Double(m) * 60) > 90 { ends = now + Double(m) * 60 } } }
    var left: Int { ends == 0 ? -1 : max(0, Int(ends - ProcessInfo.processInfo.systemUptime)) }
    override var key: String { sync(); return "\(left) \(S.bat.pct)" }
    override var mouseDownCanMoveWindow: Bool { false }
    override func acceptsFirstMouse(for e: NSEvent?) -> Bool { true }
    var click: (() -> Void)?
    override func mouseDown(with e: NSEvent) { click?() }
    override func paint(_ p: Pen) { let c = p.c; c.setFillColor(NSColor(white: 0, alpha: 0.6).cgColor); c.fill(bounds); let w: CGFloat = 700, h: CGFloat = 420, x = (bounds.width - w) / 2, y = (bounds.height - h) / 2, b = S.bat
        c.setFillColor(.black); c.fill(CGRect(x: x, y: y, width: w, height: h)); p.stripes(CGRect(x: x, y: y, width: w, height: 26), RED); p.stripes(CGRect(x: x, y: y + h - 26, width: w, height: 26), RED); p.box(CGRect(x: x, y: y, width: w, height: h), RED, 3)
        p.kanji("残り時間", x + 36, y + 92, 44, RED); p.text("TIME LEFT", x + w - 36, y + 66, 21, AMB, 2); let t = left
        if t >= 3600 { p.clock(String(format: "%d:%02d:%02d", min(9, t / 3600), t / 60 % 60, t % 60), x + w / 2, y + 128, 74, 138, 16.5, 98, RED) }
        else { let s = t < 0 ? "--:--" : String(format: "%02d:%02d", t / 60, t % 60); p.clock(s, x + w / 2 - (s.first == "1" ? 26 : 0), y + 122, 88, 150, 19, 116, RED) }
        p.box(CGRect(x: x + 36, y: y + 302, width: 306, height: 44), RED, 2); p.kanji("内部電源", x + 48, y + 333, 25, RED); p.text("INTERNAL", x + 158, y + 316, 16, AMB); p.stripes(CGRect(x: x + 262, y: y + 308, width: 74, height: 32), RED)
        p.kanji("残量", x + 366, y + 333, 25, RED); p.blocks(x + 430, y + 308, 160, 32, Double(b.pct) / 100, RED); p.text("\(b.pct)", x + w - 62, y + 313, 26, RED, 2); c.setFillColor(RED.cgColor); p.dot(x + w - 57, y + 314, 6); p.dot(x + w - 42, y + 332, 6); p.poly(x + w - 58, y + 313, 0, [0,26, 3,26, 23,0, 20,0])
        p.text("CONNECT CHARGER", x + w / 2, y + 362, 15, AMB, 1) }
}
@MainActor final class PowerAlert {
    var win: NSPanel?, shown = false
    func check() { let b = S.bat; if b.plugged || b.pct > 15 { shown = false }; if win != nil { if b.plugged { close() } else { (win?.contentView as? Face)?.refresh() }; return }
        if b.has && !b.plugged && b.pct > 0 && b.pct <= 10 && !shown && !DEF.bool(forKey: "noAlert") { open() } }
    func open(level: NSWindow.Level = .statusBar) {
        if win != nil { return }; shown = true; let s = NSScreen.main ?? NSScreen.screens[0], w = NSPanel(contentRect: s.frame, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false), f = AlertFace(frame: NSRect(origin: .zero, size: s.frame.size)); f.click = { [weak self] in self?.close() }
        w.isOpaque = false; w.backgroundColor = .clear; w.hasShadow = false; w.level = level; w.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]; w.hidesOnDeactivate = false; w.isReleasedWhenClosed = false; w.animationBehavior = .none; w.contentView = f; f.refresh(); w.alphaValue = 0; w.orderFrontRegardless(); win = w
        NSAnimationContext.runAnimationGroup { $0.duration = 0.5; w.animator().alphaValue = 1 }; if level == .statusBar, let u = Bundle.main.url(forResource: "alert", withExtension: "aiff") { NSSound(contentsOf: u, byReference: true)?.play() }
    }
    func close() { guard let w = win else { return }; win = nil; NSAnimationContext.runAnimationGroup({ $0.duration = 0.3; w.animator().alphaValue = 0 }, completionHandler: { w.contentView = nil; w.orderOut(nil); w.close() }) }
}
