package studio.ishira.dengen;
import android.content.*;
/** Only for adb (it needs the DUMP permission): pretends Android Auto is connected. adb shell am broadcast -n studio.ishira.dengen/.TestReceiver --ez car true */
public class TestReceiver extends BroadcastReceiver {
    @Override public void onReceive(Context c, Intent i) { CarService.pretend = i.getBooleanExtra("car", false); if (CarService.wanted(c)) c.startForegroundService(new Intent(c, CarService.class).putExtra("why", "test")); }
}
