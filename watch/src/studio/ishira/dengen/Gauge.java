package studio.ishira.dengen;
/** Battery level with decimals. The whole number is always the watch's own; the decimals are worked out from the
 *  charge counter (uAh). Full capacity is learned: level L means L% <= counter/full < L+1%, and those limits tighten over time. */
class Gauge {
    double lo = 0, hi = Double.MAX_VALUE, value = -1, rate; int level = -1; long at;
    /** now ms; level %; counter uAh (<=0 unknown); left ms to full (<=0 unknown) */
    void read(long now, int lv, long counter, long left, boolean charging) {
        step(now); double was = value; boolean sameLevel = lv == level; level = lv; at = now;
        rate = charging && left > 0 ? (100.0 - Math.max(value, lv)) / left : 0;
        double est = sameLevel ? was : lv;
        if (counter > 0 && lv > 0 && lv < 100) {
            double a = 100.0 * counter / (lv + 1), b = 100.0 * counter / lv;
            if (Math.max(lo, a) >= Math.min(hi, b)) { lo = a; hi = b; } else { lo = Math.max(lo, a); hi = Math.min(hi, b); }
            est = 200.0 * counter / (lo + hi);
            if (charging && sameLevel) est = Math.max(est, was);       // never count backwards while charging
        }
        value = clamp(est);
    }
    double full() { return hi < Double.MAX_VALUE ? (lo + hi) / 2 : 0; }      // battery size in uAh, 0 unknown
    double clamp(double v) { return level >= 100 ? 100 : Math.max(level, Math.min(level + .99, v)); }
    /** moves on smoothly between readings */
    double step(long now) { if (value >= 0) { value = clamp(value + rate * (now - at)); at = now; } return value; }
}
