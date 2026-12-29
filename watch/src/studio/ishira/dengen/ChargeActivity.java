package studio.ishira.dengen;
import android.app.Activity; import android.content.*; import android.os.*; import android.util.Log; import android.view.*;
/** The charging display: bright first, then dim for as long as it is on the charger. A tap makes it bright again; swipe or press the crown to leave. */
public class ChargeActivity extends Activity {
    static ChargeActivity live; static boolean focused;
    static final long CALM = 15_000;                  // after this the picture moves less often and shifts a little each minute, also when it never dims
    final Handler h = new Handler(Looper.getMainLooper()); ChargeView v; long shown; Prefs s; Room room; int following;      // 0 = fixed level, 1 = bright level by the room's light, 2 = dimmed level by it
    static void close() { if (live != null) live.finish(); }
    void log(String s) { Log.i(ChargeService.TAG, "screen " + s + " t=" + (SystemClock.uptimeMillis() - shown)); }
    @Override protected void onCreate(Bundle b) {
        super.onCreate(b); shown = SystemClock.uptimeMillis(); live = this; log("create auto=" + getIntent().getBooleanExtra("auto", false));
        s = new Prefs(this); if (s.auto()) startForegroundService(new Intent(this, ChargeService.class)); getSystemService(android.app.NotificationManager.class).cancel(2);
        v = new ChargeView(this); setContentView(v); v.setOnClickListener(x -> awake());
        awake();
    }
    boolean plugged() { Intent b = registerReceiver(null, new IntentFilter(Intent.ACTION_BATTERY_CHANGED)); return b != null && b.getIntExtra(BatteryManager.EXTRA_PLUGGED, 0) != 0; }
    void light(float level) { WindowManager.LayoutParams p = getWindow().getAttributes(); p.screenBrightness = level; getWindow().setAttributes(p); }
    /** Auto: move to the room's level and stay with it */
    void follow(int mode) { following = mode; if (room != null) { room.stop(); room = null; } if (mode > 0) { room = new Room(this, n -> light(Prefs.ofNits(n))); float b = getWindow().getAttributes().screenBrightness * (Prefs.known() ? Prefs.scale() : 1000); boolean full = mode == 1; if (full) light(Prefs.ofNits(b = Room.last)); room.start(b, full || s.room(false) ? 1e6f : s.fullNits(), full); } }
    void awake() {
        boolean can = Room.has(this); h.removeCallbacksAndMessages(null); getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON); if (can && s.room(false)) follow(1); else { follow(0); light(s.light(false)); } v.setDim(false); long after = s.after() * 1000L;
        h.postDelayed(() -> {
            if (plugged()) { if (after > 0 && can && s.room(true)) follow(2); else if (after > 0) { follow(0); light(s.light(true)); log("dim " + s.light(true)); } }
            else { follow(0); light(-1f); getWindow().clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON); log("not on charger, sleep allowed"); }   // opened by hand
        }, after > 0 ? after : 30_000);
        h.postDelayed(() -> v.setDim(true), after > 0 ? Math.min(after, CALM) : CALM);
    }
    @Override protected void onNewIntent(Intent i) { super.onNewIntent(i); awake(); log("brought back"); }
    @Override protected void onResume() { super.onResume(); log("resume rotation=" + getDisplay().getRotation()); v.start(); if (following > 0 && room == null) follow(following); }
    @Override protected void onPause() { super.onPause(); v.stop(); if (room != null) { room.stop(); room = null; } log("pause finishing=" + isFinishing()); }
    @Override protected void onStop() { super.onStop(); log("stop"); }
    @Override public void onWindowFocusChanged(boolean f) { super.onWindowFocusChanged(f); focused = f; log("focus=" + f); if (f) ChargeService.uncoverSoon(); }
    @Override public void finish() { ChargeService.closed(this, true); super.finish(); }
    @Override protected void onDestroy() { follow(0); h.removeCallbacksAndMessages(null); if (live == this) { live = null; focused = false; } log("destroy"); super.onDestroy(); }
}
