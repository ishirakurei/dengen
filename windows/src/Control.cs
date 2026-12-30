using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

/// <summary>This PC's own switches. Anything the PC doesn't have is left out of the control panel.</summary>
static class Pc {
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMMDeviceEnumerator { int a(); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMMDevice { [PreserveSig] int Activate(ref Guid i, int c, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAudioEndpointVolume { int a(); int b(); int c(); int d(); [PreserveSig] int SetMasterVolumeLevelScalar(float v, IntPtr c); int e(); [PreserveSig] int GetMasterVolumeLevelScalar(out float v); int f(); int g(); int h(); int i(); [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, IntPtr c); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m); }
    static IAudioEndpointVolume Audio() { try { var e = (IMMDeviceEnumerator)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"))); IMMDevice d; if (e.GetDefaultAudioEndpoint(0, 1, out d) != 0) return null; object o; var g = typeof(IAudioEndpointVolume).GUID; return d.Activate(ref g, 23, IntPtr.Zero, out o) == 0 ? (IAudioEndpointVolume)o : null; } catch (COMException) { return null; } }
    public static double Volume { get { var a = Audio(); float v; return a != null && a.GetMasterVolumeLevelScalar(out v) == 0 ? v : -1; } set { var a = Audio(); if (a != null) a.SetMasterVolumeLevelScalar((float)Math.Min(1, Math.Max(0, value)), IntPtr.Zero); } }
    public static bool Mute { get { var a = Audio(); bool m; return a != null && a.GetMute(out m) == 0 && m; } set { var a = Audio(); if (a != null) a.SetMute(value, IntPtr.Zero); } }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct PHYS { public IntPtr h; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string d; }
    [DllImport("user32")] static extern IntPtr MonitorFromPoint(Native.POINT p, int f); [DllImport("dxva2")] static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr m, int n, [Out] PHYS[] p); [DllImport("dxva2")] static extern bool DestroyPhysicalMonitor(IntPtr h);
    [DllImport("dxva2")] static extern bool GetMonitorBrightness(IntPtr h, out uint a, out uint b, out uint c); [DllImport("dxva2")] static extern bool SetMonitorBrightness(IntPtr h, uint v);
    /// <summary>talks to the monitor over its cable, which is slow, so only call it off the main thread; -1 when the monitor can't do it</summary>
    public static double Bright(double set) { double v = Cable(set); return v >= 0 ? v : Lid(set); }
    /// <summary>a laptop's own screen; Windows offers this only where the screen supports it</summary>
    static double Lid(double set) { try { using (var s = new System.Management.ManagementObjectSearcher(@"root\wmi", "SELECT * FROM " + (set < 0 ? "WmiMonitorBrightness" : "WmiMonitorBrightnessMethods"))) foreach (System.Management.ManagementObject o in s.Get()) using (o) { if (set < 0) return Convert.ToInt32(o["CurrentBrightness"]) / 100.0; o.InvokeMethod("WmiSetBrightness", new object[] { (uint)1, (byte)Math.Round(Math.Max(0.02, set) * 100) }); return set; } } catch (System.Management.ManagementException) { } catch (COMException) { } catch (UnauthorizedAccessException) { } return -1; }
    static double Cable(double set) { var p = new PHYS[1]; if (!GetPhysicalMonitorsFromHMONITOR(MonitorFromPoint(new Native.POINT(0, 0), 1), 1, p)) return -1; try { uint a, b, c; if (!GetMonitorBrightness(p[0].h, out a, out b, out c) || c <= a) return -1; if (set >= 0) { SetMonitorBrightness(p[0].h, (uint)Math.Round(a + Math.Max(0.02, set) * (c - a))); return set; } return (double)(b - a) / (c - a); } finally { DestroyPhysicalMonitor(p[0].h); } }

    [DllImport("wlanapi")] static extern int WlanOpenHandle(int v, IntPtr r, out int n, out IntPtr h); [DllImport("wlanapi")] static extern int WlanCloseHandle(IntPtr h, IntPtr r); [DllImport("wlanapi")] static extern int WlanEnumInterfaces(IntPtr h, IntPtr r, out IntPtr l); [DllImport("wlanapi")] static extern void WlanFreeMemory(IntPtr p);
    [DllImport("wlanapi")] static extern int WlanQueryInterface(IntPtr h, ref Guid g, int op, IntPtr r, out int n, out IntPtr d, IntPtr t); [DllImport("wlanapi")] static extern int WlanSetInterface(IntPtr h, ref Guid g, int op, int n, int[] d, IntPtr r);
    /// <summary>null: no WiFi in this PC</summary>
    public static bool? Wifi(bool? set) {
        IntPtr h, l; int n; try { if (WlanOpenHandle(2, IntPtr.Zero, out n, out h) != 0) return null; } catch (DllNotFoundException) { return null; }
        try { if (WlanEnumInterfaces(h, IntPtr.Zero, out l) != 0) return null; try { if (Marshal.ReadInt32(l) == 0) return null; var g = (Guid)Marshal.PtrToStructure(l + 8, typeof(Guid)); IntPtr d; if (WlanQueryInterface(h, ref g, 4, IntPtr.Zero, out n, out d, IntPtr.Zero) != 0) return null;
            try { int c = Marshal.ReadInt32(d); bool on = false; for (int i = 0; i < c; i++) { int at = 4 + i * 12, id = Marshal.ReadInt32(d, at); on |= Marshal.ReadInt32(d, at + 4) == 1 && Marshal.ReadInt32(d, at + 8) == 1; if (set.HasValue) WlanSetInterface(h, ref g, 4, 12, new[] { id, set.Value ? 1 : 2, 0 }, IntPtr.Zero); } return set ?? on; } finally { WlanFreeMemory(d); } } finally { WlanFreeMemory(l); } } finally { WlanCloseHandle(h, IntPtr.Zero); }
    }
    const string THEME = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"; [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h, int m, IntPtr w, string l, int f, int t, out IntPtr r);
    public static bool Dark { get { using (var k = Registry.CurrentUser.OpenSubKey(THEME)) return k != null && Convert.ToInt32(k.GetValue("AppsUseLightTheme", 1)) == 0; } set { using (var k = Registry.CurrentUser.CreateSubKey(THEME)) { k.SetValue("AppsUseLightTheme", value ? 0 : 1); k.SetValue("SystemUsesLightTheme", value ? 0 : 1); } IntPtr r; SendMessageTimeout(new IntPtr(0xffff), 0x1a, IntPtr.Zero, "ImmersiveColorSet", 2, 200, out r); } }
}

sealed class ControlPanel : Layer {
    public const int W = 364; static double zoom; static DateTime closed; static ControlPanel open; static double known = -2; static bool? wifi; static bool sound;
    double vol, bri; bool mute, dark; int drag = -1; readonly List<string[]> keys = new List<string[]>(); readonly List<int> rows = new List<int>(); readonly System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 1000 }; double want = -1; bool sending; string last;
    /// <summary>asks once, in the background, what this PC can do</summary>
    public static void Probe() { ThreadPool.QueueUserWorkItem(delegate { double b = Pc.Bright(-1); var w = Pc.Wifi(null); known = b; wifi = w; }); }
    public static bool IsOpen { get { return open != null; } }
    public static void Toggle() { if (open != null) { open.Close(); return; } if ((DateTime.UtcNow - closed).TotalMilliseconds < 350) return; open = Make(); open.Read(); open.Show(true); Native.ShowWindow(open.Handle, 5); Native.SetForegroundWindow(open.Handle); open.t.Start(); }
    static int Rows { get { return (sound ? 1 : 0) + (known >= 0 ? 1 : 0); } } static int Count { get { return 4 + (sound ? 1 : 0) + (wifi.HasValue ? 1 : 0); } }
    static int High { get { return 62 + Rows * 70 + 10 + (Count + 2) / 3 * 100 + 34; } }
    static ControlPanel Make() { sound = Pc.Volume >= 0; var s = Screen.PrimaryScreen.WorkingArea; zoom = App.Dpi / 96.0; int w = (int)(W * zoom), h = (int)(High * zoom), m = (int)(10 * zoom); return new ControlPanel(s.Right - w - m, s.Bottom - h - m, w, h); }
    ControlPanel(int x, int y, int w, int h) : base(x, y, w, h, 0, 8 | 0x80, IntPtr.Zero, "Dengen control") {
        if (sound) rows.Add(0); if (known >= 0) rows.Add(1); if (wifi.HasValue) keys.Add(new[] { "無線", "WIFI" }); if (sound) keys.Add(new[] { "消音", "MUTE" }); keys.Add(new[] { "暗色", "DARK" }); keys.Add(new[] { "撮影", "CAPTURE" }); keys.Add(new[] { "待機", "SAVER" }); keys.Add(new[] { "施錠", "LOCK" }); bri = known; t.Tick += delegate { if (drag < 0) Read(); };
        if (known >= 0) ThreadPool.QueueUserWorkItem(delegate { double b = Pc.Bright(-1); if (b >= 0 && want < 0) { known = b; App.Ui(delegate { if (open == this && drag != 1) { bri = b; Paint(); } }); } });
    }
    void Read() { vol = Pc.Volume; mute = Pc.Mute; dark = Pc.Dark; if (wifi.HasValue) wifi = Pc.Wifi(null) ?? wifi; Paint(); }
    void Paint() { var k = vol + " " + bri + " " + mute + " " + dark + " " + wifi; if (k == last) return; last = k; Draw(zoom, Face, false); }
    static RectangleF Cell(int i) { return new RectangleF(20 + i % 3 * 110, 62 + Rows * 70 + 10 + i / 3 * 100, 104, 90); }
    public static void Picture(string file, double z) { zoom = z; if (known == -2) { known = Pc.Bright(-1); wifi = Pc.Wifi(null); } using (var c = Make()) { c.Read(); c.bmp.Save(file); } }
    void Face(Pen2 p) { double wide = W, high = High; using (var o = Round(1, 1, wide - 2, high - 2, 14)) { p.g.FillPath(Pen2.Brush(Color.Black), o); using (var n = new Pen(C.RED, 1.6f)) p.g.DrawPath(n, o); }
        p.Kanji("司令制御", 20, 40, 20, C.RED); p.Text("CONTROL", wide - 20, 24, 14, C.AMB, 2);
        for (int i = 0; i < rows.Count; i++) { double q = 62 + i * 70, v = rows[i] == 0 ? vol : bri; bool dim = rows[i] == 0 && mute; p.Kanji(rows[i] == 0 ? "音量" : "輝度", 20, q + 18, 17, C.AMB); p.Text(rows[i] == 0 ? "VOLUME" : "DISPLAY", 62, q + 5, 12, C.AMB); p.Text(v < 0 ? "NONE" : ((int)(v * 100 + 0.5)).ToString(), wide - 20, q + 1, 17, C.AMB, 2);
            for (int k = 0; k < 20; k++) p.Rect(20 + k * 16.3, q + 28, 13.3, 20, v * 20 > k + 0.49 ? (dim ? C.Alpha(C.ORANGE, 0.45) : C.ORANGE) : C.UNLIT); }
        for (int i = 0; i < keys.Count; i++) { var b = Cell(i); string e = keys[i][1]; bool lit = e == "WIFI" && wifi == true || e == "MUTE" && mute || e == "DARK" && dark; if (lit) p.Rect(b.X, b.Y, b.Width, b.Height, C.ORANGE); p.Box(b.X, b.Y, b.Width, b.Height, C.ORANGE, 1.6); var k = lit ? Color.Black : C.ORANGE; p.Kanji(keys[i][0], b.X + 52, b.Y + 48, 28, k, 1); p.Text(e, b.X + 52, b.Y + 63, 12, k, 1); }
        p.Text("MENU", wide - 22, high - 27, 11, C.Alpha(C.AMB, 0.75), 2); }
    static System.Drawing.Drawing2D.GraphicsPath Round(double x, double y, double w, double h, double r) { var o = new System.Drawing.Drawing2D.GraphicsPath(); float X = (float)x, Y = (float)y, R = (float)(x + w), B = (float)(y + h), d = (float)(2 * r); o.AddArc(X, Y, d, d, 180, 90); o.AddArc(R - d, Y, d, d, 270, 90); o.AddArc(R - d, B - d, d, d, 0, 90); o.AddArc(X, B - d, d, d, 90, 90); o.CloseFigure(); return o; }
    void Slide(double x) { double s = Math.Round(Math.Min(1, Math.Max(0, (x - 20) / 323)) * 20) / 20; if (drag == 0) { Pc.Volume = s; if (s > 0 && mute) Pc.Mute = mute = false; vol = s; } else { bri = Math.Max(0.02, s); want = bri; Send(); } Paint(); }
    void Send() { if (sending) return; sending = true; ThreadPool.QueueUserWorkItem(delegate { double v; while ((v = want) >= 0) { Pc.Bright(v); known = v; if (want == v) want = -1; } sending = false; }); }
    void Press(int i) { string e = i < 0 ? "MENU" : keys[i][1]; switch (e) { case "WIFI": bool on = wifi != true; wifi = on; Paint(); ThreadPool.QueueUserWorkItem(delegate { Pc.Wifi(on); }); break; case "MUTE": Pc.Mute = !mute; Read(); break; case "DARK": Pc.Dark = !dark; Read(); break;
            case "CAPTURE": Close(); try { Process.Start("ms-screenclip:"); } catch (System.ComponentModel.Win32Exception x) { Prefs.Log(x); } break; case "SAVER": Close(); App.Saver.Start(); break; case "LOCK": Close(); Native.LockWorkStation(); break; default: Close(); App.Menu(); break; } }
    [DllImport("user32")] static extern IntPtr SetCapture(IntPtr h); [DllImport("user32")] static extern bool ReleaseCapture();
    protected override void WndProc(ref Message m) {
        double x = (short)(m.LParam.ToInt64() & 0xffff) / zoom, y = (short)(m.LParam.ToInt64() >> 16 & 0xffff) / zoom;
        switch (m.Msg) {
            case 0x201: drag = -1; for (int i = 0; i < rows.Count; i++) if (y >= 84 + i * 70 && y <= 116 + i * 70) { drag = rows[i]; SetCapture(Handle); Slide(x); return; } for (int i = 0; i < keys.Count; i++) if (Cell(i).Contains((float)x, (float)y)) { Press(i); return; } if (y > High - 36 && x > 270) Press(-1); return;
            case 0x200: if (drag >= 0) Slide(x); break; case 0x202: if (drag >= 0) { drag = -1; ReleaseCapture(); } break;
            case 0x100: if (m.WParam.ToInt32() == 27) { Close(); return; } break; case 0x20: Cursor.Current = Cursors.Default; m.Result = new IntPtr(1); return;
            case 6: if ((m.WParam.ToInt64() & 0xffff) == 0 && open == this) { App.Ui(delegate { if (open == this) Close(); }); } break; }
        base.WndProc(ref m);
    }
    void Close() { if (open != this) return; open = null; closed = DateTime.UtcNow; t.Dispose(); Dispose(); }
}
