"""Cheveux : calotte courte + grosses meches modelees, balayees vers l'arriere."""
from mathutils.bvhtree import BVHTree
rng = np.random.default_rng(3); KT = dict(sombre='#221522', moyen='#43283a', clair='#7a4c58')
TE = dense(PCS['SuperHero_Male'], 1); _k = TE.P[:, 2] > 1.60; BVT = BVHTree.FromPolygons([tuple(p) for p in TE.P], [tuple(int(i) for i in f) for f in TE.F if _k[f].all()])
dz_ = (REG['jambes'] - 1) * .95; CR = np.array([0, .004, (1.722 - 1.585) * REG['tete'] + 1.585 + dz_])
def ligne(P):
    k = ORI(P); x, y, z = np.abs(k[:, 0]), k[:, 1], k[:, 2]; l = np.interp(y, [-.10, -.078, -.056, -.040, -.030, -.020, -.013, -.006, .010, .024, .032, .045, .065, .10], [1.772, 1.770, 1.757, 1.736, 1.712, 1.694, 1.694, 1.724, 1.732, 1.726, 1.700, 1.664, 1.646, 1.642]); return np.minimum((z - l) * .8, 1) - 5 * (z < 1.62)
PO_ = PO; BF_ = np.asarray(PO.F)
_a, _b, _c, _d = BP, BN, BF, PO; BP, BN, BF = PO.P, normales(PO.P, BF_), BF_
p = coque('Calotte', ligne, lambda P: .0030 + .0050 * sst(ligne(P), .004, .030), KT['moyen'], 6, 0, 0, .003, .002, None, 'cheveu'); t_ = np.clip((p.P[:, 2] - 1.72) / .12, 0, 1)[:, None]; p.T = coul(len(p.P), KT['sombre']) * t_ + coul(len(p.P), KT['moyen']) * (1 - t_)
BP, BN, BF = _a, _b, _c
def dirn(u, v): u, v = D(u), D(v); return np.array([math.sin(u), -math.cos(u) * math.cos(v), math.cos(u) * math.sin(v)])
def crane(d): h = BVT.ray_cast(Vector(CR + d * .3), Vector(-d)); return np.array(h[0]) if h[0] is not None else CR + d * .1
def courbe(P, n):
    P = np.asarray(P, float); m = len(P); t = np.linspace(0, m - 1, n); Q = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]]); i = np.minimum(t.astype(int), m - 2); f = (t - i)[:, None]; a, b, c, d = Q[i], Q[i + 1], Q[i + 2], Q[i + 3]; return .5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f ** 2 + (3 * b - a - 3 * c + d) * f ** 3)
NM = [0]
def meche(pts, w, t, n=44, m=20, tors=0):
    """pts : (cote, avant->arriere, hauteur). Lame epaisse, arete centrale, pointe franche."""
    C = np.array([crane(dirn(a, b)) + dirn(a, b) * h for a, b, h in pts]); C = courbe(C, n); T = np.gradient(C, axis=0); T /= np.linalg.norm(T, axis=1)[:, None]; N = C - CR; N -= (N * T).sum(1)[:, None] * T; N /= np.linalg.norm(N, axis=1)[:, None]; B = np.cross(T, N); s = np.linspace(0, 1, n); r = np.radians(tors) * s; B, N = B * np.cos(r)[:, None] + N * np.sin(r)[:, None], N * np.cos(r)[:, None] - B * np.sin(r)[:, None]
    W = w * (.55 + .45 * sst(s, 0, .30)) * np.maximum(1 - s ** 2.4, 0) ** .9 + 1e-4; H = t * (.6 + .4 * sst(s, 0, .3)) * np.maximum(1 - s ** 2.8, 0) ** .8 + 1e-4; a = np.linspace(0, 2 * np.pi, m, endpoint=False); ca, sa = np.cos(a), np.sin(a); up = np.where(sa > 0, sa ** 1.25 * (1 - .20 * np.cos(3 * a) ** 2), -np.abs(sa) * .45)
    P = (C[:, None] + B[:, None] * (W[:, None] * ca)[..., None] + N[:, None] * (H[:, None] * up)[..., None]).reshape(-1, 3); F = np.array([(i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j) for i in range(n - 1) for j in range(m)] + [(0, 0, 0, 0)])[:-1]
    Wt = np.zeros((len(P), len(NOMS))); Wt[:, IX['Head']] = 1; p = Piece(P, F, Wt, 'cheveu'); g = np.clip(np.repeat(s, m) * .75 + .18 * np.tile(np.maximum(sa, 0), n) - .1, 0, 1)[:, None]; T_ = coul(len(P), KT['sombre']) * (1 - g) + coul(len(P), KT['clair']) * g; z = np.repeat(s, m) - .34 - .06 * np.tile(ca ** 2, n); li = (.55 * np.exp(-(z / .055) ** 2) * np.tile(sa > .15, n))[:, None]; p.T = T_ * (1 - li) + coul(len(P), '#a97a80') * li; NM[0] += 1; SCN[f'Meche{NM[0]:02d}'] = p
J = lambda a: a * rng.uniform(-1, 1)
# tout part d'une raie a gauche (+u) et file vers la droite et l'arriere ; meches larges et plates qui se recouvrent, pointes qui decollent
for u, v0, v1 in ((-46, 132, 206), (-28, 136, 214), (-9, 140, 218), (10, 140, 218), (29, 136, 214), (46, 132, 206), (-37, 158, 222), (-18, 164, 226), (1, 166, 227), (20, 164, 226), (37, 158, 222)): meche([(u, v0, .000), (u + 1, v0 + 24, .012), (u * 1.03 + J(3), v0 + 48, .012), (u * 1.03 + J(6), v1, .013 + J(.004))], .0185, .0062, tors=J(14))
for c in (-1, 1):
    for u, v0, v1 in ((57, 52, 118), (56, 74, 146), (53, 98, 172)): meche([(c * u, v0, .000), (c * (u + 2), v0 + 20, .007), (c * (u + 5), v0 + 44, .009), (c * (u + 5) + J(4), v1, .013)], .0165, .0050, tors=c * 8)
for u, L in ((44, .010), (28, .017), (11, .021), (-7, .022), (-25, .019), (-42, .013)): meche([(u + 8, 66, .003), (u + 4, 86, L), (u - 4, 112, L * 1.02), (u - 13 + J(3), 140, L * .90), (u - 20 + J(6), 164 + J(8), L * .7 + .012 + J(.005))], .0235, .0072, tors=J(12))
for u, L, v1 in ((40, .012, 104), (27, .021, 114), (13, .027, 122), (-2, .029, 124), (-17, .027, 118), (-32, .020, 108)): meche([(u + 7, 42 + (abs(u) / 45) ** 2 * 5, .000), (u + 5, 52, L * .70), (u - 1, 68, L * 1.10), (u - 11, 88, L * 1.12), (u - 24 + J(4), v1, L * .95 + .010 + J(.004))], .0215, .0074, tors=8 + J(10))
for p_, w in (([(16, 46, .002), (9, 45, .022), (-3, 36, .030), (-16, 22, .021), (-24, 6, .011)], .0125), ([(24, 46, .002), (20, 44, .020), (12, 34, .027), (3, 22, .018), (-2, 12, .011)], .0090), ([(6, 46, .002), (-6, 44, .022), (-21, 33, .026), (-35, 17, .015), (-43, 0, .008)], .0105), ([(33, 45, .002), (36, 38, .016), (43, 24, .016), (50, 8, .010)], .0080)): meche(p_, w, .0052)
