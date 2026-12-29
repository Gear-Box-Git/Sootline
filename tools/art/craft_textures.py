"""Tileable masks for the craft paint shader, plus the stencil number sheet. Run: /opt/tools/bvenv/bin/python -I tools/art/craft_textures.py

craft_masks.png   R chip threshold (flat histogram: value < x covers x of the surface), G fine rust, B grime and runs, A scratches along U
craft_normal.png  dents, pits and hammer marks
craft_numbers.png 4 x 2 signed distance cells: 07 44 19 31 / 88 12 60 03
"""
import os
import numpy as np
from PIL import Image
from scipy import ndimage as nd
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "game", "assets", "textures", "craft"); os.makedirs(OUT, exist_ok=True)
N = 1024; rng = np.random.default_rng(909)

def noise(fx, fy, seed):
    """Tileable gradient noise with fx x fy cells."""
    r = np.random.default_rng(seed); a = r.random((fy, fx))*2*np.pi; gx, gy = np.cos(a), np.sin(a)
    y, x = np.mgrid[0:N, 0:N]/N; x = x*fx; y = y*fy; xi, yi = x.astype(int), y.astype(int); xf, yf = x-xi, y-yi
    f = lambda t: t*t*t*(t*(t*6-15)+10); u, v = f(xf), f(yf)
    def g(ix, iy, dx, dy): ix, iy = ix % fx, iy % fy; return gx[iy, ix]*dx + gy[iy, ix]*dy
    return (g(xi, yi, xf, yf)*(1-u)+g(xi+1, yi, xf-1, yf)*u)*(1-v) + (g(xi, yi+1, xf, yf-1)*(1-u)+g(xi+1, yi+1, xf-1, yf-1)*u)*v
def fbm(fx, fy, o, seed, gain=.5): return sum(noise(fx*2**i, fy*2**i, seed+i)*gain**i for i in range(o))
def warp(im, dx, dy): y, x = np.mgrid[0:N, 0:N].astype(float); return nd.map_coordinates(im, [y+dy, x+dx], order=1, mode="wrap")
def flat(im): o = np.empty(N*N); o[np.argsort(im.ravel(), kind="stable")] = np.linspace(0, 1, N*N); return o.reshape(N, N)
def spread(im): im = im-im.min(); return im/im.max()

big = fbm(3, 3, 3, 1); mid = fbm(9, 9, 5, 20, .62); w1, w2 = fbm(12, 12, 4, 40)*46, fbm(12, 12, 4, 60)*46
islands = warp(mid, w1, w2); flakes = np.abs(warp(fbm(26, 26, 3, 80), w2*.6, w1*.6))
chip = flat(big*.75 + islands*1.1 + flakes*.55)
rust = flat(warp(fbm(24, 24, 5, 100, .7), w1*.3, w2*.3))
runs = nd.gaussian_filter1d(rng.random((N, N))**7, 38, axis=0, mode="wrap"); runs = nd.gaussian_filter1d(runs, 1.4, axis=1, mode="wrap")
grime = flat(spread(fbm(4, 4, 5, 140))*.9 + spread(runs)*.75)
scr = np.zeros((N, N))
for i in range(520):
    l = int(rng.integers(60, 700)); y0, x0 = rng.integers(0, N, 2); s = rng.normal(0, .06); t = np.arange(l); amp = rng.random()**2*(1-np.abs(t/l*2-1)**4)*(.55+.45*np.sign(np.sin(t*rng.random()*.3)))
    yy = (y0+t*s+rng.normal(0, .5)).astype(int) % N; xx = (x0+t) % N; scr[yy, xx] = np.maximum(scr[yy, xx], amp)
    if rng.random() < .3: scr[(yy+1) % N, xx] = np.maximum(scr[(yy+1) % N, xx], amp*.7)
band = flat(nd.gaussian_filter(rng.random((N, N)), (1.3, 60), mode="wrap"))**3
A = np.clip(scr*.75 + band*.55, 0, 1)
Image.fromarray((np.stack([chip, rust, grime, A], -1)*255).astype(np.uint8), "RGBA").save(os.path.join(OUT, "craft_masks.png"), optimize=True)

h = nd.gaussian_filter(fbm(6, 6, 2, 200), 6, mode="wrap")*1.6 + fbm(60, 60, 3, 220)*.10 - np.clip(.16-chip, 0, .16)*1.4 - scr*.05
gy, gx = np.gradient(np.pad(h, 1, mode="wrap")); gx, gy = gx[1:-1, 1:-1], gy[1:-1, 1:-1]; k = 11.
n = np.stack([-gx*k, gy*k, np.ones_like(gx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
Image.fromarray(((n*.5+.5)*255).astype(np.uint8)).resize((512, 512), Image.LANCZOS).save(os.path.join(OUT, "craft_normal.png"), optimize=True)

# our own stencil figures: chamfered blocks with bridges, drawn as polygons on a 10 x 16 grid
from PIL import ImageDraw
S = 24
def octo(d, x0, y0, x1, y1, c, v): d.polygon([(x0+c, y0), (x1-c, y0), (x1, y0+c), (x1, y1-c), (x1-c, y1), (x0+c, y1), (x0, y1-c), (x0, y0+c)], fill=v)
def digit(k):
    im = Image.new("L", (10*S, 16*S)); d = ImageDraw.Draw(im); R = lambda x0, y0, x1, y1, v: d.rectangle([x0*S, y0*S, x1*S, y1*S], fill=v); O = lambda x0, y0, x1, y1, c, v: octo(d, x0*S, y0*S, x1*S, y1*S, c*S, v); P = lambda q, v: d.polygon([(x*S, y*S) for x, y in q], fill=v)
    t = 3.1; cut = .42
    if k in "0689": O(0, 0, 10, 16, 2.2, 255); O(t, t, 10-t, 16-t, .6, 0)
    if k == "0": R(5-cut, 0, 5+cut, 16, 0)
    if k == "8": R(t-.1, 6.6, 10-t+.1, 9.4, 255); O(t, 2.7, 10-t, 6.8, .6, 0); O(t, 9.2, 10-t, 13.3, .6, 0); R(5-cut, 0, 5+cut, 16, 0)
    if k == "6": R(t, 6.4, 10-t, 9.2, 255); R(10-t-.05, t+1.2, 10, 6.4, 0); O(t, 9.2, 10-t, 13.2, .6, 0); R(5-cut, 0, 5+cut, 6.0, 0); R(5-cut, 12.6, 5+cut, 16, 0); P([(10, 6.4), (10, 8.4), (8, 6.4)], 0)
    if k == "9": R(t, 6.8, 10-t, 9.6, 255); R(0, 9.6, t+.05, 14.8-t, 0); O(t, 2.8, 10-t, 6.8, .6, 0); R(5-cut, 0, 5+cut, 3.4, 0); R(5-cut, 10, 5+cut, 16, 0); P([(0, 9.6), (0, 7.6), (2, 9.6)], 0)
    if k == "1": P([(4, 0), (7, 0), (7, 16), (3.7, 16), (3.7, 4.4), (1.2, 5.6), (1.2, 2.4)], 255); R(1, 7.7, 9, 7.7+2*cut, 0)
    if k == "2": O(0, 0, 10, 10, 2.2, 255); O(t, t, 10-t, 8, .5, 0); R(0, 5.2, 10-t, 16, 0); P([(6.9, 5.2), (10, 5.2), (10, 7.6), (4.0, 13), (0, 13), (0, 12.2)], 255); R(0, 13, 10, 16, 255); R(5-cut, 0, 5+cut, 3.4, 0); R(3.4, 12.4, 3.4+2*cut, 16, 0)
    if k == "3": O(0, 0, 10, 16, 2.2, 255); R(0, 5, t+.4, 11, 0); O(-2, t, 10-t, 6.6, .6, 0); O(-2, 9.4, 10-t, 16-t, .6, 0); R(0, 0, t, 0, 0); O(0, 0, 9, 3.1, 1.6, 255); O(0, 12.9, 9, 16, 1.6, 255); R(0, 3.1, t, 4.8, 255); R(0, 11.2, t, 12.9, 255); R(5-cut, 0, 5+cut, 16, 0)
    if k == "4": P([(3.6, 0), (6.4, 0), (3.2, 8.8), (10, 8.8), (10, 11.8), (0, 11.8), (0, 9)], 255); R(5.6, 4.6, 8.7, 16, 255); R(4.75, 4, 5.6, 16, 0); 
    if k == "7": P([(0, 0), (10, 0), (10, 3.4), (5.6, 16), (2.2, 16), (6.4, 3.2), (0, 3.2)], 255); R(3.2, 0, 3.2+2*cut, 3.4, 0)
    return np.array(im) > 127
W, H = 256, 128; sheet = np.zeros((H*2, W*4), np.uint8)
for i, num in enumerate(["07", "44", "19", "31", "88", "12", "60", "03"]):
    cell = np.zeros((H*4, W*4), bool); g = [digit(c) for c in num]; w = sum(x.shape[1] for x in g)+int(1.5*S); x = (W*4-w)//2; y = (H*4-16*S)//2
    for q in g: cell[y:y+q.shape[0], x:x+q.shape[1]] |= q; x += q.shape[1]+int(1.5*S)
    d = nd.distance_transform_edt(cell)-nd.distance_transform_edt(~cell); d = np.clip(d/48+.5, 0, 1).reshape(H, 4, W, 4).mean((1, 3)); r, c = divmod(i, 4); sheet[r*H:(r+1)*H, c*W:(c+1)*W] = (d*255).astype(np.uint8)
Image.fromarray(sheet).save(os.path.join(OUT, "craft_numbers.png"), optimize=True); print("textures written to", os.path.normpath(OUT))
