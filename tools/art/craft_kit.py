"""Mesh kit for Sootline craft: chamfered solids, lofts, lathes, tubes, bolted detail, baked occlusion and a .glb writer.

Works in Godot space: +Y up, forward -Z, metres. Every triangle carries a material slot, edge wear, heat and number UVs, so a
whole craft draws with one material. Vertex colour: R = slot * 8, G = edge wear, B = occlusion, A = heat.
"""
import json, math, struct
import numpy as np
import bpy  # brings mathutils
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import tessellate_polygon

PAINT, TRIM, STEEL, RUBBER, BRIGHT, HEAT, CANOPY, HAZARD, BONE, PRIMER, BLACK, ACCENT, G_VISOR, G_LAMP, G_NOZZLE, G_PAD, G_MAST, G_TAIL = range(18)
TAU = math.tau
class Detail: lod = 0          # 0 full, 1 distant
def low(): return Detail.lod > 0
def seg(n): return max(6, n // 4) if low() else n
def A(*v): return np.array(v, float)
def unit(v): v = np.asarray(v, float); return v / (np.linalg.norm(v) + 1e-12)
def rot(axis, deg):
    x, y, z = unit(axis); c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg)); t = 1 - c
    return np.array([[t*x*x+c, t*x*y-s*z, t*x*z+s*y], [t*x*y+s*z, t*y*y+c, t*y*z-s*x], [t*x*z-s*y, t*y*z+s*x, t*z*z+c]])
RX, RY, RZ = (lambda d: rot((1, 0, 0), d)), (lambda d: rot((0, 1, 0), d)), (lambda d: rot((0, 0, 1), d))


class Part:
    """Triangle soup with attributes. Primitives append; finish() welds."""
    def __init__(self, name, pivot=(0, 0, 0)):
        self.name, self.pivot = name, A(*pivot)
        self.p, self.slot, self.wear, self.heat, self.uv, self.num, self.sm, self.pid = [], [], [], [], [], [], [], []
        self.n_prim = 0; self.xf = None; self.projs = []
    def tris(self): return sum(len(x) for x in self.p)

    def add(self, V, faces, slot, wear=0., heat=None, uv=None, smooth=38, orient="volume", num=False):
        """faces: polygons (index tuples). slot/wear: scalar or per face. uv: per-face corner lists or None for box projection."""
        V = np.asarray(V, float); T, S, W, U = [], [], [], []
        sl = slot if hasattr(slot, "__len__") else None; wl = wear if hasattr(wear, "__len__") else None
        for i, f in enumerate(faces):
            for k in range(1, len(f) - 1):
                T.append((f[0], f[k], f[k+1])); S.append(sl[i] if sl is not None else slot); W.append(wl[i] if wl is not None else wear)
                if uv is not None: U.append((uv[i][0], uv[i][k], uv[i][k+1]))
        T = np.array(T); P = V[T]; S = np.array(S); W = np.array(W, float)
        H = np.zeros((len(T), 3)) if heat is None else np.asarray(heat, float)[T]
        U = np.array(U, float) if uv is not None else None
        ar = np.linalg.norm(np.cross(P[:, 1]-P[:, 0], P[:, 2]-P[:, 0]), axis=1); ok = ar > 1e-9
        P, S, W, H = P[ok], S[ok], W[ok], H[ok]; U = U[ok] if U is not None else None
        if len(P) == 0: return
        c = V.mean(0)
        flip = False
        if isinstance(orient, str): flip = np.einsum("ij,ij->i", P[:, 0]-c, np.cross(P[:, 1]-c, P[:, 2]-c)).sum() < 0
        elif orient is not None: flip = np.dot(np.cross(P[:, 1]-P[:, 0], P[:, 2]-P[:, 0]).sum(0), orient) < 0
        if flip: P, H = P[:, ::-1], H[:, ::-1]; U = U[:, ::-1] if U is not None else None
        N = np.cross(P[:, 1]-P[:, 0], P[:, 2]-P[:, 0]); N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-12
        rng = np.random.default_rng(self.n_prim * 7 + 11); off = rng.random(2) * 4
        if U is None:
            a = np.abs(N); U = np.zeros((len(P), 3, 2)); ax = a.argmax(1)
            for k, (i, j, s) in enumerate([(2, 1, -1), (2, 0, 1), (0, 1, -1)]):
                m = ax == k; U[m] = np.stack([P[m][:, :, i], s * P[m][:, :, j]], -1)
        U = U + off
        Q = np.full((len(P), 3, 2), -9.)
        if num:
            for O, uu, vv, nn, w, h in self.projs:
                m = (N @ nn > .55); d = P[m] - O
                m2 = np.abs(d @ nn).max(1) < 1.2
                idx = np.where(m)[0][m2]; d = d[m2]
                Q[idx] = np.stack([d @ uu / w + .5, .5 - d @ vv / h], -1)
        self.p.append(P); self.slot.append(S); self.wear.append(np.repeat(W[:, None], 3, 1)); self.heat.append(H); self.uv.append(U)
        self.num.append(Q); self.sm.append(np.full(len(P), math.cos(math.radians(smooth)))); self.pid.append(np.full(len(P), self.n_prim)); self.n_prim += 1

    def finish(self):
        P = np.concatenate(self.p); cat = lambda x: np.concatenate(x)
        slot, wear, heat, uv, num, sm, pid = map(cat, (self.slot, self.wear, self.heat, self.uv, self.num, self.sm, self.pid))
        FN = np.cross(P[:, 1]-P[:, 0], P[:, 2]-P[:, 0]); area = np.linalg.norm(FN, axis=1); UN = FN / (area[:, None] + 1e-15)
        m = len(P); q = np.round(P.reshape(-1, 3) * 20000).astype(np.int64)
        key = np.concatenate([q, np.repeat(pid, 3)[:, None]], 1)
        _, inv = np.unique(key, axis=0, return_inverse=True); inv = inv.ravel(); order = np.argsort(inv, kind="stable")
        tri = np.repeat(np.arange(m), 3); CN = np.zeros((m*3, 3)); b = np.flatnonzero(np.r_[True, np.diff(inv[order]) != 0, True])
        for s, e in zip(b[:-1], b[1:]):
            c = order[s:e]; t = tri[c]; d = UN[t] @ UN[t].T; w = (d >= sm[t][:, None] - 1e-6) * area[t][None, :]
            CN[c] = w @ UN[t]
        CN /= np.linalg.norm(CN, axis=1, keepdims=True) + 1e-15
        self.P, self.N = P.reshape(-1, 3), CN; self.UV, self.NUM = uv.reshape(-1, 2), num.reshape(-1, 2)
        self.S, self.W, self.H = np.repeat(slot, 3), wear.ravel(), heat.ravel(); self.AO = np.ones(m*3); return self

    def bake(self, tree, rays, reach=1.3):
        k = np.concatenate([np.round(self.P*2000), np.round(self.N*8)], 1).astype(np.int64)
        _, first, inv = np.unique(k, axis=0, return_index=True, return_inverse=True); inv = inv.ravel()
        out = np.empty(len(first))
        for i, j in enumerate(first):
            n = self.N[j]; o = Vector(self.P[j] + n*.012); hit = 0.; tot = 0.
            for r in rays:
                c = r @ n; d = r if c >= 0 else -r; c = abs(c)
                if c < .08: continue
                tot += c; h = tree.ray_cast(o, Vector(d), reach)
                if h[0] is not None: hit += c * (1 - (h[3]/reach)**.7)
            out[i] = 1 - hit / max(tot, 1e-6)
        self.AO = out[inv]


# ---------- solids ----------
def _place(V, at, R): V = V if R is None else V @ np.asarray(R).T; return V + A(*at)

def box(m, at, size, slot, b=.012, R=None, shape=None, num=False, heat=None):
    h = np.array(size, float)/2; b = min(b, h.min()*.6)
    if low() or b <= 0:
        V = np.array([(x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)], float)*h
        F = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]; W = [0]*6
    else:
        V, ix = [], {}
        for s in [(x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]:
            for a in range(3):
                v = [s[k]*(h[k] - (0 if k == a else b)) for k in range(3)]; ix[s, a] = len(V); V.append(v)
        F, W = [], []
        for a in range(3):
            u, w = [k for k in range(3) if k != a]
            for sa in (-1, 1):
                q = []
                for su, sw in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    s = [0]*3; s[a], s[u], s[w] = sa, su, sw; q.append(ix[tuple(s), a])
                F.append(q); W.append(0)
            for su in (-1, 1):
                for sw in (-1, 1):
                    s0 = [0]*3; s1 = [0]*3; s0[a], s1[a] = -1, 1; s0[u] = s1[u] = su; s0[w] = s1[w] = sw; s0, s1 = tuple(s0), tuple(s1)
                    F.append((ix[s0, u], ix[s1, u], ix[s1, w], ix[s0, w])); W.append(1)
        for s in [(x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]: F.append((ix[s, 0], ix[s, 1], ix[s, 2])); W.append(1)
        V = np.array(V)
    G = []
    for f in F:
        n = np.cross(V[f[1]]-V[f[0]], V[f[2]]-V[f[0]]); G.append(tuple(f) if n @ V[list(f)].mean(0) > 0 else tuple(f)[::-1])
    if shape: V = np.array([shape(*v) for v in V])
    m.add(_place(V, at, R), G, slot, W, smooth=30, orient=None, num=num, heat=None if heat is None else [heat]*len(V))

def plate(m, poly, O, U, W, th, slot, b=.014, edge=None, num=False, taper=None):
    """Polygon extruded along U x W. Slab fins, wings, end plates. taper(p, q) scales the thickness."""
    U, W = unit(U), unit(W); N = np.cross(U, W); p = np.array(poly, float)
    if np.sum(p[:, 0]*np.roll(p[:, 1], -1) - np.roll(p[:, 0], -1)*p[:, 1]) < 0: p = p[::-1]
    n = len(p); e = np.roll(p, -1, 0) - p; e /= np.linalg.norm(e, axis=1, keepdims=True); nn = np.stack([-e[:, 1], e[:, 0]], 1); pn = np.roll(nn, 1, 0)
    mi = nn + pn; mi /= np.maximum((mi*nn).sum(1, keepdims=True), .35); inner = p + mi*b
    tk = np.ones(n) if taper is None else np.array([taper(*q) for q in p]); h = th/2; bz = min(b, h*.7)
    ringdef = [(p, h), (p, -h)] if low() else [(inner, h), (p, h-bz), (p, -h+bz), (inner, -h)]
    V = np.concatenate([O + r[:, :1]*U + r[:, 1:]*W + (z*tk)[:, None]*N for r, z in ringdef]); k = len(ringdef); F, wr = [], []
    for i in range(k-1):
        for j in range(n): F.append((i*n+j, (i+1)*n+j, (i+1)*n+(j+1) % n, i*n+(j+1) % n)); wr.append(1 if (i != 1 and not low()) else .35)
    tr = tessellate_polygon([[Vector((x, y, 0)) for x, y in ringdef[0][0]]])
    def cc(t, up):
        a, b_, c = ringdef[0][0][list(t)]; s = (b_[0]-a[0])*(c[1]-a[1]) - (b_[1]-a[1])*(c[0]-a[0]); return t if (s > 0) == up else t[::-1]
    for t in tr: F.append(cc(tuple(t), True)); wr.append(0); F.append(tuple(x + (k-1)*n for x in cc(tuple(t), False))); wr.append(0)
    sl = slot if edge is None else [edge]*((k-1)*n) + [slot]*(len(F)-(k-1)*n)
    m.add(V, F, sl, wr, smooth=30, num=num)

def lathe(m, prof, at, slot, n=28, R=None, wear=None, heat=None, bump=None, closed=True, smooth=38, orient="volume", num=False):
    """Spin (radius, z) points about Z. Closed loops become solids with real wall thickness."""
    n = seg(n); pr = np.array(prof, float); k = len(pr); th = np.arange(n)/n*TAU; V = []
    for i, (r, z) in enumerate(pr):
        rr = np.full(n, r) if bump is None else np.array([r + bump(i, j) for j in range(n)]); V.append(np.stack([rr*np.cos(th), rr*np.sin(th), np.full(n, z)], 1))
    V = np.concatenate(V); F, S, W, UVs = [], [], [], []; L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pr, axis=0), axis=1))]; rm = max(pr[:, 0].mean(), .05)
    for i in range(k if closed else k-1):
        i2 = (i+1) % k
        for j in range(n):
            j2 = (j+1) % n; F.append((i*n+j, i2*n+j, i2*n+j2, i*n+j2)); S.append(slot[i] if hasattr(slot, "__len__") else slot); W.append(wear[i] if wear is not None else 0)
            a, b = th[j]*rm, (th[j]+TAU/n)*rm; l2 = L[i2] if i2 else L[-1]; UVs.append(((L[i], a), (l2, a), (l2, b), (L[i], b)))
    m.add(_place(V, at, R), F, S, W, heat=None if heat is None else np.repeat(heat, n), uv=UVs, smooth=smooth, orient=orient, num=num)

def catmull(pts, n=6):
    P = np.array(pts, float); P = np.concatenate([[2*P[0]-P[1]], P, [2*P[-1]-P[-2]]]); out = []
    for i in range(1, len(P)-2):
        for t in np.arange(n)/n:
            a, b, c, d = P[i-1:i+3]; out.append(.5*(2*b + (c-a)*t + (2*a-5*b+4*c-d)*t*t + (3*b-a-3*c+d)*t**3))
    return np.array(out + [P[-2]])

def tube(m, pts, r, slot, n=8, curve=5, caps=True, heat=None):
    P = catmull(pts, (2 if low() else curve)) if curve and len(pts) > 2 else np.array(pts, float); n = (3 if low() else n); k = len(P)
    T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); u = np.cross(T[0], (0, 1, 0) if abs(T[0][1]) < .9 else (1, 0, 0)); V, UVs = [], []
    rr = np.array([r(i/(k-1)) for i in range(k)]) if callable(r) else np.full(k, float(r)); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
    for i in range(k):
        u = unit(u - T[i]*(u @ T[i])); v = np.cross(T[i], u)
        for j in range(n): a = j/n*TAU; V.append(P[i] + rr[i]*(math.cos(a)*u + math.sin(a)*v))
    F = [(i*n+j, i*n+(j+1) % n, (i+1)*n+(j+1) % n, (i+1)*n+j) for i in range(k-1) for j in range(n)]; c = TAU*rr.mean()/n
    UVs = [((L[i], j*c), (L[i], (j+1)*c), (L[i+1], (j+1)*c), (L[i+1], j*c)) for i in range(k-1) for j in range(n)]
    if caps:
        for f in (tuple(range(n))[::-1], tuple((k-1)*n+j for j in range(n))): F.append(f); UVs.append([(0, 0)]*n)
    m.add(np.array(V), F, slot, 0, uv=UVs, smooth=60, heat=None if heat is None else np.repeat(np.linspace(*heat, k), n))

def torus(m, at, R0, r, slot, axis=(0, 1, 0), n=24, k=8, arc=(0, TAU)):
    axis = unit(axis); u = unit(np.cross((0, 0, 1) if abs(axis[2]) < .9 else (0, 1, 0), axis)); v = np.cross(axis, u); full = arc[1]-arc[0] > TAU-.01
    n = seg(n); k = 3 if low() else k; c = n if full else n+1; V = []
    for i in range(c):
        a = arc[0] + (arc[1]-arc[0])*i/n; d = math.cos(a)*u + math.sin(a)*v
        for j in range(k): b = j/k*TAU + TAU/k/2; V.append(A(*at) + d*(R0 + r*math.cos(b)) + axis*r*math.sin(b))
    F = [(i*k+j, i*k+(j+1) % k, ((i+1) % c)*k+(j+1) % k, ((i+1) % c)*k+j) for i in range(n) for j in range(k)]
    if not full: F += [tuple(range(k))[::-1], tuple((c-1)*k+j for j in range(k))]
    m.add(np.array(V), F, slot, .15, smooth=60)

def bolt(m, p, n, r=.022, h=.014, slot=BRIGHT):
    if low(): return
    n = unit(n); u = unit(np.cross(n, (0, 0, 1) if abs(n[2]) < .9 else (1, 0, 0))); v = np.cross(n, u); p = np.asarray(p, float); k = 5
    V = [p + r*(math.cos(j*TAU/k)*u + math.sin(j*TAU/k)*v) - n*.006 for j in range(k)] + [p + r*.86*(math.cos(j*TAU/k)*u + math.sin(j*TAU/k)*v) + n*h for j in range(k)]
    m.add(V, [(j, (j+1) % k, k+(j+1) % k, k+j) for j in range(k)] + [tuple(range(k, 2*k))], slot, .5, smooth=20, orient=n)


# ---------- lofted hulls ----------
class Hull:
    """Rounded trapezoid sections along Z. Station: (z, centre x, bottom half width, top half width, y bottom, y top, bottom radius, top radius, crown)."""
    def __init__(self, st):
        from scipy.interpolate import PchipInterpolator
        self.st = np.array(st, float); self.f = PchipInterpolator(self.st[:, 0], self.st[:, 1:], axis=0); self.z0, self.z1 = self.st[0, 0], self.st[-1, 0]
    def sec(self, z):
        cx, wb, wt, y0, y1, rb, rt, cr = self.f(np.clip(z, self.z0, self.z1)); h = y1-y0
        return cx, wb, wt, y0, y1, min(rb, wb*.95, h*.48), min(rt, wt*.95, h*.48), cr
    def pt(self, face, z, t, d=0.):
        cx, wb, wt, y0, y1, rb, rt, cr = self.sec(z)
        if face in "RL":
            s = 1 if face == "R" else -1; a, b = A(wb, y0+rb), A(wt, y1-rt); p = a + (b-a)*t; n = unit((b[1]-a[1], -(b[0]-a[0]))); p = p + n*d; return A(cx + s*p[0], p[1], z)
        if face == "T": return A(cx + t*(wt-rt), y1 + cr*(1-t*t) + d, z)
        return A(cx + t*(wb-rb), y0 - d, z)
    def surf(self, face):
        def f(z, t, d=0.):
            e = 1e-3; p = self.pt(face, z, t); n = np.cross(self.pt(face, z+e, t) - self.pt(face, z-e, t), self.pt(face, z, t+e*2) - self.pt(face, z, t-e*2)); n = unit(n)
            want = {"R": (1, 0, 0), "L": (-1, 0, 0), "T": (0, 1, 0), "B": (0, -1, 0)}[face]; n = n if n @ want > 0 else -n
            return p + n*d, n
        return f
    def ring(self, z, shrink=0., side=.55, gd=.012, arc=4):
        cx, wb, wt, y0, y1, rb, rt, cr = self.sec(z); wb, wt, y0, y1 = wb-shrink, wt-shrink, y0+shrink, y1-shrink; pts, tag = [], []
        g = .012 / max(y1-y0, .05)
        ts = [0, 1] if (low() or side is None) else [0, side-g*1.6, side-g*.6, side+g*.6, side+g*1.6, 1]; ds = [0, 0] if len(ts) == 2 else [0, 0, -gd, -gd, 0, 0]
        def side_pts(s):
            a, b = A(wb, y0+rb), A(wt, y1-rt); n = unit((b[1]-a[1], -(b[0]-a[0]))); return [((a+(b-a)*t+n*d)*A(s, 1), 0) for t, d in zip(ts, ds)]
        def corner(c, r, a0, a1): return [(c + r*A(math.cos(a), math.sin(a)), 1) for a in np.linspace(a0, a1, arc+1)[1:-1]]
        q = side_pts(1) + corner(A(wt-rt, y1-rt), rt, 0, TAU/4)
        q += [(A((wt-rt)*t, y1 + cr*(1-t*t)), 0) for t in ((1, 0, -1) if low() else (1, .5, 0, -.5, -1))]
        q += corner(A(-(wt-rt), y1-rt), rt, TAU/4, TAU/2) + side_pts(-1)[::-1] + corner(A(-(wb-rb), y0+rb), rb, TAU/2, TAU*.75)
        q += [(A((wb-rb)*t, y0), 0) for t in (-1, 0, 1)] + corner(A(wb-rb, y0+rb), rb, TAU*.75, TAU)
        return np.array([(cx+p[0], p[1], z) for p, _ in q]), [t for _, t in q]
    def build(self, m, slot=PAINT, rings=14, grooves=(), side=.55, z0=None, z1=None, cap0=True, cap1=True, num=True, bands=(), gd=.014, wear=.55, inset=.02):
        z0 = self.z0 if z0 is None else z0; z1 = self.z1 if z1 is None else z1
        zs = sorted(set([round(z, 4) for z in np.linspace(z0, z1, (4 if low() else rings))] + [round(z, 4) for z in self.st[:, 0] if z0 < z < z1 and not low()]))
        zs = [z for z in zs if low() or all(abs(z-g) > .03 for g in grooves)]
        L = [(z, 0., .0) for z in zs]
        if not low():
            for g in grooves: L += [(g-.013, 0., .7), (g-.007, gd, 0), (g+.007, gd, .7), (g+.013, 0., 0)]
        L.sort(); arc = 2 if low() else 3; rs = [self.ring(z, s, side, arc=arc) for z, s, _ in L]; tag = rs[0][1]; n = len(tag); V = [r for r, _ in rs]; k = len(V)
        def bandslot(z): return next((s for a, b, s in bands if a <= z <= b and not low()), slot)
        F, S, W = [], [], []
        for i in range(k-1):
            zc = (L[i][0]+L[i+1][0])/2
            for j in range(n): F.append((i*n+j, i*n+(j+1) % n, (i+1)*n+(j+1) % n, (i+1)*n+j)); S.append(bandslot(zc)); W.append(max(L[i][2], wear if tag[j] or tag[(j+1) % n] else 0))
        for end, on in ((0, cap0), (k-1, cap1)):
            if not on: continue
            r = V[end]; c = r.mean(0); dz = -inset if end == 0 else inset; ins = c + (r-c)*(1 - inset/np.maximum(np.linalg.norm(r-c, axis=1, keepdims=True), inset*1.5)) + A(0, 0, dz)
            b = len(V)*n; V.append(ins)
            for j in range(n): F.append((end*n+j, end*n+(j+1) % n, b+(j+1) % n, b+j)); S.append(slot); W.append(1.)
            cen = len(V)*n; V.append(np.repeat(ins.mean(0)[None], n, 0))
            for j in range(n): F.append((b+j, b+(j+1) % n, cen)); S.append(slot); W.append(0)
        V = np.concatenate(V)
        # orient each quad outward: caps and walls need opposite windings
        G = []
        for i, f in enumerate(F):
            p = V[list(f[:3])]; nn = np.cross(p[1]-p[0], p[2]-p[0]); c = V[list(f)].mean(0); z = min(max(c[2], L[0][0]+.001), L[-1][0]-.001)
            cx, wb, wt, y0, y1, *_ = self.sec(z); ref = c - A(cx, (y0+y1)/2, (L[0][0]+L[-1][0])/2 if i >= (k-1)*n else c[2]); G.append(tuple(f) if nn @ ref > 0 else tuple(f)[::-1])
        m.add(V, G, S, W, smooth=42, orient=None, num=num); return self


def patch(m, surf, a0, a1, b0, b1, slot, th=.018, bolts=(2, 2), na=2, nb=2, e=.012, num=False, r=.018, wear=.8, heat=None):
    """Conforming riveted plate. surf(a, b, d) -> (point, normal)."""
    if low():
        if slot in (STEEL, BLACK): return
        q = [surf(a, b, th)[0] for a, b in ((a0, b0), (a1, b0), (a1, b1), (a0, b1))]; m.add(q, [(0, 1, 2, 3)], slot, 0, orient=surf((a0+a1)/2, (b0+b1)/2)[1]); return
    span = np.linalg.norm(surf(a1, (b0+b1)/2)[0]-surf(a0, (b0+b1)/2)[0]), np.linalg.norm(surf((a0+a1)/2, b1)[0]-surf((a0+a1)/2, b0)[0]); ea, eb = (a1-a0)*e/max(span[0], .01), (b1-b0)*e/max(span[1], .01)
    As = [(a0, -.012), (a0, th*.6), (a0+ea, th)] + [(x, th) for x in np.linspace(a0, a1, na+1)[1:-1]] + [(a1-ea, th), (a1, th*.6), (a1, -.012)]
    Bs = [(b0, -.012), (b0, th*.6), (b0+eb, th)] + [(x, th) for x in np.linspace(b0, b1, nb+1)[1:-1]] + [(b1-eb, th), (b1, th*.6), (b1, -.012)]
    V = [surf(a, b, min(d, d2))[0] for a, d in As for b, d2 in Bs]; n = len(Bs); F, W = [], []
    for i in range(len(As)-1):
        for j in range(n-1): F.append((i*n+j, i*n+j+1, (i+1)*n+j+1, (i+1)*n+j)); W.append(wear if i in (0, 1, len(As)-2, len(As)-3) or j in (0, 1, n-2, n-3) else 0)
    m.add(V, F, slot, W, smooth=30, orient=surf((a0+a1)/2, (b0+b1)/2)[1], num=num, heat=None if heat is None else [heat]*len(V))
    if bolts:
        pa, pb = (a1-a0)*.045/max(span[0], .1), (b1-b0)*.045/max(span[1], .1)
        for a in np.linspace(a0+pa, a1-pa, bolts[0]):
            for b in np.linspace(b0+pb, b1-pb, bolts[1]): p, nn = surf(a, b, th); bolt(m, p, nn, r)

def cyl_surf(c, rz):
    """Surface of a can whose radius is rz(z), addressed by (z, degrees from top, clockwise seen from behind)."""
    def f(z, deg, d=0.):
        a = math.radians(90-deg); n = A(math.cos(a), math.sin(a), 0); return A(*c)*A(1, 1, 0) + A(0, 0, z) + n*(rz(z)+d), n
    return f


# ---------- export ----------
def sphere_rays(n):
    i = np.arange(n)+.5; ph = np.arccos(1-2*i/n); th = math.pi*(1+5**.5)*i; return np.stack([np.cos(th)*np.sin(ph), np.sin(th)*np.sin(ph), np.cos(ph)], 1)

def tree_of(parts): P = np.concatenate([p.P for p in parts]); return BVHTree.FromPolygons([tuple(v) for v in P], [(i, i+1, i+2) for i in range(0, len(P), 3)])

def write_glb(path, root, nodes):
    """nodes: list of dicts(name, part|None, at, scale, children). One shared material."""
    buf = bytearray(); views, accs, meshes, gn = [], [], [], []
    def push(arr, comp, typ, target, norm=False, mm=False):
        while len(buf) % 4: buf.append(0)
        views.append(dict(buffer=0, byteOffset=len(buf), byteLength=arr.nbytes, target=target)); buf.extend(arr.tobytes())
        a = dict(bufferView=len(views)-1, componentType=comp, count=len(arr), type=typ)
        if norm: a["normalized"] = True
        if mm: a["min"], a["max"] = arr.min(0).tolist(), arr.max(0).tolist()
        accs.append(a); return len(accs)-1
    def mesh(p):
        col = np.clip(np.stack([p.S*8/255, p.W, p.AO, p.H], 1)*255 + .5, 0, 255).astype(np.uint8)
        full = np.concatenate([np.round((p.P-p.pivot)*1e5), np.round(p.N*500), np.round(p.UV*1e4), np.round(p.NUM*1e4), col], 1).astype(np.int64)
        _, first, inv = np.unique(full, axis=0, return_index=True, return_inverse=True); f = first; f32 = np.float32
        at = dict(POSITION=push((p.P[f]-p.pivot).astype(f32), 5126, "VEC3", 34962, mm=True), NORMAL=push(p.N[f].astype(f32), 5126, "VEC3", 34962),
                  TEXCOORD_0=push(p.UV[f].astype(f32), 5126, "VEC2", 34962), TEXCOORD_1=push(p.NUM[f].astype(f32), 5126, "VEC2", 34962), COLOR_0=push(col[f], 5121, "VEC4", 34962, norm=True))
        meshes.append(dict(name=p.name, primitives=[dict(attributes=at, indices=push(inv.ravel().astype(np.uint32), 5125, "SCALAR", 34963), material=0)])); return len(meshes)-1
    def node(d):
        g = dict(name=d["name"]); i = len(gn); gn.append(g)
        if d.get("part") is not None: g["mesh"] = mesh(d["part"])
        if d.get("at") is not None: g["translation"] = [float(x) for x in d["at"]]
        if d.get("scale"): g["scale"] = [float(d["scale"])]*3
        ch = [node(c) for c in d.get("children", [])]
        if ch: g["children"] = ch
        return i
    rs = [node(d) for d in nodes]; J = dict(asset=dict(version="2.0", generator="Sootline tools/art/craft.py"), scene=0, scenes=[dict(name=root, nodes=rs)], nodes=gn, meshes=meshes,
        materials=[dict(name="Body", pbrMetallicRoughness=dict(roughnessFactor=.7, metallicFactor=.2))], accessors=accs, bufferViews=views, buffers=[dict(byteLength=len(buf))])
    js = json.dumps(J, separators=(",", ":")).encode(); js += b" "*(-len(js) % 4); buf += b"\0"*(-len(buf) % 4)
    with open(path, "wb") as f: f.write(struct.pack("<III", 0x46546C67, 2, 28+len(js)+len(buf)) + struct.pack("<II", len(js), 0x4E4F534A) + js + struct.pack("<II", len(buf), 0x004E4942) + buf)
