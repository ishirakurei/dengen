package studio.ishira.dengen;
import android.content.*; import android.graphics.*; import android.hardware.*; import android.os.*; import android.view.View; import java.util.Calendar;
/** 480 x 480 design. plate.png holds everything that never moves; the rest is drawn here. */
public class ChargeView extends View implements SensorEventListener {
    static final int RED = 0xFFFF1F2B, GHOST = 0xFF24060A, AMB = 0xFFFFA51F, LIME = 0xFFA3F235, DARK = 0xFF4A0C14, ORANGE = 0xFFFF7A1A, UNLIT = 0xFF47210A;
    static final String[] DIG = {"abcdef","bc","abged","abgcd","fgbc","afgcd","afgedc","abc","abcdefg","abcdfg"};
    final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG); final Paint bp = new Paint(Paint.FILTER_BITMAP_FLAG); final Path path = new Path(), ring = new Path();
    static Bitmap plate, charging, full; final BatteryManager bm; boolean on; int quarter, level; long t0, polled, logged, left = -1; final Gauge gauge = new Gauge();
    ChargeView(Context c) {
        super(c); bm = c.getSystemService(BatteryManager.class); sm = c.getSystemService(SensorManager.class); if (plate != null) return; BitmapFactory.Options o = new BitmapFactory.Options(); o.inScaled = false;
        plate = BitmapFactory.decodeResource(getResources(), R.drawable.plate, o); charging = BitmapFactory.decodeResource(getResources(), R.drawable.charging, o); full = BitmapFactory.decodeResource(getResources(), R.drawable.full, o);
    }
    { pt(0, 208, true); pt(2, 208, false); pt(2, 238, false); pt(0, 238, false); ring.close(); }   // one stripe
    void pt(float deg, float r, boolean first) {
        double t = Math.toRadians(deg); float x = 240 + r * (float) Math.sin(t), y = 240 - r * (float) Math.cos(t); if (first) ring.moveTo(x, y); else ring.lineTo(x, y);
    }
    static int mix(int a, int b, float t) {
        int r = 0xFF; for (int k = 16; k >= 0; k -= 8) { int x = a >> k & 255, y = b >> k & 255; r = r << 8 | Math.round(x + (y - x) * t); } return r;
    }
    /** 72 stripes that never move: they light up one by one to the charge level, and the one being filled blinks */
    void stripe(Canvas c, int i, int col) { p.setColor(col); c.save(); c.rotate(i * 5 + 1.5f, 240, 240); c.drawPath(ring, p); c.restore(); }
    final Runnable tick = this::invalidate;
    void setQuarter(int q) { if (q != quarter) { quarter = q; invalidate(); } }
    static long plugged = -1;                      // when the charger was connected: the cover and the activity share one count-up
    void start() {
        long now = SystemClock.uptimeMillis(); on = true; polled = 0; t0 = plugged > 0 && now - plugged < 10000 ? plugged : now;
        if (up < 0) turn(prefs().getInt("up", 0)); sm.registerListener(this, sm.getDefaultSensor(Sensor.TYPE_ACCELEROMETER), SensorManager.SENSOR_DELAY_UI); invalidate();
    }
    /** Bedside mode: ten pictures a second while charging and one a second when full (nothing moves then), and the whole picture moves a few pixels every minute so nothing burns in. */
    boolean dim; int frames;
    void setDim(boolean d) {
        if (d == dim) return; dim = d; if (!on) return;
        sm.unregisterListener(this); sm.registerListener(this, sm.getDefaultSensor(Sensor.TYPE_ACCELEROMETER), d ? 500_000 : SensorManager.SENSOR_DELAY_UI); invalidate();
    }
    void stop() { on = false; sm.unregisterListener(this); }
    final SensorManager sm; int up = -1, next = -1, same;
    SharedPreferences prefs() { return getContext().getSharedPreferences("s", 0); }
    void turn(int q) { int r = getDisplay() == null ? 0 : getDisplay().getRotation(); setQuarter(((q - r) % 4 + 4) % 4); }   // allow for the watch turning the display itself
    /** Gravity says which way is up. Turn the picture to the nearest quarter once five readings in a row agree. */
    @Override public void onSensorChanged(SensorEvent e) {
        float x = e.values[0], y = e.values[1]; if (Math.hypot(x, y) < 4) return;        // lying nearly flat: keep the last direction
        double deg = Math.toDegrees(Math.atan2(x, y)); int q = ((int) Math.round(deg / 90) % 4 + 4) % 4;
        if (up >= 0 && q != up && Math.abs(((deg - up * 90) % 360 + 540) % 360 - 180) < 55) q = up;   // don't flicker near a corner
        same = q == next ? same + 1 : 0; next = q; if (same < 4) return;
        turn(q); if (q != up) { up = q; prefs().edit().putInt("up", q).apply(); android.util.Log.i("DENGEN", String.format("up=%d tilt=%.0f", q * 90, deg)); }
    }
    @Override public void onAccuracyChanged(Sensor s, int a) {}
    void poly(Canvas c, float ox, float oy, float h, float... a) {   // slanted like the watch face digits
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
    /** "HH:MM" centred on cx */
    void clock(Canvas c, String s, float cx, float y, float w, float h, float t, float step, int col) {
        float tot = 0; for (char ch : s.toCharArray()) tot += ch == ':' ? step * .5f : step;
        float x = cx - (tot - (step - w) + .085f * h) / 2; p.setColor(col);
        for (char ch : s.toCharArray()) {
            if (ch == ':') { float m = step * .25f - (step - w) / 2 - t / 2; poly(c,x+m,y+h*.28f,h*.44f, 0,0, t,0, t,t, 0,t); poly(c,x+m,y+h*.72f-t,h*.2f, 0,0, t,0, t,t, 0,t); x += step * .5f; }
            else { digit(c, ch == '-' ? "g" : DIG[ch - '0'], x, y, w, h, t, .7f); x += step; }
        }
    }
    @Override protected void onDraw(Canvas c) {
        long now = SystemClock.uptimeMillis(), el = now - t0;
        if (polled == 0 || now - polled >= 1000) {
            polled = now; level = bm.getIntProperty(BatteryManager.BATTERY_PROPERTY_CAPACITY); left = bm.computeChargeTimeRemaining();
            long uah = bm.getLongProperty(BatteryManager.BATTERY_PROPERTY_CHARGE_COUNTER); gauge.read(now, level, uah, left, bm.isCharging());
            if (now - logged > 10000) { logged = now; android.util.Log.i("DENGEN", "frames=" + frames + " dim=" + dim + " battery level=" + level + " uAh=" + uah + " left=" + left + " shown=" + gauge.value + " full=" + gauge.lo + ".." + gauge.hi); }
        }
        frames++; float in = Math.min(1, el / 1800f), ease = 1 - (1 - in) * (1 - in) * (1 - in); double val = gauge.step(now) * ease; int cent = (int) Math.floor(val * 100 + 1e-6), n = cent / 100, lit = (int) Math.floor(val * .72 + 1e-6);
        float blink = .5f + .5f * (float) Math.sin(el * Math.PI / 750);
        if (!dim) { still(c, now, n, lit); moving(c, now, cent, n, lit, blink); }
        else {      // everything that stands still is kept as one picture and only redrawn when it changes: saves most of the work
            String k = now / 60000 % 8 + "/" + System.currentTimeMillis() / 60000 + "/" + quarter + "/" + n + "/" + lit + "/" + (left + 59999) / 60000 + "/" + getWidth();
            if (!k.equals(kept)) { if (keep == null || keep.getWidth() != getWidth()) keep = Bitmap.createBitmap(getWidth(), getHeight(), Bitmap.Config.ARGB_8888); kept = k; keep.eraseColor(0xFF000000); still(new Canvas(keep), now, n, lit); }
            c.drawBitmap(keep, 0, 0, null); moving(c, now, cent, n, lit, blink);
        }
        if (on) { removeCallbacks(tick); postDelayed(tick, !dim ? 33 : n < 100 ? 100 : 1000); }
    }
    Bitmap keep; String kept;
    void place(Canvas c, long now) {
        c.save(); c.scale(getWidth() / 480f, getHeight() / 480f); c.rotate(90 * quarter, 240, 240);
        if (dim) { double a = Math.PI / 4 * (now / 60000 % 8); c.translate(5 * (float) Math.cos(a), 5 * (float) Math.sin(a)); c.scale(.97f, .97f, 240, 240); }   // smaller, so the ring never leaves the screen
    }
    void still(Canvas c, long now, int n, int lit) {
        c.drawColor(0xFF000000); place(c, now); p.setStyle(Paint.Style.FILL);
        for (int i = 0; i < 72; i++) if (i != lit) stripe(c, i, i < lit ? ORANGE : UNLIT);
        c.drawBitmap(plate, 0, 0, bp); c.drawBitmap(n < 100 ? charging : full, 0, 0, bp);
        // 061.24 : three big digits, then two small ones, each over its unlit segments
        digits(c, n * 100, 0, 3);
        // ten blocks; the one being filled blinks, see moving()
        for (int i = 0; i < 10; i++) {
            float x = 60 + i * 36.4f; if (i == n / 10) continue; p.setColor(i < n / 10 ? RED : DARK); c.drawRect(x, 256, x + 32.4f, 271, p);
        }
        // slanted stripes in the panel (still)
        c.save(); c.clipRect(252, 286, 396, 320); p.setColor(RED);
        for (float x = 190; x < 400; x += 28) { path.rewind(); path.moveTo(x, 320); path.lineTo(x + 14, 320); path.lineTo(x + 48, 286); path.lineTo(x + 34, 286); path.close(); c.drawPath(path, p); }
        c.restore();
        Calendar k = Calendar.getInstance(); int hr = k.get(Calendar.HOUR_OF_DAY); if (!android.text.format.DateFormat.is24HourFormat(getContext())) hr = hr % 12 == 0 ? 12 : hr % 12;
        clock(c, String.format(java.util.Locale.US, "%02d:%02d", hr, k.get(Calendar.MINUTE)), 240, n < 100 ? 334 : 367, 18, 32, 3.8f, 24.5f, AMB);
        if (n < 100) { long m = Math.min(599, (left + 59999) / 60000); clock(c, left > 0 ? String.format(java.util.Locale.US, "%d:%02d", m / 60, m % 60) : "-:--", 290, 379, 9, 16, 2.1f, 12.5f, LIME); }
        c.restore();
    }
    void moving(Canvas c, long now, int cent, int n, int lit, float blink) {
        place(c, now); p.setStyle(Paint.Style.FILL); if (lit < 72) stripe(c, lit, mix(UNLIT, ORANGE, blink)); digits(c, cent, 3, 5);
        if (n < 100) { float x = 60 + n / 10 * 36.4f; p.setColor(Color.rgb((int) (74 + 181 * blink), (int) (12 + 153 * blink), (int) (20 + 11 * blink))); c.drawRect(x, 256, x + 32.4f, 271, p); }
        c.restore();
    }
    void digits(Canvas c, int cent, int from, int to) {
        for (int i = from, d = from == 0 ? 10000 : 10; i < to; i++, d /= 10) {
            boolean big = i < 3; float x = big ? 77 + i * 80 : 321 + (i - 3) * 42, y = big ? 126 : 184, w = big ? 62 : 34, h = big ? 116 : 58, t = big ? 13 : 7, g = big ? 1.5f : .9f;
            p.setColor(GHOST); digit(c, DIG[8], x, y, w, h, t, g); p.setColor(RED); digit(c, DIG[cent / d % 10], x, y, w, h, t, g);
        }
    }
}
