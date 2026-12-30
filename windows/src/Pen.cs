using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;

static class C {
    public static Color Rgb(int h, double a = 1) { return Color.FromArgb((int)(a * 255 + 0.5), h >> 16 & 255, h >> 8 & 255, h & 255); }
    public static readonly Color RED = Rgb(0xFF1F2B), AMB = Rgb(0xFFA51F), LIME = Rgb(0xA3F235), ORANGE = Rgb(0xFF7A1A), GHOST = Rgb(0xFF1F2B, 0.10), DARK = Rgb(0xFF1F2B, 0.22), UNLIT = Rgb(0xFF7A1A, 0.20), GOOD = Rgb(0x0C1206);
    public static Color Alpha(Color c, double a) { return Color.FromArgb((int)(a * 255 + 0.5), c); }
    public static Color Mix(Color a, Color b, double t) { t = Math.Min(1, Math.Max(0, t)); return Color.FromArgb((int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }
}

/// <summary>The segment lettering and the heavy Mincho characters, drawn as shapes.</summary>
sealed class Pen2 : IDisposable {
    static readonly string[] DIG = { "abcdef", "bc", "abged", "abgcd", "fgbc", "afgcd", "afgedc", "abc", "abcdefg", "abcdfg" };
    static readonly double[][][] GLYPHS = LoadGlyphs();
    static readonly Dictionary<char, GraphicsPath> KANJI = LoadKanji();
    static readonly Dictionary<int, SolidBrush> brushes = new Dictionary<int, SolidBrush>();
    static readonly CultureInfo INV = CultureInfo.InvariantCulture;
    static FontFamily other;
    public readonly Graphics g;
    public Pen2(Graphics g) { this.g = g; g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.Half; }
    public void Dispose() { }

    public static Stream Res(string n) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(n); }
    static double[][][] LoadGlyphs() { using (var r = new StreamReader(Res("glyphs.json"))) return new JavaScriptSerializer().Deserialize<double[][][]>(r.ReadToEnd()); }
    static Dictionary<char, GraphicsPath> LoadKanji() {
        var d = new Dictionary<char, GraphicsPath>();
        using (var r = new StreamReader(Res("kanji.txt"))) { string l; while ((l = r.ReadLine()) != null) { if (l.Length < 3) continue; var p = new GraphicsPath(FillMode.Winding); var t = l.Substring(2).Split(' '); PointF at = PointF.Empty; int i = 0;
            Func<PointF> pt = () => { var q = new PointF(float.Parse(t[i], CultureInfo.InvariantCulture), float.Parse(t[i + 1], CultureInfo.InvariantCulture)); i += 2; return q; };
            while (i < t.Length) { var op = t[i++]; if (op == "M") { p.StartFigure(); at = pt(); } else if (op == "L") { var q = pt(); p.AddLine(at, q); at = q; } else if (op == "B") { PointF a = pt(), b = pt(), q = pt(); p.AddBezier(at, a, b, q); at = q; } else if (op == "Z") p.CloseFigure(); }
            d[l[0]] = p; } }
        return d;
    }
    public static bool Has(char c) { return KANJI.ContainsKey(c); }
    public static SolidBrush Brush(Color c) { SolidBrush b; int k = c.ToArgb(); if (!brushes.TryGetValue(k, out b)) { if (brushes.Count > 400) { foreach (var x in brushes.Values) x.Dispose(); brushes.Clear(); } brushes[k] = b = new SolidBrush(c); } return b; }

    static void Poly(GraphicsPath p, double ox, double oy, double h, params double[] a) {
        var q = new PointF[a.Length / 2]; for (int i = 0; i < q.Length; i++) q[i] = new PointF((float)(ox + a[2 * i] + 0.085 * (h - a[2 * i + 1])), (float)(oy + a[2 * i + 1])); p.AddPolygon(q);
    }
    static GraphicsPath New() { return new GraphicsPath(FillMode.Winding); }
    void Fill(GraphicsPath p, Color c) { g.FillPath(Brush(c), p); p.Dispose(); }
    static void Digit(GraphicsPath p, string s, double x, double y, double w, double h, double t, double g) {
        double k = 0.2 * t, q = h / 2, m = t / 2;
        foreach (char ch in s) switch (ch) {
            case 'a': Poly(p, x, y, h, g + k, 0, w - g - k, 0, w - t - g, t, t + g, t); break;
            case 'd': Poly(p, x, y, h, g + k, h, w - g - k, h, w - t - g, h - t, t + g, h - t); break;
            case 'f': Poly(p, x, y, h, 0, g + k, t, t + g, t, q - m - g, m, q - g, 0, q - g - 0.4 * t); break;
            case 'b': Poly(p, x, y, h, w, g + k, w - t, t + g, w - t, q - m - g, w - m, q - g, w, q - g - 0.4 * t); break;
            case 'e': Poly(p, x, y, h, 0, h - g - k, t, h - t - g, t, q + m + g, m, q + g, 0, q + g + 0.4 * t); break;
            case 'c': Poly(p, x, y, h, w, h - g - k, w - t, h - t - g, w - t, q + m + g, w - m, q + g, w, q + g + 0.4 * t); break;
            default: Poly(p, x, y, h, m + g, q, t + g, q - m, w - t - g, q - m, w - m - g, q, w - t - g, q + m, t + g, q + m); break;
        }
    }
    public void Segs(string s, double x, double y, double w, double h, double t, double gap, Color c) { var p = New(); Digit(p, s, x, y, w, h, t, gap); Fill(p, c); }
    public void Num(int n, double x, double y, double w, double h, double t, double gap, Color c) { Segs(DIG[n], x, y, w, h, t, gap, c); }
    static void Dot(GraphicsPath p, double x, double y, double t) { p.AddRectangle(new RectangleF((float)x, (float)y, (float)t, (float)t)); }
    public void Dot(double x, double y, double t, Color c) { Rect(x, y, t, t, c); }
    public void Rect(double x, double y, double w, double h, Color c) { g.FillRectangle(Brush(c), (float)x, (float)y, (float)w, (float)h); }
    public void Shape(Color c, params double[] a) { var p = New(); Poly(p, 0, 0, 0, Unskew(a)); Fill(p, c); }
    static double[] Unskew(double[] a) { var b = (double[])a.Clone(); for (int i = 0; i < b.Length; i += 2) b[i] += 0.085 * b[i + 1]; return b; }
    public void Outline(Color c, double w, params double[] a) { using (var p = New()) using (var n = new Pen(c, (float)w)) { Poly(p, 0, 0, 0, Unskew(a)); g.DrawPath(n, p); } }
    public void Line(double x, double y, double x2, double y2, double w, Color c) { using (var n = new Pen(c, (float)w)) g.DrawLine(n, (float)x, (float)y, (float)x2, (float)y2); }
    public void Ellipse(double x, double y, double d, double w, Color c) { using (var n = new Pen(c, (float)w)) g.DrawEllipse(n, (float)x, (float)y, (float)d, (float)d); }

    /// <summary>12:34, centred on cx (or ending at cx)</summary>
    public void Clock(string s, double cx, double y, double w, double h, double t, double step, Color col, bool right = false) {
        double tot = s.Sum(ch => ch == ':' || ch == '.' ? step * 0.5 : step) - (step - w) + 0.085 * h, x = right ? cx - tot : cx - tot / 2; var p = New();
        foreach (char ch in s) {
            if (ch == ':') { double m = x + step * 0.25 - (step - w) / 2 - t / 2; Dot(p, m + 0.085 * h * 0.72, y + h * 0.28, t); Dot(p, m + 0.085 * h * 0.28, y + h * 0.72 - t, t); x += step * 0.5; }
            else if (ch == '.') { Dot(p, x + step * 0.25 - (step - w) / 2 - t / 2, y + h - t, t); x += step * 0.5; }
            else { Digit(p, ch == '-' ? "g" : DIG[ch >= '0' && ch <= '9' ? ch - '0' : 0], x, y, w, h, t, Math.Min(0.7, h * 0.03)); x += step; }
        }
        Fill(p, col);
    }
    public static double Width(string s, double h) { return s.Sum(ch => (ch == ' ' ? 0.6 : 1) * 0.76 * h); }
    /// <summary>Latin lettering; al: 0 left, 1 centre, 2 right</summary>
    public void Text(string s, double px, double y, double h, Color col, int al = 0) {
        double k = h / 100, cell = 76 * k, x = px - Width(s, h) * al / 2; var p = New();
        foreach (char v in s) {
            if (v == ' ') { x += cell * 0.6; continue; }
            if (v >= '0' && v <= '9') { double w = h * 0.6; Digit(p, DIG[v - '0'], x + (cell - w - 0.085 * h) / 2, y, w, h, h * 0.143, 0.2); }
            else if (v >= 'A' && v <= 'Z') foreach (var a in GLYPHS[v - 'A']) { var q = new PointF[a.Length / 2]; for (int i = 0; i < q.Length; i++) q[i] = new PointF((float)(x + a[2 * i] * k), (float)(y + a[2 * i + 1] * k)); p.AddPolygon(q); }
            x += cell;
        }
        Fill(p, col);
    }
    static bool Wide(char c) { return c > 0x2E7F; }
    public void Kanji(string s, double px, double bas, double size, Color col, int al = 0) {
        double w = s.Sum(c => Wide(c) ? size : size * 0.6), x = px - w * al / 2; var b = Brush(col);
        foreach (char c in s) { GraphicsPath p; var st = g.Save();
            if (KANJI.TryGetValue(c, out p)) { g.TranslateTransform((float)x, (float)bas); g.ScaleTransform((float)(size / 1000), (float)(size / 1000)); g.FillPath(b, p); }
            else if (!char.IsWhiteSpace(c)) { if (other == null) other = FontFamily.Families.FirstOrDefault(f => f.Name == "Noto Serif HK Black") ?? FontFamily.Families.FirstOrDefault(f => f.Name == "Yu Gothic") ?? FontFamily.GenericSansSerif;
                using (var q = New()) { double asc = other.GetCellAscent(FontStyle.Regular) * size / other.GetEmHeight(FontStyle.Regular); q.AddString(c.ToString(), other, 0, (float)size, new PointF((float)x, (float)(bas - asc)), StringFormat.GenericTypographic); g.FillPath(b, q); } }
            g.Restore(st); x += Wide(c) ? size : size * 0.6; }
    }
    public void Blocks(double x, double y, double w, double h, double v, Color on) {
        double st = (w + 3) / 10; for (int i = 0; i < 10; i++) Rect(x + i * st, y, st - 3, h, C.Mix(C.DARK, on, v * 10 - i));      // the last block fades in with the value
    }
    public void Stripes(double x, double y, double w, double h, Color col) {
        var st = g.Save(); g.IntersectClip(new RectangleF((float)x, (float)y, (float)w, (float)h)); var p = New();
        for (double q = x - h; q < x + w + h; q += 18) p.AddPolygon(new[] { new PointF((float)q, (float)(y + h)), new PointF((float)(q + h * 0.75), (float)y), new PointF((float)(q + h * 0.75 + 9), (float)y), new PointF((float)(q + 9), (float)(y + h)) });
        Fill(p, col); g.Restore(st);
    }
    public void Box(double x, double y, double w, double h, Color col, double t = 1.4) { using (var n = new Pen(col, (float)t)) g.DrawRectangle(n, (float)(x + t / 2), (float)(y + t / 2), (float)(w - t), (float)(h - t)); }
    public void Percent(double x, double y, double h, Color c) { double k = h / 15; Dot(x + k, y + 1.5 * k, 3 * k, c); Dot(x + 8 * k, y + 10 * k, 3 * k, c); Shape(c, x, y + 14 * k, x + 1.6 * k, y + 14 * k, x + 11.5 * k, y + k, x + 9.9 * k, y + k); }
    /// <summary>lettering that may hold a minus or a slash, which the segment font lacks</summary>
    public void Temps(string s, double x, double y, double h, Color col, bool right = false) {
        Func<char, double> w = ch => ch == '-' ? h * 0.6 : ch == '/' ? h * 0.62 : Width(ch.ToString(), h); double q = right ? x - s.Sum(w) : x;
        foreach (char ch in s) { if (ch == '-') Rect(q, y + h * 0.44, h * 0.42, h * 0.13, col); else if (ch == '/') Line(q, y + h, q + h * 0.4, y, 1, C.Alpha(col, 0.7)); else Text(ch.ToString(), q, y, h, col); q += w(ch); }
    }
    public void Rule(double y, Color col) { Rect(20, y, 260, 1.2, C.Alpha(col, 0.8)); }
}
