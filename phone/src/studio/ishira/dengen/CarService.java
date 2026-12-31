package studio.ishira.dengen;
import android.app.*; import android.content.*; import android.database.Cursor; import android.hardware.display.DisplayManager; import android.net.Uri; import android.os.*; import android.provider.Settings; import android.util.Log; import android.view.Display;
/** Waits for: charging + Android Auto connected + phone locked, or its screen going off. Sleeps the rest of the time. Runs only when it is turned on in the app. */
public class CarService extends Service {
    static boolean pretend;        // tests only, see TestReceiver
    HandlerThread t; Handler h;
    static boolean wanted(Context c) { return new Prefs(c).car() && Settings.canDrawOverlays(c); }
    /** starts or stops it to match the switch in the app */
    static void sync(Context c) { Intent i = new Intent(c, CarService.class); if (wanted(c)) c.startForegroundService(i); else c.stopService(i); }
    /** power: plugged in. dark: the phone's own screen is off. locked: the lock screen is up. */
    boolean power, dark, locked; DisplayManager screens;
    final Runnable look = () -> tick("lock"), again = () -> check("again");
    final BroadcastReceiver r = new BroadcastReceiver() { @Override public void onReceive(Context c, Intent i) { String a = i.getAction();
        h.post(() -> {
            if (Intent.ACTION_POWER_DISCONNECTED.equals(a)) { power = false; h.removeCallbacks(look); h.removeCallbacks(again); shut("unplugged"); return; }
            if (Intent.ACTION_SCREEN_OFF.equals(a) || Intent.ACTION_USER_PRESENT.equals(a)) { tick(a); return; }
            if (Intent.ACTION_POWER_CONNECTED.equals(a)) { power = true; h.removeCallbacks(again); h.postDelayed(again, 1500); }      // the car can take a moment to answer
            check(a); tick(a); }); } };
    /** With Android Auto connected the car's picture counts as a second screen that is still on, so Android never says "screen off" when the phone is locked. The phone's own screen does say it. */
    final DisplayManager.DisplayListener d = new DisplayManager.DisplayListener() {
        @Override public void onDisplayAdded(int id) { } @Override public void onDisplayRemoved(int id) { }
        @Override public void onDisplayChanged(int id) { if (id == Display.DEFAULT_DISPLAY && dark != screenOff()) tick("screen"); } };
    boolean screenOff() { return screens.getDisplay(Display.DEFAULT_DISPLAY).getState() != Display.STATE_ON || !getSystemService(PowerManager.class).isInteractive(); }
    /** acts once when the phone becomes locked or its screen goes off. While it is unlocked in the car it looks once a second, because the lock comes seconds before the screen says it is off. */
    void tick(String why) {
        boolean k = screenOff(), l = getSystemService(KeyguardManager.class).isKeyguardLocked(), off = k && !dark, shut = l && !locked; dark = k; locked = l; h.removeCallbacks(look);
        CarActivity a = CarActivity.now;
        if (off && a != null && SystemClock.elapsedRealtime() - a.since > 2500) { h.removeCallbacks(again); shut("power button"); return; }     // pressed while Dengen shows: leave the screen off
        if ((off || shut) && a == null) check(why);
        if (!locked && !dark && power && car()) h.postDelayed(look, 1000);
    }
    void shut(String why) { getMainExecutor().execute(() -> { CarActivity a = CarActivity.now; if (a != null) a.close(why); }); }
    @Override public void onCreate() {
        super.onCreate(); getSystemService(NotificationManager.class).createNotificationChannel(new NotificationChannel("w", "Waiting for the car", NotificationManager.IMPORTANCE_MIN));
        startForeground(1, new Notification.Builder(this, "w").setSmallIcon(R.drawable.bolt).setContentTitle("Waiting for the car").setOngoing(true).setContentIntent(PendingIntent.getActivity(this, 0, new Intent(this, SetupActivity.class), PendingIntent.FLAG_IMMUTABLE)).build());
        t = new HandlerThread("car"); t.start(); h = new Handler(t.getLooper());
        IntentFilter f = new IntentFilter(Intent.ACTION_SCREEN_OFF); f.addAction(Intent.ACTION_USER_PRESENT); f.addAction(Intent.ACTION_POWER_CONNECTED); f.addAction(Intent.ACTION_POWER_DISCONNECTED); f.addAction("androidx.car.app.connection.action.CAR_CONNECTION_UPDATED");
        if (Build.VERSION.SDK_INT >= 33) registerReceiver(r, f, RECEIVER_EXPORTED); else registerReceiver(r, f); Log.i(PhoneView.TAG, "car service waiting");
        screens = getSystemService(DisplayManager.class); h.post(() -> { Intent b = registerReceiver(null, new IntentFilter(Intent.ACTION_BATTERY_CHANGED)); power = b != null && b.getIntExtra(BatteryManager.EXTRA_PLUGGED, 0) != 0; dark = screenOff(); locked = getSystemService(KeyguardManager.class).isKeyguardLocked(); tick("start"); }); screens.registerDisplayListener(d, h);
    }
    /** Android Auto's public answer: 0 = no car, 1 = built into the car, 2 = phone connected to a car screen */
    boolean car() {
        if (pretend) return true;
        try (Cursor c = getContentResolver().query(Uri.parse("content://androidx.car.app.connection"), new String[]{"CarConnectionState"}, null, null, null)) {
            int k = c == null ? -1 : c.getColumnIndex("CarConnectionState"); return k >= 0 && c.moveToNext() && c.getInt(k) == 2;
        } catch (Exception e) { Log.i(PhoneView.TAG, "car state unknown: " + e); return false; }
    }
    void check(String why) {
        boolean free = screenOff() || getSystemService(KeyguardManager.class).isKeyguardLocked(), car = car();
        Log.i(PhoneView.TAG, "check " + why.substring(why.lastIndexOf('.') + 1) + " power=" + power + " locked/off=" + free + " car=" + car);
        CarActivity a = CarActivity.now;
        if (!car) { if (a != null) getMainExecutor().execute(() -> a.close("car gone")); return; }
        if (power && free && a == null) startActivity(new Intent(this, CarActivity.class).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_NO_ANIMATION));
    }
    @Override public int onStartCommand(Intent i, int f, int id) { if (i != null && i.hasExtra("why")) h.post(() -> check(i.getStringExtra("why"))); return START_STICKY; }
    @Override public void onDestroy() { unregisterReceiver(r); screens.unregisterDisplayListener(d); t.quit(); if (CarActivity.now != null) CarActivity.now.close("turned off"); super.onDestroy(); }
    @Override public IBinder onBind(Intent i) { return null; }
}
