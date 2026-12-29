"""Everything Yard 9 can bolt onto Seven's craft beyond the bodywork in craft.py: engines, coils, racks, masts and the odd-one-out panels.

Node names are <family>_<number>. Outfit.cs maps a part's Look to the number. Number 0 is what the craft starts with.
A part won from a rival is painted in that rival's colours by CraftVisual, so PAINT and TRIM here mean the owner's.
"""
from craft_parts import *
BRASS, COPPER = .22, .47   # places on the burnt-steel ramp
ENG, SEC = A(-1.20, .12, .95), A(1.04, .02, 1.25)

def dent(m, marks):
    """Hammers hollows into everything in m so far. marks: (centre, reach, push)."""
    for i, P in enumerate(m.p):
        for c, r, push in marks: P = P + np.exp(-(((P-A(*c))**2).sum(-1)/r**2))[..., None]*A(*push)
        m.p[i] = P

def exhaust(m, cx, R, rn, zn, zr, ring=False):
    """Burnt tail pipe with vanes and a plug. Same section as the one inside turbine()."""
    d = R*.75; pr = [(R*.93, zn), (R*.97, zn+.03), (R*.96, zn+.10), (rn*1.10, zr-.09), (rn*1.06, zr-.03), (rn*1.03, zr), (rn*.93, zr), (rn*.88, zr-.05), (rn*.80, zr-d*.5), (rn*.72, zr-d), (0, zr-d)]
    if ring: pr[3:6] = [(rn*1.04, zr-.17), (rn*1.2, zr-.15), (rn*1.2, zr-.03)]
    lathe(m, pr, cx, [HEAT]*8+[HEAT, G_NOZZLE, G_NOZZLE], n=26, wear=[.3, .5, .1, .2, .6, .9, .8, .1, 0, 0, 0], heat=[.1, .15, .25, .7, .85, .95, 1, 1, 1, 1, 1], smooth=30)
    if low(): return
    for i in range(8): Q = RZ(45*i); box(m, cx+A(0, 0, zr-d*.72)+Q@A(0, rn*.53, 0), (.018, rn*.52, d*.28), HEAT, b=0, R=Q@RY(18), heat=1)
    lathe(m, [(0, zr-d*.1), (rn*.10, zr-d*.2), (rn*.24, zr-d*.55), (rn*.3, zr-d*.95), (0, zr-d*.95)], cx, HEAT, n=12, heat=[1]*5, smooth=50)

def mouth(b, node, cx, R, z, blades=11):
    """Rubber lip, dark throat and a fan."""
    m = b[node]; torus(m, cx+A(0, 0, z), R*.985, R*.09, RUBBER, axis=(0, 0, 1), n=28, k=6); lathe(m, [(0, z+.30), (R*.95, z+.30), (0, z+.38)], cx, BLACK, n=12); f = cx+A(0, 0, z+.16); fan(b[node+"/Fan"], f, R*.94, blades); b.pivots[node+"/Fan"] = f

def ribbed(m, at, r, h, turns, R=None, slot=HEAT, heat=COPPER, core=.7, n=18):
    """A copper winding standing on `at`, cheap enough to have several."""
    pr = [(0, 0), (r*core, 0)]; t = h/turns; k = turns if not low() else 2; t = h/k
    for i in range(k): pr += [(r*.86, i*t+t*.04), (r, i*t+t*.3), (r, i*t+t*.7), (r*.86, i*t+t*.96)]
    pr += [(r*core, h), (0, h)]; lathe(m, pr, at, slot, n=n, R=RX(-90) if R is None else R, heat=[heat]*len(pr), smooth=60, closed=False)

def rocket(m, at, L=1.0, r=.10, nose=ACCENT, body=BONE):
    """A dumb rocket lying nose to -Z, at = its middle."""
    x, y, z = at; lathe(m, [(0, -L/2), (r*.5, -L/2+r*.9), (r*.92, -L/2+r*2.0), (r, -L/2+r*2.6), (r, L/2-.10), (r*.7, L/2-.02), (r*.55, L/2), (r*.4, L/2-.05), (0, L/2-.05)], (x, y, z), [nose, nose, nose, body, body, STEEL, STEEL, BLACK, BLACK], n=14, wear=[0, 0, .5, 0, .5, .4, .6, 0, 0], smooth=50)
    if low(): return
    lathe(m, [(r*1.0, L*.08), (r*1.06, L*.09), (r*1.06, L*.17), (r*1.0, L*.18)], (x, y, z), HAZARD, n=14)
    for a in (45, 135, 225, 315): Q = RZ(a); plate(m, [(-.02, 0), (.20, 0), (.24, r*.9), (.12, r*.9)], A(x, y, z+L/2-.24)+Q@A(0, r*.9, 0), A(0, 0, 1), Q@A(0, 1, 0), .018, STEEL, b=.004)

def valve(m, at, r=.18, h=.3, slot=ACCENT):
    """Hand wheel on a stem."""
    x, y, z = at; tube(m, [(x, y-h, z), (x, y+.03, z)], .03, BRIGHT, n=7, curve=0); torus(m, (x, y, z), r, r*.16, slot, n=22, k=7); lathe(m, [(0, -.03), (r*.28, -.03), (r*.28, .03), (0, .03)], (x, y, z), slot, n=10, R=RX(-90))
    for i in range(4): a = i*TAU/4+.4; tube(m, [(x, y, z), (x+r*math.cos(a), y, z+r*math.sin(a))], r*.11, slot, n=5, curve=0)

# ---------------------------------------------------------------- main engines
def main_engines(b):
    # 1: the kettle. A pot-bellied copper boiler with a carrying handle and a spout.
    m = b["Main_1"]; m.projs = [num_left(-1.9, .24, .75, .62), num_rear(-1.2, .2, 2.2, .4)]; c = A(-1.27, .22, 0); mouth(b, "Main_1", c, .50, -.34, 9)
    pr = [(.49, -.32), (.52, -.24), (.52, -.10), (.50, -.06), (.50, .02), (.60, .16), (.70, .38), (.745, .66), (.75, .80), (.745, .94), (.69, 1.22), (.58, 1.44), (.47, 1.56), (.47, 1.64), (.44, 1.66), (.36, 1.66), (.36, .1), (.46, .02), (.46, -.32)]
    lathe(m, pr, c, [STEEL, PAINT, STEEL, STEEL, HEAT, HEAT, HEAT, PAINT, PAINT, HEAT, HEAT, HEAT, STEEL, STEEL, BLACK, BLACK, BLACK, BLACK, STEEL], n=34, wear=[.6, .5, .7, .3, 0, 0, .3, .5, .5, 0, 0, .3, .7, .4, 0, 0, 0, 0, 0], heat=[0, 0, 0, 0, .40, .44, .48, .5, .5, .5, .46, .40, .3, 0, 0, 0, 0, 0, 0], smooth=36, num=True)
    exhaust(m, c, .46, .37, 1.62, 2.20)
    for z, r in ((.52, .735), (1.08, .728)):
        torus(m, c+A(0, 0, z), r, .026, BRIGHT, axis=(0, 0, 1), n=34, k=6)
        for i in range(0 if low() else 18): a = i*TAU/18; n = A(math.cos(a), math.sin(a), 0); bolt(m, c+A(0, 0, z)+n*(r+.02), n, .024)
    tube(m, [c+A(0, .60, .16), c+A(0, .98, .22), c+A(0, 1.06, .62), c+A(0, .98, 1.02), c+A(0, .66, 1.16)], .036, STEEL, n=8, curve=5); tube(m, [c+A(0, 1.055, .42), c+A(0, 1.055, .82)], .062, RUBBER, n=10, curve=0)   # handle
    tube(m, [c+A(-.58, .30, .60), c+A(-.92, .50, .52), c+A(-.98, .86, .40), c+A(-1.16, 1.04, .20)], lambda t: .125-.055*t, HEAT, n=12, heat=(.5, .42), curve=5); tube(m, [c+A(-1.13, 1.015, .23), c+A(-1.19, 1.07, .16)], .092, BRIGHT, n=12, curve=0)   # spout
    n = unit(A(-.25, .62, .72)); g = c+A(-.18, .50, 1.36); lathe(m, [(0, -.06), (.13, -.06), (.15, .0), (.135, .035), (.12, .03), (0, .03)], g, [STEEL, TRIM, TRIM, TRIM, BONE, BONE], n=18, R=np.stack([unit(np.cross((0, 1, 0), n)), np.cross(n, unit(np.cross((0, 1, 0), n))), n], 1), wear=[.3]*6); tube(m, [g+n*.04+A(-.05, -.04, 0), g+n*.04+A(.06, .05, 0)], .010, ACCENT, n=5, curve=0)
    hoses(m, c+A(.35, .52, .2), c+A(.40, .30, 1.5), n=2, sag=.34, r=.036, slots=(HEAT, RUBBER)); b.markers["Nozzle_Main_1"] = (c+A(0, 0, 2.18), .33); b.markers["Hinge_L_1"] = (c+A(0, .60, 1.26), 1)
    # 2: the long barrel. Half as long again as the hull has room for.
    m = b["Main_2"]; m.projs = [num_left(-1.7, .2, .1, .56)]; c = A(-1.20, .20, 1.02)
    turbine(b, "Main_2", "Main_2/Fan", c, .47, 4.5, rn=.33, nozzle="ring", heatlen=.36, straps=4, blades=13, patches=((.36, .46, -60, 0, BONE),), mark="Nozzle_Main_2", seed=21, stators=3, num=True, rails=5, strap_slot=TRIM)
    for i in range(7 if not low() else 3): z = 1.30+i*(.115 if not low() else .3); lathe(m, [(.44, z-.02), (.565, z-.014), (.565, z+.014), (.44, z+.02)], A(c[0], c[1], 0), BRIGHT if i % 3 == 0 else STEEL, n=28, wear=[.5, .8, .5, 0])
    for z, r in ((2.20, .455), (2.55, .435)):
        for i in range(0 if low() else 9): Q = RZ(40*i); box(m, A(c[0], c[1], z)+Q@A(0, r, 0), (.10, .03, .20), BLACK, b=.006, R=Q)
    lathe(m, [(.40, 2.80), (.475, 2.80), (.475, 2.98), (.40, 2.98)], A(c[0], c[1], 0), HAZARD, n=28, wear=[.6]*4)
    tube(m, [(-.62, -.12, 1.9), (-1.0, -.24, 2.62)], .045, STEEL, n=7, curve=0); tube(m, [(-1.2, -.30, -.9), (-1.2, -.44, .3), (-1.2, -.40, 1.6), (-1.2, -.18, 2.7)], .032, BRIGHT, n=6, curve=3); b.markers["Hinge_L_2"] = (A(-1.20, .69, .72), 1)
    # 3: the collier. A short fat can inside two great hoops.
    m = b["Main_3"]; m.projs = [num_left(-1.9, .3, .80, .56)]; c = A(-1.35, .30, .92); cx = A(c[0], c[1], 0)
    turbine(b, "Main_3", "Main_3/Fan", c, .52, 2.5, rn=.42, nozzle="ring", straps=2, blades=8, stators=4, cage=True, mark="Nozzle_Main_3", seed=23, num=True, slots=(PAINT, STEEL), rails=4)
    for z, w, sl in ((.02, .17, TRIM), (1.36, .20, TRIM)):
        lathe(m, [(.735, z-w), (.80, z-w+.03), (.80, z-w*.35), (.80, z+w*.35), (.80, z+w-.03), (.735, z+w), (.70, z+w*.8), (.70, z-w*.8)], cx, [sl, sl, HAZARD, sl, sl, STEEL, STEEL, STEEL], n=36, wear=[.8, .4, .3, .4, .8, .5, 0, .5], smooth=30)
        for i in range(8 if not low() else 4): Q = RZ((45 if not low() else 90)*i+22); box(m, cx+A(0, 0, z)+Q@A(0, .615, 0), (.045, .21, w*1.3), BRIGHT if i % 2 else STEEL, b=.008, R=Q)
    for a in (-62, 0, 62, 118, 180, 242): Q = RZ(a); p = cx+Q@A(0, .76, 0); tube(m, [p+A(0, 0, .16), p+A(0, 0, 1.2)], .030, STEEL, n=6, curve=0)
    b.markers["Hinge_L_3"] = (A(c[0], .835, .50), 1)

# ---------------------------------------------------------------- second engines
def second_engines(b):
    # 1: the drainage pump. A cast snail with a pipe out of the back and a red hand wheel.
    m = b["Second_1"]; c = A(1.08, .06, 0); m.projs = [num_right(1.4, .06, .72, .4)]; mouth(b, "Second_1", c, .30, .02, 7)
    lathe(m, [(.29, .02), (.33, .06), (.33, .16), (.26, .20), (.26, .5), (.22, .5), (.22, .1)], c, [BRIGHT, BRIGHT, STEEL, STEEL, BLACK, BLACK, BLACK], n=22, wear=[.6, .4, .6, 0, 0, 0, 0]); v = A(1.10, .06, .72)
    lathe(m, [(0, -.27), (.30, -.27), (.34, -.22), (.44, -.17), (.47, -.08), (.47, .08), (.44, .17), (.34, .22), (.30, .27), (0, .27)], v, [STEEL, STEEL, TRIM, TRIM, PAINT, TRIM, TRIM, STEEL, STEEL, STEEL], n=30, R=RY(90), wear=[.3, .6, .5, .5, .4, .5, .5, .6, .3, 0], smooth=34); tube(m, [v+A(.22, 0, 0), v+A(.42, 0, 0)], .17, STEEL, n=16, curve=0); tube(m, [v+A(.41, 0, 0), v+A(.46, 0, 0)], .12, BRIGHT, n=14, curve=0)
    for i in range(0 if low() else 10): a = i*TAU/10; bolt(m, v+A(.245, .39*math.cos(a), .39*math.sin(a)), A(1, .3*math.cos(a), .3*math.sin(a)), .028)
    p = A(1.06, -.06, 0); lathe(m, [(.24, .95), (.24, 1.22), (.33, 1.22), (.33, 1.29), (.33, 1.31), (.33, 1.38), (.25, 1.38), (.25, 1.84), (.33, 1.84), (.33, 1.94), (.2, 1.94), (.2, .95)], p, [TRIM, STEEL, STEEL, BLACK, STEEL, STEEL, TRIM, STEEL, STEEL, STEEL, BLACK, BLACK], n=22, wear=[0, .4, .8, .3, .8, .4, 0, .4, .8, .5, 0, 0]); exhaust(m, p, .27, .27, 1.90, 2.38)
    for z in (1.215, 1.835):
        for i in range(0 if low() else 8): a = i*TAU/8; bolt(m, p+A(.285*math.cos(a), .285*math.sin(a), z), A(0, 0, -1), .022)
    valve(m, (1.06, .46, 1.62), .23, .40); hoses(m, (1.24, .38, .55), (1.30, .10, 1.72), n=2, sag=.22, r=.04, slots=(ACCENT, RUBBER), spread=.12, seed=4); tube(m, [(.5, -.2, .8), (1.0, -.38, .78)], .05, STEEL, n=7, curve=0)
    b.markers["Nozzle_Second_1"] = (p+A(0, 0, 2.36), .24); b.markers["Hinge_R_1"] = (A(1.06, .215, .98), 1)
    # 2: the siren. Slotted head, thin throat, one great brass horn and two small ones.
    m = b["Second_2"]; c = A(1.06, .04, 0); mouth(b, "Second_2", c, .33, .04, 13)
    lathe(m, [(.32, .04), (.40, .08), (.42, .14), (.42, .66), (.38, .74), (.24, .82), (.24, 1.45), (.20, 1.45), (.20, .4), (.30, .38), (.30, .04)], c, [STEEL, STEEL, TRIM, STEEL, STEEL, PAINT, STEEL, BLACK, BLACK, BLACK, STEEL], n=28, wear=[.6, .6, .3, .6, .5, .4, .4, 0, 0, 0, 0])
    for i in range(14 if not low() else 0): Q = RZ(i*360/14); box(m, c+A(0, 0, .40)+Q@A(0, .418, 0), (.075, .02, .40), BLACK, b=0, R=Q)
    for z in (.92, 1.30): torus(m, c+A(0, 0, z), .25, .03, BRIGHT, axis=(0, 0, 1), n=22, k=6)
    lathe(m, [(.21, 1.40), (.23, 1.60), (.29, 1.85), (.39, 2.08), (.53, 2.26), (.555, 2.28), (.555, 2.31), (.52, 2.30), (.37, 2.10), (.27, 1.86), (.20, 1.60), (0, 1.60)], c, [HEAT]*10+[G_NOZZLE, G_NOZZLE], n=30, heat=[.20, .22, .24, .26, .28, .28, .3, .5, .8, 1, 1, 1], wear=[0, 0, 0, 0, .7, .9, .7, 0, 0, 0, 0, 0], smooth=50)
    for y, s in ((.26, 1), (-.16, .9)): q = c+A(.36, y, 0); tube(m, [c+A(.18, y*.3, 1.0), q+A(.04, 0, 1.12), q+A(.10, 0, 1.36)], .045, HEAT, n=8, heat=(.22, .22)); lathe(m, [(.045, 1.30), (.055, 1.45), (.10, 1.62), (.19*s, 1.74), (.20*s, 1.76), (.17*s, 1.75), (.08, 1.62), (0, 1.5)], q+A(.10, 0, 0), [HEAT]*6+[BLACK, BLACK], n=20, heat=[.22, .22, .24, .26, .3, .3, 0, 0], wear=[0, 0, 0, .8, .9, 0, 0, 0], smooth=50)
    b.markers["Nozzle_Second_2"] = (c+A(0, 0, 2.06), .33); b.markers["Hinge_R_2"] = (A(1.06, .31, .98), 1)
    # 3: Latch's spare. Beaten in on every side, spiked where it was not.
    m = b["Second_3"]; m.projs = [num_right(1.5, .04, .95, .5)]; c = A(1.08, .02, 1.20)
    turbine(b, "Second_3", "Second_3/Fan", c, .44, 2.2, rn=.34, nozzle="ring", straps=2, blades=8, stators=4, cage=True, mark="Nozzle_Second_3", seed=14, slots=(PAINT, STEEL), strap_slot=TRIM, rails=3, num=True, fine=.10, patches=((.38, .55, 10, 55, HAZARD), (.40, .56, 120, 170, STEEL)))
    dent(m, [((1.48, .22, .62), .24, (-.17, -.05, 0)), ((1.30, .40, 1.32), .22, (-.05, -.17, 0)), ((.80, .38, .80), .22, (.08, -.13, 0)), ((1.52, -.10, 1.50), .24, (-.17, .03, 0)), ((1.05, -.42, .9), .3, (0, .14, 0)), ((1.42, .22, .10), .20, (-.05, -.02, .12)), ((1.40, .1, 2.2), .22, (-.12, -.02, 0))])
    for i, (a, z) in enumerate(((60, 1.02), (92, .74), (100, 1.26), (70, 1.60), (128, 1.0))): Q = RZ(-a); p = A(c[0], c[1], z)+Q@A(0, .40, 0); tube(m, [p, p+Q@A(0, .27, .03)], lambda t: .062*(1-t*.9), BRIGHT, n=7, curve=0); tube(m, [p, p+Q@A(0, .05, 0)], .085, STEEL, n=8, curve=0)
    b.markers["Hinge_R_3"] = (A(1.02, .455, 1.15), 1)

# ---------------------------------------------------------------- shield coils, standing on the rear deck
def coils(b):
    m = b["Coil_0"]; box(m, (-.10, .45, 1.94), (.40, .06, .34), STEEL, b=.012); ribbed(m, (-.10, .47, 1.94), .125, .17, 5); lathe(m, [(0, .17), (.10, .17), (.09, .22), (0, .22)], (-.10, .47, 1.94), BONE, n=14, R=RX(-90), wear=[.4]*4)
    # 1: three windings in a row under one bus bar
    m = b["Coil_1"]; X = -.09; box(m, (X, .50, 1.70), (.46, .07, 1.20), STEEL, b=.015)
    for i, z in enumerate((1.29, 1.69, 2.09)):
        lathe(m, [(0, .0), (.19, .0), (.20, .05), (0, .05)], (X, .53, z), BONE, n=16, R=RX(-90), wear=[.5]*4); ribbed(m, (X, .58, z), .175, .40, 8); lathe(m, [(0, .0), (.19, .0), (.18, .05), (.06, .08), (.05, .20), (0, .20)], (X, .98, z), [BONE, BONE, BONE, STEEL, BRIGHT, BRIGHT], n=16, R=RX(-90), wear=[.5]*6); torus(m, (X, 1.07, z), .105, .026, G_MAST, n=16, k=6)
    tube(m, [(X, 1.18, 1.18), (X, 1.18, 2.20)], .036, HEAT, n=8, curve=0, heat=(COPPER, COPPER)); tube(m, [(X, 1.18, 1.20), (X-.02, 1.05, 1.04), (X-.20, .52, 1.02)], .03, RUBBER, n=6)
    for s in (-1, 1):
        for z in (1.13, 2.27): bolt(m, (X+s*.18, .535, z), A(0, 1, 0), .026)
    # 2: the clinic coil. White jar and a small sister of Doc's own hoop.
    m = b["Coil_2"]; hz = 2.02; cc = A(-.06, .58, hz); R0 = .66; box(m, (-.08, .46, 1.74), (.50, .10, .86), TRIM, b=.02)
    lathe(m, [(0, 0), (.21, 0), (.24, .03), (.24, .30), (.20, .37), (.10, .41), (0, .41)], (-.09, .50, 1.55), [PAINT, PAINT, PAINT, PAINT, PAINT, BRIGHT, BRIGHT], n=22, R=RX(-90), wear=[0, .5, .3, .5, .3, .5, 0], smooth=50); lathe(m, [(.235, .12), (.252, .12), (.252, .20), (.235, .20)], (-.09, .50, 1.55), G_VISOR, n=22, R=RX(-90))
    torus(m, cc, R0, .058, TRIM, axis=(0, 0, 1), n=40, k=8, arc=(math.radians(-8), math.radians(188))); torus(m, cc+A(0, 0, -.10), R0-.03, .020, BRIGHT, axis=(0, 0, 1), n=34, k=5, arc=(math.radians(-4), math.radians(184)))
    for a in (-4, 32, 68, 112, 148, 184): q = math.radians(a); d = A(math.cos(q), math.sin(q), 0); u = cc+d*R0; box(m, u, (.17, .15, .23), PAINT, b=.022, R=RZ(a)); box(m, u-d*.083, (.02, .08, .13), G_VISOR, b=.004, R=RZ(a)); box(m, u+A(0, 0, .118), (.09, .07, .02), G_VISOR, b=.004, R=RZ(a))
    for s in (-1, 1): tube(m, [(-.06+s*.34, .42, hz-.12), (cc[0]+s*R0, cc[1]-.08, hz)], .042, STEEL, n=8, curve=0)
    # 3: the bare filament. Two posts and a hot wire, nothing round it.
    m = b["Coil_3"]; box(m, (X, .47, 1.72), (.30, .05, .96), STEEL, b=.012)
    for z in (1.32, 2.12): lathe(m, [(0, 0), (.085, 0), (.10, .03), (.05, .08), (.09, .11), (.045, .16), (.075, .19), (.04, .24), (.03, .52), (.05, .53), (.05, .57), (0, .58)], (X, .49, z), [STEEL, BONE, BONE, BONE, BONE, BONE, BONE, BRIGHT, BRIGHT, BRIGHT, BRIGHT, BRIGHT], n=14, R=RX(-90), wear=[.3]*12, closed=False)
    zz = np.linspace(1.36, 2.08, 13); tube(m, [(X, 1.03, 1.32)]+[(X+(.05 if i % 2 else -.05), 1.03+(.085 if i % 2 else -.085), z) for i, z in enumerate(zz)]+[(X, 1.03, 2.12)], .020, G_VISOR, n=6, curve=0)
    tube(m, [(X, .52, 1.32), (X-.16, .60, 1.2), (X-.24, .48, 1.0)], .024, RUBBER, n=6); tube(m, [(X, .52, 2.12), (X+.14, .60, 2.24), (X+.05, .40, 2.32)], .024, RUBBER, n=6)

# ---------------------------------------------------------------- rocket racks, above the second engine
def racks(b):
    x, y0 = 1.02, .50
    def legs(m, zs=(-.42, .92), y=y0, inner=.44):
        for z in zs: tube(m, [(inner, .30 if z < 0 else .40, z), (x-.16, y+.02, z)], .034, STEEL, n=7, curve=0); tube(m, [(x+.10, y+.02, max(z, .30)), (x+.12, .34, max(z, .30))], .030, STEEL, n=7, curve=0)
    # 0: the milk crate
    m = b["Rack_0"]; legs(m, (-.02, .78)); w, l, h, zc = .25, .36, .26, .38; box(m, (x, y0+.03, zc), (2*w, .03, 2*l), TRIM, b=.006)
    for yy in (.07, .16, .25):
        for s in (-1, 1): box(m, (x+s*w, y0+yy, zc), (.028, .045, 2*l), TRIM, b=.006); box(m, (x, y0+yy, zc+s*l), (2*w, .045, .028), TRIM, b=.006)
    for sx in (-1, 0, 1):
        for sz in (-1, 0, 1):
            if sx or sz: box(m, (x+sx*w, y0+.15, zc+sz*l), (.05, .28, .05), TRIM, b=.008)
    for i, dx in enumerate((-.13, .12)): rocket(m, (x+dx, y0+.17+.05*i, zc-.10-.06*i), .92, .085)
    # 1: two lengths of tram rail with a rocket hung on each side
    m = b["Rack_1"]; legs(m, (-.55, .92))
    for s in (-1, 1):
        X = x+s*.17; prof = [(-.085, 0), (.085, 0), (.085, .03), (.022, .05), (.022, .13), (.05, .15), (.05, .20), (-.05, .20), (-.05, .15), (-.022, .13), (-.022, .05), (-.085, .03)]
        plate(m, prof, (X, y0+.02, -.20), A(1, 0, 0), A(0, 1, 0), 2.60, BRIGHT, b=.008); rocket(m, (X, y0+.335, .02 if s > 0 else -.16), 1.30, .125)
        for z in (-.50, .40): box(m, (X, y0+.25, z), (.10, .06, .12), STEEL, b=.01)
    for z in (-1.0, -.1, .8): box(m, (x, y0+.035, z), (.62, .05, .16), HAZARD if z < -.5 else STEEL, b=.012); [bolt(m, (x+s*.27, y0+.06, z), A(0, 1, 0), .03) for s in (-1, 1)]
    # 2: drainpipes
    m = b["Rack_2"]; legs(m, (-.40, .86)); tilt = RX(5)
    for i, (dx, dy) in enumerate(((-.155, .16), (.155, .16), (-.155, .46), (.155, .46))):
        L = 1.85-.16*(i % 2)-.22*(i//2); o = A(x+dx, y0+dy, .10); sl = (PRIMER, BONE, STEEL, PRIMER)[i]
        lathe(m, [(.115, -L/2), (.150, -L/2), (.150, -L/2+.10), (.128, -L/2+.13), (.128, L/2-.14), (.150, L/2-.12), (.150, L/2), (.112, L/2), (.10, L/2-.3), (.10, -L/2+.4)], o, [BRIGHT, sl, sl, sl, sl, sl, BRIGHT, BLACK, BLACK, BLACK], n=18, R=tilt, wear=[.9, .6, .6, 0, .6, .6, .9, 0, 0, 0])
        lathe(m, [(0, -L/2+.03), (.05, -L/2+.09), (.095, -L/2+.2), (0, -L/2+.4)], o, ACCENT, n=14, R=tilt)
    for z in (-.42, .10, .62): q = A(x, y0+.31, .10)+tilt@A(0, 0, z-.10); box(m, q, (.70, .66, .055), STEEL, b=.012, R=tilt); box(m, q, (.64, .60, .062), BLACK, b=.01, R=tilt)
    tube(m, [(x+.36, y0+.52, .7), (x+.44, y0+.40, .95), (x+.42, .0, 1.02)], .05, PRIMER, n=9)
    # 3: Hob's rack. Blue frame, red quilts, a label on everything.
    m = b["Rack_3"]; legs(m, (-.45, .88)); w, h, l, zc = .36, .46, .70, .18; box(m, (x, y0+.03, zc), (2*w, .05, 2*l), PAINT, b=.012)
    for z in (-l, 0, l):
        for s in (-1, 1): box(m, (x+s*w, y0+h/2, zc+z), (.055, h, .055), PAINT, b=.01)
        box(m, (x, y0+h, zc+z), (2*w+.055, .055, .055), PAINT, b=.01)
    for s in (-1, 1):
        box(m, (x+s*w, y0+h, zc), (.055, .055, 2*l), PAINT, b=.01)
        for i in range(4): z = zc-l+.18+i*.345; tube(m, [(x+s*(w+.03), y0+.10, z), (x+s*(w+.06), y0+.25, z), (x+s*(w+.03), y0+.39, z)], lambda t: .15*(.72+.28*math.sin(math.pi*t)), ACCENT, n=10, curve=3)
    for dx, dy in ((-.17, .16), (.17, .16), (0, .33)): rocket(m, (x+dx, y0+dy, zc-.14), 1.30, .10, nose=TRIM)
    for i in range(3): z = zc-l+.22+i*.46; tube(m, [(x-w, y0+h+.03, z), (x, y0+h+.10, z), (x+w, y0+h+.03, z)], .062, ACCENT, n=9, curve=3)
    box(m, (x, y0+h-.05, zc+l+.035), (.42, .17, .02), BONE, b=.005); box(m, (x, y0+h-.03, zc+l+.047), (.32, .03, .012), BLACK, b=0); box(m, (x-.05, y0+h-.08, zc+l+.047), (.22, .03, .012), BLACK, b=0); box(m, (x-w-.20, y0+.40, zc-l+.35), (.012, .13, .20), BONE, b=.004)
    # 4: the bracket with nothing on it
    m = b["Rack_4"]; legs(m, (-.02, .78))
    for z in (-.02, .78): box(m, (x, y0+.03, z), (.44, .05, .07), STEEL, b=.01); [tube(m, [(x+s*.20, y0+.03, z), (x+s*.27, y0+.30, z)], .026, STEEL, n=6, curve=0) for s in (-1, 1)]; [bolt(m, (x+s*.12, y0+.06, z), A(0, 1, 0), .026) for s in (-1, 1)]
    box(m, (x-.15, y0+.03, .38), (.05, .045, .74), HAZARD, b=.008); tube(m, [(x+.27, y0+.30, .78), (x+.31, y0+.22, .98), (x+.29, y0-.05, 1.04), (x+.33, y0-.26, 1.10)], .022, ACCENT, n=5); box(m, (x+.33, y0-.33, 1.11), (.016, .15, .11), BONE, b=.004)

# ---------------------------------------------------------------- masts and ballast
def masts(b, base=(0, .80, .92)):
    x, y, z = base
    # 1: roof lead, rolled and strapped over the canopy
    m = b["Mast_1"]; S = [(-.52, .60), (-.47, .86), (-.33, 1.01), (0, 1.055), (.33, 1.01), (.47, .86), (.52, .60)]; P = np.array(S)
    for k, (z0, z1, d) in enumerate(((.02, .34, .0), (.30, .66, .028))):
        V = [A(px*(1+d), py+d, zz) for zz in (z0, z1) for px, py in S] + [A(px*(1+d)*.93, py+d-.035, zz) for zz in (z0, z1) for px, py in S]; n = len(S); F = [(i, i+1, n+i+1, n+i) for i in range(n-1)] + [(2*n+i, 3*n+i, 3*n+i+1, 2*n+i+1) for i in range(n-1)] + [(i, 2*n+i, 2*n+i+1, i+1) for i in range(n-1)] + [(n+i, n+i+1, 3*n+i+1, 3*n+i) for i in range(n-1)] + [(0, n, 3*n, 2*n), (n-1, 3*n-1, 4*n-1, 2*n-1)]
        m.add(V, F, BRIGHT, .35, smooth=30)
    for i, (zz, yy, r, w) in enumerate(((.12, 1.17, .115, .86), (.38, 1.20, .125, .94), (.25, 1.36, .105, .72))):
        lathe(m, [(0, -w/2), (r*.45, -w/2), (r*.45, -w/2+.03), (r*.62, -w/2+.03), (r*.62, -w/2), (r, -w/2), (r*1.04, -w*.2), (r*.97, w*.15), (r, w/2), (r*.55, w/2), (r*.55, w/2-.03), (0, w/2-.03)], (.02*(i-1), yy, zz), [BRIGHT, BLACK, BRIGHT, BLACK]+[BRIGHT]*5+[BLACK]*3, n=18, R=RY(90), wear=[.4]*12, closed=False)
    for sx in (-.27, .27): tube(m, [(sx*1.75, .66, .25), (sx*1.35, 1.10, .0), (sx, 1.36, .02), (sx, 1.485, .25), (sx, 1.33, .52), (sx*1.35, 1.10, .56), (sx*1.75, .70, .60)], .024, HAZARD, n=6, curve=3); box(m, (sx, 1.49, .25), (.09, .03, .08), STEEL, b=.008)
    # 2: the whip
    m = b["Mast_2"]; box(m, (x, y+.03, z), (.24, .10, .24), STEEL, b=.02); 
    for i in range(7 if not low() else 2): torus(m, (x, y+.11+i*(.045 if not low() else .14), z+.004*i), .085-.004*i, .022, BRIGHT, n=14, k=6)
    P = [A(x, y+.05, z), A(x, y+.55, z+.06), A(x, y+1.15, z+.32), A(x, y+1.68, z+.86), A(x, y+1.98, z+1.62)]; tube(m, P, lambda t: .040-.026*t, TRIM, n=7, curve=6); C = catmull(P, 6)
    for k, r in ((8, .062), (13, .055), (18, .05), (23, .045)): lathe(m, [(0, -r), (r*.8, -r*.6), (r, 0), (r*.8, r*.6), (0, r)], C[k], ACCENT if k % 2 else HAZARD, n=12, closed=False, smooth=60)
    e = C[-1]; plate(m, [(0, 0), (.62, .02), (.44, -.09), (.66, -.20), (0, -.17)], e+A(0, .0, -.02), A(0, -.18, 1), A(0, 1, .18), .014, ACCENT, b=.004); lathe(m, [(0, -.05), (.05, 0), (0, .05)], e, BRIGHT, n=10, closed=False)
    P2 = [A(x-.07, y+.05, z+.04), A(x-.14, y+.7, z+.30), A(x-.2, y+1.05, z+.80)]; tube(m, P2, lambda t: .018-.010*t, STEEL, n=5, curve=5); b.markers["Mast_Tip_2"] = (e, .2)
    # 3: Quill's rod. Seven brass rings, climbing.
    m = b["Mast_3"]; H = 1.95; box(m, (x, y+.05, z), (.36, .12, .36), PAINT, b=.03); lathe(m, [(0, 0), (.055, 0), (.05, H*.5), (.028, H-.18), (.05, H-.16), (.02, H+.18), (0, H+.20)], (x, y, z), [STEEL, STEEL, STEEL, BRIGHT, BRIGHT, BRIGHT, BRIGHT], n=10, R=RX(-90), wear=[.3]*7, closed=False)
    for sx in (-1, 1):
        for sz in (-1, 1): tube(m, [(x+sx*.15, y+.08, z+sz*.15), (x+sx*.03, y+.62, z+sz*.03)], .020, PAINT, n=5, curve=0)
    for i in range(3): lathe(m, [(.04, -.02), (.12-.012*i, .0), (.12-.012*i, .03), (.05, .06)], (x, y+.16+i*.10, z), TRIM, n=14, R=RX(-90), wear=[.4]*4)
    for i in range(7):
        yy = y+.58+i*.195; r = .235-.021*i; pr = [(r-.030, -.022), (r+.012, -.030), (r+.030, 0), (r+.012, .030), (r-.030, .022)]; lathe(m, pr, (x, yy, z), HEAT, n=24, R=RX(-90), heat=[BRASS]*5, wear=[.5]*5, smooth=50)
        for a in (i*50, i*50+180): d = A(math.cos(math.radians(a)), 0, math.sin(math.radians(a))); tube(m, [A(x, yy, z)+d*.02, A(x, yy, z)+d*(r-.01)], .013, STEEL, n=4, curve=0)
    torus(m, (x, y+H-.02, z), .055, .022, G_MAST, n=14, k=6); torus(m, (x, y+.50, z), .075, .022, G_MAST, n=14, k=6); b.markers["Mast_Tip_3"] = (A(x, y+H+.15, z), .3)

# ---------------------------------------------------------------- panels the bodywork in craft.py does not have
def scoop_nose(b, joint, projs):
    m = b["Nose_3"]; m.projs = projs; H = Hull([(-2.62, 0, .56, .50, -.42, .28, .08, .10, 0), (-2.40, 0, .58, .51, -.42, .32, .08, .11, .01), (-1.7, 0, .54, .46, -.38, .30, .07, .11, .02), joint]).build(m, grooves=(-2.2, -1.3), rings=10, cap1=False)
    r = H.ring(-2.62, .0, None)[0]; q = [A(p[0]*1.02, p[1], -2.66) for p in r[::1]]; tube(m, q+[q[0]], .062, TRIM, n=8, curve=0)
    box(m, (0, -.07, -2.655), (.94, .58, .03), BLACK, b=.004)
    for i in range(5): x = -.36+i*.18; box(m, (x, -.07, -2.70), (.035, .64, .07), BRIGHT if i % 2 else STEEL, b=.008)
    for y in (-.20, .07): tube(m, [(-.5, y, -2.69), (.5, y, -2.69)], .020, STEEL, n=6, curve=0)
    plate(m, [(-.50, -.05), (.50, -.05), (.42, .34), (-.42, .34)], (0, .375, -2.98), A(1, 0, 0), A(0, -.10, 1), .035, TRIM, b=.01); [tube(m, [(s*.44, .28, -2.62), (s*.46, .36, -2.92)], .022, STEEL, n=6, curve=0) for s in (-1, 1)]
    headlamps(m, H, -2.10, ts=(-.7, .7), r=.05); patch(m, H.surf("T"), -1.75, -1.2, -.55, .55, HAZARD, bolts=(3, 3)); patch(m, H.surf("L"), -1.7, -1.35, .1, .85, STEEL)
    for i in range(0 if low() else 3): box(m, H.pt("T", -2.3+i*.16, 0, .012), (.5, .03, .06), BLACK, b=.004)

def vane_fin(b):
    m = b["Fin_3"]; X, Z = .34, 1.42; fin(m, (.37, .40, 1.02), .42, .92, .55, .22, PAINT, lean=2, th=.10, rib=False); tube(m, [(X, .42, Z), (X, 1.92, Z)], lambda t: .048-.016*t, STEEL, n=9, curve=0); lathe(m, [(0, 0), (.07, .02), (.09, .08), (.05, .15), (0, .16)], (X, 1.90, Z), HEAT, n=14, R=RX(-90), heat=[BRASS]*5, closed=False)
    y = 1.66; tube(m, [(X, y, Z-.95), (X, y, Z+.70)], .034, BRIGHT, n=8, curve=0); lathe(m, [(0, -.07), (.075, -.07), (.075, .07), (0, .07)], (X, y, Z), STEEL, n=12, R=RX(-90))
    plate(m, [(-.42, 0), (.0, .20), (-.07, 0), (.0, -.20)], (X, y, Z-.86), A(0, 0, 1), A(0, 1, 0), .05, HAZARD, b=.012)                                              # arrow head
    plate(m, [(-.10, 0), (.10, .33), (.78, .40), (.60, .02), (.78, -.32), (.10, -.27)], (X, y, Z+.32), A(0, 0, 1), A(0, 1, 0), .055, PAINT, b=.014, edge=TRIM)              # tail
    for d in (A(1, 0, 0), A(0, 0, 1)): c = A(X, 1.18, Z); tube(m, [c-d*.33, c+d*.33], .018, STEEL, n=6, curve=0); [lathe(m, [(0, -.055), (.048, -.03), (.055, 0), (.048, .03), (0, .055)], c+d*.33*s, HEAT, n=10, heat=[BRASS]*5, closed=False, smooth=60) for s in (-1, 1)]

def odd_pods(b):
    # 3: a tram wheel in a tin
    m = b["Pod_3"]; c = A(-2.10, -.28, .44); R = .45
    lathe(m, [(0, -.17), (R*.94, -.17), (R, -.14), (R, -.05), (R, .05), (R, .14), (R*.94, .17), (R*.84, .17), (R*.84, .08), (0, .08)], c, [PAINT, PAINT, PAINT, HAZARD, PAINT, PAINT, STEEL, BLACK, BLACK, BLACK], n=34, R=RY(-90), wear=[.4, .8, .5, .3, .5, .8, .6, 0, 0, 0], smooth=30); face = c+A(-.13, 0, 0)
    torus(m, face, R*.70, .050, BRIGHT, axis=(1, 0, 0), n=28, k=7); lathe(m, [(0, -.03), (.11, -.03), (.11, .05), (.07, .09), (0, .09)], face, BRIGHT, n=16, R=RY(-90), wear=[.6]*5)
    for i in range(6): a = i*TAU/6+.2; d = A(0, math.cos(a), math.sin(a)); tube(m, [face+d*.09, face+d*R*.68], .034, STEEL, n=6, curve=0)
    for i in range(0 if low() else 12): a = i*TAU/12; bolt(m, c+A(-.17, R*.90*math.cos(a), R*.90*math.sin(a)), A(-1, 0, 0), .024)
    zr = 1.42; e = A(-2.10, -.30, 0); lathe(m, [(.10, .80), (.12, .84), (.12, 1.12), (.19, 1.16), (.19, 1.28), (.165, zr), (.14, zr), (.10, zr-.2), (0, zr-.2)], e, [STEEL, STEEL, STEEL, HEAT, HEAT, HEAT, HEAT, G_NOZZLE, G_NOZZLE], n=18, heat=[0, 0, 0, .3, .6, 1, 1, 1, 1], wear=[.4]*9); fin(m, (-2.10, .13, .30), .34, .42, .26, .2, TRIM, lean=-4, th=.05); b.markers["Nozzle_Pod_3"] = (A(-2.10, -.30, zr-.02), .135)
    # 4: The Crane's spotlight
    m = b["Pod_4"]; c = A(-2.14, -.16, 0); R = .37
    lathe(m, [(R*.86, -.62), (R, -.60), (R*1.03, -.52), (R, -.44), (R, .16), (R*.92, .30), (R*.60, .52), (R*.36, .62), (R*.36, .95), (0, .95), (0, -.40), (R*.80, -.42)], c, [TRIM, TRIM, TRIM, PAINT, PAINT, PAINT, PAINT, STEEL, STEEL, STEEL, G_LAMP, BRIGHT], n=30, wear=[.7, .7, .6, .4, .5, .4, .4, .4, .3, 0, 0, 0], smooth=34)
    for i in range(4 if not low() else 0): z = -.22+i*.11; lathe(m, [(R*.98, z-.018), (R*1.10, z-.012), (R*1.10, z+.012), (R*.98, z+.018)], c, TRIM if i % 2 else STEEL, n=26, wear=[.5]*4)
    for a in (0, 90, 180, 270):
        Q = RZ(a); o = c+A(0, 0, -.60)+Q@A(0, R*.98, 0); plate(m, [(-.24, 0), (.24, 0), (.32, .30), (-.32, .30)], o, Q@A(1, 0, 0), unit(Q@A(0, .62, 0)+A(0, 0, -.80)), .026, TRIM if a % 180 == 0 else PAINT, b=.006, edge=TRIM)
    torus(m, c+A(0, 0, .02), R+.10, .036, BRIGHT, axis=(0, 0, 1), n=26, k=6, arc=(math.radians(180), math.radians(360))); [tube(m, [c+A(s*(R-.02), 0, .02), c+A(s*(R+.17), 0, .02)], .055, STEEL, n=9, curve=0) for s in (-1, 1)]
    for i in range(0 if low() else 12): a = i*TAU/12; p = c+A(R*.99*math.cos(a), R*.99*math.sin(a), .22); d = unit(A(math.cos(a), math.sin(a), .75)); tube(m, [p, p+d*.05], .034, G_VISOR, n=7, curve=0)
    zr = 1.42; lathe(m, [(.13, .90), (.19, .95), (.19, 1.24), (.165, zr), (.14, zr), (.10, zr-.2), (0, zr-.2)], c+A(0, -.06, 0), [STEEL, HEAT, HEAT, HEAT, HEAT, G_NOZZLE, G_NOZZLE], n=18, heat=[.2, .3, .6, 1, 1, 1, 1], wear=[.4]*7); fin(m, (-2.14, .06, .55), .78, .50, .22, .62, TRIM, lean=-14, th=.05); b.markers["Nozzle_Pod_4"] = (c+A(0, -.06, zr-.02), .135)

def boards(b):
    """Nan's tide boards: three planks off three boats, stepped and lashed, with turned-up ends."""
    m = b["Wing_3"]
    for i, (z, y, hw, ch, sl, dx) in enumerate(((-3.02, -.42, 1.34, .30, PAINT, -.06), (-2.70, -.30, 1.50, .32, TRIM, .05), (-2.36, -.17, 1.26, .30, BONE, -.10))):
        for part, (x0, x1) in enumerate(((-hw+dx, hw+dx),)): plate(m, [(x0, .10), (-.3, 0), (.3, 0), (x1, .10), (x1-.02, .10+ch*.9), (.3, ch), (-.3, ch), (x0+.03, .10+ch*.94)], (0, y, z), A(1, 0, 0), A(0, -.10, 1), .075, sl, b=.014)
        for s in (-1, 1):
            e = A(dx+s*hw, y-.01, z+.10); plate(m, [(-.02, 0), (.30, .02), (.36, ch*.5), (.28, ch*.86), (-.02, ch*.88)], e, unit(A(s*.78, .62, 0)), A(0, -.10, 1), .070, sl, b=.014)
        if not low():
            for s in (-1, 1): box(m, (dx+s*hw*.62, y+.045, z+.08+ch*.5), (.05, .014, ch*.9), STEEL, b=.004); [bolt(m, (dx+s*hw*.62, y+.05, z+.12+ch*k), A(0, 1, 0), .02) for k in (.2, .8)]
    for x in (-.86, -.42, .42, .86):
        for k in (0, .055): tube(m, [(x+k, -.50, -3.02), (x+k, -.36, -3.04), (x+k, -.24, -2.70), (x+k, -.11, -2.34), (x+k, -.14, -2.02), (x+k, -.40, -2.06)], .022, BONE if k else ACCENT, n=5, curve=3)
    for s in (-1, 1): torus(m, (s*1.05, -.20, -2.50), .13, .045, RUBBER, axis=unit(A(0, 1, -.35)), n=16, k=7)

def fit_seven(b, joint, projs):
    main_engines(b); second_engines(b); coils(b); racks(b); masts(b); scoop_nose(b, joint, projs); vane_fin(b); odd_pods(b); boards(b)
