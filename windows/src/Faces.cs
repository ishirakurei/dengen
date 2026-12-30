using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;

/// <summary>One panel's drawing, in a space 300 units wide. Drawn only when Key changes; when Soft changes the panel dissolves.</summary>
abstract class Face {
    protected static Sensors S { get { return App.S; } } protected static Weather W { get { return App.W; } }
    public readonly int H; protected Face(int h) { H = h; }
    public abstract string Key { get; } public virtual string Soft { get { return ""; } }
    public abstract void Paint(Pen2 p);
    protected static int Pct(double v) { return (int)(v * 100 + 0.5); }
    protected static void Head(Pen2 p, string k, string e) { p.Kanji(k, 20, 32, 15, C.RED); p.Text(e, 280, 20, 11, C.AMB, 2); }
}
sealed class ClockFace : Face {
    public ClockFace() : base(168) { }
    public static bool H24 { get { return CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains("H"); } }
    public static int Hour(DateTime t) { return H24 ? t.Hour : t.Hour % 12 == 0 ? 12 : t.Hour % 12; }
    public static string Date(DateTime t) { return t.ToString("ddd d MMM", CultureInfo.InvariantCulture).ToUpperInvariant(); }
    public override string Key { get { return DateTime.Now.ToString("yyyyMMddHHmmss"); } }
    public override void Paint(Pen2 p) { var t = DateTime.Now; int h = Hour(t); Head(p, "現在時刻", "LOCAL TIME");
        p.Clock(h.ToString("00") + ":" + t.Minute.ToString("00"), h / 10 == 1 ? 136 : 150, 48, 42, 72, 8.8, 55, C.AMB);
        p.Text(Date(t), 20, 136, 14, C.LIME); p.Clock(t.Second.ToString("00"), 280, 134, 10.5, 18, 2.4, 14, C.LIME, true); }
}
/// <summary>The ring: the battery on a laptop, how hard the processor is working on a PC without one.</summary>
sealed class RingFace : Face {
    public RingFace() : base(418) { }
    static readonly CultureInfo INV = CultureInfo.InvariantCulture;
    public static double Shown, From, To; public static bool Hot { get { return high; } } static DateTime since; static bool high;      // eases from one reading to the next
    public static void Aim() { From = Shown; To = S.HasBat ? S.Bat : S.Cpu * 100; since = DateTime.UtcNow; high = S.HasBat ? S.LowBat : To >= (high ? 75 : 80); }
    public static bool Move() { double x = Math.Min(1, (DateTime.UtcNow - since).TotalSeconds / 0.9), v = From + (To - From) * x * x * (3 - 2 * x); bool c = Math.Abs(v - Shown) > 0.35 || x >= 1 && v != Shown; if (c) Shown = v; return c; }
    public override string Key { get { return Shown.ToString("0.00") + To + State[0] + S.Plugged + string.Concat(Boxes.Select(b => b[2]).ToArray()) + string.Concat(Line); } }
    static string Ghz { get { return S.Ghz > 0 ? S.Ghz.ToString("0.0", INV) : "-.-"; } }
    /// <summary>title over the number</summary>
    public static string[] State { get { return !S.HasBat ? new[] { "演算負荷", "CPU LOAD" } : S.Charging ? new[] { "充電中", "CHARGING" } : S.Plugged && S.Bat >= 80 ? new[] { "電力充足", "HIGH BATTERY" } : S.Plugged ? new[] { "待機中", "STANDBY" } : S.LowBat ? new[] { "電力低下", "LOW BATTERY" } : new[] { "活動中", "ACTIVE" }; } }
    /// <summary>the two boxes: name, English, value, unit. A temperature appears only when the PC really provides one.</summary>
    public static string[][] Boxes { get { var clock = new[] { "周波数", "CLOCK", Ghz, "GHZ" }; var temp = new[] { "温度", "TEMP", S.CpuC.ToString(), "C" };
        if (S.HasBat) return new[] { S.CpuC >= 0 ? temp : clock, new[] { "電力", "POWER", Math.Min(99.9, S.Watts).ToString("0.0", INV), "W" } }; return S.CpuC >= 0 ? new[] { temp, clock } : new[] { clock, new[] { "処理数", "PROCESS", S.Procs.ToString(), "" } }; } }
    /// <summary>the bottom line: time left, or a count</summary>
    public static string[] Line { get { if (S.HasBat && (S.Charging || !S.Plugged)) return new[] { S.Charging ? "満充電まで" : "残り時間", "", S.Minutes > 0 ? Math.Min(99, S.Minutes / 60) + ":" + (S.Minutes % 60).ToString("00") : "-:--" }; return S.CpuC >= 0 || S.HasBat ? new[] { "処理数", "PROCESS", S.Procs.ToString() } : new[] { "並列処理", "THREADS", S.Threads.ToString() }; } }
    /// <summary>72 stripes, clockwise from the top, 300 wide</summary>
    public static void Stripes(Pen2 p, double shown) { double lit = shown * 0.72; var top = high ? C.RED : C.ORANGE; var s0 = p.g.Save(); p.g.TranslateTransform(150, 150); p.g.RotateTransform(2.5f);
        for (int i = 0; i < 72; i++) { p.Rect(-2.625, -132.5, 5.25, 17.5, C.Mix(C.UNLIT, top, lit - i)); p.g.RotateTransform(5); } p.g.Restore(s0); }
    public static void Core(Pen2 p, double number) { var st = State; var s0 = p.g.Save(); p.g.TranslateTransform(10, 10); p.g.ScaleTransform(0.625f, 0.625f);
        p.Kanji(st[0], 224, 100, 38, C.RED, 1); p.Text(st[1], 224, 111, 16, C.AMB, 1);
        int n = (int)(number * 100 + 1e-6), big = n / 100; int[] ds = { big / 100, big / 10 % 10, big % 10 };
        for (int i = 0; i < 3; i++) { double x = 66 + i * 76; p.Num(8, x, 140, 54, 110, 14.5, 1.2, C.GHOST); if (i == 2 || i == 1 && big >= 10 || i == 0 && big >= 100) p.Num(ds[i], x, 140, 54, 110, 14.5, 1.2, C.RED); }
        p.Dot(293, 242, 8, C.RED); for (int i = 0; i < 2; i++) { double x = 306 + i * 39; p.Num(8, x, 196, 29, 54, 7.6, 0.8, C.GHOST); p.Num(i == 0 ? n / 10 % 10 : n % 10, x, 196, 29, 54, 7.6, 0.8, C.RED); }
        p.Dot(321, 143, 11, C.RED); p.Dot(349, 170, 11, C.RED); p.Shape(C.RED, 319, 181, 324, 181, 361, 142, 356, 142);
        p.Blocks(66, 264, 318, 14, Shown / 100, C.RED); p.Box(78, 292, 292, 36, C.RED, 2);
        if (S.HasBat) { p.Kanji(S.Plugged ? "電源接続" : "電池駆動", 88, 318, 21, C.RED); p.Text(S.Plugged ? "PLUGGED" : "BATTERY", 178, 303, 14, C.AMB); p.Stripes(268, 297, 96, 26, C.RED); }
        else { p.Kanji(high ? "高負荷" : "正常", 88, 318, 21, C.RED); p.Text(high ? "HIGH" : "NORMAL", high ? 166 : 144, 303, 14, C.AMB); p.Stripes(244, 297, 120, 26, C.RED); } p.g.Restore(s0); }
    public override void Paint(Pen2 p) { Stripes(p, Shown); Core(p, To); var bs = Boxes; var ln = Line; var c = S.LowBat ? C.RED : C.LIME;
        for (int i = 0; i < 2; i++) { double x = i == 0 ? 20 : 156; var b = bs[i]; var t = b[3] == "C" && S.CpuC >= 90 ? C.RED : C.AMB; p.Rect(x, 300, 124, 1.2, C.Alpha(C.AMB, 0.8)); p.Kanji(b[0], x + 2, 320, 13, C.AMB); p.Text(b[1], x + 122, 309, 9.5, C.AMB, 2);
            p.Clock(b[2], x + (b[3] == "" ? 122 : 68), 329, 14.5, 26, 3.1, 19, t, true); if (b[3] == "GHZ") p.Text("GHZ", x + 75, 343, 12, t); else if (b[3] != "") { if (b[3] == "C") p.Ellipse(x + 74, 330, 5, 1.5, t); p.Text(b[3], x + 80, 339, 15, t); } }
        p.Box(20, 368, 260, 32, c, 1.2); p.Kanji(ln[0], 31, 390, 15, c); p.Text(ln[1], 38 + 15 * ln[0].Length, 379.5, 9.5, c); p.Clock(ln[2], 270, 375.5, 9.6, 17, 2.2, 13, c, true); }
}
sealed class SystemFace : Face {
    public SystemFace() : base(212) { }
    static string Rate(double v) { return v >= 100 ? Math.Min(999, v).ToString("0") : v.ToString("0.0", CultureInfo.InvariantCulture); }
    public override string Key { get { return Pct(S.HasBat ? S.Cpu : S.Gpu) + " " + Pct(S.Mem) + " " + Pct(S.Disk) + " " + Rate(S.Down) + " " + Rate(S.Up); } }
    public static void Row(Pen2 p, string k, string e, double v, double y) { var c = v >= 0.9 ? C.RED : C.AMB; p.Kanji(k, 20, y + 13, 14, c); p.Text(e, 54, y + 3, 10, C.AMB); p.Text(Pct(v).ToString(), 266, y, 15, c, 2); p.Percent(269, y, 15, c); p.Blocks(20, y + 20, 260, 9, v, v >= 0.9 ? C.RED : C.ORANGE); }
    public override void Paint(Pen2 p) { Head(p, "機体状態", "SYSTEM STATUS"); double y = 48; if (S.HasBat) { Row(p, "演算", "CPU", S.Cpu, y); y += 40; } else if (S.Gpu >= 0) { Row(p, "描画", "GPU", S.Gpu, y); y += 40; } Row(p, "記憶", "MEMORY", S.Mem, y); Row(p, "保存", "STORAGE", S.Disk, y + 40);
        double r = y + 84; p.Rule(r, C.LIME); for (int i = 0; i < 2; i++) { double x = i == 0 ? 20 : 156; p.Kanji(i == 0 ? "受信" : "送信", x, r + 22, 13, C.LIME); p.Clock(Rate(i == 0 ? S.Down : S.Up), x + 86, r + 9, 8.4, 15, 1.9, 11.4, C.LIME, true); p.Text("MB", x + 92, r + 14.5, 9.5, C.LIME); } }
}
/// <summary>Three things the left side doesn't show: heat, memory strain, connection. Heat without a sensor says NO DATA.</summary>
sealed class CheckFace : Face {
    public CheckFace() : base(368) { }
    public override string Key { get { return S.Heat + " " + S.Press + " " + S.Online; } } public override string Soft { get { return Key; } }
    static double[] Hexagon(double x, double y) { var q = new double[12]; for (int i = 0; i < 6; i++) { q[2 * i] = x + 55 * Math.Sin(i * Math.PI / 3); q[2 * i + 1] = y - 55 * Math.Cos(i * Math.PI / 3); } return q; }
    public override void Paint(Pen2 p) { bool[] bad = { S.Heat >= 2, S.Press == 2, !S.Online }; int n = bad.Count(b => b); Head(p, "状態監視", "MONITOR");
        string[] nm = { "HEAT", "MEMORY", "NETWORK" }, kn = { "熱量", "記憶", "通信" }, v = { S.Heat < 0 ? "NO DATA" : new[] { "NORMAL", "WARM", "HOT", "CRITICAL" }[S.Heat], new[] { "NORMAL", "BUSY", "HIGH" }[S.Press], S.Online ? "ONLINE" : "OFFLINE" }; double[] cx = { 150, 98.5, 201.5 }, cy = { 104, 193, 193 };
        for (int i = 0; i < 3; i++) { bool none = i == 0 && S.Heat < 0; var q = Hexagon(cx[i], cy[i]); p.Shape(bad[i] ? C.RED : C.GOOD, q); p.Outline(bad[i] ? C.RED : none ? C.UNLIT : C.LIME, 1.8, q); var k = bad[i] ? Color.Black : none ? C.Alpha(C.AMB, 0.6) : C.LIME; p.Kanji(bad[i] ? "警告" : none ? "不明" : "正常", cx[i], cy[i] + 7, 30, k, 1); p.Text(nm[i], cx[i], cy[i] + 18, 9, k, 1);
            double y = 262 + 21 * i; var t = bad[i] ? C.RED : C.AMB; p.Kanji(kn[i], 20, y + 11, 13, t); p.Text(nm[i], 54, y + 1.5, 9.5, t); p.Text(v[i], 280, y, 12, t, 2); }
        var c = n == 0 ? C.LIME : C.RED; p.Box(20, 332, 260, 32, c, 1.2); p.Kanji("判定", 31, 354, 15, c); p.Text(n == 0 ? "ALL CLEAR" : n == 1 ? "1 WARNING" : n + " WARNINGS", 70, 343.5, 9.5, c); p.Kanji(n == 0 ? "良好" : n == 1 ? "注意" : "危険", 270, 355, 19, c, 2); }
}
sealed class SkyFace : Face {
    public SkyFace() : base(146) { }
    public override string Key { get { var s = W.Fresh; return s == null ? (W.HasCity ? "wait" : "none") : s.At.Ticks + " " + DateTime.Now.Day; } } public override string Soft { get { return Key; } }
    static int R(double v) { return (int)Math.Round(v, MidpointRounding.AwayFromZero); }
    public override void Paint(Pen2 p) { Head(p, "気象情報", "WEATHER"); var s = W.Fresh; if (s == null || s.Days.Count == 0) { if (!W.HasCity) p.Rect(0, 0, 300, H, Color.FromArgb(2, 0, 0, 0)); /* invisible, but catches the click */ p.Clock("--", 52, 50, 28, 50, 6, 36, C.AMB); p.Text(W.HasCity ? "NO DATA" : "SET CITY", 280, 62, 14, C.AMB, 2); p.Rule(114, C.LIME); return; }
        string t = R(s.T).ToString(CultureInfo.InvariantCulture); double w = t.Length * 36 - 8 + 4; p.Clock(t, 20 + w / 2, 50, 28, 50, 6, 36, C.AMB); p.Ellipse(28 + w, 52, 8, 2, C.AMB); p.Text("C", 39 + w, 60, 17, C.AMB);
        p.Kanji(Weather.Say(s.Code), 280, 68, 20, C.AMB, 2); p.Temps("HI " + R(s.Days[0].Hi) + "  LO " + R(s.Days[0].Lo), 280, 84, 11, C.LIME, true); p.Rule(114, C.LIME);
        for (int i = 1; i < Math.Min(5, s.Days.Count); i++) { double q = 20 + (i - 1) * 67.5; int n = (int)s.Days[i].D.DayOfWeek; p.Kanji("日月火水木金土"[n].ToString(), q, 138, 14, n == 0 ? C.RED : C.AMB); p.Temps(R(s.Days[i].Hi) + "/" + R(s.Days[i].Lo), q + 17, 128, 9, C.AMB); } }
}
/// <summary>since the last restart, sleep included</summary>
sealed class UpFace : Face {
    [DllImport("kernel32")] static extern ulong GetTickCount64();
    public UpFace() : base(92) { }
    static long Sec { get { return Sensors.Sample ? 3 * 86400 + (long)DateTime.Now.TimeOfDay.TotalSeconds : (long)(GetTickCount64() / 1000); } } public override string Key { get { return Sec.ToString(); } }
    public override void Paint(Pen2 p) { long s = Sec; string d = (s / 86400).ToString(); Head(p, "連続稼働", "UPTIME"); double w = d.Length * 28 - 6 + 3, o = d[0] == '1' ? 6 : 0; p.Clock(d, 20 + w / 2 - o, 46, 22, 38, 4.8, 28, C.AMB); p.Kanji("日", 28 + w - o, 82, 20, C.AMB);
        p.Clock((s / 3600 % 24).ToString("00") + ":" + (s / 60 % 60).ToString("00") + ":" + (s % 60).ToString("00"), 280, 57, 15.5, 27, 3.4, 20.5, C.LIME, true); }
}
sealed class AppsFace : Face {
    public AppsFace() : base(178) { }
    public override string Key { get { return string.Concat(S.Apps.Select(a => a.Key + Pct(a.Value)).ToArray()); } } public override string Soft { get { return Key; } }
    public override void Paint(Pen2 p) { Head(p, "稼働中", "ACTIVE APPS"); int i = 0;
        foreach (var a in S.Apps) { double y = 48 + i++ * 29; var u = a.Key.ToUpperInvariant(); if (u.All(c => c < 128)) { u = new string(u.Select(c => c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' ? c : ' ').ToArray()); p.Text(u.Substring(0, Math.Min(24, u.Length)), 20, y, 11, C.AMB); } else p.Kanji(a.Key.Substring(0, Math.Min(14, a.Key.Length)), 20, y + 11, 14, C.AMB);
            p.Text(Pct(a.Value).ToString(), 280, y, 11, C.AMB, 2); p.Blocks(20, y + 15, 260, 6, Math.Min(1, a.Value), C.ORANGE); } }
}
