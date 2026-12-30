"""Pictures and numbers for sound: log-frequency spectrograms with a loudness trace, and level by octave band."""
from PIL import Image, ImageDraw
from dsp import *

BANDS = [20, 60, 120, 250, 500, 1000, 2000, 4000, 8000, 16000]
_c = np.array([[8, 7, 16], [62, 20, 84], [150, 42, 82], [222, 90, 44], [252, 176, 60], [252, 252, 190]], float)
def bands(x):
    X = np.abs(np.fft.rfft(mono(x))) ** 2; f = np.fft.rfftfreq(x.shape[-1], 1 / SR); tot = X.sum()
    return [round(float(10 * np.log10(X[(f >= a) & (f < b)].sum() / tot + 1e-9)), 1) for a, b in zip(BANDS, BANDS[1:])]
def spectro(x, w=900, h=230, title="", bars=0, floor=-85):
    m = mono(x); N = 4096 if len(m) > SR * 6 else 1024; c = np.linspace(0, max(1, len(m) - 1), w).astype(int); p = np.pad(m, N // 2); win = np.hanning(N)
    P = np.stack([np.abs(np.fft.rfft(p[i:i + N] * win)) for i in c]) / (N / 4); fy = np.geomspace(18000, 25, h); k = fy * N / SR
    P = np.maximum(P, np.maximum(np.roll(P, 1, 0), 0) * (N == 4096)); lo = np.clip(k.astype(int), 0, N // 2 - 1); fr = k - lo; img = P[:, lo] * (1 - fr) + P[:, lo + 1] * fr
    d = np.clip((20 * np.log10(img + 1e-9) - floor) / -floor, 0, 1).T * 5; i = np.minimum(d.astype(int), 4); rgb = _c[i] + (_c[i + 1] - _c[i]) * (d - i)[..., None]
    im = Image.new("RGB", (w, h + 62), (18, 16, 14)); im.paste(Image.fromarray(rgb.astype("u1")), (0, 16)); D = ImageDraw.Draw(im); D.text((4, 2), title, fill=(230, 220, 200))
    for f in (50, 100, 1000, 10000): y = 16 + np.argmin(np.abs(fy - f)); D.text((2, y - 6), str(f), fill=(150, 200, 170))
    L = loud_blocks(x, .4 if len(m) > SR * 2 else .05, max(.01, len(m) / SR / w)); L = np.interp(np.linspace(0, len(L) - 1, w), np.arange(len(L)), L)
    y = lambda v: h + 60 - np.clip((v + 45) / 45, 0, 1) * 42
    for v in (-16, -30): D.line([(0, y(v)), (w, y(v))], fill=(70, 60, 50))
    D.line([(i, y(v)) for i, v in enumerate(L)], fill=(255, 190, 90))
    for b in range(1, bars): D.line([(b * w // bars, 16), (b * w // bars, 22)], fill=(255, 255, 255))
    return im
def sheet_of(items, path, cols=1, w=900, h=230):
    ims = [spectro(x, w, h, t, b) for t, x, b in items]; H = ims[0].height + 4; rows = -(-len(ims) // cols)
    S = Image.new("RGB", (cols * (w + 4), rows * H), (0, 0, 0))
    for i, im in enumerate(ims): S.paste(im, (i % cols * (w + 4), i // cols * H))
    S.save(path)
