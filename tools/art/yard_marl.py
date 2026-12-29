"""Marl of Yard 9: a welding mask, a knotted scarf and a mug that has seen things. Same studio as the pilots. Run: /opt/tools/bvenv/bin/python -I tools/art/yard_marl.py [--samples n] [--size n]"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import craft_portraits as cp
from craft_portraits import *

def marl(m):
    f = Dome((0, .04, .02), .33, .37, .36, 2.1, jaw=.08).build(m, SKIN)                                           # scarf over the hair
    for e, r in ((34, .024), (44, .020)): f.band(m, TRIM, [(a, e + 6*math.cos(math.radians(a))) for a in range(-180, 181, 18)], r=r)
    k, n = f(0, 62, .02); torus(m, k, .055, .030, TRIM, axis=n, n=16, k=6); [plate(m, [(-.03, 0), (.03, 0), (.055, .17), (-.02, .20)], k, unit(A(s, .25, 0)), unit(A(s*.9, .55, .3)), .025, TRIM) for s in (-1, 1)]
    g = Dome((0, -.02, -.05), .37, .43, .40, 5.0, jaw=.10)                                                        # the mask: a flat steel shell, hinged at the temples
    P(m, g, -74, 74, -50, 34, PAINT, th=.055, bolts=(6, 4), na=22, nb=12, r=.015); P(m, g, -46, 46, 0, 26, STEEL, th=.085, bolts=(4, 2), na=16, r=.016); P(m, g, -37, 37, 5, 21, BLACK, th=.092, bolts=None, na=14); P(m, g, -34, 34, 7, 19, G_VISOR, th=.098, bolts=None, na=14)
    P(m, g, 20, 46, -34, -14, PRIMER, th=.066, bolts=(2, 2)); P(m, g, -30, -6, -42, -24, STEEL, th=.066, bolts=(2, 2)); [P(m, g, -16+i*8, -11+i*8, -20, -9, BLACK, th=.062, bolts=None, na=2, nb=2) for i in range(4)]
    for s in (-1, 1): p, nn = f(s*94, 12, .02); lathe(m, [(0, -.03), (.085, -.03), (.09, .02), (.05, .055), (0, .06)], p, [STEEL, BRIGHT, STEEL, BRIGHT, BRIGHT], n=18, R=np.stack([unit(np.cross((0, 1, 0), nn)), np.cross(nn, unit(np.cross((0, 1, 0), nn))), nn], 1))
    torso(m, w=.74, lapel=TRIM); collar(m, .33, y=-.44, slot=CLOTH, n=7, fat=.10, tilt=10)

cp.BUST["marl"] = (marl, "c08a3e", "5b4a35", "8c3b2a"); cp.PIL["marl"] = ("6d7a6a", "d9cfbb", "ffb45e")
if __name__ == "__main__":
    a = sys.argv[1:]; opt = lambda k, d: int(a[a.index(k)+1]) if k in a else d
    render("marl", opt("--samples", 160), opt("--size", 512))
