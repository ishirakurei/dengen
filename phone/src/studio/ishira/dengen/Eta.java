package studio.ishira.dengen;
/** Time to full for when Android has none (wireless charging on the Pixel 7 Pro reports 0): measures how fast the charge counter
 *  climbs over the last 10 minutes and allows for the slowdown near the end. */
class Eta {
    static final long WINDOW = 600000, FIRST = 60000, STEP = 5000; static final double KNEE = 85, END = .35;   // full speed to 85%, then down to 35% of it
    final java.util.ArrayDeque<long[]> seen = new java.util.ArrayDeque<>(); double speed; long shown;      // speed: uAh per ms at full speed
    static double pace(double v) { return v <= KNEE ? 1 : 1 - (1 - END) * (v - KNEE) / (100 - KNEE); }
    /** how much full-speed charging is left from v% to 100%, in % */
    static double work(double v) { double k = (1 - END) / (100 - KNEE), u = Math.max(v, KNEE); return Math.max(0, KNEE - v) + Math.log(pace(u) / END) / k; }
    void reset() { seen.clear(); speed = 0; shown = 0; }
    /** ms to full, or 0 while unknown. full: battery size in uAh */
    long read(long now, double pct, long counter, double full, boolean charging) {
        if (counter <= 0 || full <= 0) return 0;       // not known yet: keep the remembered speed
        if (!charging || pct >= 100) { seen.clear(); return shown = 0; }
        if (!seen.isEmpty() && (counter < seen.peekLast()[1] - 20000 || now < seen.peekLast()[0])) reset();
        if (seen.isEmpty() || now - seen.peekLast()[0] >= STEP) {
            seen.add(new long[]{ now, counter }); while (now - seen.peekFirst()[0] > WINDOW) seen.removeFirst();
            long[] a = seen.peekFirst(); long dt = now - a[0];
            if (dt >= FIRST) speed = Math.max(0, (counter - a[1]) / (double) dt / pace(pct));
        }
        if (speed <= 0) return shown = 0;
        double ms = work(pct) / 100 * full / speed; if (ms > 36000000) return shown = 0;        // over 10 hours: not really charging
        return shown = shown <= 0 ? (long) ms : (long) (shown + (ms - shown) * .05);
    }
}
