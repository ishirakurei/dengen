import AppKit
import Network
/** What the right side shows. Everything is read on this Mac; only the weather goes online (open-meteo.com, with the city's position and nothing else). */
@MainActor final class Watch {
    var heat = 0, press = 0, online = true, apps: [(String, Double)] = [], w: Sky?, wAt = 0.0
    struct Sky: Codable { var t: Double, code: Int, days: [Day], at: Double }; struct Day: Codable { var d: String, hi: Double, lo: Double, code: Int }
    struct City: Codable { var name: String, lat: Double, lon: Double }
    var city: City? { get { DEF.data(forKey: "city").flatMap { try? JSONDecoder().decode(City.self, from: $0) } } set { DEF.set(try? JSONEncoder().encode(newValue), forKey: "city"); w = nil; DEF.removeObject(forKey: "sky"); wAt = 0; weather() } }
    let demo = CommandLine.arguments.firstIndex(of: "--check").map { CommandLine.arguments[$0 + 1] }, sample = CommandLine.arguments.contains("--sample"), net = NWPathMonitor()      // sample: made-up apps and weather for pictures
    private var was: [pid_t: UInt64] = [:], wasAt = 0.0, names: [pid_t: String] = [:], tb = mach_timebase_info_data_t()
    init() { mach_timebase_info(&tb); if let d = DEF.data(forKey: "sky") { w = try? JSONDecoder().decode(Sky.self, from: d) }
        net.pathUpdateHandler = { p in MainActor.assumeIsolated { let n = p.status == .satisfied; if n && !R.online { R.wAt = 0 }; R.online = n } }; net.start(queue: .main) }
    func health() { switch ProcessInfo.processInfo.thermalState { case .nominal: heat = 0; case .fair: heat = 1; case .serious: heat = 2; default: heat = 3 }
        var v = Int32(1), z = 4; sysctlbyname("kern.memorystatus_vm_pressure_level", &v, &z, nil, 0); press = v >= 4 ? 2 : v >= 2 ? 1 : 0; if demo == "heat" { heat = 2 }; if demo == "two" { press = 2; online = false } }
    typealias Resp = @convention(c) (pid_t) -> pid_t; static let resp = dlsym(UnsafeMutableRawPointer(bitPattern: -2), "responsibility_get_pid_responsible_for_pid").map { unsafeBitCast($0, to: Resp.self) }
    /** processor time per app since the last look, helpers counted with the app they belong to; 1 = one core fully busy, as in Activity Monitor */
    func readApps() {
        if sample { apps = [("Safari", 0.24), ("Music", 0.11), ("Mail", 0.06), ("Notes", 0.02)]; return }
        var ids = [pid_t](repeating: 0, count: 4096); let n = Int(proc_listallpids(&ids, Int32(ids.count * 4))), now = ProcessInfo.processInfo.systemUptime; var cur: [pid_t: UInt64] = [:], sum: [String: Double] = [:]
        for p in ids.prefix(max(0, n)) where p > 0 { var r = rusage_info_v0(); let ok = withUnsafeMutablePointer(to: &r) { $0.withMemoryRebound(to: rusage_info_t?.self, capacity: 1) { proc_pid_rusage(p, RUSAGE_INFO_V0, $0) } }; guard ok == 0 else { continue }; let t = r.ri_user_time + r.ri_system_time; cur[p] = t
            if let o = was[p], t > o, now > wasAt { let v = Double(t - o) * Double(tb.numer) / Double(tb.denom) / 1e9 / (now - wasAt); if v > 0.001 { sum[name(p), default: 0] += v } } }
        names = names.filter { cur[$0.key] != nil }; if wasAt > 0 { apps = sum.filter { !$0.key.isEmpty }.sorted { $0.value > $1.value }.prefix(4).map { ($0.key, $0.value) } }; was = cur; wasAt = now
    }
    private func name(_ p: pid_t) -> String { if let s = names[p] { return s }; let o = Self.resp?(p) ?? p; var s = ""
        for q in [o, p] where q > 0 { if let a = NSRunningApplication(processIdentifier: q), let l = a.localizedName, a.bundleURL != nil { s = String(String.UnicodeScalarView(l.unicodeScalars.filter { $0.properties.generalCategory != .format })); break } }
        if s.isEmpty { var b = [CChar](repeating: 0, count: 256); if proc_name(o > 0 ? o : p, &b, 256) > 0 { s = String(cString: b) } }; if s.lowercased().filter(\.isLetter) == "deleted" { s = "" }; names[p] = s; return s }
    func get(_ u: URL) async throws -> [String: Any] { var q = URLRequest(url: u, timeoutInterval: 15); q.setValue("desktop-clock", forHTTPHeaderField: "User-Agent"); let (d, r) = try await URLSession.shared.data(for: q); guard (r as? HTTPURLResponse)?.statusCode == 200, let j = try JSONSerialization.jsonObject(with: d) as? [String: Any] else { throw URLError(.badServerResponse) }; return j }
    /** every 30 minutes while the desktop is showing; 5 minutes after a failed try */
    func weather() { let now = ProcessInfo.processInfo.systemUptime; guard let c = city, online, wAt == 0 || now > wAt else { return }; wAt = now + 300
        let u = URL(string: String(format: "https://api.open-meteo.com/v1/forecast?latitude=%.2f&longitude=%.2f&current=temperature_2m,weather_code&daily=weather_code,temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=5", locale: Locale(identifier: "en_US_POSIX"), c.lat, c.lon))!
        Task { @MainActor in guard let j = try? await get(u), let k = j["current"] as? [String: Any], let d = j["daily"] as? [String: Any], let t = k["temperature_2m"] as? Double, let g = k["weather_code"] as? Int, let ds = d["time"] as? [String], let hi = d["temperature_2m_max"] as? [Double], let lo = d["temperature_2m_min"] as? [Double], let cs = d["weather_code"] as? [Int], ds.count >= 5, hi.count == ds.count, lo.count == ds.count, cs.count == ds.count else { return }
            w = Sky(t: t, code: g, days: ds.indices.map { Day(d: ds[$0], hi: hi[$0], lo: lo[$0], code: cs[$0]) }, at: Date().timeIntervalSince1970); DEF.set(try? JSONEncoder().encode(w), forKey: "sky"); wAt = ProcessInfo.processInfo.systemUptime + 1800 } }
    func find(_ s: String) async -> [City] { var q = URLComponents(string: "https://geocoding-api.open-meteo.com/v1/search")!; q.queryItems = [URLQueryItem(name: "name", value: s), URLQueryItem(name: "count", value: "8"), URLQueryItem(name: "language", value: s.allSatisfy { $0.isASCII } ? "en" : "zh")]
        guard let j = try? await get(q.url!), let r = j["results"] as? [[String: Any]] else { return [] }; return r.compactMap { x in guard let n = x["name"] as? String, let a = x["latitude"] as? Double, let o = x["longitude"] as? Double else { return nil }; return City(name: [n, x["admin1"] as? String, x["country"] as? String].compactMap { $0 }.joined(separator: ", "), lat: a, lon: o) } }
    /** old readings are not shown as if they were current */
    var fresh: Sky? { if sample { let f = DateFormatter(); f.dateFormat = "yyyy-MM-dd"; f.locale = Locale(identifier: "en_US_POSIX"); return Sky(t: 18, code: 2, days: [(21, 12), (22, 13), (19, 11), (17, 10), (20, 12)].enumerated().map { Day(d: f.string(from: Date(timeIntervalSinceNow: Double($0) * 86400)), hi: $1.0, lo: $1.1, code: 2) }, at: 0) }; guard let s = w, Date().timeIntervalSince1970 - s.at < 6 * 3600 else { return nil }; return s }
    static func say(_ c: Int) -> String { switch c { case 0: "快晴"; case 1: "晴"; case 2: "晴時々曇"; case 3: "曇"; case 45, 48: "霧"; case 51...57: "霧雨"; case 65: "大雨"; case 61...64: "雨"; case 66, 67: "氷雨"; case 75: "大雪"; case 71...77: "雪"; case 80...82: "俄雨"; case 85, 86: "俄雪"; case 95...99: "雷雨"; default: "不明" } }
}
extension Pen {
    /** lettering that may hold a minus or a slash, which the segment font lacks */
    func temps(_ s: String, _ x: CGFloat, _ y: CGFloat, _ h: CGFloat, _ col: NSColor, right: Bool = false) { func w(_ ch: Character) -> CGFloat { ch == "-" ? h * 0.6 : ch == "/" ? h * 0.62 : width(String(ch), h) }
        var q = right ? x - s.reduce(0) { $0 + w($1) } : x; for ch in s { if ch == "-" { c.setFillColor(col.cgColor); c.fill(CGRect(x: q, y: y + h * 0.44, width: h * 0.42, height: h * 0.13)) } else if ch == "/" { c.setStrokeColor(col.withAlphaComponent(0.7).cgColor); c.setLineWidth(1); c.move(to: CGPoint(x: q, y: y + h)); c.addLine(to: CGPoint(x: q + h * 0.4, y: y)); c.strokePath() } else { text(String(ch), q, y, h, col) }; q += w(ch) } }
    func rule(_ y: CGFloat, _ col: NSColor) { c.setFillColor(col.withAlphaComponent(0.8).cgColor); c.fill(CGRect(x: 20, y: y, width: 260, height: 1.2)) }
}
/** changes dissolve instead of jumping */
class SoftFace: Face { var soft: String { "" }; private var old: String?
    override func refresh() { let s = soft; if let o = old, o != s { wantsLayer = true; let t = CATransition(); t.type = .fade; t.duration = 0.8; layer?.add(t, forKey: "soft") }; old = s; super.refresh() } }
/** Three things the left side doesn't show: heat, memory strain, connection. */
final class CheckFace: SoftFace {
    var bad: [Bool] { [R.heat >= 2, R.press == 2, !R.online] }
    override var key: String { "\(R.heat) \(R.press) \(R.online)" }; override var soft: String { key }
    override func paint(_ p: Pen) { let c = p.c, no = bad, n = no.filter { $0 }.count
        p.kanji("状態監視", 20, 32, 15, RED); p.text("MONITOR", 280, 20, 11, AMB, 2)
        for (i, u) in [("HEAT", 150, 104), ("MEMORY", 98.5, 193), ("NETWORK", 201.5, 193)].enumerated() as EnumeratedSequence<[(String, CGFloat, CGFloat)]> { let q = CGMutablePath(); q.addLines(between: (0..<6).map { CGPoint(x: u.1 + 55 * sin(CGFloat($0) * .pi / 3), y: u.2 - 55 * cos(CGFloat($0) * .pi / 3)) }); q.closeSubpath()
            c.setFillColor(no[i] ? RED.cgColor : rgb(0x0C1206).cgColor); c.addPath(q); c.fillPath(); c.setStrokeColor((no[i] ? RED : LIME).cgColor); c.setLineWidth(1.8); c.addPath(q); c.strokePath()
            let k = no[i] ? NSColor.black : LIME; p.kanji(no[i] ? "警告" : "正常", u.1, u.2 + 7, 30, k, 1); p.text(u.0, u.1, u.2 + 18, 9, k, 1) }
        for (i, r) in [("熱量", "HEAT", ["NORMAL", "WARM", "HOT", "CRITICAL"][R.heat]), ("記憶", "MEMORY", ["NORMAL", "BUSY", "HIGH"][R.press]), ("通信", "NETWORK", R.online ? "ONLINE" : "OFFLINE")].enumerated() { let y = 262 + CGFloat(i) * 21, k = no[i] ? RED : AMB; p.kanji(r.0, 20, y + 11, 13, k); p.text(r.1, 54, y + 1.5, 9.5, k); p.text(r.2, 280, y, 12, k, 2) }
        let k = n == 0 ? LIME : RED; p.box(CGRect(x: 20, y: 332, width: 260, height: 32), k, 1.2); p.kanji("判定", 31, 354, 15, k); p.text(n == 0 ? "ALL CLEAR" : n == 1 ? "1 WARNING" : "\(n) WARNINGS", 70, 343.5, 9.5, k); p.kanji(n == 0 ? "良好" : n == 1 ? "注意" : "危険", 270, 355, 19, k, 2) }
}
final class SkyFace: SoftFace {
    override var key: String { guard let s = R.fresh else { return R.city == nil ? "none" : "wait" }; return "\(s.at) \(Calendar.current.component(.day, from: Date()))" }; override var soft: String { key }
    override func paint(_ p: Pen) { p.kanji("気象情報", 20, 32, 15, RED); p.text("WEATHER", 280, 20, 11, AMB, 2); let c = p.c; func r(_ v: Double) -> Int { Int(v.rounded()) }
        guard let s = R.fresh, let d = s.days.first else { p.clock("--", 52, 50, 28, 50, 6, 36, AMB); p.text(R.city == nil ? "SET CITY" : "NO DATA", 280, 62, 14, AMB, 2); p.rule(114, LIME); return }
        let t = "\(r(s.t))", w = CGFloat(t.count) * 36 - 8 + 4; p.clock(t, 20 + w / 2, 50, 28, 50, 6, 36, AMB); c.setStrokeColor(AMB.cgColor); c.setLineWidth(2); c.strokeEllipse(in: CGRect(x: 28 + w, y: 52, width: 8, height: 8)); p.text("C", 39 + w, 60, 17, AMB)
        p.kanji(Watch.say(s.code), 280, 68, 20, AMB, 2); p.temps("HI \(r(d.hi))  LO \(r(d.lo))", 280, 84, 11, LIME, right: true); p.rule(114, LIME)
        let f = DateFormatter(); f.dateFormat = "yyyy-MM-dd"; f.locale = Locale(identifier: "en_US_POSIX")
        for (i, x) in s.days.dropFirst().prefix(4).enumerated() { let q = 20 + CGFloat(i) * 67.5, n = f.date(from: x.d).map { Calendar.current.component(.weekday, from: $0) - 1 } ?? 0; p.kanji(["日", "月", "火", "水", "木", "金", "土"][n], q, 138, 14, n == 0 ? RED : AMB); p.temps("\(r(x.hi))/\(r(x.lo))", q + 17, 128, 9, AMB) } }
}
/** since the last restart, sleep included */
final class UpFace: Face {
    static let boot: Double = { var t = timeval(), z = MemoryLayout<timeval>.size; sysctlbyname("kern.boottime", &t, &z, nil, 0); return Double(t.tv_sec) }()
    var s: Int { max(0, Int(Date().timeIntervalSince1970 - Self.boot)) }; override var key: String { "\(s)" }
    override func paint(_ p: Pen) { let s = s, d = "\(s / 86400)"; p.kanji("連続稼働", 20, 32, 15, RED); p.text("UPTIME", 280, 20, 11, AMB, 2); let w = CGFloat(d.count) * 28 - 6 + 3; p.clock(d, 20 + w / 2 - (d.first == "1" ? 6 : 0), 46, 22, 38, 4.8, 28, AMB); p.kanji("日", 28 + w - (d.first == "1" ? 6 : 0), 82, 20, AMB)
        p.clock(String(format: "%02d:%02d:%02d", s / 3600 % 24, s / 60 % 60, s % 60), 280, 57, 15.5, 27, 3.4, 20.5, LIME, right: true) }
}
final class AppsFace: SoftFace {
    override var key: String { R.apps.map { "\($0.0)\(Int($0.1 * 100 + 0.5))" }.joined() }; override var soft: String { key }
    override func paint(_ p: Pen) { p.kanji("稼働中", 20, 32, 15, RED); p.text("ACTIVE APPS", 280, 20, 11, AMB, 2)
        for (i, e) in R.apps.enumerated() { let y = 48 + CGFloat(i) * 29, u = e.0.uppercased(); if u.unicodeScalars.allSatisfy({ $0.value < 128 }) { p.text(String(String.UnicodeScalarView(u.unicodeScalars.map { ($0.value >= 65 && $0.value <= 90) || ($0.value >= 48 && $0.value <= 57) ? $0 : " " })).prefix(22).description, 20, y, 11, AMB) } else { p.kanji(String(e.0.prefix(12)), 20, y + 11, 14, AMB) }
            p.text("\(Int(e.1 * 100 + 0.5))", 280, y, 11, AMB, 2); p.blocks(20, y + 15, 260, 6, min(1, e.1), ORANGE) } }
}
