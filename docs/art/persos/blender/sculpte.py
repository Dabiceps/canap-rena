"""Heros, deuxieme version : sculpte en volumes fondus (champs de distance), par Opus 5.6. Meme decor, camera et lumiere que heros.py.
blender -b --factory-startup -P sculpte.py -- <dossier absolu> [tq,face,...] [argile]"""
import os, sys, numpy as np
ICI = os.path.dirname(os.path.abspath(__file__)); src = open(os.path.join(ICI, 'heros.py'), encoding='utf8').read()
exec(src[:src.index('def lisse(')])
import openvdb
F = np.float32
def lisse(P, E, n, fac=1.0):
    d = np.bincount(E.ravel(), minlength=len(P)).astype(float)[:, None]; d[d == 0] = 1
    for _ in range(n):
        s = np.stack([np.bincount(E[:, 0], P[E[:, 1], k], len(P)) + np.bincount(E[:, 1], P[E[:, 0], k], len(P)) for k in range(P.shape[1])], 1); P = P + (s / d - P) * fac
    return P
# ------------------------------------------------------------------ squelette : repos au garde-a-vous, pose par rotations (degres)
PIV = {'Hips': (0, 0, 1.0), 'Spine': (0, .01, 1.12), 'Chest': (0, .01, 1.28), 'Neck': (0, .02, 1.56), 'Head': (0, .012, 1.67),
       'UpperArm': (.187, .008, 1.490), 'LowerArm': (.187, .012, 1.195), 'Hand': (.187, -.002, .935), 'UpperLeg': (.094, 0, .985), 'LowerLeg': (.098, -.008, .545), 'Foot': (.100, .012, .105)}
PAR = {'Spine': 'Hips', 'Chest': 'Spine', 'Neck': 'Chest', 'Head': 'Neck', 'UpperArm': 'Chest', 'LowerArm': 'UpperArm', 'Hand': 'LowerArm', 'UpperLeg': 'Hips', 'LowerLeg': 'UpperLeg', 'Foot': 'LowerLeg'}
# x : pencher vers l'avant ; y : pencher vers la gauche du perso ; z : tourner vers sa gauche
POSE = {'Hips': (0, -6, 12), 'Spine': (-4, 6, -5), 'Chest': (-4, 7, -14), 'Neck': (5, -3, 6), 'Head': (3, -5, 9),
        'UpperArm.L': (14, -20, 6), 'LowerArm.L': (-34, 0, 10), 'Hand.L': (0, 6, 0), 'UpperArm.R': (20, 17, 0), 'LowerArm.R': (-34, 0, 16), 'Hand.R': (0, -6, 0),
        'UpperLeg.L': (-8, -12, 16), 'LowerLeg.L': (7, 0, 0), 'Foot.L': (0, 0, 30), 'UpperLeg.R': (2, 6, -14), 'LowerLeg.R': (3, 0, 0), 'Foot.R': (0, 0, -14)}
MAT = {}
def matrice(n):
    if n in MAT: return MAT[n]
    b, _, c = n.partition('.'); p = Vector(PIV[b]); x, y, z = POSE.get(n, (0, 0, 0)); R_ = (Matrix.Rotation(radians(z), 4, 'Z') @ Matrix.Rotation(radians(y), 4, 'Y') @ Matrix.Rotation(radians(x), 4, 'X'))
    if c == 'R': p.x = -p.x
    par = PAR.get(b)
    if b == 'Foot': q = matrice('LowerLeg.' + c) @ p; m = Matrix.Translation(q) @ Matrix.Rotation(radians(POSE[n][2]), 4, 'Z') @ Matrix.Translation(-p); MAT[n] = m; return m   # semelle a plat
    m = Matrix.Translation(p) @ R_ @ Matrix.Translation(-p)
    if b == 'Head': m = Matrix.Translation((0, 0, -.020)) @ m @ Matrix.Translation(p) @ Matrix.Scale(1.10, 4) @ Matrix.Translation(-p)                  # cou plus court
    if par: m = matrice(par + ('.' + c if c and par in ('UpperArm', 'LowerArm', 'UpperLeg', 'LowerLeg') else '')) @ m
    MAT[n] = m; return m
# la jambe d'appui plie jusqu'a ce que les deux chevilles soient a la meme hauteur
for k in range(60):
    MAT.clear(); a_, b_ = matrice('Foot.L') @ Vector(PIV['Foot']), matrice('Foot.R') @ Vector((-.1, .012, .105))
    if a_.z - b_.z < .001: break
    POSE['UpperLeg.R'] = (POSE['UpperLeg.R'][0] - .5, 6, -14); POSE['LowerLeg.R'] = (POSE['LowerLeg.R'][0] + 1, 0, 0)
# main gauche posee sur la ceinture : poignet vise, coude ouvert vers l'arriere
def base(d, av):
    z_ = -Vector(d).normalized(); y_ = -Vector(av); y_ = (y_ - z_ * (y_ @ z_)).normalized(); return Matrix((y_.cross(z_), y_, z_)).transposed().to_4x4()
def bras_vise(s, poignet, coude, doigts, pouce):
    H = matrice('Hips'); h3 = H.to_3x3(); S_ = matrice('Chest') @ Vector((s * .187, .008, 1.490)); T_ = H @ Vector(poignet); a_, b_ = .295, .260; v = T_ - S_; L_ = min(v.length, a_ + b_ - .004); v.normalize()
    c_ = (a_ * a_ + L_ * L_ - b_ * b_) / (2 * a_ * L_); e_ = h3 @ Vector(coude); e_ = (e_ - v * (e_ @ v)).normalized(); K_ = S_ + v * a_ * c_ + e_ * a_ * math.sqrt(1 - c_ * c_); W_ = S_ + v * L_; n_ = '.L' if s > 0 else '.R'
    for n, A_, R_ in (('UpperArm', S_, base(K_ - S_, W_ - K_)), ('LowerArm', K_, base(W_ - K_, (W_ - K_).normalized() * .5 - (K_ - S_).normalized())), ('Hand', W_, base(h3 @ Vector(doigts), h3 @ Vector(pouce)))):
        p = Vector(PIV[n]); p.x *= s; MAT[n + n_] = Matrix.Translation(A_) @ R_ @ Matrix.Translation(-p)
bras_vise(1, (.232, .020, 1.092), (.75, .60, .10), (-.52, -.80, -.30), (-.10, -.15, 1))
def inv(n, P): m = np.array(matrice(n).inverted(), F); return P @ m[:3, :3].T + m[:3, 3]
def dire(n, P): m = np.array(matrice(n), F); return P @ m[:3, :3].T + m[:3, 3]
def sst(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def chaine(os_l, larg):
    """Coordonnees de repos continues le long d'une chaine d'os : la peau et le tissu plient sans couture."""
    def f(P):
        Q = [inv(n, P) for n in os_l]; R_ = Q[0]
        for i in range(1, len(os_l)):
            pz = PIV[os_l[i].partition('.')[0]][2]; s = 1 if PIV[os_l[i].partition('.')[0]][2] > PIV[os_l[i-1].partition('.')[0]][2] else -1
            w = sst(((Q[i][..., 2] + Q[i-1][..., 2]) / 2 - pz) * s, -larg, larg)[..., None]; R_ = R_ * (1 - w) + Q[i] * w
        return R_
    return f
TORSE = chaine(['Hips', 'Spine', 'Chest', 'Neck', 'Head'], .05)
def trapu(R_):
    """Proportions de la tete, appliquees apres la sculpture : menton fixe, visage plus court, crane plus large. La peinture suit (elle lit la position d'avant)."""
    z = R_[..., 2]; k_ = np.interp(z, [1.650, 1.7585, 1.855, 2.2], [0, .1085 * BAS, .1085 * BAS + .0965 * HAUT, .1085 * BAS + .0965 * HAUT + .345 * SOMMET]); w = sst(z, 1.672, 1.735); Q = R_.copy(); Q[..., 2] = np.where(z > 1.650, 1.650 + k_, z); Q[..., 0] *= 1 + (LARGE - 1) * w; return Q.astype(F)
BAS, HAUT, SOMMET, LARGE = .865, .92, .74, 1.08
def rigide(n): return lambda P: inv(n, P)
# ------------------------------------------------------------------ volumes
def vn(v): return np.sqrt((v * v).sum(-1))
def ell(c, r, rot=(0, 0, 0)):
    R_ = np.array((Matrix.Rotation(radians(rot[2]), 3, 'Z') @ Matrix.Rotation(radians(rot[1]), 3, 'Y') @ Matrix.Rotation(radians(rot[0]), 3, 'X')), F); c, r = np.array(c, F), np.array(r, F)
    def f(P): q = (P - c) @ R_; a = vn(q / r); return a * (a - 1) / (vn(q / (r * r)) + 1e-6)
    f.bb = (c - r.max(), c + r.max()); return f
def cap(a, b, r1, r2=None):
    a, b = np.array(a, F), np.array(b, F); r2 = r1 if r2 is None else r2; d = b - a; L2 = float(d @ d)
    def f(P): t = np.clip(((P - a) @ d) / L2, 0, 1); return vn(P - a - t[..., None] * d) - (r1 + (r2 - r1) * t)
    f.bb = (np.minimum(a, b) - max(r1, r2), np.maximum(a, b) + max(r1, r2)); return f
def chem(pts, rs):
    fs_ = [cap(pts[i], pts[i+1], rs[i], rs[i+1]) for i in range(len(pts) - 1)]
    def f(P): d = fs_[0](P); [np.minimum(d, g_(P), out=d) for g_ in fs_[1:]]; return d
    f.bb = (np.min([g_.bb[0] for g_ in fs_], 0), np.max([g_.bb[1] for g_ in fs_], 0)); return f
def boite(c, h, r):
    c, h = np.array(c, F), np.array(h, F) - r
    def f(P): q = np.abs(P - c) - h; return vn(np.maximum(q, 0)) + np.minimum(q.max(-1), 0) - r
    return f
def cr(z, T):
    """Interpolation douce de table (Catmull-Rom)."""
    T = np.array(sorted(T), float); x = T[:, 0]; m = np.gradient(T[:, 1:], x, axis=0); i = np.clip(np.searchsorted(x, z) - 1, 0, len(x) - 2); h = x[i+1] - x[i]; t = np.clip((z - x[i]) / h, 0, 1)
    h_ = h[..., None]; t = t[..., None]; A, B = T[i, 1:], T[i+1, 1:]
    return ((2*t**3 - 3*t*t + 1) * A + (t**3 - 2*t*t + t) * h_ * m[i] + (-2*t**3 + 3*t*t) * B + (t**3 - t*t) * h_ * m[i+1]).astype(F)
def loft(T, p=2.2, cx=0, bout=.01, dep=None):
    """Table de sections (z, demi-largeur, y avant, y arriere[, centre x]) ; dep(angle, z) = relief, positif vers l'exterieur."""
    z0, z1 = min(t[0] for t in T), max(t[0] for t in T); zs = np.linspace(z0, z1, 400); V_ = cr(zs, T)
    def f(P):
        z = P[..., 2]; w = [np.interp(z, zs, V_[:, k]).astype(F) for k in range(V_.shape[1])]; x = P[..., 0] - (cx + (w[3] if len(w) > 3 else 0)); y = P[..., 1] - (w[1] + w[2]) / 2; rx, ry = np.maximum(w[0], 1e-3), np.maximum((w[2] - w[1]) / 2, 1e-3)
        a = (np.abs(x / rx) ** p + np.abs(y / ry) ** p) ** (1 / p) + 1e-6; r = np.sqrt(x * x + y * y); d = (a - 1) * r / a * np.minimum(1, .55 + .45 * np.minimum(rx, ry) / np.maximum(rx, ry))
        d = np.where(a < .05, -np.minimum(rx, ry), d)
        if dep: d = d - dep(np.arctan2(x / rx, -y / ry), z) * np.clip(a * 2 - .8, 0, 1)
        dz = np.maximum(z0 - z, z - z1); h = np.clip(.5 + .5 * (d - dz) / bout, 0, 1); return dz + (d - dz) * h + bout * h * (1 - h)
    return f
def plis(L, R_=.15):
    """Plis de tissu : (angle0, z0, angle1, z1, cambrure, largeur, hauteur) ; un flanc net, un flanc doux."""
    def f(a, z):
        s = 0
        for a0, z0, a1, z1, sag, w, h in L:
            da = (a - a0 + pi) % (2 * pi) - pi; du, dv = ((a1 - a0 + pi) % (2 * pi) - pi) * R_, z1 - z0; L2 = du * du + dv * dv; Lg = math.sqrt(L2); x, y = da * R_, z - z0
            t = (x * du + y * dv) / L2; tc = np.clip(t, 0, 1); d = (x * -dv + y * du) / Lg - sag * 4 * tc * (1 - tc); e = np.maximum(np.abs(t - tc) * Lg, 0)
            q = np.where(d > 0, d / (w * .55), d / (w * 1.5)); s = s + h * np.exp(-q * q - (e / w) ** 2) * np.sin(pi * np.clip(t, .06, .94)) ** .55
        return s
    return f
class Champ:
    def __init__(s, lo, hi, h, zone=None):
        s.lo, s.h = np.array(lo, F), h; n = np.ceil((np.array(hi) - lo) / h).astype(int) + 1; s.n = n
        G = np.stack(np.meshgrid(*[np.arange(k, dtype=F) for k in n], indexing='ij'), -1) * F(h) + s.lo; s.P = zone(G) if zone else G; s.D = np.full(n, 1, F)
    def coin(s, f, k, m):
        bb = getattr(f, 'bb', None)
        if bb is None: return (slice(None),) * 3
        lo, hi = bb[0] - k - .014, bb[1] + k + .014
        if m: lo, hi = np.array((-hi[0], lo[1], lo[2])), np.array((-lo[0], hi[1], hi[2]))
        g = s.P[::4, ::4, ::4]; e = 4 * s.h; ok = ((g >= lo - e) & (g <= hi + e)).all(-1); r_ = []
        for x in range(3):
            w_ = np.flatnonzero(ok.any(tuple(q for q in range(3) if q != x)))
            if not len(w_): return None
            r_.append(slice(max(0, w_[0] * 4 - 4), w_[-1] * 4 + 8))
        return tuple(r_)
    def op(s, f, k, sym, moins):
        for m in ((0, 1) if sym else (0,)):
            sl = s.coin(f, k, m)
            if sl is None: continue
            P = s.P[sl]; d = f(P * np.array((-1, 1, 1), F) if m else P).astype(F); D = s.D[sl]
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
    def maille(s, nom, mat, zone=None, os_=None, lis=1):
        """Surface -> maillage. zone : fonction des coordonnees de repos pour la peinture ; os_ : le champ etait au repos, on pose apres."""
        D = np.clip(s.D, -4 * s.h, 4 * s.h); g = openvdb.FloatGrid(4 * s.h); g.copyFromArray(D); v, q = g.convertToQuads(isovalue=0)[-2:] if 0 else (lambda z_: (z_[0], z_[-1]))(g.convertToQuads(isovalue=0)); v = v * s.h + s.lo; me = bpy.data.meshes.new(nom); me.from_pydata(v.tolist(), [], q.tolist()); me.materials.append(M[mat] if isinstance(mat, str) else mat)
        ob = bpy.data.objects.new(nom, me); col.objects.link(ob); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
        P = co_(ob); P = lisse(P, aretes(ob), lis, .5) if lis else P; R_ = P.astype(F)
        if os_: P = dire(os_, trapu(R_) if os_ == 'Head' else R_)
        elif zone: R_ = zone(P.astype(F))
        pose_co(ob, P); a = me.attributes.new('repos', 'FLOAT_VECTOR', 'POINT'); a.data.foreach_set('vector', R_.ravel().astype(F)); me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); OBJ.append(ob); log(nom, len(P)); return ob
TETE = 'tete-seule' in args; OBJ = []; M.update(
    peau=peint('Peau', '#4a1d24', '#96503f', '#d3956a', '#f4c696', .04, .25, .86, .75, .50, rim=.6),
    lin_=peint('Lin', '#4a4152', '#94889b', '#d8cab4', '#f8efdc', .05, .32, .92, 1.0, 1.0),
    toile=peint('Toile', '#161628', '#2c3050', '#48557c', '#7488b0', .05, .27, .84, 1.0, 1.0),
    pans=peint('Pans', '#1b1728', '#38334a', '#5d576d', '#918aa2', .05, .27, .84, 1.0, 1.0),
    cuir=peint('Cuir', '#1c0f12', '#472620', '#7e4a2e', '#c0854f', .07, .28, .80, 1.0, 1.1),
    bande=peint('Bandes', '#4b3a40', '#93827b', '#cdbb9f', '#f2e6cb', .05, .28, .86, 1.1, 1.0),
    biais=peint('Biais', '#2a1614', '#6a3a28', '#b0743c', '#e8b26a', .05, .26, .80, .9, .9),
    cheveu=peint('Cheveux', '#0d0a1c', '#1d1838', '#352d5e', '#6a62a4', .07, .30, .86, .8, .8),
    coupe=peint('Pointes', '#17406e', '#2f8fc4', '#6fd6f5', '#d6f8ff', .05, .28, .88, .8, .8)); M['toile2'] = peint('Echarpe', '#1a1626', '#3a3550', '#5f5a78', '#938fae', .05, .28, .85, 1.1, 1.1, rim=.4)
exec(open(os.path.join(ICI, 'sculpte_corps.py'), encoding='utf8').read())
exec(open(os.path.join(ICI, 'sculpte_tete.py'), encoding='utf8').read())
if not TETE: exec(open(os.path.join(ICI, 'sculpte_tenue.py'), encoding='utf8').read())
exec(open(os.path.join(ICI, 'sculpte_rendu.py'), encoding='utf8').read())
