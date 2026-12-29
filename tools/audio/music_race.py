"""Race music. Three places, three motifs, written so that all of them fit together in The Long Haul.
Seven's theme (a pickup of four notes, five-one-two-three, from the Yard's tune) rides over every last lap in the minor, twice as slow as the drums.
Stacks: a stamping minor riff that leans on the flat second. Works: four rising notes that never resolve. Sump: a slow fall.
Mixes are set by loudness: every part is levelled to a figure in LUFS, so balance is written down, not guessed."""
from inst import *

ROOM, HALL, TANK, PLATE = ir("room", .55, 7000), ir("hall", 2.6, 4200, .03), ir("tank", 4.2, 3200, .02), ir("plate", 1.4, 8000, .008)
def lev(x, target): return x * db(target - lufs(x))
def rev(x, h, amt): return st(x) + conv(x, h, True) * amt
def drums(x, amt=.22, g=1.7, thr=-16): return circ(lambda z: drive(compress(z, thr, 4, .008, .09, 4), g), rev(norm(x), ROOM, amt))
def shift(rows, k): return [[(q[0], q[1], q[2] + k, *q[3:]) for q in r] for r in rows]
def play(s, bus, inst, bars, rows, root, g=1.0, p=0.0, legato=.95):
    """Plays a one-shot instrument inst(hz, seconds) from bar rows."""
    for k, b in enumerate(bars):
        for q in rows[k % len(rows)]: s.hit(bus, inst(float(hz(q[2], root)), round(q[1] * s.step / SR * legato, 4)), b, q[0], g * (q[3] if len(q) > 3 else 1), p)
R = lambda a, b, c=1: range(a, b, c)

S_CALL = [[(0, 2, 7), (3, 2, 8), (6, 2, 7), (8, 5, 3)], [(0, 2, 5), (3, 2, 3), (6, 7, 0)], [(0, 2, 7), (3, 2, 8), (6, 2, 7), (8, 5, 3)], [(0, 2, 10), (3, 2, 8), (6, 9, 7)]]
W_RISE = [[(0, 12, 0)], [(0, 12, 2)], [(0, 12, 3)], [(0, 14, 7)], [(0, 12, 0)], [(0, 12, 2)], [(0, 12, 3)], [(0, 15, 8)]]
def third(c): return 3 if c in (0, 5) else 4
def theme(ch):
    """Seven's theme, broad, over any chord list (semitones per bar). It asks on one pair of bars and answers on the next; where the harmony moves it climbs again instead."""
    o = []
    for b in range(0, len(ch), 2):
        c, d = ch[b], ch[b + 1]; q = b // 2 % 4; still = c == d == ch[b - 1] and b
        if still and q == 1: o += [[(0, 7, c + 2), (8, 7, c)], [(0, 14, c - 5)]]
        elif still and q == 3: o += [[(0, 7, c + 7), (8, 3, c + 5), (12, 3, c + third(c))], [(0, 14, c + 2)]]
        else: o += [[(0, 7, c - 5), (8, 3, c), (12, 3, c + 2)], [(0, 14, d + third(d) if c == d else c + third(c))]]
    return o
def crown(s, ch, root, bars=None):
    """The theme in the last lap's stem: brass on top, a hard lead an octave under it."""
    rows = theme(ch); bars = bars or range(len(ch))
    for b in bars: play(s, "th", lambda f, d: horn(f, d, 1.5, .02), [b], [rows[b]], root, 1, -.12, .97); play(s, "th", lead, [b], [rows[b]], root / 2, .5, .15, .97)
U_FALL = [[(0, 13, 0)], [(0, 10, -2), (12, 3, -2, .7)], [(0, 13, -4)], [(0, 10, -5), (12, 4, -1, .8)]]


def stacks1():
    """Flare Row. 140 beats a minute, D, 48 bars: riff, riff, climb, riff, foundry break, everything."""
    s = Song(140, 48, 4, 36.7081, "stacks1", swing=.12); full = [*R(0, 32), *R(40, 48)]
    KA, KB = "X..x......x..x..|X..x..X...x.....", "X.x...x...X..x..|X..x....x.X...x."; KD = "X.........x.....|X......x........"
    SN, GH = "....X.......X...|....X.......X..o", "......o.o.....o.|..o....o.o....o'"
    k = I = kick(1); s.pat("dr", k, [*R(0, 16), *R(24, 28)], KA); s.pat("dr", k, [*R(16, 24), *R(28, 32), *R(40, 48)], KB); s.pat("dr", kick(2), R(32, 40), KD, .9)
    s.pat("dr", lambda i: snare(i % 2), full, SN, .92); s.pat("dr", snare(2), R(32, 40), "........X.......", .95)
    for b in (15, 31, 47): s.pat("dr", lambda i: snare(i % 3), [b], "..........oxxXxX", .8)
    # Factory: the press keeps the bar, the anvil answers it.
    s.pat("fac", press(), R(0, 48), "X...............|................", 1); s.pat("fac", anvil(1), R(0, 48), "..........x.....|......x.......o.", .5, .35)
    s.pat("fac", hiss(.5), R(0, 48, 1), "................|............x...", .35, -.5)
    # Bass
    A = [[(0, 3, 0), (3, 2, 0), (6, 2, 0), (8, 1, 12, .7), (10, 2, 3), (13, 1, 1), (14, 2, 1)], [(0, 3, 0), (3, 2, 0), (6, 2, 0), (9, 1, 0), (10, 2, -2), (13, 3, -4)],
         [(0, 3, 0), (3, 2, 0), (6, 2, 0), (8, 1, 12, .7), (10, 2, 3), (13, 1, 1), (14, 2, 1)], [(0, 3, 0), (3, 2, 0), (6, 1, 0), (7, 1, 3), (8, 2, 5), (10, 2, 6), (12, 2, 5), (14, 2, 3)]]
    r = lambda c: [(0, 3, c), (3, 3, c), (6, 2, c + 12, .7), (8, 2, c), (11, 2, c), (14, 2, c + 7, .8)]
    B = [r(-4), r(-4), r(-2), r(-2), r(0), r(0), r(1), [(0, 3, 1), (3, 3, 1), (8, 2, 5), (10, 2, 4), (12, 4, 1)]]
    C = [[(0, 2, 0), (2, 1, 0), (3, 2, 0), (6, 2, 1), (8, 2, 0), (10, 1, 0), (11, 2, 3), (14, 2, -2)], [(0, 2, 0), (2, 1, 0), (3, 2, 0), (6, 2, 1), (8, 2, 6), (10, 2, 5), (12, 2, 3), (14, 2, 1)]]
    D = [[(0, 15, 0)], [(0, 15, 0)], [(0, 15, -2)], [(0, 15, -2)], [(0, 15, -4)], [(0, 15, -4)], [(0, 15, 1)], [(0, 7, 1), (8, 8, -1)]]
    nt = s.notes(R(0, 16), A) + s.notes(R(16, 24), B) + s.notes(R(24, 32), C) + s.notes(R(32, 40), D, .98) + s.notes(R(40, 44), A) + s.notes(R(44, 48), C)
    f, g, age = line(nt, s.n); wob = np.ones(s.n); a, b = int(s.at(32)), int(s.at(40)); w = np.arange(b - a) / s.step
    wob[a:b] = (.35 + .65 * (.5 - .5 * np.cos(TAU * w / np.where(w % 64 < 32, 4, 2.6667)))); dk = s.duck(R(0, 48), KA, .6)
    sb = sub(f, g) * dk; gr = grind(f, g, age, 1.0, wob, "s1") * dk; low = lp(gr, 420); mid = widen(hp(gr, 170), 9, .3)
    drone = rev(circ(lambda z: tvf(z, 330 + 170 * np.sin(TAU * np.arange(len(z)) / (s.bar * 8)), 1.4), multi(cyc(np.full(s.n, 36.7081)), s.n, (0,), "dr") + multi(cyc(np.full(s.n, 55.06)), s.n, (0,), "dr2") * .5), TANK, .5)
    # Top loop
    s.pat("hat", lambda i: hat(.022 + .012 * (i % 4 == 2), i % 3), [*R(0, 32), *R(40, 48)], "x.o.x.oox.o.x.oo", .9, .15); s.pat("hat", hat(.11), full, "..............o.|......o.........", .8, .2)
    s.pat("gh", lambda i: ghost(i % 3), full, GH, 1); s.pat("hat", ride(0), [*R(16, 24), *R(40, 48)], "x...x...x...x...", .7, -.25)
    s.pat("scr", lambda i: chain(i % 4), R(0, 48), "................|....x.........o.", 1, -.55); s.pat("scr", lambda i: ratchet(i % 3), R(8, 48), "......x.........|..........x..o..", .9, .55)
    s.pat("scr", lambda i: sheet(i % 3), R(32, 40), "X.....x.....x...|..x.....x..x..x.", 1, 0); s.pat("scr", grindwheel(1.2), [7, 23, 35, 39], "........X.......", .7, -.3)
    # Tunes
    for bars, inst, root, gg in ((R(8, 16), lambda f, d: pipe(f, .35), 293.665, 1), (R(32, 40), lambda f, d: pipe(f, .6), 293.665, 1), (R(40, 48), lambda f, d: pipe(f, .3), 587.33, .7)): play(s, "pipe", inst, bars, S_CALL, root, gg, .3)
    play(s, "lead", lead, R(24, 32), S_CALL, 293.665); play(s, "lead", lead, R(40, 48), S_CALL, 293.665)
    cz = {**{b: 0 for b in [*R(0, 16), *R(24, 32), *R(40, 48)]}, 16: -4, 17: -4, 18: -2, 19: -2, 20: 0, 21: 0, 22: 1, 23: 1}
    for b, c in cz.items():
        pt = "X..x..X....x..x." if 16 <= b < 24 else ("X.......x....x.." if b % 2 else "X.....x.........")
        for i, q in enumerate(pt):
            if q != ".": o = q == "X"; s.hit("gtr", power(c, .34 if o else .13, 73.416, not o), b, i, VEL[q], -.4); s.hit("gtr", power(c + .06, .34 if o else .13, 73.416, not o), b, i + .06, VEL[q], .4)
    for b in (0, 16, 24, 40): s.hit("cr", crash(), b, 0, 1)
    for i, b in enumerate(R(32, 40)): s.hit("pad", bowed(D[i][0][2], s.bar / SR * 1.02, 146.832, 1500, 5, .2, .3), b); s.hit("pad", bowed(D[i][0][2] + 7, s.bar / SR * 1.02, 146.832, 1500, 5, .2, .3), b, 0, .7)
    # Final lap: a racing sixteenth figure, a works siren and a high held fifth.
    for b in full:
        c = cz[b]
        for i in range(16): s.hit("arp", stab((([0, 3, 7, 12, 10, 7, 3, 1] if b % 4 < 3 else [0, 5, 7, 13, 12, 8, 7, 3])[i % 8] + c,), .07, 587.33, 4200, "arp"), b, i, .6 + .4 * (i % 4 == 0), .5 * (-1) ** i)
    for b in R(0, 48, 8): s.hit("sir", siren(587, 880, s.bar * 3.4 / SR, 1 / (s.bar * 2 / SR)), b + 4, 0, 1, -.35)
    s.pat("fdr", lambda i: snare(1), full, "..x..x....x..x.x|..x..x....x.xxxx", .7); s.pat("fdr", lambda i: tom([78, 98, 117][i % 3]), R(0, 48), "x.....x.....x...|x..x..x..x..x.x.", .8, .1)
    s.pat("fdr", crash(1.2), full, "X...............|................", .5); s.pat("fdr", hat(.02), full, "oooooooooooooooo", .55, -.3)
    for b in R(32, 40, 1): s.pat("fdr", lambda i: snare(1), [b], "o.o.o.o.o.o.o.o." if b < 36 else "oooooooooooooooo" if b < 38 else "xxxxxxxxxxxxxxxx", .5 + .06 * (b - 32))
    s.hit("fdr", riser(s.bar * 4 / SR), 36, 0, .9)
    crown(s, [cz.get(b, 0) for b in R(0, 32)] + [D[i][0][2] for i in range(7)] + [1] + [0] * 8, 587.33)
    for b in (7, 23, 43): s.pat("dr", lambda i: snare(i % 3), [b], "............o.xx", .7)
    X = s.x
    return s, master(shape(s, {
        "l1": lev(drums(X("dr")), -19) + lev(sb, -23) + lev(low, -25) + lev(rev(X("fac"), ROOM, .3), -25) + lev(drone, -34),
        "l2": lev(X("hat"), -28) + lev(drums(X("gh"), .3), -29) + lev(mid, -21.5) + lev(rev(X("scr"), PLATE, .25), -27),
        "l3": lev(rev(X("lead"), PLATE, .22) + echo(X("lead"), s.step * 3 / SR, .4, 4, loop=True) * .6, -22) + lev(rev(X("pipe"), TANK, .3), -25) + lev(circ(lambda z: hp(z, 160), X("gtr")), -23.5) + lev(X("cr"), -28) + lev(rev(X("pad"), HALL, .4), -27),
        "final": lev(rev(X("th"), HALL, .35), -20.5) + lev(X("arp") + echo(X("arp"), s.step * 3 / SR, .4, 3, loop=True) * .5, -27) + lev(rev(X("sir"), HALL, .6), -31) + lev(drums(X("fdr"), .25), -24),
    }, [(0, -1.5), (8, -1.5), (8.01, 0), (31.9, 0), (32, -6), (36, -5), (39.9, -.5), (40, 1), (48, 1)], [(7, 14), (23, 12), (31, 12), (39, 12)]), ("l1", "l2", "l3"))


def stacks2():
    """Clinker. 175 beats a minute, E, 64 bars. Chopped breaks over a half-speed bass that slides like a crane."""
    s = Song(175, 64, 4, 41.2034, "stacks2", swing=.06); br = [*R(32, 40)]; full = [b for b in R(0, 64) if b not in br]
    K1, K2, K3 = "X.....x...X.....|X..x......X..x..", "X.X.......X..x..|..x...X...X.x...", "X..x..X...x.x...|X.....x.x.X..x.."
    S1, S2 = "....X..o.o..X...|....X..o.o..X.oo", "....X..o....X..x|.o..X..o.x....Xo"
    s.pat("dr", kick(1, 57), R(0, 16), K1); s.pat("dr", kick(1, 57), [*R(16, 32), *R(40, 48)], K2); s.pat("dr", kick(1, 57), R(48, 64), K3); s.pat("dr", kick(2, 50), br, "X...............|..........x.....", .9)
    s.pat("dr", lambda i: snare(1 - i % 2), [b for b in full if b < 24 or b >= 56], S1, .9); s.pat("dr", lambda i: snare(1 - i % 2), [*R(24, 32), *R(40, 56)], S2, .9)
    for b in (15, 31, 47, 63): s.pat("dr", lambda i: snare(i % 3), [b], "........o.oxxxXX", .75)
    # Pistons turn in threes against the four of the drums.
    for i in range(int(64 * 16 / 6)): s.hit("fac", pipe([98, 98, 123.5][i % 3], .1), i * 6 // 16, i * 6 % 16, .8 if i % 3 else 1, .4 * (-1) ** i)
    s.pat("fac", press(), R(0, 64), "X...............|................|................|........x.......", .9)
    P = [[(0, 9, 0), (10, 5, 0, .8)], [(0, 6, 0), (6, 4, 3), (10, 6, 1)], [(0, 9, 0), (10, 5, 0, .8)], [(0, 6, -2), (6, 10, -4)]]
    Q = [[(0, 15, -4)], [(0, 6, -4), (6, 9, 3)], [(0, 15, -2)], [(0, 6, -2), (6, 9, 5)], [(0, 15, 0)], [(0, 10, 0), (10, 6, 7)], [(0, 15, 1)], [(0, 6, 1), (6, 5, 5), (11, 5, 8)]]
    Z = [[(0, 16, 0)], [(0, 16, 0)], [(0, 16, 1)], [(0, 16, 1)], [(0, 16, 0)], [(0, 16, 0)], [(0, 16, -2)], [(0, 16, -1)]]
    nt = s.notes(R(0, 16), P, .97) + s.notes(R(16, 32), Q, .98) + s.notes(R(32, 40), Z, .99) + s.notes(R(40, 48), P, .97) + s.notes(R(48, 56), Q, .98) + s.notes(R(56, 64), P, .97)
    f, g, age = line(nt, s.n, .045, 41.2034); w = np.arange(s.n) / s.step; sec = (w // 32).astype(int) % 4
    wob = .3 + .7 * (.5 + .5 * np.cos(TAU * w / np.choose(sec, [6, 4, 3, 8]))); dk = s.duck(R(0, 64), K1, .55, .12)
    sb = sub(f, g) * dk; gr = grind(f, g, age * .5, 1.1, wob, "s2", 3200) * dk
    s.pat("hat", lambda i: hat(.018 + .014 * (i % 4 == 2), i % 3), full, "x.x.x.x.x.x.x.x.|x.x.x.xox.x.x.xo", .8, .2); s.pat("hat", ride(1), [*R(16, 32), *R(48, 64)], "x...x...x...x...", .75, -.3)
    s.pat("gh", lambda i: ghost(i % 3), full, "..o....'.o.o..o.|.'o...o'..o.o'.o", 1); s.pat("scr", lambda i: ratchet(i % 3), R(0, 64), "................|......x.....x...", .9, .6)
    s.pat("scr", lambda i: chain(i % 4, 6, .16), R(8, 64), "..........x.....|..x.............", 1, -.6); s.pat("scr", lambda i: sheet(i % 3), br, "X..x..x..x..x...|X..x..x.....xxxx", .9); s.pat("scr", grindwheel(.9, 2300), [7, 15, 31, 39, 55], "......X.........", .8, .3)
    # Call from the lead, answer from the anvils.
    CALL = [[(0, 3, 7), (3, 3, 8), (6, 4, 7), (10, 6, 3)], [], [(0, 3, 5), (3, 3, 3), (6, 4, 1), (10, 6, 0)], []]; ANS = [[], [(0, 2, 12), (3, 2, 12), (6, 2, 10), (8, 2, 7), (11, 3, 8)], [], [(0, 2, 7), (3, 2, 8), (6, 2, 7), (8, 2, 3), (11, 3, 1)]]
    play(s, "lead", lead, [*R(8, 16), *R(40, 48), *R(56, 64)], CALL, 329.628); play(s, "pipe", lambda f, d: pipe(f, .3), [*R(8, 16), *R(40, 48), *R(56, 64)], ANS, 329.628, 1, .35); play(s, "pipe", lambda f, d: pipe(f, .55), br, S_CALL, 329.628, 1, -.2)
    ch = [-4, -4, -2, -2, 0, 0, 1, 1]
    for b in [*R(16, 32), *R(48, 56)]:
        c = ch[b % 8]
        for i, q in enumerate("X.....x..X....x."):
            if q != ".": s.hit("gtr", power(c, .5 if q == "X" else .14, 82.407, q != "X"), b, i, VEL[q], -.45); s.hit("gtr", power(c + .06, .5 if q == "X" else .14, 82.407, q != "X"), b, i + .07, VEL[q], .45)
        if b % 2 == 0: [s.hit("pad", bowed(c + e, s.bar * 2 / SR, 164.814, 2000, 5, .15, .3), b, 0, .8) for e in (0, 7, 15 if c in (0,) else 16 if c in (-4, -2, 1) else 15)]
    for b in (0, 8): s.pat("gtr", power(0, .12, 82.407, True), R(b, b + 8), "X..x..x...x..x..", .6)
    for b in (0, 16, 40, 48): s.hit("cr", crash(), b)
    for b in full:
        c = ch[b % 8] if b in [*R(16, 32), *R(48, 56)] else 0
        for i in range(16): s.hit("arp", stab(([0, 7, 12, 3, 7, 13, 12, 7][(i + 3 * (b % 2)) % 8] + c,), .06, 659.255, 4500, "arp2"), b, i, .55 + .45 * (i % 3 == 0), .6 * (-1) ** (i // 2))
    for b in R(0, 64, 16): s.hit("sir", siren(659, 988, s.bar * 5 / SR, .5), b + 10, 0, 1, .4)
    s.pat("fdr", lambda i: tom([74, 92, 110, 138][i % 4]), R(0, 64), "x..x..x..x..x.x.|x..x..x.xx.x.x.x", .8); s.pat("fdr", crash(1.2), full, "X...............|................", .5); s.pat("fdr", lambda i: snare(1), full, "..x....x.x....x.|..x..x...x.x..xx", .6)
    s.pat("fdr", lambda i: snare(1), br, "oooooooooooooooo", .55); s.hit("fdr", riser(s.bar * 8 / SR), 32, 0, 1)
    crown(s, [ch[b % 8] if b in [*R(16, 32), *R(48, 56)] else 0 for b in R(0, 64)], 659.255)
    X = s.x
    return s, master(shape(s, {
        "l1": lev(drums(X("dr"), .2, 1.8), -18.5) + lev(sb, -23) + lev(lp(gr, 380), -26) + lev(rev(X("fac"), ROOM, .35), -26),
        "l2": lev(X("hat"), -28) + lev(drums(X("gh"), .3), -28.5) + lev(widen(hp(gr, 170), 8, .3), -21.5) + lev(rev(X("scr"), PLATE, .25), -27),
        "l3": lev(rev(X("lead"), PLATE, .2) + echo(X("lead"), s.step * 6 / SR, .42, 4, loop=True) * .7, -22) + lev(rev(X("pipe"), TANK, .28), -24) + lev(circ(lambda z: hp(z, 160), X("gtr")), -24) + lev(rev(X("pad"), HALL, .4), -27) + lev(X("cr"), -28),
        "final": lev(rev(X("th"), HALL, .35), -20.5) + lev(X("arp") + echo(X("arp"), s.step * 3 / SR, .4, 3, loop=True) * .5, -27) + lev(rev(X("sir"), HALL, .6), -31) + lev(drums(X("fdr"), .25), -24),
    }, [(0, -2), (8, -1.5), (8.01, 0), (31.9, .3), (32, -6.5), (36, -5), (39.9, 0), (40, .5), (56, 1), (64, 1)], [(15, 12), (31, 8), (39, 12), (55, 14)]), ("l1", "l2", "l3"))


def works():
    """The Works. 126 beats a minute, A, 48 bars. A pulse in three-three-two, coils that climb, and room for the hum."""
    s = Song(126, 48, 4, 55.0, "works"); chd = [0] * 8 + [0, 0, -4, -4, 0, 0, -4, -4] + [5, 5, 5, 5, 7, 7, 7, 7] + [0] * 4 + [-4] * 4 + [0] * 8 + [-4, -4, -2, -2, 0, 0, 7, 7]; void = [*R(32, 40)]
    minor = {0: (0, 3, 7), -4: (0, 4, 7), 5: (0, 3, 7), 7: (0, 4, 7), -2: (0, 4, 7)}; live = [b for b in R(0, 48) if b not in void]
    s.pat("dr", kick(0, 54), live, "X...............|X.........x.....", .9); s.pat("dr", kick(0, 54), void, "X...............|................", .7)
    for b in R(0, 48):
        for i in (0, 3, 6, 8, 11, 14): s.hit("pul", bleep(55.0 * 2 ** (chd[b] / 12), .22, 1.3, 2, .1), b, i, 1 if i in (0, 8) else .62)
    s.pat("tick", rim(), R(0, 48), "............o...|......o.......o.", .8, .4); r = rs("ins")
    for b in R(0, 48):  # insulators ringing in the wind
        if r.random() < .62: s.hit("gls", glass(float(1760 * 2 ** (r.choice([0, 2, 3, 7, 10, 12]) / 12))), b, int(r.integers(1, 15)), r.uniform(.3, 1), r.uniform(-.8, .8))
    fa = cyc(np.full(s.n, 55.0)); u = np.arange(s.n) / s.n; drone = rev(circ(lambda z: tvf(z, 240 + 160 * np.sin(TAU * 3 * np.arange(len(z)) / s.n), 1.6), multi(fa, s.n, (0,), "wd") + saw(cyc(np.full(s.n, 82.41)), s.n) * .5 + sine(cyc(np.full(s.n, 110.7)), s.n) * .6), HALL, .6)
    # Coils: the rising four-note figure, broken into sixteenths.
    for b in R(0, 48):
        c = chd[b]; ar = [0, 2, 3, 7] if c in (0, 5) else [0, 2, 4, 7]; up = [0, 2, 3, 8] if c == 0 and b % 4 == 3 else ar
        for j, i in enumerate((0, 3, 6, 9, 12, 14)): s.hit("coil", bleep(440.0 * 2 ** ((c + up[j % 4] + 12 * (j > 3)) / 12), .2, 3.2, 3.01, .09), b, i, .9 if j % 4 == 0 else .65, .55 * (-1) ** j)
    s.pat("tk2", hat(.02), live, "..o...o...o...o.|..o...o...o.o.o.", .8, .2); s.pat("tk2", lambda i: spark(i % 5), R(0, 48), "....x.........o.|..........x.....", 1.2, -.5); s.pat("tk2", rim(), live, "....x.......x...", .8, -.1)
    BL = [[(0, 2, 0), (3, 2, 0), (6, 1, 0), (8, 2, 0), (11, 2, 0), (14, 1, 12, .6)]]; nt = []
    for b in R(0, 48): nt += s.notes([b], shift(BL, chd[b])) if b in live else s.notes([b], [[(0, 15, 0, .5)]])
    f, g, age = line(nt, s.n, .01, 55.0); dk = s.duck(live, "X.......X.......", .5); mb = grind(f, g, age, .6, None, "wk", 1100) * dk
    # Storm: a broken beat, strings that climb and stop short, long iron bass.
    KS = "X..x....x.X.....|X.....x...X..x.."; s.pat("sdr", kick(1, 55), live, KS); s.pat("sdr", lambda i: snare(i % 2), live, "....X.......X...|....X..o.o..X..o", .9); s.pat("sdr", lambda i: ghost(i % 3), live, "..o...o..o....o.", .8); s.pat("sdr", lambda i: tom([70, 88][i % 2]), void, "x.....x.....x...|....x...x.x.x.xx", .8)
    s.pat("sht", lambda i: sheet(i % 3), R(0, 48), "................|............x...", .8, .5)
    for a in (0, 8, 16, 24, 40):
        for k, row in enumerate(W_RISE):
            c = chd[a + k]; v = row[0][2] if a in (0, 24) else [0, 2, 3, 7, 7, 8, 10, 11][k]
            for o, gg in ((0, 1), (12, .55), (-12, .6)): s.hit("str", bowed(v + o, s.bar / SR * .97, 220.0, 2600, 5, .12, .25), a + k, 0, gg)
    for a in R(0, 48): s.hit("pad", bowed(chd[a] + minor[chd[a]][1], s.bar / SR, 220.0, 1300, 4, .2, .3), a, 0, .7); s.hit("pad", bowed(chd[a] + 7, s.bar / SR, 220.0, 1300, 4, .2, .3), a, 0, .6)
    # Final lap: tremolo on the unresolved sixth.
    for b in R(0, 48):
        c = chd[b]
        for i in range(16): s.hit("trm", stab((c + minor[c][2], c + 12), .06, 440.0, 2600, "tr"), b, i, .5 + .5 * (i % 3 == 0) * (i < 15), .3 * (-1) ** i)
        s.hit("top", bowed(c + [12, 14, 15, 20][b % 4] if c in (0, 5) else c + 16, s.bar / SR, 440.0, 4200, 5, .05, .15), b, 0, 1)
    s.pat("fdr", lambda i: tom([66, 82, 99][i % 3]), R(0, 48), "x..x..x.x..x..x.|x..x..x.x.xx.xxx", .9); s.pat("fdr", crash(1.6), R(0, 48), "X...............|................|................|................", .7); s.pat("fdr", lambda i: snare(1), R(0, 48), "..o..o.x..o..o.x", .6); s.hit("fdr", riser(s.bar * 4 / SR), 36, 0, .9)
    crown(s, chd, 440.0)
    X = s.x
    return s, master(shape(s, {
        "l1": lev(drums(X("dr"), .15, 1.3), -23) + lev(circ(lambda z: eq(z, ("pk", 170, 1, 4)), X("pul")) + echo(X("pul"), s.step * 3 / SR, .35, 3, 200, 1200, loop=True) * .5, -21.5) + lev(rev(X("tick") + X("gls"), HALL, .7), -29) + lev(drone, -30),
        "l2": lev(rev(X("coil"), HALL, .25) + echo(X("coil"), s.step * 3 / SR, .5, 6, 400, 4000, loop=True) * .8, -23) + lev(rev(X("tk2"), PLATE, .3), -28) + lev(mb, -23),
        "l3": lev(drums(X("sdr"), .25, 1.7), -19) + lev(rev(X("str"), HALL, .5), -21) + lev(rev(X("pad"), HALL, .5), -26) + lev(rev(X("sht"), TANK, .5), -28),
        "final": lev(rev(X("th"), HALL, .4), -20.5) + lev(rev(X("trm"), HALL, .25), -27) + lev(rev(X("top"), HALL, .5), -29) + lev(drums(X("fdr"), .3), -23.5),
    }, [(0, -2), (8, -1), (16, 0), (31.9, 1.5), (32, -6), (36, -5), (39.9, 0), (40, 1.5), (48, 1.5)], [(15, 12), (31, 12), (39, 8)]), ("l1", "l2", "l3"))


def hum(which):
    """Mains hum on A, one bar-free loop. The game bends its pitch and level with the charge countdown."""
    n = SR * 4; t = t_(n); f = 55.0
    if which == "low":
        a = 1 + .18 * np.sin(TAU * 7 * t) + .1 * np.sin(TAU * 11.25 * t)
        x = sum(g * np.sin(TAU * f * k * t + .6 * np.sin(TAU * .5 * k * t)) for k, g in ((1, .9), (2, 1), (3, .35), (4, .55), (6, .4), (8, .22), (10, .2), (12, .12), (16, .08)))
        x = drive(x * a * .5, 1.8) + shaped_noise(n, band(90, 700), "hum") * .12; x = np.stack([x, np.roll(x, 97)])
    else:
        a = .55 + .45 * np.abs(np.sin(TAU * 27.5 * t)) ** 3
        x = sum(g * np.sin(TAU * (f * k * t) + 1.2 * np.sin(TAU * (f * 2 + o) * t)) for k, g, o in ((8, .5, 0), (16, .7, .25), (24, .5, .5), (32, .35, .25), (47, .2, .75), (64, .12, 0)))
        x = x * a * .5 + shaped_noise(n, band(3500, 9500), "humh") * (np.abs(np.sin(TAU * 55 * t)) ** 6) * 1.4; x = np.stack([x, np.roll(x, 173)])
    return limit(lev(x, -16 if which == "low" else -17), .85)


def sump():
    """The Sump. 70 beats a minute, C, 32 bars. One falling line, a hull that answers, and a trough where the floor goes. A layer for the air."""
    s = Song(70, 32, 4, 32.7032, "sump", swing=.16); trough = R(24, 32); up = R(0, 32)
    V = [[(0, 7, 0), (8, 3, 0, .8), (12, 4, 3)], [(0, 10, -2), (12, 4, 2, .8)], [(0, 7, -4), (8, 8, -4, .8)], [(0, 6, -5), (6, 5, -5, .7), (12, 4, -1)]]
    W = [[(0, 11, 5), (12, 4, 3)], [(0, 10, 0), (12, 4, 2, .8)], [(0, 7, -4), (8, 8, 1)], [(0, 12, -5), (12, 4, -1)]]
    # The trough: the flat second of the Stacks, held under water, then a slow climb out.
    Y = [[(0, 15, 0)], [(0, 15, 1)], [(0, 15, 0)], [(0, 7, 1), (8, 8, 3)], [(0, 15, -4)], [(0, 7, -4), (8, 8, -2)], [(0, 15, -7)], [(0, 3, -5), (4, 3, -5), (8, 3, -5), (11, 5, -1)]]
    nt = s.notes(R(0, 8), U_FALL, .97) + s.notes(R(8, 16), V, .97) + s.notes(R(16, 20), W, .97) + s.notes(R(20, 24), V, .97) + s.notes(trough, Y, .98); f, g, age = line(nt, s.n, .07, 32.7032)
    sb = sub(f, g) + .35 * sine(cyc(f * 2), s.n) * g; dp = grind(f, g, age * .35, .7, .45 + .3 * np.sin(TAU * np.arange(s.n) / (s.step * 8)), "sp", 900)
    s.pat("dr", kick(2, 47), up, "X.........o.....|X..............o", .9); s.pat("dr", kick(2, 47), trough, "X...............|................", 1); rt = [0, -2, -4, -5] * 4 + [5, 0, -4, -5] + [0, -2, -4, -5] + [0, 1, 0, 1, -4, -4, -7, -5]
    for b in R(0, 32):
        q = (0, 3, 7, 14) if rt[b] in (0, 5) else (0, 3, 7, 14) if rt[b] == -7 else (0, 4, 7, 14) if rt[b] != -5 else (0, 5, 7, 12)
        for k in q: s.hit("pad", bowed(rt[b] + k, s.bar / SR * 1.02, 130.813, 900, 4, .7, .9, "sea"), b, 0, 1 if k < 8 else .6)
    # Metal: struck hull and pipes, tuned to the fall, each note thrown into a tank.
    M1 = [[(4, 2, 7), (10, 2, 3)], [(6, 2, 2)], [(2, 2, 3), (4, 2, 0), (12, 2, 7)], [(6, 2, 2), (14, 2, -1)]]; M2 = [[(2, 2, 12), (4, 2, 7), (11, 2, 8)], [(4, 2, 10), (10, 2, 7)], [(2, 2, 8), (6, 2, 7), (10, 2, 3)], [(4, 2, 7), (12, 2, 11)]]
    play(s, "met", lambda f, d: pipe(f, .8), [*R(0, 8), *R(16, 20)], M1, 261.626, 1, -.2); play(s, "met", lambda f, d: pipe(f, .6), [*R(8, 16), *R(20, 24)], M2, 261.626, .9, .25)
    # Seven's four notes on the hull, slow, each one let ring. The last bar has them quick, as a way out.
    play(s, "met", lambda f, d: pipe(f, 1.3), trough, [[(0, 2, 7), (8, 2, 12)], [(4, 2, 13)], [(0, 2, 15)], [], [(0, 2, 8), (8, 2, 12)], [(0, 2, 14)], [(0, 2, 15), (10, 2, 14)], [(4, 1, 7), (6, 1, 12), (8, 1, 14), (10, 2, 15), (13, 2, 14)]], 261.626, 1.1, 0); s.pat("met", anvil(.5, .7), R(0, 32), "................|........x.......", .6, .5)
    n = n_(4.5); t = t_(n)
    for i, b in enumerate((1, 5, 10, 13, 18, 22, 25, 29)):  # hull groan
        f0 = [92, 78, 104, 69, 87, 98, 62, 74][i]; fv = f0 * (1 + .12 * np.sin(TAU * .31 * t + i) + .03 * np.sin(TAU * 1.7 * t)); s.hit("grn", tvf(np.sin(TAU * np.cumsum(fv) / SR + 3 * np.sin(TAU * np.cumsum(fv * 1.41) / SR)) * np.sin(np.pi * t / t[-1]) ** 1.5, 500, 2), b, 8, 1, .7 * (-1) ** i)
    # Drive: half-speed weight with dub echoes.
    s.pat("hdr", kick(1, 51), up, "X.....x...x.....|X..x......x..x..", 1); s.pat("hdr", snare(2), up, "........X.......|........X.....o.", 1); s.pat("hdr", lambda i: ghost(i % 3), up, "...o.....o....o.|..'..o.....o.o..", .8)
    s.pat("hdr", kick(1, 51), trough, "X...............|X.......x.......|X...............|X.......x....x..", 1); s.pat("hdr", snare(2), trough, "........X.......", .9); s.pat("hdr", lambda i: snare(i % 3), [31], "..........oxxXxX", .8); s.pat("hdr", lambda i: tom([70, 84, 104][i % 3]), [15, 23, 31], "x..x..x.x.......", .9)
    s.pat("hh", lambda i: hat(.03, i % 3), up, "x.oxx.o.x.oxx.oo", .8, .2); s.pat("hh", hat(.16), up, "....x.......x...", .7, -.2); s.pat("dub", rim(), R(0, 32), "...x............|......x.........", 1, .3); s.pat("dub", stab((0, 3, 7), .12, 261.626, 1800, "dub"), R(0, 32), "................|..x.............", .9, -.2)
    s.pat("scr", lambda i: chain(i % 4, 14, .7), R(0, 32), "................|................|............x...|................", 1, -.6)
    for b in R(0, 32):
        for i in range(16): s.hit("trm", stab((rt[b] + 7, rt[b] + 12, rt[b] + (15 if rt[b] in (0, 5, -7) else 16)), .09, 261.626, 2400, "trs"), b, i, .5 + .5 * (i % 4 == 0), .4 * (-1) ** i)
        s.hit("top", bowed([12, 14, 15, 19][b % 4], s.bar / SR, 261.626, 3600, 5, .3, .4), b, 0)
    # The theme crosses the falling bass and settles late.
    SW = [[(0, 7, -5), (8, 3, 0), (12, 3, 2)], [(0, 7, 3), (8, 7, 2)], [(0, 7, 0), (8, 3, 3), (12, 3, 5)], [(0, 7, 7), (8, 7, 2)]]; SX = [[(0, 7, 0), (8, 3, 5), (12, 3, 7)], [(0, 14, 7)], [(0, 7, 8), (8, 3, 7), (12, 3, 3)], [(0, 14, 2)]]; SY = [[(0, 7, -5), (8, 7, 0)], [(0, 14, 1)], [(0, 7, 3), (8, 7, 0)], [(0, 14, 1)], [(0, 7, 0), (8, 7, 3)], [(0, 14, 3)], [(0, 7, 0), (8, 7, -2)], [(0, 7, -1), (8, 3, 2), (12, 3, 7)]]
    for a, rows in ((0, SW), (4, SW), (8, SW), (12, SW), (16, SX), (20, SW), (24, SY)): play(s, "th", lambda f, d: horn(f, d, 1.3, .04), R(a, a + len(rows)), rows, 523.251, 1, -.1, .97); play(s, "th", lead, R(a, a + len(rows)), rows, 261.626, .45, .15, .97)
    s.pat("fdr", lambda i: tom([60, 74, 92][i % 3]), R(0, 32), "x.ox..x.x.ox..xx", 1); s.pat("fdr", crash(), R(0, 32), "X...............|................|................|................", .7); s.pat("fdr", snare(1), R(0, 32), "..............xx|....o.....x.xxxx", .6)
    # Air: wind across the canopy and one high tone. It is silent in the mix until the craft leaves the water.
    u = np.arange(s.n) / SR; T = s.n / SR; q = lambda c: round(c * T) / T
    wind = np.stack([shaped_noise(s.n, band(260, 900, 1.5), "wa1"), shaped_noise(s.n, band(260, 900, 1.5), "wa2")]) * (.7 + .3 * np.sin(TAU * q(.23) * u)) + np.stack([shaped_noise(s.n, band(1900, 2500, 4), "wb1"), shaped_noise(s.n, band(2100, 2900, 4), "wb2")]) * .3 * (.5 + .5 * np.sin(TAU * q(.41) * u))
    tone = sum(g * np.sin(TAU * q(fq) * u) for fq, g in ((1567.98, 1), (1569.1, .8), (3135.96, .15), (1046.5, .3))) * (.8 + .2 * np.sin(TAU * q(.11) * u))
    X = s.x; dk = s.duck(up, "X.....x...x.....|X..x......x..x..", .45, .2)
    o = master(shape(s, {
        "l1": lev(sb, -19.5) + lev(circ(lambda z: lp(z, 900), dp), -24) + lev(rev(X("dr"), HALL, .15), -24) + lev(rev(X("pad"), HALL, .6), -25),
        "l2": lev(rev(X("met"), TANK, .5) + echo(X("met"), s.step * 3 / SR, .55, 7, 300, 2600, loop=True) * .9, -22.5) + lev(rev(X("grn"), TANK, .8), -27),
        "l3": lev(drums(X("hdr"), .3, 1.8), -18.5) + lev(X("hh"), -28) + lev(widen(circ(lambda z: hp(z, 200), dp) * dk, 12, .4), -23) + lev(X("dub") + echo(X("dub"), s.step * 3 / SR, .62, 9, 350, 2400, loop=True), -26) + lev(rev(X("scr"), TANK, .5), -29),
        "final": lev(rev(X("th"), HALL, .4), -20.5) + lev(rev(X("trm"), HALL, .3), -27) + lev(rev(X("top"), HALL, .5), -29) + lev(drums(X("fdr"), .35), -23.5),
    }, [(0, -1.5), (7.9, -.5), (8, 0), (15.9, .5), (16, -3), (19.9, -.5), (20, 1), (23.9, 1), (24, -4.5), (28, -3.5), (31.5, 0), (32, 0)], [(15, 14), (23, 12)], ("l1",)), ("l1", "l2", "l3"))
    o["air"] = lev(rev(lev(wind, -26) + lev(rev(tone, HALL, .8), -30), HALL, .3), -25); return s, o


def haul():
    """The Long Haul. 140 beats a minute, D, 64 bars. Every place has its own stem over one drive; the last quarter adds the Yard's tune."""
    s = Song(140, 64, 4, 36.7081, "haul", swing=.1); p1 = [0, 0, -2, -2, -4, -4, -5, -5]; p2 = [5, 5, 0, 0, -4, -2, 0, -5]; ch = (p1 + p1 + p2 + p2 + p1 + p1 + p2 + p1); q3 = lambda c: 3 if c in (0, 5) else 4; low = [*R(32, 40)]; on = [b for b in R(0, 64) if b not in low]
    KA, KB = "X..x......x..x..|X..x..X...x.....", "X.x...x...X..x..|X..x....x.X...x."
    s.pat("dr", kick(1), [*R(0, 16), *R(40, 48)], KA); s.pat("dr", kick(1), [*R(16, 32), *R(48, 64)], KB); s.pat("dr", kick(2), low, "X...............", .9); s.pat("dr", lambda i: snare(i % 2), on, "....X.......X...|....X.......X..o", .9)
    for b in (15, 31, 39, 63): s.pat("dr", lambda i: snare(i % 3), [b], "........oooxxxXX", .8)
    s.pat("hat", lambda i: hat(.024, i % 3), on, "x.o.x.o.x.o.x.oo", .8, .15); rf = [(0, 3, 0), (3, 2, 0), (6, 2, 0), (8, 2, 0), (11, 2, 0), (14, 2, 7, .8)]
    nt = []
    for b in R(0, 64): nt += s.notes([b], shift([rf], ch[b])) if b in on else s.notes([b], [[(0, 15, ch[b])]])
    f, g, age = line(nt, s.n); dk = s.duck(R(0, 64), KA, .55); sb = sub(f, g) * dk; cb = grind(f, g, age, .6, None, "h1", 1100) * dk
    # The Stacks
    gt = []
    for b in R(0, 64): gt += s.notes([b], shift([[(0, 2, 0), (2, 1, 0), (3, 2, 0), (6, 2, 12, .7), (8, 2, 0), (10, 1, 0), (11, 2, 3 if q3(ch[b]) == 3 else 2), (14, 2, 1 if ch[b] == 0 else -2)]], ch[b]))
    f2, g2, a2 = line(gt, s.n); gb = widen(hp(grind(f2, g2, a2, 1.1, None, "h2"), 180) * dk, 9, .3)
    s.pat("gh", lambda i: ghost(i % 3), R(0, 64), "......o.o.....o.|..o....o.o....o'", 1); s.pat("scr", lambda i: chain(i % 4), R(0, 64), "................|....x.........o.", 1, -.5); s.pat("scr", lambda i: ratchet(i % 3), R(0, 64), "......x.........|..........x..o..", .9, .5); s.pat("scr", anvil(1), R(0, 64), "..........x.....|......x.........", .7, .3); s.pat("scr", press(), R(0, 64), "X...............|................", 1)
    for b in R(0, 64):  # riff follows the chord, so the stamping motif survives the harmony
        t3 = q3(ch[b]); row = [[(0, 2, 7), (3, 2, 8 if t3 == 3 else 9), (6, 2, 7), (8, 5, t3)], [(0, 2, 5), (3, 2, t3), (6, 7, 0)]][b % 2]; play(s, "ld", lead, [b], shift([row], ch[b]), 293.665)
    # The Works
    for b in R(0, 64):
        c = ch[b]; t3 = q3(c); up = [0, 2, t3, 7]
        for j, i in enumerate((0, 3, 6, 9, 12, 14)): s.hit("coil", bleep(587.33 * 2 ** ((c + up[j % 4] + 12 * (j > 3)) / 12), .2, 3.2, 3.01, .09), b, i, .9 if j % 4 == 0 else .65, .55 * (-1) ** j)
        if b % 2 == 0: [s.hit("str", bowed(c + v, s.bar / SR, 293.665, 2600, 5, .15, .3), b + k, 0, 1) for k, v in enumerate((0, 7) if b % 4 else (2, t3))]
        s.hit("wp", bleep(146.832 * 2 ** (c / 12), .2, 1.3, 2, .1), b, 0); [s.hit("wp", bleep(146.832 * 2 ** (c / 12), .2, 1.3, 2, .1), b, i, .6) for i in (3, 6, 8, 11, 14)]
    s.pat("wt", lambda i: spark(i % 5), R(0, 64), "....x.........o.|..........x.....", 1.2, -.5); s.pat("wt", glass(1174.66), R(0, 64), "................|......o.........", .7, .6)
    # The Sump
    for b in R(0, 64):
        c = ch[b]; t3 = q3(c); play(s, "met", lambda f, d: pipe(f, .7), [b], shift([[[(4, 2, 7), (10, 2, t3)], [(6, 2, 2)], [(2, 2, t3), (12, 2, 7)], [(6, 2, 0), (14, 2, 7)]][b % 4]], c), 293.665, 1, .3 * (-1) ** b)
        for k in (0, t3, 7, 14): s.hit("sea", bowed(c + k, s.bar / SR * 1.02, 146.832, 900, 4, .4, .6, "sea"), b, 0, .8)
    un = []
    for b in R(0, 64): un += s.notes([b], [[(0, 13, ch[b] + 12)]] if b % 2 == 0 else [[(0, 10, ch[b] + 12), (12, 4, ch[(b + 1) % 64] + 14, .8)]])
    f3, g3, a3 = line(un, s.n, .08); deep = grind(f3, g3, a3 * .3, .7, .5 + .3 * np.sin(TAU * np.arange(s.n) / (s.step * 16)), "h3", 900)
    # The last quarter: the Yard's tune over the lot.
    yard = lambda c: [[(0, 3, c + 7 - 12), (4, 2, c), (6, 2, c + 2), (8, 7, c + q3(c))], [(0, 3, c + 2), (4, 2, c), (6, 9, c + 7 - 12)]]
    for b in R(0, 64, 2): play(s, "th", lambda f, d: horn(f, d, 1.6), [b, b + 1], yard(ch[b]), 587.33, 1, -.1); play(s, "th", lead, [b, b + 1], yard(ch[b]), 293.665, .5, .15)
    for b in R(0, 64): [s.hit("arp", stab(([0, q3(ch[b]), 7, 12, 14, 12, 7, q3(ch[b])][i % 8] + ch[b],), .07, 587.33, 4200, "arph"), b, i, .6 + .4 * (i % 4 == 0), .5 * (-1) ** i) for i in range(16)]
    s.pat("fdr", lambda i: tom([78, 98, 117][i % 3]), R(0, 64), "x.....x.....x...|x..x..x..x..x.x.", .9); s.pat("fdr", crash(1.6), R(0, 64), "X...............|................", .6); s.pat("fdr", snare(1), on, "..x..x....x..x.x", .6); s.pat("fdr", snare(1), low, "oooooooooooooooo", .7)
    X = s.x
    return s, master(shape(s, {
        "core": lev(drums(X("dr")), -19) + lev(sb, -23) + lev(cb, -26) + lev(X("hat"), -29),
        "stacks": lev(gb, -21.5) + lev(drums(X("gh"), .3), -29) + lev(rev(X("scr"), PLATE, .25), -25.5) + lev(rev(X("ld"), PLATE, .25) + echo(X("ld"), s.step * 3 / SR, .4, 4, loop=True) * .6, -22.5),
        "works": lev(rev(X("coil"), HALL, .25) + echo(X("coil"), s.step * 3 / SR, .5, 6, 400, 4000, loop=True) * .8, -22) + lev(rev(X("str"), HALL, .5), -22) + lev(X("wp"), -24) + lev(rev(X("wt"), HALL, .4), -29),
        "sump": lev(rev(X("met"), TANK, .5) + echo(X("met"), s.step * 3 / SR, .55, 7, 300, 2600, loop=True) * .9, -22) + lev(deep, -22) + lev(rev(X("sea"), HALL, .6), -23.5),
        "final": lev(rev(X("th"), HALL, .35), -20.5) + lev(X("arp"), -27) + lev(drums(X("fdr"), .25), -24),
    }, [(0, -1), (16, 0), (31.9, .8), (32, -5.5), (36, -4.5), (39.9, 0), (40, .5), (63.9, 1.5)], [(15, 12), (31, 12), (39, 12)]), ("core", "stacks", "works", "sump"), -15.0)


def duel():
    """Tense duel loop. 150 beats a minute, D, 32 bars. Two voices stand left and right. Seven has the four-note theme on the left; the other one turns it upside down on the right."""
    s = Song(150, 32, 4, 36.7081, "duel"); rt = [0, 0, 0, 0, 1, 1, 0, 0, 0, 0, 0, 0, -4, -4, -5, -5] + [0, 0, -2, -2, -4, -4, 1, 1] + [0, 0, 3, 3, -4, -4, 1, 1]; hot = [*R(8, 22), *R(24, 32)]
    s.pat("dr", kick(0, 54), R(0, 32), "X..x............|X..x......x.....", 1); s.pat("dr", kick(0, 54), R(16, 24), "......x...x.....|..........x..x..", .8); s.pat("clk", lambda i: ratchet(i % 2, 2, .03), R(0, 32), "x...o...x...o...", 1, .2); s.pat("clk", rim(), R(0, 32), "......o.......o.|......o...o...o.", .8, -.3)
    nt = []
    for b in R(0, 32): nt += s.notes([b], shift([[(i, 1, 0, 1 if i in (0, 3, 8, 11) else .55) for i in range(16) if i not in (7, 15)]], rt[b]), .7)
    f, g, age = line(nt, s.n, .004); dk = s.duck(R(0, 32), "X..x............", .5, .1); sb = sub(f, g) * dk; gb = grind(f, g, age, .8, .55 + .45 * np.sin(TAU * np.arange(s.n) / (s.bar * 4)) ** 2, "du", 1900) * dk
    for a in R(0, 32, 2):
        c = rt[a]; s.hit("vs", power(c, .4), a, 0, 1, -.85); s.hit("vs", power(c, .12, 73.416, True), a, 3, .8, -.85); s.hit("vs", power(c + 1 if a % 8 == 6 else c, .4, 110.0), a + 1, 0, 1, .85); s.hit("vs", power(c, .12, 110.0, True), a + 1, 3, .8, .85)
        up = third(c); ask = [[(0, 3, c - 5), (3, 3, c), (6, 2, c + 2), (8, 6, c + up)]]; ans = [[(0, 3, c + 7 + up), (3, 3, c + 7), (6, 2, c + 5), (8, 6, c + (2 if c in (0, 1) else up))]]
        if 8 <= a < 16: play(s, "l", lead, [a], ask, 587.33, 1, -.6); play(s, "r", lead, [a + 1], ans, 293.665, 1, .6)
        elif 16 <= a < 24: play(s, "l", lead, [a], shift([S_CALL[0]], c), 293.665, 1, -.6); play(s, "r", lead, [a + 1], shift([[(0, 2, 12), (3, 2, 13), (6, 2, 12), (8, 5, 7)]], c), 293.665, 1, .6)
        elif a >= 24: [play(s, "l", lead, [a + k], [r], 587.33, 1, -.6) for k, r in enumerate((ask[0], [(0, 10, c + up)]))]; [play(s, "r", lead, [a + k], [r], 293.665, .9, .6) for k, r in enumerate(([(8, 2, c + 12), (11, 2, c + 13), (14, 2, c + 12)], ans[0]))]
    s.pat("br", lambda i: snare(i % 2), hot, "....X.......X...|....X..o.o..X..x", 1); s.pat("br", kick(1), hot, "X.x...x...X..x..", .9); s.pat("br", lambda i: hat(.022, i % 3), R(0, 32), "x.xxx.xxx.xxx.xx", .35, .1); s.pat("br", lambda i: tom([78, 104][i % 2]), R(4, 8), "x..x..x..x..x.xx", .8); s.pat("br", lambda i: tom([78, 104][i % 2]), [22, 23], "x..x..x..x..x.xx|x..x..x.x.x.xxxx", .8); s.pat("br", lambda i: snare(i % 3), [15, 23, 31], "..........oxxXxX", .8)
    for b in R(0, 32): [s.hit("trm", stab((rt[b], rt[b] + 7, rt[b] + 13), .06, 293.665, 2000, "dt"), b, i, .4 + .6 * (b % 4) / 3 * (i / 15) + .2, .4 * (-1) ** i) for i in range(16)]
    X = s.x
    return s, master(shape(s, {"l1": lev(drums(X("dr"), .2, 1.3), -21) + lev(rev(X("clk"), PLATE, .3), -27) + lev(sb, -22) + lev(gb, -23) + lev(rev(X("vs"), ROOM, .3), -24),
                      "l2": lev(drums(X("br")), -19) + lev(rev(X("l") + X("r"), PLATE, .3), -22.5) + lev(rev(X("trm"), HALL, .3), -26)}, [(0, -4), (7.9, -1), (8, 0), (15.9, .5), (16, -.5), (21.9, 0), (22, -4), (23.9, -1), (24, 1), (32, 1.5)], [(7, 12), (15, 12), (23, 14), (31, 10)]), ("l1", "l2"))
