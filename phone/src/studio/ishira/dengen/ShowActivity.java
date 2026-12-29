package studio.ishira.dengen;
import android.app.Activity; import android.content.pm.ActivityInfo; import android.os.Bundle; import android.view.*;
/** "Try it now": the same picture as the screen saver. A touch closes it. */
public class ShowActivity extends Activity {
    final Stage stage = new Stage(); PhoneView v; Prefs s;
    void light(float b) { WindowManager.LayoutParams p = getWindow().getAttributes(); p.screenBrightness = b; getWindow().setAttributes(p); }
    @Override protected void onCreate(Bundle b) {
        super.onCreate(b); setRequestedOrientation(ActivityInfo.SCREEN_ORIENTATION_PORTRAIT); Window w = getWindow(); w.addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        WindowManager.LayoutParams p = w.getAttributes(); p.layoutInDisplayCutoutMode = WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_ALWAYS; w.setAttributes(p);
        s = new Prefs(this); v = new PhoneView(this, s.ring()); setContentView(v); w.setDecorFitsSystemWindows(false); w.getInsetsController().hide(WindowInsets.Type.systemBars());
        w.getInsetsController().setSystemBarsBehavior(WindowInsetsController.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE);
    }
    @Override protected void onStart() { super.onStart(); v.dim = false; v.start(); stage.run(s, v, 0, this::light); }
    @Override protected void onStop() { stage.stop(); v.stop(); super.onStop(); }
    @Override public boolean dispatchTouchEvent(MotionEvent e) { if (e.getActionMasked() == MotionEvent.ACTION_UP) finish(); return true; }
}
