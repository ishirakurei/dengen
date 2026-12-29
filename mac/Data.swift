import AppKit
import IOKit
import IOKit.ps
struct Battery { var has = false, pct = 0, exact = 0.0, plugged = false, charging = false, minutes = -1, temp = 0.0, watts = 0.0, cycles = 0 }
/** Reads the Mac's own battery and load figures. Nothing leaves the Mac. */
final class Sensors {
    var bat = Battery(), cpu = 0.0, mem = 0.0, disk = 0.0, down = 0.0, up = 0.0
    private var last: (UInt64, UInt64) = (0, 0), net: (UInt64, UInt64, Double) = (0, 0, 0), lo = UserDefaults.standard.double(forKey: "lo"), hi = UserDefaults.standard.object(forKey: "hi") as? Double ?? .infinity
    private var flow = 0.0; var ready = false, t0 = 0.0, plugAt = 0.0, watch = 0.0; let demo = CommandLine.arguments.firstIndex(of: "--demo").map { CommandLine.arguments[$0 + 1] }      // demo: for test pictures only
    func readBattery() {
        var b = Battery(); let s = IOServiceGetMatchingService(kIOMainPortDefault, IOServiceMatching("AppleSmartBattery")); guard s != 0, demo != "nobattery" else { bat.plugged = true; bat.pct = 100; bat.exact = 100; return }; defer { IOObjectRelease(s) }
        func v(_ k: String) -> Any? { IORegistryEntryCreateCFProperty(s, k as CFString, kCFAllocatorDefault, 0)?.takeRetainedValue() }
        func i(_ k: String) -> Int { (v(k) as? NSNumber).map { Int($0.int64Value) } ?? 0 }
        b.has = true; b.pct = i("CurrentCapacity"); b.plugged = v("ExternalConnected") as? Bool ?? false; b.charging = v("IsCharging") as? Bool ?? false; let vt = i("VirtualTemperature"); b.temp = vt > 0 ? Double(vt) / 100 : Double(i("Temperature")) / 10 - 273.15; b.cycles = i("CycleCount")
        b.watts = abs(Double(i("InstantAmperage")) * Double(i("Voltage")) / 1e6)
        if b.temp > 100 || b.temp < 0 { b.temp = 0 }
        let m = b.charging ? i("AvgTimeToFull") : b.plugged ? 65535 : i("AvgTimeToEmpty"); b.minutes = m > 0 && m < 6000 ? m : -1
        // macOS gives no time just after plugging in and while finishing the last percent: work it out from the charge still missing
        let mA = Double(i("InstantAmperage")); if b.charging && mA > 0 { flow = flow > 0 ? flow * 0.8 + mA * 0.2 : mA } else { flow = 0 }
        if b.charging && b.minutes < 0 { let miss = Double(i("AppleRawMaxCapacity") - i("AppleRawCurrentCapacity")); if flow >= 50 || miss <= 0 { b.minutes = max(1, min(5999, Int((miss / max(50, flow) * 60).rounded(.up)))) } }
        // decimals from the charge counter, the whole number is always the Mac's own
        let q = Double(i("AppleRawCurrentCapacity")), p = Double(b.pct); b.exact = p
        if q > 0 && p > 0 && p < 100 { let a = 100*q/(p+1), z = 100*q/p; if max(lo, a) >= min(hi, z) { lo = a; hi = z } else { lo = max(lo, a); hi = min(hi, z) }; UserDefaults.standard.set(lo, forKey: "lo"); UserDefaults.standard.set(hi, forKey: "hi"); b.exact = min(p + 0.99, max(p, 200*q/(lo+hi))) }
        if demo == "low" { b.plugged = false; b.charging = false; b.pct = 10; b.exact = 10.4; b.minutes = 19 }
        if demo == "charge" { b.plugged = true; b.charging = true; b.minutes = 47 }
        if demo == "replug" { if t0 == 0 { t0 = ProcessInfo.processInfo.systemUptime }; b.plugged = ProcessInfo.processInfo.systemUptime - t0 > 4; b.charging = false }
        if ready && b.plugged && !bat.plugged { plugAt = ProcessInfo.processInfo.systemUptime }; ready = true
        bat = b
    }
    func readLoad() {
        var h = host_cpu_load_info(), n = mach_msg_type_number_t(MemoryLayout<host_cpu_load_info>.size / 4); let host = mach_host_self(); defer { mach_port_deallocate(mach_task_self_, host) }
        _ = withUnsafeMutablePointer(to: &h) { $0.withMemoryRebound(to: integer_t.self, capacity: Int(n)) { host_statistics(host, HOST_CPU_LOAD_INFO, $0, &n) } }
        let t = h.cpu_ticks, busy = UInt64(t.0) + UInt64(t.1) + UInt64(t.3), all = busy + UInt64(t.2); if last.1 > 0 && all > last.1 && busy >= last.0 { cpu = cpu * 0.5 + 0.5 * Double(busy - last.0) / Double(all - last.1) }; last = (busy, all)
        var m = vm_statistics64(), k = mach_msg_type_number_t(MemoryLayout<vm_statistics64>.size / 4)
        _ = withUnsafeMutablePointer(to: &m) { $0.withMemoryRebound(to: integer_t.self, capacity: Int(k)) { host_statistics64(host, HOST_VM_INFO64, $0, &k) } }
        let used = Double(m.internal_page_count) - Double(m.purgeable_count) + Double(m.wire_count) + Double(m.compressor_page_count); mem = min(1, used * Double(vm_kernel_page_size) / Double(ProcessInfo.processInfo.physicalMemory))
        var p: UnsafeMutablePointer<ifaddrs>?, i: UInt64 = 0, o: UInt64 = 0
        if getifaddrs(&p) == 0 { var a = p; while let x = a { if x.pointee.ifa_addr?.pointee.sa_family == UInt8(AF_LINK), let d = x.pointee.ifa_data, String(cString: x.pointee.ifa_name).hasPrefix("en") { let q = d.assumingMemoryBound(to: if_data.self).pointee; i += UInt64(q.ifi_ibytes); o += UInt64(q.ifi_obytes) }; a = x.pointee.ifa_next }; freeifaddrs(p) }
        let now = ProcessInfo.processInfo.systemUptime; if net.2 > 0 && now > net.2 { let e = now - net.2; down = i >= net.0 ? Double(i - net.0) / e / 1e6 : down; up = o >= net.1 ? Double(o - net.1) / e / 1e6 : up }; net = (i, o, now)
    }
    func readDisk() { if let v = try? URL(fileURLWithPath: "/System/Volumes/Data").resourceValues(forKeys: [.volumeTotalCapacityKey, .volumeAvailableCapacityForImportantUsageKey]), let t = v.volumeTotalCapacity, let a = v.volumeAvailableCapacityForImportantUsage, t > 0 { disk = 1 - Double(a) / Double(t) } }
}
