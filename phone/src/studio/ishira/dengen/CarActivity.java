package studio.ishira.dengen;
import android.os.*; import android.util.Log; import android.view.*;
/** The same picture as the screen saver, shown over the lock screen: Android refuses screen savers while Android Auto runs. */
public class CarActivity extends ShowActivity {
    final long since = SystemClock.elapsedRealtime();
    static volatile CarActivity now;        // set until it is closed, also while the screen is off
    @Override protected void onCreate(Bundle b) { now = this; setShowWhenLocked(true); setTurnScreenOn(true); super.onCreate(b); Log.i(PhoneView.TAG, "car screen open"); }
    @Override public boolean dispatchTouchEvent(MotionEvent e) { if (e.getActionMasked() == MotionEvent.ACTION_DOWN) close("touch"); return true; }
    void close(String why) { if (isFinishing()) return; Log.i(PhoneView.TAG, "car screen closed: " + why); if (now == this) now = null; finishAndRemoveTask(); overridePendingTransition(0, 0); }
    @Override protected void onDestroy() { if (now == this) now = null; super.onDestroy(); }
}
