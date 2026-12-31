package studio.ishira.dengen;
import android.content.*; import android.os.*; import java.util.Locale;
/** What the settings page saves. Brightness is kept in nits on phones whose scale is known, and as a place on Android's own slider everywhere else. */
class Prefs {
    static final int[] AFTER = {5, 10, 15, 20, 30, 45, 60, 120, 180, 300, 0};      // seconds before it dims; 0 = never
    final SharedPreferences s; Prefs(Context c) { s = c.getSharedPreferences("settings", 0); }
    /** nits at full brightness value 1, measured on each phone; 0 = not known */
    static float scale() { switch (Build.DEVICE) { case "cheetah": return 997; case "komodo": return 2046; default: return 0; } }
    static boolean known() { return scale() > 0; }
    boolean ring() { return s.getBoolean("ring", false); }
    /** also open while Android Auto is connected */
    boolean car() { return s.getBoolean("car", false); }
    /** also open on plugging in and on the power button, for phones that only start screen savers when the screen times out (Samsung) */
    boolean now() { return s.getBoolean("now", false); }
    /** dim to the room's light instead of a fixed level */
    boolean room() { return room(true); }
    /** the same for the bright level when plugged in */
    boolean room(boolean dim) { return s.getBoolean(dim ? "room" : "roomFull", false); }
    void room(boolean dim, boolean on) { s.edit().putBoolean(dim ? "room" : "roomFull", on).apply(); }
    /** nits to window brightness and back; phones that weren't measured are treated as 1000 nits at the top */
    static float ofNits(float n) { return Math.max(0, Math.min(1, (n - 2) / (known() ? scale() : 1000))); }
    float fullNits() { return light(false) * (known() ? scale() : 1000) + 2; }
    int after() { return s.getInt("after", 5); }
    /** slider position, 0 to 1 */
    float at(boolean dim) { return s.getFloat((dim ? "dim" : "full") + (known() ? "Nits" : "Pct"), known() ? (dim ? 0 : place(100, false)) : dim ? place(1, true) : place(55, false)); }
    void set(boolean dim, float k) { s.edit().putFloat((dim ? "dim" : "full") + (known() ? "Nits" : "Pct"), k).apply(); }
    static float low(boolean dim) { return known() ? 2 : 1; }
    static float high(boolean dim) { return known() ? (dim ? 50 : 600) : dim ? 40 : 100; }
    /** nits or percent for a slider position; finer steps at the dark end */
    static float amount(float k, boolean dim) { float v = low(dim) + (high(dim) - low(dim)) * k * k; return v < 20 ? Math.round(v) : v < 100 || !known() ? Math.round(v / 5) * 5 : Math.round(v / 10) * 10; }
    static float place(float v, boolean dim) { return (float) Math.sqrt((v - low(dim)) / (high(dim) - low(dim))); }
    static String label(float k, boolean dim) { return String.format(Locale.US, known() ? "%.0f nits" : "%.0f%%", amount(k, dim)); }
    static String afterLabel(int n) { return n == 0 ? "Never" : n < 60 ? n + " seconds" : n == 60 ? "1 minute" : n / 60 + " minutes"; }
    /** the value Android's window brightness wants */
    static float value(float k, boolean dim) { float v = amount(k, dim); return Math.max(0, Math.min(1, known() ? (v - 2) / scale() : curve(v / 100))); }
    float light(boolean dim) { return value(at(dim), dim); }
    /** Android's slider follows this curve, so a percentage here matches the one in quick settings */
    static float curve(float x) { return (x <= .5f ? 4 * x * x : (float) Math.exp((x - .55991073) / .17883277) + .28466892f) / 12; }
}
