using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

/// <summary>Full screen: ring on the left, clock and readouts on the right. Designed 1512 x 982 and scaled to fit.</summary>
sealed class SaverWindow : Form {
    readonly bool main; Bitmap back; Graphics bg; Point first = new Point(-1, -1); double k, ox, oy, ring = -1;
    public Action Touched; protected override bool ShowWithoutActivation { get { return !main; } }
    public SaverWindow(Screen s, bool main) { this.main = main; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; Bounds = s.Bounds; BackColor = Color.Black; ShowInTaskbar = false; TopMost = true; Opacity = 0; Text = "Dengen screen saver"; AutoScaleMode = AutoScaleMode.None; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.Opaque, true); if (main) Setup(s.Bounds.Size); }
    void Setup(Size z) { k = Math.Min(z.Width / 1512.0, z.Height / 982.0); ox = (z.Width - 1512 * k) / 2; oy = (z.Height - 982 * k) / 2; back = new Bitmap(z.Width, z.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb); bg = Graphics.FromImage(back); bg.Clear(Color.Black); }
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80; return c; } }
    /// <summary>redraws only the parts that changed; each part is painted by itself, so far-apart changes stay small</summary>
    public void Step() { if (!main) return; var t = DateTime.Now; var S = App.S; bool all = parts.Count == 0;
        if (all) { Part(new RectangleF(80, 114, 756, 756), LeftSide); Part(new RectangleF(886, 180, 530, 640), RightSide); }
        double was = ring; if (RingFace.Shown != ring) { ring = RingFace.Shown; if (!all) { Stripes(was, ring); Part(Core(62, 262, 326, 18), LeftSide); } }
        Changed("num", RingFace.To.ToString("0.00") + RingFace.Hot, all, Core(62, 136, 330, 118), LeftSide); Changed("state", RingFace.Hot + RingFace.State[0] + S.Plugged, all, new RectangleF(80, 114, 756, 756), LeftSide);
        Changed("clock", t.ToString("yyyyMMddHHmm"), all, new RectangleF(886, 180, 530, 275), RightSide); Changed("sec", t.Second.ToString(), all, new RectangleF(1330, 412, 86, 43), RightSide);
        var bs = RingFace.Boxes; var ln = RingFace.Line; Changed("box1", bs[0][2], all, new RectangleF(896, 530, 240, 60), RightSide); Changed("box2", bs[1][2], all, new RectangleF(1158, 530, 240, 60), RightSide); Changed("box3", ln[2], all, new RectangleF(1240, 616, 154, 44), RightSide); Changed("labels", bs[0][1] + bs[1][1] + ln[0] + S.LowBat, all, new RectangleF(886, 484, 530, 190), RightSide);
        Changed("rows", (S.HasBat ? S.Cpu : S.Gpu).ToString("0.00") + S.Mem.ToString("0.00"), all, new RectangleF(886, 690, 530, 130), RightSide); }
    readonly Dictionary<string, string> parts = new Dictionary<string, string>();
    void Changed(string id, string now, bool all, RectangleF r, Action<Pen2> draw) { string old; if (!all && parts.TryGetValue(id, out old) && old == now) return; parts[id] = now; if (!all) Part(r, draw); }
    /// <summary>a place inside the ring, given in the numbers' own space</summary>
    static RectangleF Core(double x, double y, double w, double h) { return new RectangleF((float)(85.2 + 2.48 * (10 + 0.625 * x)), (float)(119.2 + 2.48 * (10 + 0.625 * y)), (float)(1.55 * w), (float)(1.55 * h)); }
    void Stripes(double from, double to) { int a = Math.Max(0, (int)(Math.Min(from, to) * 0.72)), b = Math.Min(71, (int)(Math.Max(from, to) * 0.72)); const double cx = 85.2 + 372, cy = 119.2 + 372;
        for (int i = a; i <= b; i++) { double an = (i + 0.5) * Math.PI / 36, s = Math.Sin(an), c = Math.Cos(an); var q = new PointF[4]; for (int j = 0; j < 4; j++) { double u = (j == 0 || j == 3 ? -4 : 4) * 2.48, v = (j < 2 ? 134 : 113.5) * 2.48; q[j] = new PointF((float)(cx + u * c + v * s), (float)(cy + u * s - v * c)); }
            using (var p = new System.Drawing.Drawing2D.GraphicsPath()) { p.AddPolygon(q); Part(p.GetBounds(), g => RingAlone(g), p); } } }
    static void RingAlone(Pen2 p) { var s = p.g.Save(); p.g.TranslateTransform(85.2f, 119.2f); p.g.ScaleTransform(2.48f, 2.48f); RingFace.Stripes(p, RingFace.Shown); p.g.Restore(s); }
    void Part(RectangleF r, Action<Pen2> draw, System.Drawing.Drawing2D.GraphicsPath only = null) { var a = Rectangle.Ceiling(new RectangleF((float)(ox + r.X * k), (float)(oy + r.Y * k), (float)(r.Width * k), (float)(r.Height * k))); bg.ResetTransform(); if (only == null) bg.SetClip(a); bg.TranslateTransform((float)ox, (float)oy); bg.ScaleTransform((float)k, (float)k); if (only != null) bg.SetClip(only); bg.Clear(Color.Black); draw(new Pen2(bg)); bg.ResetClip(); if (IsHandleCreated) { Invalidate(a); Update(); } }    static void LeftSide(Pen2 p) { var s = p.g.Save(); p.g.TranslateTransform(85.2f, 119.2f); p.g.ScaleTransform(2.48f, 2.48f); RingFace.Stripes(p, RingFace.Shown); RingFace.Core(p, RingFace.To); p.g.Restore(s); }
    static void RightSide(Pen2 p) { var S = App.S; const double L = 892, R = 1402; var t = DateTime.Now; int h = ClockFace.Hour(t);
        p.Kanji("現在時刻", L, 212, 27, C.RED); p.Text("LOCAL TIME", R, 190, 20, C.AMB, 2); p.Clock(h.ToString("00") + ":" + t.Minute.ToString("00"), (L + R) / 2, 240, 88, 150, 18, 115, C.AMB); p.Text(ClockFace.Date(t), L, 420, 27, C.LIME); p.Clock(t.Second.ToString("00"), R, 416, 20, 35, 4.6, 27, C.LIME, true);
        var bs = RingFace.Boxes; var ln = RingFace.Line; var c = S.LowBat ? C.RED : C.LIME;
        for (int i = 0; i < 2; i++) { double x = L + i * 262; var b = bs[i]; var q = b[3] == "C" && S.CpuC >= 90 ? C.RED : C.AMB; p.Box(x, 490, 248, 104, C.AMB, 1.6); p.Kanji(b[0], x + 14, 518, 21, C.AMB); p.Text(b[1], x + 234, 502, 14, C.AMB, 2);
            p.Clock(b[2], x + (b[3] == "" ? 230 : 160), 536, 24, 43, 5.4, 32, q, true); if (b[3] == "GHZ") p.Text("GHZ", x + 172, 560, 19, q); else if (b[3] != "") { if (b[3] == "C") p.Ellipse(x + 170, 538, 9, 2.4, q); p.Text(b[3], x + 182, 555, 24, q); } }
        p.Box(L, 608, 510, 60, c, 1.6); p.Kanji(ln[0], L + 14, 647, 25, c); p.Text(ln[1], L + 30 + 26 * ln[0].Length, 629, 16, c); p.Clock(ln[2], R - 14, 622, 18, 32, 4.2, 24.5, c, true);
        double y = 696; if (S.HasBat) { Row(p, "演算", "CPU", S.Cpu, y); y += 62; } else if (S.Gpu >= 0) { Row(p, "描画", "GPU", S.Gpu, y); y += 62; } Row(p, "記憶", "MEMORY", S.Mem, y); }
    static void Row(Pen2 p, string j, string e, double v, double y) { const double L = 892, R = 1402; p.Kanji(j, L, y + 20, 21, C.AMB); p.Text(e, L + 54, y + 4, 15, C.AMB); p.Text(((int)(v * 100 + 0.5)).ToString(), R - 26, y + 1, 20, C.AMB, 2); p.Percent(R - 21, y + 1, 20, C.AMB); p.Blocks(L, y + 30, 513, 14, v, C.ORANGE); }
    protected override void OnPaint(PaintEventArgs e) { if (back != null) { e.Graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy; e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor; e.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half; e.Graphics.DrawImage(back, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel); } else e.Graphics.Clear(Color.Black); }
    protected override void OnMouseMove(MouseEventArgs e) { var q = PointToScreen(e.Location); if (first.X < 0 && first.Y < 0) first = q; else if (Math.Abs(q.X - first.X) + Math.Abs(q.Y - first.Y) > 6 && Touched != null) Touched(); }
    protected override void OnMouseDown(MouseEventArgs e) { if (Touched != null) Touched(); } protected override void OnKeyDown(KeyEventArgs e) { if (Touched != null) Touched(); }
    protected override void Dispose(bool d) { if (d && bg != null) { bg.Dispose(); back.Dispose(); bg = null; back = null; } base.Dispose(d); }
    public static void Picture(string file, Size z) { using (var w = new SaverWindow(Screen.PrimaryScreen, false)) { w.Setup(z); w.Part(new RectangleF(80, 114, 756, 756), LeftSide); w.Part(new RectangleF(886, 180, 530, 640), RightSide); w.back.Save(file); } }
}

/// <summary>Starts by itself when nobody has touched the PC for a while. The PC still sleeps, locks and turns the screen off exactly as before.</summary>
sealed class ScreenSaver {
    readonly List<SaverWindow> wins = new List<SaverWindow>(); DateTime began; uint input; readonly System.Windows.Forms.Timer fade = new System.Windows.Forms.Timer { Interval = 33 }; bool leaving;
    public bool On { get { return wins.Count > 0; } }
    [StructLayout(LayoutKind.Sequential)] struct LII { public int cb; public uint t; } [DllImport("user32")] static extern bool GetLastInputInfo(ref LII l);
    static uint Last { get { var l = new LII { cb = 8 }; GetLastInputInfo(ref l); return l.t; } }
    static double Idle { get { return unchecked((uint)Environment.TickCount - Last) / 1000.0; } }
    [DllImport("powrprof")] static extern int CallNtPowerInformation(int l, IntPtr a, int b, out int o, int n); [DllImport("shell32")] static extern int SHQueryUserNotificationState(out int s);
    /// <summary>a film, a call, a game or a presentation: stay away then</summary>
    public static bool Busy { get { int f; if (CallNtPowerInformation(16, IntPtr.Zero, 0, out f, 4) == 0 && (f & 2) != 0) return true; if (SHQueryUserNotificationState(out f) == 0 && (f == 3 || f == 4)) return true; return InUse("microphone") || InUse("webcam"); } }
    static bool InUse(string what) { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\" + what)) return k != null && Live(k, 0); }
    static bool Live(RegistryKey k, int deep) { object a = k.GetValue("LastUsedTimeStart"), b = k.GetValue("LastUsedTimeStop"); if (a is long && b is long && (long)a != 0 && (long)b == 0) return true; if (deep < 2) foreach (var n in k.GetSubKeyNames()) using (var s = k.OpenSubKey(n)) if (s != null && Live(s, deep + 1)) return true; return false; }
    public static int Wait { get { int n; return int.TryParse(Prefs.Get("wait"), out n) && n > 0 ? n : 5; } }
    public void Maybe() { if (!On && Prefs.On("saver") && Idle >= Wait * 60 && !Busy) Start(); }
    public ScreenSaver() { fade.Tick += delegate { double v = On ? wins[0].Opacity + (leaving ? -0.11 : 0.037) : 0; foreach (var w in wins) w.Opacity = Math.Min(1, Math.Max(0, v)); if (leaving && v <= 0) { fade.Stop(); End(); } else if (v >= 1) fade.Stop(); }; }
    public void Start() { if (On) return; App.S.Slow(); began = DateTime.UtcNow; leaving = false; foreach (var s in Screen.AllScreens) { var w = new SaverWindow(s, s.Primary) { Touched = Stop }; if (s.Primary) wins.Insert(0, w); else wins.Add(w); } wins[0].Step(); foreach (var w in wins) w.Show(); wins[0].Activate(); Native.SetForegroundWindow(wins[0].Handle); Cursor.Hide(); fade.Start(); input = Last; }
    public void Step() { if (!On || leaving) return; if ((DateTime.UtcNow - began).TotalSeconds < 1.2) input = Last; else if (Last != input) { Stop(); return; } wins[0].Step(); }
    public void Stop() { if (!On || leaving || (DateTime.UtcNow - began).TotalSeconds < 0.8) return; leaving = true; fade.Start(); }
    public void End() { if (!On) return; fade.Stop(); foreach (var w in wins) w.Dispose(); wins.Clear(); Cursor.Show(); }
}

/// <summary>Once per discharge at 10%; closes on a click or when the charger is connected. Never shown on a PC without a battery.</summary>
static class PowerAlert {
    static Form win; static bool shown; public static bool Demo;
    static PowerStatus P { get { return SystemInformation.PowerStatus; } }
    public static bool HasBattery { get { return (P.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0 && P.BatteryChargeStatus != BatteryChargeStatus.Unknown; } }
    static bool Plugged { get { return P.PowerLineStatus != PowerLineStatus.Offline; } } static int Pct { get { return Demo ? 10 : (int)Math.Round(P.BatteryLifePercent * 100); } }
    public static void Check() { if (Demo) return; if (!HasBattery) return; if (Plugged || Pct > 15) shown = false; if (win != null) { if (Plugged) Close(); else win.Invalidate(); return; } if (!Plugged && Pct > 0 && Pct <= 10 && !shown && Prefs.On("alert")) Open(); }
    static void Close() { if (win != null) { win.Dispose(); win = null; } }
    static void Open() { shown = true; var s = Screen.PrimaryScreen.Bounds; double k = App.Dpi / 96.0; int w = (int)(700 * k), h = (int)(420 * k); var f = new Quiet { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, Bounds = new Rectangle(s.X + (s.Width - w) / 2, s.Y + (s.Height - h) / 2, w, h), TopMost = true, ShowInTaskbar = false, BackColor = Color.Black, Text = "Dengen battery" }; f.Paint += (o, e) => { e.Graphics.ScaleTransform((float)k, (float)k); Draw(new Pen2(e.Graphics)); }; f.Click += delegate { Close(); }; win = f; f.Show(); try { using (var p = new SoundPlayer(Pen2.Res("alert.wav"))) p.Play(); } catch (InvalidOperationException x) { Prefs.Log(x); } }
    sealed class Quiet : Form { public Quiet() { DoubleBuffered = true; AutoScaleMode = AutoScaleMode.None; } protected override bool ShowWithoutActivation { get { return true; } } }
    static void Draw(Pen2 p) { const double w = 700, h = 420; p.Rect(0, 0, w, h, Color.Black); p.Stripes(0, 0, w, 26, C.RED); p.Stripes(0, h - 26, w, 26, C.RED); p.Box(0, 0, w, h, C.RED, 3); p.Kanji("電力低下", 36, 92, 44, C.RED); p.Text("LOW BATTERY", w - 36, 66, 21, C.AMB, 2);
        int t = Demo ? 1140 : P.BatteryLifeRemaining; string s = t < 0 ? "--:--" : (t / 3600).ToString("00") + ":" + (t / 60 % 60).ToString("00"); p.Clock(s, w / 2, 122, 88, 150, 19, 116, C.RED);
        p.Box(36, 302, 306, 44, C.RED, 2); p.Kanji("電池駆動", 48, 333, 25, C.RED); p.Text("BATTERY", 158, 316, 16, C.AMB); p.Stripes(262, 308, 74, 32, C.RED); p.Kanji("残量", 366, 333, 25, C.RED); p.Blocks(430, 308, 160, 32, Pct / 100.0, C.RED); p.Text(Pct.ToString(), w - 62, 313, 26, C.RED, 2); p.Percent(w - 58, 313, 26, C.RED); p.Text("CONNECT CHARGER", w / 2, 362, 15, C.AMB, 1); }
    public static void Picture(string f) { Demo = true; using (var b = new Bitmap(875, 525)) using (var g = Graphics.FromImage(b)) { g.ScaleTransform(1.25f, 1.25f); Draw(new Pen2(g)); b.Save(f); } Demo = false; }
}
