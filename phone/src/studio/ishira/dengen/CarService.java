package studio.ishira.dengen;
import android.app.*; import android.content.*; import android.database.Cursor; import android.hardware.*; import android.hardware.display.DisplayManager; import android.net.Uri; import android.os.*; import android.provider.Settings; import android.util.Log; import android.view.Display;
/** Opens the picture where the screen saver cannot. Android Auto: charging + car connected + phone locked or its screen going off. Open right away: charging + plugged in while locked, or the screen turned off by hand. Sleeps the rest of the time. Runs only when one of them is turned on in the app. */
public class CarService extends Service {
    static boolean pretend;        // tests only, see TestReceiver
    HandlerThread t; Handler h;
    static boolean wanted(Context c) { Prefs p = new Prefs(c); return (p.car() || p.now()) && Settings.canDrawOverlays(c); }
    /** starts or stops it to match the switch in the app */
    static void sync(Context c) { Intent i = new Intent(c, CarService.class); if (wanted(c)) c.startForegroundService(i); else c.stopService(i); }
    /** power: plugged in. dark: the phone's own screen is off. locked: the lock screen is up. */
    boolean power, dark, locked; DisplayManager screens; Prefs s; /** the screen saver itself is showing, and when it last closed */ boolean dream; long woke = -9999;
    final Runnable look = () -> tick("lock"), again = () -> check("again");
    final BroadcastReceiver r = new BroadcastReceiver() { @Override public void onReceive(Context c, Intent i) { String a = i.getAction();
        h.post(() -> {
            // Android announces the always-on display the same way, but then the phone counts as asleep
            if (Intent.ACTION_DREAMING_STARTED.equals(a)) { boolean real = getSystemService(PowerManager.class).isInteractive(); if (dream && !real) woke = SystemClock.elapsedRealtime(); dream = real; if (dream) h.removeCallbacks(soon); return; } if (Intent.ACTION_DREAMING_STOPPED.equals(a)) { if (dream) woke = SystemClock.elapsedRealtime(); dream = false; return; }
            if (Intent.ACTION_POWER_DISCONNECTED.equals(a)) { power = false; h.removeCallbacks(soon); h.removeCallbacks(look); h.removeCallbacks(again); shut("unplugged"); return; }
            if (Intent.ACTION_SCREEN_OFF.equals(a) || Intent.ACTION_SCREEN_ON.equals(a) || Intent.ACTION_USER_PRESENT.equals(a)) { tick(a); return; }
            if (Intent.ACTION_POWER_CONNECTED.equals(a)) { power = true; h.removeCallbacks(again); h.postDelayed(again, 1500); if (s.now() && (screenOff() || getSystemService(KeyguardManager.class).isKeyguardLocked())) later(900); }      // the car can take a moment to answer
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
        if (off && a == null && power && s.now()) later(500);       // a screen saver closed with the power button stays closed
        if ((off || shut) && a == null) check(why);
        if (!locked && !dark && power && car()) h.postDelayed(look, 1000);
    }
    /** Open right away: a moment later, unless something covers the front of the phone, like a pocket or a table */
    final Runnable soon = this::open; void later(int ms) { h.removeCallbacks(soon); h.postDelayed(soon, ms); }
    void open() {
        if (!ready()) return; SensorManager m = getSystemService(SensorManager.class); Sensor q = m.getDefaultSensor(Sensor.TYPE_PROXIMITY); if (q == null) { show("no cover sensor"); return; }
        boolean[] done = {false}; SensorEventListener[] l = new SensorEventListener[1]; Runnable give = () -> { if (done[0]) return; done[0] = true; m.unregisterListener(l[0]); show("cover unknown"); };
        l[0] = new SensorEventListener() { @Override public void onAccuracyChanged(Sensor x, int a) { } @Override public void onSensorChanged(SensorEvent e) { if (done[0]) return; done[0] = true; h.removeCallbacks(give); m.unregisterListener(this); if (e.values[0] < Math.min(5, q.getMaximumRange())) Log.i(PhoneView.TAG, "covered, stays off"); else show("clear"); } };
        m.registerListener(l[0], q, SensorManager.SENSOR_DELAY_FASTEST, h); h.postDelayed(give, 700);
    }
    boolean ready() { return power && s.now() && !dream && SystemClock.elapsedRealtime() - woke > 2500 && CarActivity.now == null && (screenOff() || getSystemService(KeyguardManager.class).isKeyguardLocked()); }
    void show(String why) { if (!ready()) return; Log.i(PhoneView.TAG, "open right away: " + why); startActivity(new Intent(this, CarActivity.class).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_NO_ANIMATION)); }
    void shut(String why) { getMainExecutor().execute(() -> { CarActivity a = CarActivity.now; if (a != null) a.close(why); }); }
    @Override public void onCreate() {
        super.onCreate(); s = new Prefs(this); getSystemService(NotificationManager.class).createNotificationChannel(new NotificationChannel("w", "Waiting to open", NotificationManager.IMPORTANCE_MIN));
        note();
        t = new HandlerThread("car"); t.start(); h = new Handler(t.getLooper());
        IntentFilter f = new IntentFilter(Intent.ACTION_SCREEN_OFF); f.addAction(Intent.ACTION_SCREEN_ON); f.addAction(Intent.ACTION_USER_PRESENT); f.addAction(Intent.ACTION_POWER_CONNECTED); f.addAction(Intent.ACTION_POWER_DISCONNECTED); f.addAction(Intent.ACTION_DREAMING_STARTED); f.addAction(Intent.ACTION_DREAMING_STOPPED); f.addAction("androidx.car.app.connection.action.CAR_CONNECTION_UPDATED");
        if (Build.VERSION.SDK_INT >= 33) registerReceiver(r, f, RECEIVER_EXPORTED); else registerReceiver(r, f); Log.i(PhoneView.TAG, "car service waiting");
        screens = getSystemService(DisplayManager.class); h.post(() -> { Intent b = registerReceiver(null, new IntentFilter(Intent.ACTION_BATTERY_CHANGED)); power = b != null && b.getIntExtra(BatteryManager.EXTRA_PLUGGED, 0) != 0; dark = screenOff(); locked = getSystemService(KeyguardManager.class).isKeyguardLocked(); tick("start"); }); screens.registerDisplayListener(d, h);
    }
    void note() { startForeground(1, new Notification.Builder(this, "w").setSmallIcon(R.drawable.bolt).setContentTitle(s.now() ? "Waiting for the charger" : "Waiting for the car").setOngoing(true).setContentIntent(PendingIntent.getActivity(this, 0, new Intent(this, SetupActivity.class), PendingIntent.FLAG_IMMUTABLE)).build()); }
    /** Android Auto's public answer: 0 = no car, 1 = built into the car, 2 = phone connected to a car screen */
    boolean car() {
        if (!s.car()) return false; if (pretend) return true;
        try (Cursor c = getContentResolver().query(Uri.parse("content://androidx.car.app.connection"), new String[]{"CarConnectionState"}, null, null, null)) {
            int k = c == null ? -1 : c.getColumnIndex("CarConnectionState"); return k >= 0 && c.moveToNext() && c.getInt(k) == 2;
        } catch (Exception e) { Log.i(PhoneView.TAG, "car state unknown: " + e); return false; }
    }
    void check(String why) {
        boolean free = screenOff() || getSystemService(KeyguardManager.class).isKeyguardLocked(), car = car();
        Log.i(PhoneView.TAG, "check " + why.substring(why.lastIndexOf('.') + 1) + " power=" + power + " locked/off=" + free + " car=" + car);
        CarActivity a = CarActivity.now;
        if (!car) { if (a != null && !s.now()) getMainExecutor().execute(() -> a.close("car gone")); return; }
        if (power && free && a == null) startActivity(new Intent(this, CarActivity.class).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_NO_ANIMATION));
    }
    @Override public int onStartCommand(Intent i, int f, int id) { note(); if (i != null && i.hasExtra("why")) h.post(() -> check(i.getStringExtra("why"))); return START_STICKY; }
    @Override public void onDestroy() { unregisterReceiver(r); screens.unregisterDisplayListener(d); t.quit(); if (CarActivity.now != null) CarActivity.now.close("turned off"); super.onDestroy(); }
    @Override public IBinder onBind(Intent i) { return null; }
}
