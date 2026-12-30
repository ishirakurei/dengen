using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

/// <summary>Settings are a plain text file next to the app.</summary>
static class Prefs {
    public static readonly string Dir = Place();
    /// <summary>next to the app, so deleting the folder removes everything; in the user's own app data only when that folder can't be written to</summary>
    static string Place() { var a = AppDomain.CurrentDomain.BaseDirectory; try { using (File.Create(Path.Combine(a, "write.tmp"), 1, FileOptions.DeleteOnClose)) return a; } catch (UnauthorizedAccessException) { } catch (IOException) { } var b = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dengen"); Directory.CreateDirectory(b); return b; }
    static readonly string file = Path.Combine(Dir, "settings.txt"); static readonly Dictionary<string, string> d = Load();
    static Dictionary<string, string> Load() { var r = new Dictionary<string, string>(); try { foreach (var l in File.ReadAllLines(file)) { int i = l.IndexOf('='); if (i > 0) r[l.Substring(0, i)] = l.Substring(i + 1); } } catch (IOException) { } return r; }
    public static string Get(string k, string def = "") { string v; lock (d) return d.TryGetValue(k, out v) ? v : def; }
    public static bool On(string k, bool def = true) { return Get(k, def ? "1" : "0") == "1"; }
    public static void Set(string k, string v) { lock (d) { d[k] = v; try { File.WriteAllLines(file, d.Select(x => x.Key + "=" + x.Value).ToArray(), Encoding.UTF8); } catch (Exception e) { Log(e); } } }
    public static void Log(Exception e) { try { var f = Path.Combine(Dir, "errors.txt"); if (File.Exists(f) && new FileInfo(f).Length > 200000) File.Delete(f); File.AppendAllText(f, DateTime.Now + " " + e + Environment.NewLine); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
}

/// <summary>Reads this PC's own figures. Nothing leaves the PC.</summary>
sealed class Sensors {
    public double Cpu, Mem, Disk, Down, Up, Gpu = -1, Ghz; public int Heat = -1, HeatC, CpuC = -1, Procs, Threads, Press; public bool Online = true;
    public List<KeyValuePair<string, double>> Apps = new List<KeyValuePair<string, double>>();

    [DllImport("kernel32")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [StructLayout(LayoutKind.Sequential)] struct MEM { public uint len, load; public ulong total, avail, a, b, c, d, e; }
    [DllImport("kernel32")] static extern bool GlobalMemoryStatusEx(ref MEM m);
    [DllImport("kernel32")] static extern IntPtr CreateMemoryResourceNotification(int type);
    [DllImport("kernel32")] static extern bool QueryMemoryResourceNotification(IntPtr h, out bool state);
    [StructLayout(LayoutKind.Sequential)] struct PERF { public int cb; public IntPtr a, b, c, d, e, f, g, h, i, j; public uint handles, procs, threads; }
    [DllImport("psapi")] static extern bool GetPerformanceInfo(out PERF p, int cb);
    [DllImport("pdh", CharSet = CharSet.Unicode)] static extern int PdhOpenQuery(string s, IntPtr u, out IntPtr q);
    [DllImport("pdh", CharSet = CharSet.Unicode)] static extern int PdhAddEnglishCounter(IntPtr q, string p, IntPtr u, out IntPtr c);
    [DllImport("pdh")] static extern int PdhCollectQueryData(IntPtr q);
    [StructLayout(LayoutKind.Explicit, Size = 16)] struct PDHV { [FieldOffset(0)] public int st; [FieldOffset(8)] public double v; }
    [DllImport("pdh")] static extern int PdhGetFormattedCounterValue(IntPtr c, int f, IntPtr t, out PDHV v);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibrary(string s);
    [DllImport("nvml")] static extern int nvmlInit_v2();
    [DllImport("nvml")] static extern int nvmlDeviceGetCount_v2(out int n);
    [DllImport("nvml")] static extern int nvmlDeviceGetHandleByIndex_v2(int i, out IntPtr h);
    [DllImport("nvml")] static extern int nvmlDeviceGetTemperature(IntPtr h, int s, out int t);
    [DllImport("nvml")] static extern int nvmlDeviceGetTemperatureThreshold(IntPtr h, int s, out int t);
    [StructLayout(LayoutKind.Sequential)] struct UTIL { public int gpu, mem; }
    [DllImport("nvml")] static extern int nvmlDeviceGetUtilizationRates(IntPtr h, out UTIL u);

    long lastIdle, lastAll; readonly IntPtr low = CreateMemoryResourceNotification(0); IntPtr query, perf; readonly double baseMhz; bool once; readonly List<IntPtr> cards = new List<IntPtr>(); readonly List<int> slow = new List<int>();
    readonly Stopwatch sw = Stopwatch.StartNew(); long inB = -1, outB; double netAt; NetworkInterface[] nets; double netsAt = -99; object nlm;
    public string Demo; public static bool Sample;      // Demo: made-up states for tests; Sample: made-up apps and weather for public pictures
    // the battery; a PC without one shows its processor load in the ring instead
    public bool HasBat, Plugged = true, Charging; public double Bat, Watts; public int Minutes = -1; public bool LowBat { get { return HasBat && !Plugged && Bat <= 20; } }
    [StructLayout(LayoutKind.Sequential)] struct BATT { public byte ac, present, charging, discharging, a, b, c, tag; public uint max, left; public int rate; public uint secs, d, e; }
    [DllImport("powrprof")] static extern int CallNtPowerInformation(int l, IntPtr a, int b, out BATT o, int n);
    public void Power() { BATT b; bool ok = CallNtPowerInformation(5, IntPtr.Zero, 0, out b, Marshal.SizeOf(typeof(BATT))) == 0 && b.present != 0 && b.max > 0 && b.max != uint.MaxValue;
        if (Demo == "low" || Demo == "charge" || Demo == "battery") { b = new BATT { ac = (byte)(Demo == "charge" ? 1 : 0), charging = (byte)(Demo == "charge" ? 1 : 0), max = 50000, left = Demo == "low" ? 5200u : 33670u, rate = Demo == "charge" ? 38500 : -9200, secs = Demo == "low" ? 1140u : 12300u }; ok = true; }
        HasBat = ok; if (!ok) return; Plugged = b.ac != 0; Charging = b.charging != 0; Bat = Math.Min(100, 100.0 * b.left / b.max); Watts = b.rate == int.MinValue ? 0 : Math.Abs((double)b.rate) / 1000;
        Minutes = Charging ? (b.rate > 0 && b.max > b.left ? (int)Math.Ceiling(60.0 * (b.max - b.left) / b.rate) : -1) : !Plugged && b.secs != uint.MaxValue && b.secs > 0 ? (int)(b.secs / 60) : -1; }

    public Sensors() {
        using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0")) baseMhz = k == null ? 0 : Convert.ToDouble(k.GetValue("~MHz", 0));
        if (PdhOpenQuery(null, IntPtr.Zero, out query) == 0 && PdhAddEnglishCounter(query, @"\Processor Information(_Total)\% Processor Performance", IntPtr.Zero, out perf) == 0) PdhCollectQueryData(query); else query = IntPtr.Zero;
        try { int n; if (File.Exists(Path.Combine(Environment.SystemDirectory, "nvml.dll")) && nvmlInit_v2() == 0 && nvmlDeviceGetCount_v2(out n) == 0) for (int i = 0; i < n; i++) { IntPtr h; if (nvmlDeviceGetHandleByIndex_v2(i, out h) == 0) { int t; cards.Add(h); slow.Add(nvmlDeviceGetTemperatureThreshold(h, 1, out t) == 0 && t > 60 ? t : 95); } } } catch (DllNotFoundException) { } catch (EntryPointNotFoundException) { }
        try { nlm = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B"))); } catch (COMException) { }
        NetworkChange.NetworkAddressChanged += delegate { netsAt = -99; };
    }
    public void Load() {
        long i, k, u; if (GetSystemTimes(out i, out k, out u)) { long all = k + u; if (lastAll > 0 && all > lastAll) { double v = Math.Min(1, Math.Max(0, 1 - (double)(i - lastIdle) / (all - lastAll))); Cpu = once ? Cpu * 0.5 + v * 0.5 : v; once = true; } lastIdle = i; lastAll = all; }
        PERF p; if (GetPerformanceInfo(out p, Marshal.SizeOf(typeof(PERF)))) { Procs = (int)p.procs; Threads = (int)p.threads; }
        if (Demo == "high") Cpu = 0.8734;
    }
    public void Slow() {
        PDHV v; if (query != IntPtr.Zero && PdhCollectQueryData(query) == 0 && PdhGetFormattedCounterValue(perf, 0x200, IntPtr.Zero, out v) == 0 && v.st <= 1) Ghz = v.v / 100 * baseMhz / 1000;
        var m = new MEM { len = 64 }; if (GlobalMemoryStatusEx(ref m)) Mem = 1 - (double)m.avail / m.total;
        int g = -1; foreach (var h in cards) { UTIL u; if (nvmlDeviceGetUtilizationRates(h, out u) == 0) g = Math.Max(g, u.gpu); } Gpu = g < 0 ? -1 : g / 100.0;
        CpuC = CpuTemp(); Net();
    }
    /// <summary>the processor's own sensor, as shared by MSI Afterburner when it is running; -1 when there is no current reading. Never an estimate.</summary>
    static int CpuTemp() {
        try { using (var m = System.IO.MemoryMappedFiles.MemoryMappedFile.OpenExisting("MAHMSharedMemory", System.IO.MemoryMappedFiles.MemoryMappedFileRights.Read)) using (var v = m.CreateViewAccessor(0, 0, System.IO.MemoryMappedFiles.MemoryMappedFileAccess.Read)) {
            if (v.ReadUInt32(0) != 0x4D41484D || Math.Abs((DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds - v.ReadUInt32(20)) > 15) return -1; long head = v.ReadUInt32(8), n = v.ReadUInt32(12), size = v.ReadUInt32(16); if (size < 1324 || head + n * size > v.Capacity) return -1;
            for (long i = 0; i < n; i++) { long o = head + i * size; if (v.ReadUInt32(o + 1320) == 0x80 && v.ReadUInt32(o + 1316) == 0xFFFFFFFF) { float t = v.ReadSingle(o + 1300); return t > 0 && t < 125 ? (int)(t + 0.5f) : -1; } } } }
        catch (IOException) { } catch (UnauthorizedAccessException) { } return -1; }
    void Net() {
        double now = sw.Elapsed.TotalSeconds; try {
            if (now - netsAt > 60) { nets = NetworkInterface.GetAllNetworkInterfaces().Where(x => x.OperationalStatus == OperationalStatus.Up && x.NetworkInterfaceType != NetworkInterfaceType.Loopback && x.GetIPProperties().GatewayAddresses.Count > 0).ToArray(); netsAt = now; inB = -1; }
            long a = 0, b = 0; foreach (var x in nets) { var s = x.GetIPStatistics(); a += s.BytesReceived; b += s.BytesSent; }
            if (inB >= 0 && now > netAt && a >= inB && b >= outB) { Down = (a - inB) / (now - netAt) / 1e6; Up = (b - outB) / (now - netAt) / 1e6; } inB = a; outB = b; netAt = now;
        } catch (NetworkInformationException) { netsAt = -99; Down = Up = 0; }
    }
    public void Storage() { try { var d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)); Disk = 1 - (double)d.TotalFreeSpace / d.TotalSize; } catch (IOException) { } }
    /// <summary>heat is the worse of the processor and the graphics cards, each against its own limits</summary>
    public void Health() { Power();
        int hot = -1, c = 0; for (int i = 0; i < cards.Count; i++) { int t; if (nvmlDeviceGetTemperature(cards[i], 0, out t) != 0) continue; c = Math.Max(c, t); hot = Math.Max(hot, t >= slow[i] ? 3 : t >= 85 ? 2 : t >= 75 ? 1 : 0); } if (CpuC >= 0) hot = Math.Max(hot, CpuC >= 100 ? 3 : CpuC >= 90 ? 2 : CpuC >= 80 ? 1 : 0); Heat = hot; HeatC = c;
        bool l; Press = QueryMemoryResourceNotification(low, out l) && l ? 2 : Mem >= 0.8 ? 1 : 0;
        try { if (nlm != null) Online = (bool)((dynamic)nlm).IsConnectedToInternet; } catch (COMException) { Online = NetworkInterface.GetIsNetworkAvailable(); }
        if (Demo == "heat") Heat = 2; if (Demo == "two") { Press = 2; Online = false; }
    }

    [DllImport("ntdll")] static extern int NtQuerySystemInformation(int c, IntPtr b, int n, out int need);
    [DllImport("kernel32")] static extern IntPtr OpenProcess(int a, bool i, int p); [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int f, StringBuilder s, ref int n);
    IntPtr buf; int size; Dictionary<long, long> was = new Dictionary<long, long>(); double wasAt; readonly Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string, string> known = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "svchost.exe", "Windows services" }, { "dwm.exe", "Window manager" }, { "explorer.exe", "File Explorer" }, { "System", "Windows kernel" }, { "Registry", "Windows registry" }, { "Memory Compression", "Memory compression" }, { "MsMpEng.exe", "Defender" }, { "audiodg.exe", "Windows audio" }, { "csrss.exe", "Windows session" }, { "SearchIndexer.exe", "Windows search" }, { "SearchHost.exe", "Windows search" } };
    /// <summary>processor time per app since the last look, all its processes together; 1 = one core fully busy</summary>
    public void ReadApps() { if (Sample) { Apps = new List<KeyValuePair<string, double>> { new KeyValuePair<string, double>("Browser", 0.24), new KeyValuePair<string, double>("Music", 0.11), new KeyValuePair<string, double>("Mail", 0.06), new KeyValuePair<string, double>("Notes", 0.02) }; return; }
        int need; if (buf == IntPtr.Zero) { size = 1 << 20; buf = Marshal.AllocHGlobal(size); }
        int st; while ((st = NtQuerySystemInformation(5, buf, size, out need)) == unchecked((int)0xC0000004) && size < 1 << 26) { Marshal.FreeHGlobal(buf); size = need + (1 << 18); buf = Marshal.AllocHGlobal(size); } if (st != 0) return;
        double now = sw.Elapsed.TotalSeconds; var cur = new Dictionary<long, long>(); var sum = new Dictionary<string, double>(); long at = buf.ToInt64();
        while (true) { var p = new IntPtr(at); int next = Marshal.ReadInt32(p), pid = Marshal.ReadInt32(p, 80); long t = Marshal.ReadInt64(p, 40) + Marshal.ReadInt64(p, 48), key = Marshal.ReadInt64(p, 32) ^ ((long)pid << 44), o;
            if (pid != 0) { cur[key] = t; if (was.TryGetValue(key, out o) && t > o && wasAt > 0) { double v = (t - o) / 1e7 / (now - wasAt); if (v > 0.001) { int len = Marshal.ReadInt16(p, 56); string n = Name(len > 0 ? Marshal.PtrToStringUni(Marshal.ReadIntPtr(p, 64), len / 2) : "", pid); double q; sum.TryGetValue(n, out q); sum[n] = q + v; } } }
            if (next == 0) break; at += next; }
        if (wasAt > 0) Apps = sum.Where(x => x.Key != "").OrderByDescending(x => x.Value).Take(4).ToList(); was = cur; wasAt = now;
    }
    string Name(string exe, int pid) { string s; if (exe == "") return ""; if (known.TryGetValue(exe, out s) || names.TryGetValue(exe, out s)) return s; s = exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? exe.Substring(0, exe.Length - 4) : exe;
        var h = OpenProcess(0x1000, false, pid); if (h != IntPtr.Zero) { try { var b = new StringBuilder(1024); int n = 1024; if (QueryFullProcessImageName(h, 0, b, ref n)) { var d = FileVersionInfo.GetVersionInfo(b.ToString()).FileDescription; if (!string.IsNullOrWhiteSpace(d) && d.Trim().Length <= 24) s = d.Trim(); } } catch (IOException) { } finally { CloseHandle(h); } }
        return names[exe] = s; }
}

/// <summary>Only the weather goes online (open-meteo.com, with the city's position and nothing else), and only after a city is chosen.</summary>
sealed class Weather {
    public sealed class Day { public DateTime D; public double Hi, Lo; public int Code; }
    public sealed class Sky { public double T; public int Code; public List<Day> Days = new List<Day>(); public DateTime At; }
    public sealed class City { public string Name; public double Lat, Lon; }
    static readonly CultureInfo INV = CultureInfo.InvariantCulture; volatile Sky sky; DateTime next = DateTime.MinValue; volatile bool busy; readonly string cache = Path.Combine(Prefs.Dir, "weather.json");
    public Weather() { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; try { if (HasCity && File.Exists(cache)) sky = Parse(File.ReadAllText(cache), File.GetLastWriteTimeUtc(cache)); } catch (Exception e) { Prefs.Log(e); } }
    public bool HasCity { get { return Sensors.Sample || Prefs.Get("city") != ""; } }
    public string CityName { get { return Prefs.Get("city").Split('|')[0]; } }
    public void Choose(City c) { Prefs.Set("city", c.Name.Replace('|', ' ') + "|" + c.Lat.ToString("0.00", INV) + "|" + c.Lon.ToString("0.00", INV)); sky = null; next = DateTime.MinValue; Tick(true); }
    public void Clear() { Prefs.Set("city", ""); sky = null; try { File.Delete(cache); } catch (IOException e) { Prefs.Log(e); } }
    static string Get(string u) { var q = (HttpWebRequest)WebRequest.Create(u); q.Timeout = 15000; q.UserAgent = "desktop-clock"; using (var r = q.GetResponse()) using (var s = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) return s.ReadToEnd(); }
    static double D(object o) { return Convert.ToDouble(o, INV); }
    static Sky Parse(string j, DateTime at) { var d = (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(j); var k = (Dictionary<string, object>)d["current"]; var y = (Dictionary<string, object>)d["daily"]; object[] t = (object[])y["time"], hi = (object[])y["temperature_2m_max"], lo = (object[])y["temperature_2m_min"], c = (object[])y["weather_code"];
        var s = new Sky { T = D(k["temperature_2m"]), Code = (int)D(k["weather_code"]), At = at }; for (int i = 0; i < t.Length; i++) s.Days.Add(new Day { D = DateTime.ParseExact((string)t[i], "yyyy-MM-dd", INV), Hi = D(hi[i]), Lo = D(lo[i]), Code = (int)D(c[i]) }); return s; }
    /// <summary>every 30 minutes while the desktop is showing; 5 minutes after a failed try</summary>
    public void Tick(bool online) { if (Sensors.Sample || !HasCity || busy || !online || DateTime.UtcNow < next) return; busy = true; next = DateTime.UtcNow.AddMinutes(5); var c = Prefs.Get("city"); var p = c.Split('|');
        ThreadPool.QueueUserWorkItem(delegate { try { var j = Get("https://api.open-meteo.com/v1/forecast?latitude=" + p[1] + "&longitude=" + p[2] + "&current=temperature_2m,weather_code&daily=weather_code,temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=5"); var s = Parse(j, DateTime.UtcNow); if (Prefs.Get("city") == c) { sky = s; File.WriteAllText(cache, j); next = DateTime.UtcNow.AddMinutes(30); } } catch (Exception e) { if (!(e is WebException)) Prefs.Log(e); } finally { busy = false; } }); }
    public static List<City> Find(string s) { var r = new List<City>(); var d = (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(Get("https://geocoding-api.open-meteo.com/v1/search?name=" + Uri.EscapeDataString(s) + "&count=8&language=" + (s.All(c => c < 128) ? "en" : "zh"))); object l; if (!d.TryGetValue("results", out l)) return r;
        foreach (Dictionary<string, object> x in (object[])l) { object a; r.Add(new City { Name = string.Join(", ", new[] { "name", "admin1", "country" }.Select(k => x.TryGetValue(k, out a) ? a as string : null).Where(v => !string.IsNullOrEmpty(v)).ToArray()), Lat = D(x["latitude"]), Lon = D(x["longitude"]) }); } return r; }
    /// <summary>old readings are not shown as if they were current</summary>
    static readonly double[][] made = { new double[] { 21, 12 }, new double[] { 22, 13 }, new double[] { 19, 11 }, new double[] { 17, 10 }, new double[] { 20, 12 } };
    public Sky Fresh { get { if (Sensors.Sample) return new Sky { T = 18, Code = 2, At = DateTime.Today, Days = made.Select((d, i) => new Day { D = DateTime.Today.AddDays(i), Hi = d[0], Lo = d[1], Code = 2 }).ToList() }; var s = sky; return s != null && (DateTime.UtcNow - s.At).TotalHours < 6 ? s : null; } }
    public static string Say(int c) { return c == 0 ? "快晴" : c == 1 ? "晴" : c == 2 ? "晴時々曇" : c == 3 ? "曇" : c == 45 || c == 48 ? "霧" : c >= 51 && c <= 57 ? "霧雨" : c == 65 ? "大雨" : c >= 61 && c <= 64 ? "雨" : c == 66 || c == 67 ? "氷雨" : c == 75 ? "大雪" : c >= 71 && c <= 77 ? "雪" : c >= 80 && c <= 82 ? "俄雨" : c == 85 || c == 86 ? "俄雪" : c >= 95 ? "雷雨" : "不明"; }
}
