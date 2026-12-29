"""Marl of Yard 9: a welding mask, a spotted scarf and a chalk pencil. Same studio as the pilots. Run: /opt/tools/bvenv/bin/python -I tools/art/yard_marl.py [--samples n] [--size n]"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import craft_portraits as cp
from craft_portraits import *

def marl(m):
    f = Dome((0, .05, .0), .325, .365, .36, 2.2, jaw=.10).build(m, STEEL)                                        # helmet under it all
    w = Dome((0, .11, .02), .350, .345, .385, 2.1); w.build(m, ACCENT, lo=8, d=.0)                               # head scarf, rolled at the brow and knotted on top
    for e, r in ((13, .040), (24, .030)): w.band(m, ACCENT, [(a, e + 5*math.cos(math.radians(a))) for a in range(-180, 181, 18)], r=r)
    for a, e in ((-52, 42), (-30, 56), (-8, 44), (16, 58), (34, 42), (56, 54), (-62, 62), (64, 34)): p, n = w(a, e, .0); lathe(m, [(0, -.01), (.022, -.01), (.020, .006), (0, .008)], p, BONE, n=12, R=np.stack([unit(np.cross((0, 1, 0), n)), np.cross(n, unit(np.cross((0, 1, 0), n))), n], 1))
    k = A(.05, .475, -.10); torus(m, k, .040, .034, ACCENT, axis=(.2, .3, -1), n=16, k=8)
    for s, h in ((-1, .17), (1, .20)): plate(m, [(-.022, 0), (.022, 0), (.070, h*.75), (.030, h), (-.060, h*.88)], k+A(s*.02, .01, 0), unit(A(.75, -s*.65, 0)), unit(A(s*.75, .62, .1)), .030, ACCENT, b=.008)
    g = Dome((0, .02, -.045), .345, .37, .375, 3.4, jaw=.16)                                                     # welding mask on hinges, short enough to breathe under
    P(m, g, -66, 66, -23, 27, PAINT, th=.045, bolts=(6, 3), na=22, nb=10, r=.014); P(m, g, -53, 53, -5, 20, STEEL, th=.066, bolts=(6, 2), na=18, r=.013); P(m, g, -47, 47, -1, 16, BLACK, th=.072, bolts=None, na=16); P(m, g, -44, 44, 1, 14, G_VISOR, th=.079, bolts=None, na=16)
    P(m, g, 26, 48, -20, -9, BONE, th=.056, bolts=(2, 2)); P(m, g, -58, -40, -21, -9, PRIMER, th=.056, bolts=(2, 2)); f.band(m, TRIM, [(sx*96, 14) for sx in (1,)]+[(150, 20), (180, 22), (-150, 20), (-96, 14)], r=.016)
    ears(m, f, STEEL, r=.105, s=1.25, az=90, el=8); respirator(m, -.235, -.325, 1.0, cans=(1, 1), can=PAINT)
    p, n = f(-84, 27, .05); tube(m, [p+A(0, -.05, .10), p+A(.02, .09, -.24)], .013, HAZARD, n=6, curve=0)          # chalk pencil behind the ear
    H = torso(m, w=.68, lapel=TRIM, straps=TRIM); collar(m, .31, y=-.42, slot=CLOTH, n=8, fat=.09, tilt=10); P(m, H, -30, 34, 14, 50, SKIN, th=.035, bolts=(4, 2), na=10, nb=6); hose(m, (.0, -.31, -.50), (-.20, -.70, -.34), r=.028, bow=(-.08, -.05, -.14))

cp.BUST["marl"] = (marl, "b7a27a", "4a4234", "6b4a2e"); cp.PIL["marl"] = ("6d7a6a", "c9b48a", "ffb45e")
if __name__ == "__main__":
    a = sys.argv[1:]; opt = lambda k, d: int(a[a.index(k)+1]) if k in a else d
    render("marl", opt("--samples", 160), opt("--size", 512))
