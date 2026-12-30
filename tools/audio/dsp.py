"""Signal tools for Sootline's sound. NumPy and SciPy only, no samples.

Signals are float64 arrays, mono (n,) or stereo (2, n). Anything that loops is built on a circle: notes that run past
the end wrap to the start, reverb is a circular convolution, and filters warm up on the end of the loop.
"""
import subprocess, zlib
import numpy as np
from scipy import signal as sg
from scipy.fft import next_fast_len
from scipy.ndimage import minimum_filter1d, uniform_filter1d

SR = 44100
TAU = 2 * np.pi


def rs(name): return np.random.default_rng(zlib.crc32(name.encode()))
def db(x): return 10 ** (x / 20)
def n_(sec): return int(round(sec * SR))
def t_(n): return np.arange(n) / SR
def hz(semi, root=36.7081): return root * 2.0 ** (np.asarray(semi, float) / 12)  # root is D1
def st(x): return x if x.ndim == 2 else np.stack([x, x])
def mono(x): return x if x.ndim == 1 else x.mean(0)
def pan(x, p):
    """Constant power. p is -1 left to 1 right."""
    a = (p + 1) * np.pi / 4
    x = st(x)
    return np.stack([x[0] * np.cos(a), x[1] * np.sin(a)]) * 1.41421
def norm(x, peak=1.0): return x * (peak / max(1e-9, np.abs(x).max()))
def fit(x, n): return x[..., :n] if x.shape[-1] >= n else np.concatenate([x, np.zeros(x.shape[:-1] + (n - x.shape[-1],))], -1)
def fades(x, a=.002, b=.01):
    x = x.copy(); na, nb = max(1, n_(a)), max(1, n_(b))
    x[..., :na] *= np.linspace(0, 1, na); x[..., -nb:] *= np.linspace(1, 0, nb); return x


# ---------------------------------------------------------------- oscillators
def phase(f, n, ph=0.0):
    if np.ndim(f) == 0: return (np.arange(n) * (f / SR) + ph) % 1, np.full(n, f / SR)
    return (np.cumsum(f[:n]) / SR + ph) % 1, f[:n] / SR
def _blep(p, d):
    o = np.zeros_like(p); a = p < d; u = p[a] / d[a]; o[a] = u + u - u * u - 1
    b = p > 1 - d; u = (p[b] - 1) / d[b]; o[b] = u * u + u + u + 1; return o
def saw(f, n, ph=0.0): p, d = phase(f, n, ph); return 2 * p - 1 - _blep(p, d)
def pulse(f, n, w=.5, ph=0.0): return .5 * (saw(f, n, ph) - saw(f, n, ph + w)) * 1.4
def sine(f, n, ph=0.0): p, _ = phase(f, n, ph); return np.sin(TAU * p)
def tri(f, n, ph=0.0): p, _ = phase(f, n, ph); return 4 * np.abs(p - .5) - 1
def multi(f, n, cents, name="m", osc=saw):
    r = rs(name); return sum(osc(np.asarray(f) * 2 ** (c / 1200), n, r.random()) for c in cents) / np.sqrt(len(cents))
def white(n, name="w"): return rs(name).standard_normal(n) * .33
def shaped_noise(n, amp, name="s"):
    """Noise with amplitude spectrum amp(f). It is periodic in n, so it loops with no seam."""
    f = np.fft.rfftfreq(n, 1 / SR); r = rs(name)
    s = amp(np.maximum(f, 1)) * np.exp(1j * TAU * r.random(len(f))); s[0] = 0
    x = np.fft.irfft(s, n); return x / (x.std() + 1e-12) * .25
def band(lo, hi, slope=2.0): return lambda f: 1 / np.sqrt(1 + (lo / f) ** (2 * slope)) / np.sqrt(1 + (f / hi) ** (2 * slope))


# ---------------------------------------------------------------- envelopes
def perc(n, tau, a=.0015):
    t = t_(n); e = np.exp(-t / tau) * np.minimum(1, t / max(a, 1e-5)); k = min(n, 256); e[-k:] *= np.linspace(1, 0, k); return e
def adsr(n, a, d, s, r):
    """n includes the release."""
    nr = min(n_(r), n - 1); m = n - nr; t = t_(m)
    e = np.where(t < a, t / max(a, 1e-5), s + (1 - s) * np.exp(-(t - a) / max(d, 1e-4)))
    return np.concatenate([e, e[-1] * np.cos(np.linspace(0, np.pi / 2, nr)) ** 2])
def curve(pts, n):
    """Straight lines through (seconds, value)."""
    return np.interp(np.arange(n) / SR, [p[0] for p in pts], [p[1] for p in pts])


# ---------------------------------------------------------------- filters
def _sos(x, kind, f, o): return sg.sosfilt(sg.butter(o, np.clip(np.asarray(f) / (SR / 2), 1e-5, .98), kind, output="sos"), x, axis=-1)
def lp(x, f, o=2): return _sos(x, "low", f, o)
def hp(x, f, o=2): return _sos(x, "high", f, o)
def bp(x, lo, hi, o=2): return _sos(x, "band", [lo, hi], o)
def _rbj(mode, f, q, g=0.0):
    w = TAU * min(max(f, 10), SR * .46) / SR; c, s = np.cos(w), np.sin(w); al = s / (2 * q); A = 10 ** (g / 40)
    if mode == "lp": b = [(1 - c) / 2, 1 - c, (1 - c) / 2]; a = [1 + al, -2 * c, 1 - al]
    elif mode == "hp": b = [(1 + c) / 2, -1 - c, (1 + c) / 2]; a = [1 + al, -2 * c, 1 - al]
    elif mode == "bp": b = [al, 0, -al]; a = [1 + al, -2 * c, 1 - al]
    elif mode == "pk": b = [1 + al * A, -2 * c, 1 - al * A]; a = [1 + al / A, -2 * c, 1 - al / A]
    else:
        r = 2 * np.sqrt(A) * al; m = 1 if mode == "ls" else -1
        b = [A * ((A + 1) - m * (A - 1) * c + r), m * 2 * A * ((A - 1) - m * (A + 1) * c), A * ((A + 1) - m * (A - 1) * c - r)]
        a = [(A + 1) + m * (A - 1) * c + r, -m * 2 * ((A - 1) + m * (A + 1) * c), (A + 1) + m * (A - 1) * c - r]
    return np.array([b[0] / a[0], b[1] / a[0], b[2] / a[0]]), np.array([1, a[1] / a[0], a[2] / a[0]])
def eq(x, *bands):
    """bands: (mode, hz, q, gain dB)."""
    for m, f, q, g in bands: b, a = _rbj(m, f, q, g); x = sg.lfilter(b, a, x, axis=-1)
    return x
def reso(x, f, q): b, a = _rbj("bp", f, q); return sg.lfilter(b, a, x, axis=-1)
def tvf(x, fc, q=.8, mode="lp", block=64, passes=1):
    """Moving filter on a mono signal. fc is an array as long as x. q may be an array too."""
    n = len(x); fc = np.broadcast_to(fc, (n,)); q = np.broadcast_to(q, (n,))
    for _ in range(passes):
        y = np.empty(n); z = np.zeros(2)
        for i in range(0, n, block):
            b, a = _rbj(mode, float(fc[i]), float(q[i])); y[i:i + block], z = sg.lfilter(b, a, x[i:i + block], zi=z)
        x = y
    return x
def circ(fn, x, pre=1.5):
    """Runs fn on a loop with a warm-up taken from the loop's own end."""
    k = min(n_(pre), x.shape[-1]); return fn(np.concatenate([x[..., -k:], x], -1))[..., k:]


# ---------------------------------------------------------------- colour and dynamics
def drive(x, g, asym=0.0):
    """Soft clipping at twice the rate to keep fold-back noise down."""
    n = x.shape[-1]; u = sg.resample_poly(x, 2, 1, axis=-1)
    u = np.tanh(g * u + asym) - np.tanh(asym); return sg.resample_poly(u, 1, 2, axis=-1)[..., :n] / np.tanh(g)
def crush(x, bits=8, hold=1):
    q = 2 ** (bits - 1); y = np.round(x * q) / q
    return y[..., (np.arange(x.shape[-1]) // hold) * hold] if hold > 1 else y
def compress(x, thr=-18, ratio=4, att=.005, rel=.12, make=0.0):
    B = 32; n = x.shape[-1]; m = np.abs(x) if x.ndim == 1 else np.abs(x).max(0)
    k = -(-n // B); lv = np.pad(m, (0, k * B - n)).reshape(k, B).max(1); L = 20 * np.log10(lv + 1e-7)
    want = np.maximum(0, L - thr) * (1 - 1 / ratio); ca, cr = np.exp(-B / SR / att), np.exp(-B / SR / rel)
    g = 0.0; out = np.empty(k)
    for i, w in enumerate(want.tolist()): c = ca if w > g else cr; g = c * g + (1 - c) * w; out[i] = g
    return x * db(make - np.interp(np.arange(n), np.arange(k) * B, out))
def limit_gain(x, ceil=.89, look=.004, rel=.08):
    m = np.abs(x) if x.ndim == 1 else np.abs(x).max(0); w = n_(look)
    g = np.minimum(1, ceil / np.maximum(m, 1e-9)); g = minimum_filter1d(g, 2 * w + 1, mode="wrap")
    r = n_(rel); g = np.minimum(g, uniform_filter1d(minimum_filter1d(g, r, mode="wrap"), r, mode="wrap") * .5 + g * .5)
    return uniform_filter1d(g, w, mode="wrap")
def limit(x, ceil=.89): return x * limit_gain(x, ceil)


# ---------------------------------------------------------------- space
def ir(kind="room", dur=1.2, bright=6000, pre=.012, name=None):
    n = n_(dur + pre); t = t_(n); r = rs(name or kind); out = []
    for ch in range(2):
        x = r.standard_normal(n) * np.exp(-6.9 * t / dur)
        dark = lp(x, bright * .25); k = np.exp(-t * 3 / dur); x = lp(x, bright) * k + dark * (1 - k) * 1.6
        if kind in ("tank", "spring"):
            m = np.zeros(n)
            for f in r.uniform(140, 2600, 46): m += np.sin(TAU * (f * t + r.random())) * np.exp(-t * (2.2 + f / 900) / dur * 2.2) * r.uniform(.2, 1)
            x = x * .5 + m * .17
        if kind == "spring":
            c = sg.chirp(t % .055, 4200, .055, 300); x = x * .4 + c * np.exp(-5 * t / dur) * .4
        d = np.zeros(n); d[:len(x)] = x; e = n_(pre); y = np.zeros(n); y[e:] = d[:n - e]
        for _ in range(9): y[int(r.uniform(.002, .05) * SR)] += r.uniform(-1, 1) * 2.5
        out.append(hp(y, 130))
    y = np.stack(out); return y / np.sqrt((y ** 2).sum(-1).mean())
def conv(x, h, loop=False):
    """Stereo reverb return only. Circular when loop is set."""
    x = st(x); n = x.shape[-1]; m = n if loop else n + h.shape[-1]
    if h.shape[-1] > m: h = h[:, :m]
    N = m if loop else next_fast_len(m)
    return np.fft.irfft(np.fft.rfft(x, N) * np.fft.rfft(h, N), N)[:, :m]
def wet(x, h, amt, loop=False):
    if not loop: x = fades(x, .0004, min(.12, x.shape[-1] / SR * .3))
    y = conv(x, h, loop); return fit(st(x), y.shape[-1]) + y * amt
def echo(x, time, fb=.5, reps=7, lo=250, hi=3500, cross=True, loop=False):
    """Returns echoes only. Each repeat loses top and bottom."""
    x = st(x); d = n_(time)
    if not loop: x = fit(x, x.shape[-1] + d * reps)
    y = np.zeros_like(x); c = x
    for i in range(1, reps + 1):
        f = lambda s: hp(lp(s, hi, 1), lo, 1)
        c = (circ(f, c) if loop else f(c)) * fb
        if cross: c = c[::-1]
        y += np.roll(c, d * i, -1) if loop else np.concatenate([np.zeros((2, d * i)), c[:, :-d * i]], -1)
    return y
def widen(x, ms=11, amt=.35):
    x = st(x); m = x.mean(0); s = hp(np.roll(m, n_(ms / 1000)), 250) * amt; return np.stack([x[0] + s, x[1] - s])


# ---------------------------------------------------------------- bodies
def modal(freqs, taus, gains, n, name="mod", hit=.0006):
    t = t_(n); r = rs(name); y = np.zeros(n)
    for f, d, g in zip(freqs, taus, gains):
        if f < SR * .45: y += g * np.sin(TAU * f * t + r.random() * .5) * np.exp(-t / d)
    y *= np.minimum(1, t / hit); k = min(n, 400); y[-k:] *= np.linspace(1, 0, k); return y
def pluck(f, n, bright=.5, decay=.996, name="pl"):
    """Plucked string: a noise burst in a tuned delay loop."""
    P = SR / f - .5; k = int(P); fr = P - k; r = rs(name); b = np.zeros(n); m = min(n, int(P) + 1)
    b[:m] = lp(r.uniform(-1, 1, m + 64), 800 + 9000 * bright, 1)[64:]
    a = np.zeros(k + 3); a[0] = 1; g = decay * .5
    a[k] -= g * (1 - fr); a[k + 1] -= g; a[k + 2] -= g * fr
    y = sg.lfilter([1], a, b); q = min(n, 500); y[-q:] *= np.linspace(1, 0, q); return y / (np.abs(y).max() + 1e-9)


# ---------------------------------------------------------------- tape
class Tape:
    """A stereo loop. Everything added past the end wraps to the start."""
    def __init__(s, n): s.n = n; s.x = np.zeros((2, n))
    def add(s, sig, at, g=1.0, p=0.0):
        y = pan(sig, p) * g if sig.ndim == 1 else sig * g
        i = int(round(at)) % s.n; k = 0; L = y.shape[-1]
        while k < L: m = min(L - k, s.n - i); s.x[:, i:i + m] += y[:, k:k + m]; k += m; i = 0
        return s


# ---------------------------------------------------------------- measuring and files
def kweight(x):
    K, Q = np.tan(np.pi * 1681.974450955533 / SR), .7071752369554196; vh = db(3.999843853973347); vb = vh ** .4996667741545416
    a0 = 1 + K / Q + K * K
    y = sg.lfilter([(vh + vb * K / Q + K * K) / a0, 2 * (K * K - vh) / a0, (vh - vb * K / Q + K * K) / a0], [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0], x, axis=-1)
    K, Q = np.tan(np.pi * 38.13547087602444 / SR), .5003270373238773; a0 = 1 + K / Q + K * K
    return sg.lfilter([1, -2, 1], [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0], y, axis=-1)
def loud_blocks(x, win=.4, hop=.1):
    k = kweight(st(x)) ** 2; c = np.cumsum(np.pad(k.sum(0), (1, 0))); w, h = n_(win), n_(hop)
    if x.shape[-1] < w: return np.array([-0.691 + 10 * np.log10(c[-1] / x.shape[-1] + 1e-12)])
    i = np.arange(0, x.shape[-1] - w + 1, h); return -0.691 + 10 * np.log10((c[i + w] - c[i]) / w + 1e-12)
def lufs(x):
    """Integrated loudness, ITU-R BS.1770 gating. Mono counts as the same signal in both channels."""
    L = loud_blocks(x); L = L[L > -70]
    if not len(L): return -99.0
    e = lambda v: 10 * np.log10(np.mean(10 ** (v / 10))); g = e(L) - 10; return float(e(L[L > g]))
def peak_short(x): return float(loud_blocks(x, .4, .05).max())
def write(path, x, q=4.5, half=False):
    """WAV for .wav, Vorbis for .ogg. Sample counts survive both. half stores a loop with nothing above 5 kHz at half the rate; it is resampled on the circle, so it still has no seam."""
    import os
    os.makedirs(os.path.dirname(path), exist_ok=True); ch = 1 if x.ndim == 1 else 2
    x = sg.resample(x, x.shape[-1] // 2, axis=-1) if half else x; x = np.clip(x, -.999, .999); raw = (x if ch == 1 else x.T).astype("<f4").tobytes()
    codec = ["-c:a", "pcm_s16le"] if path.endswith(".wav") else ["-c:a", "libvorbis", "-q:a", str(q)]
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "f32le", "-ar", str(SR // 2 if half else SR), "-ac", str(ch), "-i", "-", "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact", *codec, path], input=raw, check=True)
def read(path):
    rate, ch = map(int, subprocess.run(["ffprobe", "-v", "error", "-show_entries", "stream=sample_rate,channels", "-of", "csv=p=0", path], capture_output=True, text=True).stdout.strip().split(",")[:2])
    raw = subprocess.run(["ffmpeg", "-loglevel", "error", "-i", path, "-f", "f32le", "-"], capture_output=True, check=True).stdout
    x = np.frombuffer(raw, "<f4").astype(float); x = x if ch == 1 else x.reshape(-1, 2).T; return x if rate == SR else sg.resample(x, x.shape[-1] * (SR // rate), axis=-1)
