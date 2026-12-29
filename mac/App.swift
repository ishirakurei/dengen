import AppKit
import ScreenCaptureKit
import IOKit.ps
import ServiceManagement
import CoreWLAN
import Carbon.HIToolbox
let S = Sensors(), DEF = UserDefaults.standard
@MainActor let R = Watch()
class Face: NSView {
    override var isFlipped: Bool { true }
    override var mouseDownCanMoveWindow: Bool { true }
    static var scale: CGFloat = 1; var zoom: CGFloat { Face.scale }; var key: String { "" }; private var was = ""
    func refresh() { let k = key; if k != was { was = k; needsDisplay = true } }      // draws only when something changed
    func paint(_ p: Pen) {}
    override func draw(_ r: NSRect) { if let c = NSGraphicsContext.current?.cgContext { c.setShouldAntialias(true); c.scaleBy(x: zoom, y: zoom); paint(Pen(c: c)) } }
}
final class ClockFace: Face {
    static let df: DateFormatter = { let f = DateFormatter(); f.locale = Locale(identifier: "en_US_POSIX"); f.dateFormat = "EEE d MMM"; return f }()
    static let h24 = !(DateFormatter.dateFormat(fromTemplate: "j", options: 0, locale: .current) ?? "").contains("a")
    var t: DateComponents { Calendar.current.dateComponents([.hour, .minute, .second], from: Date()) }
    override var key: String { "\(t.hour!)\(t.minute!)\(t.second!)" }
    override func paint(_ p: Pen) {
        let q = t; var h = q.hour!; if !Self.h24 { h = h % 12 == 0 ? 12 : h % 12 }
        p.kanji("現在時刻", 20, 32, 15, RED); p.text("LOCAL TIME", 280, 20, 11, AMB, 2)
        p.clock(String(format: "%02d:%02d", h, q.minute!), h / 10 == 1 ? 136 : 150, 48, 42, 72, 8.8, 55, AMB)
        p.text(Self.df.string(from: Date()).uppercased(), 20, 136, 14, LIME); p.clock(String(format: "%02d", q.second!), 280, 134, 10.5, 18, 2.4, 14, LIME, right: true)
    }
}
class BatteryFace: Face {
    var ringFrame: NSRect { NSRect(x: 0, y: 0, width: 300 * zoom, height: 300 * zoom) }; lazy var ring = Ring(frame: ringFrame); var t0 = 0.0, awake: () -> Bool = { true }
    static var calm: Bool { NSWorkspace.shared.accessibilityDisplayShouldReduceMotion }
    override init(frame f: NSRect) { super.init(frame: f); addSubview(ring); ring.step = { [weak self] in if let s = self, s.awake() { s.light() } } }
    required init?(coder: NSCoder) { fatalError() }
    /** just plugged in: count up from zero in 1.8 s, the same curve as the watch */
    func plugIn() { if Self.calm || t0 > 0 { return }; t0 = ProcessInfo.processInfo.systemUptime; let t = Timer(timeInterval: 1 / 30, repeats: true) { [weak self] t in MainActor.assumeIsolated { guard let s = self else { return }; if ProcessInfo.processInfo.systemUptime - s.t0 >= 1.8 { s.t0 = 0; s.sweep?.invalidate(); s.sweep = nil }; s.refresh() } }; sweep = t; RunLoop.main.add(t, forMode: .common) }
    private var sweep: Timer?
    var value: Double { if t0 == 0 { return S.bat.exact }; let x = min(1, (ProcessInfo.processInfo.systemUptime - t0) / 1.8); return S.bat.exact * (1 - pow(1 - x, 3)) }
    func light() { let b = S.bat; ring.show(value, low: !b.plugged && b.pct <= 20, pulse: pulse, run: b.charging && t0 == 0 && !Self.calm) }
    override func refresh() { super.refresh(); light() }
    var pulse: Bool { S.bat.plugged && S.bat.pct < 100 && t0 == 0 && !Self.calm }
    override var key: String { let b = S.bat; return "\(Int(value*100)) \(Int(b.exact*100)) \(b.plugged) \(b.charging) \(b.minutes) \(Int(b.temp*10)) \(Int(b.watts*10)) \(pulse)" }
    var state: (String, String) { let b = S.bat; return b.charging ? ("充電中", "CHARGING") : b.plugged && b.pct >= 80 ? ("電力充足", "HIGH BATTERY") : b.plugged ? ("待機中", "STANDBY") : b.pct <= 20 ? ("電力低下", "LOW BATTERY") : ("活動中", "ACTIVE") }
    /** everything inside the ring, in a 300 wide space */
    func core(_ p: Pen, _ st: (String, String), _ low: Bool) { let b = S.bat, c = p.c
        c.saveGState(); c.translateBy(x: 10, y: 10); c.scaleBy(x: 0.625, y: 0.625)
        let v = value
        p.kanji(st.0, 224, 100, 38, RED, 1); p.text(st.1, 224, 111, 16, AMB, 1)
        let n = Int(v * 100 + 1e-6), big = n / 100, ds = [big / 100, big / 10 % 10, big % 10]
        for (i, d) in ds.enumerated() { let x = 66 + CGFloat(i) * 76; p.c.setFillColor(GHOST.cgColor); p.digit("abcdefg", x, 140, 54, 110, 14.5, 1.2); if i > 0 && big >= [0, 10, 0][i] || i == 0 && d > 0 { p.c.setFillColor(RED.cgColor); p.digit(p.num(d), x, 140, 54, 110, 14.5, 1.2) } }
        c.setFillColor(RED.cgColor); p.dot(293, 242, 8)
        for (i, d) in [n / 10 % 10, n % 10].enumerated() { let x = 306 + CGFloat(i) * 39; c.setFillColor(GHOST.cgColor); p.digit("abcdefg", x, 196, 29, 54, 7.6, 0.8); c.setFillColor(RED.cgColor); p.digit(p.num(d), x, 196, 29, 54, 7.6, 0.8) }
        p.dot(321, 143, 11); p.dot(349, 170, 11); p.poly(319, 141, 0, [0,40, 5,40, 42,1, 37,1])
        p.blocks(66, 264, 318, 14, v / 100, RED, blink: pulse ? false : nil)
        p.box(CGRect(x: 78, y: 292, width: 292, height: 36), RED, 2); p.kanji(b.plugged ? "外部電源" : "内部電源", 88, 318, 21, RED); p.text(b.plugged ? "EXTERNAL" : "INTERNAL", 178, 303, 14, AMB); p.stripes(CGRect(x: 272, y: 297, width: 92, height: 26), RED)
        c.restoreGState()
    }
    override func paint(_ p: Pen) {
        let b = S.bat, c = p.c, full = b.plugged && !b.charging && b.pct >= 80, low = !b.plugged && b.pct <= 20
        let st = b.charging ? ("充電中", "CHARGING") : full ? ("電力充足", "HIGH BATTERY") : b.plugged ? ("待機中", "STANDBY") : low ? ("電力低下", "LOW BATTERY") : ("活動中", "ACTIVE")
        core(p, st, low)
        for (x, k, e) in [(20, "温度", "TEMP"), (156, "電力", "POWER")] as [(CGFloat, String, String)] { c.setFillColor(AMB.withAlphaComponent(0.8).cgColor); c.fill(CGRect(x: x, y: 300, width: 124, height: 1.2)); p.kanji(k, x + 2, 320, 13, AMB); p.text(e, x + 122, 309, 9.5, AMB, 2) }
        let g: CGFloat = 26; func val(_ s: String, _ x: CGFloat, _ u: String) { let w = 11.8 * CGFloat(s.count) - 5.9 + 3; p.clock(s, x, 329, 14.5, g, 3.1, 19, AMB); _ = w; let e = x + (CGFloat(s.count) - 0.5) * 9.5; if u == "C" { p.c.setStrokeColor(AMB.cgColor); p.c.setLineWidth(1.5); p.c.strokeEllipse(in: CGRect(x: e + 6, y: 330, width: 5, height: 5)) }; p.text(u, e + 12, 339, 15, AMB) }
        val(b.temp > 0 ? String(format: "%.1f", b.temp) : "--.-", 56, "C"); val(String(format: "%.1f", min(99.9, b.watts)), 192, "W")
        let y: CGFloat = 368; p.box(CGRect(x: 20, y: y, width: 260, height: 32), LIME, 1.2)
        let tm = b.minutes > 0 ? String(format: "%d:%02d", min(99, b.minutes / 60), b.minutes % 60) : "-:--", col = low ? RED : LIME
        if full || (b.plugged && !b.charging) { p.kanji("充電回数", 31, y + 22, 15, LIME); p.text("CYCLES", 108, y + 11.5, 9.5, LIME); p.clock("\(b.cycles)", 270, y + 7.5, 9.6, 17, 2.2, 13, LIME, right: true) }
        else { p.kanji(b.charging ? "満充電まで" : "活動限界まで", 31, y + 22, 15, col); p.clock(tm, 270, y + 7.5, 9.6, 17, 2.2, 13, col, right: true) }
    }
}
final class SystemFace: Face {
    func rate(_ v: Double) -> String { v >= 100 ? String(format: "%.0f", min(999, v)) : String(format: "%.1f", v) }
    override var key: String { "\(Int(S.cpu*100)) \(Int(S.mem*100)) \(Int(S.disk*100)) \(rate(S.down)) \(rate(S.up)) \(Int(ProcessInfo.processInfo.systemUptime/60))" }
    override func paint(_ p: Pen) {
        p.kanji("機体状態", 20, 32, 15, RED); p.text("SYSTEM STATUS", 280, 20, 11, AMB, 2)
        for (i, r) in [("演算", "CPU", S.cpu), ("記憶", "MEMORY", S.mem), ("保存", "STORAGE", S.disk)].enumerated() { let y = 48 + CGFloat(i) * 40, hot = r.2 >= 0.9
            p.kanji(r.0, 20, y + 13, 14, hot ? RED : AMB); p.text(r.1, 54, y + 3, 10, AMB); p.text("%" == "" ? "" : "\(Int(r.2 * 100 + 0.5))", 266, y, 15, hot ? RED : AMB, 2)
            p.c.setFillColor((hot ? RED : AMB).cgColor); p.dot(270, y + 1.5, 3); p.dot(277, y + 10, 3); p.poly(269, y + 1, 0, [0,13, 1.6,13, 11.5,0, 9.9,0]); p.blocks(20, y + 20, 260, 9, r.2, hot ? RED : ORANGE) }
        p.c.setFillColor(LIME.withAlphaComponent(0.8).cgColor); p.c.fill(CGRect(x: 20, y: 172, width: 260, height: 1.2))
        for (x, k, v) in [(20, "受信", S.down), (156, "送信", S.up)] as [(CGFloat, String, Double)] { p.kanji(k, x, 194, 13, LIME); p.clock(rate(v), x + 86, 181, 8.4, 15, 1.9, 11.4, LIME, right: true); p.text("MB", x + 92, 186.5, 9.5, LIME) }
    }
}
final class Panel: NSPanel {
    let id: String, home: () -> NSPoint, face: Face
    init(_ id: String, _ size: NSSize, _ face: Face, _ home: @escaping () -> NSPoint) {
        self.id = id; self.face = face; self.home = home; super.init(contentRect: NSRect(origin: home(), size: size), styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        isOpaque = false; backgroundColor = .clear; hasShadow = false; isMovable = false; isMovableByWindowBackground = false; isReleasedWhenClosed = false; hidesOnDeactivate = false; animationBehavior = .none
        level = NSWindow.Level(Int(CGWindowLevelForKey(.desktopIconWindow)) + 1); collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle, .fullScreenNone]; appearance = NSAppearance(named: .darkAqua)
        face.frame = NSRect(origin: .zero, size: size); contentView = face; ignoresMouseEvents = true      // clicks go through to the desktop
    }
}
/** plain black over the wallpaper, under the desktop icons, so the readouts are easy to read on any picture */
@MainActor final class Backdrop {
    var wins: [NSWindow] = []
    func show(_ on: Bool) { wins.forEach { $0.close() }; wins = []; if !on { return }
        for s in NSScreen.screens { let w = NSWindow(contentRect: s.frame, styleMask: .borderless, backing: .buffered, defer: false); w.isReleasedWhenClosed = false; w.backgroundColor = .black; w.hasShadow = false; w.ignoresMouseEvents = true; w.animationBehavior = .none; w.level = NSWindow.Level(Int(CGWindowLevelForKey(.desktopWindow)) + 1); w.collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle, .fullScreenNone]; w.orderFrontRegardless(); wins.append(w) } }
}
@MainActor final class App: NSObject, NSApplicationDelegate {
    let always = CommandLine.arguments.contains("--always"); var menuList: NSMenu?; let saver = Saver(), alert = PowerAlert(), control = Control(); let backdrop = Backdrop(); var panels: [Panel] = [], item: NSStatusItem?, n = 0, back: NSWindow?; let shot = CommandLine.arguments.firstIndex(of: "--shot").map { CommandLine.arguments[$0 + 1] }
    func applicationDidFinishLaunching(_ x: Notification) {
        S.readBattery(); S.readLoad(); S.readDisk()
        build()
        if let bp = panels.first(where: { $0.id == "battery" }) { (bp.face as! BatteryFace).awake = { [weak self, weak bp] in guard let a = self, let w = bp else { return false }; return w.isVisible && (w.occlusionState.contains(.visible) || a.always || a.shot != nil) } }
        if CommandLine.arguments.contains("--try") {      // both for real, 4 s each, ended the way a touch and a click end them
            Task { @MainActor in let front = NSWorkspace.shared.frontmostApplication?.localizedName ?? "-"; saver.start(); try? await Task.sleep(for: .seconds(4)); print("saver up:", saver.on, "(false = you moved the mouse)"); saver.touched(); try? await Task.sleep(for: .seconds(1)); print("saver gone:", !saver.on && !NSApp.windows.contains { $0 is SaverWindow && $0.isVisible }, "front before", front, "after", NSWorkspace.shared.frontmostApplication?.localizedName ?? "-")
                S.bat.minutes = 19; alert.open(); try? await Task.sleep(for: .seconds(4)); print("alert up:", alert.win != nil); (alert.win?.contentView as? AlertFace)?.click?(); try? await Task.sleep(for: .seconds(1)); print("alert gone:", alert.win == nil); NSApp.terminate(nil) }; return }
        if let i = CommandLine.arguments.firstIndex(of: "--snap") { snap(CommandLine.arguments[i + 1], CommandLine.arguments[i + 2]); return }
        if let o = shot { loop(); preview(o); return }
        // macOS tells us the moment the charger changes, so nothing has to keep checking
        let src = IOPSNotificationCreateRunLoopSource({ _ in MainActor.assumeIsolated { S.watch = ProcessInfo.processInfo.systemUptime + 6; S.readBattery(); (NSApp.delegate as? App)?.tick() } }, nil).takeRetainedValue(); CFRunLoopAddSource(CFRunLoopGetMain(), src, .commonModes)
        backdrop.show(!DEF.bool(forKey: "noBlack")); panels.forEach { if !(DEF.bool(forKey: "noRight") && right($0)) { $0.orderFrontRegardless() } }; menu(); loop(); shortcut()
        DistributedNotificationCenter.default().addObserver(forName: .init("studio.ishira.dengen.mac.saver"), object: nil, queue: .main) { [weak self] _ in MainActor.assumeIsolated { self?.saver.start() } }      // start the screen saver on request
        if R.city == nil && !DEF.bool(forKey: "cityAsked") { DEF.set(true, forKey: "cityAsked"); DispatchQueue.main.asyncAfter(deadline: .now() + 2) { self.cityAsk() } }      // once, the first time
        NSWorkspace.shared.notificationCenter.addObserver(forName: NSWorkspace.didWakeNotification, object: nil, queue: .main) { _ in MainActor.assumeIsolated { S.readBattery() } }
        NotificationCenter.default.addObserver(forName: NSApplication.didChangeScreenParametersNotification, object: nil, queue: .main) { [weak self] _ in MainActor.assumeIsolated { guard let s = self else { return }; s.panels.forEach { $0.setFrameOrigin($0.home()) }; if !s.backdrop.wins.isEmpty { s.backdrop.show(true) } } }
    }
    /** the left and right columns; everything gets smaller together on a low screen */
    func build() {
        let A = CommandLine.arguments, high = A.firstIndex(of: "--height").map { CGFloat(Double(A[$0 + 1])!) } ?? NSScreen.screens[0].visibleFrame.height; Face.scale = min(1, (high - 24) / 842); let k = Face.scale; panels.forEach { $0.close() }
        func at(_ top: CGFloat, _ h: CGFloat, _ right: Bool) -> () -> NSPoint { { let f = NSScreen.screens[0]; return NSPoint(x: right ? f.frame.maxX - 28 - 300 * k : f.frame.minX + 28, y: f.visibleFrame.maxY - 16 - (top + h) * k) } }
        let up: CGFloat = S.bat.has ? 0 : 432      // a Mac without a battery has no ring; the status moves up
        var all: [(String, Face, CGFloat, CGFloat, Bool)] = [("clock", ClockFace(), 0, 168, false), ("system", SystemFace(), 614 - up, 212, false), ("check", CheckFace(), 0, 368, true), ("sky", SkyFace(), 384, 146, true), ("up", UpFace(), 540, 92, true), ("apps", AppsFace(), 648, 178, true)]
        if S.bat.has { all.insert(("battery", BatteryFace(), 182, 418, false), at: 1) }
        panels = all.map { Panel($0.0, NSSize(width: 300 * k, height: $0.3 * k), $0.1, at($0.2, $0.3, $0.4)) }; R.health(); R.readApps()
    }
    func loop() {
        let t = Timer(timeInterval: 1, repeats: true) { [weak self] _ in MainActor.assumeIsolated { self?.tick() } }; t.tolerance = 0.1; RunLoop.main.add(t, forMode: .common)
    }
    func tick() { n += 1; if ProcessInfo.processInfo.systemUptime < S.watch { S.readBattery() }; if shot == nil { if n % 10 == 0 { if !saver.on { S.readBattery() }; saver.maybe() }; alert.check() }; let seen = panels.filter { $0.isVisible && ($0.occlusionState.contains(.visible) || always || shot != nil) }; if seen.isEmpty { return }      // covered by windows or screen off: rest
        if panels.contains(where: { $0.id == "check" && $0.isVisible }) { if n % 5 == 0 { R.health() }; if n % 10 == 3 { R.readApps() }; R.weather() }
        if n % 5 == 0 { S.readBattery() }; if n % 3 == 0 { S.readLoad() }; if n % 120 == 0 { S.readDisk() }; if S.plugAt > 0 { if ProcessInfo.processInfo.systemUptime - S.plugAt > 10 { S.plugAt = 0 } else if let f = seen.first(where: { $0.id == "battery" })?.face as? BatteryFace { S.plugAt = 0; f.plugIn() } }; seen.forEach { $0.face.refresh() } }
    func menu() {
        let i = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength); i.button?.target = self; i.button?.action = #selector(hexagon); i.button?.sendAction(on: [.leftMouseUp, .rightMouseUp]); i.button?.image = NSImage(systemSymbolName: "bolt.square", accessibilityDescription: "Dengen"); let m = NSMenu()
        for (t, a) in [("Show panels", #selector(toggle)), ("Black background", #selector(black)), ("Open at login", #selector(login)), ("Screen saver", #selector(saverOn)), ("Low battery alert", #selector(alertOn)), ("Right side panels", #selector(rightOn)), ("Weather city…", #selector(cityAsk))] { let q = m.addItem(withTitle: t, action: a, keyEquivalent: ""); q.target = self }
        m.items[0].state = .on; for (i, k) in [(1, "noBlack"), (3, "noSaver"), (4, "noAlert"), (5, "noRight")] { m.items[i].state = DEF.bool(forKey: k) ? .off : .on }; m.items[2].state = SMAppService.mainApp.status == .enabled ? .on : .off
        let w = NSMenu(), h = NSMenuItem(title: "Start screen saver after", action: nil, keyEquivalent: ""); for n in [2, 5, 10, 20, 30] { let q = w.addItem(withTitle: "\(n) minutes", action: #selector(waitFor), keyEquivalent: ""); q.target = self; q.tag = n; q.state = n * 60 == Int(saver.wait) ? .on : .off }; h.submenu = w; m.insertItem(h, at: 4)
        m.addItem(.separator()); m.addItem(withTitle: "Quit Dengen", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q"); menuList = m; item = i
    }
    /** click: the control panel; right-click: the menu */
    @objc func hexagon() { if NSApp.currentEvent?.type == .rightMouseUp || NSApp.currentEvent?.modifierFlags.contains(.control) == true { control.close(); openMenu() } else { showControl() } }
    /** the menu bar hides icons behind the camera notch when it runs out of room */
    var iconHidden: Bool { guard let w = item?.button?.window, let s = w.screen ?? NSScreen.screens.first else { return true }; return !w.occlusionState.contains(.visible) || (s.auxiliaryTopRightArea.map { w.frame.minX < $0.minX && w.frame.maxX > (s.auxiliaryTopLeftArea?.maxX ?? 0) } ?? false) }
    func showControl() { let h = iconHidden; DEF.set(h, forKey: "iconHidden"); control.toggle(under: h ? nil : item?.button) }
    /** Control + Option + D from any app; needs no permission because it only ever hears this one combination */
    func shortcut() {
        var e = EventTypeSpec(eventClass: OSType(kEventClassKeyboard), eventKind: UInt32(kEventHotKeyPressed)), r: EventHotKeyRef?
        InstallEventHandler(GetApplicationEventTarget(), { _, _, _ in MainActor.assumeIsolated { (NSApp.delegate as? App)?.showControl() }; return noErr }, 1, &e, nil, nil)
        DEF.set(Int(RegisterEventHotKey(UInt32(kVK_ANSI_D), UInt32(controlKey | optionKey), EventHotKeyID(signature: 0x44454E47, id: 1), GetApplicationEventTarget(), 0, &r)), forKey: "hotkeyStatus")
    }
    /** opening the app again (Spotlight, Finder) shows the panel too */
    func applicationShouldHandleReopen(_ a: NSApplication, hasVisibleWindows v: Bool) -> Bool { showControl(); return false }
    func openMenu() { guard let i = item, let m = menuList else { return }; if iconHidden { m.popUp(positioning: nil, at: NSEvent.mouseLocation, in: nil); return }; i.menu = m; i.button?.performClick(nil); i.menu = nil }
    @objc func toggle(_ s: NSMenuItem) { s.state = s.state == .on ? .off : .on; panels.forEach { s.state == .on && !(DEF.bool(forKey: "noRight") && right($0)) ? $0.orderFrontRegardless() : $0.orderOut(nil) }; backdrop.show(s.state == .on && !DEF.bool(forKey: "noBlack")) }
    func right(_ p: Panel) -> Bool { ["check", "sky", "up", "apps"].contains(p.id) }
    @objc func rightOn(_ s: NSMenuItem) { let on = s.state == .off; DEF.set(!on, forKey: "noRight"); s.state = on ? .on : .off; panels.filter(right).forEach { on && menuList?.items[0].state != .off ? $0.orderFrontRegardless() : $0.orderOut(nil) } }
    @objc func cityAsk() {
        NSApp.activate(ignoringOtherApps: true); let a = NSAlert(), f = NSTextField(frame: NSRect(x: 0, y: 0, width: 260, height: 24)); a.messageText = "Which city should the weather show?"; a.informativeText = "The city is sent to open-meteo.com, a free weather service. Nothing else is."; f.stringValue = R.city?.name.components(separatedBy: ", ").first ?? ""; a.accessoryView = f; a.addButton(withTitle: "Find"); a.addButton(withTitle: "Not now"); a.window.initialFirstResponder = f
        guard a.runModal() == .alertFirstButtonReturn, !f.stringValue.trimmingCharacters(in: .whitespaces).isEmpty else { return }; let q = f.stringValue.trimmingCharacters(in: .whitespaces)
        Task { @MainActor in let r = await R.find(q); let b = NSAlert(); if r.isEmpty { b.messageText = "Couldn't find “\(q)”"; b.informativeText = "Check the spelling or your connection, then try again."; b.addButton(withTitle: "Try again"); b.addButton(withTitle: "Cancel"); if b.runModal() == .alertFirstButtonReturn { cityAsk() }; return }
            let u = NSPopUpButton(frame: NSRect(x: 0, y: 0, width: 320, height: 26)); u.removeAllItems(); r.forEach { u.menu?.addItem(NSMenuItem(title: $0.name, action: nil, keyEquivalent: "")) }; b.messageText = "Is this the right place?"; b.accessoryView = u; b.addButton(withTitle: "Use this city"); b.addButton(withTitle: "Cancel"); if b.runModal() == .alertFirstButtonReturn { R.city = r[max(0, u.indexOfSelectedItem)] } } }
    @objc func black(_ s: NSMenuItem) { let on = s.state == .off; DEF.set(!on, forKey: "noBlack"); s.state = on ? .on : .off; backdrop.show(on && menuList?.items[0].state != .off) }
    @objc func waitFor(_ s: NSMenuItem) { DEF.set(s.tag, forKey: "wait"); s.menu?.items.forEach { $0.state = $0 === s ? .on : .off } }
    @objc func saverOn(_ s: NSMenuItem) { let on = s.state == .off; DEF.set(!on, forKey: "noSaver"); s.state = on ? .on : .off }
    @objc func alertOn(_ s: NSMenuItem) { let on = s.state == .off; DEF.set(!on, forKey: "noAlert"); s.state = on ? .on : .off; if !on { alert.close() } }
    @objc func login(_ s: NSMenuItem) { do { if s.state == .on { try SMAppService.mainApp.unregister() } else { try SMAppService.mainApp.register() } } catch { NSSound.beep() }; s.state = SMAppService.mainApp.status == .enabled ? .on : .off }
    /** test picture of one of the new windows, kept down at desktop level so it doesn't get in the way */
    func snap(_ what: String, _ out: String) {
        let lv = NSWindow.Level(Int(CGWindowLevelForKey(.desktopIconWindow)) + 3), hold = CommandLine.arguments.firstIndex(of: "--hold").map { Double(CommandLine.arguments[$0 + 1])! } ?? 2.5
        switch what { case "saver": saver.start(level: lv); case "alert": alert.open(level: lv); default: control.toggle(under: nil, level: lv) }
        let win = what == "saver" ? saver.wins[0] : what == "alert" ? alert.win! : control.win!
        Task { @MainActor in try? await Task.sleep(for: .seconds(hold)); do { let c = try await SCShareableContent.currentProcess; let q = SCStreamConfiguration(), sw = c.windows.first { $0.windowID == CGWindowID(win.windowNumber) }!; q.width = Int(win.frame.width * 2); q.height = Int(win.frame.height * 2); q.showsCursor = false
            let g = try await SCScreenshotManager.captureImage(contentFilter: SCContentFilter(desktopIndependentWindow: sw), configuration: q); try NSBitmapImageRep(cgImage: g).representation(using: .png, properties: [:])!.write(to: URL(fileURLWithPath: out)); print("snap", what, g.width, g.height) } catch { print("ERR", error) }
            if what == "saver" { saver.stop() } else if what == "alert" { alert.close() }; try? await Task.sleep(for: .seconds(1)); print("closed:", what == "saver" ? !saver.on : what == "alert" ? alert.win == nil : true); NSApp.terminate(nil) }
    }
    /** picture of only this app's own windows over the wallpaper; never captures the rest of the screen */
    func preview(_ out: String) {
        let f = NSScreen.screens[0].frame, w = NSWindow(contentRect: f, styleMask: .borderless, backing: .buffered, defer: false), v = NSImageView(frame: NSRect(origin: .zero, size: f.size)); v.image = NSImage(contentsOfFile: DEF.string(forKey: "wall") ?? ""); v.imageScaling = .scaleAxesIndependently; w.contentView = v; w.level = NSWindow.Level(Int(CGWindowLevelForKey(.desktopIconWindow)) + 1); w.isReleasedWhenClosed = false; back = w
        w.backgroundColor = .black
        w.orderFrontRegardless(); panels.forEach { $0.level = NSWindow.Level(w.level.rawValue + 1); $0.setFrameOrigin($0.home()); $0.orderFrontRegardless() }
        Task { @MainActor in try? await Task.sleep(for: .seconds(4.6)); S.readLoad(); panels.forEach { $0.face.refresh() }; try? await Task.sleep(for: .seconds(0.6)); let A = CommandLine.arguments, fi = A.firstIndex(of: "--film"), count = fi.map { Int(A[$0 + 1])! } ?? 1, gap = fi.map { Double(A[$0 + 2])! } ?? 0; if S.demo == "plug" { (panels.first { $0.id == "battery" }?.face as? BatteryFace)?.plugIn() }; let begin = ProcessInfo.processInfo.systemUptime; for k in 0..<count { let due = begin + Double(k) * gap - ProcessInfo.processInfo.systemUptime; if due > 0 { try? await Task.sleep(for: .seconds(due)) }; let out = count > 1 ? out + String(format: "-%02d.png", k) : out
            do { let c = try await SCShareableContent.currentProcess, d = c.displays.first { $0.displayID == CGMainDisplayID() } ?? c.displays[0], ids = Set(([w] + panels).map { CGWindowID($0.windowNumber) }); let q = SCStreamConfiguration(); q.width = Int(f.width * 2); q.height = Int(f.height * 2); q.showsCursor = false
                let ws = c.windows.filter { ids.contains($0.windowID) }; if ws.count < panels.count + 1 { print("ERR only", ws.count, "windows"); NSApp.terminate(nil); return }
                let g = try await SCScreenshotManager.captureImage(contentFilter: SCContentFilter(display: d, including: c.windows.filter { ids.contains($0.windowID) }), configuration: q); try NSBitmapImageRep(cgImage: g).representation(using: .png, properties: [:])!.write(to: URL(fileURLWithPath: out)); print("shot", g.width, g.height) } catch { print("ERR", error) }
            }; NSApp.terminate(nil) }
    }
}
@main struct Main { @MainActor static func main() {
    if CommandLine.arguments.contains("--switches") {      // writes each control's own current value back, so nothing changes
        let v = Mac.volume, b = Mac.bright, w = Mac.wifi, d = Mac.dark, m = Mac.mute; Mac.volume = v; Mac.mute = m; if b >= 0.02 { Mac.bright = b }; Mac.dark = d; if w { do { try CWWiFiClient.shared().interface()?.setPower(true); print("wifi switch allowed") } catch { print("wifi switch refused:", error.localizedDescription) } }
        print("volume", v, Mac.volume, "mute", m, Mac.mute, "brightness", b, Mac.bright, "wifi", w, Mac.wifi, "dark", d, Mac.dark, "lock found", Mac.lockNow != nil); return }
    if CommandLine.arguments.contains("--login-on") { do { try SMAppService.mainApp.register() } catch { print("ERR", error) }; print("login status", SMAppService.mainApp.status.rawValue, "(1 = on)"); return }
    if CommandLine.arguments.contains("--right") { let R = R; Task { @MainActor in R.readApps(); let t = clock(); R.readApps(); print("one look at the apps takes", Double(clock() - t) / 1000, "ms"); try? await Task.sleep(for: .seconds(4)); R.readApps(); R.health(); print("apps", R.apps, "heat", R.heat, "pressure", R.press, "online", R.online); let c = await R.find("Tokyo"); print("search", c.prefix(2)); if let u = c.first { let old = DEF.data(forKey: "city"); R.city = u; try? await Task.sleep(for: .seconds(4)); print("weather", R.fresh.map { "\($0.t) \(Watch.say($0.code)) \($0.days.count) days" } ?? "NONE"); if !CommandLine.arguments.contains("--keep") { DEF.set(old, forKey: "city"); DEF.removeObject(forKey: "sky") } }; exit(0) }; RunLoop.main.run() }
    if CommandLine.arguments.contains("--battery") { S.readBattery(); print(S.bat); return }
    if CommandLine.arguments.contains("--login-status") { print("login status", SMAppService.mainApp.status.rawValue, "(1 = on)"); return }
    let a = NSApplication.shared, d = App(); a.setActivationPolicy(.accessory); a.delegate = d; withExtendedLifetime(d) { a.run() } } }
