package studio.ishira.dengen;
import android.content.Context; import android.hardware.*; import android.os.*; import java.util.function.Consumer;
/** Follows the room's light, like the always-on display: the darker the room, the darker the screen. Changes are slow and in small steps, so nothing jumps. */
class Room implements SensorEventListener {
    static final float[] LUX = {0, 1, 10, 50, 240}, NITS = {2, 2, 8, 12, 50};
    // the bright level when plugged in: gentle in a dark room, clear in daylight, always above the dimmed level
    static final float[] LUX_FULL = {0, 10, 50, 240, 1000, 5000}, NITS_FULL = {20, 40, 70, 120, 250, 500};
    static float last = 60;                                    // where the bright level was, to begin there next time
    // measured on a Pixel 9 Pro XL: its always-on display uses 2 nits in the dark, 10 in a dim room, 50 from about 240 lux
    static final long STEP = 100, UP = 1500, DOWN = 5000;      // the light has to stay changed this long before the screen follows
    final SensorManager m; final Sensor sensor; final Handler h = new Handler(Looper.getMainLooper()); final Consumer<Float> light;
    float lux = -1, now, top, goal = -1, asked = -1; long since; boolean on, full; int waits;
    Room(Context c, Consumer<Float> light) { m = c.getSystemService(SensorManager.class); sensor = m.getDefaultSensor(Sensor.TYPE_LIGHT); this.light = light; }
    static boolean has(Context c) { return c.getSystemService(SensorManager.class).getDefaultSensor(Sensor.TYPE_LIGHT) != null; }
    /** nits for a room, read off the table along a log scale */
    static float nits(float lux, boolean full) {
        float[] LUX = full ? LUX_FULL : Room.LUX, NITS = full ? NITS_FULL : Room.NITS;
        for (int i = 1; i < LUX.length; i++) if (lux <= LUX[i]) { double a = Math.log1p(LUX[i - 1]), b = Math.log1p(LUX[i]), k = (Math.log1p(Math.max(0, lux)) - a) / (b - a); return (float) (NITS[i - 1] + (NITS[i] - NITS[i - 1]) * k); }
        return NITS[NITS.length - 1];
    }
    /** begin at the brightness the screen has now, in nits, and move to the room's level; never brighter than top */
    void start(float from, float top, boolean full) { stop(); on = true; this.full = full; waits = 0; now = Math.max(1, from); this.top = top; goal = asked = -1; lux = -1; if (sensor != null) m.registerListener(this, sensor, 500_000, h); h.postDelayed(tick, full ? 200 : 700); }
    void stop() { on = false; m.unregisterListener(this); h.removeCallbacksAndMessages(null); }
    @Override public void onSensorChanged(SensorEvent e) { lux = e.values[0]; }
    @Override public void onAccuracyChanged(Sensor s, int a) { }
    final Runnable tick = new Runnable() { @Override public void run() {
        if (!on) return; if (full && lux < 0 && waits++ < 15) { h.postDelayed(this, 100); return; }      // no reading yet
        float want = Math.min(top, lux < 0 ? full ? last : NITS[0] : nits(lux, full)), rate = full ? .15f : .06f; long t = SystemClock.uptimeMillis();
        if (goal < 0) { goal = want; say(); }                                          // first reading: straight to it
        else if (Math.abs(want - goal) > Math.max(.6f, goal * .25f)) { if (asked < 0 || (asked > goal) != (want > goal)) since = t; asked = want; if (t - since >= (want > goal ? UP : DOWN)) { goal = want; asked = -1; say(); } }
        else asked = -1;
        boolean move = Math.abs(goal - now) > .05f; if (move) { now *= (float) Math.exp(Math.max(-rate, Math.min(rate, Math.log(goal / now)))); if (full) last = now; light.accept(now); }
        h.postDelayed(this, move ? STEP : 500);
    } };
    void say() { android.util.Log.i("DENGEN", "room lux=" + lux + " goal=" + goal + " nits" + (full ? " full" : "")); }
}
