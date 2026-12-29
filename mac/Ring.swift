import AppKit
import IOKit.ps
/** The 72 stripes round the battery. Each is its own small layer, so a step only recolours a few stripes and never redraws the panel. */
final class Ring: NSView {
    private let block = CALayer(); private var bars: [CALayer] = [], tone = [NSColor?](repeating: nil, count: 72), timer: Timer?, start = 0.0
    private(set) var steps = 0
    private let k: CGFloat
    /** drawn 300 wide; other sizes scale with the frame */
    override init(frame f: NSRect) {
        k = f.width / 300; super.init(frame: f); layer = CALayer(); wantsLayer = true; let m = f.width / 2, r: CGFloat = 123.75 * k
        for i in 0..<72 { let a = (CGFloat(i) + 0.5) * .pi / 36, l = CALayer(); l.bounds = CGRect(x: 0, y: 0, width: 5.25 * k, height: 17.5 * k); l.position = CGPoint(x: m + r * sin(a), y: m + r * cos(a)); l.transform = CATransform3DMakeRotation(-a, 0, 0, 1); layer!.addSublayer(l); bars.append(l) }
        block.backgroundColor = AMB.cgColor; block.opacity = 0; layer!.addSublayer(block)      // the bar's next block, flashing in time
    }
    required init?(coder: NSCoder) { fatalError() }
    override func hitTest(_ p: NSPoint) -> NSView? { nil }      // clicks and drags go to the panel
    static let fade = 1.2, pace = 12.0, rest = 4.0              // seconds to dim, stripes a second, seconds of rest
    private var now: Double { ProcessInfo.processInfo.systemUptime }
    /** paints the ring; `run` = charging, so the light-up repeats; `pulse` = on the charger, so the next stripe flashes softly, like the watch */
    func show(_ value: Double, low: Bool, pulse: Bool, run: Bool) {
        let lit = Int(value * 0.72 + 1e-6); if !run { start = 0 } else if start == 0 { start = now + 2 }
        let e = start == 0 ? -1 : now - start, front = (e - Self.fade) * Self.pace
        func ease(_ x: Double) -> Double { let v = min(1, max(0, x)); return v * v * (3 - 2 * v) }
        let flash = 0.5 - 0.5 * cos(now * .pi / 0.75), k = min(9, Int(value / 10 + 0.001))      // 1.5 s, as on the watch
        CATransaction.begin(); CATransaction.setDisableActions(true)
        if pulse { block.frame = CGRect(x: self.k * (10 + 0.625 * (66 + CGFloat(k) * 32.1)), y: self.k * (300 - 10 - 0.625 * 278), width: self.k * 0.625 * 29.1, height: self.k * 8.75) }; block.opacity = pulse ? Float(flash) : 0
        for i in 0..<72 {
            let c: NSColor
            if i < lit { let down = e < 0 ? 0 : ease(e / Self.fade), up = ease((front - Double(i)) / 4), g = 1 - 0.7 * down * (1 - up); let top = low ? RED : ORANGE; c = g > 0.999 ? top : UNLIT.blended(withFraction: g, of: top) ?? top }
            else { c = i == lit && pulse ? UNLIT.blended(withFraction: flash, of: ORANGE) ?? UNLIT : UNLIT }
            if tone[i] != c { tone[i] = c; bars[i].backgroundColor = c.cgColor }
        }
        CATransaction.commit()
        if (run || pulse) && timer == nil { let end = Self.fade + (Double(lit) + 4) / Self.pace; if run && e > end { start = now + Self.rest }; let wait = run && start <= now ? 1 / Self.pace : 1 / 8
            timer = Timer(timeInterval: wait, repeats: false) { [weak self] _ in MainActor.assumeIsolated { guard let s = self else { return }; s.timer = nil; s.steps += 1; s.step?() } }; timer!.tolerance = wait * 0.1; RunLoop.main.add(timer!, forMode: .common) }
    }
    var step: (() -> Void)?
}
