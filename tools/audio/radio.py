"""Radio voices. Nobody says a word: a glottal source runs through moving vowel shapes, a respirator and a poor transmitter.
Each pilot has a fixed pitch, pace, throat, habit and radio, so you know who it is before you read the card."""
from dsp import *

VOW = {"a": (760, 1250, 2550), "e": (520, 1850, 2550), "i": (310, 2250, 2950), "o": (480, 860, 2450), "u": (330, 900, 2300), "@": (520, 1450, 2450), "A": (660, 1050, 2400)}
CON = {  # kind, noise centre, seconds, first and second formant at the join
    "t": ("stop", 3000, .07, 300, 1800), "k": ("stop", 1900, .08, 300, 2100), "p": ("stop", 900, .07, 300, 800), "d": ("vstop", 2600, .05, 280, 1700), "g": ("vstop", 1700, .06, 280, 2000), "b": ("vstop", 700, .05, 280, 850),
    "s": ("fric", 3100, .10, 350, 1700), "f": ("fric", 1900, .08, 350, 1000), "h": ("fric", 1300, .06, 500, 1400), "m": ("nas", 0, .07, 260, 1000), "n": ("nas", 0, .06, 260, 1600), "r": ("glide", 0, .06, 350, 1150), "l": ("glide", 0, .06, 360, 1300), "w": ("glide", 0, .07, 320, 700)}
V = {  # f0 Hz, syllables a second, pitch range in semitones, throat length, plus habits
    "seven": dict(f0=112, rate=4.0, rng=3, tr=.98, con="tkdnrsb", vow="@aeo", breath=.12, creak=0, hiss=.10, gain=2.0),
    "vex": dict(f0=172, rate=5.4, rng=5, tr=1.04, con="ktsdkvr".replace("v", "g"), vow="eiae@", breath=.05, creak=0, hiss=.05, gain=2.8, clip=1),
    "doc": dict(f0=88, rate=3.1, rng=3, tr=.92, con="mnlwdr", vow="oAu@", breath=.30, creak=0, hiss=.06, gain=1.5),
    "hob": dict(f0=205, rate=7.0, rng=9, tr=1.12, con="pbtdhl", vow="ieai@", breath=.18, creak=0, hiss=.14, gain=1.9, stutter=.45, jit=.02),
    "silas": dict(f0=138, rate=4.3, rng=11, tr=1.0, con="lmrsbd", vow="aoAea", breath=.08, creak=0, hiss=.05, gain=2.0, vib=.02, long=1.35),
    "latch": dict(f0=101, rate=6.1, rng=6, tr=.95, con="gkrtbg", vow="aAe@", breath=.10, creak=.55, hiss=.12, gain=5.5, clip=1),
    "quill": dict(f0=124, rate=3.7, rng=1.2, tr=1.0, con="snmlhw", vow="ouio", breath=.55, creak=0, hiss=.09, gain=1.6, ring=100, chant=1),
    "nan": dict(f0=158, rate=3.4, rng=7, tr=1.09, con="nrldmw", vow="aeo@A", breath=.22, creak=.35, hiss=.16, gain=1.9, jit=.018, long=1.15),
    "marl": dict(f0=76, rate=3.6, rng=4, tr=.89, con="mrdbgl", vow="Ao@a", breath=.20, creak=.45, hiss=.07, gain=1.7)}
MOODS = ("hostile", "neutral", "friendly")
LENGTHS = (.9, 1.6, 2.5, 3.7)

def babble(pid, mood, length, take=0):
    p = V[pid]; r = rs(f"{pid}{mood}{length}{take}"); host, kind = mood == 0, mood == 2; total = n_(length); lead = n_(.07); tail = n_(.13); body = total - lead - tail
    rate = p["rate"] * (1.14 if host else .94 if kind else 1); base = p["f0"] * (1.1 if host else 1.03 if kind else 1); rng = p["rng"] * (1.25 if kind else 1)
    n = total; B = 64; f0 = np.zeros(n); av = np.zeros(n); an = np.zeros(n); nc = np.full(n, 1500.0); F1, F2, F3 = np.full(n, 500.0), np.full(n, 1400.0), np.full(n, 2500.0)
    at = lead; last = None; phrase = 0; plen = int(r.integers(4, 8)); acc = int(r.integers(1, 3)); end = lead + body
    while at < end - n_(.08):
        left = (end - at) / SR; vow = str(r.choice(list(p["vow"]))); con = str(r.choice(list(p["con"])))
        if last and r.random() < p.get("stutter", 0): con, vow = last
        last = (con, vow); stress = phrase == acc or (phrase > 2 and r.random() < .3); final = phrase == plen - 1 or left < .34
        d = 1 / rate * (1.3 if stress else .85) * (1.5 if final else 1) * p.get("long", 1) * r.uniform(.85, 1.15); d = min(d, left)
        kind_, c, cd, a1, a2 = CON[con]; cd = min(cd * 4.5 / rate, d * .45); i, j, k = at, at + n_(cd), min(end, at + n_(d)); m = k - j
        if m < 200: break
        f1, f2, f3 = VOW[vow]; g = 1.0 if stress else .72; x = np.linspace(0, 1, m); tr = 1 - np.exp(-x * d / .028)
        F1[i:j] = a1; F2[i:j] = a2; F1[j:k] = a1 + (f1 - a1) * tr; F2[j:k] = a2 + (f2 - a2) * tr; F3[i:k] = f3
        av[j:k] = g * np.minimum(1, x * d / .012) * np.minimum(1, (1 - x) * d / (.05 if final else .025))
        if kind_ == "stop": q = j - n_(.018); an[max(i, q):j] = 1.2 * g; nc[i:j] = c
        elif kind_ == "vstop": q = j - n_(.010); av[i:q] = .16; an[max(i, q):j] = .7 * g; nc[i:j] = c
        elif kind_ == "fric": an[i:j] = .75 * g * np.hanning(j - i + 2)[1:-1] ** .5; nc[i:j] = c
        else: av[i:j] = .42 if kind_ == "nas" else .6
        # Tune: falls through the phrase, jumps on the stress, ends hard down in anger and up in friendship.
        prog = phrase / max(1, plen - 1); semi = rng * (.35 - .7 * prog) + (rng * .55 if stress else 0) + r.uniform(-.12, .12) * rng
        if p.get("chant"): semi = [0, 0, 2, 0, -1][phrase % 5]
        slope = (-6 if host else 5 if kind else -2) if final else r.uniform(-1, 1); f0[i:k] = base * 2 ** ((semi + slope * np.linspace(0, 1, k - i) * (.4 if p.get("chant") else 1)) / 12)
        at = k; phrase += 1
        if final and left > .5:  # breath through the mask
            gap = min(n_(r.uniform(.16, .30) * (.7 if host else 1)), end - at); an[at:at + gap] = .16 * np.sin(np.linspace(0, np.pi, gap)); nc[at:at + gap] = 900 if phrase % 2 else 1200; F1[at:at + gap] = 500; at += gap; phrase = 0; plen = int(r.integers(3, 8)); acc = int(r.integers(1, 3))
    f0[f0 == 0] = base; k = np.exp(-1 / (SR * .012)); sm = lambda v, c=k: sg.lfilter([1 - c], [1, -c], v - v[0]) + v[0]
    f0 = sm(f0); av = sm(av, np.exp(-1 / (SR * .004))); an = sm(an, np.exp(-1 / (SR * .002))); F1, F2, F3 = sm(F1) * p["tr"], sm(F2) * p["tr"], sm(F3) * p["tr"]
    t = t_(n); wob = lp(r.standard_normal(n), 22, 1); f0 = f0 * (1 + wob / (wob.std() + 1e-9) * (p.get("jit", .008) + .006 * host)) * (1 + p.get("vib", 0) * np.sin(TAU * 5.4 * t))
    src = saw(f0, n); src = sg.lfilter([1], [1, -.7], src) * .5
    if p["creak"]: src = src * (1 - p["creak"] * (.5 + .5 * np.sign(np.sin(np.pi * np.cumsum(f0) / SR * 2 * .5))) * (1 if host or pid != "nan" else .8))
    w = r.standard_normal(n) * .4; vs = src * av + w * av * p["breath"] * .5
    y = sum(g * tvf(vs, F, q, "bp") for F, q, g in ((F1, 4, .8), (F2, 7, 1.7), (F3, 8, 1.5), (np.full(n, 3300 * p["tr"]), 7, .7))) + .12 * vs + tvf(w * an, nc, 2.2, "bp") * .9
    if p.get("ring"): y = y * (.72 + .4 * np.sin(TAU * p["ring"] * t))
    # Mask: a short tube and a rubber nose. Radio: narrow, clipped, gritty.
    z = y.copy()
    for ms, g in ((.62, .55), (1.31, -.38), (2.2, .22)): q = n_(ms / 1000); z[q:] += y[:-q] * g
    z = eq(z, ("pk", 780, 1.6, 3), ("pk", 1900, 1.2, 6), ("hp", 420, .7, 0)); z = z / (np.sqrt(np.mean(z[av > .3] ** 2)) + 1e-9) * .22
    z = bp(z, 330, 3000, 3); g = p["gain"] * (1.35 if host else 1); z = crush(np.tanh(z * g) if not p.get("clip") else np.clip(z * g, -.6, .6) / .6, 7, 4); z = bp(z, 300, 3300, 2)
    hs = bp(r.standard_normal(n), 500, 3200) * p["hiss"] * .30; gate = np.zeros(n); gate[n_(.012):end + n_(.05)] = 1; cut = np.ones(n)
    for _ in range(int(length * 1.1)):  # dropouts
        if r.random() < p["hiss"] * 5: q = int(r.integers(lead, end)); m = n_(r.uniform(.015, .045)); cut[q:q + m] = .1
    cut = uniform_filter1d(cut, 260); x = z * cut * .5 + hs * (3 - 2 * cut); x = x * uniform_filter1d(gate, 120); e = end + n_(.05); m = min(n_(.07), n - e); x[e:e + m] += bp(r.standard_normal(m + 400), 700, 3200)[400:] * .16
    clk = modal([1400, 2300], [.004, .003], [1, .6], n_(.04), "k"); x[:len(clk)] += clk * .35; q = n - len(clk); x[q:] += clk * .3; return fades(x, .001, .004)
