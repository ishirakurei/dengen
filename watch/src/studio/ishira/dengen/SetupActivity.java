package studio.ishira.dengen;
import android.Manifest; import android.app.Activity; import android.content.*; import android.content.pm.PackageManager; import android.content.res.ColorStateList; import android.graphics.*; import android.graphics.drawable.*; import android.os.*; import android.view.*; import android.widget.*; import java.util.function.*;
/** The settings page. Minus and plus instead of sliders: a sideways swipe on a watch means "go back". */
public class SetupActivity extends Activity {
    static final int AMB = ChargeView.AMB, RED = ChargeView.RED, LIME = ChargeView.LIME, INK = 0xFFF2EFF7, SOFT = 0xFFABA4B8, EDGE = 0xFF4A4453;
    final Handler h = new Handler(Looper.getMainLooper()); LinearLayout box; Prefs s; Button auto; TextView note; ScrollView sv;
    int px(float d) { return Math.round(d * getResources().getDisplayMetrics().density); }
    TextView words(String t, int size, int col, boolean strong) { TextView v = new TextView(this); v.setText(t); v.setTextSize(size); v.setTextColor(col); v.setGravity(Gravity.CENTER); v.setTypeface(Typeface.create(strong ? "sans-serif-medium" : "sans-serif", 0)); return v; }
    void add(View v, int top) { LinearLayout.LayoutParams p = new LinearLayout.LayoutParams(-1, -2); p.topMargin = px(top); box.addView(v, p); }
    class Title extends View {
        final Paint p = new Paint(1); final Path q = new Path(); Title() { super(SetupActivity.this); setContentDescription("Dengen"); setAccessibilityHeading(true); p.setColor(RED); }
        @Override protected void onMeasure(int w, int n) { setMeasuredDimension(MeasureSpec.getSize(w), px(19)); }
        @Override protected void onDraw(Canvas c) { float k = px(18) / 100f, x = (getWidth() - 6 * 76 * k) / 2; for (char ch : "DENGEN".toCharArray()) { for (float[] a : Glyphs.of(ch)) { q.rewind(); for (int i = 0; i < a.length; i += 2) { if (i == 0) q.moveTo(x + a[0] * k, a[1] * k); else q.lineTo(x + a[i] * k, a[i + 1] * k); } q.close(); c.drawPath(q, p); } x += 76 * k; } }
    }
    Button button(String t, int size, boolean solid, int col, View.OnClickListener l) {
        Button b = new Button(this); b.setText(t); b.setAllCaps(false); b.setTextSize(size); b.setTypeface(Typeface.create("sans-serif-medium", 0)); b.setTextColor(solid ? 0xFF1A0F00 : col); b.setPadding(px(8), 0, px(8), 0); b.setMinWidth(0); b.setMinimumWidth(0); b.setMinHeight(px(48)); b.setMinimumHeight(px(48)); b.setStateListAnimator(null);
        GradientDrawable g = new GradientDrawable(); if (solid) g.setColor(col); else { g.setColor(0xFF000000); g.setStroke(px(1.5f), col); } b.setBackground(new RippleDrawable(ColorStateList.valueOf(0x44FFFFFF), g, null)); b.setOnClickListener(l); return b;
    }
    void light(float b) { WindowManager.LayoutParams p = getWindow().getAttributes(); p.screenBrightness = b; getWindow().setAttributes(p); }
    /** the watch shows the new brightness for a moment, so you can judge it */
    void sample(float b) { h.removeCallbacksAndMessages(null); light(b); h.postDelayed(() -> light(WindowManager.LayoutParams.BRIGHTNESS_OVERRIDE_NONE), 2000); }
    static int near(int[] a, int v) { for (int i = 0; i < a.length; i++) if (a[i] == v) return i; return 0; }
    void stepper(String name, int[] steps, int start, IntFunction<String> label, IntConsumer save) {
        add(words(name, 15, INK, false), 14); LinearLayout r = new LinearLayout(this); r.setGravity(Gravity.CENTER_VERTICAL); TextView v = words(label.apply(start), 17, AMB, true); v.setAccessibilityLiveRegion(View.ACCESSIBILITY_LIVE_REGION_POLITE); int[] at = {near(steps, start)}; Button[] b = new Button[2];
        IntConsumer go = d -> { at[0] = Math.max(0, Math.min(steps.length - 1, at[0] + d)); v.setText(label.apply(steps[at[0]])); for (int i = 0; i < 2; i++) b[i].setAlpha(at[0] == (i == 0 ? 0 : steps.length - 1) ? .35f : 1); if (d != 0) save.accept(steps[at[0]]); };
        for (int i = 0; i < 2; i++) { int d = i * 2 - 1; b[i] = button(i == 0 ? "\u2212" : "+", 20, false, AMB, x -> go.accept(d)); b[i].setContentDescription(name + (i == 0 ? ", less" : ", more")); }
        r.addView(b[0], new LinearLayout.LayoutParams(px(48), px(48))); r.addView(v, new LinearLayout.LayoutParams(0, -2, 1)); r.addView(b[1], new LinearLayout.LayoutParams(px(48), px(48))); add(r, 4); go.accept(0);
    }
    void bright(String name, boolean dim) {
        int[] all = Prefs.steps(dim); if (dim && !Room.has(this)) all = java.util.Arrays.copyOfRange(all, 1, all.length);      // no light sensor, no Auto
        stepper(name, all, s.amount(dim), Prefs::label, n -> { s.amount(dim, n); if (n == 0) { h.removeCallbacksAndMessages(null); light(WindowManager.LayoutParams.BRIGHTNESS_OVERRIDE_NONE); } else sample(s.light(dim)); });
        if (dim && all[0] == 0) add(words("Auto follows the light in the room", 13, SOFT, false), 4);
    }
    boolean mayTell() { return checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS) == PackageManager.PERMISSION_GRANTED; }
    boolean opens() { return android.provider.Settings.canDrawOverlays(this); }
    void set(boolean on) { s.s.edit().putBoolean("auto", on).apply(); Intent i = new Intent(this, ChargeService.class); if (on) startForegroundService(i); else stopService(i); show(); }
    void show() {
        boolean on = s.auto() && (opens() || mayTell()); auto.setText(on ? "Turn off" : "Turn on"); auto.setTextColor(on ? INK : LIME); GradientDrawable g = new GradientDrawable(); g.setColor(0xFF000000); g.setStroke(px(1.5f), on ? EDGE : LIME); auto.setBackground(new RippleDrawable(ColorStateList.valueOf(0x44FFFFFF), g, null));
        note.setText(!on ? opens() ? "Off. Turn on to open it when the watch charges." : "Off. Turn on to get an alert when the watch charges." : opens() ? "On. Opens when the watch charges." : "On. Tap the alert when the watch charges."); note.setTextColor(on ? LIME : SOFT);
    }
    @Override protected void onCreate(Bundle q) {
        super.onCreate(q); s = new Prefs(this); int w = getResources().getDisplayMetrics().widthPixels, side = Math.round(w * .14f), end = Math.round(w * .2f); box = new LinearLayout(this); box.setOrientation(LinearLayout.VERTICAL); box.setPadding(side, Math.round(w * .13f), side, end);
        sv = new ScrollView(this); sv.setBackgroundColor(0xFF000000); sv.setVerticalScrollBarEnabled(true); sv.setFocusable(true); sv.setFocusableInTouchMode(true); sv.addView(box); setContentView(sv);
        add(new Title(), 0); add(words("Charging screen", 14, LIME, true), 4); add(button("Try it now", 16, true, AMB, v -> startActivity(new Intent(this, ChargeActivity.class))), 12);
        bright("When plugged in", false); bright("After dimming", true); stepper("Dim after", Prefs.AFTER, s.after(), Prefs::afterLabel, n -> s.s.edit().putInt("after", n).apply());
        TextView t = words("When charging", 15, INK, false); add(t, 18); auto = button("", 16, false, LIME, v -> { if (auto.getText().equals("Turn off")) set(false); else if (opens() || mayTell()) set(true); else requestPermissions(new String[]{Manifest.permission.POST_NOTIFICATIONS}, 1); }); add(auto, 4); note = words("", 13, SOFT, false); add(note, 8);
    }
    @Override public void onRequestPermissionsResult(int r, String[] p, int[] g) { if (mayTell()) set(true); else { show(); note.setText("The alert needs permission. Allow notifications for Dengen in the watch's settings."); } }
    @Override protected void onResume() { super.onResume(); show(); sv.requestFocus(); }          // focus: lets the crown scroll the page
    @Override protected void onPause() { super.onPause(); h.removeCallbacksAndMessages(null); light(WindowManager.LayoutParams.BRIGHTNESS_OVERRIDE_NONE); }
}
