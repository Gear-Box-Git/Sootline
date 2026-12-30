"""Masked pilot busts, modelled with the craft kit and rendered in Cycles. Run: /opt/tools/bvenv/bin/python -I tools/art/craft_portraits.py [pilotId ...] [--samples n] [--size n]"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from craft_kit import *
OUT = os.path.join(HERE, "..", "..", "game", "assets", "textures", "portraits"); os.makedirs(OUT, exist_ok=True)
CLOTH, SKIN = 18, 19   # extra slots: jacket cloth, second cloth

class Dome:
    """Superellipsoid shell addressed by azimuth (0 = front, + = our right) and elevation in degrees."""
    def __init__(self, at, rx, ry, rz, p=2.4, jaw=0.): self.c, self.r, self.p, self.jaw = A(*at), A(rx, ry, rz), p, jaw
    def __call__(self, az, el, d=0.):
        def pt(az, el):
            a, e = math.radians(az), math.radians(el); v = A(-math.sin(a)*math.cos(e), math.sin(e), -math.cos(a)*math.cos(e)); k = (np.abs(v/self.r)**self.p).sum()**(-1/self.p); q = v*k; q[0] *= 1 + self.jaw*min(q[1]/self.r[1], 0); return self.c + q
        p = pt(az, el); n = np.cross(pt(az+.5, el)-pt(az-.5, el), pt(az, min(el+.5, 89.9))-pt(az, el-.5)); n = unit(n); n = n if n @ (p-self.c) > 0 else -n; return p + n*d, n
    def build(self, m, slot, lo=-55, hi=90, n=48, k=24, d=0., wear=0.):
        els = np.linspace(lo, hi-.01, k); V = [self(360*j/n, e, d)[0] for e in els for j in range(n)]; F = [(i*n+j, i*n+(j+1) % n, (i+1)*n+(j+1) % n, (i+1)*n+j) for i in range(k-1) for j in range(n)] + [tuple(range(n))[::-1]]; m.add(V, F, slot, wear, smooth=60); return self
    def band(self, m, slot, pts, r=.012, n=8): tube(m, [self(a, e, r*.5)[0] for a, e in pts], r, slot, n=n, curve=5)

def P(m, f, a0, a1, e0, e1, slot, th=.02, bolts=(2, 2), na=8, nb=3, r=.012): patch(m, f, a0, a1, e0, e1, slot, th=th, bolts=bolts, na=na, nb=nb, e=.010, r=r)

def visor(m, f, w=58, e0=-3, e1=16, frame=STEEL, sides=True):
    P(m, f, -w-9, w+9, e0-6, e1+6, frame, th=.035, bolts=(7, 2), na=18); P(m, f, -w-3, w+3, e0-2, e1+2, BLACK, th=.042, bolts=None, na=16); P(m, f, -w, w, e0, e1, G_VISOR, th=.050, bolts=None, na=16)

def respirator(m, y, z, s=1., cans=(1, 1), slot=STEEL, can=RUBBER, snout=.15, drop=0.):
    """Snout, grille and filter canisters on either side."""
    c = A(0, y, z); lathe(m, [(0, -.20*s), (.085*s, -.20*s), (.10*s, -.18*s), (.115*s, -.10*s), (.17*s, -.03*s), (.20*s, .08), (0, .08)], c, [slot, BRIGHT, slot, slot, RUBBER, RUBBER, slot], n=28, wear=[0, .7, .6, .2, 0, 0, 0])
    for i in range(5): box(m, c+A((i-2)*.030*s, 0, -.205*s), (.011, .11*s, .02), BLACK, b=.003)
    for sx, on in zip((-1, 1), cans):
        if not on: q = c+A(sx*.17*s, -.01, -.03); lathe(m, [(0, -.03), (.05, -.03), (.06, 0), (0, .02)], q, BRIGHT, n=14, R=RY(-sx*50)); continue
        R = RY(-sx*42) @ RX(14); q = c + A(sx*.215*s, -.035*s-drop, -.10*s); lathe(m, [(0, -.12*s), (.07*s, -.12*s), (.088*s, -.105*s), (.088*s, -.06*s), (.080*s, -.052*s), (.088*s, -.044*s), (.088*s, .03*s), (.06*s, .05*s), (.05*s, .13*s), (0, .13*s)], q, [can, BRIGHT, can, can, BLACK, can, can, slot, slot, slot], n=24, R=R, wear=[0, .7, .3, .5, 0, .5, .4, 0, 0, 0])
        for k in range(3): torus(m, q + R @ A(0, 0, -.121*s), .016*s+k*.020*s, .005, BLACK, axis=R @ A(0, 0, 1), n=16, k=5)

def collar(m, r=.30, y=-.40, slot=CLOTH, n=9, fat=.085, tilt=8, gap=True):
    for lay, (rr, yy, ff) in enumerate(((r*1.12, y-.07, fat*1.15), (r, y+.045, fat))):
        for i in range(n):
            a0 = TAU*i/n+.04+lay*.3; q = [A(rr*math.sin(a), yy + math.cos(a)*-math.sin(math.radians(tilt))*-rr*.5, -rr*.95*math.cos(a)) for a in np.linspace(a0, a0+TAU/n-.06, 6)]; tube(m, q, lambda t: ff*(.72+.28*math.sin(math.pi*min(max(t, .0), 1))**.5), slot, n=12, curve=3)

def torso(m, slot=CLOTH, w=.70, y=-.50, lapel=SKIN, straps=STEEL):
    H = Dome((0, y-.62, .06), w, .64, .38, p=3.3); H.build(m, slot, lo=-30, hi=90, n=56, k=22); [H.band(m, straps, [(sx*62, 10), (sx*46, 35), (sx*36, 58)], r=.028) for sx in (-1, 1)]; P(m, H, -14, 16, 8, 38, lapel, th=.03, na=5); return H

def hose(m, a, c, r=.032, slot=RUBBER, bow=(0, -.1, -.1)):
    a, c = A(*a), A(*c); P_ = catmull([a, a*.7+c*.3+A(*bow)*.8, a*.3+c*.7+A(*bow), c], 10); tube(m, P_, r, slot, n=10, curve=0)
    for i in range(1, len(P_)-1, 1): d = unit(P_[i+1]-P_[i-1]); torus(m, P_[i], r*1.02, r*.24, slot, axis=d, n=12, k=5)

def ears(m, f, slot, r=.10, s=1., az=92, el=0, detail=BRIGHT):
    for sx in (-1, 1): p, n = f(sx*az, el); R = np.stack([unit(np.cross((0, 1, 0), n)), np.cross(n, unit(np.cross((0, 1, 0), n))), n], 1); lathe(m, [(0, -.04), (r, -.04), (r*1.05, .02), (r*.9, .055*s), (r*.55, .06*s), (r*.5, .085*s), (0, .085*s)], p, [slot, slot, slot, STEEL, detail, detail, detail], n=24, R=R, wear=[0, .4, .8, .3, .6, .5, 0]); [bolt(m, p + R @ A(r*.75*math.cos(a), r*.75*math.sin(a), .057*s), n, .011) for a in np.arange(5)*TAU/5]

def seven(m):
    f = Dome((0, .05, 0), .335, .375, .37, 2.3, jaw=.12).build(m, PAINT); visor(m, f, 56, 0, 17); P(m, f, -9, 9, 30, 84, TRIM, th=.012, bolts=None, nb=8); P(m, f, 24, 50, 36, 58, PRIMER); P(m, f, -52, -30, -34, -16, STEEL); ears(m, f, STEEL); f.band(m, STEEL, [(a, 27) for a in range(-180, 181, 20)], r=.013)
    respirator(m, -.17, -.33, 1.0, cans=(1, 0)); hose(m, (.17, -.19, -.36), (.40, -.52, -.10), bow=(.10, -.10, -.12)); torso(m); collar(m); tube(m, [(-.30, .22, .18), (-.32, .34, .20), (-.36, .74, .26)], lambda t: .012-.007*t, STEEL, n=6, curve=3)

def vex(m):
    f = Dome((0, .05, 0), .33, .36, .37, 2.8, jaw=.05).build(m, PAINT); visor(m, f, 60, -1, 15, frame=PAINT); V = []  # peaked brim, crest
    n = 15; [V.extend([f(a, 27, .0)[0], f(a, 27, .0)[0]+A(-math.sin(math.radians(a))*.17, -.035, -math.cos(math.radians(a))*.21), f(a, 27)[0]+A(-math.sin(math.radians(a))*.17, -.065, -math.cos(math.radians(a))*.21), f(a, 23, 0)[0]]) for a in np.linspace(-78, 78, n)]; m.add(V, [(i*4+j, i*4+(j+1) % 4, i*4+4+(j+1) % 4, i*4+4+j) for i in range(n-1) for j in range(4)] + [(0, 1, 2, 3), tuple(range((n-1)*4, n*4))[::-1]], PAINT, .4, smooth=40)
    P(m, f, -60, 60, 31, 37, TRIM, th=.016, bolts=(6, 1), nb=1); plate(m, [(-.24, 0), (.26, 0), (.30, .10), (.05, .17), (-.20, .09)], (0, .385, .02), A(0, 0, 1), A(0, 1, 0), .05, TRIM); ears(m, f, PAINT, r=.095); P(m, f, -45, -22, 45, 66, ACCENT)
    respirator(m, -.17, -.34, 1.1, cans=(1, 1)); H = torso(m); collar(m, .29); [box(m, (sx*.47, -.555, .02), (.36, .07, .32), TRIM, b=.025, R=RZ(-sx*24)) for sx in (-1, 1)]; [box(m, (sx*.49, -.51, .02+z), (.27, .03, .05), STEEL, b=.01, R=RZ(-sx*24)) for sx in (-1, 1) for z in (-.08, .08)]

def doc(m):
    f = Dome((0, .08, 0), .345, .42, .37, 2.05, jaw=.10).build(m, PAINT); visor(m, f, 50, -4, 15, frame=TRIM); f.band(m, TRIM, [(a, 30) for a in range(-180, 181, 20)], r=.032); p, nn = f(0, 34, .03); lathe(m, [(0, -.03), (.10, -.03), (.115, .0), (.105, .035), (.09, .03), (.05, .005), (0, .0)], p, [BRIGHT, STEEL, BRIGHT, BRIGHT, BRIGHT, BRIGHT, BRIGHT], n=28, R=np.stack([A(1, 0, 0), np.cross(nn, A(1, 0, 0)), nn], 1), wear=[0, .3, .7, .4, 0, 0, 0]); ears(m, f, BONE, r=.12, s=1.2, el=4, detail=TRIM)
    P(m, f, 40, 66, 48, 68, PRIMER); respirator(m, -.20, -.32, 1.05, cans=(1, 1), can=BONE); torso(m, lapel=BONE); collar(m, .32, slot=SKIN, n=7, fat=.095); hose(m, (0, -.27, -.50), (.12, -.68, -.36), r=.028, bow=(.06, -.05, -.16)); lathe(m, [(0, -.02), (.06, -.02), (.07, .0), (.05, .03), (0, .03)], (-.27, -.70, -.38), BRIGHT, n=18, wear=[.4]*5)

def hob(m):
    f = Dome((0, .03, 0), .35, .33, .37, 2.2, jaw=.02).build(m, PAINT); visor(m, f, 62, -1, 19); ears(m, f, TRIM, r=.15, s=1.7, el=2); tube(m, [f(sx*92, 2, .08)[0] if False else f(a, 90-abs(a) if abs(a) < 88 else 4, .045)[0] for sx in (1,) for a in ()] or [f(-92, e, .05)[0] for e in (10, 40, 65)] + [f(0, 89, .05)[0]] + [f(92, e, .05)[0] for e in (65, 40, 10)], .032, STEEL, n=10, curve=6)
    for sx, h in ((-1, .55), (1, .40)): b = f(sx*96, 12, .10)[0]; tube(m, [b, b+A(sx*.02, .15, .03), b+A(sx*.05, h, .10)], lambda t: .013-.006*t, STEEL, n=6, curve=4); tube(m, [b+A(0, -.02, 0), b+A(0, .07, .01)], .026, RUBBER, n=8, curve=0)
    P(m, f, -30, -8, 38, 62, TRIM); P(m, f, 12, 34, 36, 52, BONE); respirator(m, -.19, -.33, .95, cans=(0, 1)); torso(m, w=.60); collar(m, .35, y=-.40, slot=ACCENT, n=6, fat=.125, tilt=14); box(m, (.10, -.62, -.44), (.15, .34, .06), ACCENT, b=.025, R=RZ(9) @ RX(-10)); hose(m, (-.17, -.21, -.35), (-.42, -.52, -.05), bow=(-.12, -.08, -.10))

def silas(m):
    f = Dome((0, .05, 0), .315, .385, .38, 2.15, jaw=.22).build(m, PAINT); visor(m, f, 54, 2, 13, frame=TRIM)
    for i in range(11): a = (i-5)*13; Q = RZ(-a); h = .30-.0018*abs(a)*1.6; plate(m, [(-.030, .0), (.030, .0), (.050, h*.82), (.0, h), (-.050, h*.82)], A(0, .05, .02)+Q@A(0, .345+.02*abs(a)/65*0, 0), Q@A(1, 0, 0), Q@A(0, 1, 0), .035, TRIM if i % 2 == 0 else PAINT, b=.008)
    f.band(m, TRIM, [(sx*92, e) for sx, e in [(-1, 28), (-1, 50), (-1, 72)]] + [(0, 89)] + [(92, e) for e in (72, 50, 28)], r=.035)
    for sx in (-1, 1): P(m, f, sx*24-7, sx*24+7, 26, 70, TRIM, th=.012, bolts=None, nb=7, na=2); [tube(m, [f(sx*(68+i*0), -26+i*13, .0)[0], f(sx*68, -26+i*13, .035)[0]], .018, G_VISOR if i % 2 else BRIGHT, n=10, curve=0) for i in range(5)]
    ears(m, f, TRIM, r=.085, detail=TRIM); respirator(m, -.19, -.33, .95, cans=(1, 1), slot=TRIM, can=STEEL); torso(m, lapel=TRIM, straps=TRIM); V = []; n = 17  # tall stage collar
    for a in np.linspace(38, 322, n): q = math.radians(a); d = A(-math.sin(q), 0, -math.cos(q)); hh = .34+.10*math.cos(math.radians(a-180)); V += [d*.30+A(0, -.52, 0), d*.46+A(0, -.52+hh, .02), d*.49+A(0, -.52+hh, .02), d*.36+A(0, -.56, 0)]
    m.add(V, [(i*4+j, i*4+(j+1) % 4, i*4+4+(j+1) % 4, i*4+4+j) for i in range(n-1) for j in range(4)] + [(0, 1, 2, 3), tuple(range((n-1)*4, n*4))[::-1]], CLOTH, [0, 1, 0, 0]*(n-1)+[1, 1], smooth=50); tube(m, [V[i*4+1] for i in range(n)], .022, TRIM, n=8, curve=3); collar(m, .27, fat=.06)

def latch(m):
    f = Dome((0, .03, 0), .35, .355, .36, 4.2, jaw=.0).build(m, PAINT); P(m, f, -66, 66, -34, 32, PAINT, th=.05, bolts=(6, 4), na=20, nb=10, r=.016); P(m, f, -56, 56, -2, 13, BLACK, th=.056, bolts=None, na=18); P(m, f, -52, 52, 1, 10, G_VISOR, th=.062, bolts=None, na=18)
    P(m, f, -30, -4, 40, 74, TRIM, th=.02); P(m, f, 10, 40, 38, 60, STEEL, th=.03, bolts=(3, 3)); [box(m, f(0, 60, .03)[0]+A(sx*.13, .01, .04), (.05, .05, .44), TRIM, b=.015) for sx in (-1, 1)]
    for sx in (-1, 1): p, nn = f(sx*96, 22, .0); tube(m, [p-nn*.02, p+nn*.07], .085, STEEL, n=14, curve=0); tube(m, [p+nn*.06, p+nn*.13+A(0, .06, -.02), p+nn*.15+A(0, .20, -.06)], lambda t: .055*(1-t*.86), BRIGHT, n=9, curve=5)
    c = A(0, -.21, -.36); box(m, c, (.36, .20, .15), STEEL, b=.03, shape=lambda x, y, z: (x*(1-.22*(y < 0)), y, z)); [box(m, c+A((i-2.5)*.052, .0, -.078), (.024, .13, .02), BLACK, b=.004) for i in range(6)]; [bolt(m, c+A(sx*.155, sy*.075, -.076), A(0, 0, -1), .016) for sx in (-1, 1) for sy in (-1, 1)]
    torso(m, w=.72, lapel=HAZARD); collar(m, .31, fat=.08); [box(m, (sx*.50, -.53, -.02), (.42, .12, .42), PAINT, b=.035, R=RZ(-sx*20)) for sx in (-1, 1)]; [tube(m, [A(sx*(.40+.11*i), -.46-.04*i, -.02), A(sx*(.43+.12*i), -.33-.04*i, -.02)], lambda t: .034*(1-t*.9), BRIGHT, n=8, curve=0) for sx in (-1, 1) for i in range(3)]

def quill(m):
    f = Dome((0, .04, 0), .285, .37, .34, 2.1, jaw=.24).build(m, STEEL); visor(m, f, 44, 4, 12, frame=BLACK); H = Dome((0, .06, .05), .40, .43, .43, 1.75); n, k = 40, 20; V = []   # cowl: open at the front, pointed crown
    for e in np.linspace(-48, 89.9, k):
        op = 62*max(0., 1-((e+4)/58)**2)**.5 if abs(e+4) < 58 else 0.
        for a in np.linspace(op, 360-op, n): p, nn = H(a, e); fold = .012*math.sin(a*.21+e*.05)+.008*math.sin(e*.23+a*.05); V.append(p+nn*fold+A(0, .07*max(0, (e-55)/35)**2, .06*max(0, (e-50)/40)))
    V = np.array(V); inner = (V-A(0, .08, .05))*.93+A(0, .08, .05); F = [(i*n+j, i*n+j+1, (i+1)*n+j+1, (i+1)*n+j) for i in range(k-1) for j in range(n-1)]; b = k*n; F2 = [tuple(b+x for x in q[::-1]) for q in F]; rim = [(i*n, (i+1)*n, b+(i+1)*n, b+i*n) for i in range(k-1)] + [(i*n+n-1, b+i*n+n-1, b+(i+1)*n+n-1, (i+1)*n+n-1) for i in range(k-1)]; m.add(np.concatenate([V, inner]), F+F2+rim, CLOTH, [0]*len(F+F2)+[1]*len(rim), smooth=70)
    for s in (0, n-1): tube(m, [V[i*n+s] for i in range(0, k-5)], .017, TRIM, n=8, curve=3)
    respirator(m, -.17, -.29, .85, cans=(0, 0), snout=.1); hose(m, (0, -.25, -.44), (.0, -.70, -.36), r=.045, bow=(.0, -.05, -.10))
    p, nn = f(0, 38, .0); lathe(m, [(0, 0), (.05, 0), (.085, .015), (.045, .035), (.075, .05), (.04, .07), (.062, .085), (.03, .10), (.03, .12), (0, .12)], p, [STEEL, TRIM, TRIM, STEEL, TRIM, STEEL, TRIM, STEEL, G_VISOR, G_VISOR], n=22, R=np.stack([A(1, 0, 0), np.cross(nn, A(1, 0, 0)), nn], 1))
    torso(m, w=.60, lapel=STEEL, straps=TRIM); collar(m, .33, y=-.43, slot=CLOTH, n=5, fat=.11); [torus(m, (0, -.60-.02*i, .0), .40+.04*i, .012, BRIGHT, axis=(0, 1, .28), n=36, k=6) for i in range(2)]

def nan(m):
    f = Dome((0, .02, 0), .35, .36, .37, 2.0, jaw=.0).build(m, PAINT); visor(m, f, 48, -4, 14, frame=BRIGHT); n = 44; V = []   # sou'wester: brim short in front, long behind
    for a in np.arange(n)/n*360: q = math.radians(a); d = A(-math.sin(q), 0, -math.cos(q)); bk = (1-math.cos(q))/2; L = .13+.20*bk; e = f(a, 28, .012)[0]; V += [e+A(0, .03, 0), e+d*L+A(0, -.05-.13*bk, 0), e+d*L+A(0, -.075-.13*bk, 0), e+A(0, -.02, 0)]
    m.add(V, [(i*4+j, i*4+(j+1) % 4, ((i+1) % n)*4+(j+1) % 4, ((i+1) % n)*4+j) for i in range(n) for j in range(4)], TRIM, [0, 1, 0, 0]*n, smooth=50); C = Dome((0, .13, .03), .345, .33, .36, 2.2); C.build(m, TRIM, lo=10, d=.02); C.band(m, ACCENT, [(a, 14) for a in range(-180, 181, 20)], r=.03); f.band(m, PAINT, [(0, 60), (0, 75)], r=.01)
    for a in range(-75, 76, 25): p, nn = C(a, 45, .02); tube(m, [C(a, 20, .024)[0], C(a, 50, .024)[0], C(a, 80, .024)[0]], .009, TRIM, n=6, curve=3)
    ears(m, f, BRIGHT, r=.10, s=1.1, el=-4); respirator(m, -.19, -.32, 1.05, cans=(1, 1), slot=BRIGHT, can=PAINT); torso(m, w=.70, lapel=TRIM)
    lathe(m, [(.36, -.05), (.44, -.05), (.47, 0), (.44, .05), (.36, .05)], (0, -.42, .02), BRIGHT, n=40, R=RX(-90), wear=[0, .6, .6, .4, 0]); [bolt(m, A(.455*math.sin(a), -.37, .02-.455*math.cos(a)), A(0, 1, 0), .024) for a in np.arange(12)*TAU/12]; collar(m, .31, y=-.36, slot=SKIN, n=10, fat=.055); hose(m, (.22, -.25, -.44), (.36, -.66, -.30), bow=(.10, -.05, -.14)); hose(m, (-.22, -.25, -.44), (-.36, -.66, -.30), bow=(-.10, -.05, -.14))

BUST = dict(seven=(seven, "b98a43", "6a4a38", "3c332c"), vex=(vex, "8f9a4e", "4a5238", "39412f"), doc=(doc, "7d5d41", "3c4650", "3f5d78"), hob=(hob, "7c97b0", "4b4640", "2f3f4e"), silas=(silas, "b0718a", "3a2236", "2c1b2a"),
            latch=(latch, "8d8a5c", "322e29", "241f1a"), quill=(quill, "8480a6", "33372f", "262a24"), nan=(nan, "79ab9b", "3f4a45", "c9b991"))
PIL = dict(seven=("a5311c", "d9cfbb", "ffd95a"), vex=("6f8f72", "d6a21f", "eef4e6"), doc=("b9b09a", "3f5d78", "ff9d2a"), hob=("3f688c", "c9452a", "dff0ff"), silas=("5c3558", "e0b04a", "ffb8e0"), latch=("c8781e", "26241f", "ff4a30"), quill=("3a4038", "c9d6ff", "cfd8ff"), nan=("1f6660", "e7dcc4", "b8ffe0"))
def lin(h): c = [int(h[i:i+2], 16)/255 for i in (0, 2, 4)]; return tuple(x/12.92 if x < .04045 else ((x+.055)/1.055)**2.4 for x in c) + (1.,)

def material(name, col, rough=.5, metal=0., chips=.455, emit=0., cloth=False, primer=(.15, .185, .16, 1), hazard=False):
    """Layered paint in nodes: colour, primer lip, rust, grime from occlusion."""
    mt = bpy.data.materials.new(name); N, L = mt.node_tree.nodes, mt.node_tree.links; N.clear(); out = N.new("ShaderNodeOutputMaterial"); b = N.new("ShaderNodeBsdfPrincipled"); L.new(b.outputs[0], out.inputs[0]); co = N.new("ShaderNodeTexCoord").outputs["Object"]
    if emit: b.inputs["Base Color"].default_value = (0, 0, 0, 1); b.inputs["Emission Color"].default_value = col; b.inputs["Emission Strength"].default_value = emit; return mt
    def noise(scale, det=6, rough_=.62, dist=.0):
        n = N.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = scale; n.inputs["Detail"].default_value = det; n.inputs["Roughness"].default_value = rough_; n.inputs["Distortion"].default_value = dist; L.new(co, n.inputs["Vector"]); return n.outputs[0]
    def ramp(v, a, c, inv=False): r = N.new("ShaderNodeMapRange"); r.inputs[1].default_value, r.inputs[2].default_value = a, c; r.inputs[3].default_value, r.inputs[4].default_value = (1, 0) if inv else (0, 1); r.interpolation_type = "SMOOTHSTEP"; L.new(v, r.inputs[0]); return r.outputs[0]
    def math_(op, a, c):
        n = N.new("ShaderNodeMath"); n.operation = op
        for i, v in enumerate((a, c)):
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            else: L.new(v, n.inputs[i])
        return n.outputs[0]
    def mix(f, a, c, mode="MIX"):
        n = N.new("ShaderNodeMix"); n.data_type = "RGBA"; n.blend_type = mode
        for sock, v in ((n.inputs[0], f), (n.inputs[6], a), (n.inputs[7], c)):
            if hasattr(v, "links"): L.new(v, sock)
            else: sock.default_value = v
        return n.outputs[2]
    at = N.new("ShaderNodeVertexColor"); at.layer_name = "wear"; sep = N.new("ShaderNodeSeparateColor"); L.new(at.outputs[0], sep.inputs[0]); wear = sep.outputs[0]
    big = noise(3.2, 8, .68, .6); fine = noise(24, 6, .7); broad = noise(1.6, 3); c = mix(ramp(broad, .3, .7), tuple(x*.68 for x in col[:3])+(1,), tuple(min(x*1.12, 1) for x in col[:3])+(1,))
    if hazard:
        w = N.new("ShaderNodeTexWave"); w.inputs["Scale"].default_value = 3.4; w.bands_direction = "DIAGONAL"; L.new(co, w.inputs["Vector"]); c = mix(ramp(w.outputs[1], .47, .53), (.02, .02, .02, 1), (.62, .36, .04, 1))
    h = math_("SUBTRACT", math_("ADD", math_("MULTIPLY", big, .8), math_("MULTIPLY", fine, .2)), math_("MULTIPLY", wear, .13)); r_ = rough
    if not cloth:
        t = chips; c = mix(ramp(h, t, t+.012, True), c, primer); rust = mix(ramp(fine, .4, .65), (.06, .022, .012, 1), (.28, .085, .026, 1)); c = mix(ramp(h, t-.03, t-.015, True), c, rust)
    else: c = mix(ramp(fine, .42, .72), c, tuple(x*.55 for x in col[:3])+(1,)); c = mix(ramp(big, .56, .70), c, (.10, .045, .022, 1))
    ao = N.new("ShaderNodeAmbientOcclusion"); ao.inputs["Distance"].default_value = .16; ao.samples = 8; c = mix(ramp(ao.outputs[1], .25, .95), mix(.75, c, (.022, .016, .012, 1)), c); L.new(c, b.inputs["Base Color"]); b.inputs["Roughness"].default_value = r_; b.inputs["Metallic"].default_value = metal
    bp = N.new("ShaderNodeBump"); bp.inputs["Strength"].default_value = .55 if cloth else .28; bp.inputs["Distance"].default_value = .02; L.new(math_("ADD", math_("MULTIPLY", big, .5), fine) if cloth else math_("ADD", ramp(h, chips, chips+.02), math_("MULTIPLY", fine, .4)), bp.inputs["Height"]); L.new(bp.outputs[0], b.inputs["Normal"]); return mt

def finish(path):
    """Soft bloom from the visor and a light brush pass, so it sits with the painted look of the game."""
    from PIL import Image
    from scipy import ndimage as nd
    im = np.asarray(Image.open(path).convert("RGB"), float)/255; n = im.shape[0]; k = max(1, n//220); g = im.mean(2); best = np.full(g.shape, 9.); out = im.copy()   # Kuwahara: keep the calmest of four quadrants
    for oy in (-k, k):
        for ox in (-k, k):
            f = lambda q: nd.shift(nd.uniform_filter(q, 2*k+1, mode="nearest"), (oy, ox), order=0, mode="nearest"); mu = f(g); v = f(g*g)-mu*mu; t = v < best; best[t] = v[t]; c = np.stack([f(im[..., i]) for i in range(3)], -1); out[t] = c[t]
    im = im*.45 + out*.55; hot = np.clip(im.max(2)-.93, 0, 1)[..., None]/.07*im; im = 1-(1-im)*(1-np.clip(np.stack([nd.gaussian_filter(hot[..., i], n/42) for i in range(3)], -1)*.38, 0, 1)); Image.fromarray((np.clip(im, 0, 1)*255+.5).astype(np.uint8)).save(path, optimize=True)

def render(pid, samples, size):
    fn, bg, cloth, cloth2 = BUST[pid]; paint, trim, vis = PIL[pid]; m = Part(pid); fn(m); m.finish(); bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
    V = m.P[:, [0, 2, 1]]*A(1, -1, 1); me = bpy.data.meshes.new(pid); me.from_pydata(V.tolist(), [], [(i, i+1, i+2) for i in range(0, len(V), 3)]); me.normals_split_custom_set((m.N[:, [0, 2, 1]]*A(1, -1, 1)).tolist())
    ca = me.color_attributes.new("wear", "FLOAT_COLOR", "CORNER"); ca.data.foreach_set("color", np.repeat(m.W[:, None], 4, 1).astype(np.float32).ravel()); ob = bpy.data.objects.new(pid, me); sc.collection.objects.link(ob)
    mats = {PAINT: material("paint", lin(paint)), TRIM: material("trim", lin(trim), chips=.44), STEEL: material("steel", (.075, .065, .057, 1), .42, .45, .44), RUBBER: material("rubber", (.022, .020, .019, 1), .6, chips=.30), BRIGHT: material("bright", (.42, .33, .22, 1) if pid == "nan" else (.34, .31, .27, 1), .32, .8, .43), BONE: material("bone", lin("d9cfbb")), PRIMER: material("primer", (.20, .24, .21, 1)),
            BLACK: material("black", (.010, .009, .009, 1), .7, chips=.2), ACCENT: material("accent", lin("b5381f"), .75, cloth=True), HAZARD: material("hazard", (1, 1, 1, 1), hazard=True), G_VISOR: material("glow", lin(vis), emit=1.25 if pid not in ("latch",) else 1.6), CLOTH: material("cloth", lin(cloth), .85, cloth=True), SKIN: material("cloth2", lin(cloth2), .85, cloth=True)}
    keys = list(mats); [me.materials.append(mats[k]) for k in keys]; me.polygons.foreach_set("material_index", np.array([keys.index(int(s)) if int(s) in keys else 2 for s in m.S[::3]], np.int32)); me.update()
    w = bpy.data.worlds.new("w"); sc.world = w; nt = w.node_tree; nt.nodes.clear(); o = nt.nodes.new("ShaderNodeOutputWorld"); mx = nt.nodes.new("ShaderNodeMixShader"); lp = nt.nodes.new("ShaderNodeLightPath"); b1 = nt.nodes.new("ShaderNodeBackground"); b2 = nt.nodes.new("ShaderNodeBackground"); b1.inputs[0].default_value = tuple(x*.5+.12 for x in lin(bg)[:3])+(1,); b1.inputs[1].default_value = .55; b2.inputs[0].default_value = lin(bg); nt.links.new(lp.outputs[0], mx.inputs[0]); nt.links.new(b1.outputs[0], mx.inputs[1]); nt.links.new(b2.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], o.inputs[0])
    def area(loc, to, e, col, s): l = bpy.data.lights.new("a", "AREA"); l.energy = e; l.color = col; l.size = s; q = bpy.data.objects.new("a", l); q.location = loc; q.rotation_euler = (Vector(to)-Vector(loc)).to_track_quat("-Z", "Y").to_euler(); sc.collection.objects.link(q)
    area((-2.2, 2.2, 2.3), (0, 0, 0), 125, (1, .88, .70), 1.0); area((2.4, 1.4, .3), (0, 0, -.1), 34, (.62, .78, 1), 1.6); area((1.2, -2.2, 1.9), (0, 0, .1), 130, (1, .80, .58), .9)
    cam = bpy.data.cameras.new("c"); cam.lens = 65; co = bpy.data.objects.new("c", cam); co.location = (.62, 2.75, .10); tgt = Vector((0, 0, -.135 if pid not in ("silas", "quill", "nan", "marl") else -.09 if pid != "marl" else -.05)); co.rotation_euler = (tgt-co.location).to_track_quat("-Z", "Y").to_euler(); sc.collection.objects.link(co); sc.camera = co
    r = sc.render; r.engine = "CYCLES"; sc.cycles.samples = samples; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; r.resolution_x = r.resolution_y = size; r.threads_mode = "FIXED"; r.threads = 3; sc.view_settings.view_transform = "Standard"; r.image_settings.file_format = "PNG"; r.image_settings.color_mode = "RGB"; path = r.filepath = os.path.join(OUT if size >= 512 else "/tmp/craft", pid+".png"); bpy.ops.render.render(write_still=True); finish(path); print(pid, m.P.shape[0]//3, "tris", r.filepath, flush=True)

if __name__ == "__main__":
    a = sys.argv[1:]; opt = lambda k, d: int(a[a.index(k)+1]) if k in a else d; [render(k, opt("--samples", 96), opt("--size", 512)) for k in ([x for x in a if x in BUST] or BUST)]
