package studio.ishira.dengen;
import android.app.Activity; import android.content.*; import android.content.pm.ActivityInfo; import android.service.dreams.DreamService; import android.util.Log; import android.view.*;
/** Android's own screen saver: the system opens it while charging and closes it on touch or unplug. */
public class Dream extends DreamService {
    final Stage stage = new Stage(); PhoneView v; Prefs s;
    void light(float b) { WindowManager.LayoutParams p = getWindow().getAttributes(); p.screenBrightness = b; getWindow().setAttributes(p);
        View d = getWindow().getDecorView(); if (d.isAttachedToWindow()) getWindowManager().updateViewLayout(d, p); }     // unlike activities, dreams don't pass changes on by themselves
    @Override public void onAttachedToWindow() {
        super.onAttachedToWindow(); setInteractive(false); setFullscreen(true); setScreenBright(true);
        WindowManager.LayoutParams p = getWindow().getAttributes(); p.layoutInDisplayCutoutMode = WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_ALWAYS; getWindow().setAttributes(p);
        Context c = getWindow().getContext(); while (c instanceof ContextWrapper && !(c instanceof Activity)) c = ((ContextWrapper) c).getBaseContext();
        if (c instanceof Activity) ((Activity) c).setRequestedOrientation(ActivityInfo.SCREEN_ORIENTATION_PORTRAIT);       // always upright
        s = new Prefs(this); v = new PhoneView(this, s.ring()); setContentView(v);
    }
    /** Android's status-icon layer sits above us and copies our window settings as it starts, brightness included; so set ours a second later */
    @Override public void onDreamingStarted() { super.onDreamingStarted(); Log.i(PhoneView.TAG, "start ring=" + s.ring() + " after=" + s.after() + " full=" + s.light(false)); v.start(); stage.run(s, v, 1000, this::light); }
    @Override public void onDreamingStopped() { stage.stop(); if (v != null) v.stop(); Log.i(PhoneView.TAG, "stop"); super.onDreamingStopped(); }
}
