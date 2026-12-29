"""Effects. Each entry returns a mono or stereo signal; build.py levels it. Loops are periodic by construction."""
from inst import *

ROOM, YARD, TANK, HALL = ir("room", .5, 7000), ir("room", 1.3, 4200, .02, "yard"), ir("tank", 2.2, 3000, .015), ir("hall", 2.2, 3600, .03)
def mix(n, *parts):
    y = np.zeros(n)
    for x, at, g in parts: a = n_(at); m = min(len(x), n - a); y[a:a + m] += x[:m] * g
    return y
def dist(n, name, tau, lo, hi): return bp(white(n, name), lo, hi) * perc(n, tau)
def swell(n, up): t = t_(n); return np.minimum(1, t / up)
def boom(n, f0, f1, tau, g=2.2): t = t_(n); return drive(np.sin(TAU * np.cumsum(f1 + (f0 - f1) * np.exp(-t / (tau * .3))) / SR) * np.exp(-t / tau), g)
def debris(n, name, rate, tau, lo=900, hi=6000):
    """Bits of metal landing."""
    r = rs(name); y = np.zeros(n)
    for _ in range(rate):
        a = int(min(n - 1, r.exponential(tau) * SR)); m = min(n - a, n_(.12)); y[a:a + m] += modal(r.uniform(lo, hi, 4), r.uniform(.008, .05, 4), r.uniform(.2, 1, 4), m, name + str(_)) * np.exp(-a / SR / tau) * r.uniform(.2, 1)
    return y
def bubbles(n, name, count, tau, lo=350, hi=2600):
    """Water: hundreds of tiny rising chirps."""
    r = rs(name); y = np.zeros(n)
    for _ in range(count):
        a = int(min(n - 60, r.exponential(tau) * SR)); d = r.uniform(.008, .05); m = min(n - a, n_(d * 5)); t = t_(m); f = np.exp(r.uniform(np.log(lo), np.log(hi))); y[a:a + m] += np.sin(TAU * (f * t + f * 1.4 * t * t)) * np.exp(-t / d) * r.uniform(.1, 1)
    return y
def loop_n(T): return int(round(T * SR))
def lfo(n, cycles, ph=0): return np.sin(TAU * (cycles * np.arange(n) / n + ph))

E = {}
def fx(name, lufs_, variants=1, loop=False, tone=False):
    """lufs_ is loudness: loudest 0.4 s for one-shots, average for loops. tone marks sounds the game tunes to the music's key."""
    def deco(f): E[name] = (f, lufs_, variants, loop, tone); return f
    return deco

# ---------------------------------------------------------------- craft
@fx("turbo_on", -14)
def _(v):
    n = n_(1.1); t = t_(n); roar = tvf(white(n, "to"), 300 + 3800 * (1 - np.exp(-t / .09)) * np.exp(-t / .7), 1.1) * np.minimum(1, t / .03) * np.exp(-t / .4)
    return drive(boom(n, 190, 42, .16) * .9 + roar * 2.4 + sine(180 + 900 * (1 - np.exp(-t / .12)), n) * np.exp(-t / .22) * .25, 1.6)
@fx("turbo_loop", -21, loop=True)
def _(v):
    n = loop_n(2); x = shaped_noise(n, lambda f: band(70, 900, 1)(f) + .35 * band(2200, 5200, 2)(f), "tl"); return drive(x * (1 + .3 * lfo(n, 58) + .22 * lfo(n, 94, .2)) * 1.5 + .2 * lfo(n, 124), 1.8)
@fx("turbo_off", -20)
def _(v):
    n = n_(.7); t = t_(n); x = tvf(white(n, "tf"), 2600 * np.exp(-t / .12) + 200, 1) * np.exp(-t / .16) * 2; return x + mix(n, *((dist(n_(.08), f"p{i}", .018, 150, 1400), .12 + .09 * i, 1.6 - .25 * i) for i in range(5)))
@fx("airbrake_on", -24, 2)
def _(v): n = n_(.32); return mix(n, (modal([410, 890, 1730], [.02, .015, .01], [1, .7, .5], n_(.12), f"ab{v}"), 0, .6), (hiss(.3), .012, .8))
@fx("airbrake", -25, loop=True)
def _(v): n = loop_n(1.5); return shaped_noise(n, band(500, 2400, 1.5), "ab") * (1 + .5 * lfo(n, 47) + .3 * lfo(n, 71)) + .5 * shaped_noise(n, band(3200, 4100, 5), "ab2")
@fx("wind", -26, loop=True)
def _(v): n = loop_n(4); return np.stack([shaped_noise(n, band(180, 850, 1.1), f"w{c}") * (1 + .25 * lfo(n, 3, c * .4) + .15 * lfo(n, 7, c * .3)) + .25 * shaped_noise(n, band(1700, 3600, 2), f"wh{c}") for c in (0, 1)])
@fx("scrape", -17, loop=True)
def _(v):
    n = loop_n(2); r = rs("scr"); s = shaped_noise(n, band(900, 7000, 1), "sc"); gr = np.interp(np.arange(n) % n, np.linspace(0, n, 221), np.append(g := r.random(220) ** 2, g[0])); y = s * (.35 + 1.4 * gr)
    for f in (423, 987, 1611, 2342, 3580): y += .5 * circ(lambda z: reso(z, f, 24), s) * (1 + .5 * lfo(n, 31, f / 999))
    return drive(y * 1.5, 1.6)
@fx("wall", -15, 3)
def _(v):
    n = n_(.55); k = [1, .84, 1.19][v]; return drive(boom(n, 150, 62 * k, .07) * .8 + modal(np.array([211, 387, 655, 1130, 1920, 3110]) * k, [.09, .08, .06, .05, .04, .03], [.8, .8, .7, .6, .5, .4], n, f"wl{v}") * .5 + dist(n, f"wn{v}", .05, 800, 9000) * 1.6 + debris(n, f"wd{v}", 7, .1) * .3, 1.7)
@fx("wall_big", -12, 2)
def _(v):
    n = n_(1.2); k = [1, .88][v]; x = boom(n, 170, 44 * k, .16)
    return wet(drive(x + fit(sheet(v), n) * .7 + modal(np.array([148, 262, 431, 778, 1290]) * k, [.25, .2, .15, .1, .07], [1, .9, .7, .5, .3], n, f"wb{v}") * .6 + debris(n, f"wbd{v}", 22, .25) * .4, 1.8), ROOM, .25)
@fx("bump", -17, 3)
def _(v): n = n_(.42); k = [1, 1.15, .87][v]; return drive(boom(n, 130, 58 * k, .06) + modal(np.array([240, 512, 870, 1490]) * k, [.05, .045, .035, .02], [1, .7, .5, .3], n, f"bp{v}") * .7 + dist(n, f"bn{v}", .02, 500, 5000), 1.6)
@fx("slam", -14)
def _(v): n = n_(.8); t = t_(n); return drive(boom(n, 240, 48, .13) * 1.1 + tvf(white(n, "sl"), 5200 * np.exp(-t / .1) + 260, 1.4) * np.exp(-t / .14) * 2.4 + mix(n, (hiss(.4), .1, .4), (ratchet(1), 0, .3)), 1.7)
@fx("slam_hit", -11, 2)
def _(v): n = n_(1.1); k = [1, .9][v]; return wet(drive(boom(n, 210, 41 * k, .2) * 1.2 + modal(np.array([173, 296, 505, 830, 1370, 2210]) * k, [.3, .24, .18, .12, .08, .05], [1, .9, .8, .6, .4, .3], n, f"sh{v}") * .7 + dist(n, f"shn{v}", .06, 400, 8000) * 2 + debris(n, f"shd{v}", 14, .2) * .3, 2), ROOM, .3)
# ---------------------------------------------------------------- rockets
# A rocket drops off the rail with a clank, coughs, then burns up to speed. The loop takes over as this fades.
@fx("slug_fire", -14, 2)
def _(v):
    n = n_(1.05); t = t_(n); u = np.clip((t - .1) / .5, 0, 1); k = [1, .92][v]; burn = np.clip((t - .09) / .03, 0, 1) * np.exp(-np.maximum(t - .45, 0) / .16)
    return drive(mix(n, (modal(np.array([310, 742, 1490, 2380]) * k, [.05, .04, .03, .02], [1, .8, .6, .4], n_(.3), f"rail{v}"), 0, .7), (boom(n_(.5), 260, 55, .07), .09, 1.1)) + tvf(white(n, f"sf{v}"), 700 + 3600 * u ** 1.5, 1.2) * burn * (.7 + .5 * u) * 1.7 + saw((90 + 150 * u) * k, n) * burn * .22, 1.7)
@fx("slug_loop", -20, loop=True)
def _(v): n = loop_n(1); return shaped_noise(n, band(700, 3200, 2), "sll") * (1 + .4 * lfo(n, 83)) + .15 * saw(166.0, n)
@fx("hound_fire", -15, 2)
def _(v):
    n = n_(1.2); t = t_(n); u = np.clip((t - .12) / .65, 0, 1); f = (300 + 720 * u) * [1, .94][v] * (1 + .05 * np.sin(TAU * 23 * t)); burn = np.clip((t - .1) / .04, 0, 1) * np.exp(-np.maximum(t - .6, 0) / .2)
    return drive(mix(n, (modal([420, 990, 1880], [.04, .03, .02], [1, .7, .5], n_(.3), f"hrail{v}"), 0, .6), (boom(n_(.4), 170, 60, .07), .1, .8)) + tvf(white(n, f"hf{v}"), 700 + 3200 * u, 1.6) * burn * 1.5 + pulse(f, n, .3) * burn * (.25 + .2 * u), 1.5)
@fx("hound_loop", -19, loop=True)
def _(v):
    n = loop_n(1); u = np.arange(n) / n; f = 620 * (1 + .16 * lfo(n, 9)); f = cyc(f); return drive(pulse(f, n, .3) * .5 * (1 + .5 * lfo(n, 18)) + shaped_noise(n, band(900, 4200, 1.5), "hll") * 1.2, 1.5)
@fx("explode", -10, 3)
def _(v):
    n = n_(1.9); t = t_(n); k = [1, .86, 1.12][v]; x = boom(n, 150, 34 * k, .32, 3) * 1.2 + tvf(white(n, f"ex{v}"), 5200 * np.exp(-t / .16) + 190, .9) * np.exp(-t / .38) * 3.4 + hp(white(n, f"exc{v}"), 1800) * np.exp(-t / .012) * 3
    return wet(drive(x + debris(n, f"exd{v}", 34, .4) * .35, 2.1), YARD, .3)
@fx("explode_far", -18, 2)
def _(v): n = n_(2.0); t = t_(n); x = tvf(white(n, f"ef{v}"), 700 * np.exp(-t / .3) + 110, .8) * swell(n, .02) * np.exp(-t / .5) * 3 + boom(n, 80, 32, .4) * .7; return lp(wet(x, HALL, .5), 1500)
@fx("incoming", -12)
def _(v):
    """A second and a half to go: two hard barks and a short climb. Built round 2 kHz, above the engines and between the hats and the riff."""
    n = n_(.62); bark = lambda f, d: drive(bleep(f, d, 2.6, 1.5, d * .8) + .5 * pulse(f, n_(d + .05), .25), 2); t = t_(n_(.34)); up = drive(np.sin(TAU * np.cumsum(1480 + 1100 * (t / .34) ** 1.5) / SR + 1.5 * np.sin(TAU * 740 * t)), 1.6) * np.minimum(1, t / .01) * np.minimum(1, (.34 - t) / .05)
    return mix(n, (bark(1480, .09), 0, 1), (bark(1480, .09), .13, 1), (up, .27, .85), (rim(), 0, .4))
# ---------------------------------------------------------------- shield
@fx("shield_up", -19)
def _(v): n = n_(.5); t = t_(n); return sum(sine(f * (1 - .5 * np.exp(-t / .05)), n) * np.exp(-t / d) for f, d in ((392, .2), (588, .16), (1176, .1))) * swell(n, .015) * .4 + bp(white(n, "su"), 1800, 6000) * np.exp(-((t - .06) / .035) ** 2)
@fx("shield_loop", -28, loop=True)
def _(v): n = loop_n(2); return sum(g * np.sin(TAU * f * t_(n)) * (1 + .3 * lfo(n, c)) for f, g, c in ((196, 1, 3), (294, .7, 5), (589, .35, 7), (1177.5, .12, 11))) * .4 + shaped_noise(n, band(2500, 6000, 2), "shl") * .1
@fx("shield_block", -13, 2)
def _(v): n = n_(.9); t = t_(n); return drive(modal(np.array([294, 441, 742, 1108]) * [1, .94][v], [.22, .2, .12, .08], [1, .9, .5, .4], n, f"sb{v}") * .7 + boom(n, 140, 50, .12) * .9 + dist(n, f"sbn{v}", .09, 300, 3500) * 2, 1.6)
@fx("reflect", -10, tone=True)
def _(v):
    """Perfect reflect. Breath in, then a huge clean bell on an open fifth that nothing else in the game uses."""
    n = n_(2.4); t = t_(n); d = .07; a = n_(d); s = np.zeros(n); u = t[:a] / d; s[:a] = hp(white(a, "rf"), 1500) * u ** 3 * 1.6
    m = n - a; tt = t_(m); bell = sum(g * np.sin(TAU * f * tt + 1.1 * np.exp(-tt / .3) * np.sin(TAU * f * 2.0 * tt)) * np.exp(-tt / k) for f, g, k in ((587.33, 1, .9), (880, .9, .8), (1174.66, .8, .7), (1760, .5, .5), (2349.3, .4, .35), (3520, .22, .25)))
    b = bell * .5 + boom(m, 330, 73.4, .3) * .9 + hp(white(m, "rf2"), 3500) * np.exp(-tt / .05) * 1.2 + sine(587 + 2300 * (1 - np.exp(-tt / .25)), m) * np.exp(-tt / .16) * .3; s[a:] = b; return wet(widen(s, 9, .3), HALL, .35)
@fx("shield_empty", -19)
def _(v): n = n_(.75); t = t_(n); return sum(sine(f * np.exp(-t * 1.6), n) * np.exp(-t / .2) for f in (392, 554)) * .4 * (.6 + .4 * np.sign(np.sin(TAU * 19 * t))) + mix(n, (spark(1), .05, .6), (spark(3), .2, .5), (spark(0), .36, .35))
# ---------------------------------------------------------------- warnings: Slug is a low flat double knock, Hound a high yelp that bends up
@fx("warn_slug", -17)
def _(v): n = n_(.13); e = np.where(t_(n) < .045, 1, np.where((t_(n) > .065) & (t_(n) < .11), .9, 0)); e = uniform_filter1d(e, 90); return lp(pulse(311.0, n, .5) + .5 * pulse(622.0, n, .5), 3600) * e
@fx("warn_hound", -17)
def _(v): n = n_(.11); t = t_(n); f = 880 + 1100 * (t / .11) ** 1.5; return (np.sin(TAU * np.cumsum(f) / SR) + .45 * np.sin(TAU * np.cumsum(f * 2) / SR) + .2 * np.sin(TAU * np.cumsum(f * 3) / SR)) * adsr(n, .003, 9, 1, .03)
@fx("lock", -22)
def _(v): n = n_(.24); return mix(n, (bleep(1244.5, .06, .8), 0, .6), (bleep(1661.2, .12, .8), .075, .8))
# ---------------------------------------------------------------- pads and tank
@fx("pad_slug", -18)
def _(v): n = n_(.42); return mix(n, (ratchet(0, 3, .03), 0, .6), (modal([233, 466, 1020, 1840], [.12, .09, .05, .03], [1, .7, .5, .3], n_(.35), "ps"), .07, 1), (boom(n_(.2), 160, 80, .05), .07, .5))
@fx("pad_hound", -18)
def _(v): n = n_(.45); return mix(n, (ratchet(1, 3, .03), 0, .6), (bleep(740, .09, 1.5, 1.5), .06, .6), (bleep(1110, .2, 1.5, 1.5), .15, .8))
@fx("pad_turbo", -17)
def _(v): n = n_(.6); t = t_(n); return tvf(white(n, "pt"), 500 * (12 ** np.minimum(1, t / .25)), 2, "bp") * 3 * np.exp(-((t - .17) / .12) ** 2) + sum(sine(f * (1 + .5 * np.minimum(1, t / .25)), n) for f in (220, 330)) * np.exp(-((t - .2) / .14) ** 2) * .4 + mix(n, (anvil(1.3, .1)[:n], .22, .3))
# ---------------------------------------------------------------- storm
@fx("strike_warn", -17)
def _(v): n = n_(1.15); t = t_(n); u = t / 1.15; g = rs("swc").random(n) < (.0006 + .012 * u ** 2); return sine(180 * 6 ** u, n) * u ** 1.5 * .35 * (.6 + .4 * np.sin(TAU * (12 + 30 * u) * t)) + hp(sg.lfilter([1], [1, -.7], g * rs("sw2").uniform(-1, 1, n)), 2000) * 1.2 + sine(3520 * 1.5 ** u, n) * u ** 3 * .12
@fx("strike", -9)
def _(v):
    n = n_(2.6); t = t_(n); r = rs("stk"); crack = np.zeros(n)
    for a in np.sort(r.exponential(.045, 16)): i = n_(a); m = min(n - i, n_(.05)); crack[i:i + m] += white(m, f"sk{a:.4f}") * np.exp(-t_(m) / r.uniform(.003, .015)) * 5
    roll = tvf(white(n, "sr"), 2600 * np.exp(-t / .25) + 130, .8) * np.exp(-t / .7) * (1 + .5 * lp(white(n, "srm"), 9) * 30) * 2.4; zap = saw(110 + 900 * np.exp(-t / .04), n) * np.exp(-t / .12) * .8; return wet(widen(drive(crack + roll + boom(n, 120, 33, .5) + zap, 1.9), 13, .35), HALL, .35)
@fx("thunder", -21, 3)
def _(v): n = n_(3.8); t = t_(n); r = rs(f"th{v}"); e = sum(np.exp(-((t - a) / b) ** 2) * g for a, b, g in zip(r.uniform(.1, 2.4, 8), r.uniform(.08, .5, 8), r.uniform(.3, 1, 8))); x = tvf(white(n, f"thn{v}"), 150 + 420 * np.exp(-t / .9), .7) * e * np.exp(-t / 2) * 4; return fades(np.stack([x, np.roll(x, 700)]), .05, .8)
@fx("tick", -20)
def _(v): n = n_(.14); return mix(n, (rim(), 0, .5), (bleep(880, .1, 2.2, 1.41), 0, .8), (spark(2)[:n_(.1)], 0, .5))
@fx("pass_zap", -13)
def _(v): n = n_(.8); t = t_(n); f = 200 + 2600 * np.exp(-((t - .1) / .09) ** 2); return drive(saw(f, n) * np.exp(-t / .16) * (.5 + .5 * np.sign(np.sin(TAU * 61 * t))) + hp(white(n, "pz"), 1500) * np.exp(-t / .05) * 2 + boom(n, 160, 55, .1) * .8 + mix(n, *((spark(i), .12 + .09 * i, 1 - .15 * i) for i in range(5))), 1.6)
@fx("ground", -14)
def _(v): n = n_(1.0); t = t_(n); f = 700 * np.exp(-t / .16) + 50; return drive(saw(f, n) * np.exp(-t / .22) * (.6 + .4 * np.sin(TAU * 50 * t)) + dist(n, "gr", .12, 200, 4000) * 1.8 + boom(n, 130, 40, .22) + mix(n, *((spark(i), .05 + .13 * i, .8) for i in range(5))), 1.6)
@fx("burst", -10)
def _(v): n = n_(2.0); t = t_(n); s = E["explode"][0](1)[0][:n]; s = fit(s, n); return wet(widen(drive(s * .8 + saw(1600 * np.exp(-t / .1) + 70, n) * np.exp(-t / .25) * 1.2 + hp(white(n, "bu"), 2500) * np.exp(-t / .4) * (rs("bug").random(n) < .06) * 6 + sine(110.0, n) * np.exp(-t / .5) * .6, 1.8), 10, .3), HALL, .25)
# ---------------------------------------------------------------- water and air
@fx("water_wall", -13)
def _(v): n = n_(1.8); t = t_(n); return drive(boom(n, 120, 36, .3) + tvf(white(n, "ww"), 500 + 3200 * np.exp(-((t - .22) / .25) ** 2), .8) * swell(n, .12) * np.exp(-t / .55) * 3 + bubbles(n, "wwb", 260, .5) * .14, 1.5)
@fx("water_hit", -11)
def _(v): n = n_(1.5); t = t_(n); return drive(boom(n, 180, 42, .2) * 1.2 + tvf(white(n, "wh"), 6000 * np.exp(-t / .15) + 350, .8) * np.exp(-t / .35) * 3 + bubbles(n, "whb", 220, .35) * .16 + modal([190, 340, 610], [.15, .12, .08], [1, .7, .4], n, "whm") * .4, 1.8)
@fx("splash", -17, 3)
def _(v): n = n_(1.0); t = t_(n); return tvf(white(n, f"sp{v}"), 4200 * np.exp(-t / .2) + 500, .8) * swell(n, .008) * np.exp(-t / .22) * 2.4 + bubbles(n, f"spb{v}", 150, .25) * .16 + boom(n, 110, 50, .07) * .5
@fx("launch", -21)
def _(v): n = n_(.7); t = t_(n); return tvf(white(n, "la"), 400 + 2200 * t / .7, 1.4, "bp") * np.exp(-((t - .2) / .2) ** 2) * 4 + sine(90 + 90 * t, n) * np.exp(-t / .2) * .4
@fx("land", -15, 2)
def _(v): n = n_(.7); k = [1, .9][v]; return drive(boom(n, 140, 45 * k, .13) * 1.2 + modal(np.array([160, 288, 470, 905]) * k, [.1, .08, .06, .04], [1, .7, .5, .3], n, f"ld{v}") * .5 + dist(n, f"ldn{v}", .05, 300, 4500) + mix(n, (hiss(.35), .05, .35)), 1.7)
@fx("land_water", -12, 2)
def _(v): n = n_(1.4); t = t_(n); k = [1, .9][v]; return drive(boom(n, 150, 38 * k, .24) * 1.3 + tvf(white(n, f"lw{v}"), 5200 * np.exp(-t / .18) + 350, .8) * np.exp(-t / .3) * 2.6 + bubbles(n, f"lwb{v}", 200, .3) * .15, 1.7)
@fx("slam_down", -11, tone=True)
def _(v):
    """The floor comes back: a drop of a fifth into the bottom, with the hull ringing. Tuned, because the music lands with it."""
    n = n_(1.5); t = t_(n); x = drive(np.sin(TAU * np.cumsum(36.708 + 110 * np.exp(-t / .05)) / SR) * np.exp(-t / .42), 2.4) + np.sin(TAU * 73.416 * t) * np.exp(-t / .3) * .4
    return drive(x + modal([146.8, 220, 440, 587.3], [.3, .22, .12, .08], [.6, .4, .2, .12], n, "sd") * .6 + dist(n, "sdn", .05, 250, 4500) * 1.3, 1.7)
@fx("wake", -24, loop=True)
def _(v): n = loop_n(3); r = rs("wk"); c = np.interp(np.arange(n), np.linspace(0, n, 61), np.append(g := r.random(60), g[0])); return shaped_noise(n, band(350, 3000, 1), "wk") * (.5 + c) + shaped_noise(n, band(60, 220, 2), "wk2") * (1 + .4 * lfo(n, 13)) * .8
# ---------------------------------------------------------------- race
@fx("wreck", -10)
def _(v): n = n_(2.8); t = t_(n); s = fit(E["explode"][0](1)[0], n); w = saw(260 * np.exp(-t / .8) + 25, n) * np.exp(-t / .7); return wet(widen(drive(s + lp(w, 1400) * .8 + fit(sheet(1), n) * .6 + debris(n, "wrd", 60, .8) * .5, 1.8), 12, .3), YARD, .25)
@fx("rejoin", -18, tone=True)
def _(v): n = n_(1.0); t = t_(n); return tvf(white(n, "rj"), 300 * 14 ** np.minimum(1, t / .5), 2, "bp") * np.exp(-((t - .4) / .25) ** 2) * 3 + mix(n, (pipe(293.66, .2), .3, .5), (pipe(440, .3), .42, .6))
@fx("lap", -17, tone=True)
def _(v): n = n_(.9); return wet(mix(n, (pipe(587.33, .25), 0, .8), (pipe(880, .35), .1, .9), (rim(), 0, .4)), ROOM, .25)
@fx("final_lap", -12, tone=True)
def _(v):
    """Seven's four notes, shouted. The last lap's music takes them up from here."""
    n = n_(2.4); tune = ((220, 0, .16), (293.66, .2, .16), (329.63, .4, .16), (349.23, .6, 1.1)); y = [(horn(f * k, d + .05, 1.8, .01, f"fl{k}"), a, g) for f, a, d in tune for k, g in ((1, .5), (2, .45))]
    return wet(mix(n, (press(), 0, .8), (kick(2), .6, .9), (snare(1), .2, .4), (snare(1), .4, .5), (anvil(1, .5), .6, .4), (horn(440, 1.1, 1.6, .01), .6, .35), *y), HALL, .3)
@fx("count", -15, tone=True)
def _(v): n = n_(.5); return drive(mix(n, (press()[:n], 0, .7), (horn(293.66, .2, 1.2, .006), 0, .8)), 1.3)
@fx("go", -11, tone=True)
def _(v): n = n_(1.5); return wet(drive(mix(n, (press(), 0, .9), (crash(1.4)[0], 0, .5), *((horn(f, .75, 1.8, .006), 0, .55) for f in (587.33, 880, 293.66)), (kick(2), 0, 1)), 1.4), YARD, .25)
@fx("finish", -11, tone=True)
def _(v):
    """The yard horn: two big reeds, a little out of tune, and the city answering."""
    n = n_(2.6); x = sum(horn(f, 1.7, 1.5, .05, f"fh{f}") * g for f, g in ((146.83, 1), (185.6, .8), (220.7, .9), (293.0, .5), (147.6, .7))); return wet(drive(mix(n, (x, 0, .45), (press(), 0, .8), (crash(2.2)[0], 0, .4)), 1.5), HALL, .5)
@fx("finish_far", -21, tone=True)
def _(v): return lp(wet(fit(horn(220, .9, .8, .05), n_(1.6)) + fit(horn(293.66, .9, .8, .05), n_(1.6)), HALL, .8), 1800)
@fx("overtake", -20, tone=True)
def _(v): n = n_(.5); t = t_(n); return tvf(white(n, "ov"), 600 + 3400 * t / .4, 2.5, "bp") * np.exp(-((t - .13) / .08) ** 2) * 3 + mix(n, (bleep(440, .08, 1, 1), .06, .5), (bleep(659.26, .2, 1, 1), .13, .7))
@fx("overtaken", -23, tone=True)
def _(v): n = n_(.5); t = t_(n); return tvf(white(n, "ot"), 3600 * np.exp(-t / .16) + 400, 2.5, "bp") * np.exp(-((t - .1) / .08) ** 2) * 3 + mix(n, (bleep(440, .08, 1, 1), .06, .5), (bleep(329.63, .2, 1, 1), .13, .7))
@fx("gate_ok", -21, tone=True)
def _(v): n = n_(.8); return wet(modal([880, 880 * 2.4, 880 * 4.1], [.28, .14, .07], [1, .5, .25], n, "gk"), ROOM, .2)
@fx("gate_miss", -17)
def _(v): n = n_(.75); return drive(mix(n, (lp(pulse(110, n_(.22), .4), 1800) * adsr(n_(.22), .004, 9, 1, .05), 0, .8), (lp(pulse(98, n_(.4), .4), 1500) * adsr(n_(.4), .004, 9, 1, .15), .2, .9), (bubbles(n, "gm", 60, .2), 0, .2)), 1.4)
@fx("out", -14, tone=True)
def _(v): n = n_(1.8); t = t_(n); return wet(drive(mix(n, (press(), 0, 1)) + lp(saw(146.83 * np.exp(-t * .9), n) + saw(155.56 * np.exp(-t * .95), n), 1300) * np.exp(-t / .5) * .5, 1.5), HALL, .4)
# ---------------------------------------------------------------- menus: switches, tins and tools from the bench
@fx("ui_move", -27, 2)
def _(v): n = n_(.06); return modal(np.array([1320, 2410, 3900]) * [1, 1.06][v], [.009, .007, .004], [1, .6, .3], n, f"um{v}")
@fx("ui_confirm", -21)
def _(v): n = n_(.32); return mix(n, (rim(), 0, .7), (pipe(293.66, .08), .012, .6), (pipe(440, .12), .06, .6))
@fx("ui_back", -23)
def _(v): n = n_(.26); return mix(n, (rim(), 0, .6), (pipe(293.66, .06), .01, .5), (pipe(220, .1), .055, .6))
@fx("ui_error", -20)
def _(v): n = n_(.3); e = np.where((t_(n) % .13) < .08, 1, 0) * (t_(n) < .24); return lp(pulse(116.5, n, .45), 1500) * uniform_filter1d(e.astype(float), 150)
@fx("ui_buy", -19)
def _(v): n = n_(.8); return mix(n, (chain(1, 12, .3), 0, .6), (ratchet(0, 5, .022), .18, .7), (anvil(2.0, .25), .34, .6), (rim(), .34, .5))
@fx("ui_fit", -16)
def _(v): n = n_(1.1); return wet(mix(n, (ratchet(2, 9, .038), 0, .8), (ratchet(1, 6, .034), .42, .8), (press()[:n_(.6)], .66, .7), (anvil(.8, .2), .67, .5)), ROOM, .3)
@fx("ui_weld", -20)
def _(v): n = n_(1.5); t = t_(n); g = rs("we").random(n) < .02; c = (sg.lfilter([1], [1, -.8], g * rs("we2").uniform(-1, 1, n))); buzz = saw(100.0, n) * .3 * (.6 + .4 * np.sign(lp(white(n, "wez"), 25))); return fades(eq(hp(c, 900) * 1.6 + bp(white(n, "wen"), 2500, 9000) * .6 + hp(buzz, 200), ("pk", 3400, .7, -5)) * (.75 + .25 * np.sin(TAU * 3 * t)), .01, .15)
@fx("ui_scrap", -17)
def _(v): n = n_(1.3); return wet(mix(n, (sheet(0), 0, .8), (sheet(2), .13, .6)) + debris(n, "scp", 40, .3) * .7, ROOM, .3)
@fx("ui_give", -20, tone=True)
def _(v): n = n_(1.3); return wet(mix(n, (epiano(349.23, .4, .7), 0, .6), (epiano(440, .4, .7), .12, .6), (epiano(523.25, .8, .7), .24, .7)), HALL, .3)
@fx("pause", -22)
def _(v): n = n_(.4); t = t_(n); return mix(n, (rim(), 0, .7)) + sine(220 * np.exp(-t * 4), n) * np.exp(-t / .12) * .5
# ---------------------------------------------------------------- radio furniture
@fx("squelch_off", -23, 2)
def _(v): n = n_(.2); e = np.where(t_(n) < .13, 1, .0); return bp(white(n, f"qo{v}"), 600, 3400) * uniform_filter1d(e, 160) + mix(n, (modal([1100, 1900], [.004, .003], [1, .6], n_(.05), "qo"), .13, 1.2))
# ---------------------------------------------------------------- places, stereo
def bed(n, *parts): return np.stack([sum(g * shaped_noise(n, sp, f"{nm}{c}") * (1 + d * lfo(n, cy, c * .37)) for nm, sp, g, d, cy in parts) for c in (0, 1)])
@fx("rain", -27, loop=True)
def _(v):
    n = loop_n(8); T = Tape(n); r = rs("rn")
    for i in range(1500): m = n_(.02); T.add(np.sin(TAU * r.uniform(1800, 7500) * t_(m)) * np.exp(-t_(m) / r.uniform(.0015, .005)), r.integers(n), r.uniform(.02, .22), r.uniform(-1, 1))
    return T.x + bed(n, ("ra", band(1200, 9000, 1), .7, .1, 3), ("rb", band(250, 900, 1), .3, .15, 5))
@fx("amb_city", -29, loop=True)
def _(v):
    n = loop_n(16); T = Tape(n); r = rs("ac"); y = bed(n, ("ca", band(40, 170, 1), 1.3, .3, 3), ("cb", band(250, 700, 1.2), .35, .4, 5), ("cc", band(1500, 4000, 2), .05, .5, 7))
    for i in range(7): T.add(wet(lp([press(), anvil(.6, .6), sheet(1), chain(2, 12, .6)][i % 4], 1700), HALL, .9), r.integers(n), r.uniform(.12, .3), r.uniform(-.8, .8))
    T.add(lp(wet(horn(98, 2.4, .5, .4), HALL, 1), 500), n * .55, .28, -.5); return y + T.x + np.stack([np.sin(TAU * 60 * t_(n))] * 2) * .06
@fx("amb_storm", -28, loop=True)
def _(v):
    n = loop_n(16); T = Tape(n); y = bed(n, ("sa", band(120, 600, 1), 1, .5, 3), ("sb", band(700, 1500, 3), .35, .7, 5), ("sc", band(1700, 2300, 6), .1, .8, 7))
    for i, a in enumerate((.12, .58)): T.add(E["thunder"][0](i), n * a, .6)
    for i in range(14): T.add(spark(i % 5), rs("as").integers(n) * (i + 1) % n, .25, (-1) ** i * .6)
    return y + T.x + np.stack([sum(np.sin(TAU * 50 * k * t_(n)) * .05 / k for k in (1, 2, 4))] * 2)
@fx("amb_sea", -28, loop=True)
def _(v):
    n = loop_n(16); r = rs("se"); y = bed(n, ("ea", band(60, 400, 1), 1.1, .6, 3), ("eb", band(500, 2500, 1), .5, .8, 4), ("ec", band(900, 1400, 4), .1, .8, 7)); T = Tape(n)
    for i in range(5): T.add(wet(lp(pipe([98, 123.5, 82.4][i % 3], 1.2), 900), TANK, 1), r.integers(n), r.uniform(.08, .2), r.uniform(-.8, .8))
    for i in range(5): T.add(bubbles(n_(1.2), f"sea{i}", 60, .4), r.integers(n), .08, r.uniform(-1, 1))
    return y + T.x
@fx("amb_yard", -31, loop=True)
def _(v):
    n = loop_n(16); r = rs("ay"); T = Tape(n); y = bed(n, ("ya", band(50, 200, 1), .8, .2, 3), ("yb", band(1500, 7000, 1), .22, .15, 4))
    for i in range(12): m = n_(.12); f = r.uniform(900, 1700); T.add(wet(np.sin(TAU * (f * t_(m) + 3000 * t_(m) ** 2)) * np.exp(-t_(m) / .02), HALL, .5), r.integers(n), .2, r.uniform(-.8, .8))
    T.add(wet(lp(ratchet(0, 8, .06), 3000), HALL, .6), n * .3, .12, .6); T.add(wet(lp(anvil(.7, .4), 2500), HALL, .7), n * .77, .12, -.6); return y + T.x

# ---------------------------------------------------------------- engines, one voice per craft
# f0 at top speed; harmonics of the low tone; rasp; blade tones; beat between the two mismatched turbines; character.
CRAFT = {
    "seven": dict(f=62, h=[1, .8, .55, .5, .3, .25, .15], rasp=1.9, blade=(1984, 2790), beat=3, am=(31, .35), noise=1.0, air=.5),   # rough, honest, a big fan and a small one beating
    "vex": dict(f=78, h=[.7, .5, .9, .35, .8, .3, .6, .2, .4], rasp=1.3, blade=(3120, 4680, 6240), beat=1, am=(78, .15), noise=.55, air=.35),  # tight, bright, hard edge
    "doc": dict(f=48, h=[1, .15, .6, .08, .3, .05, .12], rasp=.8, blade=(1344, 2016), beat=1, am=(8, .12), noise=.6, air=.7),  # hollow and even
    "hob": dict(f=70, h=[.9, .7, .3, .5, .2, .3], rasp=1.2, blade=(2380, 2520), beat=9, am=(13, .55), noise=.7, air=.4),  # flutters
    "silas": dict(f=66, h=[1, 0, .9, .2, .8, .7, 0, .3, .5], rasp=1.5, blade=(1980, 2475, 2970), beat=2, am=(66, .2), noise=.6, air=.3),  # sings a chord
    "latch": dict(f=58, h=[1, .95, .9, .8, .75, .65, .6, .5, .45, .4], rasp=4.0, blade=(1740, 3074), beat=5, am=(29, .6), noise=1.6, air=.8),  # ripping
    "quill": dict(f=55, h=[.5, 1, .1, .9, .1, .5, .05, .5], rasp=.9, blade=(3520, 3575, 7040), beat=4, am=(110, .5), noise=.25, air=.25),  # electric
    "nan": dict(f=44, h=[1, .85, .6, .35, .25, .12], rasp=1.7, blade=(1100, 1320), beat=2, am=(11, .8), noise=.9, air=.9),  # wet slow chug
}
def engine(pid, layer):
    c = CRAFT[pid]; n = loop_n(2); t = t_(n); a, d = c["am"]; amp = 1 + d * np.sin(TAU * a * t) + .5 * d * np.sin(TAU * (a * 1.5) * t + 1); w = c["beat"] / 2
    if layer == "low":
        x = sum(g * (np.sin(TAU * c["f"] * k * t + k) + .6 * np.sin(TAU * (c["f"] * k + w * k) * t)) for k, g in enumerate(c["h"], 1)) * .35
        x = drive(x * amp + shaped_noise(n, band(60, 380, 1), pid + "l") * c["noise"] * amp, c["rasp"]); return circ(lambda z: lp(z, 1100), x)
    if layer == "mid":
        x = sum(g * np.sin(TAU * c["f"] * (k + 4) * t + 1.4 * np.sin(TAU * c["f"] * t + k) + .5 * np.sin(TAU * w * t)) for k, g in enumerate(c["h"], 1)) * .3
        x += shaped_noise(n, band(350, 2300, 1), pid + "m") * (.3 + 1.2 * c["noise"]) * (1 + .5 * d * np.sin(TAU * a * 2 * t)); return drive(circ(lambda z: hp(z, 160), x) * (1 + .3 * d * np.sin(TAU * a * t)), .8 + c["rasp"] * .6)
    x = sum((np.sin(TAU * f * t + .5 * np.sin(TAU * c["beat"] * t)) + .5 * np.sin(TAU * (f + c["beat"]) * t)) * g for f, g in zip(c["blade"], (1, .6, .35))) * .3
    return x * (1 + .4 * d * np.sin(TAU * a * t)) + shaped_noise(n, band(3500, 9500, 1.5), pid + "h") * c["air"]
