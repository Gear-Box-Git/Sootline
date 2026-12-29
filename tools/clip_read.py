#!/usr/bin/env python3
"""Sums up the numbers tools/clip.sh writes. Usage: clip_read.py a.csv [b.csv ...] [-e] [-t step]

Shake is what is left of a signal after taking away its 0.15 s running mean: the part the eye reads as trembling, not as movement.
-e lists race events. -t prints a row every so many seconds."""
import csv, sys, math
import numpy as np

def load(p):
    r = list(csv.DictReader(open(p))); d = {k: np.array([float(x[k]) for x in r]) for k in r[0] if k != "events"}; d["events"] = [x["events"] for x in r]; return d
def smooth(a, n):
    n = max(3, n | 1); k = np.ones(n) / n; return np.convolve(np.pad(a, n // 2, mode="edge"), k, "valid")
def shake(a, hz): return a - smooth(a, round(hz * .15))
def main():
    a = sys.argv[1:]; ev = "-e" in a; step = float(a[a.index("-t") + 1]) if "-t" in a else 0
    files = [x for x in a if x.endswith(".csv")]
    print(f"{'clip':24}{'hz':>4}{'yaw rate max':>13}{'yaw acc p99':>12}{'roll min/max':>14}{'pitch rate p99':>15}{'shake yaw/pitch/roll mdeg':>27}{'x range':>13}{'y range':>13}{'width':>11}{'xy shake px':>12}{'fov':>9}{'clear':>7}")
    for p in files:
        d = load(p); t = d["t"]; hz = 1 / np.median(np.diff(t)); yaw = np.unwrap(np.radians(d["yaw"])) * 57.2958
        yr = np.gradient(yaw, t); ya = np.gradient(smooth(yr, 3), t); pr = np.gradient(d["pitch"], t); q = slice(5, -5); rms = lambda x: math.sqrt(np.mean(x[q] ** 2))
        sh = [rms(shake(v, hz)) * 1000 for v in (yaw, d["pitch"], d["roll"])]; xy = math.hypot(rms(shake(d["sx"], hz)) * 1920, rms(shake(d["sy"], hz)) * 1080)
        print(f"{p.split('/')[-1][:-4]:24}{hz:4.0f}{abs(yr[q]).max():13.1f}{np.percentile(abs(ya[q]), 99):12.0f}{d['roll'].min():7.1f}/{d['roll'].max():<6.1f}{np.percentile(abs(pr[q]), 99):15.1f}{sh[0]:9.0f}/{sh[1]:6.0f}/{sh[2]:6.0f}     {d['sx'].min():6.2f}-{d['sx'].max():.2f}{d['sy'].min():8.2f}-{d['sy'].max():.2f}{d['sw'].min():6.2f}-{d['sw'].max():.2f}{xy:10.2f}{d['fov'].min():6.0f}-{d['fov'].max():.0f}{d['clear'].min():7.1f}")
        if ev: print("   " + "  ".join(f"{t[i]:.2f} {e}" for i, e in enumerate(d["events"]) if e))
        if step:
            print("     t  speed  steer  yawrate  roll  pitch   fov     sx     sy     sw  craftroll   lat      s rt air   h")
            for x in np.arange(t[0], t[-1], step):
                i = int(np.searchsorted(t, x)); print(f"{t[i]:6.2f}{d['speed'][i]:7.1f}{d['steer'][i]:7.2f}{yr[i]:9.1f}{d['roll'][i]:6.1f}{d['pitch'][i]:7.1f}{d['fov'][i]:6.1f}{d['sx'][i]:7.3f}{d['sy'][i]:7.3f}{d['sw'][i]:7.3f}{d['vis_roll'][i]:11.1f}{d['lat'][i]:6.1f}{d['s'][i]:7.0f}{int(d['route'][i]):3d}{int(d['air'][i]):4d}{d['h'][i]:6.1f}")
main()
