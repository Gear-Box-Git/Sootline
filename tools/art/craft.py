"""Builds the eight haulers. Run: /opt/tools/bvenv/bin/python -I tools/art/craft.py [pilotId ...]

Each .glb holds named nodes: Hull, Engine_Main (+ Fan_Main), Fan_Second, Flap_L, Flap_R, Mast, Skids, a coarse Far_<name> of each, and the empties
Nozzle_Main, Nozzle_Second, Nozzle_Pod, Mast_Tip (scale = radius). Seven also has every workshop part as <family>_<number>: see craft_fit.py.
"""
import os, re, sys, time
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from craft_parts import *
from craft_fit import fit_seven
OUT = os.path.join(HERE, "..", "..", "game", "assets", "models", "craft")

def mount(m, x0, x1, y0, y1, zs, th=.16):
    """Engine pylons: plated beam plus a cross brace."""
    for z in zs:
        a, c = A(x0, y0, z), A(x1, y1, z); d = c-a; ang = math.degrees(math.atan2(d[1], d[0])); box(m, (a+c)/2, (np.linalg.norm(d), .10, th), STEEL, b=.02, R=RZ(ang))
        if not low():
            for t in (.25, .75): bolt(m, a+d*t+RZ(ang)@A(0, .05, 0), RZ(ang)@A(0, 1, 0), .022)
    if len(zs) > 1 and not low(): tube(m, [(x0, y0+.05, zs[0]), (x1, y1-.03, zs[1])], .025, STEEL, n=6, curve=0)

def crate(m, at, size, slot, R=None, strap=True):
    at = A(*at); s = A(*size); Q = np.eye(3) if R is None else R; box(m, at, s, slot, b=.018, R=R)
    if strap and not low():
        for z in (-.28, .28): box(m, at + Q @ A(0, 0, z*s[2]), (s[0]+.02, s[1]+.02, .045), RUBBER, b=.006, R=R)
        box(m, at + Q @ A(0, s[1]/2+.012, -.28*s[2]), (.07, .02, .07), BRIGHT, b=.005, R=R)

def seven(b):
    h = b["Hull"]
    body = Hull([(-.75, 0, .52, .43, -.34, .30, .06, .10, .02), (-.1, 0, .57, .48, -.37, .42, .07, .11, .02), (1.2, 0, .57, .49, -.37, .46, .07, .11, .02), (2.1, 0, .53, .47, -.33, .40, .07, .11, .02), (2.32, 0, .48, .43, -.28, .34, .07, .10, .01)])
    sides = [num_right(.55, .08, .02, .56), num_left(-.55, .08, -.35, .5), num_rear(0, .10, 2.3, .62), num_nose(0, .8, -.70, .40)]
    for k in ("Hull", "Nose_0", "Nose_1", "Nose_2", "Fin_0"): b[k].projs = sides
    body.build(h, grooves=(-.45, .55, 1.62), rings=12)
    # noses share the joint at z = -.75
    j = body.sec(-.75); J = (-.75, *j)
    n0 = Hull([(-3.06, 0, .25, .22, -.26, -.08, .05, .06, 0), (-2.94, 0, .32, .28, -.31, -.02, .06, .08, .01), (-2.4, 0, .38, .32, -.34, .06, .06, .09, .02), (-1.5, 0, .46, .38, -.35, .19, .06, .10, .02), J]).build(b["Nose_0"], grooves=(-2.55, -1.35), rings=10, cap1=False)
    patch(b["Nose_0"], n0.surf("R"), -1.25, -.86, .1, .85, BONE); patch(b["Nose_0"], n0.surf("T"), -2.35, -1.95, -.2, .8, PRIMER); patch(b["Nose_0"], n0.surf("L"), -1.9, -1.45, .15, .8, STEEL); headlamps(b["Nose_0"], n0, -2.62)
    n1 = Hull([(-2.55, 0, .44, .40, -.33, .10, .05, .07, 0), (-2.42, 0, .50, .45, -.36, .15, .06, .09, .01), (-1.5, 0, .53, .45, -.36, .24, .06, .10, .02), J]).build(b["Nose_1"], grooves=(-2.1, -1.3), rings=10, cap1=False)
    m = b["Nose_1"]; headlamps(m, n1, -2.30, r=.07); patch(m, n1.surf("T"), -1.95, -1.4, -.85, .85, STEEL, bolts=(3, 4)); patch(m, n1.surf("R"), -1.2, -.85, .1, .85, BONE)
    for q in (-1, 1):  # two blades meeting in a prow
        U = unit(A(q*.94, 0, .46)); O = A(0, -.12, -3.22); W = unit(A(0, 1, -.16)); plate(m, [(0, -.42), (1.08, -.42), (1.18, -.02), (1.06, .30), (0, .56)], O, U, W, .07, BRIGHT, b=.018, edge=HAZARD); N = np.cross(U, W); N = N if N[2] < 0 else -N; Rb = np.stack([U, W, np.cross(U, W)], 1)
        for i in range(3): p = O+U*(.18+i*.34)+N*.045; box(m, p+W*-.27, (.21, .22, .018), HAZARD, b=.005, R=Rb)
        for x in (.30, .72): box(m, O+U*x+N*.05+W*.12, (.05, .56, .035), STEEL, b=.008, R=Rb)
        for y in (-.22, .06): tube(m, [(q*.30, y, -2.42), (q*.62, y, -2.90)], .05, STEEL, n=8, curve=0)
    n2 = Hull([(-3.45, 0, .06, .05, -.24, -.16, .02, .02, 0), (-3.2, 0, .13, .10, -.28, -.10, .04, .04, .01), (-2.2, 0, .30, .24, -.34, .08, .06, .08, .03), (-1.3, 0, .45, .36, -.35, .22, .06, .10, .03), J]).build(b["Nose_2"], grooves=(-2.9, -2.0, -1.2), rings=14, cap1=False)
    m = b["Nose_2"]; headlamps(m, n2, -2.0, ts=(-.8, .8), r=.045); patch(m, n2.surf("T"), -1.8, -1.35, -.5, .5, BONE); tube(m, [(0, -.2, -3.4), (0, -.2, -3.85)], lambda t: .025-.012*t, BRIGHT, n=6, curve=0); plate(m, [(0, 0), (1.1, .30), (1.35, .30), (1.35, .1)], (0, .02, -2.9), A(0, 0, 1), A(0, 1, 0), .05, TRIM)
    canopy(h, [(-1.05, 0, .30, .26, .18, .24, .04, .04, 0), (-.72, 0, .39, .31, .22, .50, .05, .10, .02), (-.2, 0, .44, .34, .30, .86, .05, .14, .03), (.35, 0, .45, .35, .32, .97, .05, .14, .03), (.80, 0, .43, .33, .34, .92, .05, .13, .02), (1.0, 0, .38, .28, .34, .80, .05, .10, 0)], (-.12, .28), side="RL")
    hatch(h, body); louvres(h, body, 1.18, 1.72, 6, .55); transom(h, body)
    patch(h, body.surf("R"), .22, .52, .15, .85, BONE); patch(h, body.surf("R"), 1.05, 1.5, .1, .7, STEEL); patch(h, body.surf("L"), -.6, -.42, .1, .9, HAZARD, bolts=(2, 3))
    turbine(b, "Engine_Main", "Fan_Main", (-1.20, .12, .95), .62, 2.9, rn=.44, nozzle="cone", patches=((.40, .56, -35, 20, PRIMER), (.12, .30, 60, 105, TRIM), (.62, .70, -80, -20, BONE)), mark="Nozzle_Main", seed=1, stators=3, num=True)
    turbine(b, "Second_0", "Second_0/Fan", (1.04, .02, 1.25), .40, 2.35, rn=.30, straps=3, patches=((.40, .54, -30, 40, BONE), (.2, .32, 70, 130, PRIMER)), mark="Nozzle_Second", seed=2, slots=(STEEL, STEEL), stators=3, rails=8)
    mount(h, -.50, -.72, .02, .06, (.05, 1.35)); mount(h, .50, .74, .02, .02, (.65, 1.75)); hoses(h, (-.30, .46, 1.0), (-1.05, .70, .45), n=3, sag=.22, r=.034); hoses(h, (.36, .42, .72), (1.0, .42, .95), n=2, sag=.16, r=.03, seed=3)
    P0 = (-.52, -.18, -.62), (-.95, -.44, -.98), (-1.65, -.50, -.72), (-2.0, -.36, -.05); bent_pipe(h, P0, r=.08); tube(h, [(-.5, -.05, -.45), (-1.2, -.62, -.2), (-1.95, -.40, .35)], .035, STEEL, n=7)
    c = (-2.12, -.32, .42); pod(b, "Pod_0", c, L=2.0, w=.24, h=.21, style=0, seed=1); fin(b["Pod_0"], (-2.14, -.14, .55), .80, .62, .34, .42, BONE, lean=-10, th=.06)
    pod(b, "Pod_1", c, L=2.0, w=.27, h=.25, style=1, mark=False); reserve(b["Pod_1"], (-2.12, .13, .36)); fin(b["Pod_1"], (-2.12, -.10, .78), .45, .5, .4, .12, PAINT, lean=-24, th=.06)
    pod(b, "Pod_2", c, L=2.0, w=.24, h=.2, style=2, mark=False); fin(b["Pod_2"], (-2.12, -.14, .35), 1.1, .5, .16, .85, TRIM, lean=-4, th=.05); plate(b["Pod_2"], [(0, 0), (.6, .0), (.75, -.42), (.5, -.42)], (-2.3, -.32, .3), A(0, 0, 1), A(1, .15, 0), .04, STEEL)
    flares(b["Pod_2"], (-2.12, -.02, .62))
    for i in range(5): pads(b[f"Pod_{i}"], [(-2.12, .4, .17)], y=-.80)
    fin(b["Fin_0"], (.37, .40, .95), 1.30, 1.05, .62, .82, PAINT, lean=7, th=.10)
    fin(b["Fin_1"], (.37, .40, .80), 1.62, .85, .34, 1.15, PAINT, lean=2, th=.08, edge=TRIM); fin(b["Fin_1"], (-.37, .40, 1.25), .7, .6, .25, .5, TRIM, lean=-18, th=.06)
    fin(b["Fin_2"], (.37, .40, 1.05), .85, 1.05, .80, .35, PAINT, lean=0, th=.12); plate(b["Fin_2"], [(-.95, .05), (.75, .05), (.75, .50), (-.95, .42)], (.2, 1.24, 1.42), A(1, 0, 0), A(0, 0, 1), .06, HAZARD); fin(b["Fin_2"], (-.42, .40, 1.1), .82, .6, .5, .35, STEEL, lean=0, th=.07)
    front_wing(b["Wing_0"], -2.72, -.36, -1.22, 1.22, chord=.50, sweep=.16)
    m = b["Wing_1"]; front_wing(m, -2.55, -.36, -1.42, 1.05, chord=.62, sweep=.45, ends=(.6, .36), slot=TRIM, end_slot=PAINT); front_wing(m, -2.35, -.08, -.95, .95, chord=.26, sweep=.2, ends=(.3, .16), slot=STEEL, flap=False, notch=False)
    m = b["Wing_2"]; front_wing(m, -2.85, -.38, -1.0, 1.0, chord=.72, sweep=.0, ends=(.75, .24), slot=STEEL, end_slot=HAZARD, th=.07, flap=False)
    for x in (-.6, 0, .6): box(m, (x, -.35, -2.86), (.1, .1, .14), HAZARD, b=.02)
    for i in range(4): pads(b[f"Wing_{i}"], [(-.42, -1.95), (.42, -1.95)])
    pads(h, [(-.62, .55, .3), (.62, .55, .3), (-.9, 1.9, .27), (.8, 1.9, .24)]); aerial(h, (-.30, .84, .86), 1.15, .30)
    flap(b, "Flap_L", (-1.20, .755, 1.05), .50, .52); flap(b, "Flap_R", (1.04, .44, 1.15), .36, .46); mast(b, (0, .80, .92), 1.15); skids(b, .72, -1.7, 1.9); fit_seven(b, J, sides)

def reserve(m, at, L=1.15, r=.23):
    """A fat fuel drum strapped on top of the pod."""
    lathe(m, [(0, -L/2), (r*.55, -L/2), (r*.92, -L/2+.09), (r, -L/2+.17), (r, -.10), (r, .10), (r, L/2-.17), (r*.92, L/2-.09), (r*.55, L/2), (0, L/2)], at, [BONE, BONE, BONE, BONE, HAZARD, BONE, BONE, BONE, BONE, BONE], n=24, wear=[.2, .5, .5, 0, .3, 0, .5, .5, .2, 0], smooth=50); x, y, z = at
    for q in (-.30, .30): torus(m, (x, y, z+q), r+.008, .018, STEEL, axis=(0, 0, 1), n=24, k=5)
    tube(m, [(x, y+r-.02, z-.18), (x, y+r+.07, z-.18)], .06, ACCENT, n=12, curve=0); tube(m, [(x, y+.05, z+L/2-.03), (x, y-.02, z+L/2+.16), (x+.02, y-.24, z+L/2+.18)], .03, RUBBER, n=7)

def flares(m, at):
    """A clutch of red flares, one already lit."""
    x, y, z = at
    for i, (dx, dy, h) in enumerate(((-.10, .0, .0), (.10, .0, .05), (0, .15, -.04), (-.19, .15, .08), (.19, .15, .02))):
        c = A(x+dx, y+dy, z-h); lathe(m, [(0, -.42), (.052, -.42), (.075, -.40), (.075, .30), (.085, .31), (.085, .40), (.05, .41), (0, .41)], c, [BRIGHT, BRIGHT, ACCENT, STEEL, BONE, BONE, G_TAIL if i == 2 else BLACK, G_TAIL if i == 2 else BLACK], n=12, wear=[.4]*8)
    for q in (-.16, .16): box(m, (x, y+.08, z+q), (.60, .035, .06), STEEL, b=.008); box(m, (x, y-.09, z+q), (.36, .10, .06), STEEL, b=.008)

def hatch(m, H, z0=.98, z1=1.12):
    """Filler cap and pipework behind the canopy."""
    if low(): return
    p, n = H.surf("T")((z0+z1)/2+.02, -.62); tube(m, [p, p+n*.07], .06, BRIGHT, n=10, curve=0); torus(m, p+n*.07, .05, .012, ACCENT, axis=n, n=14, k=5)
    for i in range(3): a = H.surf("T")(z0, .30+.16*i, .02)[0]; tube(m, [a+A(0, -.02, 0), a+A(0, .05, .06), a+A(0, .02, .7), a+A(0, -.06, .82)], .021, [STEEL, RUBBER, BRIGHT][i], n=6, curve=4)

def vex(b):
    """Square-shouldered and upright: big turbine right, tall blade fin left, twin stacks, broad blunt snout."""
    h = b["Hull"]; h.projs = [num_right(.66, .12, -.55, .62), num_left(-.66, .12, .2, .62), num_rear(0, .16, 2.2, .72), num_nose(0, .8, -.62, .5)]; b["Engine_Main"].projs = [num_right(1.9, .1, .8, .62)]
    H = Hull([(-2.62, 0, .52, .50, -.30, .02, .07, .10, 0), (-2.46, 0, .60, .57, -.36, .10, .09, .13, .01), (-1.6, 0, .64, .58, -.38, .26, .08, .13, .02), (-.7, 0, .67, .60, -.38, .44, .08, .12, .02), (.4, 0, .67, .60, -.38, .56, .08, .12, .02), (1.9, 0, .66, .59, -.36, .56, .08, .12, .01), (2.18, 0, .60, .54, -.32, .48, .08, .12, 0)]).build(h, grooves=(-2.1, -1.15, .75, 1.55), rings=20)
    headlamps(h, H, -2.28, ts=(-.8, .8), r=.065); patch(h, H.surf("T"), -1.75, -1.3, -.7, .1, STEEL); patch(h, H.surf("T"), -1.05, -.88, -.95, .95, HAZARD, bolts=(1, 5)); patch(h, H.surf("L"), .55, 1.05, .1, .8, TRIM, bolts=(3, 2)); patch(h, H.surf("R"), -1.55, -1.05, .1, .8, PRIMER); patch(h, H.surf("L"), -1.6, -1.3, .1, .9, ACCENT)
    for i in range(6 if not low() else 0): box(h, (-.35+i*.14, -.14, -2.63), (.05, .22, .05), BLACK, b=.006)
    canopy(h, [(-.98, 0, .40, .36, .28, .42, .04, .05, 0), (-.72, 0, .47, .41, .30, .92, .05, .08, .01), (-.4, 0, .49, .43, .40, 1.10, .05, .09, .01), (.35, 0, .49, .43, .42, 1.12, .05, .09, .01), (.55, 0, .46, .38, .42, 1.0, .05, .09, 0)], (-.42, .0), slit_t=(.42, .74), side="LR")
    louvres(h, H, .95, 1.75, 8, .6); hatch(h, H, .62, .76); transom(h, H, w=.9)
    turbine(b, "Engine_Main", "Fan_Main", (1.36, .18, .92), .68, 2.7, rn=.52, nozzle="petal", patches=((.38, .55, -40, 5, ACCENT), (.40, .54, -110, -60, PRIMER)), stripe=None, mark="Nozzle_Main", seed=3, stators=3, slots=(PAINT, STEEL), num=True, blades=12)
    turbine(b, "Second_0", "Second_0/Fan", (-1.10, -.02, 1.22), .39, 2.1, rn=.31, nozzle="petal", straps=3, patches=((.40, .54, -40, 30, ACCENT),), mark="Nozzle_Second", seed=4, slots=(STEEL, STEEL), rails=8)
    mount(h, .6, .82, .06, .1, (.1, 1.35)); mount(h, -.6, -.82, .02, 0, (.7, 1.6)); hoses(h, (.42, .56, .95), (1.2, .82, .42), n=3, sag=.24, r=.036, slots=(RUBBER, STEEL, RUBBER)); hoses(h, (-.45, .52, .65), (-1.05, .38, .85), n=2, sag=.15, seed=5)
    bent_pipe(h, [(.62, -.18, -.62), (1.1, -.44, -.98), (1.85, -.48, -.72), (2.25, -.34, 0)], r=.085); tube(h, [(.6, -.2, .4), (1.4, -.62, .4), (2.2, -.36, .5)], .035, STEEL, n=7)
    pod(b, "Pod_0", (2.36, -.30, .50), L=1.75, w=.23, h=.25, style=1, seed=2); fin(b["Pod_0"], (2.36, -.06, .55), 1.05, .72, .42, .45, TRIM, lean=8, th=.07, top="cut")
    fin(b["Fin_0"], (-.50, .48, 1.05), 1.72, .95, .55, .42, PAINT, lean=-3, th=.09, top="cut", edge=TRIM)
    for x in (-.17, .17):  # twin stacks
        tube(h, [(x, .5, .78), (x, 1.02, .80), (x*1.1, 1.30, .95), (x*1.15, 1.38, 1.12)], .075, HEAT, n=10, heat=(.1, .78)); torus(h, (x, .92, .795), .08, .02, STEEL, n=14, k=6)
    front_wing(b["Wing_0"], -2.68, -.34, -1.40, 1.40, chord=.40, sweep=.05, ends=(.36, .30), slot=TRIM, th=.07, flap=False, notch=False)
    for x in (-1.0, 1.0): tube(h, [(x*.55, -.1, -2.2), (x*.95, .0, -2.1), (x*1.05, -.3, -2.45)], .035, STEEL, n=7)
    pads(h, [(-.48, -1.9), (.48, -1.9), (-.7, 1.7, .27), (.8, 1.7, .3)]); pads(b["Pod_0"], [(2.36, .5, .17)]); aerial(h, (.42, .55, 1.85), 1.35, .2); aerial(h, (-.38, 1.1, .3), .55, .06)
    flap(b, "Flap_L", (-1.10, .39, 1.05), .36, .46); flap(b, "Flap_R", (1.36, .88, 1.0), .52, .52); mast(b, (.0, .56, 1.20), 1.45); skids(b, .82, -1.6, 1.8)

def doc(b):
    """A rounded ambulance of a hauler under a big shield hoop. Cab right at the front."""
    h = b["Hull"]; h.projs = [num_right(.8, .16, .55, .66), num_left(-.8, .16, .1, .66), num_rear(0, .24, 2.1, .72), num_nose(0, .8, -2.05, .46)]
    H = Hull([(-2.62, 0, .50, .38, -.30, .06, .12, .14, .02), (-2.40, 0, .66, .52, -.40, .26, .16, .22, .03), (-1.7, 0, .78, .60, -.42, .46, .18, .26, .05), (-.5, 0, .82, .62, -.42, .66, .18, .28, .06), (.9, 0, .82, .60, -.42, .68, .18, .28, .06), (1.85, 0, .74, .54, -.38, .58, .18, .26, .04), (2.12, 0, .60, .42, -.30, .44, .16, .22, .02)]).build(h, grooves=(-2.2, -.62, .30, 1.25), rings=20, bands=((-.62, -.44, TRIM), (1.25, 1.43, TRIM)))
    canopy(h, [(-2.02, 0, .36, .30, .26, .34, .04, .05, 0), (-1.75, 0, .52, .42, .28, .74, .10, .16, .03), (-1.25, 0, .58, .46, .38, .98, .10, .22, .05), (-.75, 0, .56, .44, .46, .98, .10, .22, .05), (-.48, 0, .46, .34, .50, .84, .08, .16, .03)], (-1.45, -.98), slit_t=(.25, .62), side="RL", brow=BONE)
    for s in (-1, 1):  # big round eyes
        tube(h, [(s*.40, -.02, -2.30), (s*.40, -.02, -2.62)], .15, STEEL, n=16, curve=0); tube(h, [(s*.40, -.02, -2.55), (s*.40, -.02, -2.635)], .115, G_LAMP, n=16, curve=0)
    # shield hoop with emitters: the clinic coil, which a duel can take
    o = b["Own_Coil"]
    cy, zz, Rr = .28, .72, 1.52
    torus(o, (0, cy, zz), Rr, .075, TRIM, axis=(0, 0, 1), n=48, k=8, arc=(math.radians(-20), math.radians(200))); torus(o, (0, cy, zz-.13), Rr-.04, .025, BRIGHT, axis=(0, 0, 1), n=40, k=5, arc=(math.radians(-14), math.radians(194)))
    for a in (-18, 18, 54, 90, 126, 162, 198):
        q = math.radians(a); d = A(math.cos(q), math.sin(q), 0); u = A(0, cy, zz)+d*Rr; box(o, u, (.26, .20, .30), BONE, b=.03, R=RZ(a)); box(o, u+d*-.10, (.03, .11, .17), G_VISOR, b=.006, R=RZ(a))
    for s in (-1, 1): tube(o, [(s*.45, .62, .72), (s*.80, 1.54, .72)], .04, STEEL, n=8, curve=0); tube(o, [(s*.55, -.2, .72), (s*1.44, -.15, .72)], .055, STEEL, n=8, curve=0); tube(o, [(s*.45, .60, 1.5), (s*.62, 1.62, .78)], .026, STEEL, n=6, curve=0)
    turbine(b, "Engine_Main", "Fan_Main", (1.14, .02, 1.55), .50, 2.3, rn=.39, nozzle="bell", patches=((.42, .56, -30, 30, BONE),), mark="Nozzle_Main", seed=6, slots=(PAINT, STEEL), stripe=TRIM, blades=9, stators=3, cage=True)
    turbine(b, "Second_0", "Second_0/Fan", (-1.08, -.04, 1.55), .36, 1.9, rn=.28, nozzle="bell", straps=2, patches=((.40, .54, -40, 30, PRIMER),), mark="Nozzle_Second", seed=7, slots=(TRIM, STEEL), rails=5)
    mount(h, .7, .8, 0, 0, (1.0, 2.0)); mount(h, -.7, -.85, 0, 0, (1.0, 1.9)); louvres(h, H, 1.45, 1.85, 5, .6); transom(h, H, w=.95); hoses(o, (.3, .7, .5), (.1, 1.74, .74), n=3, sag=-.10, r=.03); hoses(h, (.42, .64, 1.0), (1.05, .5, 1.1), n=3, sag=.16, r=.032, seed=8)
    bent_pipe(h, [(-.75, -.24, -.4), (-1.2, -.46, -.65), (-1.75, -.48, -.3), (-2.0, -.36, .2)], r=.075); pod(b, "Pod_0", (-2.08, -.34, .72), L=1.55, w=.21, h=.21, slot=TRIM, style=0, seed=3); fin(b["Pod_0"], (-2.08, -.17, .85), .5, .5, .36, .2, BONE, lean=-14, th=.06)
    crate(h, (-.02, .82, .16), (.72, .26, .62), TRIM); crate(h, (.12, 1.02, .10), (.42, .16, .36), BONE, R=RY(12))
    for z0 in (-.35, .45): patch(h, H.surf("R"), z0-.35, z0-.02, .1, .8, STEEL if z0 < 0 else PRIMER)
    patch(h, H.surf("L"), .55, .98, .1, .8, STEEL); fin(b["Fin_0"], (0, .60, 1.45), .75, .62, .5, .28, PAINT, th=.10, edge=TRIM)
    front_wing(b["Wing_0"], -2.72, -.38, -1.12, 1.12, chord=.45, sweep=.30, ends=(.40, .24), slot=TRIM, end_slot=BONE)
    pads(h, [(-.55, -1.6, .3), (.55, -1.6, .3), (-.6, 1.5, .3), (.6, 1.5, .3)]); pads(b["Pod_0"], [(-2.08, .7, .16)]); aerial(h, (-.42, .94, -.72), .9, .2)
    flap(b, "Flap_L", (-1.08, .355, 1.55), .34, .44); flap(b, "Flap_R", (1.14, .55, 1.55), .42, .5); mast(b, (0, .68, .98), 1.55, slot=TRIM); skids(b, .85, -1.7, 1.8)

def hob(b):
    """Main turbine rides on the back like a rucksack, over a narrow caged hull hung with cargo and flags."""
    h = b["Hull"]; h.projs = [num_right(.5, -.02, -.35, .56), num_left(-.5, -.02, -.9, .5), num_rear(0, -.02, 2.2, .54), num_nose(0, .4, -2.05, .42)]; b["Engine_Main"].projs = [num_right(.8, 1.05, .7, .6), num_left(-.4, 1.05, .7, .6)]
    H = Hull([(-2.75, 0, .30, .26, -.30, -.06, .05, .06, 0), (-2.6, 0, .38, .34, -.35, .02, .06, .08, .01), (-1.8, 0, .44, .39, -.37, .16, .06, .09, .02), (-.6, 0, .50, .44, -.38, .28, .06, .09, .02), (1.2, 0, .50, .44, -.38, .28, .06, .09, .01), (2.2, 0, .44, .39, -.32, .22, .06, .09, 0)]).build(h, grooves=(-2.2, -.7, .4, 1.4), rings=18)
    canopy(h, [(-1.98, 0, .28, .24, .08, .20, .04, .05, 0), (-1.7, 0, .37, .30, .10, .56, .05, .12, .03), (-1.2, 0, .40, .32, .16, .74, .05, .14, .04), (-.75, 0, .38, .30, .20, .72, .05, .13, .03), (-.55, 0, .30, .23, .22, .58, .05, .10, .01)], (-1.42, -1.0), side="RL", brow=TRIM)
    turbine(b, "Engine_Main", "Fan_Main", (.18, 1.00, .92), .60, 2.55, rn=.44, nozzle="ring", patches=((.40, .55, -60, -15, TRIM), (.12, .30, 40, 80, PRIMER)), mark="Nozzle_Main", seed=9, blades=10, stators=4, cage=True, num=True, slots=(PAINT, STEEL))
    for z in (.25, 1.45):  # cradle
        for s in (-1, 1): tube(h, [(s*.36, .22, z), (.18+s*.50, .62, z)], .05, STEEL, n=8, curve=0); tube(h, [(s*.36, .22, z+.3), (.18+s*.50, .62, z)], .028, TRIM, n=6, curve=0)
        torus(h, (.18, 1.0, z), .64, .035, TRIM, axis=(0, 0, 1), n=30, k=6)
    turbine(b, "Second_0", "Second_0/Fan", (-.95, -.06, 1.35), .36, 1.9, rn=.27, nozzle="ring", straps=2, mark="Nozzle_Second", seed=10, slots=(STEEL, STEEL), patches=((.38, .55, -50, 20, TRIM),)); mount(h, -.45, -.68, -.02, -.02, (.85, 1.8))
    louvres(h, H, 1.55, 2.0, 5, .6); transom(h, H, w=.95); headlamps(h, H, -2.42)
    # cargo on the right running board, bumper bars all round
    box(h, (.86, -.28, .55), (.62, .06, 1.7), STEEL, b=.015); crate(h, (.84, -.02, .05), (.46, .44, .56), BONE); crate(h, (.88, -.07, .68), (.44, .34, .5), TRIM, R=RY(7)); crate(h, (.82, .28, .12), (.34, .18, .38), PRIMER, R=RY(-9)); tube(h, [(.86, -.12, 1.05), (.86, -.12, 1.42)], .15, HAZARD, n=14, curve=0)
    bar = lambda *p, r=.035: tube(h, list(p), r, TRIM, n=8, curve=4)
    bar((-.62, -.12, -2.35), (-.60, -.12, -2.8), (0, -.12, -2.98), (.60, -.12, -2.8), (.62, -.12, -2.35)); bar((-.42, .12, -2.3), (-.40, .14, -2.72), (0, .14, -2.86), (.40, .14, -2.72), (.42, .12, -2.3))
    for x in (-.45, .45): tube(h, [(x, -.34, -2.8), (x, .14, -2.70)], .03, TRIM, n=7, curve=0)
    bar((-.48, .1, -.5), (-.72, .10, -.35), (-.74, .1, .6), (-.5, .1, .8)); bar((1.2, -.2, -.35), (1.24, .16, -.2), (1.24, .16, 1.2), (1.2, -.2, 1.4)); bar((-.42, .24, -.6), (-.42, .95, -.62), (.42, .95, -.62), (.42, .24, -.6), r=.03)
    hoses(h, (-.3, .28, .1), (-.38, .82, .5), n=3, sag=.05, r=.034, spread=.12); hoses(h, (-.36, .26, .85), (-.9, .30, 1.0), n=2, sag=.12, seed=4)
    bent_pipe(h, [(.5, -.24, -.5), (1.0, -.46, -.75), (1.55, -.46, -.35), (1.75, -.34, .2)], r=.075); pod(b, "Pod_0", (1.84, -.32, .75), L=1.7, w=.24, h=.24, style=0, seed=4); fin(b["Pod_0"], (1.84, -.12, .85), .62, .55, .42, .18, TRIM, lean=12, th=.06)
    fin(h, (-.42, .22, 1.15), .95, .85, .55, .45, TRIM, lean=-26, th=.08); front_wing(b["Wing_0"], -2.5, -.40, -1.05, 1.05, chord=.40, sweep=.12, ends=(.34, .26), slot=TRIM)
    pads(b["Pod_0"], [(1.84, .75, .17)]); aerial(h, (-.3, .70, -.68), 1.5, .28, flag=TRIM); aerial(h, (.40, .24, 2.0), 1.55, .35, flag=HAZARD); aerial(h, (-.38, .22, 2.0), 1.1, .3); pads(h, [(-.42, -1.8), (.42, -1.8), (-.55, 1.5, .28), (.75, 1.3, .3)])
    flap(b, "Flap_L", (-.95, .325, 1.25), .34, .44); flap(b, "Flap_R", (.18, 1.62, 1.0), .5, .5); mast(b, (-.02, .66, -.44), 1.35, slot=ACCENT); skids(b, .70, -1.7, 1.7, top=-.4)

def silas(b):
    """A needle with a wide gilded V tail and a rank of organ pipes. Built to be looked at."""
    h = b["Hull"]; h.projs = [num_right(.45, .06, -.62, .6), num_left(-.45, .06, -1.0, .6), num_rear(0, .12, 2.3, .54), num_nose(0, .6, -1.62, .42)]
    H = Hull([(-3.55, 0, .05, .04, -.22, -.13, .02, .02, 0), (-3.3, 0, .12, .10, -.27, -.07, .05, .05, .01), (-2.4, 0, .27, .23, -.33, .08, .08, .10, .03), (-1.2, 0, .44, .36, -.37, .26, .10, .13, .04), (.3, 0, .52, .42, -.38, .42, .11, .14, .04), (1.7, 0, .48, .40, -.35, .42, .10, .13, .03), (2.35, 0, .34, .28, -.24, .28, .08, .10, .01)]).build(h, grooves=(-2.95, -1.75, .85, 1.7), rings=22, bands=((-3.55, -2.95, TRIM),))
    canopy(h, [(-1.45, 0, .16, .12, .10, .22, .04, .04, 0), (-1.1, 0, .29, .22, .14, .52, .06, .12, .04), (-.4, 0, .39, .29, .26, .86, .08, .18, .06), (.3, 0, .38, .28, .34, .90, .08, .18, .06), (.85, 0, .24, .16, .36, .70, .06, .10, .03), (1.15, 0, .10, .08, .36, .50, .03, .04, 0)], (-.45, .12), slit_t=(.34, .62), side="RL", brow=TRIM, rings=11)
    for s in (-1, 1):  # gilded scallops and marquee studs
        S = H.surf("R" if s > 0 else "L")
        for i in range(4 if not low() else 0): z = -2.6+i*.30; patch(h, S, z, z+.22, .15, .62, TRIM, th=.010, bolts=None, na=1, nb=1)
        for i in range(7 if not low() else 0): p, n = S(-.95+i*.23, .93, .01); tube(h, [p, p+n*.03], .032, STEEL, n=8, curve=0); tube(h, [p+n*.02, p+n*.045], .022, G_VISOR, n=8, curve=0)
        fin(h, (s*.30, .34, .95), 1.85, 1.05, .48, 1.0, PAINT, lean=s*33, th=.08, top="cut", edge=TRIM); f = RZ(-s*33) @ A(0, 1, 0)
        plate(h, [(0, 0), (.70, 0), (.62, .26), (.14, .26)], A(s*.30, .34, .95)+f*1.62+A(0, 0, .90), A(0, 0, 1), f, .10, TRIM)
    for i, (x, hh) in enumerate(((-.26, .55), (-.13, .74), (0, .92), (.13, .74), (.26, .55))):  # organ pipes
        y = .40; tube(h, [(x, y, 1.42), (x, y+hh*.6, 1.44), (x, y+hh, 1.60)], .052, HEAT if i % 2 else BRIGHT, n=9, heat=(0, .8), curve=3); lathe(h, [(.052, -.03), (.066, -.03), (.066, .03), (.052, .03)], (x, y+hh*.35, 1.43), TRIM, n=12, R=RX(-90))
    turbine(b, "Engine_Main", "Fan_Main", (-1.10, .02, 1.15), .56, 2.7, rn=.40, nozzle="petal", patches=((.40, .55, -30, 30, TRIM),), mark="Nozzle_Main", seed=11, blades=14, slots=(PAINT, STEEL), stripe=TRIM, strap_slot=TRIM, lip=TRIM, straps=3)
    turbine(b, "Second_0", "Second_0/Fan", (1.02, .0, 1.35), .42, 2.2, rn=.31, nozzle="petal", mark="Nozzle_Second", seed=12, slots=(PAINT, STEEL), strap_slot=TRIM, lip=TRIM, stripe=TRIM, straps=2)
    mount(h, -.45, -.68, 0, 0, (.4, 1.6)); mount(h, .45, .75, 0, 0, (.7, 1.75)); transom(h, H, w=.95, lamps=True, vent=False); hoses(h, (-.3, .42, .95), (-1.0, .55, .6), n=2, sag=.2); hoses(h, (.32, .42, .95), (.95, .43, .95), n=2, sag=.15, seed=6)
    bent_pipe(h, [(.42, -.16, -.7), (1.0, -.40, -1.0), (1.75, -.42, -.8), (2.05, -.32, -.2)], r=.06, slot=BRIGHT); pod(b, "Pod_0", (2.12, -.30, .35), L=2.2, w=.21, h=.19, style=2, seed=5); fin(b["Pod_0"], (2.12, -.12, .45), .72, .60, .22, .55, TRIM, lean=18, th=.05)
    front_wing(b["Wing_0"], -2.65, -.34, -1.25, 1.25, chord=.42, sweep=.55, ends=(.55, .30), slot=TRIM, end_slot=PAINT, th=.04); headlamps(h, H, -1.95, ts=(-.9, .9), r=.05); patch(h, H.surf("R"), .55, .95, .1, .7, PRIMER); patch(h, H.surf("L"), .2, .55, .1, .8, STEEL)
    pads(h, [(-.35, -1.7, .24), (.35, -1.7, .24), (-.65, 1.6, .27), (.65, 1.6, .27)]); pads(b["Pod_0"], [(2.12, .4, .16)]); aerial(h, (.0, .72, .80), 1.2, .5)
    flap(b, "Flap_L", (-1.10, .60, 1.2), .46, .52); flap(b, "Flap_R", (1.02, .44, 1.35), .36, .46); mast(b, (0, .42, 1.12), 1.75, slot=ACCENT); skids(b, .70, -1.8, 1.8)

def latch(b):
    """A door wedge with a dozer blade. Very low, very wide, flat rear wing, spikes down the flanks."""
    h = b["Hull"]; h.projs = [num_right(.95, -.1, .1, .5), num_left(-.95, -.1, -.35, .5), num_rear(0, .0, 2.0, .56), num_nose(.0, .2, -1.45, .74), (A(-.80, .08, -2.8), A(-1, 0, 0), A(0, 1, 0), A(0, 0, -1), .72, .36)]
    H = Hull([(-2.45, 0, .86, .80, -.38, -.18, .05, .06, 0), (-1.8, 0, .92, .82, -.40, .0, .06, .08, .01), (-.7, 0, .96, .82, -.40, .18, .06, .10, .02), (.8, 0, .92, .78, -.40, .30, .06, .11, .02), (1.75, 0, .74, .62, -.36, .26, .06, .10, .01), (2.0, 0, .66, .54, -.30, .20, .06, .10, 0)]).build(h, grooves=(-2.0, -.95, .55, 1.4), rings=18, bands=((-2.0, -1.88, TRIM),))
    canopy(h, [(-1.05, 0, .50, .44, .04, .14, .04, .04, 0), (-.7, 0, .56, .46, .08, .42, .05, .10, .02), (-.2, 0, .56, .45, .16, .58, .05, .12, .02), (.4, 0, .52, .40, .22, .56, .05, .12, .02), (.75, 0, .42, .32, .22, .42, .05, .08, 0)], (-.38, .1), slit_t=(.30, .66), side="RL", brow=HAZARD)
    # dozer blade: two angled plates, teeth, rams. It is the snow plough, numbered as on Seven's craft
    o = b["Nose_1"]; o.projs = h.projs
    for s in (-1, 1):
        U = unit(A(s*1.0, 0, .30)); O = A(0, -.10, -2.98); W = unit(A(0, 1, -.22)); plate(o, [(0, -.42), (1.62, -.42), (1.70, .0), (1.50, .38), (0, .30)], O, U, W, .08, PAINT, b=.02, edge=TRIM, num=True); N = np.cross(U, W); N = N if N[2] < 0 else -N
        for i in range(4): p = O+U*(.10+i*.37)+N*.052; R = np.stack([U, W, np.cross(U, W)], 1); box(o, p + W*-.24, (.20, .26, .018), HAZARD, b=.005, R=R)
        for i in range(5): p = O+U*(.10+i*.36)-W*.40; q = [p+U*-.06, p+U*.06, p-W*.10+N*.14]; tube(o, [p+N*-.02, p-W*.03+N*.17], lambda t: .06*(1-t*.8), BRIGHT, n=5, curve=0)
        for y in (-.28, .02): tube(o, [(s*.55, y*.5-.1, -2.3), (s*.80, y, -2.74)], .055, BRIGHT, n=8, curve=0); tube(o, [(s*.45, y*.5-.1, -2.1), (s*.68, y*.75, -2.52)], .08, STEEL, n=9, curve=0)
        for i in range(3): z = -1.45+i*.42; w = 1.0; tube(h, [(s*.90, -.18, z), (s*1.22, -.16, z-.08)], lambda t: .085*(1-t*.85), BRIGHT, n=6, curve=0); box(h, (s*.93, -.18, z), (.08, .26, .28), TRIM, b=.02)
        for i in range(3 if not low() else 0): headlamp = (s*(.35+.2*i), .06-.05*i, -1.98); tube(h, [A(*headlamp)+A(0, 0, .16), A(*headlamp)], .075, STEEL, n=10, curve=0); tube(h, [A(*headlamp)+A(0, 0, .02), A(*headlamp)+A(0, 0, -.01)], .058, G_LAMP, n=10, curve=0)
        tube(h, [(s*.58, .10, -.95), (s*.60, .50, -.55), (s*.56, .72, .1), (s*.50, .50, .85), (s*.55, .26, 1.1)], .038, TRIM, n=8, curve=5)  # cage
        plate(h, [(0, 0), (.62, 0), (.75, .78), (.30, .78)], (s*.62, .20, 1.25), A(0, 0, 1), A(s*.10, 1, 0), .06, TRIM)
    tube(h, [(-.56, .72, .1), (.56, .72, .1)], .036, TRIM, n=8, curve=0)
    for x in (-.36, -.12, .12, .36): tube(h, [(x, .80, .16), (x, .80, .03)], .085, STEEL, n=10, curve=0); tube(h, [(x, .80, .05), (x, .80, .015)], .066, G_LAMP, n=10, curve=0)
    # tail plane
    plate(h, [(-1.72, .10), (0, 0), (1.72, .10), (1.72, .62), (.4, .56), (-.4, .56), (-1.30, .62), (-1.42, .48), (-1.72, .50)], (0, .98, 1.55), A(1, 0, 0), A(0, 0, 1), .06, PAINT, edge=TRIM); box(h, (0, 1.03, 2.13), (2.5, .10, .03), HAZARD, b=.006, R=RX(-20))
    for s in (-1, 1): plate(h, [(-.12, -.20), (.60, -.20), (.66, .16), (.0, .16)], (s*1.73, .99, 1.58), A(0, 0, 1), A(0, 1, 0), .05, TRIM)
    turbine(b, "Engine_Main", "Fan_Main", (1.38, .04, .98), .58, 2.5, rn=.46, nozzle="ring", patches=((.40, .55, -60, 0, TRIM), (.38, .56, 40, 100, STEEL)), mark="Nozzle_Main", seed=13, blades=8, stators=4, cage=True, slots=(PAINT, STEEL), strap_slot=TRIM)
    turbine(b, "Second_0", "Second_0/Fan", (-1.24, -.02, 1.15), .45, 2.1, rn=.35, nozzle="ring", mark="Nozzle_Second", seed=14, blades=8, slots=(PAINT, STEEL), strap_slot=TRIM, straps=2, patches=((.4, .55, -30, 30, PRIMER),)); mount(h, .7, .85, 0, 0, (.5, 1.4)); mount(h, -.7, -.85, 0, 0, (.7, 1.4))
    louvres(h, H, 1.0, 1.55, 6, .55); transom(h, H, w=.95); hoses(h, (.45, .28, .9), (1.3, .60, .55), n=3, sag=.2, r=.036); hoses(h, (-.45, .28, .95), (-1.1, .43, .75), n=2, sag=.12, seed=2)
    bent_pipe(h, [(-.85, -.24, -.2), (-1.35, -.50, -.4), (-1.95, -.48, -.1), (-2.1, -.38, .3)], r=.09); pod(b, "Pod_0", (-2.14, -.36, .85), L=1.45, w=.24, h=.21, style=1, seed=6); fin(b["Pod_0"], (-2.14, -.16, .95), .42, .6, .42, .22, TRIM, lean=-20, th=.07)
    patch(h, H.surf("T"), -.85, -.45, .62, 1., PRIMER); patch(h, H.surf("T"), -1.75, -1.15, -.95, -.6, STEEL, bolts=(3, 2)); patch(h, H.surf("T"), .1, .5, -1., -.72, PRIMER)
    pads(h, [(-.62, -1.6, .3), (.62, -1.6, .3), (-.75, 1.3, .3), (.75, 1.3, .3)]); pads(b["Pod_0"], [(-2.14, .85, .17)]); aerial(h, (-.62, .22, 1.0), .85, .25)
    flap(b, "Flap_L", (-1.24, .45, 1.0), .40, .46); flap(b, "Flap_R", (1.38, .64, .85), .48, .5); mast(b, (0, .28, .95), 1.75, slot=TRIM); skids(b, .90, -1.7, 1.6)

def quill(b):
    """A travelling pylon: stacked engines right, lattice spire with crossarms, hooded cab, live coils round the nose."""
    h = b["Hull"]; h.projs = [num_right(.42, .15, -.6, .56), num_left(-.42, .15, .3, .56), num_rear(-.05, .16, 2.1, .56), num_nose(0, .6, -1.42, .4)]
    H = Hull([(-2.85, 0, .20, .10, -.28, .12, .05, .05, .02), (-2.65, 0, .27, .15, -.34, .22, .06, .07, .03), (-1.5, 0, .38, .24, -.38, .40, .07, .10, .05), (-.2, 0, .45, .32, -.38, .58, .07, .11, .06), (1.2, 0, .45, .34, -.38, .60, .07, .11, .05), (2.1, 0, .36, .27, -.30, .46, .07, .10, .02)]).build(h, grooves=(-1.35, .1, 1.2), rings=18)
    for i, z in enumerate((-2.45, -2.25, -2.05, -1.85)):  # nose coils
        cx, wb, wt, y0, y1, *_ = H.sec(z); P = [(-wb-.05, y0-.04, z), (-wb-.04, (y0+y1)/2, z), (-wt-.03, y1+.02, z), (0, y1+.09, z), (wt+.03, y1+.02, z), (wb+.04, (y0+y1)/2, z), (wb+.05, y0-.04, z)]; tube(h, P, .042, G_MAST if i % 2 else BRIGHT, n=7, curve=3)
    canopy(h, [(-1.30, 0, .22, .10, .28, .46, .03, .04, .0), (-.95, 0, .34, .15, .32, .94, .05, .08, .06), (-.35, 0, .40, .18, .44, 1.28, .05, .10, .08), (.25, 0, .38, .17, .50, 1.24, .05, .10, .06), (.55, 0, .28, .12, .50, 1.0, .05, .06, 0)], (-.55, -.10), slit_t=(.30, .52), side="RL", brow=TRIM, roof=False)
    # lattice spire: the lightning rod, which a duel can take
    o = b["Own_Mast"]
    bx, bz, top = -.05, 1.50, 2.75; lev = [(.42, .30), (.95, .22), (1.45, .155), (1.95, .10), (top, .035)]; crn = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
    for (y0, r0), (y1, r1) in zip(lev[:-1], lev[1:]):
        for i in range(4):
            a, c = crn[i], crn[(i+1) % 4]; P = lambda s, y, r: (bx+s[0]*r, y, bz+s[1]*r); tube(o, [P(a, y0, r0), P(a, y1, r1)], .030, PAINT, n=5, curve=0)
            if not low(): tube(o, [P(a, y0, r0), P(c, y1, r1)], .016, STEEL, n=4, curve=0); tube(o, [P(c, y0, r0), P(a, y1, r1)], .016, STEEL, n=4, curve=0); tube(o, [P(a, y1, r1), P(c, y1, r1)], .018, STEEL, n=4, curve=0)
    for y, w in ((1.62, 1.05), (2.22, .72)):  # crossarms with hanging insulators
        plate(o, [(-w, .0), (0, -.05), (w, .0), (0, .13)], (bx, y, bz), A(1, 0, 0), A(0, 1, 0), .07, TRIM, b=.012)
        for s in (-1, 1): lathe(o, [(0, 0), (.02, 0), (.075, .05), (.02, .07), (.075, .12), (.02, .14), (.075, .19), (.02, .21), (.03, .28), (0, .28)], (bx+s*(w-.05), y, bz), [STEEL, TRIM, TRIM, TRIM, TRIM, TRIM, TRIM, STEEL, G_MAST, STEEL], n=12, R=RX(90), closed=False)
    tube(o, [(bx-1.0, 1.36, bz), (-1.3, .7, 1.2), (-1.75, .05, .9)], .016, RUBBER, n=5, curve=6); tube(o, [(bx+1.0, 1.36, bz), (1.15, 1.2, 1.3), (1.0, 1.08, 1.0)], .016, RUBBER, n=5, curve=5); tube(o, [(bx, 1.95, bz-.1), (-.1, 1.5, .8), (0, 1.22, .3)], .014, RUBBER, n=5)
    turbine(b, "Engine_Main", "Fan_Main", (1.02, .55, 1.0), .54, 2.7, rn=.41, nozzle="cone", patches=((.40, .55, 20, 70, TRIM),), mark="Nozzle_Main", seed=15, blades=13, slots=(PAINT, STEEL), stators=3)
    turbine(b, "Second_0", "Second_0/Fan", (1.0, -.40, 1.20), .34, 2.1, rn=.26, nozzle="cone", mark="Nozzle_Second", seed=16, slots=(STEEL, STEEL), straps=2); mount(h, .4, .55, .35, .45, (.3, 1.5)); mount(h, .4, .72, -.25, -.35, (.6, 1.7)); tube(h, [(1.40, .35, .5), (1.36, -.35, .7)], .04, STEEL, n=7, curve=0)
    hoses(h, (.25, .6, .8), (.9, 1.05, .5), n=3, sag=.12, slots=(RUBBER, G_MAST, STEEL)); louvres(h, H, .72, 1.12, 4, .5); transom(h, H, w=1.0)
    bent_pipe(h, [(-.42, -.05, -.4), (-.9, -.30, -.7), (-1.5, -.36, -.4), (-1.75, -.26, .15)], r=.08); pod(b, "Pod_0", (-1.82, -.22, .72), L=2.1, w=.27, h=.26, style=0, seed=7); fin(b["Pod_0"], (-1.82, .02, .75), .95, .75, .30, .55, PAINT, lean=0, th=.07, edge=TRIM); mount(h, -.4, -1.6, -.1, -.2, (1.0,), th=.1)
    for z in (-.1, .15): torus(h, (-1.82, -.22, z), .32, .03, G_MAST if z > 0 else BRIGHT, axis=(0, 0, 1), n=20, k=6)
    front_wing(b["Wing_0"], -2.72, -.36, -.95, .95, chord=.36, sweep=.05, ends=(.30, .60), slot=TRIM, end_slot=PAINT, endh=.25, flap=False, notch=False); headlamps(h, H, -2.55, ts=(-.0,), r=.07)
    patch(h, H.surf("R"), -.15, .25, .1, .75, STEEL); patch(h, H.surf("L"), -.95, -.5, .1, .7, PRIMER); patch(h, H.surf("L"), .75, 1.1, .15, .8, STEEL); pads(h, [(-.32, -1.7, .24), (.32, -1.7, .24), (-.45, 1.4, .28), (.55, 1.5, .28)]); pads(b["Pod_0"], [(-1.82, .7, .18)]); aerial(h, (-.22, 1.0, .45), .9, .2)
    flap(b, "Flap_L", (-1.82, .07, .18), .34, .42); flap(b, "Flap_R", (1.02, 1.11, .9), .44, .5); mast(b, (0, .60, .82), 1.75, slot=TRIM, discs=7, ring=.32); skids(b, .62, -1.7, 1.7)

def nan(b):
    """A trawler that learnt to fly: high prow, wheelhouse with a chimney, floats both sides, boom astern."""
    h = b["Hull"]; h.projs = [num_right(.55, .12, -1.15, .56), num_left(-.55, .12, -1.5, .56), num_rear(0, .12, 2.3, .66), num_nose(0, 1.2, -.0, .5)]
    H = Hull([(-3.05, 0, .04, .08, .06, .50, .02, .03, 0), (-2.8, 0, .10, .24, -.14, .48, .04, .05, .0), (-2.1, 0, .24, .48, -.34, .40, .07, .07, .01), (-1.1, 0, .40, .62, -.42, .32, .08, .08, .02), (.4, 0, .46, .64, -.42, .30, .08, .08, .02), (1.8, 0, .46, .60, -.38, .32, .08, .08, .01), (2.3, 0, .40, .52, -.28, .34, .08, .08, 0)]).build(h, grooves=(-1.7, -.5, .7, 1.6), rings=8, side=.72)
    for s in (-1, 1):  # gunwale rub rail and deck lip
        P = [H.surf("R" if s > 0 else "L")(z, .93, .03)[0] for z in np.linspace(-2.95, 2.2, 5 if low() else 8)]; tube(h, P, .045, TRIM, n=6, curve=0)
    for i in range(3): z = -2.3+i*.30; tube(h, [(-.30-.05*i, .42-.02*i, z), (.30+.05*i, .42-.02*i, z)], .03, STEEL, n=6, curve=0)
    W = Hull([(-.95, 0, .40, .36, .28, .80, .04, .05, 0), (-.82, 0, .46, .44, .28, 1.22, .04, .06, .01), (-.2, 0, .48, .46, .28, 1.30, .04, .06, .02), (.55, 0, .48, .44, .28, 1.28, .04, .06, .02), (.70, 0, .44, .40, .28, 1.18, .04, .06, 0)]).build(h, CANOPY, rings=7, side=.4, wear=.8, num=False)
    for s in "RL": patch(h, W.surf(s), -.62, .08, .52, .84, STEEL, th=.022, bolts=(4, 2), r=.012); patch(h, W.surf(s), -.55, .01, .58, .78, G_VISOR, th=.03, bolts=None, wear=0); patch(h, W.surf(s), .18, .52, .1, .85, TRIM, th=.02)
    patch(h, W.surf("T"), -.80, -.70, -.9, .9, TRIM, th=.012, bolts=None)
    for x, w, sl in ((-.205, .30, BLACK), (.205, .30, BLACK)):  # wheelhouse windows: dark panes in pale frames, a wiper on one
        box(h, (x, .98, -.945), (w+.07, .32, .03), TRIM, b=.008, R=RX(-14)); box(h, (x, .98, -.957), (w, .25, .025), sl, b=.004, R=RX(-14))
    tube(h, [(.30, .84, -1.00), (.12, 1.06, -.955)], .010, BRIGHT, n=4, curve=0); torus(h, (0, .60, -.985), .10, .022, BRIGHT, axis=(0, .2, 1), n=12, k=4)
    box(h, (0, 1.36, -.18), (1.16, .06, 1.75), TRIM, b=.02, num=False); box(h, (.22, 1.43, -.5), (.34, .10, .4), STEEL, b=.02); tube(h, [(-.25, 1.36, .35), (-.25, 1.95, .38)], .115, PAINT, n=14, curve=0); tube(h, [(-.25, 1.80, .372), (-.25, 1.90, .378)], .122, TRIM, n=14, curve=0); tube(h, [(-.25, 1.92, .38), (-.25, 2.02, .43)], .10, HEAT, n=14, curve=0, heat=(.6, 1))
    for x in (-.38, .38): tube(h, [(x, 1.44, -.98), (x, 1.44, -1.10)], .085, STEEL, n=12, curve=0); tube(h, [(x, 1.44, -1.08), (x, 1.44, -1.112)], .065, G_LAMP, n=12, curve=0)
    torus(h, (-.515, .72, .36), .19, .055, TRIM, axis=(1, 0, 0), n=16, k=5); [torus(h, (-.515, .72, .36), .19, .062, ACCENT, axis=(1, 0, 0), n=3, k=6, arc=(a, a+.5)) for a in (0, TAU/4, TAU/2, TAU*.75)]
    turbine(b, "Engine_Main", "Fan_Main", (-1.10, .30, 1.30), .55, 2.4, rn=.42, nozzle="bell", patches=((.40, .56, -10, 40, TRIM), (.40, .55, -90, -40, PRIMER)), mark="Nozzle_Main", seed=17, blades=7, slots=(PAINT, STEEL), stators=4, cage=True); turbine(b, "Second_0", "Second_0/Fan", (1.02, .14, 1.50), .38, 1.9, rn=.29, nozzle="bell", mark="Nozzle_Second", seed=18, slots=(TRIM, STEEL), straps=2, blades=7); mount(h, -.55, -.68, .1, .2, (.8, 1.8)); mount(h, .55, .72, .08, .1, (1.1, 1.9))
    # floats
    for s, zc, L in ((-1, .10, 3.3), (1, .25, 2.9)):
        F = Hull([(zc-L/2, s*1.92, .04, .07, -.44, -.26, .02, .02, 0), (zc-L/2+.35, s*1.92, .13, .19, -.66, -.27, .05, .05, .01), (zc, s*1.92, .19, .24, -.74, -.26, .06, .06, .02), (zc+L/2-.4, s*1.92, .17, .22, -.70, -.28, .06, .06, .01), (zc+L/2-.12, s*1.92, .11, .15, -.60, -.32, .05, .05, 0)]).build(h, TRIM if s < 0 else PAINT, rings=5, grooves=(zc-.5, zc+.45), side=None, num=False); patch(h, F.surf("T"), zc-.25, zc+.2, -.7, .7, STEEL); patch(h, F.surf("R" if s > 0 else "L"), zc-.3, zc+.25, .3, .9, HAZARD if s > 0 else PRIMER)
        bent_pipe(h, [(s*.58, .16, -.85), (s*1.15, .30, -.95), (s*1.75, .10, -.8), (s*1.92, -.28, -.7)], r=.065); bent_pipe(h, [(s*.5, -.20, .62), (s*1.1, -.40, .60), (s*1.6, -.45, .60), (s*1.85, -.42, .62)], r=.06, collars=(1,))
    pod(b, "Pod_0", (1.92, -.06, 1.05), L=1.3, w=.18, h=.17, slot=TRIM, style=1, seed=8, stripe=False, rn=.13); fin(b["Pod_0"], (1.92, .08, 1.0), .55, .5, .35, .2, PAINT, lean=6, th=.06); fin(h, (-1.92, -.28, 1.0), .6, .55, .35, .3, PAINT, lean=-6, th=.06)
    # boom, rudder, nets
    tube(h, [(.18, .30, 1.25), (.28, 1.75, 2.35)], .05, STEEL, n=8, curve=0); tube(h, [(.18, 1.05, .72), (.28, 1.72, 2.30)], .014, RUBBER, n=4, curve=0); tube(h, [(.28, 1.72, 2.36), (.28, 1.30, 2.40)], .012, RUBBER, n=4, curve=0); torus(h, (.28, 1.24, 2.40), .055, .016, BRIGHT, axis=(0, 0, 1), n=12, k=5, arc=(-2.4, 2.0)); fin(h, (-.12, .30, 1.70), .85, .62, .55, .22, TRIM, th=.09, edge=PAINT)
    crate(h, (.02, .42, 1.12), (.52, .26, .46), BONE); [tube(h, [(-.42+.03*i, .33, .85+i*.10), (0, .60+.03*i, .85+i*.12), (.42, .33, .85+i*.11)], .035, [ACCENT, RUBBER, HAZARD][i % 3], n=5, curve=4) for i in range(0 if low() else 4)]
    louvres(h, H, 1.78, 2.12, 4, .5); transom(h, H, w=1.0); hoses(h, (-.4, .34, 1.4), (-1.0, .84, 1.0), n=3, sag=.18); headlamps(h, H, -2.55, ts=(-.6, .6), r=.05); patch(h, H.surf("R"), -.35, .2, .12, .64, STEEL, bolts=(3, 2)); patch(h, H.surf("L"), .0, .45, .1, .64, PRIMER)
    pads(h, [(-.34, -1.5, .25), (.34, -1.5, .25), (-.5, 1.5, .28), (.5, 1.5, .28)]); aerial(h, (.40, 1.38, .5), 1.0, .3, flag=ACCENT); tube(h, [(-.45, 1.38, -.75), (-.45, 1.62, -.75)], .02, STEEL, n=5, curve=0)
    flap(b, "Flap_L", (-1.10, .865, 1.25), .46, .5); flap(b, "Flap_R", (1.02, .53, 1.4), .34, .44); mast(b, (0, .33, .92), 1.95, slot=TRIM); skids(b, .72, -1.7, 1.7)

CRAFT = dict(seven=seven, vex=vex, doc=doc, hob=hob, silas=silas, latch=latch, quill=quill, nan=nan)
ALT = re.compile(r"(Nose|Fin|Pod|Wing|Main|Second|Coil|Rack|Mast)_[1-9]")
def alt(k): return ALT.match(k) is not None
def stock(k):
    """Pieces that make way when k is fitted."""
    f = ALT.match(k); return () if f is None or f[1] == "Mast" else ("Engine_Main", "Fan_Main") if f[1] == "Main" else (f[1]+"_0", f[1]+"_0/Fan")
def owner(k): return dict(Fan_Main="Engine_Main", Fan_Second="Hull", Flap_L="Hull", Flap_R="Hull").get(k, k.split("/")[0])

def merge(name, parts):
    m = Part(name)
    for k in ("P", "N", "UV", "NUM", "S", "W", "H", "AO"): setattr(m, k, np.concatenate([getattr(p, k) for p in parts]))
    return m

def make(pid):
    t0 = time.time(); rays = sphere_rays(26); Detail.lod = 0; b = Build(); CRAFT[pid](b); ps = {k: p.finish() for k, p in b.parts.items()}
    for k, v in b.pivots.items(): ps[k].pivot = v
    b.pivots["Engine_Main"] = eng = b.markers["Nozzle_Main"][0]*A(1, 1, 0) + A(0, 0, (ps["Engine_Main"].P[:, 2].min()+ps["Engine_Main"].P[:, 2].max())/2); ps["Engine_Main"].pivot = eng
    for k in ps:  # a bolt-on engine is held by the middle of its can
        if alt(k) and k.startswith("Main_") and "/" not in k: ps[k].pivot = b.markers["Nozzle_"+k][0]*A(1, 1, 0) + A(0, 0, (ps[k].P[:, 2].min()+ps[k].P[:, 2].max())/2)
    base = [p for k, p in ps.items() if k not in ("Mast", "Skids") and not alt(k)]; trees = {}
    for k, p in ps.items():
        g = k.split("/")[0] if alt(k) else "" if p in base else k
        if g not in trees: trees[g] = tree_of([q for q in base if q.name not in stock(k)] + [q for n, q in ps.items() if g and n.split("/")[0] == g])
        p.bake(trees[g], rays)
    full = sum(len(p.P)//3 for p in base); Detail.lod = 1; lb = Build(); CRAFT[pid](lb); far = {}
    for k, p in lb.parts.items():
        if p.p: far.setdefault(owner(k), []).append(p.finish())
    far = {k: merge("Far_"+k, v) for k, v in far.items()}; near = [p for k, p in far.items() if k not in ("Mast", "Skids") and not alt(k)]; lod = sum(len(p.P)//3 for p in near)
    for k, p in far.items(): p.bake(tree_of([q for q in near if q.name[4:] not in stock(k)] + ([] if p in near else [p])), rays[::2])
    N = []
    for k, p in ps.items():
        if k == "Fan_Main" or "/" in k: continue
        d = dict(name=k, part=p, at=p.pivot); f = "Fan_Main" if k == "Engine_Main" else k+"/Fan"
        if f in ps: d["children"] = [dict(name=f.split("/")[-1], part=ps[f], at=ps[f].pivot-p.pivot)]
        N.append(d)
    N += [dict(name=k, at=at, scale=s) for k, (at, s) in b.markers.items()] + [dict(name=p.name, part=p, at=(0, 0, 0)) for p in far.values()]
    os.makedirs(OUT, exist_ok=True); path = os.path.join(OUT, pid+".glb"); write_glb(path, pid, N)
    P = np.concatenate([p.P for p in base]); print(f"{pid:6} full {full:6} tris  lod {lod:5}  size {np.round(P.max(0)-P.min(0), 2)}  x {P[:, 0].min():.2f}..{P[:, 0].max():.2f} y {P[:, 1].min():.2f}..{P[:, 1].max():.2f}  {os.path.getsize(path)//1024} kB  {time.time()-t0:.1f}s", flush=True)
    odd = [f"{k} {sum(len(q.P)//3 for n, q in ps.items() if n.split('/')[0] == k)}" for k in ps if (alt(k) or k in ("Second_0", "Pod_0", "Wing_0", "Fin_0", "Own_Coil", "Own_Mast", "Coil_0", "Rack_0", "Mast", "Skids", "Engine_Main")) and "/" not in k]; print("       ", ", ".join(odd), flush=True)

if __name__ == "__main__":
    for k in ([a for a in sys.argv[1:] if a in CRAFT] or CRAFT): make(k)
