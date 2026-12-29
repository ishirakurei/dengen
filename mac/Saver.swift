import AppKit
import IOKit.pwr_mgt
/** Full screen: ring on the left, clock and readouts on the right. Designed 1512 x 982 and scaled to fit. */
final class SaverFace: BatteryFace {
    override var zoom: CGFloat { 1 }
    var k: CGFloat { min(frame.width / 1512, frame.height / 982) }
    var off: CGPoint { CGPoint(x: (frame.width - 1512 * k) / 2, y: (frame.height - 982 * k) / 2) }
    override var ringFrame: NSRect { let z = 744 * k; return NSRect(x: off.x + 85.2 * k, y: off.y + 119.2 * k, width: z, height: z) }
    override var key: String { "\(super.key) \(Int(Date().timeIntervalSince1970)) \(Int(S.cpu * 100)) \(Int(S.mem * 100))" }
    override var mouseDownCanMoveWindow: Bool { false }
    override func paint(_ p: Pen) {
        let c = p.c, b = S.bat, low = !b.plugged && b.pct <= 20; c.setFillColor(.black); c.fill(bounds); c.translateBy(x: off.x, y: off.y); c.scaleBy(x: k, y: k)
        c.saveGState(); c.translateBy(x: 85.2, y: 119.2); c.scaleBy(x: 2.48, y: 2.48); core(p, state, low); c.restoreGState()
        let L: CGFloat = 892, R: CGFloat = 1402, q = Calendar.current.dateComponents([.hour, .minute, .second], from: Date()); var h = q.hour!; if !ClockFace.h24 { h = h % 12 == 0 ? 12 : h % 12 }
        p.kanji("現在時刻", L, 212, 27, RED); p.text("LOCAL TIME", R, 190, 20, AMB, 2); p.clock(String(format: "%02d:%02d", h, q.minute!), (L + R) / 2, 240, 88, 150, 18, 115, AMB)
        p.text(ClockFace.df.string(from: Date()).uppercased(), L, 420, 27, LIME); p.clock(String(format: "%02d", q.second!), R, 416, 20, 35, 4.6, 27, LIME, right: true)
        for (x, j, e, v, u) in [(L, "温度", "TEMP", b.temp > 0 ? String(format: "%.1f", b.temp) : "--.-", "C"), (L + 262, "電力", "POWER", String(format: "%.1f", min(99.9, b.watts)), "W")] as [(CGFloat, String, String, String, String)] {
            p.box(CGRect(x: x, y: 490, width: 248, height: 104), AMB, 1.6); p.kanji(j, x + 14, 518, 21, AMB); p.text(e, x + 234, 502, 14, AMB, 2); p.clock(v, x + 92, 536, 24, 43, 5.4, 32, AMB); p.text(u, x + 176, 555, 24, AMB)
            if u == "C" { c.setStrokeColor(AMB.cgColor); c.setLineWidth(2.4); c.strokeEllipse(in: CGRect(x: x + 164, y: 538, width: 9, height: 9)) } }
        let col = low ? RED : LIME; p.box(CGRect(x: L, y: 608, width: 510, height: 60), col, 1.6)
        if b.plugged && !b.charging { p.kanji("充電回数", L + 14, 647, 25, col); p.text("CYCLES", L + 134, 629, 16, col); p.clock("\(b.cycles)", R - 14, 622, 18, 32, 4.2, 24.5, col, right: true) }
        else { p.kanji(b.charging ? "満充電まで" : "活動限界まで", L + 14, 647, 25, col); p.clock(b.minutes > 0 ? String(format: "%d:%02d", min(99, b.minutes / 60), b.minutes % 60) : "-:--", R - 14, 622, 18, 32, 4.2, 24.5, col, right: true) }
        for (i, r) in [("演算", "CPU", S.cpu), ("記憶", "MEMORY", S.mem)].enumerated() { let y = 696 + CGFloat(i) * 62; p.kanji(r.0, L, y + 20, 21, AMB); p.text(r.1, L + 54, y + 4, 15, AMB); p.text("\(Int(r.2 * 100 + 0.5))", R - 26, y + 1, 20, AMB, 2)
            c.setFillColor(AMB.cgColor); p.dot(R - 21, y + 2, 4.4); p.dot(R - 9, y + 16, 4.4); p.poly(R - 22, y + 1, 0, [0,20, 2.4,20, 18,0, 15.6,0]); p.blocks(L, y + 30, 513, 14, r.2, ORANGE) }
    }
}
/** Starts by itself when nobody has touched the Mac for a while, just before the screen would switch off. The Mac still sleeps and locks exactly as before. */
@MainActor final class Saver {
    var wins: [NSWindow] = [], began = 0.0, timer: Timer?, mon: [Any] = [], last: NSRunningApplication?
    var on: Bool { !wins.isEmpty }
    static let any = CGEventType(rawValue: ~0)!
    static var idle: Double { CGEventSource.secondsSinceLastEventType(.combinedSessionState, eventType: any) }
    /** a film, a call or a presentation keeps the screen awake: stay away then */
    static var busy: Bool { var d: Unmanaged<CFDictionary>?; guard IOPMCopyAssertionsStatus(&d) == kIOReturnSuccess, let m = d?.takeRetainedValue() as? [String: Int] else { return false }; return (m["PreventUserIdleDisplaySleep"] ?? 0) > 0 || (m["NoDisplaySleepAssertion"] ?? 0) > 0 }
    var wait: Double { let n = DEF.integer(forKey: "wait"); return Double(n > 0 ? n : 5) * 60 }
    func maybe() { if !on && !DEF.bool(forKey: "noSaver") && Self.idle >= wait && !Self.busy && CGDisplayIsAsleep(CGMainDisplayID()) == 0 { start() } }
    func start(level: NSWindow.Level = .screenSaver) {
        if on { return }; last = NSWorkspace.shared.frontmostApplication; began = ProcessInfo.processInfo.systemUptime; let real = level == .screenSaver
        for (i, s) in NSScreen.screens.enumerated() { let w = SaverWindow(contentRect: s.frame, styleMask: .borderless, backing: .buffered, defer: false); w.isReleasedWhenClosed = false; w.backgroundColor = .black; w.level = level; w.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary]; w.animationBehavior = .none; w.alphaValue = 0
            if i == 0 { let f = SaverFace(frame: NSRect(origin: .zero, size: s.frame.size)); f.awake = { [weak w] in w?.occlusionState.contains(.visible) == true || !real }; w.contentView = f; f.refresh() }
            w.orderFrontRegardless(); wins.append(w) }
        NSAnimationContext.runAnimationGroup { $0.duration = 0.9; wins.forEach { $0.animator().alphaValue = 1 } }
        if real { NSApp.activate(ignoringOtherApps: true); wins[0].makeKeyAndOrderFront(nil); NSCursor.setHiddenUntilMouseMoves(true)
            let m: NSEvent.EventTypeMask = [.mouseMoved, .leftMouseDown, .rightMouseDown, .scrollWheel, .keyDown, .flagsChanged]; mon = [NSEvent.addLocalMonitorForEvents(matching: m) { [weak self] e in MainActor.assumeIsolated { self?.touched() }; return nil } as Any, NSEvent.addGlobalMonitorForEvents(matching: m) { [weak self] _ in MainActor.assumeIsolated { self?.touched() } } as Any] }
        var n = 0; let t = Timer(timeInterval: 0.5, repeats: true) { [weak self] _ in MainActor.assumeIsolated { guard let s = self, s.on else { return }; n += 1; if real && ProcessInfo.processInfo.systemUptime - s.began > 1.5 && Self.idle < 0.6 { s.stop(); return }
            if CGDisplayIsAsleep(CGMainDisplayID()) != 0 { return }; if n % 10 == 0 { S.readBattery() }; if n % 6 == 0 { S.readLoad() }; (s.wins[0].contentView as? SaverFace)?.refresh() } }; t.tolerance = 0.05; RunLoop.main.add(t, forMode: .common); timer = t
    }
    func touched() { if ProcessInfo.processInfo.systemUptime - began > 0.8 { stop() } }      // the click that started it doesn't end it
    func stop() {
        if !on { return }; timer?.invalidate(); timer = nil; mon.forEach { NSEvent.removeMonitor($0) }; mon = []; let ws = wins; wins = []
        NSAnimationContext.runAnimationGroup({ $0.duration = 0.3; ws.forEach { $0.animator().alphaValue = 0 } }, completionHandler: { ws.forEach { $0.contentView = nil; $0.orderOut(nil); $0.close() } }); if let l = last, l != NSRunningApplication.current { l.activate() }; last = nil
    }
}
final class SaverWindow: NSWindow { override var canBecomeKey: Bool { true } }
