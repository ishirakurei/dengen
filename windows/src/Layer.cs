using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

static class Native {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; public POINT(int x, int y) { X = x; Y = y; } }
    [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int W, H; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLEND { public byte Op, Flags, Alpha, Format; }
    [StructLayout(LayoutKind.Sequential)] public struct WINDOWPOS { public IntPtr hwnd, after; public int x, y, cx, cy; public uint flags; }
    [StructLayout(LayoutKind.Sequential)] public struct BMI { public int size, w, h; public short planes, bits; public int comp, img, xp, yp, used, imp; }
    [DllImport("user32")] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref POINT p, ref SIZE s, IntPtr src, ref POINT o, int key, ref BLEND b, int f);
    [DllImport("user32")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);
    [DllImport("user32")] public static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32")] public static extern int GetWindowLong(IntPtr h, int i); [DllImport("user32")] public static extern int SetWindowLong(IntPtr h, int i, int v);
    public delegate bool EnumProc(IntPtr h, IntPtr l); [DllImport("user32")] public static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern int RegisterWindowMessage(string s);
    [DllImport("user32")] public static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32")] public static extern bool RegisterHotKey(IntPtr h, int id, int mod, int vk);
    [DllImport("user32")] public static extern int GetDpiForSystem();
    [DllImport("user32")] public static extern int GetDpiForWindow(IntPtr h);
    [DllImport("user32")] public static extern bool LockWorkStation();
    [DllImport("user32")] public static extern IntPtr RegisterPowerSettingNotification(IntPtr h, ref Guid g, int f);
    [DllImport("dwmapi")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
    [DllImport("dwmapi")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT v, int n);
    [DllImport("gdi32")] public static extern IntPtr CreateCompatibleDC(IntPtr h); [DllImport("gdi32")] public static extern bool DeleteDC(IntPtr h);
    [DllImport("gdi32")] public static extern IntPtr SelectObject(IntPtr d, IntPtr o); [DllImport("gdi32")] public static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32")] public static extern IntPtr CreateDIBSection(IntPtr d, ref BMI b, int u, out IntPtr bits, IntPtr s, int o);
    [DllImport("gdi32")] public static extern IntPtr CreateRectRgn(int l, int t, int r, int b); [DllImport("gdi32")] public static extern int CombineRgn(IntPtr d, IntPtr a, IntPtr b, int m); [DllImport("gdi32")] public static extern bool SetRectRgn(IntPtr h, int l, int t, int r, int b);
    [DllImport("kernel32")] public static extern void RtlMoveMemory(IntPtr d, IntPtr s, IntPtr n);
}

/// <summary>A see-through window drawn from a picture in memory, so edges stay sharp on any wallpaper.</summary>
class Layer : NativeWindow, IDisposable {
    protected int w, h; int x, y; protected Bitmap bmp; Graphics g; IntPtr dc, dib, old, bits; byte alpha = 255; public bool Shown;
    byte[] from, to, mix; DateTime fade; const double FADE = 0.8;
    public Layer(int x, int y, int w, int h, int style, int ex, IntPtr owner, string title) {
        this.x = x; this.y = y; this.w = w; this.h = h; CreateHandle(new CreateParams { Caption = title, X = x, Y = y, Width = w, Height = h, Style = unchecked((int)0x80000000) | style, ExStyle = 0x80000 | ex, Parent = owner });
        dc = Native.CreateCompatibleDC(IntPtr.Zero); var b = new Native.BMI { size = 40, w = w, h = -h, planes = 1, bits = 32 }; dib = Native.CreateDIBSection(dc, ref b, 0, out bits, IntPtr.Zero, 0); if (dib == IntPtr.Zero) throw new OutOfMemoryException("No room for a panel"); old = Native.SelectObject(dc, dib);
        bmp = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits); g = Graphics.FromImage(bmp);
    }
    public bool Fading { get { return from != null; } }
    /// <summary>draws; with soft, the old picture dissolves into the new one</summary>
    public void Draw(double zoom, Action<Pen2> paint, bool soft) {
        if (from != null) { from = null; }
        byte[] was = null; if (soft && Shown) { was = new byte[w * h * 4]; Marshal.Copy(bits, was, 0, was.Length); }
        g.ResetTransform(); g.Clear(Color.Transparent); g.ScaleTransform((float)zoom, (float)zoom); paint(new Pen2(g)); g.Flush(FlushIntention.Sync);
        if (was != null) { from = was; to = new byte[was.Length]; mix = new byte[was.Length]; Marshal.Copy(bits, to, 0, to.Length); fade = DateTime.UtcNow; Step(); } else Push();
    }
    public void Step() { if (from == null) return; double t = Math.Min(1, (DateTime.UtcNow - fade).TotalSeconds / FADE); if (t >= 1) { Marshal.Copy(to, 0, bits, to.Length); from = to = mix = null; } else { int k = (int)(t * 256); for (int i = 0; i < mix.Length; i++) { int a = from[i]; mix[i] = a == to[i] ? (byte)a : (byte)(a + ((to[i] - a) * k >> 8)); } Marshal.Copy(mix, 0, bits, mix.Length); } Push(); }
    void Push() { var p = new Native.POINT(x, y); var o = new Native.POINT(); var s = new Native.SIZE { W = w, H = h }; var b = new Native.BLEND { Alpha = alpha, Format = 1 }; Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref p, ref s, dc, ref o, 0, ref b, 2); }
    public byte Alpha { get { return alpha; } set { alpha = value; Push(); } }
    public Rectangle Bounds { get { return new Rectangle(x, y, w, h); } }
    public virtual void Show(bool on) { Shown = on; Native.ShowWindow(Handle, on ? 8 : 0); }
    public void Dispose() { Shown = false; if (Handle != IntPtr.Zero) DestroyHandle(); if (g != null) { g.Dispose(); bmp.Dispose(); g = null; Native.SelectObject(dc, old); Native.DeleteObject(dib); Native.DeleteDC(dc); } }
}

/// <summary>One readout. It sits on the desktop behind every normal window, and clicks go through it.</summary>
sealed class Panel : Layer {
    public readonly string Id; public readonly Face Face; public bool Right; readonly double zoom; string key, soft;
    static readonly IntPtr BOTTOM = new IntPtr(1);
    // owned by the desktop window, so "Show desktop" (Win+D) keeps the panels in view
    public Panel(string id, Face f, int x, int y, double zoom, bool right) : base(x, y, (int)Math.Ceiling(300 * zoom), (int)Math.Ceiling(f.H * zoom), 0, 0x20 | 0x80 | 0x8000000, Native.FindWindow("Progman", null), "Dengen " + id) { Id = id; Face = f; this.zoom = zoom; Right = right; }
    public override void Show(bool on) { base.Show(on); if (on) Native.SetWindowPos(Handle, BOTTOM, 0, 0, 0, 0, 0x13); }
    /// <summary>set while a click should do something; otherwise clicks go through to the desktop</summary>
    public Action Click; void Reach() { Action a = Id == "sky" && !App.W.HasCity ? CityBox.Ask : (Action)null; if ((a == null) == (Click == null)) return; Click = a; int x = Native.GetWindowLong(Handle, -20); Native.SetWindowLong(Handle, -20, a != null ? x & ~0x20 : x | 0x20); }
    public void Refresh() { Reach(); string k = Face.Key; if (k == key) return; string s = Face.Soft; bool dissolve = key != null && s != "" && s != soft; key = k; soft = s; Draw(zoom, Face.Paint, dissolve); }
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x46) { var p = (Native.WINDOWPOS)Marshal.PtrToStructure(m.LParam, typeof(Native.WINDOWPOS)); if ((p.flags & 4) == 0) { p.after = BOTTOM; Marshal.StructureToPtr(p, m.LParam, false); } }
        else if (m.Msg == 0x84) { m.Result = new IntPtr(Click != null ? 1 : -1); return; }
        else if (Click != null && m.Msg == 0x21) { m.Result = new IntPtr(3); return; }
        else if (Click != null && m.Msg == 0x20) { Cursor.Current = Cursors.Hand; m.Result = new IntPtr(1); return; }
        else if (Click != null && m.Msg == 0x202) { App.Ui(Click); return; }
        base.WndProc(ref m);
    }
}

/// <summary>Plain black between the wallpaper and the desktop icons. The wallpaper itself is never changed.</summary>
static class Backdrop {
    static readonly List<Black> wins = new List<Black>();
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t); [DllImport("user32")] static extern IntPtr SendMessageTimeout(IntPtr h, int m, IntPtr w, IntPtr l, int f, int t, out IntPtr r);
    [DllImport("user32")] static extern bool SetLayeredWindowAttributes(IntPtr h, int k, byte a, int f); [DllImport("user32")] static extern bool RedrawWindow(IntPtr h, IntPtr r, IntPtr g, int f);
    sealed class Black : NativeWindow { public readonly IntPtr Under;
        public Black(IntPtr parent, IntPtr icons, Rectangle r) { Under = parent; CreateHandle(new CreateParams { Caption = "Dengen black", X = r.X, Y = r.Y, Width = r.Width, Height = r.Height, Style = 0x40000000, ExStyle = 0x80000 | 0x20 | 0x8000000, Parent = parent }); SetLayeredWindowAttributes(Handle, 0, 255, 2); Native.SetWindowPos(Handle, icons, 0, 0, 0, 0, 0x13); Native.ShowWindow(Handle, 8); }
        protected override void WndProc(ref Message m) { if (m.Msg == 0x14) { using (var g = Graphics.FromHdc(m.WParam)) g.Clear(Color.Black); m.Result = new IntPtr(1); return; } if (m.Msg == 0x84) { m.Result = new IntPtr(-1); return; } base.WndProc(ref m); } }
    public static bool On { get { return wins.Count > 0; } }
    public static void Show(bool on) { var old = IntPtr.Zero; foreach (var w in wins) { old = w.Under; w.DestroyHandle(); } wins.Clear(); if (old != IntPtr.Zero && !on) RedrawWindow(old, IntPtr.Zero, IntPtr.Zero, 0x85); if (!on) return;
        var desk = Native.FindWindow("Progman", null); if (desk == IntPtr.Zero) return; IntPtr r; SendMessageTimeout(desk, 0x52C, new IntPtr(0xD), new IntPtr(1), 0, 1000, out r);      // asks Explorer to put the wallpaper on its own layer
        IntPtr icons = FindWindowEx(desk, IntPtr.Zero, "SHELLDLL_DefView", null), home = desk, after = icons;
        if (icons == IntPtr.Zero || (Native.GetWindowLong(desk, -20) & 0x200000) == 0) { home = IntPtr.Zero; IntPtr w = IntPtr.Zero; while ((w = FindWindowEx(IntPtr.Zero, w, "WorkerW", null)) != IntPtr.Zero) if (FindWindowEx(w, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) { home = FindWindowEx(IntPtr.Zero, w, "WorkerW", null); break; } after = IntPtr.Zero; }      // Windows 10 and early Windows 11
        if (home == IntPtr.Zero) { Prefs.Log(new InvalidOperationException("No place for the black background on this Windows")); return; }
        var all = SystemInformation.VirtualScreen; foreach (var s in Screen.AllScreens) wins.Add(new Black(home, after, new Rectangle(s.Bounds.X - all.X, s.Bounds.Y - all.Y, s.Bounds.Width, s.Bounds.Height))); }
}

/// <summary>Works out whether any part of a panel can be seen, so everything rests when covered.</summary>
static class Cover {
    static readonly List<Native.RECT> wins = new List<Native.RECT>(); static readonly IntPtr a = Native.CreateRectRgn(0, 0, 0, 0), b = Native.CreateRectRgn(0, 0, 0, 0);
    static readonly StringBuilder name = new StringBuilder(64); static readonly Native.EnumProc look = Look;
    static bool Look(IntPtr h, IntPtr l) {
        if (!Native.IsWindowVisible(h) || Native.IsIconic(h)) return true; int ex = Native.GetWindowLong(h, -20); if ((ex & 0x80020) != 0) return true;      // see-through windows don't cover anything
        int cloaked; if (Native.DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0) return true; name.Length = 0; Native.GetClassName(h, name, 64); var n = name.ToString(); if (n == "Progman" || n == "WorkerW") return true;
        Native.RECT r; if (Native.DwmGetWindowAttribute(h, 9, out r, 16) == 0 && r.R > r.L && r.B > r.T) wins.Add(r); return true;
    }
    public static void Scan() { wins.Clear(); Native.EnumWindows(look, IntPtr.Zero); }
    public static bool Seen(Rectangle p) { Native.SetRectRgn(a, p.Left, p.Top, p.Right, p.Bottom); foreach (var r in wins) { if (r.L >= p.Right || r.R <= p.Left || r.T >= p.Bottom || r.B <= p.Top) continue; Native.SetRectRgn(b, r.L, r.T, r.R, r.B); if (Native.CombineRgn(a, a, b, 4) == 1) return false; } return true; }
}
