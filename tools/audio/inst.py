"""Instruments: a drum kit, factory noise played as percussion, basses, keys and pads. All made here from maths."""
from functools import lru_cache
from dsp import *

S = lru_cache(maxsize=None)

# ---------------------------------------------------------------- kit
@S
def kick(v=0, tune=54.0):
    n = n_(.42 if v != 2 else .7); t = t_(n)
    f = tune + 150 * np.exp(-t / .022) + 420 * np.exp(-t / .004)
    x = np.sin(TAU * np.cumsum(f) / SR) * np.exp(-t / (.13 if v != 2 else .26))
    x += hp(white(n, "k"), 2500) * np.exp(-t / .004) * 1.1 + bp(white(n, "k2"), 300, 900) * np.exp(-t / .012) * .8
    return norm(fades(drive(x, 2.6 if v == 1 else 1.9), .0004, .03))
@S
def snare(v=0):
    n = n_(.36); t = t_(n); f0 = [186, 205, 164][v % 3]
    b = sum(g * np.sin(TAU * np.cumsum(f0 * r * (1 + .35 * np.exp(-t / .008))) / SR) * np.exp(-t / d) for r, g, d in [(1, 1, .07), (1.79, .55, .045), (2.67, .25, .03)])
    w = white(n, f"sn{v}"); nz = bp(w, 1400, 9500) * np.exp(-t / .085) * 2.1 + hp(w, 5000) * np.exp(-t / .03) * 1.6
    x = drive(b * .8 + nz + hp(w, 2500) * np.exp(-t / .0025) * 2, 1.8); return norm(fades(x, .0003, .05))
@S
def ghost(v=0): x = snare(v % 3).copy(); return norm(lp(x, 3800, 1) * perc(len(x), .045))
@S
def rim():
    n = n_(.09); return norm(modal([820, 1710, 2480, 3900], [.014, .011, .008, .005], [1, .8, .6, .4], n, "rim") + hp(white(n, "rim"), 3000) * perc(n, .004))
@S
def hat(tau=.028, v=0):
    n = n_(min(.6, tau * 7)); m = sum(pulse(f * (1 + .012 * v), n, .5, i * .13) for i, f in enumerate([317, 465, 542, 811, 1181, 1433]))
    x = hp(m * .3 + white(n, f"h{v}") * 1.3, 7200, 4) * perc(n, tau, .0005); return norm(x)
@S
def ride(v=0):
    n = n_(.9); x = modal([523, 1120, 1873, 2741, 3622, 4480, 5711, 7130, 8840], [.5, .4, .36, .3, .3, .25, .2, .16, .1], [.25, .3, .4, .5, .55, .6, .6, .5, .4], n, f"ride{v}")
    return norm(x * .5 + hp(white(n, "rd"), 6000) * perc(n, .16) * 1.0 + hp(white(n, "rd2"), 3000) * perc(n, .006) * 2)
@S
def crash(dur=2.4):
    n = n_(dur); w = white(n, "cr"); r = rs("crash")
    x = hp(w, 3200) * perc(n, dur * .2) * 1.6 + modal(r.uniform(400, 9000, 40), r.uniform(.2, .8, 40), r.uniform(.02, .1, 40), n, "cr")
    return norm(widen(x, 7, .5))
@S
def tom(f=90.0):
    n = n_(.55); t = t_(n); x = np.sin(TAU * np.cumsum(f * (1 + .8 * np.exp(-t / .03))) / SR) * np.exp(-t / .17) + bp(white(n, "tm"), 200, 2500) * np.exp(-t / .02) * .9
    return norm(drive(x, 1.7))

# ---------------------------------------------------------------- the factory
@S
def anvil(f=1.0, tau=.35):
    n = n_(1.3); r = np.array([1, 2.32, 3.41, 4.17, 5.83, 7.29, 9.6]) * 392 * f
    x = modal(r, tau / (1 + .35 * np.arange(7)), [.9, 1, .7, .6, .5, .35, .25], n, "anv") + hp(white(n, "anv"), 3000) * perc(n, .005) * 2; return norm(x)
@S
def pipe(f=196.0, tau=.5):
    """A struck pipe. Tuned, so it can carry a tune."""
    n = n_(max(.5, tau * 3.2)); k = np.array([1, 2.757, 5.404, 8.933])
    x = modal(f * k, tau / np.array([1, 1.7, 3, 5]), [1, .55, .3, .16], n, "pipe") + bp(white(n, "pp"), 900, 5000) * perc(n, .006) * 1.1; return norm(x)
@S
def press():
    """Forge press: thump, plate slap, then steam."""
    n = n_(1.1); t = t_(n); x = np.sin(TAU * np.cumsum(38 + 90 * np.exp(-t / .03)) / SR) * np.exp(-t / .16) * 1.2
    x += modal([143, 231, 377, 612, 958], [.16, .13, .1, .07, .05], [.7, .6, .5, .3, .2], n, "prs") + bp(white(n, "pr"), 400, 3500) * perc(n, .03) * 1.4
    d = n_(.17); x[d:] += (bp(white(n, "st"), 3000, 9000) * np.minimum(1, t / .05) * np.exp(-t / .22) * .5)[:n - d]; return norm(drive(x, 1.5))
@S
def hiss(dur=.35): n = n_(dur); t = t_(n); return norm(bp(white(n, "hs"), 2600, 9500) * np.minimum(1, t / .01) * np.exp(-t / (dur * .3)))
@S
def chain(v=0, hits=9, dur=.32):
    n = n_(dur + .15); x = np.zeros(n); r = rs(f"ch{v}")
    for i in range(hits):
        m = n_(.09); c = modal(r.uniform(1900, 7400, 5), r.uniform(.006, .03, 5), r.uniform(.3, 1, 5), m, f"c{v}{i}"); a = int(n_(dur) * (i + r.uniform(0, .7)) / hits); x[a:a + m] += c * r.uniform(.4, 1)
    return norm(hp(x, 1200))
@S
def ratchet(v=0, k=6, gap=.021):
    n = n_(k * gap + .08); x = np.zeros(n)
    for i in range(k): m = n_(.05); a = n_(i * gap); x[a:a + m] += modal([1240, 2130, 3370, 5200], [.007, .006, .005, .003], [1, .9, .7, .5], m, f"r{v}{i}") * (.6 + .4 * i / k)
    return norm(x)
@S
def sheet(v=0):
    n = n_(.8); t = t_(n); r = rs(f"sh{v}"); f = r.uniform(90, 2100, 26)
    x = sum(np.sin(TAU * (q * t + 1.7 * np.sin(TAU * r.uniform(5, 13) * t) * np.exp(-t * 5))) * np.exp(-t / r.uniform(.04, .26)) for q in f) * .12
    return norm(drive(x + bp(white(n, "she"), 500, 6000) * perc(n, .05), 1.6))
@S
def grindwheel(dur=.8, f=1900.0):
    n = n_(dur); t = t_(n); a = .6 + .4 * np.sin(TAU * 31 * t); w = white(n, "gw")
    x = (reso(w, f, 9) * 2 + reso(w, f * 1.51, 12) * 1.6 + hp(w, 5500) * .5) * a; return norm(fades(x, dur * .3, dur * .4))
@S
def glass(f=1760.0): n = n_(.8); return norm(modal([f, f * 2.76, f * 5.1], [.22, .1, .05], [1, .4, .2], n, "gl"))
@S
def spark(v=0):
    n = n_(.22); r = rs(f"spk{v}"); g = (r.random(n) < np.exp(-t_(n) / .05) * .035) * r.uniform(-1, 1, n); return norm(hp(sg.lfilter([1], [1, -.6], g), 2500))

# ---------------------------------------------------------------- pitched
def line(notes, n, glide=.02, root=36.7081):
    """Turns (start, length, semitone, velocity) into frequency, gate and age arrays on a loop of n samples."""
    f = np.zeros(n); g = np.zeros(n); age = np.full(n, 9.0); last = 0
    ev = sorted(notes); f[:] = hz(ev[-1][2], root)
    for i, (a, L, s, v) in enumerate(ev):
        a = int(a); b = min(n, a + int(L)); e = int(ev[i + 1][0]) if i + 1 < len(ev) else n
        f[a:e] = hz(s, root); g[a:b] = v; age[a:e] = np.arange(e - a) / SR
    if glide: k = np.exp(-1 / (glide * SR)); lf = np.log(f); f = np.exp(circ(lambda q: sg.lfilter([1 - k], [1, -k], q), lf, 1))
    k = np.exp(-1 / (.0035 * SR)); g = circ(lambda q: sg.lfilter([1 - k], [1, -k], q), g, .1); return f, g, age
def cyc(f):
    """Bends a frequency curve by a hair so the phase closes over the loop."""
    c = f.sum() / SR; return f * (max(1, round(c)) / c)
def sub(f, g):
    """Sub with a strong octave, so the line survives small speakers."""
    f = cyc(f); p = TAU * phase(f, len(f))[0]; return drive((.62 * np.sin(p) + .62 * np.sin(2 * p + .4) + .16 * np.sin(3 * p)) * g, 1.5)
def grind(f, g, age, bite=1.0, wob=None, name="g", top=2600):
    """Grinding bass: three rough saws, an FM edge, a snapping filter, then two stages of drive and a throat."""
    n = len(f); r = rs(name); f = cyc(f)
    x = sum(saw(cyc(f * k), n, r.random()) for k in (1, 1.006, .9945)) * .5 + pulse(f, n, .32) * .45
    x += np.sin(TAU * phase(f, n)[0] * 2 + 2.6 * bite * np.exp(-age / .16) * np.sin(TAU * phase(f, n)[0] * 3)) * .5
    w = np.ones(n) if wob is None else wob; fc = 110 + (top * np.exp(-age / .13) * bite + 560) * w * np.maximum(g, .05)
    y = tvf(np.concatenate([x[-SR:], x]), np.concatenate([fc[-SR:], fc]), 2.2)[SR:]
    y = drive(y * g, 3.2); throat = reso(y, 420, 1.6) * .8 + reso(y, 1150, 2.2) * .7 + reso(y, 2700, 3) * .35
    return circ(lambda z: eq(drive(z, 1.6), ("pk", 260, 1, -2)), y * .75 + throat)
@S
def stab(notes, dur=.25, root=146.832, cut=3200, name="stab", cents=(-9, 0, 8)):
    n = n_(dur + .12); x = sum(multi(hz(s, root), n, cents, f"{name}{s}") for s in notes) / len(notes) ** .6
    e = adsr(n, .002, dur * .7, .35, .1); return norm(tvf(x * e, 250 + cut * np.exp(-t_(n) / (dur * .5)), 1.3))
@S
def power(s, dur=.3, root=73.416, mute=False):
    """Power chord through a hot amplifier and a boxy speaker."""
    n = n_(dur + .15); e = adsr(n, .002, .07 if mute else 1.5, .12 if mute else .8, .1)
    x = sum(multi(hz(s + k, root), n, (-5, 6), f"p{k}") for k in (0, 7, 12)) * e
    x = drive(hp(x, 90), 7); x = lp(hp(x, 110), 4300, 3); return norm(eq(x, ("pk", 700, 1, -4), ("pk", 2400, 1.2, 5)) * fades(np.ones(n), .001, .1))
@S
def bleep(f, dur=.16, idx=2.0, ratio=2.0, tau=None):
    n = n_(dur + .05); t = t_(n); tau = tau or dur * .5; return norm(np.sin(TAU * f * t + idx * np.exp(-t / (tau * .6)) * np.sin(TAU * f * ratio * t)) * perc(n, tau, .002))
@S
def epiano(f, dur=1.5, v=.7):
    """A tired electric piano: tine, bell and a slow wobble."""
    n = n_(dur + .3); t = t_(n); k = np.exp(-t / (1.9 * (220 / f) ** .4)); idx = v * 1.9 * np.exp(-t / .5)
    x = np.sin(TAU * f * t + idx * np.sin(TAU * f * t)) * k + .22 * v * np.sin(TAU * f * 7.01 * t) * np.exp(-t / .07) + .3 * np.sin(TAU * f * 1.002 * t) * k
    return norm(x * adsr(n, .003, 9, 1, .28)) * v
@S
def bowed(s, dur, root=146.832, cut=2200, voices=5, a=.4, r=.5, name="bow", vib=.004):
    """String-like pad. Stereo."""
    n = n_(dur + r); t = t_(n); f = hz(s, root); q = rs(f"{name}{s}"); L = np.zeros((2, n))
    for i in range(voices):
        fv = f * 2 ** (q.uniform(-11, 11) / 1200) * (1 + vib * np.sin(TAU * (q.uniform(4.3, 5.6) * t + q.random())) * np.minimum(1, t / .7)); L += pan(saw(fv, n, q.random()), q.uniform(-.8, .8))
    L = lp(hp(L, 90), cut, 2) + lp(L, 700, 1) * .25; return norm(L * adsr(n, a, 9, 1, r))
@S
def horn(f, dur, bright=1.0, a=.06, name="horn"):
    """Muted brass or harmonica, depending on brightness."""
    n = n_(dur + .15); t = t_(n); fv = f * (1 - .03 * np.exp(-t / .03)) * (1 + .006 * np.sin(TAU * 5.1 * t) * np.clip((t - .25) / .4, 0, 1))
    x = saw(fv, n) + .5 * pulse(fv * 1.003, n, .35); e = adsr(n, a, .5, .75, .14); y = tvf(x * e, f * 1.2 + 2600 * bright * e ** 2, 1.1); return norm(y + bp(white(n, name), 1500, 5000) * e * .03)
@S
def lead(f, dur, name="lead", bend=1.0):
    """Hard sync-like lead with a filter snap and vibrato."""
    n = n_(dur + .1); t = t_(n); fv = f * (1 - .06 * bend * np.exp(-t / .02)) * (1 + .007 * np.sin(TAU * 5.6 * t) * np.clip((t - .18) / .3, 0, 1))
    x = multi(fv, n, (-7, 0, 7), name) + .6 * pulse(fv * .5, n, .3) + .4 * np.sin(TAU * phase(fv, n)[0] * 1 + 3 * np.sin(TAU * phase(fv, n)[0] * 2))
    return norm(drive(tvf(x * adsr(n, .003, .3, .7, .08), 700 + 5200 * np.exp(-t / .2) + f * 1.5, 1.6), 2.4))
@S
def siren(f0, f1, dur, rate=.35):
    n = n_(dur); t = t_(n); f = f0 + (f1 - f0) * (.5 - .5 * np.cos(TAU * rate * t)); x = tri(f, n) + .3 * pulse(f, n, .4); return norm(fades(lp(hp(x, 300), 2600), .3, .6))
@S
def riser(dur, lo=300, hi=9000):
    n = n_(dur); u = t_(n) / dur; x = tvf(white(n, "ris"), lo * (hi / lo) ** u, 2.5, "bp") * 3 + saw(110 * 2 ** (u * 2), n) * .12 * u; return norm(fades(x * u ** 2.2, .01, .01))

# ---------------------------------------------------------------- playing patterns
VEL = {"X": 1.0, "x": .74, "o": .42, "'": .22}
class Song:
    """Bar and step helper over a set of named stems of equal length."""
    def __init__(s, bpm, bars, stems, root, name, steps=16, swing=0.0):
        s.spb = 60 * SR / bpm; s.step = s.spb / 4; s.bar = s.step * steps; s.steps = steps; s.n = int(round(s.bar * bars)); s.bars = bars; s.bpm = bpm
        assert abs(s.bar * bars - s.n) < 1e-6, "a bar must land on a whole sample"
        s.root, s.swing, s.r = root, swing, rs(name); s.t = {}; s.stems = stems
    def bus(s, name): return s.t.setdefault(name, Tape(s.n))
    def at(s, bar, step=0.0): return bar * s.bar + (step + (s.swing if int(step) % 2 and step == int(step) else 0)) * s.step
    def hit(s, bus, sig, bar, step=0.0, g=1.0, p=0.0): s.bus(bus).add(sig, s.at(bar, step), g, p)
    def pat(s, bus, snd, bars, pattern, g=1.0, p=0.0, jit=.0015, var=.1, prob=1.0):
        """pattern may span several bars. bars is an iterable; the pattern runs in time with the song's bar count."""
        pt = pattern.replace(" ", "").replace("|", ""); k = len(pt) // s.steps; b0 = None
        for b in bars:
            b0 = b if b0 is None else b0; row = pt[((b - b0) % k) * s.steps:][:s.steps]
            for i, c in enumerate(row):
                if c == "." or s.r.random() > prob: continue
                sig = snd(i + b * s.steps) if callable(snd) else snd
                s.bus(bus).add(sig, s.at(b, i) + s.r.normal(0, jit) * SR, g * VEL[c] * (1 + s.r.uniform(-var, var)), p)
    def notes(s, bars, pattern, L=.9):
        """pattern: list of rows, one per bar, each a list of (step, steps long, semitone[, velocity]). Returns notes for line()."""
        o = []
        for k, b in enumerate(bars):
            for q in pattern[k % len(pattern)]: o.append((s.at(b, q[0]), q[1] * s.step * L, q[2], q[3] if len(q) > 3 else 1.0))
        return o
    def x(s, name): return s.t[name].x if name in s.t else np.zeros((2, s.n))
    def duck(s, bars, pattern, depth=.7, rel=.16):
        """Gain curve that dips on each kick, so the bass makes room."""
        T = Tape(s.n); m = n_(rel * 2); e = np.exp(-t_(m) / (rel * .5)); s2 = s.swing; b0 = None; pt = pattern.replace(" ", "").replace("|", ""); k = len(pt) // s.steps
        for b in bars:
            b0 = b if b0 is None else b0
            for i, c in enumerate(pt[((b - b0) % k) * s.steps:][:s.steps]):
                if c in "Xx": T.add(np.stack([e, e]), s.at(b, i))
        return 1 - depth * np.minimum(1, T.x[0])

def shape(s, stems, pts, gaps=(), keep=()):
    """Section dynamics. pts: (bar, dB) corners joined by lines. gaps: (bar, step) cuts everything but keep from there to the bar's end."""
    b = np.arange(s.n) / s.bar; g = db(np.interp(b, [p[0] for p in pts], [p[1] for p in pts])); c = np.ones(s.n)
    for bar, step in gaps: c[int(s.at(bar, step)):int(s.at(bar + 1))] = .04
    c = uniform_filter1d(c, n_(.006), mode="wrap"); return {k: v * g * (1 if k in keep else c) for k, v in stems.items()}
def master(stems, core, target=-16.0, ceil=.84, final=None):
    """Sets loudness on the full race mix, then shares one limiter curve across all stems so any blend stays clean."""
    tilt = lambda z: eq(z, ("hp", 28, .7, 0), ("ls", 62, .7, -4), ("pk", 330, .8, -1.5), ("hs", 4200, .7, 2.5))
    stems = {k: circ(tilt, v) for k, v in stems.items()}; mix = sum(stems[k] for k in core); g = db(target - lufs(mix)); allx = sum(stems[k] for k in (final or stems)) * g
    curve = limit_gain(allx, ceil); out = {k: v * g * curve for k, v in stems.items()}
    g2 = min(db(1.5), db(target - lufs(sum(out[k] for k in core)))); return {k: limit(v * g2, .9) for k, v in out.items()}
