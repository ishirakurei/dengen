package studio.ishira.dengen;
import android.app.*; import android.content.*; import android.os.*; import android.util.Log; import android.view.*;
/** Waits for the charger. Opens the charging display by itself where the watch allows that, and shows an alert to tap everywhere else. */
public class ChargeService extends Service {
    static final String TAG = "DENGEN";
    static final long[] TRIES = {350, 900, 1800, 3500, 6000};      // ms after plugging in; later ones run only if we are not in front
    static boolean dismissed;                         // the user closed it: leave it closed until the next plug-in
    final Handler h = new Handler(Looper.getMainLooper());
    final BroadcastReceiver r = new BroadcastReceiver() { public void onReceive(Context c, Intent i) {
        Log.i(TAG, "event " + i.getAction());
        h.removeCallbacksAndMessages(null);
        if (Intent.ACTION_POWER_CONNECTED.equals(i.getAction())) plugged();
        else {
            if (ChargeActivity.focused || (cover != null && cover.getVisibility() == View.VISIBLE))       // straight back to the watch face, not Google's screen
                startActivity(new Intent(Intent.ACTION_MAIN).addCategory(Intent.CATEGORY_HOME).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_NO_ANIMATION));
            notes().cancel(2); h.postDelayed(() -> { uncover(); ChargeActivity.close(); }, 300);
        }
    }};
    /** Watches since Wear OS 4 have no screen for granting this; it can only be given from a computer */
    boolean opens() { return android.provider.Settings.canDrawOverlays(this); }
    NotificationManager notes() { return getSystemService(NotificationManager.class); }
    void tell() {
        PendingIntent p = PendingIntent.getActivity(this, 0, new Intent(this, ChargeActivity.class).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK), PendingIntent.FLAG_IMMUTABLE);
        notes().notify(2, new Notification.Builder(this, "c").setSmallIcon(R.drawable.note).setContentTitle("Charging").setContentText("Tap to open Dengen").setContentIntent(p).setAutoCancel(true).setCategory(Notification.CATEGORY_STATUS).build()); Log.i(TAG, "alert shown");
    }
    static ChargeService live; ChargeView cover;
    /** The same picture as a layer above every app, so Google's screen is hidden until our activity is in front. */
    void prepare() {                                  // attached but invisible: costs nothing while waiting, and shows at once
        if (cover != null || !android.provider.Settings.canDrawOverlays(this)) return;
        WindowManager.LayoutParams p = new WindowManager.LayoutParams(-1, -1, WindowManager.LayoutParams.TYPE_APPLICATION_OVERLAY,
            WindowManager.LayoutParams.FLAG_NOT_FOCUSABLE | WindowManager.LayoutParams.FLAG_LAYOUT_IN_SCREEN | WindowManager.LayoutParams.FLAG_LAYOUT_NO_LIMITS
            | WindowManager.LayoutParams.FLAG_HARDWARE_ACCELERATED | WindowManager.LayoutParams.FLAG_SHOW_WHEN_LOCKED | WindowManager.LayoutParams.FLAG_TURN_SCREEN_ON, android.graphics.PixelFormat.OPAQUE);
        p.windowAnimations = R.style.NoAnim; cover = new ChargeView(this); cover.setVisibility(View.GONE); getSystemService(WindowManager.class).addView(cover, p);
    }
    void cover() {
        prepare(); if (cover == null) return;
        h.postDelayed(this::uncover, 9000);           // whatever happens, never leave it up
        cover.setVisibility(View.VISIBLE); cover.start(); Log.i(TAG, "cover on, after event ms=" + (SystemClock.uptimeMillis() - ChargeView.plugged));
    }
    void uncover() { if (cover == null || cover.getVisibility() == View.GONE) return; cover.stop(); cover.setVisibility(View.GONE); Log.i(TAG, "cover off"); }
    static void uncoverSoon() { ChargeService s = live; if (s != null && s.cover != null) s.h.postDelayed(s::uncover, 400); }
    boolean onCharger() { Intent b = registerReceiver(null, new IntentFilter(Intent.ACTION_BATTERY_CHANGED)); return b != null && b.getIntExtra(BatteryManager.EXTRA_PLUGGED, 0) != 0; }
    static boolean closed(Context c) { return c.getSharedPreferences("state", 0).getBoolean("closed", false); }
    static void closed(Context c, boolean v) { dismissed = v; c.getSharedPreferences("state", 0).edit().putBoolean("closed", v).apply(); }     // saved, so it survives being killed
    void plugged() { closed(this, false); ChargeView.plugged = SystemClock.uptimeMillis(); if (!opens()) { if (!ChargeActivity.focused) tell(); return; } cover(); for (int n = 0; n < TRIES.length; n++) { final int k = n; h.postDelayed(() -> open(k), TRIES[n]); } }
    void open(int n) {
        if (dismissed || ChargeActivity.focused) { Log.i(TAG, "try " + n + " skipped dismissed=" + dismissed + " focused=" + ChargeActivity.focused); return; }
        Log.i(TAG, "try " + n + " opening");
        startActivity(new Intent(this, ChargeActivity.class).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_NO_ANIMATION).putExtra("auto", true));
    }
    @Override public void onCreate() {
        super.onCreate(); live = this;
        notes().createNotificationChannel(new NotificationChannel("w", "Waiting for charger", NotificationManager.IMPORTANCE_MIN)); notes().createNotificationChannel(new NotificationChannel("c", "Charging", NotificationManager.IMPORTANCE_HIGH));
        startForeground(1, new Notification.Builder(this, "w").setSmallIcon(R.drawable.note).setContentTitle("Waiting for charger").setOngoing(true).build());
        IntentFilter f = new IntentFilter(Intent.ACTION_POWER_CONNECTED); f.addAction(Intent.ACTION_POWER_DISCONNECTED); f.setPriority(999);
        registerReceiver(r, f, RECEIVER_EXPORTED);    // both are protected broadcasts: only the system can send them
        prepare(); Log.i(TAG, "service ready, cover prepared=" + (cover != null));
    }
    @Override public int onStartCommand(Intent i, int a, int b) {
        // restarted while already on the charger: no plug-in signal will come, so open now
        // i == null: the system killed the app and brought it back; reopen too, unless the user had closed the screen
        boolean back = i == null, boot = !back && i.getBooleanExtra("boot", false); if (back) Log.i(TAG, "restarted by the system, on charger=" + onCharger() + " closed by user=" + closed(this));
        if ((boot || back && !closed(this)) && onCharger()) plugged();
        return START_STICKY;
    }
    @Override public void onDestroy() { live = null; notes().cancel(2); uncover(); if (cover != null) { getSystemService(WindowManager.class).removeViewImmediate(cover); cover = null; } h.removeCallbacksAndMessages(null); unregisterReceiver(r); super.onDestroy(); }
    @Override public IBinder onBind(Intent i) { return null; }
}
