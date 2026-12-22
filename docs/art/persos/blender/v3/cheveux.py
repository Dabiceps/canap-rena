"""Cheveux : cotes courts, dessus long peigne en arriere, chaque meche modelee."""
CR = V(0, .014, 1.829)
def cuir(d):
    h = BV.ray_cast(Vector(CR + d * .3), Vector(-d)); return np.array(h[0]) if h[0] is not None else CR + d * .09
def dirn(u, v): u, v = radians(u), radians(v); return V(sin(u), -cos(u) * cos(v), cos(u) * sin(v))
TEINTE = ('#1d1626', '#3a2a3f', '#5b4358')
def meche(pts, w, t, prof=None, n=40, m=24, torsion=0):
    """pts : (u, v, hauteur) ; u = cote, v = de l'avant (0) a l'arriere (180) en passant par le dessus."""
    q = courbe(pts, max(2, n // (len(pts) - 1))); C = np.array([cuir(dirn(a, b)) + dirn(a, b) * h for a, b, h in q]); C = np.array([C[max(0, i-1):i+2].mean(0) for i in range(len(C))]); N0 = np.array([dirn(a, b) for a, b, _ in q]); k = len(C); s = np.linspace(0, 1, k)
    T = np.gradient(C, axis=0); T /= np.linalg.norm(T, axis=1)[:, None]; B = np.cross(T, N0); B /= np.linalg.norm(B, axis=1)[:, None]; N = np.cross(B, T); ro = radians(torsion) * s; B, N = B * np.cos(ro)[:, None] + N * np.sin(ro)[:, None], N * np.cos(ro)[:, None] - B * np.sin(ro)[:, None]
    W = w * (np.clip(s / .22, 0, 1) ** .6 * .45 + .55) * (1 - s ** 2.6) ** .85 + .0002; H = t * (1 - s ** 3) ** .8 + .0002; a = np.linspace(0, 2 * pi, m, endpoint=False); ca, sa = np.cos(a), np.sin(a); up = np.where(sa > 0, sa * (1 - .34 * np.cos(4.5 * a) ** 2 * (1 - np.abs(ca) ** 4)), sa * .5)
    S = (C[:, None] + B[:, None] * (W[:, None] * ca)[..., None] + N[:, None] * (H[:, None] * up)[..., None]).astype(F); o = grille('Meche', pose_tete(S), ferme_v=True, R=S); K = degr(np.clip(np.repeat(s, m) * .8 + .25 * np.tile(np.abs(ca), k), 0, 1), TEINTE); zz_ = np.repeat(s, m) - .30 - .05 * np.tile(np.cos(4.5 * a), k) - .03 * rng.uniform(-1, 1); K = mel(K, '#8f7492', .55 * np.exp(-(zz_ / .050) ** 2) * np.tile(sa > .1, k)); COUL[o.name] = ('cheveu', K); return o
rng = np.random.default_rng(4)
# calotte : cheveux courts sur les cotes, ligne nette
R = lit_repos(PT); n_ = no_(PT); X, Y, Z = np.abs(R[:, 0]), R[:, 1], R[:, 2]
lig = np.interp(Y, [-.095, -.070, -.045, -.030, -.012, .004, .020, .034, .050, .070, .10], [1.852, 1.846, 1.826, 1.800, 1.776, 1.790, 1.798, 1.770, 1.738, 1.722, 1.716]); lig = lig + sst(-Y, .055, .075) * (.013 * sst(X, .022, .050) - .005 * np.exp(-(X / .012) ** 2)); d = Z - lig
idx = np.flatnonzero(d > -.002); tag = np.zeros(len(R), bool); tag[idx] = True; pv = lit(PT.data.polygons, 'vertices', 0) if 0 else lit(PT.data.loops, 'vertex_index', len(PT.data.loops), np.int32).reshape(-1, 4); q = pv[tag[pv].all(1)]; us = np.unique(q); mp = np.full(len(R), -1); mp[us] = np.arange(len(us))
an = np.arctan2(R[us, 2] - 1.79, R[us, 1] + .05); pe = .0006 * np.sin(an * 62 + 6 * np.sin(R[us, 2] * 60)); ep = (-.0012 + .0058 * sst(d[us], 0, .012) + pe * sst(d[us], .003, .012))[:, None]; NR = np.array(no_(PT)[us]) @ np.array(matrice('Head').to_3x3())
Rc = (R[us] + NR * ep).astype(F); o = brut('Calotte', pose_tete(Rc), mp[q]); repos(o, Rc); COUL[o.name] = ('cheveu', degr(np.clip(.15 + 400 * pe * .5 + .25, 0, 1), TEINTE))
rng = np.random.default_rng(4)
# dessus : trois rangs qui partent de la ligne de front et filent vers l'arriere, meches de largeurs variees
for r, (v0, v1, L, w, n_m, U_) in enumerate(((50, 192, .010, .0165, 10, 50), (30, 170, .019, .0140, 11, 48), (15, 148, .025, .0128, 11, 42))):
    for i, u in enumerate(np.linspace(-U_, U_ - 2 * r, n_m)):
        j = rng.uniform(-1, 1, 7); c_ = 1 - (abs(u) / 62) ** 2; du = -12 - 4 * r + 7 * j[0]; g = 1 + .38 * j[5]; e = .0045 * j[6]
        meche([(u, v0 + 6 * (abs(u) / 45) ** 2, -.003), (u + du * .1, v0 + 14 + 4 * j[1], L * (.60 + .3 * c_) + e), (u * 1.02 + du * .4, v0 + 45, L * (.66 + .42 * c_) + e), (u * 1.05 + du * .8, (v0 + v1) / 2 + 14, L * .62 * (.7 + .3 * c_) + e), (u + du * 1.3, v1 + 13 * j[3], .012 + .012 * (r > 0) + .006 * j[4])], w * g, .0070 + .0012 * j[2], torsion=14 * j[4])
# nuque et cotes : meches courtes couchees
for u, v0, v1, w in ((-34, 150, 214, .013), (-12, 155, 222, .014), (12, 152, 220, .014), (34, 150, 212, .013), (-56, 120, 190, .012), (56, 120, 190, .012), (0, 175, 226, .012), (-24, 178, 224, .011), (24, 178, 222, .011)): meche([(u, v0, .000), (u, v0 + (v1 - v0) * .35, .009), (u * 1.05, v0 + (v1 - v0) * .7, .007), (u * 1.08, v1, .007)], w, .006)
# meches libres sur le front et les tempes, longueurs inegales
for p, w, e in (([(-14, 34, .014), (-18, 26, .028), (-23, 13, .023), (-26, 0, .013), (-23, -12, .010)], .0085, .0044), ([(-6, 34, .014), (-10, 27, .026), (-15, 16, .020), (-19, 4, .012)], .0062, .0034), ([(-24, 33, .012), (-30, 24, .026), (-36, 11, .020), (-40, -4, .012)], .0075, .0040), ([(3, 32, .014), (0, 25, .026), (-4, 17, .020), (-9, 10, .013)], .0050, .0030), ([(-36, 30, .010), (-44, 20, .020), (-51, 6, .013), (-54, -9, .009)], .0062, .0034), ([(34, 32, .012), (42, 22, .022), (50, 8, .014), (54, -6, .009)], .0064, .0034)): meche(p, w, e)
