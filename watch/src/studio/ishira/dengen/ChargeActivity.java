package studio.ishira.dengen;
import android.app.Activity; import android.content.*; import android.os.*; import android.util.Log; import android.view.*;
/** The charging display: bright first, then dim for as long as it is on the charger. A tap makes it bright again; swipe or press the crown to leave. */
public class ChargeActivity extends Activity {
    static ChargeActivity live; static boolean focused;
    static final long CALM = 15_000;                  // after this the picture moves less often and shifts a little each minute, also when it never dims
    final Handler h = new Handler(Looper.getMainLooper()); ChargeView v; long shown; Prefs s; Room room; boolean following;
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
    /** Auto dimming: move to the room's level and stay with it */
    void follow(boolean on) { following = on; if (room != null) { room.stop(); room = null; } if (on) { room = new Room(this, n -> light(Prefs.ofNits(n))); float b = getWindow().getAttributes().screenBrightness * (Prefs.known() ? Prefs.scale() : 1000); room.start(b, s.fullNits()); } }
    void awake() {
        follow(false); h.removeCallbacksAndMessages(null); getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON); light(s.light(false)); v.setDim(false); long after = s.after() * 1000L;
        h.postDelayed(() -> {
            if (plugged()) { if (after > 0 && s.room() && Room.has(this)) follow(true); else if (after > 0) { light(s.light(true)); log("dim " + s.light(true)); } }
            else { light(-1f); getWindow().clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON); log("not on charger, sleep allowed"); }   // opened by hand
        }, after > 0 ? after : 30_000);
        h.postDelayed(() -> v.setDim(true), after > 0 ? Math.min(after, CALM) : CALM);
    }
    @Override protected void onNewIntent(Intent i) { super.onNewIntent(i); awake(); log("brought back"); }
    @Override protected void onResume() { super.onResume(); log("resume rotation=" + getDisplay().getRotation()); v.start(); if (following && room == null) follow(true); }
    @Override protected void onPause() { super.onPause(); v.stop(); if (room != null) { room.stop(); room = null; } log("pause finishing=" + isFinishing()); }
    @Override protected void onStop() { super.onStop(); log("stop"); }
    @Override public void onWindowFocusChanged(boolean f) { super.onWindowFocusChanged(f); focused = f; log("focus=" + f); if (f) ChargeService.uncoverSoon(); }
    @Override public void finish() { ChargeService.closed(this, true); super.finish(); }
    @Override protected void onDestroy() { follow(false); h.removeCallbacksAndMessages(null); if (live == this) { live = null; focused = false; } log("destroy"); super.onDestroy(); }
}
