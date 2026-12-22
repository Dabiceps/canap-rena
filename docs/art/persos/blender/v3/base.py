"""Outils du heros v3 : squelette, volumes par champs de distance (calcul en parallele), maillage."""
import bpy, bmesh, math, os, sys, time, numpy as np, openvdb
from math import sin, cos, pi, radians, exp
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
from concurrent.futures import ThreadPoolExecutor
T0 = time.time(); F = np.float32; POOL = ThreadPoolExecutor(12)
def log(*a): print('VERIF', round(time.time() - T0, 1), *a, flush=True)
def lin(h):
    h = h.lstrip('#'); c = [int(h[i:i+2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c) + (1,)
def V(*a): return np.array(a, F)
def vn(v): return np.sqrt((v * v).sum(-1))
def sst(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def lit(coll, nom, n, t=float): a = np.empty(n, t); coll.foreach_get(nom, a); return a
def co_(ob): return lit(ob.data.vertices, 'co', len(ob.data.vertices) * 3).reshape(-1, 3)
def no_(ob): return lit(ob.data.vertices, 'normal', len(ob.data.vertices) * 3).reshape(-1, 3)
def aretes(ob): return lit(ob.data.edges, 'vertices', len(ob.data.edges) * 2, np.int32).reshape(-1, 2)
def pose_co(ob, a): ob.data.vertices.foreach_set('co', a.astype(F).ravel()); ob.data.update()
def lisse(P, E, n, fac=1.0):
    d = np.bincount(E.ravel(), minlength=len(P)).astype(float)[:, None]; d[d == 0] = 1
    def un(Pk): return np.bincount(E[:, 0], Pk[E[:, 1]], len(Pk)) + np.bincount(E[:, 1], Pk[E[:, 0]], len(Pk))
    for _ in range(n): P = P + (np.stack(list(POOL.map(un, P.T)), 1) / d - P) * fac
    return P
# ---------------------------------------------------------------- squelette (repos : debout, bras le long du corps)
PIV = {'Hips': (0, .01, 1.02), 'Spine': (0, .015, 1.14), 'Chest': (0, .02, 1.30), 'Neck': (0, .030, 1.575), 'Head': (0, .012, 1.690),
       'UpperArm': (.192, .018, 1.520), 'LowerArm': (.200, .024, 1.215), 'Hand': (.200, .004, .955), 'UpperLeg': (.094, .005, 1.00), 'LowerLeg': (.100, -.006, .535), 'Foot': (.100, .020, .100)}
PAR = {'Spine': 'Hips', 'Chest': 'Spine', 'Neck': 'Chest', 'Head': 'Neck', 'UpperArm': 'Chest', 'LowerArm': 'UpperArm', 'Hand': 'LowerArm', 'UpperLeg': 'Hips', 'LowerLeg': 'UpperLeg', 'Foot': 'LowerLeg'}
COTES = ('UpperArm', 'LowerArm', 'Hand', 'UpperLeg', 'LowerLeg', 'Foot')
# x : pencher vers l'avant (membre : reculer) ; y : pencher vers la gauche du perso ; z : tourner vers sa gauche
POSE = {'Hips': (0, 4, -6), 'Spine': (-2, -3, 3), 'Chest': (-3, -5, 6), 'Neck': (6, 2, 4), 'Head': (-1, 3, 6),
        'UpperArm.L': (10, -17, 14), 'LowerArm.L': (-38, 0, 0), 'Hand.L': (-4, 4, 0), 'UpperArm.R': (12, 19, -10), 'LowerArm.R': (-24, 0, 0), 'Hand.R': (0, -4, 0),
        'UpperLeg.L': (-9, -13, 20), 'LowerLeg.L': (12, 0, 0), 'Foot.L': (0, 0, 26), 'UpperLeg.R': (1, 1, -8), 'LowerLeg.R': (3, 0, 0), 'Foot.R': (0, 0, -16)}
MAT = {}
def miroir(P): return P * V(-1, 1, 1)
def piv(n): b, _, c = n.partition('.'); x, y, z = PIV[b]; return Vector((-x if c == 'R' else x, y, z))
def matrice(n):
    if n in MAT: return MAT[n]
    b, _, c = n.partition('.'); p = piv(n); x, y, z = POSE.get(n, (0, 0, 0)); T = Matrix.Translation; par = PAR.get(b)
    if par: par += '.' + c if par in COTES else ''
    if b == 'Foot': m = T(matrice(par) @ p) @ Matrix.Rotation(radians(z), 4, 'Z') @ T(-p)
    else:
        m = T(p) @ (Matrix.Rotation(radians(z), 4, 'Z') @ Matrix.Rotation(radians(y), 4, 'Y') @ Matrix.Rotation(radians(x), 4, 'X')) @ T(-p)
        if b == 'UpperArm': m = T((-.016 if c == 'R' else .016, 0, 0)) @ m            # carrure
        if par: m = matrice(par) @ m
    MAT[n] = m; return m
if 'repos' in sys.argv: POSE = {}
else:
    for k in range(80):                                                       # les deux chevilles a la meme hauteur
        MAT.clear(); a, b = (matrice(n) @ piv(n) for n in ('Foot.L', 'Foot.R')); e = a.z - b.z
        if abs(e) < .002: break
        c, s_ = ('R', 1) if e > 0 else ('L', 1); x, y, z = POSE['UpperLeg.' + c]; POSE['UpperLeg.' + c] = (x - .5, y, z); x, y, z = POSE['LowerLeg.' + c]; POSE['LowerLeg.' + c] = (x + 1, y, z)
MAT.clear(); SOLZ = (matrice('Foot.L') @ piv('Foot.L')).z - PIV['Foot'][2]
def inv(n, P): m = np.array(matrice(n).inverted(), F); return P @ m[:3, :3].T + m[:3, 3]
def dire(n, P): m = np.array(matrice(n), F); return P @ m[:3, :3].T + m[:3, 3]
def chaine(os_l, larg):
    """Coordonnees de repos continues le long d'une chaine d'os."""
    def f(P):
        Q = [inv(n, P) for n in os_l]; R = Q[0]
        for i in range(1, len(os_l)):
            pz = PIV[os_l[i].partition('.')[0]][2]; s = 1 if pz > PIV[os_l[i-1].partition('.')[0]][2] else -1
            w = sst(((Q[i][..., 2] + Q[i-1][..., 2]) / 2 - pz) * s, -larg, larg)[..., None]; R = R * (1 - w) + Q[i] * w
        return R
    return f
TORSE = chaine(['Hips', 'Spine', 'Chest', 'Neck', 'Head'], .055)
def BRAS(c): return chaine(['UpperArm.' + c, 'LowerArm.' + c, 'Hand.' + c], .030)
def JAMBE(c): return chaine(['UpperLeg.' + c, 'LowerLeg.' + c, 'Foot.' + c], .045)
# ---------------------------------------------------------------- volumes
def borne(f, lo, hi): f.bb = (np.array(lo, F), np.array(hi, F)); return f
def rot_(r): return np.array(Matrix.Rotation(radians(r[2]), 3, 'Z') @ Matrix.Rotation(radians(r[1]), 3, 'Y') @ Matrix.Rotation(radians(r[0]), 3, 'X'), F)
def ell(c, r, rot=(0, 0, 0), base=None):
    R = rot_(rot) if base is None else base; c, r = V(*c), V(*r)
    def f(P): q = (P - c) @ R; a = vn(q / r); return a * (a - 1) / (vn(q / (r * r)) + 1e-6)
    e = np.sqrt(((R * r) ** 2).sum(1)); return borne(f, c - e, c + e)
def fus(a, b, w, t, n, gros=0):
    """Muscle : fuseau de a vers b, demi-largeur w, demi-epaisseur t dans la direction n ; gros > 0 : ventre plus pres de b."""
    a, b, n = V(*a), V(*b), V(*n); L = vn(b - a) / 2; z = (b - a) / (2 * L); y = n - z * (n @ z); y /= vn(y); R = np.stack([np.cross(y, z), y, z], 1); c = (a + b) / 2; r = V(w, t, L)
    def f(P):
        q = (P - c) @ R
        if gros: k = 1 + gros * np.clip(q[..., 2:] / L, -1, 1); q = q / np.concatenate([k, k, np.ones_like(k)], -1)
        s = vn(q / r); return s * (s - 1) / (vn(q / (r * r)) + 1e-6)
    e = np.sqrt(((R * r * (1 + abs(gros))) ** 2).sum(1)); return borne(f, c - e, c + e)
def cap(a, b, r1, r2=None):
    a, b = V(*a), V(*b); r2 = r1 if r2 is None else r2; d = b - a; L2 = float(d @ d); m = max(r1, r2)
    def f(P): t = np.clip(((P - a) @ d) / L2, 0, 1); return vn(P - a - t[..., None] * d) - (r1 + (r2 - r1) * t)
    return borne(f, np.minimum(a, b) - m, np.maximum(a, b) + m)
def courbe(pts, n):
    """Catmull-Rom centripete par des points de dimension quelconque."""
    p = np.array(pts, float); p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); o = []
    for i in range(1, len(p) - 2):
        t = np.linspace(0, 1, n, endpoint=i == len(p) - 3)[:, None]; a, b, c, d = p[i-1:i+3]; o.append(.5 * (2*b + (c-a)*t + (2*a-5*b+4*c-d)*t*t + (3*b-a-3*c+d)*t**3))
    return np.vstack(o)
def chem(pts, rs, n=1):
    if n > 1: q = courbe([(*p, r) for p, r in zip(pts, rs)], n); pts, rs = q[:, :3], q[:, 3]
    fs = [cap(pts[i], pts[i+1], rs[i], rs[i+1]) for i in range(len(pts) - 1)]
    def f(P):
        d = fs[0](P)
        for g in fs[1:]: np.minimum(d, g(P), out=d)
        return d
    return borne(f, np.min([g.bb[0] for g in fs], 0), np.max([g.bb[1] for g in fs], 0))
def boite(c, h, r, rot=(0, 0, 0)):
    c, h, R = V(*c), V(*h) - r, rot_(rot)
    def f(P): q = np.abs((P - c) @ R) - h; return vn(np.maximum(q, 0)) + np.minimum(q.max(-1), 0) - r
    e = np.abs(R) @ (h + r); return borne(f, c - e, c + e)
def cr(z, T):
    T = np.array(sorted(T), float); x = T[:, 0]; m = np.gradient(T[:, 1:], x, axis=0); i = np.clip(np.searchsorted(x, z) - 1, 0, len(x) - 2); h = x[i+1] - x[i]; t = np.clip((z - x[i]) / h, 0, 1)
    h_ = h[..., None]; t = t[..., None]; A, B = T[i, 1:], T[i+1, 1:]
    return ((2*t**3 - 3*t*t + 1) * A + (t**3 - 2*t*t + t) * h_ * m[i] + (-2*t**3 + 3*t*t) * B + (t**3 - t*t) * h_ * m[i+1]).astype(F)
def loft(T, p=2.2, bout=.01, cx=0):
    """Sections (z, demi-largeur, y avant, y arriere[, exposant avant])."""
    z0, z1 = min(t[0] for t in T), max(t[0] for t in T); zs = np.linspace(z0, z1, 400); W = cr(zs, T)
    def f(P):
        z = P[..., 2]; w = [np.interp(z, zs, W[:, k]).astype(F) for k in range(W.shape[1])]; x = np.abs(P[..., 0] - cx); y = P[..., 1] - (w[1] + w[2]) / 2; rx, ry = np.maximum(w[0], 1e-3), np.maximum((w[2] - w[1]) / 2, 1e-3)
        e = np.where(y < 0, w[3], p) if len(w) > 3 else p
        a = ((x / rx) ** e + (np.abs(y) / ry) ** e) ** (1 / e) + 1e-6; r = np.sqrt(x * x + y * y); d = (a - 1) * r / a * np.minimum(1, .55 + .45 * np.minimum(rx, ry) / np.maximum(rx, ry)); d = np.where(a < .05, -np.minimum(rx, ry), d)
        dz = np.maximum(z0 - z, z - z1); h = np.clip(.5 + .5 * (d - dz) / bout, 0, 1); return dz + (d - dz) * h + bout * h * (1 - h)
    m = max(abs(t[1]) for t in T); return borne(f, (cx - m, min(t[2] for t in T), z0), (cx + m, max(t[3] for t in T), z1))
def flou(D, n, it=2):
    """Flou de boite repete sur la grille, rayon n cases."""
    for _ in range(it):
        for ax in range(3):
            D = np.moveaxis(D, ax, 0); Q = np.concatenate([np.repeat(D[:1], n + 1, 0), D, np.repeat(D[-1:], n, 0)], 0).astype(np.float64); c = np.cumsum(Q, 0); D = np.moveaxis(((c[2*n+1:] - c[:-2*n-1]) / (2*n+1)).astype(F), 0, ax)
    return D
OBJ = []
class Champ:
    def __init__(s, lo, hi, h, zone=None):
        s.lo, s.h = np.array(lo, F), h; s.n = n = np.ceil((np.array(hi) - lo) / h).astype(int) + 1
        s.W = np.stack(np.meshgrid(*[np.arange(k, dtype=F) for k in n], indexing='ij'), -1) * F(h) + s.lo; s.D = np.full(n, 1, F); s.repere(zone)
    def repere(s, zone=None): s.P = s.par(zone, s.W) if zone else s.W; return s
    def par(s, f, P):
        c = np.array_split(np.arange(P.shape[0]), min(24, P.shape[0])); return np.concatenate(list(POOL.map(lambda i: f(P[i[0]:i[-1]+1]), c)), 0)
    def coin(s, f, k, m):
        bb = getattr(f, 'bb', None)
        if bb is None: return (slice(None),) * 3
        lo, hi = bb[0] - k * 1.5 - .012, bb[1] + k * 1.5 + .012
        if m: lo, hi = V(-hi[0], lo[1], lo[2]), V(-lo[0], hi[1], hi[2])
        g = s.P[::4, ::4, ::4]; e = 4 * s.h; ok = ((g >= lo - e) & (g <= hi + e)).all(-1); r = []
        for x in range(3):
            w = np.flatnonzero(ok.any(tuple(q for q in range(3) if q != x)))
            if not len(w): return None
            r.append(slice(max(0, w[0] * 4 - 4), w[-1] * 4 + 8))
        return tuple(r)
    def op(s, f, k, sym, moins):
        for m in ((0, 1) if sym else (0,)):
            sl = s.coin(f, k, m)
            if sl is None: continue
            P = s.P[sl]; D = s.D[sl]; d = s.par((lambda q: f(miroir(q))) if m else f, P).astype(F)
            if moins: d = -d; t = np.clip(.5 - .5 * (d - D) / k, 0, 1); s.D[sl] = d + (D - d) * t + k * t * (1 - t)
            elif k: t = np.clip(.5 + .5 * (d - D) / k, 0, 1); s.D[sl] = d + (D - d) * t - k * t * (1 - t)
            else: s.D[sl] = np.minimum(D, d)
        return s
    def u(s, f, k=0, sym=False): return s.op(f, k, sym, False)
    def creuse(s, f, k=.005, sym=False): return s.op(f, k, sym, True)
    def coupe(s, d, k=0):
        if k: t = np.clip(.5 - .5 * (d - s.D) / k, 0, 1); s.D = d + (s.D - d) * t + k * t * (1 - t)
        else: s.D = np.maximum(s.D, d)
        return s
    def maille(s, nom, zone=None, os_=None, lis=1, bord=None):
        """zone : coordonnees de repos pour la peinture ; os_ : champ calcule au repos, pose ensuite."""
        g = openvdb.FloatGrid(4 * s.h); g.copyFromArray(np.clip(s.D, -4 * s.h, 4 * s.h)); z = g.convertToQuads(isovalue=0); v, q = z[0] * s.h + s.lo, z[-1]; ob = brut(nom, v, q)
        P = co_(ob); P = lisse(P, aretes(ob), lis, .5) if lis else P; R = P.astype(F)
        if bord:                                                                  # bords coupes : lisses a part, pour un trait net
            w = (1 - sst(-bord(zone(R) if zone else R), .012, .020))[:, None]; P = P * (1 - w) + lisse(P, aretes(ob), 7, .6) * w; R = P.astype(F)
        if os_: P = dire(os_, R)
        elif zone: R = zone(R)
        pose_co(ob, P); repos(ob, R); log(nom, len(P)); return ob
def smax(a, b, k): t = np.clip(.5 + .5 * (a - b) / k, 0, 1); return b + (a - b) * t + k * t * (1 - t)
def repos(ob, R): a = ob.data.attributes.new('repos', 'FLOAT_VECTOR', 'POINT'); a.data.foreach_set('vector', np.asarray(R, F).ravel())
def lit_repos(ob): return lit(ob.data.attributes['repos'].data, 'vector', len(ob.data.vertices) * 3).reshape(-1, 3)
def brut(nom, v, q, garde=True):
    v = np.asarray(v, F); q = np.asarray(q, np.int32); me = bpy.data.meshes.new(nom); me.vertices.add(len(v)); me.vertices.foreach_set('co', v.ravel()); me.loops.add(q.size); me.loops.foreach_set('vertex_index', q.ravel()); me.polygons.add(len(q)); me.polygons.foreach_set('loop_start', np.arange(0, q.size, q.shape[1], dtype=np.int32)); me.polygons.foreach_set('use_smooth', np.ones(len(q), bool)); me.update(calc_edges=True)
    ob = bpy.data.objects.new(nom, me); bpy.context.scene.collection.objects.link(ob)
    if garde: OBJ.append(ob)
    return ob
def grille(nom, S, ferme_u=False, ferme_v=False, R=None):
    """Surface (nu, nv, 3) -> maillage de quads ; R : coordonnees de repos."""
    a, b = S.shape[:2]; I = np.arange(a * b).reshape(a, b)
    if ferme_u: I = np.vstack([I, I[:1]])
    if ferme_v: I = np.hstack([I, I[:, :1]])
    q = np.stack([I[:-1, :-1], I[1:, :-1], I[1:, 1:], I[:-1, 1:]], -1).reshape(-1, 4); ob = brut(nom, S.reshape(-1, 3), q); bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(ob.data); bm.free(); repos(ob, (S if R is None else R).reshape(-1, 3)); return ob
