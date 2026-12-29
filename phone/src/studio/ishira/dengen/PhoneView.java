package studio.ishira.dengen;
import android.content.*; import android.graphics.*; import android.os.*; import android.view.View; import java.util.*;
/** 448 x 997 design units (3 px each on the Pixel 9 Pro XL). The still artwork is a PNG; the rest is drawn here at the same places. */
public class PhoneView extends View {
    static final String TAG = "DENGEN"; static final int RED = 0xFFFF1F2B, GHOST = 0xFF24060A, AMB = 0xFFFFA51F, LIME = 0xFFA3F235, DARK = 0xFF4A0C14, ORANGE = 0xFFFF7A1A, UNLIT = 0xFF47210A;
    static final String[] DIG = {"abcdef","bc","abged","abgcd","fgbc","afgcd","afgedc","abc","abcdefg","abcdfg"};
    final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG), bp = new Paint(Paint.FILTER_BITMAP_FLAG); final Path path = new Path(); final RectF all = new RectF(0, 0, 448, 998);
    final boolean ring; final Bitmap plate, charging, full; final BatteryManager bm; final Gauge gauge = new Gauge();
    boolean on, dim; int level, temp, volt, frames; long t0, polled, logged, left; double watts = -1;
    PhoneView(Context c, boolean ring) {
        super(c); this.ring = ring; bm = c.getSystemService(BatteryManager.class);
        plate = art(ring ? R.drawable.ring_plate : R.drawable.panels_plate); charging = art(ring ? R.drawable.ring_charging : R.drawable.panels_charging); full = art(ring ? R.drawable.ring_full : R.drawable.panels_full);
    }
    Bitmap art(int id) { BitmapFactory.Options o = new BitmapFactory.Options(); o.inScaled = false; return BitmapFactory.decodeResource(getResources(), id, o); }
    final Runnable tick = this::invalidate;
    void start() { on = true; t0 = SystemClock.uptimeMillis(); invalidate(); }
    void stop() { on = false; removeCallbacks(tick); }
    void poly(Canvas c, float ox, float oy, float h, float... a) {
        path.rewind(); for (int i = 0; i < a.length; i += 2) { float x = ox + a[i] + .085f * (h - a[i + 1]), y = oy + a[i + 1]; if (i == 0) path.moveTo(x, y); else path.lineTo(x, y); }
        path.close(); c.drawPath(path, p);
    }
    void digit(Canvas c, String s, float x, float y, float w, float h, float t, float g) {
        float k = .2f * t, q = h / 2;
        for (char ch : s.toCharArray()) switch (ch) {
            case 'a': poly(c,x,y,h, g+k,0, w-g-k,0, w-t-g,t, t+g,t); break;
            case 'd': poly(c,x,y,h, g+k,h, w-g-k,h, w-t-g,h-t, t+g,h-t); break;
            case 'f': poly(c,x,y,h, 0,g+k, t,t+g, t,q-t/2-g, t/2,q-g, 0,q-g-.4f*t); break;
            case 'b': poly(c,x,y,h, w,g+k, w-t,t+g, w-t,q-t/2-g, w-t/2,q-g, w,q-g-.4f*t); break;
            case 'e': poly(c,x,y,h, 0,h-g-k, t,h-t-g, t,q+t/2+g, t/2,q+g, 0,q+g+.4f*t); break;
            case 'c': poly(c,x,y,h, w,h-g-k, w-t,h-t-g, w-t,q+t/2+g, w-t/2,q+g, w,q+g+.4f*t); break;
            case 'g': poly(c,x,y,h, t/2+g,q, t+g,q-t/2, w-t-g,q-t/2, w-t/2-g,q, w-t-g,q+t/2, t+g,q+t/2); break;
        }
    }
    void clock(Canvas c, String s, float cx, float y, float w, float h, float t, float step, int col) {
        float tot = 0; for (char ch : s.toCharArray()) tot += ch == ':' ? step * .5f : step;
        float x = cx - (tot - (step - w) + .085f * h) / 2; p.setColor(col);
        for (char ch : s.toCharArray()) {
            if (ch == ':') { float m = x + step * .25f - (step - w) / 2 - t / 2; dot(c, m + .085f*h*.72f, y + h*.28f, t); dot(c, m + .085f*h*.28f, y + h*.72f - t, t); x += step * .5f; }
            else { digit(c, ch == '-' ? "g" : DIG[ch - '0'], x, y, w, h, t, .7f); x += step; }
        }
    }
    void dot(Canvas c, float x, float y, float t) { c.drawRect(x, y, x + t, y + t, p); }
    /** letters come from the watch face's own shapes, see Glyphs.java */
    void text(Canvas c, String s, float x, float y, float h, boolean centre) {
        float k = h / 100, cell = 76 * k, tot = 0; for (char ch : s.toCharArray()) tot += ch == ' ' ? Math.round(cell * .6f) : cell; if (centre) x -= tot / 2;
        for (char ch : s.toCharArray()) {
            if (ch == ' ') { x += Math.round(cell * .6f); continue; }
            if (ch >= '0' && ch <= '9') { float w = h * .6f, o = (cell - w - .085f * h) / 2; digit(c, DIG[ch - '0'], x + o, y, w, h, h * .143f, .2f); }
            else for (float[] a : Glyphs.of(ch)) { path.rewind(); for (int i = 0; i < a.length; i += 2) { if (i == 0) path.moveTo(x + a[0]*k, y + a[1]*k); else path.lineTo(x + a[i]*k, y + a[i+1]*k); } path.close(); c.drawPath(path, p); }
            x += cell;
        }
    }
    float number(Canvas c, String s, float x, float y) {      // 25.9
        for (char ch : s.toCharArray()) { if (ch == '.') { poly(c, x - .1f, y + 26.4f, 3.6f, 0,0, 3.6f,0, 3.6f,3.6f, 0,3.6f); x += 6.84f; } else { digit(c, DIG[ch - '0'], x, y, 17, 30, 3.6f, .7f); x += 22; } } return x;
    }
    static int mix(int a, int b, float t) { int r = 0xFF; for (int k = 16; k >= 0; k -= 8) { int x = a >> k & 255, y = b >> k & 255; r = r << 8 | Math.round(x + (y - x) * t); } return r; }
    static boolean micro = !Build.MANUFACTURER.equalsIgnoreCase("samsung");
    /** Android asks for microamps, but Samsung phones tend to answer in milliamps. No phone charges at 20000 mA, so a number that big means it is microamps after all. */
    static double microamps(int raw) { if (raw == Integer.MIN_VALUE) return 0; if (Math.abs((long) raw) >= 20000) micro = true; return micro ? raw : raw * 1000.0; }
    final Eta eta = new Eta(); int plugged = -1; long kept0;
    android.content.SharedPreferences prefs() { return getContext().getSharedPreferences("eta", 0); }
    /** charging speed measured on this kind of charger in the last 30 minutes, so the time is there at once when the screen reopens */
    long[] saved(int plug) { android.content.SharedPreferences s = prefs(); long age = System.currentTimeMillis() - s.getLong("when", 0); return plug != 0 && s.getInt("plug", -1) == plug && age >= 0 && age < 1800000 ? new long[]{ s.getLong("speed", 0) } : null; }
    void poll(long now) {
        polled = now; Intent b = getContext().registerReceiver(null, new IntentFilter(Intent.ACTION_BATTERY_CHANGED));
        if (b != null) { temp = b.getIntExtra(BatteryManager.EXTRA_TEMPERATURE, 0); volt = b.getIntExtra(BatteryManager.EXTRA_VOLTAGE, 0); }
        level = bm.getIntProperty(BatteryManager.BATTERY_PROPERTY_CAPACITY); left = bm.computeChargeTimeRemaining(); long uah = bm.getLongProperty(BatteryManager.BATTERY_PROPERTY_CHARGE_COUNTER);
        double w = Math.max(0, microamps(bm.getIntProperty(BatteryManager.BATTERY_PROPERTY_CURRENT_NOW)) / 1e6 * volt / 1e3); watts = watts < 0 ? w : watts * .7 + w * .3;     // power going into the battery, smoothed
        int plug = b == null ? 0 : b.getIntExtra(BatteryManager.EXTRA_PLUGGED, 0); boolean chg = bm.isCharging(); String from = "android";
        if (plug != plugged) { eta.reset(); plugged = plug; long[] s = saved(plug); if (s != null) eta.speed = s[0] / 1e9; }
        long own = eta.read(now, Math.max(gauge.value, level), uah, gauge.full(), chg);
        if (left <= 0) { left = own; from = "own"; if (own > 0 && now - kept0 > 60000 && eta.seen.size() > 12) { kept0 = now; prefs().edit().putLong("speed", Math.round(eta.speed * 1e9)).putInt("plug", plug).putLong("when", System.currentTimeMillis()).apply(); } }
        gauge.read(now, level, uah, left, chg);
        if (logged == 0 || now - logged > 10000) { logged = now; android.util.Log.i(TAG, "frames=" + frames + " dim=" + dim + " level=" + level + " shown=" + gauge.value + " W=" + watts + " temp=" + temp + " left=" + left + " from=" + from); }
    }
    @Override protected void onDraw(Canvas c) {
        long now = SystemClock.uptimeMillis(), el = now - t0; frames++; if (polled == 0 || now - polled >= 1000) poll(now);
        float in = Math.min(1, el / 1800f), ease = 1 - (1 - in) * (1 - in) * (1 - in), blink = .5f + .5f * (float) Math.sin(el * Math.PI / 750);
        double val = gauge.step(now) * ease; int cent = (int) Math.floor(val * 100 + 1e-6), n = cent / 100, lit = (int) Math.floor(val * .72 + 1e-6);
        if (!dim) { still(c, now, n, lit); moving(c, now, cent, n, lit, blink); }
        else {      // everything that stands still is kept as one picture and only redrawn when it changes: saves most of the work
            String k = now / 60000 % 8 + "/" + System.currentTimeMillis() / 60000 + "/" + n + "/" + lit + "/" + (left + 59999) / 60000 + "/" + getWidth() + "x" + getHeight();
            if (!k.equals(kept)) { if (keep == null || keep.getWidth() != getWidth() || keep.getHeight() != getHeight()) keep = Bitmap.createBitmap(getWidth(), getHeight(), Bitmap.Config.ARGB_8888); kept = k; still(new Canvas(keep), now, n, lit); }
            c.drawBitmap(keep, 0, 0, null); moving(c, now, cent, n, lit, blink);
        }
        if (on) { removeCallbacks(tick); postDelayed(tick, !dim ? 33 : n < 100 ? 100 : 1000); }
    }
    Bitmap keep; String kept;
    void place(Canvas c, long now) {
        c.save(); float k = Math.min(getWidth() / 448f, getHeight() / 997.3333f); c.translate((getWidth() - 448 * k) / 2, (getHeight() - 997.3333f * k) / 2); c.scale(k, k);
        c.translate(0, ring ? 24 : 46); p.setStyle(Paint.Style.FILL);
        if (dim) { double a = Math.PI / 4 * (now / 60000 % 8); c.translate(4 * (float) Math.cos(a), 4 * (float) Math.sin(a)); }       // moves a few pixels every minute
    }
    void still(Canvas c, long now, int n, int lit) {
        c.drawColor(0xFF000000); place(c, now);
        c.drawBitmap(plate, null, all, bp); c.drawBitmap(n < 100 ? charging : full, null, all, bp);
        Calendar q = Calendar.getInstance(); int hr = q.get(Calendar.HOUR_OF_DAY); if (!android.text.format.DateFormat.is24HourFormat(getContext())) hr = hr % 12 == 0 ? 12 : hr % 12;
        clock(c, String.format(Locale.US, "%02d:%02d", hr, q.get(Calendar.MINUTE)), hr / 10 == 1 ? 207 : 224, 96, 44, 78, 9.5f, 58, AMB);
        p.setColor(LIME); text(c, new java.text.SimpleDateFormat("EEE d MMM", Locale.US).format(q.getTime()).toUpperCase(Locale.US), 224, 194, 17, true);
        if (ring) for (int i = 0; i < 72; i++) if (i != lit) stripe(c, i, i < lit ? ORANGE : UNLIT);
        digits(c, n * 100, 0, 3);
        for (int i = 0; i < 10; i++) if (i != n / 10) block(c, i, i < n / 10 ? RED : DARK);
        if (n < 100) { long m = Math.min(599, (left + 59999) / 60000); clock(c, left > 0 ? String.format(Locale.US, "%d:%02d", m / 60, m % 60) : "-:--", ring ? 296 : 376, ring ? 818 : 744, 13, 22, 2.9f, 17.5f, LIME); }
        c.restore();
    }
    void moving(Canvas c, long now, int cent, int n, int lit, float blink) {
        place(c, now); if (ring && lit < 72) stripe(c, lit, mix(UNLIT, ORANGE, blink)); digits(c, cent, 3, 5); if (n < 100) block(c, n / 10, mix(DARK, AMB, blink));
        float sy = (ring ? 700 : 632) + 38; p.setColor(AMB);
        float e = number(c, String.format(Locale.US, "%.1f", Math.min(99.9, Math.max(0, temp / 10.0))), 38, sy);
        p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(1.92f); c.drawCircle(e + 7.6f, sy + 4.5f, 3.2f, p); p.setStyle(Paint.Style.FILL); text(c, "C", e + 16, sy + 10, 20, false);
        e = number(c, String.format(Locale.US, "%.1f", Math.min(99.9, watts)), 246, sy); text(c, "W", e + 5, sy + 10, 20, false);
        c.restore();
    }
    void stripe(Canvas c, int i, int col) {
        p.setColor(col); c.save(); c.rotate(i * 5 + 1.5f, 224, 452); path.rewind();
        path.moveTo(224, 272); path.lineTo(224 + 6.28f, 272.11f); path.lineTo(224 + 7.26f, 244.13f); path.lineTo(224, 244); path.close(); c.drawPath(path, p); c.restore();
    }
    void block(Canvas c, int i, int col) {
        float bx = ring ? 66 : 24, by = ring ? 490 : 526, st = ring ? 32 : 40.4f, bh = ring ? 14 : 20; p.setColor(col); c.drawRect(bx + i * st, by, bx + i * st + st - 4, by + bh, p);
    }
    void digits(Canvas c, int cent, int from, int to) {
        c.save(); if (ring) { c.translate(69.625f, 364); c.scale(.95f, .95f); } else { c.translate(43, 350); c.scale(1.11f, 1.11f); }
        for (int i = from, d = from == 0 ? 10000 : 10; i < to; i++, d /= 10) {
            boolean big = i < 3; float x = big ? i * 80 : 244 + (i - 3) * 42, y = big ? 0 : 58, w = big ? 62 : 34, h = big ? 116 : 58, t = big ? 13 : 7, g = big ? 1.5f : .9f;
            p.setColor(GHOST); digit(c, DIG[8], x, y, w, h, t, g); p.setColor(RED); digit(c, DIG[cent / d % 10], x, y, w, h, t, g);
        }
        c.restore();
    }
}
