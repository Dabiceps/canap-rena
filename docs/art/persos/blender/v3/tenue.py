"""Tenue : maillot sombre, long manteau sans manches a la couleur du joueur, pantalon, bottes, ceinture, brassards. Tout est tire du volume du corps."""
hC = CN.h; JOUEUR = next((a[8:] for a in args if a.startswith('couleur=')), '#2a62c4')
VIOLET, OS, OR_, CUIR, CUIR2, CHARBON = '#3a3050', '#e4d6bd', '#c8923e', '#5e3524', '#8a5534', '#3b3f58'
def assombrit(h, k): h = h.lstrip('#'); return '#' + ''.join('%02x' % int(int(h[i:i+2], 16) * k) for i in (0, 2, 4))
def deg_z(z, a, b, bas, haut): return degr(np.clip((z - a) / (b - a), 0, 1), (bas, haut))
def torse_dir(R):
    """Pose du torse depuis le repos (melange lisse des os)."""
    R = np.asarray(R, F); O = dire('Hips', R)
    for n in ('Spine', 'Chest', 'Neck'): w = sst(R[..., 2] - PIV[n][2], -.055, .055)[..., None]; O = O * (1 - w) + dire(n, R) * w
    return O
def neuf(D): c = Champ.__new__(Champ); c.lo, c.h, c.n, c.W, c.P, c.D = CN.lo, CN.h, CN.n, CN.W, CN.R, D; return c
def plis(a, z, L, R_=.09):
    """(angle0, z0, angle1, z1, courbure, largeur, hauteur) : un flanc net, un flanc doux."""
    s = 0
    for a0, z0, a1, z1, sag, w, h in L:
        a0, a1 = radians(a0), radians(a1); da = (a - a0 + pi) % (2 * pi) - pi; du, dv = ((a1 - a0 + pi) % (2 * pi) - pi) * R_, z1 - z0; L2 = du * du + dv * dv; Lg = math.sqrt(L2); x, y = da * R_, z - z0; t = (x * du + y * dv) / L2; tc = np.clip(t, 0, 1); d = (x * -dv + y * du) / Lg - sag * 4 * tc * (1 - tc); e = np.abs(t - tc) * Lg
        s = s + h * np.exp(-np.where(d > 0, d / (w * .6), d / (w * 1.5)) ** 2 - (e / w) ** 2) * np.maximum(np.sin(pi * np.clip(t, .06, .94)), 0) ** .6
    return s
RT = CN.R; X, Y, Z = np.abs(RT[..., 0]), RT[..., 1], RT[..., 2]; bas_ = sst(Z, 1.40, 1.46); TB = CN.DT * (1 - bas_) + CN.D * bas_
lx = np.interp(Z, [1.36, 1.44, 1.50, 1.60], [.222, .190, .176, .166]).astype(F)                                       # emmanchure
# ---- maillot
def anneau(R, a, b): return np.where(R[..., 2] > 1.48, (1 - np.sqrt((R[..., 0] / a) ** 2 + ((R[..., 1] - .034) / b) ** 2)) * min(a, b), -.05)
colm = lambda R: R[..., 2] - 1.612 - .10 * (R[..., 1] - .03) - .07 * sst(np.abs(R[..., 0]), .062, .090)
c = neuf(np.maximum(np.maximum(flou(TB, 1, 1) - .0035 - .0045 * sst(Z, 1.53, 1.57), X - lx + .006), np.maximum(1.05 - Z, colm(RT))).astype(F)); o = c.maille('Maillot', TORSE, lis=2, bord=colm); R = lit_repos(o); K = deg_z(R[:, 2], 1.08, 1.50, '#2c2542', '#453a60')
COUL['Maillot'] = ('tissu', K, colm(R) + .0085)
# ---- manteau, haut : ouvert devant, ceintre
OZ_ = np.linspace(1.08, 1.64, 200); OX_ = cr(OZ_, [(1.08, .010), (1.16, .031), (1.26, .062), (1.36, .085), (1.45, .094), (1.54, .091), (1.64, .080)])[:, 0]
def ouvre(R): x, y, z = np.abs(R[..., 0]), R[..., 1], R[..., 2]; return np.where(y < .01, np.interp(z, OZ_, OX_) - x, -.05)
bord = lambda R: np.maximum(ouvre(R), np.abs(R[..., 0]) - np.interp(R[..., 2], [1.36, 1.44, 1.50, 1.60], [.222, .190, .176, .166]))
T3 = flou(TB, max(1, round(.009 / hC))); an = np.arctan2(RT[..., 0], -Y); re = plis(an, Z, [(100, 1.40, 60, 1.22, .01, .010, .005), (118, 1.36, 88, 1.16, .01, .011, .005), (-100, 1.40, -62, 1.20, -.01, .010, .005), (-125, 1.34, -92, 1.15, -.01, .011, .005), (150, 1.32, 172, 1.14, 0, .012, .005), (-150, 1.34, -170, 1.13, 0, .012, .005), (60, 1.20, 105, 1.13, -.006, .008, .004), (-60, 1.21, -105, 1.12, .006, .008, .004)], .14)
B_ = bord(RT); ext = T3 - .0125 - re - .0024 * (1 - sst(-B_, .0085, .0145)); BT = lambda R: np.maximum(np.maximum(bord(R), anneau(R, .072, .082)), R[..., 2] - 1.672); D = smax(np.maximum(np.maximum(ext, -(T3 - .0040)), 1.085 - Z), BT(RT), .004)
c = neuf(D.astype(F)); o = c.maille('Manteau', TORSE, lis=2, bord=bord); R = lit_repos(o); K = deg_z(R[:, 2], 1.08, 1.56, assombrit(JOUEUR, .80), JOUEUR); COUL['Manteau'] = ('tissu', K, bord(R) + .0110)
def coque(nom, S, ep, dehors, dedans, liseré=.012, pose=None, mat='tissu'):
    """Tissu epais a partir d'une surface (nu, nv, 3) : endroit, envers, bords, lisere dore."""
    a, b = S.shape[:2]; du, dv = np.gradient(S, axis=0), np.gradient(S, axis=1); N = np.cross(du, dv); N /= np.linalg.norm(N, axis=2)[..., None] + 1e-9; e = ep * np.ones((a, b)); e[:, 0] = e[:, -1] = .0002; e = e[..., None]; Q = np.concatenate([S + N * e, (S - N * e)[::-1]], 0)
    lu = np.cumsum(np.linalg.norm(np.diff(S, axis=0, prepend=S[:1]), axis=2), 0); lv = np.cumsum(np.linalg.norm(np.diff(S, axis=1, prepend=S[:, :1]), axis=2), 1); bd = np.minimum(np.minimum(lu, lu[-1:] - lu), lv[:, -1:] - lv); fi = np.concatenate([(liseré - bd).ravel(), np.full(a * b, -1)])
    Kd = dehors.reshape(-1, 3); Ki = (dedans * np.ones((a, b, 1)))[::-1].reshape(-1, 3); P = (pose or torse_dir)(Q.astype(F)); o = grille(nom, P, ferme_u=True, R=Q.astype(F)); COUL[o.name] = (mat, np.concatenate([Kd, Ki], 0), fi); return o
LI = lambda h: np.array(lin(h)[:3])
# ---- pans du manteau : deux longues queues, coupees en biais, fendues dans le dos
def pan(s, zav, zar, vent):
    nu, nv = (110, 130) if VITE else (220, 260); U, V_ = np.meshgrid(np.linspace(0, 1, nu), np.linspace(0, 1, nv), indexing='ij'); af = 16 + 76 * V_ ** .62; ab = 183 - 12 * sst(V_, .25, 1); A = np.radians(af + (ab - af) * U); zb = zav + (zar - zav) * U ** .8; z = 1.115 + (zb - 1.115) * V_
    T = [(.40, .315, .350), (.55, .285, .300), (.75, .246, .235), (.90, .238, .196), (1.02, .209, .168), (1.115, .152, .112)]; g = cr(z.ravel(), T).reshape(nu, nv, 2); d = 1.115 - z; w = sst(d, .02, .45); ph = A * 8.0 + .9 * s + 1.4 * np.sin(A * 2.3) + d * 1.6; f = (np.sin(ph) + .28 * np.sin(2 * ph + 1.0)) * (.004 + .034 * w) * (.55 + .45 * np.sin(A * 1.7 + s) ** 2)
    rx, ry = g[..., 0] + f, g[..., 1] + f; x = s * rx * np.sin(A) + vent[0] * w * w; y = .010 - ry * np.cos(A) + vent[1] * w * w; S = np.stack([x, y, z], -1); S = S if s < 0 else S[::-1]
    K = degr(np.clip(d / .62, 0, 1), (JOUEUR, assombrit(JOUEUR, .92), assombrit(JOUEUR, .66))); K = K * (1 + .10 * np.sin(ph) * w)[..., None]; K = K if s < 0 else K[::-1]; coque('Pan', S, .0032, K, LI(OS), .013, lambda P: dire('Hips', P))
pan(1, .74, .47, (.05, .05)); pan(-1, .84, .60, (.02, .04))
# ---- col droit
nu, nv = 160, 50; U, V_ = np.meshgrid(np.linspace(-1, 1, nu), np.linspace(0, 1, nv), indexing='ij'); A = np.radians(180 + 138 * U); zc = 1.536 + .052 * np.sin(A) ** 2 + .036 * (1 - np.abs(U)) ** .8 + V_ * (.072 + .020 * np.abs(U) ** 3); rx = .088 + .006 * V_ + .014 * V_ ** 2; ry = .092 + .002 * V_ + .012 * V_ ** 2; S = np.stack([-rx * np.sin(A) * -1, .026 - ry * np.cos(A), zc], -1); coque('Col', S, .0032, degr(V_, (assombrit(JOUEUR, .85), JOUEUR)), LI(OS), .009)
# ---- ceinture, boucle
def sangle(nom, base, z0, z1, e0, e1, K, incl=0): zz = Z + incl * RT[..., 0]; c = neuf(np.maximum(np.maximum(base - e1, -(base - e0)), np.maximum(z0 - zz, zz - z1)).astype(F)); o = c.maille(nom, TORSE, lis=6); COUL[nom] = K; return o
CE = flou(CN.DT, max(1, round(.012 / hC))); sangle('Ceinture', CE, 1.088, 1.146, .006, .0215, ('cuir', CUIR)); sangle('Liseré1', CE, 1.139, 1.148, .006, .0235, ('metal', OR_)); sangle('Liseré2', CE, 1.086, 1.094, .006, .0235, ('metal', OR_)); sangle('Sangle', CE, 1.052, 1.076, .008, .0280, ('cuir', CUIR2), .28)
def piece(nom, f, lo, hi, h, pose, K, lis=1): c = Champ(lo, hi, h); f(c); o = c.maille(nom, lis=lis); R = lit_repos(o).astype(F); pose_co(o, pose(R)); COUL[nom] = K; return o
def boucle(c): c.u(boite((0, -.121, 1.117), (.037, .0065, .036), .004)); c.creuse(boite((0, -.128, 1.117), (.028, .0055, .027), .002), .002); c.u(boite((0, -.1240, 1.117), (.046, .0045, .0065), .002, (0, 38, 0)), .002)
piece('Boucle', boucle, (-.06, -.14, 1.06), (.06, -.10, 1.17), .0010, torse_dir, ('metal', '#d8a64c'))
# ---- pantalon
def leg(s): z = JAMBE(s); return (lambda P: miroir(z(P))) if s == 'R' else z
jj = [np.array(matrice(n + '.' + s) @ piv(n + '.' + s)) for s in 'LR' for n in ('UpperLeg', 'LowerLeg')]; hP = .0042 if VITE else .0030; c = Champ(np.min(jj, 0) - (.17, .20, .16), np.max(jj, 0) + (.17, .19, .14), hP, TORSE); torse(c); DP = flou(np.maximum(c.D - .007 + .022 * sst(-c.P[..., 2], -1.010, -.915) * sst(-c.P[..., 1], -.01, .04), c.P[..., 2] - 1.125), 3); RL = {}
c.coin = lambda f, k, m: (slice(None),) * 3
for s in 'LR':
    c.repere(leg(s)); RL[s] = c.P; c.D = np.full(c.n, 1, F); jambe(c, False); a = np.arctan2(c.P[..., 0] - .100, -(c.P[..., 1] - .004)); z = c.P[..., 2]; q = -1 if s == 'R' else 1
    Lp = [(-60, .97, 20, .90, .010, .012, .008), (-70, .93, 10, .84, .010, .012, .007), (-95, .90, -40, .78, .006, .012, .006), (60, .93, 120, .84, -.006, .013, .006), (-150, .64, 160, .60, .006, .010, .009), (-130, .60, 140, .555, -.004, .010, .010), (-120, .54, 130, .505, .004, .010, .008), (40, .66, 110, .60, .006, .011, .007), (-50, .65, -110, .59, -.006, .011, .007), (-40, .47, 50, .455, -.012, .012, .009), (70, .475, 170, .452, -.010, .012, .008), (-170, .478, -80, .455, -.010, .012, .008), (150, .86, 110, .72, .004, .014, .006), (-150, .84, -115, .70, -.004, .014, .006)]
    am = .003 + .012 * sst(z, .455, .50) * (1 - .6 * sst(z, .55, .70)) + .009 * sst(z, .70, .90); D = c.D - am - 1.15 * plis(a, z, Lp, .075) * sst(z, .455, .49); k = .050; t = np.clip(.5 + .5 * (D - DP) / k, 0, 1); DP = D + (DP - D) * t - k * t * (1 - t)
zz = np.minimum(RL['L'][..., 2], RL['R'][..., 2]); DP = flou(DP, 2, 1); c.D = np.maximum(np.maximum(DP, .395 - zz), TORSE(c.W)[..., 2] - 1.105); o = c.maille('Pantalon', TORSE, lis=3); COUL['Pantalon'] = ('tissu', deg_z(lit_repos(o)[:, 2], .40, 1.05, '#2b2d44', '#444a68'))
# ---- bottes
def botte(s):
    c, z = jambe_seule(s, .0036 if VITE else .0024, False); P = c.P; rv = .452 + .030 * sst(-P[..., 1], .0, .06); Dj = flou(c.D, 2) - .0100; c.D = np.maximum(Dj, P[..., 2] - .30)
    c.u(cap((.100, .024, .110), (.100, .014, .200), .049, .047), .02); c.u(ell((.100, .048, .062), (.040, .046, .060)), .025); c.u(fus((.100, .030, .085), (.108, -.172, .036), .046, .036, (0, 0, 1), .10), .030); c.u(ell((.108, -.130, .040), (.047, .078, .034), (0, 0, -6)), .020); c.D = np.maximum(c.D, .010 - P[..., 2])
    c.D = c.D - .0020 * np.exp(-((P[..., 2] - .150 + .10 * P[..., 1]) / .009) ** 2) - .0022 * np.exp(-((P[..., 2] - .180 + .12 * P[..., 1]) / .009) ** 2); g = c.maille('Botte.' + s, z, lis=2); COUL[g.name] = ('cuir', deg_z(lit_repos(g)[:, 2], .02, .30, assombrit(CUIR, .85), '#6e4029'))
    for i, (z0, pe) in enumerate(((.118, -.42), (.205, .10))):                       # sangles de botte
        sv = c.D; c.D = np.maximum(np.maximum(sv - .0050, -(sv + .002)), np.abs(P[..., 2] - z0 - pe * P[..., 1]) - .0105); g = c.maille('Attache%d.%s' % (i, s), z, lis=2); COUL[g.name] = ('cuir', '#2f1d22'); c.D = sv
    # tige : cuir rabattu, pointe devant
    e = .0130 + .017 * sst(P[..., 2], .28, .46); c.D = np.maximum(np.maximum(flou(jambe_seule(s, c.h, False)[0].D, 3) - e - .004 * (1 - sst(np.minimum(rv - P[..., 2], P[..., 2] - .268), .008, .011)), .268 - P[..., 2]), P[..., 2] - rv); g = c.maille('Tige.' + s, z, lis=2); R = lit_repos(g); r2 = .452 + .030 * sst(-R[:, 1], .0, .06); COUL[g.name] = ('cuir', deg_z(R[:, 2], .27, .46, '#6b3d27', CUIR2), .0095 - np.minimum(r2 - R[:, 2], R[:, 2] - .268))
    c.D = np.full(c.n, 1, F); c.u(ell((.110, -.118, .010), (.0475, .094, .045), (0, 0, -6))); c.u(ell((.100, .046, .010), (.040, .049, .045)), .040); c.D = np.maximum(c.D, np.abs(P[..., 2] - .007) - .012); g = c.maille('Semelle.' + s, z, lis=2); COUL[g.name] = ('cuir', '#2a1a1c')
for s in 'LR': botte(s)
# ---- brassards, mains
def brassard(s):
    c, z = bras_seul(s, .0030 if VITE else .0018); P = c.P; B = flou(c.D, 2); zh = 1.150 + .030 * sst(P[..., 1], -.03, .05); bd = lambda z_, y: np.minimum(1.150 + .030 * sst(y, -.03, .05) - z_, z_ - .968); e = .0062 + .0035 * sst(P[..., 2], .98, 1.15) + .0028 * (1 - sst(bd(P[..., 2], P[..., 1]), .0075, .0095)); c.D = np.maximum(np.maximum(B - e, P[..., 2] - zh), .968 - P[..., 2])
    g = c.maille('Brassard.' + s, z, lis=2); R = lit_repos(g); COUL[g.name] = ('cuir', deg_z(R[:, 2], .97, 1.17, CUIR, CUIR2), .0082 - bd(R[:, 2], R[:, 1]))
    for i, z0 in enumerate((1.020, 1.085)): c.D = np.maximum(B - .0125 - .001 * i, np.abs(P[..., 2] - z0 - .10 * P[..., 1]) - .0070); g = c.maille('Lien%d.%s' % (i, s), z, lis=2); COUL[g.name] = ('cuir', '#3a2226')
for s in 'LR':
    brassard(s); o = une_main(s, .0022 if VITE else .0014); R = lit_repos(o); K = np.tile(LI(PEAU), (len(R), 1)); COUL[o.name] = ('peau', mel(K, '#cf8468', .5 * (1 - sst(R[:, 2], .775, .86))))
COUL['Torse'] = ('peau', PEAU)

if 'torsenu' in args:                                                            # sans le haut, pour juger la carrure
    for o in list(OBJ):
        if o.name.split('.')[0] in ('Maillot', 'Manteau', 'Pan', 'Col', 'Sangle'): OBJ.remove(o); bpy.data.objects.remove(o)
