import AppKit
import AudioToolbox
import CoreWLAN
/** The Mac's own switches. Brightness, dark mode and lock have no public call, so those look the system function up and are left out if it is ever missing. */
enum Mac {
    static func sym<T>(_ lib: String, _ name: String, _ t: T.Type) -> T? { guard let h = dlopen("/System/Library/PrivateFrameworks/\(lib)", RTLD_NOW), let s = dlsym(h, name) else { return nil }; return unsafeBitCast(s, to: t) }
    static let getB = sym("DisplayServices.framework/DisplayServices", "DisplayServicesGetBrightness", (@convention(c) (UInt32, UnsafeMutablePointer<Float>) -> Int32).self), setB = sym("DisplayServices.framework/DisplayServices", "DisplayServicesSetBrightness", (@convention(c) (UInt32, Float) -> Int32).self)
    static let getD = sym("SkyLight.framework/SkyLight", "SLSGetAppearanceThemeLegacy", (@convention(c) () -> Int32).self), setD = sym("SkyLight.framework/SkyLight", "SLSSetAppearanceThemeLegacy", (@convention(c) (Int32) -> Void).self)
    static let lockNow = sym("login.framework/login", "SACLockScreenImmediate", (@convention(c) () -> Int32).self)
    static var out: AudioObjectID { var a = AudioObjectPropertyAddress(mSelector: kAudioHardwarePropertyDefaultOutputDevice, mScope: kAudioObjectPropertyScopeGlobal, mElement: kAudioObjectPropertyElementMain), d = AudioObjectID(0), z = UInt32(4); AudioObjectGetPropertyData(AudioObjectID(kAudioObjectSystemObject), &a, 0, nil, &z, &d); return d }
    static func addr(_ s: AudioObjectPropertySelector) -> AudioObjectPropertyAddress { AudioObjectPropertyAddress(mSelector: s, mScope: kAudioDevicePropertyScopeOutput, mElement: kAudioObjectPropertyElementMain) }
    static var volume: Float { get { var a = addr(kAudioHardwareServiceDeviceProperty_VirtualMainVolume), v = Float(0), z = UInt32(4); return AudioObjectGetPropertyData(out, &a, 0, nil, &z, &v) == noErr ? v : -1 } set { var a = addr(kAudioHardwareServiceDeviceProperty_VirtualMainVolume), v = min(1, max(0, newValue)); AudioObjectSetPropertyData(out, &a, 0, nil, 4, &v) } }
    static var mute: Bool { get { var a = addr(kAudioDevicePropertyMute), v = UInt32(0), z = UInt32(4); AudioObjectGetPropertyData(out, &a, 0, nil, &z, &v); return v != 0 } set { var a = addr(kAudioDevicePropertyMute), v = UInt32(newValue ? 1 : 0); AudioObjectSetPropertyData(out, &a, 0, nil, 4, &v) } }
    static var bright: Float { get { var v = Float(-1); _ = getB?(CGMainDisplayID(), &v); return v } set { _ = setB?(CGMainDisplayID(), min(1, max(0.02, newValue))) } }
    static var wifi: Bool { get { CWWiFiClient.shared().interface()?.powerOn() ?? false } set { try? CWWiFiClient.shared().interface()?.setPower(newValue) } }
    static var dark: Bool { get { (getD?() ?? 1) != 0 } set { setD?(newValue ? 1 : 0) } }
}
final class ControlFace: Face {
    override var zoom: CGFloat { 1 }
    static let size = NSSize(width: 364, height: 446); var vol: Float = 0, bri: Float = 0, on = [false, false, false], drag = -1, act: ((Int) -> Void)?
    let keys = [("無線", "WIFI"), ("消音", "MUTE"), ("暗色", "DARK"), ("撮影", "CAPTURE"), ("待機", "SAVER"), ("施錠", "LOCK")]
    override var mouseDownCanMoveWindow: Bool { false }
    override func acceptsFirstMouse(for e: NSEvent?) -> Bool { true }
    func read() { vol = Mac.volume; bri = Mac.bright; on = [Mac.wifi, Mac.mute, Mac.dark]; needsDisplay = true }
    func cell(_ i: Int) -> CGRect { CGRect(x: 20 + CGFloat(i % 3) * 110, y: 212 + CGFloat(i / 3) * 100, width: 104, height: 90) }
    override func paint(_ p: Pen) { let c = p.c, w = bounds.width, o = CGPath(roundedRect: bounds.insetBy(dx: 1, dy: 1), cornerWidth: 14, cornerHeight: 14, transform: nil); c.setFillColor(.black); c.addPath(o); c.fillPath(); c.setStrokeColor(RED.cgColor); c.setLineWidth(1.6); c.addPath(o); c.strokePath()
        p.kanji("司令制御", 20, 40, 20, RED); p.text("CONTROL", w - 20, 24, 14, AMB, 2)
        for (i, r) in [("音量", "VOLUME", vol), ("輝度", "DISPLAY", bri)].enumerated() { let q = 62 + CGFloat(i) * 70, v = r.2, dim = i == 0 && on[1]; p.kanji(r.0, 20, q + 18, 17, AMB); p.text(r.1, 62, q + 5, 12, AMB); if v >= 0 { p.text("\(Int(v * 100 + 0.5))", w - 20, q + 1, 17, AMB, 2) }; for k in 0..<20 { c.setFillColor((v * 20 > Float(k) + 0.49 ? (dim ? ORANGE.withAlphaComponent(0.45) : ORANGE) : UNLIT).cgColor); c.fill(CGRect(x: 20 + CGFloat(k) * 16.3, y: q + 28, width: 13.3, height: 20)) } }
        for (i, r) in keys.enumerated() { let b = cell(i), lit = i < 3 && on[i]; if lit { c.setFillColor(ORANGE.cgColor); c.fill(b) }; p.box(b, ORANGE, 1.6); let k = lit ? NSColor.black : ORANGE; p.kanji(r.0, b.midX, b.minY + 48, 28, k, 1); p.text(r.1, b.midX, b.minY + 63, 12, k, 1) }
        p.text("MENU", w - 22, 419, 11, AMB.withAlphaComponent(0.75), 2) }
    func slide(_ e: NSEvent) { let x = convert(e.locationInWindow, from: nil).x, v = Float(min(1, max(0, (x - 20) / 323))); let s = (v * 20).rounded() / 20; if drag == 0 { Mac.volume = s; if s > 0 && on[1] { Mac.mute = false; on[1] = false }; vol = s } else { Mac.bright = s; bri = max(0.02, s) }; needsDisplay = true }
    override func mouseDown(with e: NSEvent) { let q = convert(e.locationInWindow, from: nil); drag = -1; for i in 0..<2 where q.y >= 84 + CGFloat(i) * 70 && q.y <= 116 + CGFloat(i) * 70 { drag = i; slide(e); return }; for i in 0..<6 where cell(i).contains(q) { act?(i); return }; if q.y > 410 && q.x > 270 { act?(6) } }
    override func mouseDragged(with e: NSEvent) { if drag >= 0 { slide(e) } }
    override func mouseUp(with e: NSEvent) { drag = -1 }
}
@MainActor final class Control {
    var win: NSPanel?, mon: Any?, t: Timer?
    func toggle(under b: NSView?, level: NSWindow.Level = .popUpMenu) {
        if win != nil { close(); return }; let z = ControlFace.size, s = b?.window?.screen ?? NSScreen.screens[0], a = b?.window?.frame ?? NSRect(x: s.frame.maxX - 60, y: s.visibleFrame.maxY, width: 24, height: 24)
        let x = min(s.visibleFrame.maxX - z.width - 10, max(s.visibleFrame.minX + 10, a.midX - z.width / 2)), w = NSPanel(contentRect: NSRect(x: x, y: s.visibleFrame.maxY - z.height - 8, width: z.width, height: z.height), styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false), f = ControlFace(frame: NSRect(origin: .zero, size: z)); f.read()
        w.isOpaque = false; w.backgroundColor = .clear; w.hasShadow = true; w.level = level; w.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]; w.hidesOnDeactivate = false; w.isReleasedWhenClosed = false; w.contentView = f; w.orderFrontRegardless(); win = w
        f.act = { [weak self, weak f] i in guard let s = self, let f = f, let app = NSApp.delegate as? App else { return }
            switch i { case 0: Mac.wifi = !f.on[0]; case 1: Mac.mute = !f.on[1]; case 2: Mac.dark = !f.on[2]
            case 3: s.close(); NSWorkspace.shared.open(URL(fileURLWithPath: "/System/Applications/Utilities/Screenshot.app"))
            case 4: s.close(); app.saver.start()
            case 5: s.close(); _ = Mac.lockNow?()
            default: s.close(); app.openMenu() }; if i < 3 { DispatchQueue.main.asyncAfter(deadline: .now() + 0.4) { f.read() } } }
        mon = NSEvent.addGlobalMonitorForEvents(matching: [.leftMouseDown, .rightMouseDown]) { [weak self] _ in MainActor.assumeIsolated { self?.close() } }
        let k = Timer(timeInterval: 1, repeats: true) { [weak f] _ in MainActor.assumeIsolated { if let f = f, f.drag < 0 { f.read() } } }; RunLoop.main.add(k, forMode: .common); t = k      // follows the keyboard's volume and brightness keys
    }
    func close() { t?.invalidate(); t = nil; if let m = mon { NSEvent.removeMonitor(m) }; mon = nil; win?.contentView = nil; win?.close(); win = nil }
}
