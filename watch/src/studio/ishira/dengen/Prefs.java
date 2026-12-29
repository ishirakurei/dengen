package studio.ishira.dengen;
import android.content.*; import android.os.*;
/** What the settings page saves. Nits on watches whose scale is known, a place on Android's own brightness slider on the others. */
class Prefs {
    static final int[] AFTER = {5, 10, 15, 20, 30, 45, 60, 120, 180, 300, 0};      // seconds before it dims; 0 = never
    static final int[] FULL_N = {0, 20, 50, 75, 100, 150, 200, 300, 400, 600, 800}, DIM_N = {0, 2, 3, 5, 10, 15, 20, 30, 50}, FULL_P = {0, 20, 30, 40, 50, 60, 70, 80, 90, 100}, DIM_P = {0, 1, 5, 10, 15, 20, 30, 40};
    final SharedPreferences s; Prefs(Context c) { s = c.getSharedPreferences("settings", 0); }
    /** nits at brightness value 1; the Pixel Watch 4 runs in a straight line. 0 = not known */
    static float scale() { return Build.DEVICE.startsWith("kenari") || Build.MODEL.contains("Pixel Watch 4") ? 3000 : 0; }
    static boolean known() { return scale() > 0; }
    static int[] steps(boolean dim) { return known() ? dim ? DIM_N : FULL_N : dim ? DIM_P : FULL_P; }
    static String key(boolean dim) { return (dim ? "dim" : "full") + (known() ? "Nits" : "Pct"); }
    int amount(boolean dim) { return s.getInt(key(dim), known() ? dim ? 2 : 100 : dim ? 1 : 50); }
    void amount(boolean dim, int v) { s.edit().putInt(key(dim), v).apply(); }
    /** 0 as a level means Auto: follow the room's light */
    boolean room(boolean dim) { return amount(dim) == 0; }
    static float ofNits(float n) { return Math.max(.0005f, Math.min(1, n / (known() ? scale() : 1000))); }
    float fullNits() { return light(false) * (known() ? scale() : 1000); }
    int after() { return s.getInt("after", 5); }
    boolean auto() { return s.getBoolean("auto", false); }
    static String label(int v) { return v == 0 ? "Auto" : v + (known() ? " nits" : "%"); }
    static String afterLabel(int n) { return n == 0 ? "Never" : n < 60 ? n + " sec" : n / 60 + " min"; }
    float light(boolean dim) { int v = amount(dim); return known() ? v / scale() : curve(v / 100f); }
    /** Android's slider follows this curve */
    static float curve(float x) { return Math.max(0, Math.min(1, (x <= .5f ? 4 * x * x : (float) Math.exp((x - .55991073) / .17883277) + .28466892f) / 12)); }
}
