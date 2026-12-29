"""Reads what ingame.sh and cases.sh recorded and says how the mix behaves. Numbers first, pictures with --pic folder.
Usage: python listen.py out/stacks2.wav [more.wav ...] [--pic folder]
Balance is per bus in LUFS. Warnings are measured in their own best third-octave band against everything else at that moment."""
import csv, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from view import *

H = .05; W = n_(H)
def wav(p):
    from scipy.io import wavfile
    r, x = wavfile.read(p); assert r == SR; return x.T.astype(np.float32) / 32768
def pw(x):
    """Mean power in steps of 50 ms."""
    k = x.shape[-1] // W; return (x[:, :k * W].reshape(2, k, W) ** 2).mean((0, 2)) + 1e-12
def ld(p): return 10 * np.log10(p)
def loud(x):
    """Loudness in steps of 50 ms, both channels together, on the LUFS scale."""
    return -.691 + ld(pw(kweight(x)) * 2)
def gated(L):
    a = L[L > -70]; 
    if len(a) == 0: return -99.
    m = lambda v: 10 * np.log10(np.mean(10 ** (v / 10))); g = m(a) - 10; return m(a[a > g])
THIRD = 1000 * 2 ** (np.arange(-10, 13) / 3)
def bands3(x, F=2048):
    """Power in third octaves, one row per 50 ms."""
    m = x.mean(0) if x.ndim == 2 else x; k = len(m) // W; win = np.hanning(F); p = np.pad(m, (F // 2, F)); f = np.fft.rfftfreq(F, 1 / SR); out = np.empty((k, len(THIRD)))
    ix = [(np.searchsorted(f, c * 2 ** (-1 / 6)), max(np.searchsorted(f, c * 2 ** (1 / 6)), np.searchsorted(f, c * 2 ** (-1 / 6)) + 1)) for c in THIRD]
    for a in range(0, k, 2000):
        i = np.arange(a, min(k, a + 2000)); S = np.abs(np.fft.rfft(np.stack([p[j * W + W // 2:j * W + W // 2 + F] for j in i]) * win)) ** 2
        for b, (u, v) in enumerate(ix): out[i, b] = S[:, u:v].sum(1)
    return out + 1e-9
def runs(mask, join=0):
    """Pairs (from, to) where mask is true. Gaps of up to join steps are closed."""
    o = []
    for i in np.nonzero(mask)[0]:
        if o and i - o[-1][1] <= join: o[-1][1] = i + 1
        else: o.append([i, i + 1])
    return o
class Take:
    def __init__(s, path):
        base = path[:-4]; rows = list(csv.reader(open(base + ".csv"))); head = rows[0]; rows = rows[1:]; s.name = os.path.basename(base); s.mix = wav(path); s.n = s.mix.shape[1]; s.k = s.n // W
        t = np.array([float(r[0]) for r in rows]); s.t = np.arange(s.k) * H; near = np.clip(np.searchsorted(t, s.t), 0, len(t) - 1); s.rows, s.at = rows, near; s.head = head
        num = lambda c: np.array([float(r[head.index(c)] or 0) for r in rows]); s.col = lambda c: num(c)[near]; s.text = lambda c: [rows[i][head.index(c)] for i in near]
        s.bus = {}
        for b in head[2:head.index("music")]:
            x = wav(f"{base}_{b}.wav"); x = np.pad(x, ((0, 0), (0, max(0, s.n - x.shape[1]))))[:, :s.n]; s.bus[b] = x * db(np.interp(np.arange(s.n) / SR, t, num(b))).astype(np.float32)
        # Buses that feed others are lifted out of them, so the parts add up to the whole.
        B = s.bus; up = lambda b: db(np.interp(np.arange(s.n) / SR, t, num(b)))
        s.all = B["Music"] + B["Sfx"] + B["Voice"] + B["Ambience"]
        s.part = {"Voice": B["Voice"], "Ambience": B["Ambience"]}
        g = up("Sfx"); s.part["Alert"] = B["Alert"] * g; w = B["World"] * g; s.part["Engines"] = B["Engines"] * up("World") * g; s.part["World"] = w - s.part["Engines"]; s.part["Other"] = B["Sfx"] - w - s.part["Alert"]
        s.part["Hum"] = B["Hum"] * up("Music") if "Hum" in B else np.zeros((2, s.n)); s.part["Band"] = B["Music"] - s.part["Hum"]
        s.L = {k: loud(v) for k, v in s.part.items()}; s.L["Mix"] = loud(s.mix)
        ev = {}
        for r in rows:
            for e in r[-1].split(): ev.setdefault(e, []).append(float(r[0]))
        s.ev = ev
NAMES = ("Mix", "Band", "Hum", "Engines", "World", "Other", "Alert", "Voice", "Ambience")
def report(s, pics=None):
    clock = s.col("clock"); race = clock > 0; on = race if race.sum() > 100 else np.ones(s.k, bool); L = s.L; e = lambda v: 10 * np.log10(np.mean(10 ** (v / 10)))
    print(f"\n=== {s.name}  {s.t[-1]:.0f} s, music {', '.join(dict.fromkeys(m for m in s.text('music') if m))}")
    print("  loudness   " + "  ".join(f"{b} {gated(L[b][on]):.1f}" for b in NAMES))
    pk = np.abs(s.all).max(0); k = s.k; pp = pk[:k * W].reshape(k, W).max(1); over = 20 * np.log10(np.maximum(pp / db(-.6), 1)); m = s.mix
    print(f"  peak {np.abs(m).max():.2f}, limiter at work {np.mean(over > .1) * 100:.1f}% of the time, deepest {over.max():.1f} dB, over 3 dB {np.mean(over > 3) * 100:.2f}%")
    step = max(5, int(round(s.t[-1] / 24 / 5)) * 5); n = int(step / H)
    print(f"  every {step} s"); [print(f"    {b:8s} " + " ".join(f"{e(L[b][i:i + n]):4.0f}" for i in range(0, k - n // 2, n))) for b in NAMES if gated(L[b]) > -60]
    if race.any(): print("    lap      " + " ".join(f"{s.col('lap')[min(k - 1, i + n // 2)]:4.0f}" for i in range(0, k - n // 2, n)))
    me = L["Engines"] - L["Band"]; quiet = on & (s.col("air") < .1) & (s.col("near") < .5)
    if race.any(): print(f"  engines over music: middle {np.median(me[quiet]):+.1f} dB, 10th {np.percentile(me[quiet], 10):+.1f}, 90th {np.percentile(me[quiet], 90):+.1f}")
    # Harshness: 2-5 kHz against the body of the sound.
    B = bands3(s.mix); f = THIRD; body = B[:, (f > 200) & (f < 1600)].sum(1); harsh = ld(B[:, (f > 1900) & (f < 5100)].sum(1) / body); loudm = L["Mix"] > gated(L["Mix"]) - 6
    print(f"  2-5 kHz against 200-1600 Hz: middle {np.median(harsh[loudm]):+.1f} dB, 95th {np.percentile(harsh[loudm], 95):+.1f} dB")
    # Warnings
    A = s.part["Alert"]; La = L["Alert"]; hit = [r for r in runs(La > -45, 1) if La[r[0]:r[1]].max() > -34]  # quieter than that is a tail
    if hit:
        BA = bands3(A); BR = bands3(s.all - A); mar = []
        for a, b in hit:
            # Judged at each sound's loudest 100 ms, in the band where it stands out best.
            i = a + int(np.argmax(La[a:b])); i0, i1 = i, min(s.k, i + 2); r = ld(BA[i0:i1].sum(0) / BR[i0:i1].sum(0)); big = BA[i0:i1].sum(0); r = np.where(big > big.max() * .1, r, -99); mar.append((r.max(), THIRD[np.argmax(r)], s.t[a]))
        v = np.array([q[0] for q in mar]); print(f"  warnings {len(v)}: over the bed in their band, lowest {v.min():+.1f} dB, 10th {np.percentile(v, 10):+.1f}, middle {np.median(v):+.1f}, under 6 dB {np.sum(v < 6)}. Weakest " + ", ".join(f"{q[2]:.1f}s {q[0]:+.0f} at {q[1]:.0f} Hz" for q in sorted(mar)[:4]))
    say = runs(L["Voice"] > -40, 8); say = [r for r in say if r[1] - r[0] > 8]
    if say:
        BV = bands3(s.part["Voice"]); BR = bands3(s.all - s.part["Voice"]); BM = bands3(s.bus["Music"]); sp = (f > 480) & (f < 3300); o = []; om = []
        for a, b in say:
            q = np.arange(a, b)[L["Voice"][a:b] > np.median(L["Voice"][a:b]) - 3]; o.append(ld(BV[q][:, sp].sum() / BR[q][:, sp].sum())); om.append(ld(BV[q][:, sp].sum() / BM[q][:, sp].sum()))
        print(f"  radio {len(say)} lines: over everything at 500-3000 Hz middle {np.median(o):+.1f} dB, lowest {min(o):+.1f}; over music alone middle {np.median(om):+.1f}, lowest {min(om):+.1f}")
    ch = (s.col("charged") > 0) & (s.col("left") >= 0)
    if ch.any():
        left = s.col("left"); print("  charge held, seconds left: hum over band, hum share of all music power, music over engines")
        for a in (8, 6, 4, 2, 1, .0):
            q = ch & (left >= a) & (left < a + (1 if a < 2 else 2))
            if q.any(): h, b, g = (np.mean(10 ** (L[x][q] / 10)) for x in ("Hum", "Band", "Engines")); print(f"    {a:.0f}-{a + (1 if a < 2 else 2):.0f}  {ld(h / b):+6.1f} dB  {h / (h + b) * 100:3.0f}%  {ld((h + b) / g):+6.1f} dB")
    air = s.col("airborne"); wet = s.col("air") > .5; J = [r for r in runs(wet) if r[1] - r[0] >= 8 and r[0] > 20 and r[1] < s.k - 20]
    if J:
        def mean(x, f): return np.median([ld(np.mean(10 ** (x[f(a, b)] / 10))) for a, b in J])
        print(f"  {len(J)} leaps, mean {np.mean([b - a for a, b in J]) * H:.2f} s. Before, in the air (after .2 s), quietest .1 s, first .3 s down. Middle leap")
        for b in ("Mix", "Band", "Engines", "World", "Other", "Ambience"): print(f"    {b:8s} {mean(L[b], lambda a, c: slice(a - 16, a - 5)):6.1f} {mean(L[b], lambda a, c: slice(a + 4, max(a + 5, c - 2))):6.1f} {np.median([np.convolve(L[b][a:c], [.5, .5], 'valid').min() for a, c in J]):6.1f} {mean(L[b], lambda a, c: slice(c, c + 6)):6.1f}")
    # Clicks: a jump far larger than anything within 3 ms on either side.
    for b, x in (("radio", s.bus["Voice"]),):  # music and effects are full of drums and hits, which look the same
        d = np.abs(np.diff(x[0], 2)); z = uniform_filter1d(d, 265) + 1e-4; c = np.nonzero((d > 14 * z) & (d > .02))[0]; c = c[np.insert(np.diff(c) > 2205, 0, True)] if len(c) else c
        if len(c): print(f"  possible clicks in {b}: {len(c)}, first at " + ", ".join(f"{i / SR:.2f}" for i in c[:6]))
    if pics:
        os.makedirs(pics, exist_ok=True); sheet_of([(f"{s.name} mix", s.mix, 0)] + [(f"{s.name} {b}", s.part[b], 0) for b in NAMES[1:] if gated(L[b]) > -60], f"{pics}/{s.name}.png", 1, 1500, 170)
if __name__ == "__main__":
    a = sys.argv[1:]; pics = a[a.index("--pic") + 1] if "--pic" in a else None
    for p in a:
        if p.endswith(".wav"): report(Take(p), pics)
