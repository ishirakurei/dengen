package studio.ishira.dengen;
import android.app.Activity; import android.content.*; import android.content.res.ColorStateList; import android.graphics.*; import android.graphics.drawable.*; import android.net.Uri; import android.os.Bundle; import android.provider.Settings; import android.view.*; import android.widget.*; import java.util.function.*;
/** The settings page: which design, how bright, when it dims, a try-out, and the way to Android's own switch. */
public class SetupActivity extends Activity {
    static final int AMB = PhoneView.AMB, RED = PhoneView.RED, LIME = PhoneView.LIME, INK = 0xFFF2EFF7, SOFT = 0xFFABA4B8, TRACK = 0xFF3A2A12, EDGE = 0xFF4A4453;
    LinearLayout box; Prefs s; final LinearLayout[] cards = new LinearLayout[2]; final TextView[] uses = new TextView[2], names = new TextView[2]; TextView state, carState, nowState; Button carB, carHelp, nowB, nowHelp;
    int px(float d) { return Math.round(d * getResources().getDisplayMetrics().density); }
    TextView words(String t, int size, int col, boolean strong) { TextView v = new TextView(this); v.setText(t); v.setTextSize(size); v.setTextColor(col); if (strong) v.setTypeface(Typeface.create("sans-serif-medium", 0)); return v; }
    void add(View v, int top) { LinearLayout.LayoutParams p = new LinearLayout.LayoutParams(-1, -2); p.topMargin = px(top); box.addView(v, p); }
    void head(String t, int top) { TextView v = words(t, 18, LIME, true); v.setAccessibilityHeading(true); add(v, top); }
    /** the name in the clock's own letters */
    class Title extends View {
        final Paint p = new Paint(1); final Path q = new Path(); Title() { super(SetupActivity.this); setContentDescription("Dengen"); setAccessibilityHeading(true); p.setColor(RED); }
        @Override protected void onMeasure(int w, int h) { setMeasuredDimension(MeasureSpec.getSize(w), px(27)); }
        @Override protected void onDraw(Canvas c) { float k = px(26) / 100f, x = -px(2); for (char ch : "DENGEN".toCharArray()) { for (float[] a : Glyphs.of(ch)) { q.rewind(); for (int i = 0; i < a.length; i += 2) { if (i == 0) q.moveTo(x + a[0] * k, a[1] * k); else q.lineTo(x + a[i] * k, a[i + 1] * k); } q.close(); c.drawPath(q, p); } x += 76 * k; } }
    }
    /** a slider that ignores an up or down swipe passing over it */
    class Bar extends SeekBar {
        float x0, y0; boolean mine, off; Bar() { super(SetupActivity.this); }
        @Override public boolean onTouchEvent(MotionEvent e) {
            int a = e.getActionMasked(); if (a == MotionEvent.ACTION_DOWN) { x0 = e.getX(); y0 = e.getY(); mine = off = false; }
            float dx = Math.abs(e.getX() - x0), dy = Math.abs(e.getY() - y0); if (!mine && !off) { if (dx > px(8) && dx >= dy) mine = true; else if (dy > px(8)) { off = true; e.setAction(MotionEvent.ACTION_CANCEL); } } else if (off) return true;
            return super.onTouchEvent(e);
        }
    }
    LinearLayout card(int i, String name, int art) {
        LinearLayout c = new LinearLayout(this); c.setOrientation(LinearLayout.VERTICAL); c.setPadding(px(12), px(12), px(12), px(12)); ImageView v = new ImageView(this); v.setImageResource(art); v.setAdjustViewBounds(true); c.addView(v, new LinearLayout.LayoutParams(-1, -2));
        LinearLayout r = new LinearLayout(this); names[i] = words(name, 17, INK, true); uses[i] = words("In use", 14, AMB, false); uses[i].setGravity(Gravity.END); r.setBaselineAligned(true); r.addView(names[i]); r.addView(uses[i], new LinearLayout.LayoutParams(0, -2, 1)); LinearLayout.LayoutParams p = new LinearLayout.LayoutParams(-1, -2); p.topMargin = px(8); c.addView(r, p);
        c.setFocusable(true); c.setOnClickListener(x -> { s.s.edit().putBoolean("ring", i == 1).apply(); marks(); }); return cards[i] = c;
    }
    void marks() { for (int i = 0; i < 2; i++) { boolean on = s.ring() == (i == 1); GradientDrawable g = new GradientDrawable(); g.setColor(0xFF000000); g.setStroke(px(on ? 2.5f : 1.5f), on ? AMB : EDGE); cards[i].setBackground(new RippleDrawable(ColorStateList.valueOf(0x33FFFFFF), g, null)); uses[i].setVisibility(on ? View.VISIBLE : View.INVISIBLE); names[i].setTextColor(on ? AMB : INK); cards[i].setSelected(on); } }
    void light(float b) { WindowManager.LayoutParams p = getWindow().getAttributes(); p.screenBrightness = b; getWindow().setAttributes(p); }
    void slider(String name, String note, int steps, int start, int top, IntFunction<String> label, IntConsumer save, IntToDoubleFunction glow) {
        LinearLayout r = new LinearLayout(this); TextView v = words(label.apply(start), 18, AMB, true); v.setGravity(Gravity.END); r.addView(words(name, 18, INK, false), new LinearLayout.LayoutParams(0, -2, 1)); r.addView(v); add(r, top);
        SeekBar b = new Bar(); b.setMax(steps); b.setProgress(start); b.setContentDescription(name); b.setStateDescription(label.apply(start)); b.setSplitTrack(false); b.setMinimumHeight(px(48));
        GradientDrawable off = new GradientDrawable(), on = new GradientDrawable(), t = new GradientDrawable(); off.setColor(TRACK); on.setColor(AMB); t.setColor(AMB); t.setSize(px(10), px(26));
        LayerDrawable l = new LayerDrawable(new Drawable[]{off, new ClipDrawable(on, Gravity.START, ClipDrawable.HORIZONTAL)}); l.setId(0, android.R.id.background); l.setId(1, android.R.id.progress); for (int i = 0; i < 2; i++) { l.setLayerHeight(i, px(4)); l.setLayerGravity(i, Gravity.CENTER_VERTICAL | Gravity.FILL_HORIZONTAL); }
        b.setProgressDrawable(l); b.setThumb(t); b.setThumbOffset(px(5)); b.setPadding(px(5), px(8), px(5), px(8)); b.setBackground(null);
        b.setOnSeekBarChangeListener(new SeekBar.OnSeekBarChangeListener() {
            public void onProgressChanged(SeekBar q, int i, boolean user) { v.setText(label.apply(i)); q.setStateDescription(label.apply(i)); if (user) { save.accept(i); if (glow != null && q.isPressed()) light((float) glow.applyAsDouble(i)); } }
            public void onStartTrackingTouch(SeekBar q) { if (glow != null) light((float) glow.applyAsDouble(q.getProgress())); }        // the phone shows the chosen brightness while you hold the slider
            public void onStopTrackingTouch(SeekBar q) { light(WindowManager.LayoutParams.BRIGHTNESS_OVERRIDE_NONE); }
        }); add(b, 0); add(words(note, 14, SOFT, false), 0);
    }
    void bright(String name, String note, boolean dim, int top) { slider(name, note, 100, Math.round(s.at(dim) * 100), top, i -> Prefs.label(i / 100f, dim), i -> s.set(dim, i / 100f), i -> Prefs.value(i / 100f, dim)); }
    final Button[][] pick = new Button[2][2]; final TextView[] roomNote = new TextView[2]; final int[] from = new int[2], to = new int[2];
    /** Auto follows the room's light; Manual keeps the slider's level */
    void level(boolean dim, String name, String autoNote, String note, int top) {
        int k = dim ? 1 : 0; if (!Room.has(this)) { bright(name, note, dim, top); return; }      // no light sensor, no Auto
        LinearLayout r = new LinearLayout(this); TextView t = words(name, 18, INK, false); r.setGravity(Gravity.CENTER_VERTICAL); r.addView(t, new LinearLayout.LayoutParams(0, -2, 1));
        for (int i = 0; i < 2; i++) { boolean auto = i == 0; Button b = pick[k][i] = button(auto ? "Auto" : "Manual", false, AMB, v -> { s.room(dim, auto); picks(dim); }); b.setContentDescription(name + (auto ? ", auto" : ", manual")); b.setTextSize(16); b.setMinHeight(px(48)); b.setMinimumHeight(px(48)); LinearLayout.LayoutParams p = new LinearLayout.LayoutParams(-2, -2); p.leftMargin = px(8); r.addView(b, p); }
        add(r, top); add(roomNote[k] = words(autoNote, 14, SOFT, false), 8);
        from[k] = box.getChildCount(); bright("Level", note, dim, 12); to[k] = box.getChildCount(); picks(dim);
    }
    void picks(boolean dim) {
        int k = dim ? 1 : 0; boolean room = s.room(dim); roomNote[k].setVisibility(room ? View.VISIBLE : View.GONE); for (int i = from[k]; i < to[k]; i++) box.getChildAt(i).setVisibility(room ? View.GONE : View.VISIBLE);
        for (int i = 0; i < 2; i++) { boolean on = room == (i == 0); GradientDrawable g = new GradientDrawable(); g.setColor(on ? AMB : 0xFF000000); g.setStroke(px(1.5f), on ? AMB : EDGE); pick[k][i].setBackground(new RippleDrawable(ColorStateList.valueOf(0x44FFFFFF), g, null)); pick[k][i].setTextColor(on ? 0xFF1A0F00 : INK); pick[k][i].setSelected(on); }
    }
    Button button(String t, boolean solid, int col, View.OnClickListener l) {
        Button b = new Button(this); b.setText(t); b.setAllCaps(false); b.setTextSize(18); b.setTypeface(Typeface.create("sans-serif-medium", 0)); b.setTextColor(solid ? 0xFF1A0F00 : col); GradientDrawable g = new GradientDrawable(); if (solid) g.setColor(col); else { g.setColor(0xFF000000); g.setStroke(px(2), col); }
        b.setBackground(new RippleDrawable(ColorStateList.valueOf(0x44FFFFFF), g, null)); b.setStateListAnimator(null); b.setMinHeight(px(56)); b.setOnClickListener(l); return b;
    }
    @Override protected void onCreate(Bundle q) {
        super.onCreate(q); s = new Prefs(this); box = new LinearLayout(this); box.setOrientation(LinearLayout.VERTICAL); FrameLayout mid = new FrameLayout(this); mid.addView(box, new FrameLayout.LayoutParams(Math.min(getResources().getDisplayMetrics().widthPixels - px(48), px(520)), -2, Gravity.CENTER_HORIZONTAL));
        ScrollView sv = new ScrollView(this); sv.setBackgroundColor(0xFF000000); sv.setClipToPadding(false); sv.addView(mid); setContentView(sv); getWindow().setDecorFitsSystemWindows(false);
        sv.setOnApplyWindowInsetsListener((v, i) -> { Insets n = i.getInsets(WindowInsets.Type.systemBars() | WindowInsets.Type.displayCutout()); v.setPadding(n.left, n.top + px(20), n.right, n.bottom + px(24)); return i; });
        add(new Title(), 0); head("Charging screen", 24); LinearLayout r = new LinearLayout(this); LinearLayout.LayoutParams a = new LinearLayout.LayoutParams(0, -2, 1), b = new LinearLayout.LayoutParams(0, -2, 1); b.leftMargin = px(16); r.addView(card(0, "Panels", R.drawable.thumb_panels), a); r.addView(card(1, "Ring", R.drawable.thumb_ring), b); add(r, 14); marks();
        head("Brightness", 28); level(false, "When plugged in", "Brighter in a bright room, softer in a dark one", "How bright it is at first", 12);
        level(true, "After dimming", "Follows the light in the room, like the always-on display", "How bright it stays while charging", 20);
        int now = 0; for (int i = 0; i < Prefs.AFTER.length; i++) if (Prefs.AFTER[i] == s.after()) now = i;
        slider("Dim after", "From 5 seconds to 5 minutes, or never", Prefs.AFTER.length - 1, now, 20, i -> Prefs.afterLabel(Prefs.AFTER[i]), i -> s.s.edit().putInt("after", Prefs.AFTER[i]).apply(), null);
        add(button("Try it now", true, AMB, v -> startActivity(new Intent(this, ShowActivity.class))), 32); add(button("Turn on in Android settings", false, LIME, v -> settings()), 14); state = words("", 14, SOFT, false); state.setGravity(Gravity.CENTER); add(state, 16);
        head("Open right away", 32); add(words("Samsung and some other phones only start a screen saver when the screen turns off by itself. Turn this on to open Dengen when you plug in or press the power button too.", 14, SOFT, false), 8); nowB = button("", false, LIME, v -> flip("now")); add(nowB, 16); nowState = words("", 14, SOFT, false); nowState.setGravity(Gravity.CENTER); add(nowState, 12); nowHelp = button("Open App info", false, AMB, v -> info()); add(nowHelp, 14);
        head("Android Auto", 32); add(words("Android blocks screen savers while Android Auto is connected. Turn this on to show Dengen on the locked phone in the car too.", 14, SOFT, false), 8); carB = button("", false, LIME, v -> flip("car")); add(carB, 16); carState = words("", 14, SOFT, false); carState.setGravity(Gravity.CENTER); add(carState, 12); carHelp = button("Open App info", false, AMB, v -> info()); add(carHelp, 14);
    }
    @Override protected void onResume() { super.onResume(); String t = "Opens while charging, when the screen turns off by itself."; Boolean on = on(); state.setText(on == null ? t : on ? "It's on.\n" + t : "Not on yet. In Android's screen saver settings, choose Dengen."); state.setTextColor(Boolean.TRUE.equals(on) ? LIME : SOFT); carMarks(); CarService.sync(this); }
    void info() { try { startActivity(new Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS, Uri.parse("package:" + getPackageName()))); } catch (ActivityNotFoundException e) { settings(); } }
    static final String STEP = "One step left: allow Dengen to display over other apps.\n\nIf Android says Disabled, tap it once, then open App info below, tap the three dots at the top and choose Allow restricted settings. Then try again.";
    void nowMarks(boolean ok) { boolean on = s.now(); nowB.setText(!on ? "Turn on" : ok ? "Turn off" : "Allow display over other apps"); nowState.setText(!on ? "Off" : ok ? "It's on. Plug in, or press the power button while charging. A touch closes it." : STEP); nowHelp.setVisibility(on && !ok ? View.VISIBLE : View.GONE); nowState.setTextColor(on && ok ? LIME : SOFT); }
    void carMarks() { boolean on = s.car(), ok = Settings.canDrawOverlays(this); nowMarks(ok); carB.setText(!on ? "Turn on for Android Auto" : ok ? "Turn off for Android Auto" : "Allow display over other apps");
        carState.setText(!on ? "Off" : ok ? "It's on. Opens when the phone is charging and locked in the car." : STEP); carHelp.setVisibility(on && !ok ? View.VISIBLE : View.GONE); carState.setTextColor(on && ok ? LIME : SOFT); }
    void flip(String key) { boolean ok = Settings.canDrawOverlays(this), on = !(s.s.getBoolean(key, false) && ok); s.s.edit().putBoolean(key, on).apply(); carMarks(); CarService.sync(this);
        if (on && !ok) try { startActivity(new Intent(Settings.ACTION_MANAGE_OVERLAY_PERMISSION, Uri.parse("package:" + getPackageName()))); } catch (ActivityNotFoundException e) { settings(); } }
    /** whether Android's screen saver is switched on and set to us; null when this phone doesn't say */
    Boolean on() { try { String c = Settings.Secure.getString(getContentResolver(), "screensaver_components"); int e = Settings.Secure.getInt(getContentResolver(), "screensaver_enabled", -1); return c == null || e < 0 ? null : e == 1 && c.contains(getPackageName() + "/"); } catch (SecurityException x) { return null; } }
    void settings() { for (String a : new String[]{Settings.ACTION_DREAM_SETTINGS, Settings.ACTION_DISPLAY_SETTINGS, Settings.ACTION_SETTINGS}) try { startActivity(new Intent(a)); return; } catch (ActivityNotFoundException | SecurityException e) { } }
}
