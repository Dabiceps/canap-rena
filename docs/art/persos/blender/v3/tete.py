"""Tete : crane, visage sculpte (paupieres, nez, levres), yeux, sourcils, cheveux. Repos : menton z 1.655, sommet 1.920."""
OX, OY, OZ, OR = .0335, -.0690, 1.7780, .0185                                  # centre et rayon de l'oeil
def paup(x):
    """Bords des paupieres (bas, haut) a l'abscisse x."""
    t = np.clip((x - .0165) / .0355, 0, 1); axe = OZ - .0026 + .0058 * t; s = lambda e: np.maximum(np.sin(pi * t ** e), 0)
    return axe - .0060 * s(1.30) ** .80, axe + .0085 * s(.80) ** .72
def fente(P):
    x = np.abs(P[..., 0]); b, h = paup(x); return np.maximum(np.maximum(P[..., 2] - h, b - P[..., 2]), np.maximum(.0165 - x, x - .0520))
def sillon(P, z, l, w): return np.exp(-((P[..., 2] - z) / l) ** 2) * w                                       # trait creuse sur la surface
def tete(c):
    P = c.P; X = np.abs(P[..., 0]); Z = P[..., 2]; AV = sst(-P[..., 1], .055, .070)
    c.u(ell((0, .014, 1.829), (.0770, .1000, .0910))); c.u(ell((0, .030, 1.785), (.066, .080, .080)), .03)        # boite cranienne
    VIS = [(1.654, .012, -.0870, -.050, 2.2), (1.664, .0250, -.0935, -.030, 2.3), (1.682, .0400, -.0935, .010, 2.3), (1.705, .0520, -.0925, .030, 2.3), (1.735, .0605, -.0930, .040, 2.35), (1.765, .0660, -.0925, .045, 2.4), (1.795, .0680, -.0930, .050, 2.35), (1.830, .0670, -.0860, .050, 2.2), (1.875, .050, -.060, .050, 2.1)]
    c.u(loft(VIS, 2.2, bout=.014), .026); c.u(fus((0, -.080, 1.664), (0, .010, 1.650), .034, .013, (0, 0, -1)), .022)
    c.u(chem([(.0600, .010, 1.728), (.0570, .002, 1.704), (.0360, -.044, 1.678), (.0140, -.0800, 1.664)], [.0070, .0090, .0085, .0080], 4), .020, 1)   # machoire
    c.u(boite((0, -.0850, 1.6665), (.0165, .0120, .0100), .009, (8, 0, 0)), .014)                                   # menton
    c.u(fus((.0300, -.0850, 1.7450), (.0690, -.0150, 1.7650), .0140, .0060, (.6, -1, .1), -.1), .030, 1)          # pommette
    c.u(chem([(.0090, -.0915, 1.7995), (.0300, -.0920, 1.8065), (.0520, -.0750, 1.8050), (.0650, -.0480, 1.7930)], [.0060, .0070, .0070, .0060], 4), .014, 1)   # arcade
    c.creuse(ell((.0330, -.1020, 1.7800), (.0225, .0150, .0125), (0, -5, 14)), .014, 1)                             # orbite
    c.creuse(ell((.0115, -.1040, 1.7820), (.0055, .0100, .0100)), .010, 1)
    # nez
    c.u(chem([(0, -.0910, 1.8000), (0, -.0960, 1.7800), (0, -.1045, 1.7600), (0, -.1110, 1.7440)], [.0068, .0064, .0068, .0076], 4), .012)
    c.u(chem([(0, -.0850, 1.7900), (0, -.0920, 1.7640), (0, -.0960, 1.7450)], [.0085, .0110, .0125], 3), .008)
    c.u(ell((0, -.1115, 1.7410), (.0088, .0078, .0072)), .008); c.u(ell((.0100, -.1010, 1.7370), (.0062, .0095, .0064), (0, 0, 16)), .0090, 1)
    c.creuse(ell((.0058, -.1040, 1.7300), (.0026, .0050, .0024), (0, 0, 20)), .0030, 1)
    # bouche
    c.u(ell((0, -.0880, 1.7030), (.0270, .0120, .0180)), .014)
    c.creuse(ell((0, -.1035, 1.7205), (.0026, .0046, .0066)), .007)
    zl = 1.7035 + .0009 * np.exp(-(X / .0040) ** 2) * -1 + .0010 * np.exp(-((X - .009) / .006) ** 2) + .0012 * sst(X, .015, .024)
    c.u(fus((.0000, -.0970, 1.7088), (.0235, -.0865, 1.7045), .0048, .0062, (0, -1, .15), -.35), .0055, 1)          # levre haute
    c.u(fus((-.0200, -.0930, 1.6975), (.0200, -.0930, 1.6975), .0066, .0086, (0, -1, 0)), .0060)                   # levre basse
    c.D = c.D + sillon(P, zl, .0011, .0026) * (1 - sst(X, .0190, .0250)) * AV                                        # ligne de bouche
    c.creuse(ell((0, -.0990, 1.6850), (.0150, .0060, .0042)), .010)
    # paupieres : coque autour de l'oeil, pli au-dessus, puis la fente
    c.u(ell((OX, OY, OZ), (OR + .0020,) * 3), .0055, 1)
    b, h = paup(X); t = np.clip((X - .0165) / .0380, 0, 1); c.D = c.D + sillon(P, h + .0036 + .0008 * t, .0010, .0016) * sst(t, .02, .25) * (1 - sst(t, .85, 1.0)) * sst(-P[..., 1], .030, .050)
    c.coupe(np.where(P[..., 1] < -.035, -fente(P), -.03), .0010)
    # oreilles
    c.u(ell((.0745, .0180, 1.7660), (.0060, .0165, .0280), (12, 0, 20)), .005, 1); c.creuse(ell((.0800, .0140, 1.7700), (.0045, .0105, .0185), (12, 0, 20)), .0025, 1); c.u(ell((.0768, .0190, 1.7640), (.0026, .0050, .0110), (12, 0, 20)), .003, 1); c.u(ell((.0725, .0100, 1.7440), (.0040, .0060, .0070)), .007, 1)
    # cou
    c.u(cap((0, .040, 1.530), (0, .022, 1.740), .060, .051), .012); c.u(chem([(.0540, .022, 1.735), (.044, -.018, 1.640), (.014, -.050, 1.560)], [.0110, .0085, .0060], 5), .030, 1); c.u(ell((0, -.034, 1.638), (.011, .012, .016)), .020)
LARGE, HAUT, GROS = 1.11, .945, 1.05
def trapu(R):
    """Proportions : tete plus large et moins haute, menton fixe."""
    R = np.asarray(R, F); z = R[..., 2]; w = sst(z, 1.640, 1.690); Q = R.copy(); Q[..., 0] *= 1 + (np.interp(z, [1.66, 1.70, 1.765], [.98, 1.0, LARGE]).astype(F) * GROS - 1) * w; Q[..., 1] = .012 + (R[..., 1] - .012) * (1 + (GROS - 1) * w); Q[..., 2] = np.where(z > 1.655, 1.655 + (z - 1.655) * HAUT * GROS, z); return Q
def pose_tete(R): return dire('Head', trapu(R))
c = Champ((-.092, -.130, 1.630), (.092, .128, 1.930), .0016 if VITE else .0009); tete(c); c.coupe(1.645 - c.P[..., 2]); PT = c.maille('Tete', lis=1)
R = lit_repos(PT).astype(F); BV = BVHTree.FromPolygons([tuple(p) for p in R], [tuple(p.vertices) for p in PT.data.polygons]) if not ARGILE or 1 else None
w_ = sst(R[:, 2], 1.635, 1.700)[:, None]; pose_co(PT, dire('Neck', trapu(R)) * (1 - w_) + pose_tete(R) * w_); COUL = {}
def degr(k, stops):
    C = np.array([lin(q)[:3] for q in stops]); x = np.linspace(0, 1, len(stops)); return np.stack([np.interp(k, x, C[:, i]) for i in range(3)], -1)
def mel(A, hexa, k): return A * (1 - k[:, None]) + np.array(lin(hexa)[:3]) * k[:, None]
PEAU = '#dba079'
def peau_visage(R):
    X, Y, Z = np.abs(R[:, 0]), R[:, 1], R[:, 2]; A = np.tile(np.array(lin(PEAU)[:3]), (len(R), 1)); av = sst(-Y, .02, .05); g = lambda x, z, a, b: np.exp(-((X - x) / a) ** 2 - ((Z - z) / b) ** 2) * av
    A = mel(A, '#cf7f63', .50 * g(.040, 1.748, .020, .014)); A = mel(A, '#cc7a60', .55 * g(0, 1.741, .013, .010) * sst(-Y, .09, .10)); A = mel(A, '#cd7e64', .5 * sst(X, .070, .076) * (Z > 1.73) * (Z < 1.80))
    A = mel(A, '#b98670', .42 * av * sst(X, .0, .01) * (1 - sst(Z, 1.690, 1.725)) * sst(Z, 1.655, 1.67)); A = mel(A, '#eab58d', .45 * g(0, 1.835, .035, .025))
    b, h = paup(X); A = mel(A, '#a5604f', .55 * np.exp(-((Z - h - .0030) / .0045) ** 2) * sst(X, .016, .024) * (1 - sst(X, .050, .058)) * av)
    zl = 1.7035 + .0010 * np.exp(-((X - .009) / .006) ** 2); la = np.clip(1 - (X / .0225) ** 2, 0, 1); le = np.where(Z > zl, 1 - sst(Z, zl + .0060 * la, zl + .0078 * la + .0004), sst(Z, zl - .0098 * la - .0006, zl - .0078 * la)) * sst(la, 0, .12) * av; A = mel(A, '#b2604f', .72 * le)
    A = mel(A, '#4c1d20', .92 * np.exp(-((Z - zl + .0002) / .0009) ** 2) * (1 - sst(X, .0205, .0235)) * av)
    f = fente(R); A = mel(A, '#5d2a28', .85 * np.exp(-(f / .0011) ** 2) * (Y < -.04)); return A
COUL['Tete'] = ('visage', peau_visage(R))
# ---- yeux : globe peint
for s in (1, -1):
    u = np.concatenate([np.linspace(0, .75, 220), np.linspace(.76, pi, 50)]); u, v = np.meshgrid(u, np.linspace(0, 2 * pi, 180, endpoint=False), indexing='ij'); D = np.stack([np.sin(u) * np.cos(v), -np.cos(u), np.sin(u) * np.sin(v)], -1); D = D @ rot_((-2, 0, s * -1)).T; R_ = (D * (OR - .0003) + (s * OX, OY, OZ)).astype(F)
    o = grille('Oeil', pose_tete(R_), ferme_v=True, R=R_); r = (u / .0092 * OR).ravel() / 1.0; vz = np.sin(v).ravel(); K = degr(np.clip(.5 - .5 * vz * np.minimum(r, 1) * 1.1, 0, 1), ('#26406e', '#3f86b8', '#8fe0ea'))
    ray = .5 + .5 * np.sin(v.ravel() * 26) * np.sin(v.ravel() * 11 + 1); K = K * (.86 + .28 * ray * sst(r, .4, .8))[:, None]; K = mel(K, '#10142e', sst(r, .80, .97)); K = mel(K, '#0b0a1a', 1 - sst(r, .40, .46)); K = mel(K, '#f1e8e2', sst(r, .97, 1.05))
    ph = R_.reshape(-1, 3) - (s * OX, OY, OZ); b, h = paup(np.abs(R_.reshape(-1, 3)[:, 0])); K = K * (1 - .50 * (1 - sst(h - R_.reshape(-1, 3)[:, 2], .0000, .0052)))[:, None]
    for dx, dz, q in ((-.0030, .0036, .0021), (.0030, -.0034, .0010)): K = mel(K, '#ffffff', 1 - sst(np.hypot(ph[:, 0] - dx, ph[:, 2] - dz), q * .85, q * 1.1))
    COUL[o.name] = ('oeil', K)
# ---- bandes posees sur la peau : sourcils, cils
def sur_peau(x, z, dy=0):
    h = BV.ray_cast(Vector((x, -.2, z)), Vector((0, 1, 0))); return (h[0].y if h[0] else -.05) - dy
def ruban(nom, xs, zs, larg, ep, coul, mat='poil', ys=None, m=12):
    n = len(xs); y = np.array([sur_peau(a, b) for a, b in zip(xs, zs)]) if ys is None else ys; y = np.convolve(np.pad(y, 4, 'edge'), np.ones(9) / 9, 'valid'); T = np.gradient(np.stack([xs, zs], 1), axis=0); T /= np.linalg.norm(T, axis=1)[:, None]; a = np.linspace(0, 2 * pi, m, endpoint=False)
    c_, s_ = np.cos(a), np.sin(a); S = np.stack([xs[:, None] - T[:, 1:] * larg[:, None] * c_, y[:, None] - ep[:, None] * s_, zs[:, None] + T[:, :1] * larg[:, None] * c_], -1).astype(F)
    o = grille(nom, pose_tete(S), ferme_v=True, R=S); COUL[o.name] = (mat, np.tile(np.array(lin(coul)[:3]), (n * m, 1))); return o
POIL = '#2a1a26'
for s in (1, -1):
    t = np.linspace(0, 1, 60); xs = .0105 + .0500 * t; zs = 1.7950 + .0125 * np.sin(t * 2.0) ** 1.0 - .0030 * t ** 3
    ruban('Sourcil', s * xs, zs, (.0040 * (1 - t ** 2.4) * (.72 + .28 * sst(t, 0, .22)) + .0003), .0016 * (1 - t ** 3) + .0003, POIL)
    xs = np.linspace(.0168, .0560, 70); b, h = paup(np.minimum(xs, .0518)); zs = h + .0004 + np.maximum(xs - .0515, 0) * .55; ys = OY - np.sqrt(np.maximum((OR + .0017) ** 2 - (xs - OX) ** 2 - (zs - OZ) ** 2, 1e-8)); ys = np.minimum(ys, -.0590) - .0008; t = np.linspace(0, 1, 70)
    ruban('Cils', s * xs, zs, (.0006 + .0017 * np.sin(pi * np.clip(t * .92 + .04, 0, 1)) ** .6 * (.5 + .6 * t)), np.full(70, .0011) * (1 - t ** 6 * .8), '#1b1019', ys=ys)
if 'chauve' not in args: charge('cheveux')
