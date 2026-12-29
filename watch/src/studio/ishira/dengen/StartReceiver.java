package studio.ishira.dengen;
import android.content.*;
/** Starts waiting for the charger again after the watch restarts or the app is updated, if the user has turned that on. */
public class StartReceiver extends BroadcastReceiver {
    @Override public void onReceive(Context c, Intent i) {
        String a = i.getAction(); if (!Intent.ACTION_BOOT_COMPLETED.equals(a) && !Intent.ACTION_MY_PACKAGE_REPLACED.equals(a) || !new Prefs(c).auto()) return;
        c.startForegroundService(new Intent(c, ChargeService.class).putExtra("boot", Intent.ACTION_BOOT_COMPLETED.equals(a)));
    }
}
