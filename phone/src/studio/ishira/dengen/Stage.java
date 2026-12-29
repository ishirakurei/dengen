package studio.ishira.dengen;
import android.os.*; import java.util.function.Consumer;
/** Bright first, then dim: the same steps for the screen saver and for the try-out. */
class Stage {
    static final long CALM = 15_000;      // after this the picture moves less often and shifts a little each minute, also when it never dims
    final Handler h = new Handler(Looper.getMainLooper());
    Room room;
    void run(Prefs s, PhoneView v, long wait, Consumer<Float> light) {
        stop(); long after = s.after() * 1000L; h.postDelayed(() -> light.accept(s.light(false)), wait);
        if (after > 0) h.postDelayed(() -> {
            if (s.room() && Room.has(v.getContext())) { room = new Room(v.getContext(), n -> light.accept(Prefs.ofNits(n))); room.start(s.fullNits(), s.fullNits()); return; }
            light.accept(s.light(true)); android.util.Log.i(PhoneView.TAG, "dim " + s.light(true)); }, Math.max(after, wait + 100));
        h.postDelayed(() -> v.dim = true, after > 0 ? Math.min(after, CALM) : CALM);
    }
    void stop() { h.removeCallbacksAndMessages(null); if (room != null) { room.stop(); room = null; } }
}
