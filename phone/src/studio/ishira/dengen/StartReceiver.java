package studio.ishira.dengen;
import android.content.*;
/** Starts the waiting service after the phone restarts or the app is updated, if Android Auto is turned on in the app. */
public class StartReceiver extends BroadcastReceiver {
    @Override public void onReceive(Context c, Intent i) { String a = i.getAction();
        if ((Intent.ACTION_BOOT_COMPLETED.equals(a) || Intent.ACTION_MY_PACKAGE_REPLACED.equals(a)) && CarService.wanted(c)) CarService.sync(c); }
}
