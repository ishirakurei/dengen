using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Dengen")]
[assembly: AssemblyProduct("Dengen")]
[assembly: AssemblyCompany("ishira Studio")]
[assembly: AssemblyCopyright("(c) 2026 ishira Studio")]
[assembly: AssemblyVersion("0.1.0.0")]

static class App {
    public static Sensors S; public static Weather W; public static ScreenSaver Saver; public static int Dpi = 96;
    static readonly List<Panel> panels = new List<Panel>(); static Hub hub; static NotifyIcon tray; static ContextMenuStrip menu; static System.Windows.Forms.Timer second, smooth; static int n; static bool away, dark, resting; static DateTime rebuildAt = DateTime.MaxValue;
    static readonly int CALL = Native.RegisterWindowMessage("Dengen.Call"), TASKBAR = Native.RegisterWindowMessage("TaskbarCreated");
    const string RUN = @"Software\Microsoft\Windows\CurrentVersion\Run", TITLE = "Dengen hub";

    /// <summary>a hidden window that hears the hotkey, the screen turning off, and calls from a second start</summary>
    sealed class Hub : NativeWindow {
        public Hub() { CreateHandle(new CreateParams { Caption = TITLE, Style = unchecked((int)0x80000000), ExStyle = 0x80 }); if (!Native.RegisterHotKey(Handle, 1, 0x4003, 'D')) Prefs.Log(new InvalidOperationException("Ctrl+Alt+D is used by another program")); var g = new Guid("6FE69556-704A-47A0-8F24-C28D936FDA47"); Native.RegisterPowerSettingNotification(Handle, ref g, 0); }
        protected override void WndProc(ref Message m) {
            if (m.Msg == 0x312) ControlPanel.Toggle();
            else if (m.Msg == 0x218 && m.WParam.ToInt32() == 0x8013) { dark = System.Runtime.InteropServices.Marshal.ReadInt32(m.LParam, 20) == 0; if (dark) Saver.End(); }
            else if (m.Msg == CALL) { switch (m.WParam.ToInt32()) { case 1: ControlPanel.Toggle(); break; case 2: Saver.Start(); break; case 3: Quit(); break; case 4: Saver.Stop(); break; case 5: CityBox.Ask(); break; } }
            else if (m.Msg == TASKBAR) rebuildAt = DateTime.UtcNow.AddSeconds(3);
            base.WndProc(ref m);
        }
    }
    static string made; static bool hadBat; static SynchronizationContext ui; public static void Ui(Action a) { if (ui != null) ui.Post(delegate { a(); }, null); }

    [STAThread] static void Main(string[] a) {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); int pic = Array.IndexOf(a, "--pictures"), demo = Array.IndexOf(a, "--demo"); Sensors.Sample = a.Contains("--sample"); made = demo >= 0 && a.Length > demo + 1 ? a[demo + 1] : null;
        if (pic >= 0) { Pictures(a[pic + 1]); return; }
        bool first; using (var one = new Mutex(true, "Dengen.One", out first)) {
            int call = a.Contains("--saver") ? 2 : a.Contains("--quit") ? 3 : a.Contains("--wake") ? 4 : a.Contains("--city") ? 5 : 1;
            if (!first) { Native.PostMessage(Native.FindWindow(null, TITLE), CALL, new IntPtr(call), IntPtr.Zero); return; } if (call == 3 || call == 4) return;
            Application.ThreadException += (o, e) => Prefs.Log(e.Exception); AppDomain.CurrentDomain.UnhandledException += (o, e) => Prefs.Log(e.ExceptionObject as Exception ?? new Exception("unknown"));
            ui = new WindowsFormsSynchronizationContext(); SynchronizationContext.SetSynchronizationContext(ui); Start(); Application.Run(); }
    }
    static void Start() {
        S = new Sensors { Demo = made }; W = new Weather(); Saver = new ScreenSaver(); hub = new Hub(); S.Power(); S.Load(); S.Slow(); S.Storage(); S.Health(); S.ReadApps(); MakeMenu(); Build(); ControlPanel.Probe();
        SystemEvents.SessionSwitch += (o, e) => Ui(delegate { if (e.Reason == SessionSwitchReason.SessionLock) { away = true; Saver.End(); } else if (e.Reason == SessionSwitchReason.SessionUnlock) away = false; });
        SystemEvents.DisplaySettingsChanged += delegate { rebuildAt = DateTime.UtcNow.AddSeconds(1); };
        SystemEvents.UserPreferenceChanged += (o, e) => { if (e.Category == UserPreferenceCategory.Desktop) rebuildAt = DateTime.UtcNow.AddSeconds(1); };
        second = new System.Windows.Forms.Timer { Interval = 300 }; second.Tick += delegate { second.Interval = Math.Max(200, 1010 - DateTime.Now.Millisecond); Tick(); }; second.Start();
        smooth = new System.Windows.Forms.Timer { Interval = 125 }; smooth.Tick += delegate { Smooth(); };
    }
    /// <summary>the left and right columns; everything gets smaller together on a low screen</summary>
    static void Build() {
        foreach (var p in panels) p.Dispose(); panels.Clear(); Dpi = Native.GetDpiForSystem(); var f = Screen.PrimaryScreen; double d = Dpi / 96.0, k = Zoom(f.WorkingArea.Height, d); hadBat = S.HasBat;
        foreach (var x in Layout()) panels.Add(new Panel(x.Item1, x.Item2, x.Item4 ? (int)(f.Bounds.Right - 28 * d - 300 * k) : (int)(f.Bounds.Left + 28 * d), (int)(f.WorkingArea.Top + 16 * d + x.Item3 * k), k, x.Item4)); Reveal();
    }
    static double Zoom(double high, double d) { return d * Math.Min(1, (high / d - 24) / 842); }
    static IEnumerable<Tuple<string, Face, int, bool>> Layout() { return new[] { Tuple.Create("clock", (Face)new ClockFace(), 0, false), Tuple.Create("load", (Face)new RingFace(), 182, false), Tuple.Create("system", (Face)new SystemFace(), 614, false), Tuple.Create("check", (Face)new CheckFace(), 0, true), Tuple.Create("sky", (Face)new SkyFace(), 384, true), Tuple.Create("up", (Face)new UpFace(), 540, true), Tuple.Create("apps", (Face)new AppsFace(), 648, true) }; }
    static void Reveal() { Backdrop.Show(Prefs.On("panels") && Prefs.On("black")); foreach (var p in panels) { bool on = Prefs.On("panels") && (!p.Right || Prefs.On("right")); if (on) p.Refresh(); p.Show(on); } }
    static void Tick() {
        n++; if (DateTime.UtcNow > rebuildAt || S.HasBat != hadBat || panels.Count > 0 && !Native.IsWindow(panels[0].Handle)) { rebuildAt = DateTime.MaxValue; Build(); } if (away || dark) { smooth.Stop(); return; }
        if (n % 5 == 0) { Saver.Maybe(); PowerAlert.Check(); }
        List<Panel> seen = null; if (!Saver.On) { Cover.Scan(); seen = panels.Where(p => p.Shown && Cover.Seen(p.Bounds)).ToList(); if (seen.Count == 0) { smooth.Stop(); resting = true; return; } }      // covered by windows: rest
        S.Load(); if (n % 3 == 0 || resting) S.Slow(); if (n % 120 == 0) S.Storage(); if (n % 5 == 0 || resting) S.Health(); if (!Saver.On) { if (n % 10 == 3) S.ReadApps(); W.Tick(S.Online); } resting = false;
        RingFace.Aim(); smooth.Start(); if (Saver.On) Saver.Step(); else foreach (var p in seen) p.Refresh();
    }
    /// <summary>between readings: the ring eases to the new value and changed panels dissolve; stops by itself</summary>
    static void Smooth() { bool more = false; if (Saver.On) { if (RingFace.Move()) Saver.Step(); more = RingFace.Shown != RingFace.To; } else { bool moved = RingFace.Move(); more = RingFace.Shown != RingFace.To; foreach (var p in panels) { if (moved && p.Id == "load" && p.Shown) p.Refresh(); if (p.Fading) { p.Step(); more |= p.Fading; } } } if (!more) smooth.Stop(); }

    static Icon TrayIcon() { using (var s = Pen2.Res("app.ico")) return new Icon(s, SystemInformation.SmallIconSize); }
    static ToolStripMenuItem Item(string t, bool on, Action<bool> set) { var i = new ToolStripMenuItem(t) { Checked = on, CheckOnClick = true }; i.CheckedChanged += delegate { set(i.Checked); }; return i; }
    static void MakeMenu() {
        menu = new ContextMenuStrip(); menu.Items.Add("Control panel (Ctrl+Alt+D)", null, delegate { ControlPanel.Toggle(); }); menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Item("Show panels", Prefs.On("panels"), v => { Prefs.Set("panels", v ? "1" : "0"); Reveal(); })); menu.Items.Add(Item("Black background", Prefs.On("black"), v => { Prefs.Set("black", v ? "1" : "0"); Reveal(); })); menu.Items.Add(Item("Right side panels", Prefs.On("right"), v => { Prefs.Set("right", v ? "1" : "0"); Reveal(); })); menu.Items.Add(Item("Screen saver", Prefs.On("saver"), v => Prefs.Set("saver", v ? "1" : "0")));
        var w = new ToolStripMenuItem("Start screen saver after"); foreach (int m in new[] { 2, 5, 10, 15 }) { int q = m; var i = new ToolStripMenuItem(q + " minutes") { Checked = q == ScreenSaver.Wait }; i.Click += delegate { Prefs.Set("wait", q.ToString()); foreach (ToolStripMenuItem x in w.DropDownItems) x.Checked = x == i; }; w.DropDownItems.Add(i); } menu.Items.Add(w);
        if (PowerAlert.HasBattery) menu.Items.Add(Item("Low battery alert", Prefs.On("alert"), v => Prefs.Set("alert", v ? "1" : "0")));
        menu.Items.Add("Weather city...", null, delegate { CityBox.Ask(); }); bool login; using (var k = Registry.CurrentUser.OpenSubKey(RUN)) login = k != null && k.GetValue("Dengen") != null;
        menu.Items.Add(Item("Open at sign-in", login, v => { using (var k = Registry.CurrentUser.CreateSubKey(RUN)) if (v) k.SetValue("Dengen", "\"" + Application.ExecutablePath + "\""); else k.DeleteValue("Dengen", false); }));
        menu.Items.Add(new ToolStripSeparator()); menu.Items.Add("Quit Dengen", null, delegate { Quit(); });
        tray = new NotifyIcon { Icon = TrayIcon(), Text = "Dengen", ContextMenuStrip = menu, Visible = true }; tray.MouseUp += (o, e) => { if (e.Button == MouseButtons.Left) ControlPanel.Toggle(); };
    }
    public static void Menu() { Native.SetForegroundWindow(hub.Handle); menu.Show(Cursor.Position, ToolStripDropDownDirection.AboveLeft); }
    static void Quit() { Saver.End(); tray.Visible = false; tray.Dispose(); Backdrop.Show(false); foreach (var p in panels) p.Dispose(); Application.Exit(); }

    /// <summary>pictures of every part, drawn by the same code as the windows, for this and other screen sizes</summary>
    static void Pictures(string dir) {
        S = new Sensors(); W = new Weather(); S.Load(); S.ReadApps(); Thread.Sleep(1500); S.Load(); S.Slow(); Thread.Sleep(1000); S.Slow(); S.Storage(); S.ReadApps(); Directory.CreateDirectory(dir); Dpi = 120; var log = new List<string>();
        foreach (var x in new[] { "|panels", "two|panels-warnings", "high|panels-high", "battery|laptop", "charge|laptop-charging", "low|laptop-low" }) { Pose(x.Split('|')[0]); Desktop(2560, 1440, 120, Path.Combine(dir, x.Split('|')[1] + ".png"), log); if (x.StartsWith("|") || x.StartsWith("charge") || x.StartsWith("low")) SaverWindow.Picture(Path.Combine(dir, x.Split('|')[1].Replace("panels", "desktop") + "-saver.png"), new Size(2560, 1440)); }
        Pose(""); foreach (var z in new[] { new[] { 1920, 1080, 96 }, new[] { 1920, 1080, 144 }, new[] { 1366, 768, 96 }, new[] { 2256, 1504, 144 }, new[] { 3840, 2160, 144 } }) Desktop(z[0], z[1], z[2], Path.Combine(dir, "size-" + z[0] + "x" + z[1] + "-" + z[2] * 100 / 96 + ".png"), log); SaverWindow.Picture(Path.Combine(dir, "size-saver-1366x768.png"), new Size(1366, 768));
        Dpi = 120; ControlPanel.Picture(Path.Combine(dir, "control.png"), 1.25); PowerAlert.Picture(Path.Combine(dir, "alert.png")); File.WriteAllLines(Path.Combine(dir, "sizes.txt"), log.ToArray());
    }
    static void Pose(string demo) { S.Demo = demo; S.Load(); S.Health(); if (demo == "") S.Cpu = Sensors.Sample ? 0.1482 : S.Cpu; RingFace.Aim(); Thread.Sleep(950); RingFace.Move(); }
    static void Desktop(int w, int h, int dpi, string file, List<string> log) { double d = dpi / 96.0, k = Zoom(h - 48 * d, d), low = 0; using (var b = new Bitmap(w, h)) using (var g = Graphics.FromImage(b)) { g.Clear(Color.Black);
        foreach (var x in Layout()) { g.ResetTransform(); double y = 16 * d + x.Item3 * k; g.TranslateTransform((float)(x.Item4 ? w - 28 * d - 300 * k : 28 * d), (float)y); g.ScaleTransform((float)k, (float)k); x.Item2.Paint(new Pen2(g)); low = Math.Max(low, y + x.Item2.H * k); } b.Save(file); }
        log.Add(w + "x" + h + " at " + dpi * 100 / 96 + "%: panels end at " + (int)low + " of " + (int)(h - 48 * d) + ", gap between columns " + (int)(w - 56 * d - 600 * k)); }
}
/// <summary>asks for the weather city; nothing is sent until the user presses Find</summary>
sealed class CityBox : Form {
    static CityBox open; readonly TextBox name = new TextBox(); readonly ListBox list = new ListBox(); readonly Button find = new Button(), use = new Button(), off = new Button(); readonly Label say = new Label(); List<Weather.City> found = new List<Weather.City>();
    public static void Ask() { if (open == null || open.IsDisposed) open = new CityBox(); open.Show(); open.Activate(); Native.SetForegroundWindow(open.Handle); open.name.Focus(); open.name.SelectAll(); }
    CityBox() { double k = App.Dpi / 96.0; Func<int, int> z = v => (int)(v * k); AutoScaleMode = AutoScaleMode.None; Font = new Font("Segoe UI", (float)(9 * k * 96 / 72), GraphicsUnit.Pixel); Text = "Weather city"; TopMost = true; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(z(380), z(290)); BackColor = Color.Black; ForeColor = C.AMB;
        say.SetBounds(z(16), z(12), z(348), z(38)); say.Text = "The city is sent to open-meteo.com, a free weather service. Nothing else is."; name.SetBounds(z(16), z(56), z(256), z(26)); name.Text = App.W.CityName.Split(',')[0]; find.SetBounds(z(282), z(55), z(82), z(28)); find.Text = "Find"; list.SetBounds(z(16), z(94), z(348), z(140)); use.SetBounds(z(232), z(246), z(132), z(30)); use.Text = "Use this city"; use.Enabled = false; off.SetBounds(z(16), z(246), z(132), z(30)); off.Text = "Turn weather off"; off.Visible = App.W.HasCity; off.Click += delegate { App.W.Clear(); Close(); };
        foreach (var b in new[] { find, use, off }) { b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = C.ORANGE; } foreach (Control c in new Control[] { name, list }) { c.BackColor = Color.FromArgb(20, 12, 8); c.ForeColor = C.AMB; } name.BorderStyle = list.BorderStyle = BorderStyle.FixedSingle; AcceptButton = find; Controls.AddRange(new Control[] { say, name, find, list, use, off });
        list.SelectedIndexChanged += delegate { use.Enabled = list.SelectedIndex >= 0; }; use.Click += delegate { if (list.SelectedIndex >= 0) { App.W.Choose(found[list.SelectedIndex]); Close(); } };
        find.Click += delegate { var q = name.Text.Trim(); if (q == "") return; find.Enabled = false; say.Text = "Searching..."; ThreadPool.QueueUserWorkItem(delegate { List<Weather.City> r = null; try { r = Weather.Find(q); } catch (Exception e) { if (!(e is System.Net.WebException)) Prefs.Log(e); } App.Ui(delegate { if (IsDisposed) return; find.Enabled = true; found = r ?? new List<Weather.City>(); list.Items.Clear(); foreach (var c in found) list.Items.Add(c.Name); say.Text = r == null ? "Couldn't reach the weather service. Check the connection." : r.Count == 0 ? "No city found with that name. Check the spelling." : "Pick the right place."; if (found.Count > 0) list.SelectedIndex = 0; }); }); };
    }
}
