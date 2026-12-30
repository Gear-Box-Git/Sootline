"""Yard 9: the workshop, its front at night and the skyline behind it. Modelled with the craft kit, lit and baked in Cycles.

Run: /opt/tools/bvenv/bin/python -I tools/art/yard.py [--samples n] [--size n] [--nobake]
Writes game/assets/models/yard/yard.glb and light_in.png, light_out.png.
Godot space: +Y up, the craft stands at the origin with its nose to the door (-Z). Floor is y = 0. Metres.
Vertex colour: rgb = square root of linear paint, a = rust. UV1 = metres. UV2 = lightmap, except in Far and Lamps, where x = glow.
The big lamp over the craft is a real light in the game, so the craft throws a real shadow. Here it only gives its bounce.
"""
import json, os, struct, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from craft_kit import *
OUT = os.path.join(HERE, "..", "..", "game", "assets", "models", "yard"); os.makedirs(OUT, exist_ok=True)
opt = lambda k, d: int(sys.argv[sys.argv.index(k)+1]) if k in sys.argv else d
rnd = np.random.default_rng(9)
def lin(h): c = [int(h[i:i+2], 16)/255 for i in (0, 2, 4)]; return [x/12.92 if x < .04045 else ((x+.055)/1.055)**2.4 for x in c]

PAL = []; NAMES = {}
def col(name, hexa, rust=.35): NAMES[name] = len(PAL); PAL.append((lin(hexa), rust))
for n, h, r in [("floor", "9a9182", .30), ("sheet", "7d6446", .62), ("sheet2", "6c5a45", .75), ("girder", "8f3418", .48), ("pipe", "93491f", .55), ("steel", "565049", .45), ("dark", "2a2622", .3), ("wood", "7d603d", .12),
    ("red", "a5311c", .30), ("teal", "2f6660", .30), ("yellow", "cf972a", .30), ("cream", "d3c7ac", .32), ("green", "6f8f72", .32), ("blue", "3f688c", .30), ("orange", "c06a22", .34), ("rubber", "1b1917", 0), ("glass", "20282a", 0), ("brass", "a37b3a", .15),
    ("canvas", "7a7259", .1), ("asphalt", "35322e", .12), ("brick", "5b4335", .15), ("roof", "4a3f36", .7), ("black", "0c0b0a", 0), ("paper", "c9bd9f", .05), ("copper", "a8562a", .1), ("tower", "2b2723", .3), ("win", "ffbf6a", 0), ("wincold", "bcd0d8", 0), ("lamp", "ffd9a0", 0), ("tube", "d6ecec", 0), ("ember", "ff6a24", 0), ("flare", "ff9a3a", 0), ("beacon", "ff3018", 0)]: col(n, h, r)
C = NAMES
GLOW = {C["win"]: 1.0, C["wincold"]: .8, C["lamp"]: 9., C["tube"]: 5., C["ember"]: 5., C["flare"]: 7., C["beacon"]: 5.}
def cyl(m, a, b, r, c, n=14, r2=None):
    a, b = A(*a), A(*b); d = b-a; L = np.linalg.norm(d); z = unit(d); x = unit(np.cross((0, 1, 0) if abs(z[1]) < .9 else (1, 0, 0), z)); R = np.stack([x, np.cross(z, x), z], 1); r2 = r if r2 is None else r2; e = min(.015, r*.2)
    lathe(m, [(0, 0), (r-e, 0), (r, e), (r2, L-e), (r2-e, L), (0, L)], a, c, n=n, R=R)
def beam(m, a, b, w, h, c, bev=.006):
    a, b = A(*a), A(*b); z = unit(b-a); x = unit(np.cross((0, 1, 0) if abs(z[1]) < .98 else (1, 0, 0), z)); box(m, (a+b)/2, (w, h, np.linalg.norm(b-a)), c, b=bev, R=np.stack([x, np.cross(z, x), z], 1))
def ibeam(m, a, b, w, h, c, side=(0, 0, 1)):
    """I section. side is the flange direction."""
    a, b = A(*a), A(*b); z = unit(b-a); x = unit(np.cross(side, z)); s = np.cross(z, x); L = np.linalg.norm(b-a); R = np.stack([x, s, z], 1); mid = (a+b)/2
    box(m, mid, (.04, h, L), c, b=.004, R=R); [box(m, mid + s*k*(h/2), (w, .04, L), c, b=.006, R=R) for k in (-1, 1)]
def sheet(m, O, U, V, w, h, c, inward, pitch=.42, depth=.055, rows=1, gap=()):
    """Ribbed sheet. gap: rectangles (u0, u1, v0, v1) left open."""
    U, V, N = unit(U), unit(V), unit(inward); us = [0.]; 
    x = 0.; prof = []
    while x < w-1e-6:
        for du, d in ((0, 0), (.20, 0), (.20+.055, 1), (.42-.055, 1)): 
            if x+du < w: prof.append((x+du, d*depth))
        x += pitch
    prof.append((w, 0)); vs = np.linspace(0, h, rows+1)
    cuts = sorted(set([0, h] + list(vs) + [v for g in gap for v in g[2:]]))
    for v0, v1 in zip(cuts[:-1], cuts[1:]):
        P, F = [], []
        for u, d in prof: P += [A(*O)+U*u+V*v0+N*d, A(*O)+U*u+V*v1+N*d]
        for i in range(len(prof)-1):
            um = (prof[i][0]+prof[i+1][0])/2
            if any(g[0] < um < g[1] and g[2] <= v0+.001 and v1-.001 <= g[3] for g in gap): continue
            F.append((2*i, 2*i+2, 2*i+3, 2*i+1))
        if F: m.add(P, F, c, 0, smooth=10, orient=N)
def pipe(m, pts, r, c, curve=6, clamps=True): tube(m, pts, r, c, n=10, curve=curve)
def crate(m, at, s, c, yaw=0, lid=None):
    R = RY(yaw); box(m, A(*at)+A(0, s[1]/2, 0), s, c, b=.015, R=R)
    for k in (-1, 1): box(m, A(*at)+R@A(k*s[0]*.36, s[1]/2, 0), (.05, s[1]+.012, s[2]+.02), lid if lid is not None else C["steel"], b=.004, R=R)
def drum(m, at, c, r=.29, h=.88, tilt=None):
    R = RX(-90) if tilt is None else tilt; lathe(m, [(0, .02), (r-.03, .02), (r, 0), (r, .27*h), (r+.018, .30*h), (r, .33*h), (r, .63*h), (r+.018, .66*h), (r, .69*h), (r, h), (r-.03, h-.02), (0, h-.02)], at, c, n=22, R=R)
def tyre(m, at, r=.42, axis=(0, 1, 0)): torus(m, at, r, .14, C["rubber"], axis=axis, n=24, k=8); torus(m, at, r-.12, .05, C["steel"], axis=axis, n=20, k=5)
def fan(m, at, r, R, n=9):
    lathe(m, [(r-.06, 0), (r, .02), (r, .24), (r-.06, .26)], at, C["dark"], n=26, R=R); lathe(m, [(0, -.05), (.07, 0), (.08, .2), (0, .2)], at, C["cream"], n=12, R=R)
    for i in range(n): a = i/n*TAU; d = R@A(math.cos(a), math.sin(a), 0); t = R@A(-math.sin(a), math.cos(a), .7); p = A(*at)+R@A(0, 0, .12); m.add([p+d*.07-t*.03, p+d*(r-.07)-t*.09, p+d*(r-.07)+t*.09, p+d*.07+t*.03], [(0, 1, 2, 3), (3, 2, 1, 0)], C["steel"], .3, orient=None)

X, Z0, Z1, EAVE, RIDGE = 11., -9., 9., 6.8, 9.
DOOR = 5.0; DOORH = 5.0
FRAMES = [-9, -4.5, 0, 4.5, 9]

def shed(m):
    # floor: slabs with open joints, so the bake finds the cracks
    for ix in range(5):
        for iz in range(4):
            w, d = 2*X/5, (Z1-Z0)/4; box(m, (-X+w*(ix+.5), -.10+rnd.uniform(-.006, .006), Z0+d*(iz+.5)), (w-.025, .2, d-.025), C["floor"], b=.012)
    sheet(m, (-X, 0, Z1), (1, 0, 0), (0, 1, 0), 2*X, EAVE, C["sheet"], (0, 0, -1), rows=2)
    sheet(m, (-X, 0, Z0), (0, 0, 1), (0, 1, 0), Z1-Z0, EAVE, C["sheet2"], (1, 0, 0), rows=2, gap=[(2.0, 6.8, 5.0, 6.2), (11.2, 16.0, 5.0, 6.2)])
    sheet(m, (X, 0, Z0), (0, 0, 1), (0, 1, 0), Z1-Z0, EAVE, C["sheet"], (-1, 0, 0), rows=2, gap=[(2.0, 6.8, 5.0, 6.2), (11.2, 16.0, 5.0, 6.2)])
    sheet(m, (-X, 0, Z0), (1, 0, 0), (0, 1, 0), 2*X, EAVE, C["sheet2"], (0, 0, 1), rows=2, gap=[(X-DOOR, X+DOOR, 0, DOORH)])
    L = math.hypot(X, RIDGE-EAVE)
    for s in (-1, 1): sheet(m, (s*X, EAVE, Z0), (0, 0, 1), (-s*X, RIDGE-EAVE, 0), Z1-Z0, L, C["roof"], (0, -1, 0), pitch=.42, rows=2)
    for z in (Z0+.01, Z1-.01): m.add([(-X, EAVE, z), (X, EAVE, z), (0, RIDGE, z)], [(0, 1, 2)], C["sheet2"], 0, orient=(0, 0, 1 if z < 0 else -1))
    for z in FRAMES:
        zz = min(max(z, Z0+.2), Z1-.2)
        for s in (-1, 1):
            ibeam(m, (s*(X-.22), 0, zz), (s*(X-.22), EAVE, zz), .26, .34, C["girder"], side=(1, 0, 0)); box(m, (s*(X-.22), .03, zz), (.55, .06, .45), C["steel"], b=.01)
            ibeam(m, (s*(X-.2), EAVE-.15, zz), (0, RIDGE-.25, zz), .20, .22, C["girder"], side=(0, 1, 0)); beam(m, (s*(X-.35), EAVE-1.3, zz), (s*(X-1.7), EAVE-.05, zz), .10, .10, C["girder"])
        beam(m, (-X+.2, EAVE-.12, zz), (X-.2, EAVE-.12, zz), .16, .20, C["girder"])
        for i in range(-5, 6):
            x0, x1 = i*1.8, (i+.5)*1.8; top = lambda x: RIDGE-.3-(RIDGE-EAVE)*abs(x)/X
            beam(m, (x0, EAVE-.05, zz), (x0, top(x0), zz), .07, .07, C["girder"]); 
            if abs(i) < 5: beam(m, (x0, EAVE-.05, zz), (x0+(1.8 if i >= 0 else -1.8), top(x0+1.8), zz), .06, .06, C["girder"])
    for s in (-1, 1):
        for y in (1.5, 3.2, 4.9): beam(m, (s*(X-.07), y, Z0), (s*(X-.07), y, Z1), .10, .12, C["girder"])
    for y in (2.6, 5.0): beam(m, (-X, y, Z1-.08), (X, y, Z1-.08), .10, .14, C["girder"])
    for x in (-6.6, -2.2, 2.2, 6.6): ibeam(m, (x, 0, Z1-.24), (x, EAVE, Z1-.24), .28, .32, C["girder"], side=(0, 0, 1))
    # door posts and header
    for s in (-1, 1): ibeam(m, (s*DOOR, 0, Z0+.12), (s*DOOR, DOORH+.2, Z0+.12), .24, .3, C["girder"], side=(1, 0, 0))
    ibeam(m, (-DOOR-.4, DOORH+.15, Z0+.12), (DOOR+.4, DOORH+.15, Z0+.12), .26, .34, C["girder"], side=(0, 1, 0))
    # high windows: bars and dirty panes
    for s in (-1, 1):
        for z0, z1 in ((-7, -2.2), (2.2, 7)):
            for k in range(7): z = z0+(z1-z0)*k/6; beam(m, (s*(X-.02), 5.0, z), (s*(X-.02), 6.2, z), .05, .05, C["steel"])
            for y in (5.0, 5.6, 6.2): beam(m, (s*(X-.02), y, z0), (s*(X-.02), y, z1), .05, .05, C["steel"])

def crane(m):
    ibeam(m, (-X+.4, 6.05, 2.0), (X-.4, 6.05, 2.0), .30, .42, C["yellow"], side=(0, 1, 0))
    for s in (-1, 1):
        ibeam(m, (s*(X-.55), 5.72, Z0+.3), (s*(X-.55), 5.72, Z1-.3), .22, .26, C["girder"], side=(0, 1, 0)); box(m, (s*(X-.6), 5.98, 2.0), (.5, .22, 1.5), C["yellow"], b=.03)
        for z in (1.45, 2.55): cyl(m, (s*(X-.72), 5.9, z), (s*(X-.42), 5.9, z), .11, C["dark"])
    box(m, (-1.2, 5.70, 2.0), (.85, .34, .55), C["yellow"], b=.03); cyl(m, (-1.62, 5.62, 2.0), (-.78, 5.62, 2.0), .17, C["dark"]); box(m, (-1.85, 5.66, 2.0), (.42, .30, .34), C["steel"], b=.03)
    for k in (-.42, .18): cyl(m, (-1.2+k, 5.98, 1.80), (-1.2+k, 5.98, 2.20), .10, C["steel"])

def shelves(m, x0, x1, z, seed):
    r = np.random.default_rng(seed); cols = [C[c] for c in ("red", "teal", "yellow", "cream", "green", "blue", "orange", "red", "teal", "brass", "steel")]
    for x in np.arange(x0, x1+.01, (x1-x0)/2):
        for d in (-.32, .32): beam(m, (x, 0, z+d), (x, 4.15, z+d), .06, .06, C["steel"])
        for y in (.5, 2.2): beam(m, (x, y, z-.3), (x, y+1.2, z+.3), .035, .035, C["steel"])
    for y in (.35, 1.35, 2.35, 3.35):
        box(m, ((x0+x1)/2, y, z), (x1-x0+.1, .06, .74), C["wood"], b=.008); x = x0+.22
        while x < x1-.3:
            k = r.random(); c = cols[r.integers(len(cols))]; w = r.uniform(.22, .48); zz = z+r.uniform(-.06, .06)
            if k < .30: crate(m, (x+w/2, y+.03, zz), (w, r.uniform(.2, .5), .44), c, yaw=r.uniform(-9, 9))
            elif k < .46: h = r.uniform(.28, .55); cyl(m, (x+w/2, y+.03, zz), (x+w/2, y+.03+h, zz), w*.42, c, n=16)
            elif k < .58: cyl(m, (x+.02, y+.03+w*.42, zz), (x+w*1.4, y+.03+w*.42, zz), w*.40, c, n=18, r2=w*.30); w *= 1.4
            elif k < .70: fan(m, (x+w*.6, y+.05+w*.6, zz-.16), w*.6, np.eye(3)); w *= 1.2
            elif k < .82: [torus(m, (x+w/2, y+.10+i*.13, zz), w*.40, .06, c if i % 2 else C["copper"], n=20, k=6) for i in range(r.integers(1, 4))]
            elif k < .92: [box(m, (x+w/2, y+.06+i*.05, zz+r.uniform(-.03, .03)), (w, .045, .5), cols[r.integers(len(cols))], b=.006, R=RY(r.uniform(-7, 7))) for i in range(r.integers(2, 6))]
            else: lathe(m, [(0, 0), (.13, 0), (.15, .03), (.15, .22), (.05, .32), (.05, .37), (0, .37)], (x+w/2, y+.03, zz), c, n=16, R=RX(-90))
            x += w+r.uniform(.05, .16)

def bench(m):
    """Marl's bench along the -X wall: vice, kettle on a ring, mugs, radio, ledger, tools on a board."""
    x, z0, z1 = -X+.85, -1.2, 5.2; box(m, (x, .92, (z0+z1)/2), (.95, .09, z1-z0), C["wood"], b=.012)
    for z in np.linspace(z0+.15, z1-.15, 4): [beam(m, (x+d, 0, z), (x+d, .9, z), .09, .09, C["wood"]) for d in (-.36, .36)]
    box(m, (x, .30, (z0+z1)/2), (.8, .05, z1-z0-.2), C["wood"], b=.01); [crate(m, (x, .33, z0+.6+i*1.1), (.6, .36, .7), C[c], yaw=rnd.uniform(-8, 8)) for i, c in enumerate(("teal", "steel", "red", "yellow", "steel"))]
    box(m, (-X+.12, 2.25, 2.2), (.05, 1.5, 4.6), C["wood"], b=.01)
    for i in range(16): z = .15+i*.27; h = rnd.uniform(.3, .75); y = 2.7; beam(m, (-X+.19, y, z), (-X+.19, y-h, z), .035, .05, C["steel"]); box(m, (-X+.19, y-h, z), (.05, .12, .13), C[("steel", "red", "yellow", "dark")[i % 4]], b=.01)
    box(m, (x+.22, 1.10, z0+.5), (.24, .22, .30), C["blue"], b=.03); box(m, (x+.42, 1.17, z0+.5), (.07, .12, .34), C["steel"], b=.01); cyl(m, (x+.45, 1.10, z0+.5), (x+.72, 1.10, z0+.5), .025, C["steel"])
    # kettle, squat and enamelled
    k = (x+.05, .965, 3.2); box(m, (k[0], 1.0, k[2]), (.42, .07, .42), C["dark"], b=.01); lathe(m, [(0, 0), (.17, 0), (.20, .04), (.19, .14), (.11, .24), (.05, .26), (.03, .30), (0, .30)], (k[0], 1.04, k[2]), C["teal"], n=22, R=RX(-90)); tube(m, [(k[0]+.16, 1.12, k[2]), (k[0]+.26, 1.20, k[2]), (k[0]+.31, 1.30, k[2])], .03, C["teal"], n=8); tube(m, [(k[0]-.13, 1.24, k[2]), (k[0]-.10, 1.42, k[2]), (k[0]+.10, 1.42, k[2]), (k[0]+.13, 1.24, k[2])], .014, C["dark"], n=6)
    for i, c in enumerate(("cream", "red", "blue")): lathe(m, [(0, 0), (.045, 0), (.05, .1), (.042, .1), (.04, .02), (0, .02)], (x+.18+.05*i, .965, 3.62+i*.16), C[c], n=14, R=RX(-90))
    box(m, (x-.1, 1.12, 4.45), (.24, .30, .52), C["brass"], b=.03); [cyl(m, (x+.03, 1.12, 4.33+d), (x+.05, 1.12, 4.33+d), .09, C["dark"]) for d in (0, .24)]; cyl(m, (x-.1, 1.26, 4.65), (x-.25, 1.95, 4.78), .008, C["steel"], n=5)
    box(m, (x+.15, .985, 1.9), (.34, .04, .46), C["red"], b=.006, R=RY(12)); box(m, (x+.15, 1.01, 1.9), (.31, .02, .43), C["paper"], b=.003, R=RY(12))
    for i in range(3): torus(m, (x-.05, 1.0+i*.055, .9), .15, .03, C["copper"], n=20, k=6)

def clutter(m):
    for x, z, c in ((8.9, 6.9, "red"), (9.55, 6.3, "teal"), (9.5, 7.4, "steel"), (8.2, 7.6, "yellow")): drum(m, (x, 0, z), C[c])
    drum(m, (9.1, .88, 7.0), C["orange"]); drum(m, (6.9, .30, 7.5), C["blue"], tilt=RY(80))
    for i in range(4): tyre(m, (-9.6, .14+i*.27, -5.0), .50)
    tyre(m, (-9.1, .42, -3.7), .44, axis=(1, .15, .3))
    # gas bottles on a trolley, by the welder
    for x, c in ((-5.2, "red"), (-4.86, "steel")): lathe(m, [(0, 0), (.14, 0), (.15, .03), (.15, 1.22), (.10, 1.36), (.04, 1.40), (.04, 1.50), (0, 1.5)], (x, .12, 3.3), C[c], n=18, R=RX(-90))
    box(m, (-5.03, .09, 3.3), (.8, .05, .42), C["dark"], b=.01); [cyl(m, (-5.03+s*.44, .14, 3.32), (-5.03+s*.36, .14, 3.32), .14, C["rubber"]) for s in (-1, 1)]; beam(m, (-5.4, .1, 3.52), (-5.4, 1.35, 3.62), .035, .035, C["dark"]); beam(m, (-4.66, .1, 3.52), (-4.66, 1.35, 3.62), .035, .035, C["dark"]); beam(m, (-5.4, 1.35, 3.62), (-4.66, 1.35, 3.62), .035, .035, C["dark"])
    tube(m, [(-5.2, 1.6, 3.3), (-5.0, 1.3, 2.9), (-4.6, .3, 2.6), (-4.0, .03, 2.5), (-3.4, .03, 2.0), (-3.3, .03, 1.3), (-2.9, .03, 1.1)], .016, C["red"], n=6, curve=8); tube(m, [(-4.86, 1.6, 3.3), (-4.7, 1.2, 2.8), (-4.4, .2, 2.4), (-3.8, .03, 2.2), (-3.2, .03, 1.7), (-2.9, .03, 1.15)], .016, C["dark"], n=6, curve=8)
    # tool chest on wheels
    box(m, (3.1, .62, 3.0), (.95, .95, .55), C["red"], b=.02, R=RY(-24)); R = RY(-24)
    for i in range(5): box(m, A(3.1, .28+i*.18, 3.0)+R@A(0, 0, -.285), (.86, .15, .02), C["red"], b=.008, R=R); box(m, A(3.1, .31+i*.18, 3.0)+R@A(0, 0, -.31), (.5, .025, .03), C["steel"], b=.005, R=R)
    for a in (-.4, .4): cyl(m, A(3.1, .08, 3.0)+R@A(a, 0, -.2), A(3.1, .08, 3.0)+R@A(a+.05, 0, -.2), .08, C["rubber"])
    box(m, A(3.1, 1.13, 3.0), (.5, .07, .3), C["steel"], b=.01, R=RY(5)); cyl(m, (2.95, 1.17, 3.0), (3.35, 1.17, 2.9), .03, C["steel"])
    # spare turbine on a stand, panels against the wall, girders on the floor
    cyl(m, (6.0, 1.15, 4.2), (6.6, 1.15, 5.7), .52, C["green"], n=26, r2=.42); fan(m, (5.93, 1.15, 4.05), .60, RY(22)); [beam(m, (6.0+a, 0, 4.4+b), (6.25, .8, 4.9), .09, .09, C["yellow"]) for a in (-.4, .8) for b in (-.1, 1.1)]
    for i, c in enumerate(("cream", "red", "sheet", "teal")): box(m, (3.6+i*.55, .95-i*.05, Z1-.62-i*.07), (1.3, 1.9-i*.1, .035), C[c], b=.006, R=RX(9)@RZ(rnd.uniform(-4, 4)))
    for i in range(3): beam(m, (10.0, .1+.0*i, -6.5+i*.26), (6.6, .1, -7.3+i*.26), .16, .16, C["girder"])
    # stove, for the winter and the kettle's understudy
    lathe(m, [(0, 0), (.34, 0), (.36, .05), (.36, .85), (.30, .95), (.10, .98), (.10, 1.0), (0, 1.0)], (8.3, .18, 1.6), C["dark"], n=22, R=RX(-90)); [beam(m, (8.3+.25*math.cos(a), 0, 1.6+.25*math.sin(a)), (8.3+.25*math.cos(a), .2, 1.6+.25*math.sin(a)), .05, .05, C["dark"]) for a in (.8, 2.4, 3.9, 5.5)]; pipe(m, [(8.3, 1.1, 1.6), (8.3, 4.6, 1.6), (8.6, 5.3, 1.6), (10.9, 5.6, 1.6)], .10, C["pipe"], curve=8)
    box(m, (6.9, .45, 1.5), (.55, .06, .55), C["canvas"], b=.02, R=RY(20)); [beam(m, (6.9+a, 0, 1.5+b), (6.9+a*.8, .43, 1.5+b*.8), .04, .04, C["steel"]) for a in (-.24, .24) for b in (-.24, .24)]; crate(m, (7.2, 0, .5), (.6, .42, .45), C["wood"], yaw=14)
    # electrics
    box(m, (2.2, 1.9, Z1-.50), (.62, .9, .22), C["steel"], b=.02); box(m, (2.2, 2.0, Z1-.63), (.2, .3, .05), C["yellow"], b=.01); pipe(m, [(2.2, 2.35, Z1-.45), (2.2, 5.9, Z1-.45)], .04, C["steel"], curve=0); box(m, (-1.0, 1.8, Z1-.44), (.9, 1.3, .04), C["wood"], b=.01)
    r2 = np.random.default_rng(4)
    for i in range(9): box(m, (-1.0+r2.uniform(-.34, .34), 1.8+r2.uniform(-.5, .5), Z1-.47), (r2.uniform(.14, .26), r2.uniform(.18, .3), .006), C[("paper", "cream", "yellow", "red")[i % 4]], b=0, R=RZ(r2.uniform(-12, 12)))

def pipes(m):
    for k, (y, r, c) in enumerate(((5.45, .17, "pipe"), (5.05, .10, "steel"), (4.75, .07, "pipe"))):
        pipe(m, [(-X+.3, y, Z1-.55), (X-.6, y, Z1-.55)], r, C[c], curve=0); pipe(m, [(X-.55, y, Z1-.6), (X-.55, y, Z0+.4)], r, C[c], curve=0)
        for x in np.arange(-9, 10, 3): lathe(m, [(r, -.05), (r+.05, -.05), (r+.05, .05), (r, .05)], (x, y, Z1-.55), C["steel"], n=16, R=RY(90))
    pipe(m, [(4.4, 5.45, Z1-.55), (4.4, 3.0, Z1-.55), (4.4, 2.6, Z1-.7), (4.4, 1.2, Z1-.7), (4.4, 0, Z1-.7)], .11, C["pipe"]); torus(m, (4.4, 2.0, Z1-.92), .17, .025, C["red"], axis=(0, 0, 1)); cyl(m, (4.4, 2.0, Z1-.92), (4.4, 2.0, Z1-.7), .025, C["steel"])
    for a, b, s in (((-10.6, 5.6, 7.5), (-3.2, 6.6, 4.5), .9), ((-3.2, 6.6, 4.5), (5.5, 6.6, 4.5), 1.3), ((5.5, 6.6, 4.5), (10.6, 5.6, -2), 1.0), ((-8, 6.6, -4.5), (3, 6.6, -4.5), 1.1), ((3, 6.6, -4.5), (10.6, 5.2, 3), 1.4)): tube(m, [A(*a)*(1-t)+A(*b)*t - A(0, 4*s*t*(1-t), 0) for t in np.linspace(0, 1, 9)], .022, C["rubber"], n=6, curve=2)
    for x, y0, z in ((-6.2, 3.4, 4.5), (6.8, 2.9, 0.), (7.1, 3.6, 0.)):   # chains
        for i in range(int((6.6-y0)/.12)): torus(m, (x, 6.6-i*.12, z), .045, .014, C["steel"], axis=(1, 0, 0) if i % 2 else (0, 0, 1), n=10, k=5)
        torus(m, (x, y0-.02, z), .09, .022, C["steel"], axis=(0, 0, 1), n=14, k=6, arc=(-2.2, 2.4))

def blocks(m):
    for x, z, w in ((0, -1.95, 1.5), (0, .55, 1.9), (-.9, 1.9, .62), (.8, 1.9, .62)):
        box(m, (x, .09, z), (w, .17, .34), C["wood"], b=.012, R=RY(rnd.uniform(-3, 3))); box(m, (x, .255, z), (w*.96, .15, .30), C["wood"], b=.012, R=RY(rnd.uniform(-4, 4))); box(m, (x, .365, z), (w*.9, .07, .34), C["yellow"], b=.012, R=RY(rnd.uniform(-3, 3)))
    beam(m, (-2.12, 0, .17), (-2.12, .56, .17), .09, .09, C["steel"]); box(m, (-2.12, .03, .17), (.42, .06, .42), C["yellow"], b=.02); box(m, (-2.12, .58, .17), (.34, .05, .34), C["steel"], b=.01)

def lamps(m):
    for p in LAMPS:
        x, y, z = p["at"]
        if p["look"] == "shade": lathe(m, [(.12, .30), (.16, .28), (.46, .02), (.48, 0), (.45, 0), (.13, .25), (.10, .27)], (x, y, z), C["teal"], n=26, R=RX(-90)); lathe(m, [(0, -.02), (.09, .02), (.11, .10), (.07, .18), (0, .18)], (x, y, z), C["lamp"], n=16, R=RX(-90)); tube(m, [(x, y+.28, z), (x, p.get("top", 6.55), z)], .016, C["rubber"], n=5, curve=0)
        if p["look"] == "tube": R = RY(p.get("yaw", 0)); box(m, (x, y+.09, z), (1.5, .06, .16), C["steel"], b=.01, R=R); cyl(m, A(x, y, z)+R@A(-.68, 0, 0), A(x, y, z)+R@A(.68, 0, 0), .028, C["tube"], n=10)

# at, colour, watts, size, what it looks like. key = a real light in the game, so only its bounce is baked
LAMPS = [dict(at=(-1.6, 5.3, -1.4), rgb=(1, .70, .40), w=900, size=.5, look="shade", key=True), dict(at=(-9.4, 3.3, 2.4), rgb=(1, .66, .34), w=150, size=.4, look="shade"), dict(at=(-6.0, 4.75, Z1-1.35), rgb=(1, .74, .46), w=120, size=1.2, look="tube"),
         dict(at=(7.3, 4.3, 3.2), rgb=(1, .62, .30), w=130, size=.4, look="shade"), dict(at=(5.2, 4.3, -5.6), rgb=(.62, .86, .84), w=70, size=1.2, look="tube", yaw=90)]

def front(m):
    """The street side: facade, sliding doors, yard ground, drums, fence."""
    sheet(m, (-X, 0, Z0-.06), (1, 0, 0), (0, 1, 0), 2*X, EAVE, C["sheet"], (0, 0, -1), rows=2, gap=[(X-DOOR, X+DOOR, 0, DOORH)])
    m.add([(-X, EAVE, Z0-.06), (X, EAVE, Z0-.06), (0, RIDGE, Z0-.06)], [(0, 1, 2)], C["sheet2"], 0, orient=(0, 0, -1))
    for s in (-1, 1):
        ibeam(m, (s*(X+.02), 0, Z0-.14), (s*(X+.02), EAVE, Z0-.14), .3, .3, C["girder"], side=(1, 0, 0)); beam(m, (s*(X+.35), EAVE-.12, Z0-.28), (0, RIDGE+.0, Z0-.28), .16, .24, C["girder"]); o = s*(DOOR+2.4)
        sheet(m, (o-2.45, .12, Z0-.34), (1, 0, 0), (0, 1, 0), 4.9, DOORH+.05, C["teal"] if s < 0 else C["sheet2"], (0, 0, -1), pitch=.42, rows=1)
        for x in (-2.45, 0, 2.45): beam(m, (o+x, .08, Z0-.38), (o+x, DOORH+.2, Z0-.38), .12, .07, C["girder"])
        for y in (.14, 2.6, DOORH+.14): beam(m, (o-2.45, y, Z0-.38), (o+2.45, y, Z0-.38), .07, .14, C["girder"])
        beam(m, (o-2.4, .2, Z0-.39), (o, 2.5, Z0-.39), .05, .08, C["girder"]); beam(m, (o, .2, Z0-.39), (o+2.4, 2.5, Z0-.39), .05, .08, C["girder"])
    ibeam(m, (-X, DOORH+.42, Z0-.3), (X, DOORH+.42, Z0-.3), .2, .26, C["girder"], side=(0, 1, 0))
    for s in (-1, 1): sheet(m, (s*(X+.5), EAVE-.10, Z0-.5), (0, 0, 1), (-s*X, RIDGE-EAVE, 0), Z1-Z0+1, math.hypot(X+.5, RIDGE-EAVE), C["roof"], (0, 1, 0), rows=1)
    for s in (-1, 1): sheet(m, (s*(X+.05), 0, Z0), (0, 0, 1), (0, 1, 0), Z1-Z0, EAVE, C["sheet"], (s, 0, 0), rows=1)
    for ix in range(-4, 4):
        for iz in range(5): box(m, (ix*5+2.5, -.14+rnd.uniform(-.015, .012), Z0-.4-2.6-iz*5.2), (4.97, .2, 5.17), C["asphalt"], b=.02)
    # sign frame, lamp arm
    beam(m, (-3.6, 5.95, Z0-.42), (3.6, 5.95, Z0-.42), .08, .08, C["steel"]); beam(m, (-3.6, 7.62, Z0-.42), (3.6, 7.62, Z0-.42), .08, .08, C["steel"])
    for x in (-3.0, 3.0): beam(m, (x, 5.6, Z0-.3), (x, 7.7, Z0-.42), .07, .07, C["steel"])
    for x in (-1.9, 1.9): tube(m, [(x, 7.7, Z0-.4), (x, 8.05, Z0-.8), (x, 8.0, Z0-1.5)], .03, C["steel"], n=6); lathe(m, [(.05, .16), (.09, .15), (.24, 0), (.22, 0), (.05, .13)], (x, 7.86, Z0-1.5), C["dark"], n=18, R=RX(-90)); lathe(m, [(0, 0), (.06, .03), (.05, .08), (0, .08)], (x, 7.86, Z0-1.5), C["lamp"], n=10, R=RX(-90))
    for x, z, c in ((-6.6, -10.5, "red"), (-7.3, -10.9, "steel"), (-6.95, -11.3, "yellow"), (6.4, -10.6, "teal"), (9.6, -11.2, "steel")): drum(m, (x, -.04, z), C[c])
    for i in range(3): tyre(m, (7.4, .10+i*.27, -10.9), .5)
    crate(m, (8.6, -.04, -10.7), (1.1, .8, .8), C["wood"], yaw=8); crate(m, (8.5, .76, -10.7), (.7, .5, .6), C["blue"], yaw=-14)
    # downpipes, vent stack, tank
    for x in (-X-.12, X+.12): pipe(m, [(x, EAVE-.1, Z0-.45), (x, .1, Z0-.45)], .08, C["pipe"], curve=0)
    cyl(m, (6.4, 7.0, -4), (6.4, 11.6, -4), .32, C["pipe"], n=18); lathe(m, [(.32, 0), (.55, .12), (.50, .16), (0, .5)], (6.4, 11.8, -4), C["steel"], n=18, R=RX(-90))
    # fence and gate posts either side of the camera
    for s in (-1, 1):
        for i in range(9): z = Z0-1-i*2.9; beam(m, (s*16.5, 0, z), (s*16.5, 2.6, z), .10, .10, C["steel"])
        for y in (.5, 1.5, 2.5): beam(m, (s*16.5, y, Z0), (s*16.5, y, Z0-25), .05, .06, C["steel"])
        sheet(m, (s*16.55, 0, Z0-25), (0, 0, 1), (0, 1, 0), 25, 2.2, C["sheet2"], (-s, 0, 0), rows=1)
    for x, z in ((-13.5, -13.), (13.6, -17.)): cyl(m, (x, 0, z), (x, 7.4, z), .10, C["steel"], r2=.07); tube(m, [(x, 7.3, z), (x*.95, 7.6, z), (x*.86, 7.6, z)], .05, C["steel"], n=6); box(m, (x*.85, 7.56, z), (.6, .1, .26), C["steel"], b=.02); box(m, (x*.85, 7.49, z), (.46, .03, .18), C["lamp"], b=0)

def skyline(m):
    r = np.random.default_rng(31)
    def tower(x, z, w, d, h):
        box(m, (x, h/2-6, z), (w, h, d), C["tower"], b=0)
        for face in range(2):       # the sides that look at the yard
            n = int((w if face == 0 else d)/3.0); fl = int(h/3.4)
            for i in range(n):
                for j in range(3, fl):
                    if r.random() > .13: continue
                    ww = r.uniform(1.0, 2.2); a = -.5*(w if face == 0 else d)+(i+.5)*3.0; y = j*3.4-6; sx = -1 if x > 0 else 1
                    p = (x+a, y, z-d/2-.06) if face == 0 else (x+sx*(w/2+.06), y, z+a); s = (ww, 1.2, .02) if face == 0 else (.02, 1.2, ww); box(m, p, s, C["wincold"] if r.random() < .16 else C["win"], b=0)
        if r.random() < .5: beam(m, (x, h-6, z), (x, h+4, z), .3, .3, C["tower"]); box(m, (x, h-1.8, z), (.5, .5, .5), C["beacon"], b=0)
    for i in range(30): x = -150+i*10.3+r.uniform(-3, 3); z = r.uniform(38, 120); tower(x, z, r.uniform(9, 17), r.uniform(9, 16), r.uniform(18, 60)*(1+.35*(abs(x) > 50)))
    for s in (-1, 1):
        for i in range(7): tower(s*r.uniform(42, 62), -52+i*15+r.uniform(-3, 3), r.uniform(12, 18), r.uniform(10, 14), r.uniform(18, 46))
    for x, z, h in ((-46, 70, 52), (28, 95, 66), (62, 60, 46)): cyl(m, (x, -4, z), (x, h, z), 1.7, C["tower"], n=14, r2=1.1)
    for a, b in (((-70, 17, 34), (74, 20, 30)),):    # freight bridge behind the yard
        for y in (0, 4.5): beam(m, A(*a)+A(0, y, 0), A(*b)+A(0, y, 0), .5, .6, C["tower"])
        for i in range(32): t = i/32; p, q = A(*a)*(1-t)+A(*b)*t, A(*a)*(1-t-1/32)+A(*b)*(t+1/32); beam(m, p+A(0, 4.5*(i % 2), 0), q+A(0, 4.5*((i+1) % 2), 0), .3, .3, C["tower"])
        for i in range(5): t = .1+i*.2; p = A(*a)*(1-t)+A(*b)*t; beam(m, p-A(0, 24, 0), p, 1.2, 1.2, C["tower"])
    for (x, z), h in (((-13.5, -13.), 7.4), ((13.6, -17.), 7.4)): pass

def bake(parts, name, size, samples, lights):
    """Lights only, no paint: the game multiplies by its own detailed colours."""
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; m = parts
    P = m.P.reshape(-1, 3, 3); S = m.S[::3]; me = bpy.data.meshes.new(name); V = P.reshape(-1, 3)[:, [0, 2, 1]]*A(1, -1, 1); key = np.round(V*1000).astype(np.int64); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.ravel()
    F = inv.reshape(-1, 3); ok = (F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2]); keep = np.flatnonzero(ok); me.from_pydata(V[first].tolist(), [], F[ok].tolist()); me.update()
    if len(me.polygons) != len(keep): print("polygon count differs", len(me.polygons), len(keep))
    ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob); bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    used = sorted(set(S[keep].tolist())); img = bpy.data.images.new("bake", size, size, float_buffer=True, is_data=True)
    for i in used:
        mt = bpy.data.materials.new(str(i)); N = mt.node_tree.nodes; b = N.get("Principled BSDF"); b.inputs["Base Color"].default_value = tuple(min(.8, x*.8) for x in PAL[i][0])+(1,); b.inputs["Roughness"].default_value = .9; t = N.new("ShaderNodeTexImage"); t.image = img; N.active = t; me.materials.append(mt)
        if i in GLOW: b.inputs["Base Color"].default_value = (.05, .05, .05, 1)
    me.polygons.foreach_set("material_index", np.array([used.index(s) for s in S[keep].tolist()], np.int32)); me.uv_layers.new(name="lm")
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(80), island_margin=0, area_weight=0., scale_to_bounds=False); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.pack_islands(margin=1.3/size, margin_method="FRACTION", shape_method="AABB", rotate=True); bpy.ops.object.mode_set(mode="OBJECT")
    uv = np.zeros(len(me.loops)*2, np.float32); me.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 3, 2); full = np.zeros((len(P), 3, 2)); full[keep] = uv; print(name, len(keep), "tris, uv area", round(float(np.abs(np.linalg.det(np.stack([uv[:, 1]-uv[:, 0], uv[:, 2]-uv[:, 0]], 1))).sum()/2), 3), flush=True)
    objs = []
    for l in lights:
        d = bpy.data.lights.new("l", l.get("type", "POINT")); d.energy = l["w"]; d.color = l["rgb"]
        if d.type == "AREA": d.shape = "RECTANGLE"; d.size, d.size_y = l["size"], l.get("size_y", l["size"])
        elif d.type == "SPOT": d.spot_size = math.radians(l.get("angle", 130)); d.spot_blend = .6; d.shadow_soft_size = l["size"]*.3
        else: d.shadow_soft_size = l["size"]*.3
        o = bpy.data.objects.new("l", d); x, y, z = l["at"]; o.location = (x, -z, y); to = Vector(l.get("dir", (0, -1, 0))); o.rotation_euler = Vector((to.x, -to.z, to.y)).to_track_quat("-Z", "Y").to_euler(); sc.collection.objects.link(o); objs.append((o, l.get("key", False)))
    sc.render.engine = "CYCLES"; sc.cycles.samples = samples; sc.cycles.max_bounces = 5; sc.cycles.diffuse_bounces = 5; sc.render.bake.margin = 6; sc.render.threads_mode = "FIXED"; sc.render.threads = 4; sc.cycles.sample_clamp_indirect = 6
    tot = 0
    for passes, hide in (({"INDIRECT"}, False), ({"DIRECT"}, True)):
        for o, k in objs: o.hide_render = k and hide
        bpy.ops.object.bake(type="DIFFUSE", pass_filter=passes, use_clear=True); a = np.empty(size*size*4, np.float32); img.pixels.foreach_get(a); tot = tot + a.reshape(size, size, 4)[..., :3]
    from PIL import Image
    a = denoise(tot[::-1]); scale = 2.0; print(name, "light mean", a.mean(), "p99", np.percentile(a, 99), "max", a.max())
    Image.fromarray((np.sqrt(np.clip(a/scale, 0, 1))*255+rnd.random(a.shape)).clip(0, 255).astype(np.uint8)).save(os.path.join(OUT, f"light_{name}.png"), optimize=True); full[..., 1] = 1-full[..., 1]; return full.reshape(-1, 2)
def denoise(a):
    """Small edge-keeping blur: chart borders in the lightmap are sharp steps, so plain blur would leak."""
    from scipy import ndimage as nd
    out = np.zeros_like(a); W = np.zeros(a.shape[:2]); g = np.log(a.mean(2)+.02); base = nd.median_filter(g, 3)
    for dy in range(-3, 4):
        for dx in range(-3, 4):
            s = np.roll(a, (dy, dx), (0, 1)); b = np.roll(base, (dy, dx), (0, 1)); w = np.exp(-(dx*dx+dy*dy)/8 - ((b-base)/.22)**2); out += s*w[..., None]; W += w
    return out/W[..., None]

def trim(m, y):
    """Drops what lies under the ground."""
    for i, q in enumerate(m.p):
        k = q[:, :, 1].max(1) > y; m.p[i] = q[k]
        for l in (m.slot, m.wear, m.heat, m.uv, m.num, m.sm, m.pid): l[i] = l[i][k]
def write(path, parts):
    buf = bytearray(); views, accs, meshes, gn = [], [], [], []
    def push(arr, comp, typ, target, norm=False, mm=False):
        while len(buf) % 4: buf.append(0)
        views.append(dict(buffer=0, byteOffset=len(buf), byteLength=arr.nbytes, target=target)); buf.extend(arr.tobytes()); a = dict(bufferView=len(views)-1, componentType=comp, count=len(arr), type=typ)
        if norm: a["normalized"] = True
        if mm: a["min"], a["max"] = arr.min(0).tolist(), arr.max(0).tolist()
        accs.append(a); return len(accs)-1
    for name, m, lm in parts:
        c = np.array([list(np.sqrt(np.array(p[0])))+[p[1]] for p in PAL])[m.S]; c[:, 3] = np.clip(c[:, 3]+m.W*.15, 0, 1); c = np.clip(c*255+.5, 0, 255).astype(np.uint8)
        if lm is None: lm = np.stack([np.array([GLOW.get(i, 0) for i in range(len(PAL))])[m.S], np.zeros(len(m.S))], 1)
        q = np.concatenate([np.round(m.P*1e4), np.round(m.N*200), np.round(m.UV*1e3), np.round(lm*2e4), c], 1).astype(np.int64); _, f, inv = np.unique(q, axis=0, return_index=True, return_inverse=True); f32 = np.float32
        at = dict(POSITION=push(m.P[f].astype(f32), 5126, "VEC3", 34962, mm=True), NORMAL=push(m.N[f].astype(f32), 5126, "VEC3", 34962), TEXCOORD_0=push(m.UV[f].astype(f32), 5126, "VEC2", 34962), TEXCOORD_1=push(lm[f].astype(f32), 5126, "VEC2", 34962), COLOR_0=push(c[f], 5121, "VEC4", 34962, norm=True))
        meshes.append(dict(name=name, primitives=[dict(attributes=at, indices=push(inv.ravel().astype(np.uint32), 5125, "SCALAR", 34963), material=0)])); gn.append(dict(name=name, mesh=len(meshes)-1)); print(name, len(m.P)//3, "tris", len(f), "verts")
    J = dict(asset=dict(version="2.0", generator="Sootline tools/art/yard.py"), scene=0, scenes=[dict(name="Yard", nodes=list(range(len(gn))))], nodes=gn, meshes=meshes, materials=[dict(name="Yard", pbrMetallicRoughness=dict(roughnessFactor=.8, metallicFactor=0))], accessors=accs, bufferViews=views, buffers=[dict(byteLength=len(buf))])
    js = json.dumps(J, separators=(",", ":")).encode(); js += b" "*(-len(js) % 4); buf += b"\0"*(-len(buf) % 4)
    with open(path, "wb") as f: f.write(struct.pack("<III", 0x46546C67, 2, 28+len(js)+len(buf)) + struct.pack("<II", len(js), 0x4E4F534A) + js + struct.pack("<II", len(buf), 0x004E4942) + buf)

if __name__ == "__main__":
    inside, out, far, lamp = Part("In"), Part("Out"), Part("Far"), Part("Lamps")
    shed(inside); crane(inside); shelves(inside, -9.6, -6.9, Z1-.75, 5); shelves(inside, -6.3, -2.6, Z1-.75, 8); bench(inside); clutter(inside); pipes(inside); blocks(inside); lamps(lamp); front(out); skyline(far)
    for p in (inside, out, far): trim(p, -.05 if p is not far else -4.)
    for p in (inside, out, far, lamp): p.finish()
    if "--nobake" in sys.argv: write(os.path.join(OUT, "yard.glb"), [(p.name, p, None) for p in (inside, out, far, lamp)]); sys.exit()
    n = opt("--samples", 96); size = opt("--size", 2048)
    glow = [dict(at=(8.3, .6, 1.22), rgb=(1, .32, .08), w=26, size=.3), dict(at=(0, 3.2, -9.6), rgb=(.40, .55, .72), w=150, size=9, size_y=4.5, type="AREA", dir=(0, -.25, 1))]
    glow += [dict(at=(s*11.4, 5.6, z), rgb=(.45, .58, .70), w=60, size=4.6, size_y=1.1, type="AREA", dir=(-s, -.5, 0)) for s in (-1, 1) for z in (-4.6, 4.6)]
    lmi = bake(inside, "in", size, n, [dict(l, type="SPOT", angle=150) if l["look"] == "shade" else l for l in LAMPS]+glow)
    street = [dict(at=(s*1.9, 7.84, Z0-1.5), rgb=(1, .72, .42), w=90, size=.3, type="SPOT", angle=140, dir=(0, -.8, .6)) for s in (-1, 1)] + [dict(at=(x, 7.4, z), rgb=(1, .60, .26), w=420, size=.4, type="SPOT", angle=140) for x, z in ((-11.5, -13.), (11.6, -17.))]
    street += [dict(at=(0, 2.6, Z0-.2), rgb=(1, .66, .36), w=420, size=9.6, size_y=4.8, type="AREA", dir=(0, -.12, -1)), dict(at=(0, 30, -20), rgb=(.50, .44, .38), w=2600, size=50, type="AREA")]
    lmo = bake(out, "out", size//2, n, street)
    write(os.path.join(OUT, "yard.glb"), [("In", inside, lmi), ("Out", out, lmo), ("Far", far, None), ("Lamps", lamp, None)])
