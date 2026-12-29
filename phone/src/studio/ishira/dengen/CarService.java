package studio.ishira.dengen;
import android.app.*; import android.content.*; import android.database.Cursor; import android.net.Uri; import android.os.*; import android.provider.Settings; import android.util.Log;
/** Waits for: charging + Android Auto connected + phone locked, or its screen going off. Sleeps the rest of the time. Runs only when it is turned on in the app. */
public class CarService extends Service {
    static boolean pretend;        // tests only, see TestReceiver
    HandlerThread t; Handler h;
    static boolean wanted(Context c) { return new Prefs(c).car() && Settings.canDrawOverlays(c); }
    /** starts or stops it to match the switch in the app */
    static void sync(Context c) { Intent i = new Intent(c, CarService.class); if (wanted(c)) c.startForegroundService(i); else c.stopService(i); }
    final BroadcastReceiver r = new BroadcastReceiver() { @Override public void onReceive(Context c, Intent i) { String a = i.getAction();
        if (Intent.ACTION_POWER_DISCONNECTED.equals(a)) { h.removeCallbacksAndMessages(null); if (CarActivity.now != null) CarActivity.now.close("unplugged"); return; }
        if (Intent.ACTION_SCREEN_OFF.equals(a) && CarActivity.now != null) { CarActivity.now.close("power button"); return; }     // pressed while Dengen shows: leave the screen off
        h.removeCallbacksAndMessages(null); h.post(() -> check(a)); } };
    @Override public void onCreate() {
        super.onCreate(); getSystemService(NotificationManager.class).createNotificationChannel(new NotificationChannel("w", "Waiting for the car", NotificationManager.IMPORTANCE_MIN));
        startForeground(1, new Notification.Builder(this, "w").setSmallIcon(R.drawable.bolt).setContentTitle("Waiting for the car").setOngoing(true).setContentIntent(PendingIntent.getActivity(this, 0, new Intent(this, SetupActivity.class), PendingIntent.FLAG_IMMUTABLE)).build());
        t = new HandlerThread("car"); t.start(); h = new Handler(t.getLooper());
        IntentFilter f = new IntentFilter(Intent.ACTION_SCREEN_OFF); f.addAction(Intent.ACTION_POWER_CONNECTED); f.addAction(Intent.ACTION_POWER_DISCONNECTED); f.addAction("androidx.car.app.connection.action.CAR_CONNECTION_UPDATED");
        if (Build.VERSION.SDK_INT >= 33) registerReceiver(r, f, RECEIVER_EXPORTED); else registerReceiver(r, f); Log.i(PhoneView.TAG, "car service waiting");
    }
    /** Android Auto's public answer: 0 = no car, 1 = built into the car, 2 = phone connected to a car screen */
    boolean car() {
        if (pretend) return true;
        try (Cursor c = getContentResolver().query(Uri.parse("content://androidx.car.app.connection"), new String[]{"CarConnectionState"}, null, null, null)) {
            int k = c == null ? -1 : c.getColumnIndex("CarConnectionState"); return k >= 0 && c.moveToNext() && c.getInt(k) == 2;
        } catch (Exception e) { Log.i(PhoneView.TAG, "car state unknown: " + e); return false; }
    }
    void check(String why) {
        Intent b = registerReceiver(null, new IntentFilter(Intent.ACTION_BATTERY_CHANGED)); boolean power = b != null && b.getIntExtra(BatteryManager.EXTRA_PLUGGED, 0) != 0;
        boolean free = !getSystemService(PowerManager.class).isInteractive() || getSystemService(KeyguardManager.class).isKeyguardLocked(), car = car();
        Log.i(PhoneView.TAG, "check " + why.substring(why.lastIndexOf('.') + 1) + " power=" + power + " locked/off=" + free + " car=" + car);
        CarActivity a = CarActivity.now;
        if (!car) { if (a != null) getMainExecutor().execute(() -> a.close("car gone")); return; }
        if (power && free && a == null) startActivity(new Intent(this, CarActivity.class).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_NO_ANIMATION));
    }
    @Override public int onStartCommand(Intent i, int f, int id) { if (i != null && i.hasExtra("why")) h.post(() -> check(i.getStringExtra("why"))); return START_STICKY; }
    @Override public void onDestroy() { unregisterReceiver(r); t.quit(); if (CarActivity.now != null) CarActivity.now.close("turned off"); super.onDestroy(); }
    @Override public IBinder onBind(Intent i) { return null; }
}
