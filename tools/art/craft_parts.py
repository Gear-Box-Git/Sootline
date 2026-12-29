"""Shared haulers' parts: turbines, pods, fins, wings, canopies, pads, hoses. Every craft in craft.py is assembled from these."""
import math
import numpy as np
from craft_kit import *

class Build:
    """Collects the named parts of one craft."""
    def __init__(self): self.parts, self.markers, self.pivots = {}, {}, {}
    def __getitem__(self, k):
        if k not in self.parts: self.parts[k] = Part(k)
        return self.parts[k]

def interp(prof):
    z = np.array([p[1] for p in prof]); r = np.array([p[0] for p in prof]); o = np.argsort(z, kind="stable"); return lambda q: float(np.interp(q, z[o], r[o]))

# number projections: (origin, u, v, normal, width, height). Order matters: later ones win.
def num_right(x, y, z, w): return (A(x, y, z), A(0, 0, -1), A(0, 1, 0), A(1, 0, 0), w, w*.5)
def num_left(x, y, z, w): return (A(x, y, z), A(0, 0, 1), A(0, 1, 0), A(-1, 0, 0), w, w*.5)
def num_rear(x, y, z, w): return (A(x, y, z), A(1, 0, 0), A(0, 1, 0), A(0, 0, 1), w, w*.5)
def num_nose(x, y, z, w): return (A(x, y, z), A(-1, 0, 0), A(0, 0, 1), unit(A(0, 1, -.15)), w, w*.5)

def fan(m, c, R, blades=11, hub=.2, twist=58, slot=BRIGHT, cap=BONE):
    """Intake fan facing -Z, spun about its own axis."""
    c = A(*c); h = R*hub
    lathe(m, [(0, -h*1.7), (h*.45, -h*1.35), (h*.85, -h*.6), (h, 0), (h, .07), (0, .07)], c, [cap, cap, slot, slot, slot, slot], n=14, wear=[.4]*6, smooth=50)
    if low(): blades = max(5, blades//2)
    for i in range(blades):
        V = []; Q = RZ(360*i/blades)
        for k, t in enumerate((0, .45, 1.)):
            r = h*.9 + (R*.965-h*.9)*t; ch = R*(.2+.13*t); a = math.radians(28 + (twist-28)*t); d = A(math.cos(a), 0, math.sin(a)); n = A(-math.sin(a), 0, math.cos(a)); o = A(0, r, 0) + A(R*.05*math.sin(t*3), 0, 0)
            V += [o - d*ch/2, o + n*.012*(1.4-t), o + d*ch/2, o - n*.012*(1.4-t)]
        V = [Q @ v + c for v in V]; F = [(k*4+j, k*4+(j+1) % 4, k*4+4+(j+1) % 4, k*4+4+j) for k in range(2) for j in range(4)] + [(8, 9, 10, 11), (0, 3, 2, 1)]
        m.add(V, F, slot, [0]*8+[.8, 0], smooth=20)

def turbine(b, stat, fanname, c, R, L, nozzle="cone", rn=None, slots=(PAINT, STEEL), straps=3, blades=11, stators=0, cage=False, heatlen=.3, patches=(), rails=6, mark=None, strap_slot=STEEL, scoop=None, lip=RUBBER, seed=0, num=False, stripe=None, fine=0.):
    """A full engine can: fat rubber lip, drum with panel breaks, fan with depth, burnt nozzle with vanes and a plug inside."""
    m = b[stat]; c = A(*c); cx = A(c[0], c[1], 0); zf, zr = c[2]-L/2, c[2]+L/2; rn = rn or R*.74; body, dark = slots; rng = np.random.default_rng(seed+5)
    zn = zr - L*heatlen; t = R*.09
    if low():
        lathe(m, [(0, zf+.30), (R*.88, zf+.28), (R*.98, zf), (R*1.02, zf+.15), (R*.97, zn), (rn*1.05, zr), (rn*.86, zr), (rn*.72, zr-R*.7), (0, zr-R*.7)], cx, [BLACK, BLACK, lip, body, HEAT, HEAT, HEAT, G_NOZZLE, G_NOZZLE], n=40, heat=[0, 0, 0, 0, .2, .9, 1, 1, 1])
        fan(b[fanname], c + A(0, 0, -L/2+.20), R*.94, blades); b.pivots[fanname] = c
        if mark: b.markers[mark] = (c + A(0, 0, L/2-.02), rn*.9)
        return cyl_surf(c, lambda z: R)
    outer = [(R*.98, zf+.05), (R*1.0, zf+.12), (R*1.02, zf+.13), (R*1.02, zf+.20), (R*.985, zf+.21), (R*1.0, zf+L*.30)]
    for g in (.36, .58):
        z = zf+L*g; outer += [(R*1.005, z-.014), (R*.985, z-.008), (R*.985, z+.008), (R*1.005, z+.014)]
    outer += [(R*.985, zn-.05), (R*.95, zn-.04), (R*.95, zn)]
    sl = [dark, dark, dark, dark, body, body] + [body, body, BLACK, body] * 2 + [body, dark, dark]; we = [.7, .7, .3, .7, .4, 0] + [.7, 0, 0, .7]*2 + [.6, .4, .3]
    if stripe: sl[6+4] = stripe
    if fine:   # more rings along the drum, so it can be dented
        O, S_, W_ = [], [], []
        for i, p in enumerate(outer):
            q = outer[i+1] if i+1 < len(outer) else p; k = max(1, int((q[1]-p[1])/fine)); O += [(p[0]+(q[0]-p[0])*j/k, p[1]+(q[1]-p[1])*j/k) for j in range(k)]; S_ += [sl[i]]*k; W_ += [we[i]]*k
        outer, sl, we = O, S_, W_
    # exhaust: outside, lip, deep inside with a hot throat
    d = R*.75
    noz = [(R*.93, zn), (R*.97, zn+.03), (R*.96, zn+.10), (rn*1.10, zr-.09), (rn*1.06, zr-.03), (rn*1.03, zr), (rn*.93, zr), (rn*.88, zr-.05), (rn*.80, zr-d*.5), (rn*.72, zr-d), (0, zr-d)]
    nsl = [HEAT]*8 + [HEAT, G_NOZZLE, G_NOZZLE]; nh = [.1, .15, .25, .7, .85, .95, 1, 1, 1, 1, 1]
    if nozzle == "bell": noz[3:6] = [(rn*.86, zr-.24), (rn*1.0, zr-.08), (rn*1.1, zr)]
    if nozzle == "ring": noz[3:6] = [(rn*1.04, zr-.17), (rn*1.2, zr-.15), (rn*1.2, zr-.03)]
    bump = None
    if nozzle == "petal" and not low(): bump = lambda i, j: (.018*R*(1 if j % 2 else -1) if 2 < i < 7 else 0)
    n = 30 if R > .5 else 22
    lathe(m, noz, cx, nsl, n=n, wear=[.3, .5, .1, .2, .6, .9, .8, .1, 0, 0, 0], heat=nh, bump=bump, smooth=30)
    # drum: outside to nozzle, back through the inside to the intake
    lathe(m, outer + [(R*.6, zn+.01), (R*.6, zf+.42), (R*.93, zf+.40), (R*.93, zf+.05)], cx, sl + [BLACK, BLACK, BLACK, BLACK], n=n, wear=we + [0]*4, smooth=30, num=num)
    torus(m, cx+A(0, 0, zf+.05), R*.985, t, lip, axis=(0, 0, 1), n=n, k=6)
    lathe(m, [(0, zf+.36), (R*.95, zf+.36), (0, zf+.44)], cx, BLACK, n=12)
    if not low():
        for i in range(9):  # guide vanes seen past the blades
            Q = RZ(40*i+7); box(m, cx + A(0, 0, zf+.33) + Q @ A(0, R*.55, 0), (.02, R*.74, .08), STEEL, b=0, R=Q)
        # turbine vanes and plug in the exhaust
        for i in range(10):
            Q = RZ(36*i); box(m, cx + A(0, 0, zr-d*.72) + Q @ A(0, rn*.53, 0), (.018, rn*.52, d*.28), HEAT, b=0, R=Q @ RY(18), heat=1)
        lathe(m, [(0, zr-d*.1), (rn*.10, zr-d*.2), (rn*.24, zr-d*.55), (rn*.3, zr-d*.95), (0, zr-d*.95)], cx, HEAT, n=14, heat=[1]*5, smooth=50)
        lathe(m, [(rn*.55, zr-d*.45), (rn*.6, zr-d*.45), (rn*.6, zr-d*.55), (rn*.55, zr-d*.55)], cx, HEAT, n=20, heat=[1]*4)
    if stators and not low():
        for i in range(stators): Q = RZ(360*i/stators+20); tube(m, [cx+A(0, 0, zf-.05)+Q@A(0, R*.06, 0), cx+A(0, 0, zf-.03)+Q@A(0, R*.55, 0), cx+A(0, 0, zf+.04)+Q@A(0, R*1.0, 0)], .016, STEEL, n=5, curve=2)
        if cage:
            for rr in (.35, .68): torus(m, cx+A(0, 0, zf-.045), R*rr, .013, STEEL, axis=(0, 0, 1), n=18, k=4)
    rz = interp(outer); S = cyl_surf(c, rz)
    # straps with buckles, stringers, bolts
    zs = np.linspace(zf+.32, zn-.16, straps) + (rng.random(straps)-.5)*.08
    for i, z in enumerate(zs):
        r = rz(z)+.012; w = .05 if i % 2 else .065
        lathe(m, [(r-.02, z-w/2), (r+.010, z-w/2+.004), (r+.010, z+w/2-.004), (r-.02, z+w/2)], cx, strap_slot, n=n, wear=[.6, .2, .6, 0])
        a = 20+i*37+seed*15; p, nn = S(z, a, .02); box(m, p, (.12, .05, w*1.5), BRIGHT if i % 2 else STEEL, b=.01, R=RZ(-a)); bolt(m, p+nn*.02, nn, .02)
    for i in range(rails if not low() else 0):
        a = 360*i/rails + 14; q = [S(z, a, .02)[0] for z in (zf+.22, zn-.06)]; mid = (q[0]+q[1])/2
        box(m, mid, (.03, .028, q[1][2]-q[0][2]), STEEL, b=0, R=RZ(-a))
    if not low():
        k = 10
        for i in range(k): a = 360*(i+.5)/k; p, nn = S(zf+.165, a); bolt(m, p, nn, .017); p, nn = S(zn-.02, a); bolt(m, p, nn, .015)
    for (z0, z1, a0, a1, sl_) in patches: patch(m, S, zf+L*z0, zf+L*z1, a0, a1, sl_, th=.014, nb=5, na=2)
    if scoop:
        a, zz = scoop; p, nn = S(zf+L*zz, a, .06); box(m, p, (R*.42, .16, L*.26), body, b=.03, R=RZ(-a), shape=lambda x, y, z: (x*(1-.25*(y > 0)), y*(1.0 if z < 0 else .35), z))
        box(m, p+nn*.0+A(0, 0, -L*.128), (R*.33, .10, .02), BLACK, b=.004, R=RZ(-a))
    fan(b[fanname], c + A(0, 0, -L/2+.20), R*.94, blades)
    b.pivots[fanname] = c + A(0, 0, -L/2+.20)
    if mark: b.markers[mark] = (c + A(0, 0, L/2-.02), rn*.9)
    return S

def hoses(m, a, c, n=3, sag=.18, r=.03, spread=.1, slots=(RUBBER, STEEL, ACCENT), seed=1):
    """A sagging bundle of lines from a to c with clamped ends."""
    if low(): n = min(n, 1)
    a, c = A(*a), A(*c); rng = np.random.default_rng(seed); d = c-a; s = unit(np.cross(d, (0, 1, 0)))
    for i in range(n):
        o = s*spread*(i-(n-1)/2); q = [a+o, a+o+d*.12+A(0, .10, 0), (a+c)/2+o*1.4+A(0, sag*(.8+rng.random()*.5), 0), c+o*.8-d*.12+A(0, .06, 0), c+o*.8]
        tube(m, q, r*(.75+.4*rng.random()), slots[i % len(slots)], n=6, curve=3)
        if not low():
            for p, t in ((q[0], q[1]-q[0]), (q[-1], q[-2]-q[-1])): t = unit(t); tube(m, [p-t*.02, p+t*.06], r*1.5, BRIGHT, n=6, curve=0)

def bent_pipe(m, pts, r=.075, slot=STEEL, collars=(0, .5, 1)):
    """The thick bent pipe that carries an outboard pod."""
    P = catmull(pts, 3 if low() else 5); tube(m, P, r, slot, n=8, curve=0)
    if low(): return
    for t in collars:
        i = min(int(t*(len(P)-1)), len(P)-2); d = unit(P[i+1]-P[i]); tube(m, [P[i]-d*.045, P[i]+d*.045], r*1.42, STEEL, n=12, curve=0)
        u = unit(np.cross(d, (0, .3, 1))); v = np.cross(d, u)
        for k in range(5): a = k*TAU/5; n = math.cos(a)*u + math.sin(a)*v; bolt(m, P[i]+n*r*1.4, n, .015)

def pod(b, stat, c, L=1.9, w=.24, h=.2, slot=PAINT, style=0, rn=.15, tip=.35, stripe=True, mark=True, seed=0):
    """Outboard pod with its own small burner. Nose at -Z."""
    m = b[stat]; c = A(*c); z0, z1 = c[2]-L/2, c[2]+L/2-.28; cx, cy = c[0], c[1]
    if style == 0: st = [(z0, cx, w*tip, w*tip*.9, cy-h*.42, cy+h*.32, .05, .05, 0), (z0+.10, cx, w*.62, w*.55, cy-h*.75, cy+h*.55, .08, .08, .01), (z0+L*.38, cx, w, w*.88, cy-h, cy+h, .09, .09, .02), (z1-.25, cx, w*.96, w*.86, cy-h, cy+h, .09, .09, .01), (z1, cx, w*.72, w*.68, cy-h*.75, cy+h*.78, .08, .08, 0)]
    elif style == 1: st = [(z0, cx, w*.8, w*.8, cy-h*.8, cy+h*.8, .04, .04, 0), (z0+.1, cx, w, w, cy-h, cy+h, .05, .05, 0), (z1-.2, cx, w, w, cy-h, cy+h, .05, .05, 0), (z1, cx, w*.8, w*.8, cy-h*.8, cy+h*.8, .05, .05, 0)]
    else: st = [(z0, cx, w*.16, w*.16, cy-h*.2, cy+h*.05, .02, .02, 0), (z0+L*.3, cx, w*.6, w*.5, cy-h*.75, cy+h*.55, .08, .08, 0), (z0+L*.62, cx, w*1.05, w*.9, cy-h, cy+h, .1, .1, .02), (z1, cx, w*.72, w*.68, cy-h*.75, cy+h*.78, .08, .08, 0)]
    H = Hull(st).build(m, slot, rings=7, grooves=(z0+L*.33, z1-.16), side=.5, bands=((z0+L*.40, z0+L*.52, HAZARD),) if stripe else ())
    zr = c[2]+L/2; cc = A(cx, cy, 0)
    lathe(m, [(rn*1.15, z1-.03), (rn*1.3, z1+.02), (rn*1.28, z1+.12), (rn*1.12, zr), (rn*.95, zr), (rn*.86, zr-.08), (rn*.7, zr-.2), (0, zr-.2)], cc, [STEEL, HEAT, HEAT, HEAT, HEAT, HEAT, G_NOZZLE, G_NOZZLE], n=20, wear=[.6, .4, .1, .8, .8, 0, 0, 0], heat=[0, .3, .5, 1, 1, 1, 1, 1])
    if not low():
        lathe(m, [(0, zr-.05), (rn*.3, zr-.14), (rn*.3, zr-.2), (0, zr-.2)], cc, HEAT, n=10, heat=[1]*4)
        patch(m, H.surf("T"), z0+L*.60, z0+L*.78, -.6, .7, STEEL, th=.012); patch(m, H.surf("R" if cx > 0 else "L"), z0+L*.55, z0+L*.75, .15, .85, BONE if seed % 2 else PRIMER, th=.012)
        for i in range(3): box(m, H.pt("T", z0+L*.30, -.5+i*.5, .008), (.03, .02, .14), BLACK, b=.004)
        box(m, (cx, cy-h-.03, c[2]+.15), (w*.7, .07, .5), STEEL, b=.015)
    if mark: b.markers["Nozzle_Pod" if mark is True else mark] = (A(cx, cy, zr-.02), rn*.9)
    return H

def fin(m, base, h, chord, tipc, sweep, slot, lean=0, th=.09, top=None, num=False, rib=True, edge=None, notch=False):
    """Slab fin. base: (x, y, z of root leading edge). sweep pushes the tip aft; lean tilts it outwards in degrees."""
    U = A(0, 0, 1); W = RZ(-lean) @ A(0, 1, 0); poly = [(0, 0), (chord, 0), (sweep+tipc, h), (sweep, h)]
    if top == "cut": poly = [(0, 0), (chord, 0), (chord*.98+sweep*.3, h*.35), (sweep+tipc, h*.93), (sweep+tipc*.8, h), (sweep, h*.97)]
    if notch: poly = [(0, 0), (chord, 0), (chord+sweep*.45, h*.45), (chord*.8+sweep*.5, h*.5), (sweep+tipc, h*.94), (sweep+tipc-.05, h), (sweep, h)]
    plate(m, poly, A(*base), U, W, th, slot, b=.018, num=num, edge=edge); N = np.cross(U, W)
    if low(): return
    def surf(s):
        def f(a, t, d=0.): z = sweep*t + (chord+(tipc-chord)*t)*a; return A(*base) + U*z + W*h*t + N*s*(th/2+d), N*s
        return f
    if rib:
        for s in (1, -1):
            patch(m, surf(s), .12, .9, .03, .12, STEEL, th=.02, bolts=(3, 1), nb=1); box(m, surf(s)(.5, .70)[0], (.02, .025, tipc*.8 if h > .6 else tipc*.6), STEEL, b=.005, R=RZ(-lean))
        for t in (.42, .86):
            for s in (1, -1):
                for a in (.15, .5, .85): p, n = surf(s)(a, t); bolt(m, p, n, .016)
    box(m, surf(1)(1.0, .55)[0]*.5 + surf(-1)(1.0, .55)[0]*.5 + A(0, 0, .015), (th*.5, .1, .04), G_TAIL, b=.008, R=RZ(-lean))

def front_wing(m, z, y, x0, x1, chord=.5, sweep=.15, ends=(.42, .30), slot=TRIM, end_slot=RUBBER, th=.05, flap=True, drop=0., struts=(), endh=0., notch=True):
    """Wide front plane with end plates. Spans x0..x1; the middle leads by sweep."""
    mid = (x0+x1)/2; P = lambda x, q: (x, q)
    pts = [(x0, sweep), (mid-.25, 0), (mid+.25, 0), (x1, sweep), (x1, sweep+chord*.8), (mid+.3, chord), (mid-.3, chord), (x0, sweep+chord*.8)]
    if notch: pts[4:5] = [(x1, sweep+chord*.55), (x1-.12, sweep+chord*.62), (x1-.16, sweep+chord*.86)]
    plate(m, pts, A(0, y, z), A(1, 0, 0), A(0, 0, 1), th, slot, b=.014)
    for x, s in ((x0, -1), (x1, 1)):
        a, e = ends; plate(m, [(-.06, -e*.42), (a*.86, -e*.5), (a, -e*.2), (a, e*.5), (.05, e*.5+endh), (-.10, e*.2)], A(x+s*.02, y+drop, z+sweep), A(0, 0, 1), A(0, 1, 0), .045, end_slot, b=.012)
        if not low():
            for zz in (.08, .26): bolt(m, A(x+s*.043, y, z+sweep+zz), A(s, 0, 0), .017)
    if low(): return
    if flap:
        for a, c in ((x0+.05, mid-.42), (mid+.42, x1-.05)): box(m, ((a+c)/2, y+.085, z+sweep*.6+chord*.8), (abs(c-a), .028, .15), slot, b=.008, R=RX(-16)); box(m, ((a+c)/2, y+.04, z+sweep*.6+chord*.76), (.03, .09, .12), STEEL, b=.006)
    for x in np.linspace(x0+.12, x1-.12, 7): bolt(m, A(x, y+th/2, z+sweep*.8+chord*.18), A(0, 1, 0), .014)
    for a, c in struts: tube(m, [a, c], .03, STEEL, n=7, curve=0)

def pads(m, pts, r=.27, y=-.9, stem=.3, slot=RUBBER):
    """Hover pads: rubber skirt, steel cap, glowing slot ring underneath."""
    if low():
        for x, z, *o in pts: rr = o[0] if o else r; lathe(m, [(rr*.5, -.25), (rr, -.02), (rr*.7, 0), (0, 0), (0, -.25)], (x, y, z), [slot, slot, G_PAD, slot, slot], n=28, R=RX(90))
        return
    for x, z, *o in pts:
        rr = o[0] if o else r; Q = RX(90); inb = abs(x) < 1.2 and rr > .2; stem = .46 if inb else .3  # lathe Z -> -Y
        if inb and not low(): s = 1 if x > 0 else -1; q = [(x, y+.40, z), (x*.75, y+.62, z)]; tube(m, [q[0], (x*.95, y+.52, z), q[1], (x*.45, y+.66, z)], .062, STEEL, n=7, curve=2); tube(m, [(x, y+.16, z+.05), (x*.6, y+.60, z+.34)], .026, BRIGHT, n=5, curve=0)
        lathe(m, [(rr*.35, -stem), (rr*.42, -stem), (rr*.5, -.17), (rr*.86, -.13), (rr*1.0, -.02), (rr*1.0, 0), (rr*.92, .012), (rr*.72, .0), (rr*.6, -.05), (0, -.05), (0, -stem)], (x, y, z), [STEEL, STEEL, STEEL, slot, slot, slot, G_PAD, G_PAD, BLACK, BLACK, STEEL], n=14, R=Q, wear=[0, .3, .6, .2, .7, .5, 0, 0, 0, 0, 0], smooth=40)
        if low(): continue
        for k in range(4): a = (k+.5)*TAU/4; bolt(m, A(x+rr*.68*math.cos(a), y+.15, z+rr*.68*math.sin(a)), A(math.cos(a)*.3, 1, math.sin(a)*.3), .015)

def aerial(m, base, h=1.1, lean=.18, flag=None):
    b = A(*base); tube(m, [b, b+A(0, .10, 0)], .028, RUBBER, n=6, curve=0); P = [b+A(0, .08, 0), b+A(0, h*.5, lean*.35), b+A(0, h, lean)]; tube(m, P, lambda t: .013-.006*t, STEEL, n=4, curve=3)
    if flag is not None: e = b+A(0, h*.93, lean*.95); plate(m, [(0, -.01), (.30, -.05), (.24, -.10), (.30, -.17), (0, -.15)], e, A(0, 0, 1), A(0, 1, 0), .012, flag, b=.003)

def canopy(m, st, slit_z, slit_t=(.30, .62), side="R", front=None, rings=8, slot=CANOPY, brow=TRIM, roof=True, handles=True):
    """Dark armoured lid. One lit slit. st uses Hull stations."""
    H = Hull(st).build(m, slot, rings=rings, side=None, num=True, wear=.8, grooves=(slit_z[1]+.10,))
    for s in side:
        a, c = slit_z; t0, t1 = slit_t; da, dt = .035, .05
        patch(m, H.surf(s), a-da, c+da, t0-dt*1.6, t1+dt*1.6, STEEL, th=.022, bolts=(3, 2), r=.012); patch(m, H.surf(s), a, c, t0, t1, G_VISOR, th=.030, bolts=None, wear=0)
    if front:
        z0, z1, t = front; patch(m, H.surf("T"), z0-.03, z1+.03, -t-.08, t+.08, STEEL, th=.02, bolts=(2, 4), r=.012); patch(m, H.surf("T"), z0, z1, -t, t, G_VISOR, th=.028, bolts=None, wear=0)
    if low(): return H
    zm = (H.z0+H.z1)/2
    if roof: patch(m, H.surf("T"), zm+.02, H.z1-.18, -.75, .75, brow, th=.028); patch(m, H.surf("T"), zm+.10, H.z1-.28, -.4, .4, STEEL, th=.045, bolts=None)
    if handles:
        for s in (-1, 1): e = H.surf("R" if s > 0 else "L"); p, n = e(H.z1-.30, .9); q, _ = e(zm+.05, .9); tube(m, [p, p+n*.05, q+n*.05, q], .012, BRIGHT, n=5, curve=3)
    return H

def louvres(m, H, z0, z1, n, w, face="T", t=0., slot=STEEL):
    """Raised heat vents on the rear deck."""
    if low(): return
    S = H.surf(face); patch(m, S, z0-.05, z1+.05, t-w-.06, t+w+.06, slot, th=.012, bolts=(3, 2), r=.013); patch(m, S, z0-.02, z1+.02, t-w-.02, t+w+.02, BLACK, th=.0135, bolts=None, wear=0)
    for z in np.linspace(z0+.02, z1-.02, n):
        p, nn = S(z, t, .035); c = np.linalg.norm(S(z, t+w)[0]-S(z, t-w)[0]); u = unit(S(z, t+.1)[0]-S(z, t-.1)[0]); R = np.stack([u, nn, np.cross(u, nn)], 1) @ RX(-32); box(m, p, (c, .012, .075), slot, b=.003, R=R)

def transom(m, H, slot=STEEL, lamps=True, num=True, w=.8, vent=True):
    """Bolted rear bulkhead: the face rivals see most."""
    cx, wb, wt, y0, y1, *_ = H.sec(H.z1); z = H.z1+.02; ww = min(wb, wt)*w; hh = (y1-y0)
    if low(): return
    box(m, (cx, (y0+y1)/2+hh*.08, z+.012), (ww*2, hh*.62, .04), PAINT if num else slot, b=.012, num=num)
    for sx in (-1, 1):
        for sy in (-.17, .33): bolt(m, A(cx+sx*(ww-.05), (y0+y1)/2+hh*sy, z+.03), A(0, 0, 1), .022)
        if lamps: box(m, (cx+sx*(ww-.12), y0+hh*.14, z+.03), (.17, .06, .06), STEEL, b=.01); box(m, (cx+sx*(ww-.12), y0+hh*.14, z+.055), (.13, .035, .03), G_TAIL, b=.006)
    if vent:
        for i in range(5): box(m, (cx-.2+i*.1, y0+hh*.12, z+.02), (.03, .09, .03), BLACK, b=.004)
    tube(m, [(cx-.07, y0+.02, z), (cx-.07, y0-.04, z+.10), (cx+.07, y0-.04, z+.10), (cx+.07, y0+.02, z)], .02, BRIGHT, n=6, curve=3)

def headlamps(m, H, z, ts=(-.62, .62), r=.055, face="T"):
    for t in ts:
        p, n = H.surf(face)(z, t, .015); d = unit(A(0, .1, -1)); tube(m, [p+A(0, 0, .16), p+A(0, .02, 0)], r*1.25, STEEL, n=10, curve=0); tube(m, [p+A(0, .02, .02), p+A(0, .02, -.012)], r, G_LAMP, n=10, curve=0)

def flap(b, name, hinge, w, l, R=None, slot=TRIM):
    """Air brake plate. The node pivots at its leading edge and lifts about X."""
    m = b[name]; R = np.eye(3) if R is None else R; h = A(*hinge); b.pivots[name] = h
    box(m, h + R @ A(0, .018, l/2), (w, .03, l), slot, b=.008, R=R)
    if low(): return
    box(m, h + R @ A(0, .037, l*.55), (w*.6, .02, l*.5), HAZARD, b=.005, R=R)
    for s in (-1, 1): tube(m, [h + R @ A(s*w*.42-.05, .015, 0), h + R @ A(s*w*.42+.05, .015, 0)], .026, STEEL, n=8, curve=0); box(m, h + R @ A(s*w*.3, .036, l*.12), (.05, .02, .14), STEEL, b=.005, R=R)

def mast(b, base, h=1.5, discs=5, r=.17, ring=.27, slot=ACCENT):
    """Coil mast: insulator stack, windings, corona ring."""
    m = b["Mast"]; x, y, z = base; Q = RX(-90); y1 = y+h
    box(m, (x, y+.05, z), (.44, .14, .44), STEEL, b=.03)
    for sx in (-1, 1):
        for sz in (-1, 1): bolt(m, A(x+sx*.17, y+.12, z+sz*.17), A(0, 1, 0), .024); tube(m, [(x+sx*.17, y+.1, z+sz*.17), (x+sx*.07, y+h*.32, z+sz*.07)], .017, STEEL, n=5, curve=0)
    pr, sl = [(0, .0), (.075, .0)], [STEEL, STEEL]
    for i in range(discs):
        q = .20+i*(h*.42/discs); k = r*(1-.07*i); pr += [(.07, q), (k, q+.02), (k*1.02, q+.045), (.085, q+.075)]; sl += [slot if i % 2 else BONE]*3 + [RUBBER]
    pr += [(.05, .2+h*.45), (.045, h-.08), (.09, h-.06), (.09, h), (0, h)]; sl += [BRIGHT, STEEL, BRIGHT, BRIGHT, BRIGHT]
    lathe(m, pr, (x, y, z), sl, n=18, R=Q, wear=[.2]*len(pr), closed=False)
    for i in range(4 if not low() else 1): torus(m, (x, y+h*.62+i*.055, z), .088, .024, G_MAST, n=18, k=6)
    torus(m, (x, y1+ring*.72, z), ring, .032, BRIGHT, axis=(0, 0, 1), n=30, k=8); box(m, (x, y1+.02, z), (.1, .1, .08), STEEL, b=.015)
    for a in (35, 145): d = A(math.cos(math.radians(a)), math.sin(math.radians(a)), 0); tube(m, [A(x, y1, z), A(x, y1+ring*.72, z)+d*ring], .012, STEEL, n=5, curve=0)
    hoses(m, (x+.12, y+.06, z+.16), (x+.30, y-.12, z+.55), n=2, sag=.10, r=.022, spread=.07, slots=(G_MAST, RUBBER)); b.markers["Mast_Tip"] = (A(x, y1+ring*.72, z), .3)

def skids(b, x, z0, z1, y=-1.18, cx=0., top=-.30, w=.13, legs=(-.9, 1.1)):
    """Long planks with turned-up tips and sprung legs."""
    m = b["Skids"]
    for s in (-1, 1):
        X = cx+s*x; path = [(z0-.55, y+.30), (z0-.40, y+.12), (z0-.18, y+.02), (z0+.1, y), (z1-.2, y), (z1, y+.03)]; V, F, W = [], [], []
        for i, (z, yy) in enumerate(path):
            ww = w*(.55 if i == 0 else .85 if i == 1 else 1); V += [(X-ww, yy+.02, z), (X-ww*.85, yy+.045, z), (X+ww*.85, yy+.045, z), (X+ww, yy+.02, z), (X+ww*.6, yy-.03, z), (X-ww*.6, yy-.03, z)]
        for i in range(len(path)-1): F += [(i*6+j, i*6+(j+1) % 6, i*6+6+(j+1) % 6, i*6+6+j) for j in range(6)]; W += [.8, 0, .8, .4, 0, .4]
        k = (len(path)-1)*6; F += [(0, 1, 2, 3, 4, 5), tuple(range(k, k+6))[::-1]]; W += [1, 1]
        m.add(V, F, BONE, W, smooth=30)
        for zz in legs:
            tube(m, [(X, y+.04, zz-.12), (cx+s*(x-.16), top, zz+.1)], .034, STEEL, n=8, curve=0); tube(m, [(X, y+.04, zz+.2), (cx+s*(x-.16), top, zz+.1)], .022, BRIGHT, n=6, curve=0); box(m, (X, y+.06, zz+.03), (.12, .06, .42), STEEL, b=.012)
