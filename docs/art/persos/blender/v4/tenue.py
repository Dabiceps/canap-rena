"""Tenue : coques tirees du corps, tissus tombes par simulation, bottes fondues autour du pied."""
import hashlib, tempfile
JOUEUR = next((a.split('=')[1] for a in args if a.startswith('couleur=')), '#e6e6e6' if 'cuire' in args else '#2a62c4'); DEDANS = '#7d7d8c' if 'cuire' in args else '#26305e'; BOUTS = []; LINGE, INDIGO, CUIRC = '#e2cfae', '#33304f', '#6b4336'
CO = dense(PCS['SuperHero_Male'], 1); BP, BN = PO.P, normales(PO.P, PO.F); BF = np.asarray(PO.F); COP = pose(CO.P, CO.W)
from mathutils.kdtree import KDTree
def arbre(P):
    k = KDTree(len(P))
    for i, p in enumerate(P): k.insert(p, i)
    k.balance(); return k
def coul(n, c): return np.tile(np.array(lin(c)[:3]), (n, 1))
def epaissit(P, F, N, th):
    """Ferme une nappe : dessous et tranche."""
    F = np.asarray(F); n = len(P); e = np.concatenate([F[:, [i, (i + 1) % 4]] for i in range(4)]); k = np.sort(e, 1); _, inv, c = np.unique(k, axis=0, return_inverse=True, return_counts=True); b = e[c[inv.ravel()] == 1]; return np.concatenate([P, P - N * np.asarray(th).reshape(-1, 1)]), np.concatenate([F, F[:, ::-1] + n, np.stack([b[:, 1], b[:, 0], b[:, 0] + n, b[:, 1] + n], 1)])
def coque(nom, f, off, couleur, liss=20, ourlet=.012, relief=.0022, th=.004, mini=.004, plis=None, mat='tissu', c2='#cf9a45', dedans=None, garde=None, nl=0):
    P, N = BP.copy(), BN; v = f(P); m = (v[BF].mean(1) > 0) & (garde(P)[BF].all(1) if garde else True); F = BF[m]; u = np.unique(F); mp = np.full(len(P), -1); mp[u] = np.arange(len(u)); F = mp[F]; P, N, W = P[u], N[u], PO.W[u]
    for _ in range(2):                                                            # bord net : recale sur la ligne de coupe
        v = f(P); h = 1e-4; G = np.stack([(f(P + np.eye(3)[i] * h) - v) / h for i in range(3)], 1); G -= (G * N).sum(1)[:, None] * N; e = np.concatenate([F[:, [i, (i + 1) % 4]] for i in range(4)]); _, inv, c = np.unique(np.sort(e, 1), axis=0, return_inverse=True, return_counts=True); bd = np.unique(e[c[inv.ravel()] == 1]); q = np.zeros(len(P), bool); q[bd] = True; q &= np.abs(v) < .008; P[q] -= (v[q] / np.maximum((G[q] ** 2).sum(1), .1))[:, None] * G[q]
    be = np.sort(e, 1)[np.isin(inv.ravel(), np.flatnonzero(c == 1))]; bn = np.maximum(np.bincount(be.ravel(), minlength=len(P)), 1)[:, None]
    for _ in range(40): S = np.zeros_like(P); np.add.at(S, be[:, 0], P[be[:, 1]]); np.add.at(S, be[:, 1], P[be[:, 0]]); P[q] += .5 * (S / bn - P)[q]
    if nl: N = lisse(N, F.tolist(), 1, nl); N /= np.linalg.norm(N, axis=1)[:, None]
    v = f(P); o = off(P) if callable(off) else np.full(len(P), off); Q = P + N * o[:, None]; w = np.ones(len(P)); w[bd] = .0; Q = lisse(Q, F.tolist(), w, liss, .6); d = ((Q - P) * N).sum(1); Q += N * np.maximum(0, np.minimum(mini, o) - d)[:, None]; N2 = normales(Q, F)
    if plis is not None: Q += N2 * (plis(P) * sst(v, 0, .03))[:, None]; N2 = normales(Q, F)
    if relief: Q += N2 * (relief * (1 - sst(v, ourlet - .0012, ourlet + .0012)))[:, None]
    n = len(Q); Q, F = epaissit(Q, F, N2, th); p = Piece(Q, F, np.concatenate([W, W]), mat); p.T = np.concatenate([coul(n, couleur), coul(n, dedans or couleur) * .55]); p.filet = np.concatenate([ourlet - v if ourlet else np.full(n, -1.), np.full(n, -1.)]); p.c2 = c2; SCN[nom] = p; return p
def pli(P, a, b, amp, w, face=-1):
    """Un pli : arete franche d'un cote, douce de l'autre, qui meurt aux deux bouts (vue de face : x, z)."""
    a, b = np.array(a), np.array(b); d = b - a; L = np.linalg.norm(d); d = d / L; Q = P[:, [0, 2]] - a; s = Q @ d / L; t = Q @ np.array([-d[1], d[0]]); w_ = w * (.5 + .9 * np.clip(s, 0, 1)); pr = np.where(t > 0, np.exp(-(t / w_) ** 2), np.exp(-(t / (w_ * .45)) ** 2)) - .45 * np.exp(-((t + w_ * .95) / (w_ * .6)) ** 2); return amp * pr * sst(s, -.05, .25) * (1 - sst(s, .6, 1.05)) * sst(face * P[:, 1], -.02, .04)
def simule(nom, P, F, pin, obst=None, images=45, masse=.25, raideur=8, flex=.4, gonfle=0., dist=.006, auto=False, vit=6):
    """Tissu pose sur le corps, en pose. Le resultat est garde d'un lancement a l'autre."""
    F = np.asarray(F); cle = hashlib.md5(b''.join(np.ascontiguousarray(np.round(x, 5)).tobytes() for x in (P, F, pin, *(obst or (COP, np.asarray(CO.F))))) + repr((images, masse, raideur, flex, gonfle, dist, auto, vit)).encode()).hexdigest(); fc = os.path.join(tempfile.gettempdir(), f'heros4_{nom}_{cle}.npy')
    if os.path.exists(fc): return np.load(fc)
    sc = bpy.context.scene; c = objet('corps', *(obst or (COP, CO.F))); c.modifiers.new('col', 'COLLISION'); c.collision.thickness_outer = dist; c.collision.cloth_friction = 12; o = objet('tissu', P, F); g = o.vertex_groups.new(name='pin')
    for k in np.unique(np.round(pin, 2)):
        if k > 0: g.add(np.flatnonzero(np.round(pin, 2) == k).tolist(), float(k), 'REPLACE')
    m = o.modifiers.new('t', 'CLOTH'); s = m.settings; s.quality = vit; s.mass = masse; s.tension_stiffness = s.compression_stiffness = raideur; s.shear_stiffness = raideur * .6; s.bending_stiffness = flex; s.tension_damping = s.compression_damping = 8; s.air_damping = 2; s.vertex_group_mass = 'pin'; s.pin_stiffness = 1; s.shrink_min = -gonfle
    m.collision_settings.distance_min = .003; m.collision_settings.collision_quality = 3; m.collision_settings.use_self_collision = auto; m.collision_settings.self_distance_min = .004; m.point_cache.frame_start = 1; m.point_cache.frame_end = images; sc.frame_start = 1; sc.frame_end = images
    for i in range(1, images + 1): sc.frame_set(i)
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); Q = np.zeros(len(P) * 3); e.data.vertices.foreach_get('co', Q); sc.frame_set(1); bpy.data.objects.remove(o); bpy.data.objects.remove(c); Q = Q.reshape(-1, 3); print('sim', nom, 'max', np.abs(Q - P).max(), f'{time.time() - T0:.0f}s', flush=True); np.save(fc, Q); return Q
def raffine(P, F, niv, extra):
    """Subdivise une nappe deja posee, avec des champs par point."""
    o = objet('t', P, F); me = o.data
    for k, v in extra.items(): me.attributes.new(k, 'FLOAT', 'POINT').data.foreach_set('value', np.asarray(v, np.float32))
    m = o.modifiers.new('s', 'SUBSURF'); m.levels = niv; m.boundary_smooth = 'PRESERVE_CORNERS'; e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data; n = len(e.vertices); Q = np.zeros(n * 3); e.vertices.foreach_get('co', Q); G = np.zeros(len(e.loops), np.int32); e.loops.foreach_get('vertex_index', G); R = {}
    for k in extra: R[k] = np.zeros(n, np.float32); e.attributes[k].data.foreach_get('value', R[k])
    bpy.data.objects.remove(o); return Q.reshape(-1, 3), G.reshape(-1, 4), R
def nappe(nom, Q, F, W, bord, couleur, dedans, ourlet=.014, th=.004, c2='#cf9a45', mat='tissu'):
    Q, F, R = raffine(Q, F, 2, {'b': bord}); N = normales(Q, F); Q = Q + N * (.0020 * (1 - sst(R['b'], ourlet - .0012, ourlet + .0012)))[:, None]; N = normales(Q, F); n = len(Q); P, G = epaissit(Q, F, N, th); p = Piece(P, G, None, mat, posee=1); p.T = np.concatenate([coul(n, couleur), coul(n, dedans)]); p.filet = np.concatenate([ourlet - R['b'], np.full(n, -1.)]); p.c2 = c2; SCN[nom] = p; return p
# --- tunique croisee : une epaule et un pectoral nus
def biais(P):
    x, z = P[:, 0], P[:, 2]; return (1.385 + .95 * (x + .205) + .10 * cloche(x, .15, .10) - .018 * cloche(x, -.06, .09) - z) * .72
def col(P): return np.sqrt(P[:, 0] ** 2 + (P[:, 1] - .025) ** 2 + (np.maximum(P[:, 2] - 1.55, 0) * 0) ** 2) - .078
def douxmin(a, b, k): h = np.clip(.5 + .5 * (b - a) / k, 0, 1); return b * (1 - h) + a * h - k * h * (1 - h)
def f_tun(P): x, y, z = P.T; return np.minimum.reduce([douxmin(biais(P), 1.602 + .32 * (y - .02) - z, .075), z - 1.05, .350 - x, x + .30])
def plis_tun(P):
    r = 0
    for a, b, am, w in (((.17, 1.50), (-.10, 1.30), .0045, .016), ((.18, 1.46), (-.02, 1.24), .0040, .015), ((.17, 1.41), (.06, 1.20), .0035, .013), ((-.15, 1.33), (.02, 1.22), .0035, .012), ((-.12, 1.16), (-.11, 1.29), .0030, .012), ((-.05, 1.16), (-.06, 1.25), .0026, .011), ((.03, 1.16), (.035, 1.27), .0030, .012), ((.10, 1.16), (.115, 1.31), .0032, .012)): r = r + pli(P, a, b, am, w) + pli(P, (-a[0] * .9, a[1]) if a[1] < 1.2 else a, b, am, w, 1)
    x, z = P[:, 0], P[:, 2]; return r + .003 * np.sin((x - .20) * 95 + 14 * (z - 1.5)) * sst(x, .20, .25) * (1 - sst(x, .30, .34))
TU = coque('Tunique', f_tun, lambda P: .009 + .013 * sst(P[:, 0], .27, .36), JOUEUR, 45, .016, .0026, .004, .005, plis_tun, dedans=DEDANS)
_b = biais(TU.P); TU.bande = np.where(np.arange(len(_b)) < len(_b) // 2, np.minimum.reduce([_b - .027, .037 - _b, -.003 - TU.filet]), -1)                  # filet sombre parallele au biais
# --- ceinture d'etoffe : trois tours en biais
def f_cei(P): return np.minimum(P[:, 2] - (1.070 - .10 * P[:, 0]), (1.190 - .10 * P[:, 0]) - P[:, 2]) - 10 * (np.abs(P[:, 0]) > .25)
def tours(P): t = (P[:, 2] + .10 * P[:, 0] + .10 * P[:, 0] * np.sign(-P[:, 1]) * 0 - 1.070) / .040 + .22 * np.sin(P[:, 0] * 9 + P[:, 1] * 5); k = t - np.floor(t); return .0075 * k ** .7 * (1 - sst(k, .90, 1.0)) + .0008 * np.sin(k * 25)
coque('Ceinture', f_cei, lambda P: .026 + .015 * sst(P[:, 1], -.02, .05) * (1 - sst(P[:, 2], 1.075, 1.150)), LINGE, 60, 0, 0, .012, .012, tours, nl=60)
# --- pantalon : ample, rentre dans les bottes
def f_pan(P): return np.minimum(P[:, 2] - .345, 1.115 - P[:, 2]) - 10 * (np.abs(P[:, 0]) > .30)
v = f_pan(CO.P); CF = np.asarray(CO.F); m = v[CF].min(1) > 0; F = CF[m]; u = np.unique(F); mp = np.full(len(v), -1); mp[u] = np.arange(len(u)); F = mp[F]; P = CO.P[u]; N = normales(CO.P, CF)[u]; z = P[:, 2]; am = .010 + .024 * sst(z, .36, .47) * (1 - sst(z, .62, 1.0)) + .006 * sst(z, .6, .9)
N = N / 1; ent = (np.abs(P[:, 0]) < .035) & (z < .90); am = np.where(ent, .006, am); P2 = lisse(P + N * am[:, None], F.tolist(), 1 - (z < .37), 12, .5); PS = pose(P2, CO.W[u]); pin = np.where((z > 1.06) | (z < .372), 1., 0.); Q = simule('pantalon', PS, F, pin, None, 40, .3, 6, .15, .07, .006, False)
JAMBES = (Q, F); JAMBES_W = CO.W[u]                                                                   # le pan tombe sur le pantalon, sans s'accrocher aux mains
n_ = len(Q); Q, F2, R = raffine(Q, F, 2, {'z': z}); p = Piece(Q, F2, None, 'tissu', posee=1); p.T = coul(len(Q), INDIGO); SCN['Pantalon'] = p
# --- pan : une seule nappe fendue sur la cuisse gauche, ourlet en diagonale
M0 = MP[IX['pelvis']]; nu_, nv_ = 150, 34; ph = np.radians(np.linspace(48, 372, nu_)); s_ = np.linspace(0, 1, nu_); LG = np.interp(s_, [0, .06, .30, .55, .80, 1], [.40, .40, .33, .26, .27, .41])
zt = 1.105; ce = BP[(np.abs(BP[:, 2] - zt) < .012) & (np.abs(BP[:, 0]) < .25)]; cx, cy = 0, ce[:, 1].mean(); ra, rb = ce[:, 0].max() + .017, (ce[:, 1].max() - ce[:, 1].min()) / 2 + .018; cy = (ce[:, 1].max() + ce[:, 1].min()) / 2
t_ = np.linspace(0, 1, nv_); PP = []
for i, a in enumerate(ph):
    for t in t_: l = LG[i] * t; e = .52 * max(l - .035, 0) + .022 * sst(l, .035, .10) + .012 * np.sin(a * 13) * sst(l, .02, .20); PP.append((cx + math.sin(a) * (ra + e), cy - math.cos(a) * (rb + e * 1.05), zt - l * .90))
PP = np.array(PP); PP = (PP @ M0[:3, :3].T) + M0[:3, 3]; FF = np.array([(i * nv_ + j, i * nv_ + j + 1, (i + 1) * nv_ + j + 1, (i + 1) * nv_ + j) for i in range(nu_ - 1) for j in range(nv_ - 1)])
pin = np.tile((t_ < .04) * 1., nu_); Q = simule('pan', PP, FF, pin, JAMBES, 60, .3, 10, .8, 0, .020, False)
_l = np.repeat(LG, nv_) * np.tile(t_, nu_); _q = (Q - M0[:3, 3]) @ M0[:3, :3]; _r = _q[:, :2] - (cx, cy); _q[:, :2] -= _r / np.linalg.norm(_r, axis=1)[:, None] * (.022 * (1 - sst(_l, .040, .095)))[:, None]; Q = _q @ M0[:3, :3].T + M0[:3, 3]      # le haut du pan rentre sous la ceinture
Q0 = (Q, FF); lon = np.repeat(LG, nv_) * (1 - np.tile(t_, nu_)); arc = np.minimum(np.repeat(s_, nv_), 1 - np.repeat(s_, nv_)) * 1.35; nappe('Pan', Q, FF, None, np.minimum(lon, arc), JOUEUR, DEDANS, .016)
# --- bottes : tige et pied fondus d'un bloc
def bottes():
    hb = lambda P: .395 + .10 * np.clip(-P[:, 1] - .02, -.1, .08) - P[:, 2]
    v = hb(BP); m = v[BF].min(1) > -.004; F = BF[m]; u = np.unique(F); mp = np.full(len(v), -1); mp[u] = np.arange(len(u)); F = mp[F]; P, N = BP[u], BN[u]; z = P[:, 2]; Q = P + N * (.011 + .010 * sst(z, .30, .40) + .004 * cloche(z, .10, .05))[:, None]; Q, F = epaissit(Q, F, N, .05)
    o = objet('b', Q, F); m = o.modifiers.new('r', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = .0040; e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data; Q = np.zeros(len(e.vertices) * 3); e.vertices.foreach_get('co', Q); Q = Q.reshape(-1, 3); F = np.zeros(len(e.loops), np.int32); e.loops.foreach_get('vertex_index', F); F = F.reshape(-1, 4); bpy.data.objects.remove(o)
    x, y, z = Q.T; av = sst(-y, .02, .06) * (1 - sst(z, .06, .10)); Q = lisse(Q, F.tolist(), .25 + .75 * av, 60, .6); k = arbre(P); id_ = np.array([k.find(q)[1] for q in Q]); W = PO.W[u][id_]; W = lisse(W, F.tolist(), 1, 10); W /= W.sum(1)[:, None]
    N = normales(Q, F); x, y, z = Q.T; zs = BP[:, 2].min(); se = 1 - sst(z, zs + .020, zs + .0225); Q = Q + N * (.0045 * se)[:, None]; ln = .0032 * (cloche(z, .115 + .25 * (y + .03), .010) + cloche(z, .150 - .22 * (y + .03), .010)) + .0026 * cloche(z, .30 + .12 * (-y), .010); Q += N * ln[:, None]; Q[:, 2] = np.maximum(Q[:, 2], zs - .010); v = hb(Q)
    Q += N * (.003 * (1 - sst(v, .016, .0185)))[:, None]; p = Piece(Q, F, W, 'cuir'); T = coul(len(Q), CUIRC); p.T = T; p.bande = np.maximum(zs + .0215 - z, (ln - .0012) * 2); p.filet = .0165 - v; p.c2 = '#cf9a45'; SCN['Bottes'] = p
bottes()
# --- avant-bras : brassard a gauche, bandes a droite
def f_bra(P): x = P[:, 0]; return np.minimum(x - (.535 + .25 * np.clip(P[:, 2] - 1.499, -.05, .05)), .705 - x)
coque('Brassard', f_bra, .009, CUIRC, 30, .010, .0028, .005, .005, lambda P: .0030 * (cloche(P[:, 0], .600, .006) + cloche(P[:, 0], .645, .006)), 'cuir')
def f_ban(P): x = -P[:, 0]; return np.minimum(x - .520, .715 - x)
def helice(P): an = np.arctan2(P[:, 2] - 1.499, P[:, 1] - .05); t = (-P[:, 0] - .52) / .030 + an / (2 * np.pi); k = t - np.floor(t); return .0050 * k ** .8 * (1 - sst(k, .90, 1))
coque('Bandes', f_ban, .006, LINGE, 20, 0, 0, .004, .004, helice)
# --- peau cachee retiree
x, y, z = PO.P.T; cache = (f_tun(PO.P) > .020) * ('torsenu' not in args) | (z < 1.13) & (np.abs(x) < .30) | (f_bra(PO.P) > .02) | (f_ban(PO.P) > .02); k = ~cache[BF].all(1); F = BF[k]; u = np.unique(F); mp = np.full(len(x), -1); mp[u] = np.arange(len(u)); PO = Piece(PO.P[u], mp[F], PO.W[u], 'peau', T=PO.T[u], k=PO.k[u]); SCN['Peau'] = PO

# --- noeud et bouts de ceinture sur la hanche gauche, dans l'ouverture du pan
def sur_hanche(a, z, e): return np.array([cx + math.sin(D(a)) * (ra + e), cy - math.cos(D(a)) * (rb + e), z])
def pelvis(P): return np.asarray(P) @ M0[:3, :3].T + M0[:3, 3]
for i, (a0, larg, L, ec) in enumerate(((27, .060, .50, .0), (36, .054, .36, .012))):
    nu, nv = 9, 40; P = np.array([sur_hanche(a0 + (u - .5) * np.degrees(larg / ra) * (.55 + .45 * min(1, t * 5)) + (6 - 14 * i) * t, zt - .015 - L * t * .97, .020 + ec + .10 * t + .004 * math.cos(u * 9 + 2 * i) * min(1, t * 6)) for u in np.linspace(0, 1, nu) for t in np.linspace(0, 1, nv)]); P[:, 2] -= np.repeat(np.linspace(0, 1, nu), nv) * np.tile(np.linspace(0, 1, nv), nu) ** 6 * .045 * (1 - 2 * i)
    F = np.array([(u * nv + t, u * nv + t + 1, (u + 1) * nv + t + 1, (u + 1) * nv + t) for u in range(nu - 1) for t in range(nv - 1)]); pin = np.tile((np.linspace(0, 1, nv) < .05) * 1., nu); PQ, PF = SCN['Pan'].P, SCN['Pan'].F; QJ = (np.concatenate([JAMBES[0], Q0[0]]), np.concatenate([JAMBES[1], np.asarray(Q0[1]) + len(JAMBES[0])]))
    R_ = simule(f'bout{i}', pelvis(P), F, pin, QJ, 40, .3, 14, 1.2, 0, .008, False); BOUTS.append((R_, nu, nv, L)); b = np.tile(L * (1 - np.linspace(0, 1, nv)), nu); nappe(f'Bout{i}', R_, F, None, b, LINGE, '#a99878', .018, .004)
def boule(nom, c, r, rot, couleur, sillon=5):
    u, w = np.meshgrid(np.linspace(0, 2 * np.pi, 48, endpoint=False), np.linspace(.02, np.pi - .02, 28), indexing='ij'); S = np.stack([np.cos(u) * np.sin(w), np.sin(u) * np.sin(w), np.cos(w)], -1).reshape(-1, 3); k = 1 + .07 * np.abs(np.sin(sillon * S[:, 0] + 2 * S[:, 2])) ** .5 ; P = S * k[:, None] * np.array(r); a = D(rot[0]); Rz = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]]); b = D(rot[1]); Ry = np.array([[math.cos(b), 0, math.sin(b)], [0, 1, 0], [-math.sin(b), 0, math.cos(b)]]); P = P @ Ry.T @ Rz.T + c
    F = np.array([(i * 28 + j, i * 28 + j + 1, (i + 1) % 48 * 28 + j + 1, (i + 1) % 48 * 28 + j) for i in range(48) for j in range(27)]); p = Piece(pelvis(P), F, None, 'tissu', posee=1); p.T = coul(len(P), couleur); SCN[nom] = p
boule('Noeud', sur_hanche(31, zt + .012, .024), (.030, .020, .034), (31, 24), LINGE); boule('Noeud2', sur_hanche(31, zt + .012, .032), (.012, .018, .042), (31, -30), LINGE, 3)

# --- broche : un losange tranche en biais, comme le logo
def broche(x0, z0, r):
    q = TU.P[:len(TU.P) // 2]; av = q[:, 1] < 0; i = np.flatnonzero(av)[np.argmin((q[av][:, 0] - x0) ** 2 + (q[av][:, 2] - z0) ** 2)]; c = q[i]; N = normales(TU.P, TU.F)[i]; W = TU.W[i]; U = np.cross([0, 0, 1.], N); U /= np.linalg.norm(U); V_ = np.cross(N, U); PP, FF = [], []
    for s in (1, -1):
        g = .055; T3 = np.array([(-.62, -.10), (.62, .42), (0, 1.0)]) if s > 0 else np.array([(.62, .10), (-.62, -.42), (0, -1.0)]); T3 = T3 + (0, s * g); m = T3.mean(0)
        for a, b, ha, hb in ((1.0, 1.0, -.10, .16), (1.0, .66, .16, .34)):
            for k in range(3):
                e, f = T3[k], T3[(k + 1) % 3]; quad = [(m + (e - m) * a, ha), (m + (f - m) * a, ha), (m + (f - m) * b, hb), (m + (e - m) * b, hb)]; n = len(PP); PP += [c + (U * w[0] + V_ * w[1] + N * h) * r for w, h in quad]; FF.append((n, n + 1, n + 2, n + 3))
        w = [m + (e - m) * .66 for e in T3]; n = len(PP); PP += [c + (U * k[0] + V_ * k[1] + N * .34) * r for k in (w[0], w[1], w[2], (w[2] + w[0]) / 2)]; FF.append((n, n + 1, n + 2, n + 3))
    p = Piece(PP, np.array(FF), np.tile(W, (len(PP), 1)), 'metal', trait=0); p.T = coul(len(PP), '#e0ac50'); SCN['Broche'] = p
broche(.050, 1.512, .025)
if 'torsenu' in args: SCN.pop('Tunique'); SCN.pop('Broche')
