"""Everything that is not a race: Marl's yard, results, victory, defeat, three endings, the duel sting and seven rival signatures.
The Yard's tune (F, tired and warm) is the game's heart. It returns whole in the quiet ending, broken in defeat, loud in victory."""
from music_race import *

F4 = 349.228
YARD = [[(0, 3, -5), (4, 2, 0), (6, 2, 2), (8, 6, 4)], [(0, 3, 2), (4, 2, 0), (6, 8, -3)], [(0, 3, -3), (4, 2, 0), (6, 2, 2), (8, 4, 5), (12, 4, 4)], [(0, 11, 2)],
        [(0, 3, -5), (4, 2, 0), (6, 2, 2), (8, 6, 4)], [(0, 3, 7), (4, 2, 5), (6, 8, 4)], [(0, 3, 5), (4, 2, 4), (6, 2, 2), (8, 3, 0), (12, 4, -3)], [(0, 13, 0)]]
YARD_B = [[(2, 2, 5), (4, 4, 5), (8, 2, 4), (10, 5, 2)], [(0, 5, 4), (6, 2, 2), (8, 7, -1)], [(2, 2, 4), (4, 4, 7), (8, 2, 5), (10, 5, 4)], [(0, 11, 0)],
          [(0, 4, 5), (4, 4, 4), (8, 7, 2)], [(0, 6, 0), (8, 7, -4)], [(0, 5, -5), (6, 9, 0)], [(0, 13, 2)]]
# Chords as semitones above F: bass, then upper voices.
CH = {"F": (0, [4, 7, 11, 14]), "Dm": (-3, [0, 4, 7, 9]), "Bb": (-7, [0, 5, 9, 12]), "C": (-5, [2, 5, 7, 10]), "Gm": (-10, [2, 5, 9, 14]), "Am": (-8, [2, 4, 7, 11]), "Bbm": (-7, [1, 5, 8, 12]), "A": (-8, [4, 8, 11, 14]), "C7": (-5, [-1, 5, 7, 10])}
PA = ["F", "Dm", "Bb", "C", "F", "Dm", "Bbm", "F"]; PB = ["Gm", "C7", "Am", "Dm", "Bb", "Bbm", "F", "C"]
def wow(x, depth=.0016, rate=.6, n=None):
    """Worn tape. The speed drifts on whole cycles, so a loop still closes."""
    n = x.shape[-1]; T = n / SR; q = lambda r: round(r * T) / T; t = t_(n); o = depth * SR * (np.sin(TAU * q(rate) * t) / (TAU * rate) + .3 * np.sin(TAU * q(rate * 7.3) * t) / (TAU * rate * 7.3)) * 6
    i = (np.arange(n) + o) % n; a = i.astype(int); f = i - a; x = st(x); return x[:, a] * (1 - f) + x[:, (a + 1) % n] * f
def little_radio(x, loop=True):
    f = lambda z: eq(drive(eq(bp(z, 380, 3100, 3), ("pk", 900, 2.5, 7), ("pk", 2100, 3, 5)), 2.2), ("hp", 300, .8, 0)); y = circ(f, mono(x)) if loop else f(mono(x)); return y / (y.std() + 1e-9) * .1


def menu():
    """Yard 9. 84 beats a minute, F, 32 bars. A tired electric piano, brushes and a string bass; a small radio plays along in the corner.
    The theme comes first and nearly alone, so the title says it at once. Then the band, then the theme with a second voice and strings, then the piano has a turn and it thins out."""
    s = Song(84, 32, 4, 43.6535, "menu", swing=.55); seq = PA + PB + PA + PB; tune = YARD + YARD_B
    solo, full = R(0, 8), R(16, 24)
    for b, c in enumerate(seq):
        lo, up = CH[c]; bar = s.bar / SR; first = b in solo
        for i, v in ((0, 1),) if b < 4 else ((0, 1), (10, .6)) if first else ((0, 1), (6.6, .55), (10, .72)) if b % 4 != 3 else ((0, 1), (7, .6)):
            for j, k in enumerate(up): s.hit("ep", epiano(float(F4 / 2 * 2 ** (k / 12)), bar * (.42 if i else .9 if b < 4 else .55), .62 * v + .1), b, i + j * (.35 if b < 4 else .09), .8, -.25 + .16 * j)
        for i, k, v in ((0, 0, 1),) if first else ((0, 0, 1), (7, 0, .55), (10, 7 if b % 2 else 12, .8), (14, -1 if b % 4 == 1 else 2, .45)): s.hit("bs", lp(pluck(87.307 * 2 ** ((lo + k) / 12), n_(bar * (.9 if first else .55)), .16, .994, f"b{k}"), 1500), b, i, v * (.75 if first else 1))
        if b in full or b in (12, 13, 14, 15): [s.hit("str", bowed(k, bar * 1.02, F4 / 2, 1400, 5, .5, .7), b, 0, .8 if b in full else .5) for k in up[:3]]
    s.pat("dr", kick(0, 52), R(8, 32), "X.........o.....|X......o..x.....", .8, 0, .004); s.pat("dr", lambda i: lp(ghost(i % 3), 5200), R(8, 32), "....x.......x...|....x..'....x..'", .7, .1, .006); s.pat("dr", lambda i: lp(ghost(i % 3), 4200), [15, 23], "..........o.xxox", .8, .1, .006)
    for b in R(4, 32):  # brushes: a slow sweep on two and four, light taps between
        for i in (2, 10): m = n_(.62); u = np.linspace(0, 1, m); s.hit("br", bp(white(m, f"b{b}{i}"), 1500, 6500) * np.sin(np.pi * u) ** 2, b, i, .5, .3)
    s.pat("br", hat(.03), R(8, 32), "o...o.o.o...o.oo", .35, .3, .005)
    reed = lambda f, d: horn(f, d, .6, .09); under = lambda f, d: horn(f, d, .35, .1, "und")
    def second(rows, cs):
        """A second voice: for each note of the tune, the nearest note of the chord that lies a third to a sixth below."""
        return [[(q[0], q[1], max(k for j in range(-3, 3) for k in (x + 12 * j for x in CH[c][1][:3] + [CH[c][0]]) if 3 <= q[2] - k <= 11)) for q in r] for r, c in zip(rows, cs)]
    play(s, "mel", reed, R(0, 8), YARD, F4, 1, .08, .95); play(s, "mel", reed, R(8, 16), YARD_B, F4, .9, .12, .9); play(s, "mel", reed, full, YARD, F4, 1.05, .12, .92); play(s, "mel", under, full, second(YARD, PA), F4, .55, -.35, .92)
    # The piano's turn: it plays around the second half of the song in broken chords, and only the end of it is sung.
    for b in R(24, 30):
        t = YARD_B[b - 24]; [s.hit("solo", epiano(float(F4 * 2 * 2 ** (q[2] / 12)), q[1] * s.step / SR + .3, .8), b, q[0], .9, .2) for q in t]
        g = max(t, key=lambda q: q[1]); up = CH[seq[b]][1]; [s.hit("solo", epiano(float(F4 * 2 ** (up[(j * 2 + b) % 4] / 12)), .5, .55), b, i, .55, .3) for j, i in enumerate((1, 3, 7, 9, 13)) if abs(i - g[0]) > 1]
    play(s, "mel", reed, R(30, 32), YARD_B[6:], F4, .8, .12, .92)
    for i, b in enumerate(R(0, 32, 4)): s.hit("shop", anvil(.5 + .1 * (i % 3), .5), b + 2, [5, 9, 13][i % 3], .5, .75)
    # The radio plays an older take of the same song: reedy organ, a banjo and brushes, half lost in the static.
    for b, c in enumerate(seq):
        lo, up = CH[c]
        for i in (0, 4, 8, 12): s.hit("rad", pluck(F4 * 2 ** ((lo + 12 * (lo < -5)) / 12) / 2, n_(.4), .5, .985, "bj"), b, i, .9 if i in (0, 8) else 0); [s.hit("rad", pluck(F4 * 2 ** (k / 12), n_(.3), .7, .98, f"bj{k}"), b, i + 2, .4) for k in up[:3]]
    play(s, "rad", lambda f, d: horn(f, d, 1.3, .03), R(0, 32), tune + tune, F4, .9, 0, .85); s.pat("rad", hat(.05), R(0, 32), "....o.......o...", .6)
    u = np.arange(s.n) / SR; r = rs("crk"); cr = np.zeros(s.n); k = r.integers(0, s.n, 900); cr[k] = r.uniform(-1, 1, 900) ** 3; fade = .72 + .28 * np.sin(TAU * round(.07 * s.n / SR) * u / (s.n / SR))
    hiss_ = shaped_noise(s.n, band(900, 5000), "rh"); radio = little_radio(wow(s.x("rad"), .003, .9)) * fade + circ(lambda z: bp(z, 700, 5000), cr) * .35 + hiss_ * .022
    X = s.x; warm = lambda z: circ(lambda q: eq(q, ("hs", 6500, .7, -1.5), ("pk", 260, .8, -1.5)), z)
    air = np.stack([shaped_noise(s.n, band(2500, 9000, 1), "th1"), shaped_noise(s.n, band(2500, 9000, 1), "th2")])
    band_ = lev(X("br"), -33) + lev(air, -44) + warm(wow(lev(rev(X("ep"), HALL, .3), -20) + lev(X("bs"), -20.5) + lev(rev(X("dr") + X("br") * .6, ROOM, .5), -25) + lev(rev(X("mel"), HALL, .4), -20.5) + lev(rev(X("solo"), HALL, .35), -29) + lev(rev(X("str"), HALL, .5), -29) + lev(rev(X("shop"), TANK, .6), -38)))
    band_ = shape(s, {"b": band_}, [(0, -3), (7.8, -2), (8, -.5), (15.9, .5), (16, 1), (23.9, 1), (24, -.5), (30, -1), (31, -2.5), (32, -3)])["b"]
    o = master({"band": band_, "radio": lev(pan(radio, -.55) + conv(radio, ROOM, True) * .35, -26)}, ("band",), -17.0); return s, o


def results():
    """Counting the damage. 105 beats a minute, D minor to F, 16 bars."""
    s = Song(105, 16, 4, 36.7081, "results", swing=.3); ch = ["Dm", "Dm", "Bb", "C"] * 2 + ["Gm", "Am", "Bb", "C", "Dm", "Bb", "F", "C"]
    s.pat("dr", kick(1), R(0, 16), "X......x..x.....|X..x......X.....", .9); s.pat("dr", snare(0), R(0, 16), "....X.......X...|....X.......X..o", .8); s.pat("dr", lambda i: ghost(i % 3), R(0, 16), "..o....o.o....o.", .6); s.pat("hh", lambda i: hat(.024, i % 3), R(0, 16), "x.o.x.o.x.o.x.oo", .7, .2)
    s.pat("fac", press(), R(0, 16), "X...............|................", .7); s.pat("fac", lambda i: chain(i % 4), R(0, 16), "................|..........x.....", .8, -.5); nt = []
    for b, c in enumerate(ch):
        lo, up = CH[c]; nt += s.notes([b], [[(0, 5, lo - 9 + 12), (6, 2, lo + 3), (10, 5, lo + 3 + (12 if b % 2 else 0), .8)]])
        for i in (0, 6, 11): [s.hit("ep", epiano(float(F4 / 2 * 2 ** (k / 12)), .7, .6), b, i + j * .06, 1 if i == 0 else .6, -.3 + .2 * j) for j, k in enumerate(up)]
    play(s, "mel", lambda f, d: pipe(f, .5), R(0, 8), [YARD[0], YARD[1], YARD[2], YARD[3]], F4, 1, .3); play(s, "mel", lambda f, d: horn(f, d, .8), R(8, 16), YARD_B, F4, 1, -.1)
    f, g, age = line(nt, s.n); dk = s.duck(R(0, 16), "X......x..x.....", .5); X = s.x
    return s, master({"mix": lev(drums(X("dr")), -20) + lev(X("hh"), -29) + lev(rev(X("fac"), ROOM, .4), -28) + lev(rev(X("ep"), HALL, .3), -22.5) + lev(rev(X("mel"), HALL, .4), -22) + lev(sub(f, g) * dk, -23) + lev(widen(hp(grind(f, g, age, .5, None, "rs", 700), 120), 8, .2) * dk, -25)}, ("mix",))


# ---------------------------------------------------------------- one-shots
class Cue(Song):
    """A one-shot. It is written on a loop with silent bars at the end, then trimmed where the tail dies."""
    def __init__(s, bpm, bars, name, root=36.7081): super().__init__(bpm, bars, 1, root, name); s.live = bars
def finish(x, target, tail=.4, ceil=.88):
    e = np.nonzero(np.abs(x).max(0) > 10 ** (-58 / 20) * np.abs(x).max())[0][-1]; x = fades(x[:, :min(x.shape[1], e + n_(.05))], .002, tail)
    x = x * db(target - lufs(x)); return limit(limit(x, ceil), ceil)

def victory():
    """The Yard's tune, stamped out by the whole factory."""
    s = Cue(140, 12, "victory"); D4 = 293.665
    s.pat("dr", lambda i: snare(i % 2), [0], "x.xxx.xxxxxxXXXX", .7); s.pat("dr", kick(1), R(1, 8), "X..x......x..x..|X..x..X...x.x...", 1); s.pat("dr", lambda i: snare(i % 2), R(1, 8), "....X.......X...", .9); s.pat("dr", snare(1), [8], "X..x..x.XXXX....", .9); s.hit("dr", kick(2), 9, 0); s.hit("dr", snare(2), 9, 0)
    pr = [None, "F", "Dm", "Bb", "C", "F", "Dm", "Bb", "C"]; s.pat("hat", hat(.03), R(1, 9), "x.x.x.x.x.x.x.x.", .6, .2)
    for b in R(1, 9): lo = {"F": 3, "Dm": 0, "Bb": -4, "C": -2}[pr[b]]; [s.hit("gtr", power(lo, .3, 73.416, i not in (0, 6)), b, i, 1 if i in (0, 6) else .7, p) for i in (0, 3, 6, 8, 11, 14) for p in (-.4, .4)]; s.hit("bs", sub(np.full(n_(s.bar / SR * .95), float(hz(lo))), adsr(n_(s.bar / SR * .95), .004, 9, 1, .05)), b); s.hit("fac", press(), b); s.hit("fac", anvil(1), b, 8, .8, .4)
    for a, rows in ((1, YARD[:4]), (5, [YARD[4], YARD[5], YARD_B[4], [(0, 7, 2), (8, 8, 7)]])): play(s, "mel", lambda f, d: horn(f, d, 1.7, .02), R(a, a + 4), rows, F4 * 2, 1, -.15); play(s, "mel", lead, R(a, a + 4), rows, F4, .5, .15)
    for k in (0, 4, 7, 12): s.hit("mel", horn(F4 * 2 ** (k / 12), 2.6, 1.4, .02), 9, 0, .8, -.4 + .1 * k); s.hit("str", bowed(k + 3, 2.6, 146.832, 3000, 5, .03, 1.2), 9)
    s.hit("gtr", power(3, 2.8), 9, 0, 1.2, -.4); s.hit("gtr", power(3, 2.8), 9, .1, 1.2, .4); s.hit("cr", crash(3), 1); s.hit("cr", crash(3.5), 9); s.hit("bs", sub(np.full(n_(2.4), 43.65), adsr(n_(2.4), .004, 9, 1, .5)), 9); X = s.x
    return finish(lev(drums(X("dr")), -19) + lev(X("hat"), -30) + lev(circ(lambda z: hp(z, 150), X("gtr")), -23) + lev(X("bs"), -23) + lev(rev(X("fac"), ROOM, .4), -26) + lev(rev(X("mel"), HALL, .35), -19.5) + lev(X("cr"), -28) + lev(rev(X("str"), HALL, .4), -26), -14.5, 1.0)
def defeat():
    """The same tune in the minor. It loses its nerve, and the tape stops."""
    s = Cue(84, 9, "defeat"); rows = [[(0, 3, -5), (4, 2, 0), (6, 2, 2), (8, 7, 3)], [(0, 3, 2), (4, 2, 0), (6, 9, -4)], [(0, 3, -2), (4, 2, -4), (6, 9, -5)]]
    play(s, "mel", lambda f, d: horn(f, d, .5, .08), R(0, 3), rows, 293.665, 1, 0)
    for b, up in enumerate([(0, 3, 7, 10), (-4, 0, 3, 7), (-5, 0, 2, 7), (-12, -5, 0, 3)]): [s.hit("ep", epiano(float(146.832 * 2 ** (k / 12)), 2.6, .7), b, j * .35, 1, -.3 + .2 * j) for j, k in enumerate(up)]; s.hit("bs", sub(np.full(n_(2.4), 36.7081 * 2 ** ([0, -4, -5, 0][b] / 12)), adsr(n_(2.4), .02, 9, 1, .4)), b)
    s.pat("fac", kick(0, 50), R(0, 4), "X..x............", .9); s.hit("fac", press(), 3, 0, .9); s.hit("fac", anvil(.5, .9), 3, 8, .5, .4); X = s.x
    m = lev(rev(X("mel"), HALL, .5), -20) + lev(rev(X("ep"), HALL, .3), -21) + lev(X("bs"), -25) + lev(rev(X("fac"), TANK, .35), -25); a = int(s.at(3, 9)); L = n_(1.5); u = np.linspace(1, 0, L) ** .7; pos = a + np.cumsum(u); i = pos.astype(int); m = m.copy(); stop = m[:, i] * np.linspace(1, .3, L)
    y = np.concatenate([m[:, :a], fades(stop, .001, .15)], -1); y = fit(y, y.shape[1] + n_(1.4)); y = y + conv(y, HALL)[:, :y.shape[1]] * .14; return finish(y, -17, .6)
def ending_quiet():
    """Scores settled. The whole tune, once, with the shed door open."""
    s = Cue(84, 21, "eq"); seq = PA + PB[:4] + ["Bb", "Bbm", "F", "C", "F"]
    for b, c in enumerate(seq):
        lo, up = CH[c]; v = .55 + .03 * b if b < 14 else .8; last = b == 16
        for i in ((0,) if last or b < 2 else (0, 6.6, 10)): [s.hit("ep", epiano(float(F4 / 2 * 2 ** (k / 12)), s.bar / SR * (1.6 if last else .6), v * (1 if i == 0 else .7)), b, i + j * (.5 if last else .12), .9, -.3 + .2 * j) for j, k in enumerate(up)]
        if b >= 4: [s.hit("bs", lp(pluck(87.307 * 2 ** ((lo + k) / 12), n_(1.7), .16, .995, "eb"), 1400), b, i, g) for i, k, g in ((0, 0, 1), (10, 7, .6))[:1 if last else 2]]
        if b >= 8: [s.hit("str", bowed(k, s.bar / SR * (2 if last else 1.02), F4 / 2, 1500, 5, .5, 1.0 if last else .7), b, 0, .8) for k in up[:3]]
    play(s, "mel", lambda f, d: horn(f, d, .5, .1), R(0, 17), YARD + YARD_B[:4] + YARD_B[4:7] + [[(0, 7, 2), (8, 8, 4)], [(0, 14, 0)]], F4, 1, .05, .94)
    s.pat("dr", kick(0, 52), R(8, 16), "X.........o.....", .7); s.pat("dr", lambda i: lp(ghost(i % 3), 5000), R(8, 16), "....x.......x...", .6); s.hit("bell", anvil(.5, 1.0), 16, 8, .5, .5); s.hit("bell", anvil(.5, 1.0), 18, 0, .3, .5); X = s.x
    air = np.stack([shaped_noise(s.n, band(2200, 9000, 1), "ta1"), shaped_noise(s.n, band(2200, 9000, 1), "ta2")]) * curve([(0, 0), (2, 1), (s.bar * 17 / SR, 1), (s.bar * 19 / SR, 0)], s.n)
    return finish(lev(air, -41) + wow(lev(rev(X("ep"), HALL, .35), -20) + lev(X("bs"), -20) + lev(rev(X("str"), HALL, .5), -25) + lev(rev(X("mel"), HALL, .45), -19.5) + lev(rev(X("dr"), ROOM, .5), -28) + lev(rev(X("bell"), TANK, .7), -38)), -17, 2.0)
def ending_ash():
    """Every score still open. The stamping riff slows to a march and the city goes under it."""
    s = Cue(70, 15, "ea"); pr = [0, 0, -4, -5, 0, 1, -4, -5, 0]
    s.pat("dr", kick(2, 48), R(0, 8), "X.........x.....|X......x........", 1); s.pat("dr", snare(2), R(2, 8), "........X.......|........X.....oo", .9); s.pat("dr", lambda i: tom([64, 78][i % 2]), R(4, 8), "x..x..x.x..x.xxx", .8); s.hit("dr", kick(2), 8); s.hit("dr", press(), 8)
    for b in R(0, 9):
        c = pr[b]; L = s.bar / SR * (2.2 if b == 8 else 1); s.hit("gtr", power(c, L * .95), b, 0, 1, -.45); s.hit("gtr", power(c + .07, L * .95), b, .06, 1, .45); s.hit("bs", sub(np.full(n_(L), float(hz(c))), adsr(n_(L), .005, 9, 1, .4)), b); s.hit("fac", press(), b, 0, .8); s.hit("fac", anvil(.5, .9), b, 12, .6, .5)
        if b >= 2: [s.hit("str", bowed(c + k, L, 146.832, 1400 + 200 * b, 6, .3, .8), b, 0, .4 + .07 * b) for k in (0, 7, 12, 13 if b == 5 else 15 if c in (0, 1) else 16)]
    play(s, "ld", lambda f, d: horn(f, d, 1.0, .04), R(2, 8), [[(0, 3, 7), (4, 3, 8), (8, 3, 7), (12, 4, 3)], [(0, 3, 5), (4, 3, 3), (8, 8, 0)], [(0, 3, 7), (4, 3, 8), (8, 3, 7), (12, 4, 12)], [(0, 3, 10), (4, 3, 8), (8, 8, 1)], [(0, 3, 12), (4, 3, 13), (8, 3, 12), (12, 4, 8)], [(0, 3, 7), (4, 3, 5), (8, 8, 4)]], 293.665, 1); play(s, "ld", lambda f, d: horn(f, d, .8, .04), [8], [[(0, 16, 0)]], 146.832, 1)
    # What is left of the Yard's four notes, over the wind. The last one never comes.
    play(s, "alone", lambda f, d: horn(f, d, .45, .1), [9, 10, 11], [[(8, 7, -5)], [(0, 6, 0), (8, 8, 2)], [(0, 4, 2)]], 293.665, 1); s.hit("cr", crash(3.4), 4); s.hit("cr", crash(4), 8); X = s.x
    m = lev(drums(X("dr"), .4), -19) + lev(circ(lambda z: hp(z, 120), X("gtr")), -22) + lev(X("bs"), -22) + lev(rev(X("fac"), TANK, .5), -24) + lev(rev(X("str"), HALL, .5), -22) + lev(rev(X("ld"), HALL, .5), -20.5) + lev(X("cr"), -29) + lev(rev(X("alone"), HALL, .9), -25)
    w = np.stack([shaped_noise(s.n, band(200, 900, 1.4), "ew1"), shaped_noise(s.n, band(200, 900, 1.4), "ew2")]) * curve([(0, 0), (s.bar * 7 / SR, .02), (s.bar * 9 / SR, .16), (s.bar * 10.5 / SR, .14), (s.bar * 12.5 / SR, 0)], s.n); return finish((m + lev(w, -30)) * db(curve([(0, -7), (s.bar * 4 / SR, -3), (s.bar * 7.9 / SR, 0), (s.n / SR, 0)], s.n)), -15.5, 2.5)
def ending_road():
    """Leaving. The rising figure of the Works finally resolves, over the Sump's falling bass, into the Yard's tune."""
    s = Cue(126, 30, "er", 43.6535); ch = [-3, -3, -5, -5, -7, -7, -5, -5, 0, 0, -3, -3, -7, -7, -5, -5, 0, 0, -8, -8, -7, -7, -5, -5, 0]; q = lambda c: 3 if c in (-3, -8) else 4
    for b, c in enumerate(ch[:-1]):
        for j, i in enumerate((0, 3, 6, 9, 12, 14)): s.hit("coil", bleep(F4 * 2 ** ((c + [0, 2, q(c), 7][j % 4] + 12 * (j > 3)) / 12), .22, 2.4, 2, .11), b, i, (.9 if j % 4 == 0 else .62) * min(1, .4 + b * .06), .55 * (-1) ** j)
        for i in range(0, 16, 2): s.hit("bs", bleep(87.307 * 2 ** (c / 12), .16, 1.2, 1, .09), b, i, 1 if i % 8 == 0 else .55)
        if b % 2 == 0: s.hit("sb", sub(np.full(n_(s.bar * 2 / SR), 87.307 / 2 * 2 ** (c / 12)), adsr(n_(s.bar * 2 / SR), .02, 9, 1, .15)), b); [s.hit("str", bowed(c + k, s.bar * 2 / SR, F4 / 2, 1100 + 80 * b, 5, .3, .7), b, 0, .8) for k in (0, 7, 12 + q(c))]
    s.pat("dr", kick(1), R(8, 24), "X...X...X...X...|X...X...X...X..x", .8); s.pat("dr", lambda i: snare(i % 2), R(8, 24), "....X.......X...|....X..o....X..o", .7); s.pat("hat", hat(.03), R(4, 24), "x.o.x.o.x.o.x.oo", .6, .2)
    wide = lambda rows: sum(([[(a[0] * 2 % 16, a[1] * 2, a[2]) for a in r if a[0] < 8], [(a[0] * 2 % 16, a[1] * 2, a[2]) for a in r if a[0] >= 8]] for r in rows), []); play(s, "mel", lambda f, d: horn(f, d, 1.0, .05), R(8, 24), wide(YARD[:4] + [YARD[4], YARD[5], YARD_B[4], [(0, 8, 2), (8, 8, 7)]]), F4, 1, .1)
    for k in (0, 4, 7, 12, 14): s.hit("str", bowed(k, 5, F4 / 2, 2400, 6, .1, 3), 24, 0, .9); s.hit("coil", epiano(F4 * 2 ** (k / 12), 4, .8), 24, k / 7, .8)
    s.hit("dr", kick(2), 24); s.hit("cr", crash(3.5), 8); s.hit("cr", crash(4), 24); s.hit("sb", sub(np.full(n_(5), 43.65), adsr(n_(5), .01, 9, 1, 3)), 24); play(s, "mel", lambda f, d: horn(f, d, .8, .05), [24], [[(0, 30, 7)]], F4, .8, .1); X = s.x
    return finish(db(curve([(0, -6), (s.bar * 8 / SR, -2), (s.bar * 16 / SR, 0), (s.n / SR, 0)], s.n)) * (lev(X("coil") + echo(X("coil"), s.step * 3 / SR, .5, 5, 400, 4000, loop=True) * .7, -23) + lev(X("bs"), -24) + lev(X("sb"), -24) + lev(rev(X("str"), HALL, .5), -23) + lev(drums(X("dr")), -22) + lev(X("hat"), -31) + lev(rev(X("mel"), HALL, .4), -19.5) + lev(X("cr"), -30)), -16, 3.0)
def duel_sting():
    """Two hits, one left, one right, then the drop between them."""
    s = Cue(150, 4, "ds")
    for i, p, f in ((0, -.8, 73.416), (4, .8, 110.0)): s.hit("a", power(0, .5, f), 0, i, 1, p); s.hit("d", kick(2), 0, i); s.hit("d", press(), 0, i, .8); s.hit("m", anvil(1 if p < 0 else 1.5, .7), 0, i, .9, p)
    s.hit("m", ratchet(0, 12, .03), 0, 8, .9); s.hit("a", power(1, 1.9), 1, 0, 1, -.5); s.hit("a", power(1.08, 1.9), 1, 0, 1, .5); s.hit("a", stab((0, 1, 7, 13), 1.4, 146.832, 3000, "ds"), 1, 0, .8); s.hit("d", kick(2), 1); s.hit("d", snare(2), 1); s.hit("m", crash(2.4), 1, 0, .8); s.hit("d", press(), 1)
    n = n_(1.5); s.hit("b", drive(np.sin(TAU * np.cumsum(np.geomspace(110, 27, n)) / SR) * perc(n, .6), 2), 1, 0, 1); X = s.x
    return finish(lev(circ(lambda z: hp(z, 110), X("a")), -20) + lev(drums(X("d"), .4), -18) + lev(rev(X("m"), TANK, .5), -23) + lev(X("b"), -22), -13, .6)

D4 = 293.665
def rivals():
    """Seven signatures of about three seconds, all on D so the game can tune them to the music."""
    def cue(name, bpm=140): return Cue(bpm, 5, "riv_" + name)
    def out(*parts): x = sum(parts); L = min(x.shape[1], n_(4.6)); return finish(fades(x[:, :L], .001, 1.1), -14, .3)
    o = {}
    s = cue("vex")  # Proud: a dotted march with a blade drawn across the top.
    row = [[(0, 3, 0), (3, 1, 0), (4, 4, 7), (8, 3, 8), (11, 1, 7), (12, 4, 3)], [(0, 3, 5), (3, 1, 3), (4, 10, 0)]]; play(s, "a", lead, [0, 1], row, D4, 1, -.1); play(s, "a", lambda f, d: horn(f, d, 1.8, .01), [0, 1], row, D4 * 2, .6, .15); s.pat("d", snare(1), [0, 1], "X..xX.x.X..xX.xx|X..xX...........", .8); s.pat("d", kick(1), [0, 1], "X...X...X...X...|X...X...........")
    n = n_(.9); s.hit("m", modal([2960, 4430, 6210, 8120], [.5, .4, .25, .15], [1, .8, .6, .4], n, "blade") + hp(white(n, "bl"), 4000) * np.exp(-((t_(n) - .09) / .05) ** 2) * 1.5, 0, 0, 1, .4); X = s.x; o["vex"] = out(lev(rev(X("a"), PLATE, .3), -18), lev(drums(X("d")), -20), lev(rev(X("m"), HALL, .4), -26))
    s = cue("doc")  # Calm: open fifths rising under a hand on the shoulder.
    for i, (st_, k) in enumerate(((0, 0), (4, 5), (8, 7), (14, 12))): [s.hit("a", epiano(float(D4 * 2 ** ((k + j) / 12)), 1.6, .75), 0, st_, 1, -.3 + .05 * j) for j in (0, 7, 14)]
    [s.hit("p", bowed(k, 2.2, D4 / 2, 1500, 5, .3, 1.0), 0, 0) for k in (0, 7, 14)]; s.hit("b", sub(np.full(n_(2.6), 73.4), adsr(n_(2.6), .08, 9, 1, .8)), 0); X = s.x; o["doc"] = out(lev(rev(X("a"), HALL, .4), -18), lev(rev(X("p"), HALL, .5), -22), lev(X("b"), -25))
    s = cue("hob", 150)  # Anxious: a stammer that trips, then finds the friendly note.
    for i, k in ((0, 0), (1, 0), (2, 0), (4, 1), (5, 0), (7, 3), (8, 3), (9, 3), (11, 2), (12, 3), (16, 0), (17, 0), (18, 7), (22, 7), (24, 9)): s.hit("a", pluck(D4 * 2 * 2 ** (k / 12), n_(.5 if i < 22 else 1.2), .8, .99, "hob"), i // 16, i % 16, .8 + .2 * (i % 4 == 0), .25 * (-1) ** i)
    s.pat("d", lambda i: ratchet(i % 3, 3, .02), [0, 1], "x.x.x..x.x.xx...|x.x...x.........", .9); s.pat("d", rim(), [0, 1], "x..x.x..x.xx....|x.x.....x.......", .8); s.hit("p", bowed(9, 1.2, D4 / 2, 1400, 4, .2, .6), 1, 6); s.hit("p", bowed(5, 1.2, D4 / 2, 1400, 4, .2, .6), 1, 6); X = s.x; o["hob"] = out(lev(X("a") + echo(X("a"), .15, .35, 3, loop=True), -17), lev(rev(X("d"), ROOM, .4), -23), lev(rev(X("p"), HALL, .4), -26))
    s = cue("silas")  # Showman: a brass flourish with a wink and a cymbal.
    for i, L, ks in ((0, .1, (0, 4, 7)), (2, .1, (0, 4, 7)), (3, .1, (2, 5, 9)), (4, .45, (4, 7, 12)), (10, .12, (2, 5, 9)), (12, .12, (3, 6, 10)), (14, 1.5, (4, 9, 14))): [s.hit("a", horn(float(D4 * 2 ** (k / 12)), L + .05, 1.7, .012, f"si{k}"), 0, i, 1, -.4 + .06 * k) for k in ks]
    s.hit("m", crash(2.4), 0, 14); s.pat("d", kick(1), [0], "X.......X.X.X.X."); s.pat("d", snare(0), [0], "....X.....xxxxX.", .8); m = n_(1.2); s.hit("m", hp(white(m, "sw"), 5000) * (t_(m) / 1.2) ** 3, 0, 3, .8); X = s.x; o["silas"] = out(lev(rev(X("a"), PLATE, .35), -17), lev(drums(X("d")), -21), lev(X("m"), -26))
    s = cue("latch")  # Reckless: falls down the stairs on purpose.
    for i, k in ((0, 0), (2, 0), (4, 6), (5, 5), (6, 3), (8, 0), (10, 0), (12, 1), (16, -2)): s.hit("a", power(k, .16 if i < 16 else 1.3), i // 16, i % 16, 1, -.4); s.hit("a", power(k + .08, .16 if i < 16 else 1.3), i // 16, i % 16, 1, .4)
    s.pat("d", kick(1), [0, 1], "X.X.X.X.X.X.XX..|X...............", 1); s.pat("d", lambda i: sheet(i % 3), [0, 1], "X...X...X...X.X.|X...............", .9); s.pat("d", lambda i: anvil([1, 1.33, .75][i % 3]), [0, 1], "..x..x.x..x.x.xx|X...............", .6); X = s.x; o["latch"] = out(lev(circ(lambda z: hp(z, 100), X("a")), -18), lev(drums(X("d"), .4), -18))
    s = cue("quill", 126)  # Devout: bells on the tritone, answering something overhead.
    for i, k in ((0, 0), (3, 6), (6, 7), (10, 13), (16, 12)): m = n_(2.0); f = D4 * 2 ** (k / 12); y = bleep(f, 1.8, 3.4, 3.53, .7); s.hit("a", y * (.75 + .25 * np.sin(TAU * 27.5 * t_(len(y)))), i // 16, i % 16, 1, .4 * (-1) ** i)
    s.hit("m", hum("high")[0, :n_(2.6)] * curve([(0, 0), (1.9, 1), (2.6, 0)], n_(2.6)), 0, 0); [s.hit("m", spark(i), 0, 3 * i + 1, 1.2, .6 * (-1) ** i) for i in range(5)]; s.hit("p", bowed(0, 2.4, D4 / 4, 900, 5, .4, .9), 0); s.hit("p", bowed(6, 2.4, D4 / 4, 900, 5, .4, .9), 0); X = s.x; o["quill"] = out(lev(rev(X("a"), HALL, .6), -18), lev(rev(X("m"), HALL, .3), -26), lev(rev(X("p"), HALL, .5), -23))
    s = Cue(105, 4, "riv_nan")  # Old water: a slow shanty turn on a reed, with the hull keeping time.
    play(s, "a", lambda f, d: horn(f, d, .75, .05), [0, 1], [[(0, 4, 0), (4, 2, 3), (6, 4, 5), (10, 2, 7), (12, 4, 5)], [(0, 2, 3), (2, 4, 2), (6, 10, 0)]], D4, 1); play(s, "a", lambda f, d: horn(f, d, .5, .05), [0, 1], [[(0, 12, -12), (12, 4, -14)], [(0, 6, -17), (6, 10, -12)]], D4, .7); s.pat("d", pipe(73.4, .7), [0, 1], "X.....x.....X...|......X.........", 1); s.pat("d", kick(2, 45), [0, 1], "X...........X...|......X.........", .8); X = s.x; o["nan"] = out(lev(rev(X("a"), TANK, .35), -17), lev(rev(X("d"), TANK, .5), -21))
    return o
