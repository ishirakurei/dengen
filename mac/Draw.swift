import AppKit
func rgb(_ h: UInt32, _ a: CGFloat = 1) -> NSColor { NSColor(srgbRed: CGFloat(h >> 16 & 255)/255, green: CGFloat(h >> 8 & 255)/255, blue: CGFloat(h & 255)/255, alpha: a) }
let RED = rgb(0xFF1F2B), AMB = rgb(0xFFA51F), LIME = rgb(0xA3F235), ORANGE = rgb(0xFF7A1A), GHOST = rgb(0xFF1F2B, 0.10), DARK = rgb(0xFF1F2B, 0.22), UNLIT = rgb(0xFF7A1A, 0.20)
let DIG = ["abcdef","bc","abged","abgcd","fgbc","afgcd","afgedc","abc","abcdefg","abcdfg"]
let GLYPHS: [[[CGFloat]]] = { let u = Bundle.main.url(forResource: "glyphs", withExtension: "json")!; return try! JSONDecoder().decode([[[CGFloat]]].self, from: Data(contentsOf: u)) }()
/** The lettering of the watch face and the phone charging screen, drawn as shapes. */
struct Pen {
    let c: CGContext
    func poly(_ ox: CGFloat, _ oy: CGFloat, _ h: CGFloat, _ a: [CGFloat]) {
        for i in stride(from: 0, to: a.count, by: 2) { let q = CGPoint(x: ox + a[i] + 0.085 * (h - a[i+1]), y: oy + a[i+1]); if i == 0 { c.move(to: q) } else { c.addLine(to: q) } }
        c.closePath(); c.fillPath()
    }
    func digit(_ s: String, _ x: CGFloat, _ y: CGFloat, _ w: CGFloat, _ h: CGFloat, _ t: CGFloat, _ g: CGFloat) {
        let k = 0.2 * t, q = h / 2, m = t / 2
        for ch in s { switch ch {
            case "a": poly(x, y, h, [g+k,0, w-g-k,0, w-t-g,t, t+g,t])
            case "d": poly(x, y, h, [g+k,h, w-g-k,h, w-t-g,h-t, t+g,h-t])
            case "f": let a1 = q-m-g, a2 = q-g, a3 = q-g-0.4*t; poly(x, y, h, [0,g+k, t,t+g, t,a1, m,a2, 0,a3])
            case "b": let a1 = q-m-g, a2 = q-g, a3 = q-g-0.4*t; poly(x, y, h, [w,g+k, w-t,t+g, w-t,a1, w-m,a2, w,a3])
            case "e": let a1 = q+m+g, a2 = q+g, a3 = q+g+0.4*t; poly(x, y, h, [0,h-g-k, t,h-t-g, t,a1, m,a2, 0,a3])
            case "c": let a1 = q+m+g, a2 = q+g, a3 = q+g+0.4*t; poly(x, y, h, [w,h-g-k, w-t,h-t-g, w-t,a1, w-m,a2, w,a3])
            default: poly(x, y, h, [m+g,q, t+g,q-m, w-t-g,q-m, w-m-g,q, w-t-g,q+m, t+g,q+m]) } }
    }
    func num(_ n: Int) -> String { DIG[n] }
    func dot(_ x: CGFloat, _ y: CGFloat, _ t: CGFloat) { c.fill(CGRect(x: x, y: y, width: t, height: t)) }
    /** 12:34, centred on cx */
    func clock(_ s: String, _ cx: CGFloat, _ y: CGFloat, _ w: CGFloat, _ h: CGFloat, _ t: CGFloat, _ step: CGFloat, _ col: NSColor, right: Bool = false) {
        let tot = s.reduce(CGFloat(0)) { $0 + ($1 == ":" || $1 == "." ? step * 0.5 : step) } - (step - w) + 0.085 * h
        var x = right ? cx - tot : cx - tot / 2; c.setFillColor(col.cgColor)
        for ch in s {
            if ch == ":" { let m = x + step * 0.25 - (step - w) / 2 - t / 2; dot(m + 0.085*h*0.72, y + h*0.28, t); dot(m + 0.085*h*0.28, y + h*0.72 - t, t); x += step * 0.5 }
            else if ch == "." { dot(x + step*0.25 - (step-w)/2 - t/2, y + h - t, t); x += step * 0.5 }
            else { digit(ch == "-" ? "g" : num(Int(String(ch)) ?? 0), x, y, w, h, t, min(0.7, h * 0.03)); x += step }
        }
    }
    func width(_ s: String, _ h: CGFloat) -> CGFloat { s.reduce(0) { $0 + ($1 == " " ? 0.6 : 1) * 0.76 * h } }
    /** Latin lettering; al: 0 left, 1 centre, 2 right */
    func text(_ s: String, _ px: CGFloat, _ y: CGFloat, _ h: CGFloat, _ col: NSColor, _ al: Int = 0) {
        let k = h / 100, cell = 76 * k; var x = px - width(s, h) * CGFloat(al) / 2; c.setFillColor(col.cgColor)
        for ch in s.unicodeScalars { let v = Int(ch.value)
            if v == 32 { x += cell * 0.6; continue }
            if v >= 48 && v <= 57 { let w = h * 0.6; digit(num(v - 48), x + (cell - w - 0.085*h) / 2, y, w, h, h * 0.143, 0.2) }
            else if v >= 65 && v <= 90 { for a in GLYPHS[v - 65] { for i in stride(from: 0, to: a.count, by: 2) { let q = CGPoint(x: x + a[i]*k, y: y + a[i+1]*k); if i == 0 { c.move(to: q) } else { c.addLine(to: q) } }; c.closePath(); c.fillPath() } }
            x += cell }
    }
    func kanji(_ s: String, _ px: CGFloat, _ base: CGFloat, _ size: CGFloat, _ col: NSColor, _ al: Int = 0) {
        let f = NSFont(name: "ToppanBunkyuMidashiMinchoStdN-ExtraBold", size: size) ?? NSFont(name: "HiraMinProN-W6", size: size)!
        let l = CTLineCreateWithAttributedString(NSAttributedString(string: s, attributes: [.font: f, .foregroundColor: col])), w = CTLineGetTypographicBounds(l, nil, nil, nil)
        c.saveGState(); c.textMatrix = CGAffineTransform(scaleX: 1, y: -1); c.textPosition = CGPoint(x: px - w * CGFloat(al) / 2, y: base); CTLineDraw(l, c); c.restoreGState()
    }
    func blocks(_ x: CGFloat, _ y: CGFloat, _ w: CGFloat, _ h: CGFloat, _ v: Double, _ on: NSColor, blink: Bool? = nil) {     // ten blocks, v 0...1
        let st = (w + 3) / 10, n = min(10, Int(v * 10 + 0.001)); for i in 0..<10 { c.setFillColor((i < n ? on : i == n && blink != nil ? (blink! ? AMB : DARK) : i == n && v * 10 - Double(n) > 0.25 ? on.withAlphaComponent(0.55) : DARK).cgColor); c.fill(CGRect(x: x + CGFloat(i) * st, y: y, width: st - 3, height: h)) }
    }
    func stripes(_ r: CGRect, _ col: NSColor) { c.saveGState(); c.clip(to: r); c.setFillColor(col.cgColor); var x = r.minX - r.height; while x < r.maxX + r.height { c.move(to: CGPoint(x: x, y: r.maxY)); c.addLine(to: CGPoint(x: x + r.height*0.75, y: r.minY)); c.addLine(to: CGPoint(x: x + r.height*0.75 + 9, y: r.minY)); c.addLine(to: CGPoint(x: x + 9, y: r.maxY)); c.closePath(); c.fillPath(); x += 18 }; c.restoreGState() }
    func box(_ r: CGRect, _ col: NSColor, _ w: CGFloat = 1.4) { c.setStrokeColor(col.cgColor); c.setLineWidth(w); c.stroke(r.insetBy(dx: w/2, dy: w/2)) }
}
