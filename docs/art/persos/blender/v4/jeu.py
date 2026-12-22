"""Version jeu : maillage leger, UV, texture cuite, squelette (memes noms d'os que l'ancien heros), poids, export FBX.
blender -b --factory-startup -P heros_v4.py -- <dossier des controles> tq cuire
Sorties : ../export/heros-homme.fbx, heros-homme-couleur.png (alpha = masque de la couleur du joueur : 1 tissu, 0,5 lisere), heros-jeu.blend."""
EXP = os.path.join(ICI, '..', '..', 'export'); TAILLE = 2048; log = lambda *a: print(f'[{time.time() - T0:5.1f}s]', *a, flush=True)
def co_(o): a = np.empty(len(o.data.vertices) * 3); o.data.vertices.foreach_get('co', a); return a.reshape(-1, 3)
def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
def applique(o):
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = bpy.data.meshes.new_from_object(e); o.modifiers.clear(); o.data = me; return o
def allege(o, n, groupe=None):
    m = o.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, n / tris(o)); m.use_collapse_triangulate = True
    if groupe: m.vertex_group = groupe; m.vertex_group_factor = 1000
    return applique(o)
for o in OB.values():                                                             # la sculpture sans contour ni lumiere, prete a cuire
    o.modifiers.clear()
    while len(o.data.materials) > 1: o.data.materials.pop()
# ------------------------------------------------------------------ squelette : os Quaternius regroupes, plus le tissu
VERS = {'root': 'Hips', 'pelvis': 'Hips', 'spine_01': 'Spine', 'spine_02': 'Spine', 'spine_03': 'Chest', 'neck_01': 'Neck', 'Head': 'Head'}
for c, C in (('_l', '.L'), ('_r', '.R')):
    VERS |= {a + c: b + C for a, b in (('clavicle', 'Shoulder'), ('upperarm', 'UpperArm'), ('lowerarm', 'LowerArm'), ('hand', 'Hand'), ('thigh', 'UpperLeg'), ('calf', 'LowerLeg'), ('foot', 'Foot'), ('ball', 'Toes'), ('ball_leaf', 'Toes'))}
    for f in ('index', 'middle', 'ring', 'pinky', 'thumb'):
        g = 'Thumb' if f == 'thumb' else 'Fingers'
        for i, k in ((1, 1), (2, 2), (3, 2)): VERS[f'{f}_0{i}{c}'] = f'{g}{k}{C}'
        VERS[f'{f}_04_leaf{c}'] = f'{g}2{C}'
def au(n, bout=0): return Vector(MP[IX[n]][:3, :3] @ OS[n][bout] + MP[IX[n]][:3, 3] - (0, 0, SOLZ))
arm = bpy.data.armatures.new('Squelette'); RIG = bpy.data.objects.new('HerosHomme', arm); sc.collection.objects.link(RIG); bpy.context.view_layer.objects.active = RIG; bpy.ops.object.mode_set(mode='EDIT')
def os_(n, a, b, par=None, haut=None, deform=True):
    e = arm.edit_bones.new(n); e.head = a; e.tail = b; e.use_deform = deform
    if par: e.parent = arm.edit_bones[par]
    if haut is not None: e.align_roll(Vector(haut))
S1 = (au('spine_01') + au('spine_02')) / 2
os_('Hips', au('pelvis'), S1); os_('Spine', S1, au('spine_03'), 'Hips'); os_('Chest', au('spine_03'), au('neck_01'), 'Spine'); os_('Neck', au('neck_01'), au('Head'), 'Chest'); os_('Head', au('Head'), au('Head') + Vector((0, 0, .24)), 'Neck')
for c, C in (('_l', '.L'), ('_r', '.R')):
    R = Matrix(MP[IX['hand' + c]][:3, :3].tolist()); T_ = R @ Vector((0, 0, 1)); F_ = R @ Vector((0, -1, 0))       # dos de la main, cote du pouce
    os_('Shoulder' + C, au('clavicle' + c), au('upperarm' + c), 'Chest'); os_('UpperArm' + C, au('upperarm' + c), au('lowerarm' + c), 'Shoulder' + C); os_('LowerArm' + C, au('lowerarm' + c), au('hand' + c), 'UpperArm' + C); os_('Hand' + C, au('hand' + c), au('middle_01' + c), 'LowerArm' + C)
    os_('Fingers1' + C, au('middle_01' + c), au('middle_02' + c), 'Hand' + C, T_); os_('Fingers2' + C, au('middle_02' + c), au('middle_03' + c, 1), 'Fingers1' + C, T_)
    os_('Thumb1' + C, au('thumb_01' + c), au('thumb_02' + c), 'Hand' + C, T_); os_('Thumb2' + C, au('thumb_02' + c), au('thumb_03' + c, 1), 'Thumb1' + C, T_)
    os_('UpperLeg' + C, au('thigh' + c), au('calf' + c), 'Hips'); os_('LowerLeg' + C, au('calf' + c), au('foot' + c), 'UpperLeg' + C); os_('Foot' + C, au('foot' + c), au('ball' + c), 'LowerLeg' + C); os_('Toes' + C, au('ball' + c), au('ball' + c, 1), 'Foot' + C)
    if C == '.R':                                                                 # attache de l'arme : paume droite, lame vers le pouce
        ax = (au('middle_01_r') - au('hand_r')).normalized(); w0 = au('hand_r') + ax * .092 - T_ * .036; os_('Weapon.R', w0, w0 + F_ * .12, 'Hand.R', T_, False)
t_ = np.linspace(0, 1, nv_); NC = 8; RAC = .040; Qp = (Q0[0] - (0, 0, SOLZ)).reshape(nu_, nv_, 3)
def sur_pan(s, l): i = int(round(s * (nu_ - 1))); return Vector([float(np.interp(l / LG[i], t_, Qp[i, :, k])) for k in range(3)])
for j in range(NC):                                                               # pan : 8 colonnes de 2 os
    s = j / (NC - 1); L_ = float(np.interp(s, s_, LG)); a, b, c = (sur_pan(s, x) for x in (RAC, (RAC + L_) / 2, L_)); os_(f'Pan{j}_1', a, b, 'Hips'); os_(f'Pan{j}_2', b, c, f'Pan{j}_1')
for i, (Q, nu, nv, L_) in enumerate(BOUTS):                                       # bouts de ceinture : 3 os
    q = Q.reshape(nu, nv, 3).mean(0) - (0, 0, SOLZ); k = [2, 14, 26, nv - 1]
    for j in range(3): os_(f'Bout{i}_{j + 1}', q[k[j]], q[k[j + 1]], f'Bout{i}_{j}' if j else 'Hips')
bpy.ops.object.mode_set(mode='OBJECT'); JOS = [b.name for b in arm.bones]; JX = {n: i for i, n in enumerate(JOS)}
RED = np.zeros((len(NOMS), len(JOS)))
for n in NOMS: RED[IX[n], JX[VERS[n]]] = 1
# ------------------------------------------------------------------ maillages legers
BAS = []                                                                          # (objet, sculptures a cuire dessus, echelle UV, nature)
def ajoute(o, hauts, ech=1.0, W=None, grille=None, envers=False, uvs=False): BAS.append(dict(o=o, h=hauts, e=ech, W=W, g=grille, env=envers, uv=uvs)); log(o.name, tris(o)); return o
def dehors(nom):
    """Points, normales et poids de la face visible d'une sculpture."""
    p, o = SCN[nom], OB[nom]; P = co_(o); N = normales(P, p.F)
    if nom == 'Peau':
        me = o.data; cn = np.zeros(len(me.loops) * 3); me.corner_normals.foreach_get('vector', cn); vi = np.zeros(len(me.loops), int); me.loops.foreach_get('vertex_index', vi); N = np.zeros_like(P); np.add.at(N, vi, cn.reshape(-1, 3)); N /= np.maximum(np.linalg.norm(N, axis=1), 1e-9)[:, None]
    double = nom in ('Tunique', 'Ceinture', 'Brassard', 'Bandes', 'Calotte', 'Pan', 'Bout0', 'Bout1'); n = len(P) // 2 if double else len(P); return P[:n], N[:n], (p.W[:n] if p.W is not None else None)
def colle(o, nom):
    b = BVHTree.FromPolygons(co_(OB[nom]).tolist(), [tuple(int(i) for i in f) for f in np.asarray(SCN[nom].F)]); a = co_(o)
    for i, p in enumerate(a):
        h = b.find_nearest(Vector(p), .02)
        if h[0]: a[i] = h[0]
    o.data.vertices.foreach_set('co', a.ravel()); return o
# peau : le maillage de base, dessous de la tenue et du crane retires, mains allegees
b = PCS['SuperHero_Male']; P = b.P; x, y, z = P.T; cache = (f_tun(P) > .022) | (z < 1.12) & (np.abs(x) < .30) | (f_bra(P) > .022) | (f_ban(P) > .022) | (ligne(P) > .022); dl = np.cumsum([0] + [len(f) for f in b.F]); garde = []
for i, f in enumerate(b.F):
    c = b.uv[dl[i]:dl[i + 1]].mean(0)
    if not cache[list(f)].all(): garde.append(i)
u = np.unique(np.concatenate([b.F[i] for i in garde])); mp = np.full(len(P), -1); mp[u] = np.arange(len(u)); Pp = pose(P[u], b.W[u]) - (0, 0, SOLZ)
pj = objet('Peau jeu', Pp, [tuple(mp[list(b.F[i])]) for i in garde]); uv = pj.data.uv_layers.new(name='UVMap'); uv.data.foreach_set('uv', np.concatenate([b.uv[dl[i]:dl[i + 1]] for i in garde]).astype(np.float32).ravel())
g = pj.vertex_groups.new(name='allege'); g.add(np.flatnonzero(np.abs(P[u][:, 0]) > .70).tolist(), 1, 'REPLACE'); g.add(np.flatnonzero(np.abs(P[u][:, 0]) <= .70).tolist(), .02, 'REPLACE'); t0 = tris(pj); allege(pj, 4300, 'allege'); log('peau avant', t0); pj.vertex_groups.clear(); colle(pj, 'Peau')
ajoute(pj, ['Peau', 'Bas0', 'Bas1'], 1.25, uvs=True)
b = PCS['Eyes']; F = [f for f in b.F if all(((b.P[i] - E_.C[0 if b.P[i][0] > 0 else 1]) * E_.K)[1] < -.15 * E_.R[0] for i in f)]; u = np.unique(np.concatenate(F)); mp = np.full(len(b.P), -1); mp[u] = np.arange(len(u)); ajoute(colle(allege(objet('Yeux jeu', pose(b.P[u], b.W[u]) - (0, 0, SOLZ), [tuple(mp[list(f)]) for f in F]), 200), 'Yeux'), ['Yeux'], 2.6)
b = PCS['Eyebrows']; ajoute(allege(objet('Sourcils jeu', pose(b.P, b.W) - (0, 0, SOLZ), b.F), 170), ['Sourcils'], 1.4)
def tube(nom, src, n, m, ir, ik, pointe, ech):
    a = co_(OB[src]).reshape(n, m, 3); A = a[ir][:, ik]; r, k = A.shape[:2]; V = A.reshape(-1, 3); F = [(i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j) for i in range(r - 1) for j in range(k)]
    if pointe: V = np.vstack([V, a[-1].mean(0)]); F += [((r - 1) * k + j, (r - 1) * k + (j + 1) % k, r * k) for j in range(k)]
    return ajoute(objet(nom, V, F), [src], ech, grille=k)
for n in [n for n in SCN if n.startswith('Cil')]: tube(n + ' jeu', n, 48, 10, [0, 8, 17, 26, 35, 43, 47], [0, 3, 7], False, 1.2)
t_ = np.linspace(0, 1, nv_)
for n in [n for n in SCN if n.startswith('Meche')]: tube(n + ' jeu', n, 44, 20, [0, 8, 17, 26, 35], [0, 5, 10, 15], True, .62)
def nappe_seule(src, garde):
    """Copie d'une partie des faces d'une sculpture, avec sa peinture : la cuisson ne voit plus la doublure ni l'autre cote."""
    Fs = np.asarray(SCN[src].F); Ps = co_(OB[src]); q = objet(src + ' cuisson', Ps, Fs[garde(Fs)]); q.hide_render = True
    for at in ('ao', 'arete', 'filet', 'bande', 'teinte', 'teinte2'):
        A = OB[src].data.attributes[at]; coul_ = A.data_type == 'FLOAT_COLOR'; cle = 'color' if coul_ else 'value'; v = np.zeros(len(Ps) * (4 if coul_ else 1), np.float32); A.data.foreach_get(cle, v); q.data.attributes.new(at, A.data_type, 'POINT').data.foreach_set(cle, v)
    return q
def coquille(nom, n, ech=1.0, garde=None):
    """Face visible et tranche d'une coque, puis reduction."""
    F = np.asarray(SCN[nom].F); m = len(co_(OB[nom])) // 2; k = (F < m).any(1) if nom not in ('Pantalon', 'Bottes', 'Noeud', 'Noeud2') else np.ones(len(F), bool); P = co_(OB[nom])
    if garde: k &= garde(P[F].mean(1))
    F = F[k]; u = np.unique(F); mp = np.full(len(P), -1); mp[u] = np.arange(len(u)); o = ajoute(allege(objet(nom + ' jeu', P[u], mp[F]), n), [nom], ech)
    if nom in ('Tunique', 'Ceinture', 'Brassard', 'Bandes'): BAS[-1]['cuit'] = nappe_seule(nom, lambda F: (F < m).any(1))
    return o
zc = Q0[0][:, 2].max() - SOLZ
coquille('Calotte', 420, .6); coquille('Tunique', 1500); coquille('Ceinture', 520); coquille('Pantalon', 1300, .85, lambda c: c[:, 2] < zc - .02); coquille('Bottes', 1150, .9); coquille('Brassard', 260); coquille('Bandes', 260); coquille('Noeud', 90); coquille('Noeud2', 44)
if 'Broche' in SCN: ajoute(objet('Broche jeu', co_(OB['Broche']), SCN['Broche'].F, False), ['Broche'], 1.4)
def drap(nom, src, G, iu, iv, W):
    """Nappe double face sur la grille de la simulation."""
    A = G[iu][:, iv]; r, k = A.shape[:2]; F = [(i * k + j, i * k + j + 1, (i + 1) * k + j + 1, (i + 1) * k + j) for i in range(r - 1) for j in range(k - 1)]; o = colle(objet(nom + ' jeu', A.reshape(-1, 3), F), src); ajoute(o, [src], 1.0, W, k)
    V = co_(o) - normales(co_(o), F) * .0045; ajoute(objet(nom + ' dos', V, [f[::-1] for f in F]), [src], .45, W, k, True)
    m = len(co_(OB[src])) // 2; BAS[-2]['cuit'] = nappe_seule(src, lambda F: (F < m).all(1)); BAS[-1]['cuit'] = nappe_seule(src, lambda F: (F >= m).all(1))
iu = np.round(np.linspace(0, nu_ - 1, 34)).astype(int); iv = np.array([1, 4, 9, 15, 21, 27, 31, 33]); W = np.zeros((len(iu) * len(iv), len(JOS))); r = 0
for i in iu:
    c = s_[i] * (NC - 1); j = min(int(c), NC - 2); fr = c - j
    for v in iv:
        q = (LG[i] * t_[v] - RAC) / (LG[i] - RAC); h = 1 - sst(q, -.02, .12); d = sst(q, .36, .64) * (1 - h); m = 1 - h - d; W[r, JX['Hips']] = h
        for J, w in ((j, 1 - fr), (j + 1, fr)): W[r, JX[f'Pan{J}_1']] += m * w; W[r, JX[f'Pan{J}_2']] += d * w
        r += 1
drap('Pan', 'Pan', Qp, iu, iv, W)
for i, (Q, nu, nv, L_) in enumerate(BOUTS):
    iu, iv = np.array([0, 4, 8]), np.array([1, 5, 10, 15, 20, 26, 32, nv - 1]); W = np.zeros((24, len(JOS)))
    for r in range(24):
        v = iv[r % 8]; a, b, c = sst(v, 1, 5), sst(v, 11, 17), sst(v, 23, 29); W[r, [JX[n] for n in ('Hips', f'Bout{i}_1', f'Bout{i}_2', f'Bout{i}_3')]] = (1 - a, a - a * b, a * b * (1 - c), a * b * c)
    drap(f'Bout{i}', f'Bout{i}', Q.reshape(nu, nv, 3) - (0, 0, SOLZ), iu, iv, W)
log('TOTAL triangles', sum(tris(x['o']) for x in BAS))
# ------------------------------------------------------------------ poids et normales, lus sur la sculpture
JW = np.maximum(voisins(np.asarray(JAMBES[1]).tolist(), len(JAMBES[0]))[1], 1); PW = lisse(JAMBES_W, np.asarray(JAMBES[1]).tolist(), 1, 6)
for x in BAS:
    o = x['o']; a = co_(o); P, N, W = dehors(x['h'][0]); k = arbre(P); pr = [k.find_n(q, 4) for q in a]; id_ = np.array([[i for _, i, _ in q] for q in pr]); ds = np.array([[1 / (d + 1e-4) for *_, d in q] for q in pr]); ds /= ds.sum(1)[:, None]
    Nn = (N[id_[:, :1]]).sum(1) * (-1 if x['env'] else 1)
    if o.name.startswith('Broche'): Nn = np.array([v.normal for v in o.data.vertices])
    if x['W'] is None:
        nom = x['h'][0]
        if W is not None: x['W'] = np.einsum('nk,nkb->nb', ds, W[id_]) @ RED
        elif nom == 'Pantalon': k = arbre(JAMBES[0] - (0, 0, SOLZ)); x['W'] = np.array([sum(PW[i] / (d + .002) for _, i, d in k.find_n(q, 5)) / sum(1 / (d + .002) for *_, d in k.find_n(q, 5)) for q in a]) @ RED
        else: x['W'] = np.zeros((len(a), len(JOS))); x['W'][:, JX['Hips']] = 1
    W = x['W'].copy(); W[W < np.sort(W, 1)[:, -4][:, None]] = 0; W[W < .01] = 0; W /= W.sum(1)[:, None]
    for j in np.flatnonzero(W.any(0)):
        g = o.vertex_groups.new(name=JOS[j])
        for i in np.flatnonzero(W[:, j]): g.add([int(i)], float(W[i, j]), 'REPLACE')
    o.data.attributes.new('nn', 'FLOAT_VECTOR', 'POINT').data.foreach_set('vector', Nn.astype(np.float32).ravel())
log('poids')
# ------------------------------------------------------------------ UV
def editer(obs, f):
    for q in bpy.data.objects: q.select_set(q in obs)
    bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); f(); bpy.ops.object.mode_set(mode='OBJECT')
def etiquettes(o, x):
    n = x['h'][0]; me = o.data; C = np.array([p.center for p in me.polygons]); Nf = np.array([p.normal for p in me.polygons]); y = C[:, 1]
    def axe(a, b): a, b = np.array(au(a)), np.array(au(b)); t = np.clip((C - a) @ (b - a) / ((b - a) @ (b - a)), 0, 1); return C - a - t[:, None] * (b - a)
    if n == 'Tunique': r = axe('upperarm_l', 'lowerarm_l'); bras = np.array([x['W'][list(p.vertices), JX['UpperArm.L']].mean() for p in me.polygons]) > .55; return np.where(bras, 2 + (r[:, 1] > 0), (y > au('spine_02').y + .02) * 1)
    if n == 'Ceinture': return (y > au('spine_01').y) * 1
    if n == 'Pantalon': g = C[:, 0] > 0; r = np.where(g, axe('thigh_l', 'calf_l')[:, 1], axe('thigh_r', 'calf_r')[:, 1]); r = np.where(C[:, 2] < .56, np.where(g, axe('calf_l', 'foot_l')[:, 1], axe('calf_r', 'foot_r')[:, 1]), r); return g * 2 + (r > 0)
    if n == 'Bottes':
        g = C[:, 0] > 0; pr = np.where(g[:, None], np.array(au('foot_l')) - au('ball_l'), np.array(au('foot_r')) - au('ball_r')); pr[:, 2] = 0; o0 = np.where(g[:, None], np.array(au('ball_l')), np.array(au('ball_r'))); cote = (C - o0)[:, 0] * pr[:, 1] - (C - o0)[:, 1] * pr[:, 0] > 0; r = np.where(g, axe('calf_l', 'foot_l')[:, 1], axe('calf_r', 'foot_r')[:, 1])
        return g * 10 + np.where((Nf[:, 2] < -.75) & (C[:, 2] < .05), 0, np.where(C[:, 2] < .125, 1 + cote, 3 + (r > 0)))
    if n in ('Brassard', 'Bandes'): c = 'l' if n == 'Brassard' else 'r'; return (axe('lowerarm_' + c, 'hand_' + c)[:, 1] > 0) * 1
    if n in ('Calotte', 'Yeux'): return np.zeros(len(C), int)
for x in BAS:
    o = x['o']; me = o.data
    if not x['uv']:
        me.uv_layers.new(name='UVMap')
        lab = etiquettes(o, x)
        if lab is not None:                                                       # patron de couture : coupe entre les panneaux, puis mise a plat
            ar = {}
            for p in me.polygons:
                for e in p.edge_keys: ar.setdefault(e, []).append(lab[p.index])
            me.edges.foreach_set('use_seam', [len(set(ar[e])) > 1 for e in me.edge_keys]); editer([o], lambda: bpy.ops.uv.unwrap(method='MINIMUM_STRETCH', iterations=60, margin=.004))
        elif x['g'] is None: editer([o], lambda: bpy.ops.uv.smart_project(angle_limit=D(66), island_margin=.004, scale_to_bounds=False))
        else:                                                                     # grille : une bande depliee d'un bloc
            k = x['g']; a = co_(o); ferme_ = 'dos' not in o.name and not o.name.startswith(('Pan', 'Bout')); U = me.uv_layers[0].data; n = len(a); r = n // k; A = a[:r * k].reshape(r, k, 3); lg = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(A.mean(1), axis=0), axis=1))]) if ferme_ else np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(A, axis=0), axis=2).mean(1))]); lk = np.concatenate([[0], np.cumsum(np.linalg.norm(np.roll(A, -1, 1) - A, axis=2).mean(0))])
            for p in me.polygons:
                ks = [v % k for v in p.vertices if v < r * k]; tour = ferme_ and 0 in ks and k - 1 in ks and k > 2
                for i, v in zip(p.loop_indices, p.vertices):
                    if v >= r * k: U[i].uv = (np.mean([lk[q + k if tour and q == 0 and q + k <= k else q] for q in ks]), lg[-1] + np.linalg.norm(a[v] - A[-1].mean(0)))
                    else: q = v % k; U[i].uv = (lk[k] if tour and q == 0 else lk[q], lg[v // k])
    if x['uv']: editer([o], lambda: bpy.ops.uv.average_islands_scale())
    U = me.uv_layers[0].data; uv = np.zeros(len(U) * 2); U.foreach_get('uv', uv); uv = uv.reshape(-1, 2); A3 = A2 = 0; tete_ = np.zeros(len(uv), bool); a = co_(o); vis = Vector(HT)
    for p in me.polygons:
        q = uv[list(p.loop_indices)]; A3 += p.area; A2 += abs(np.sum(q[:, 0] * np.roll(q[:, 1], -1) - np.roll(q[:, 0], -1) * q[:, 1])) / 2
    uv *= math.sqrt(A3 / max(A2, 1e-12)) * x['e']; U.foreach_set('uv', uv.astype(np.float32).ravel())
    if x['uv']:                                                                   # le visage prend plus de place
        import bmesh; bm = bmesh.new(); bm.from_mesh(me); lay = bm.loops.layers.uv.active; vu = set()
        for f0 in bm.faces:
            if f0 in vu: continue
            ile, pile = [], [f0]; vu.add(f0)
            while pile:
                f = pile.pop(); ile.append(f)
                for l in f.loops:
                    m = l.link_loop_radial_next
                    if m is not l and m.face not in vu and (m[lay].uv - l.link_loop_next[lay].uv).length < 1e-5 and (m.link_loop_next[lay].uv - l[lay].uv).length < 1e-5: vu.add(m.face); pile.append(m.face)
            c = sum((f.calc_center_median() for f in ile), Vector()) / len(ile)
            if c.z > vis.z - .12 and abs(c.x) < .03 and len(ile) > 200:
                for f in ile:
                    for l in f.loops: l[lay].uv *= 1.9
                log('visage : ile', len(ile))
        bm.to_mesh(me); bm.free()
ms_ = [x for x in BAS if x['o'].name.startswith('Meche')]                            # les meches ne font plus qu'une piece
for q in bpy.data.objects: q.select_set(q in [x['o'] for x in ms_])
bpy.context.view_layer.objects.active = ms_[0]['o']; bpy.ops.object.join(); ms_[0]['h'] = [x['h'][0] for x in ms_]; BAS = [x for x in BAS if x not in ms_[1:]]
editer([x['o'] for x in BAS], lambda: bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=.0035, shape_method='CONCAVE')); log('uv')
# ------------------------------------------------------------------ peinture : teintes, creux et aretes ; la lumiere vient du jeu
def peint(nom, noir, equipe=False, creux=.62, demi=.52, clair=1):
    m, nt, N, L = noeuds(nom); ma, pal, mix, att = outils(nt); T = mix(pal(att('filet'), -.00025, .00025), att('teinte', False), att('teinte2', False)); T = mix(ma('MULTIPLY', pal(att('bande'), -.00025, .00025), .62), T, mix(1.0, T, lin('#3a3a52'), 'MULTIPLY')); AO, AR = att('ao'), att('arete')
    c = mix(ma('MULTIPLY', ma('SUBTRACT', 1, pal(AO, .04, demi)), creux), T, mix(1.0, T, lin(noir), 'MULTIPLY')); c = mix(ma('MULTIPLY', pal(AR, .56, .82), .30), c, mix(1.0, c, (1.45, 1.38, 1.25, 1), 'MULTIPLY')); c = mix(ma('MULTIPLY', ma('SUBTRACT', 1, pal(AR, .16, .46)), .50), c, mix(1.0, c, lin('#8780b4' if not equipe else '#8c8ca0'), 'MULTIPLY'))
    e = N('ShaderNodeEmission'); e.inputs[1].default_value = clair; L(c, e.inputs[0]); o = N('ShaderNodeOutputMaterial'); L(e.outputs[0], o.inputs[0]); return m
def masque():
    m, nt, N, L = noeuds('Masque'); ma, pal, mix, att = outils(nt); e = N('ShaderNodeEmission'); L(mix(pal(att('filet'), -.00025, .00025), (1, 1, 1, 1), (.5, .5, .5, 1)), e.inputs[0]); o = N('ShaderNodeOutputMaterial'); L(e.outputs[0], o.inputs[0]); return m
PM = dict(peau=peint('P peau', '#8a5562'), poil=peint('P poil', '#605070'), cheveu=peint('P cheveu', '#5a4c70', creux=.40, demi=.40, clair=1.5), tissu=peint('P tissu', '#5b5078'), cuir=peint('P cuir', '#584860'), metal=peint('P metal', '#5a4050'), oeil=MAT['oeil']); PE = peint('P equipe', '#5c5870', True); MQ = masque(); EQUIPE = ('Tunique', 'Pan')
def habille(eq):
    for n, o in OB.items(): o.data.materials.clear(); o.data.materials.append(eq if n in EQUIPE else PM[SCN[n].mat])
    for x in BAS:
        if 'cuit' in x: x['cuit'].data.materials.clear(); x['cuit'].data.materials.append(eq if x['h'][0] in EQUIPE else PM['tissu'])
habille(PE)
MJ = bpy.data.materials.new('Heros'); MJ.use_nodes = True; tx = MJ.node_tree.nodes.new('ShaderNodeTexImage'); MJ.node_tree.nodes.active = tx
sc.render.engine = 'CYCLES'; sc.cycles.samples = 4; sc.render.bake.target = 'IMAGE_TEXTURES'; sc.render.bake.use_selected_to_active = True; sc.render.bake.margin = 0; sc.render.bake.use_clear = False
for q in bpy.data.objects:
    if q.type == 'MESH': q.hide_render = True
def cuit(quoi, espace):
    img = bpy.data.images.new('c', TAILLE, TAILLE, alpha=True); img.colorspace_settings.name = espace; tx.image = img; T = np.zeros((TAILLE, TAILLE, 4), np.float32)
    # chaque piece ne voit que sa propre sculpture
    for x in quoi:
        o = x['o']; img.pixels.foreach_set(np.zeros(TAILLE * TAILLE * 4, np.float32)); img.update(); hs = [x['cuit']] if 'cuit' in x else [OB[n] for n in x['h']]
        for q in bpy.data.objects: q.select_set(q is o or q in hs)
        for q in [o] + hs: q.hide_render = False
        bpy.context.view_layer.objects.active = o; petit = o.name.startswith(('Cil', 'Meche')); sc.render.bake.cage_extrusion = .015 if x['g'] and 'cuit' in x else .0022 if petit else .012; sc.render.bake.max_ray_distance = .040 if x['g'] and 'cuit' in x else .0065 if petit else .030; bpy.ops.object.bake(type='EMIT')
        for q in [o] + hs: q.hide_render = True
        a = np.empty(TAILLE * TAILLE * 4, np.float32); img.pixels.foreach_get(a); a = a.reshape(TAILLE, TAILLE, 4); ok = a[..., :3].sum(2) > 1e-4; T[ok] = np.concatenate([a[..., :3], np.ones((TAILLE, TAILLE, 1), np.float32)], 2)[ok]
    return T
for x in BAS:
    o = x['o']; o.data.materials.clear(); o.data.materials.append(MJ); o.data.polygons.foreach_set('material_index', [0] * len(o.data.polygons)); o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons))
COUL = cuit(BAS, 'sRGB'); log('couleur cuite')
habille(MQ)
MA_ = cuit([x for x in BAS if x['h'][0] in EQUIPE], 'Non-Color'); log('masque cuit')
def etale(T):
    for _ in range(24):
        v = T[..., 3] == 0; s = np.zeros_like(T)
        if not v.any(): break
        for d, ax in ((1, 0), (-1, 0), (1, 1), (-1, 1)): s += np.roll(T, d, ax)
        k = v & (s[..., 3] > 0); T[k] = s[k] / s[k][:, 3:4]
    return T
plein = COUL[..., 3] > 0; MA_[plein & (MA_[..., 3] == 0)] = (0, 0, 0, 1); COUL, MA_ = etale(COUL), etale(MA_); COUL[..., 3] = MA_[..., 0]; log('UV remplies', round(float(plein.mean()), 3))
for nom, f in (('heros-homme-couleur', 1),):
    q = COUL.reshape(TAILLE // f, f, TAILLE // f, f, 4).mean((1, 3)); im = bpy.data.images.new(nom, TAILLE // f, TAILLE // f, alpha=True); im.alpha_mode = 'CHANNEL_PACKED'; im.pixels.foreach_set(q.ravel()); im.filepath_raw = os.path.join(EXP, nom + '.png'); im.file_format = 'PNG'; im.save(); tx.image = im
MJ.node_tree.links.new(tx.outputs[0], next(n for n in MJ.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'])
# ------------------------------------------------------------------ un seul maillage, export
for q in bpy.data.objects: q.select_set(q in [x['o'] for x in BAS])
bpy.context.view_layer.objects.active = pj; bpy.ops.object.join(); H = pj; H.name = H.data.name = 'Heros'; H.hide_render = False; H.modifiers.new('t', 'TRIANGULATE'); applique(H); H.data.name = 'Heros'
# deux emplacements : 0 = traits du visage (sans contour dans le jeu), 1 = tout le reste
MV = MJ.copy(); MV.name = 'Heros visage'; H.data.materials.clear(); H.data.materials.append(MV); H.data.materials.append(MJ); a = co_(H); hd = H.vertex_groups['Head'].index; wt = np.array([sum(g.weight for g in v.groups if g.group == hd) for v in H.data.vertices]); k = ORI(a + (0, 0, SOLZ)); trait_ = (wt > .5) & (np.abs(k[:, 0]) < .060) & (k[:, 2] > 1.603) & (k[:, 2] < 1.752) & (k[:, 1] < -.040)
H.data.polygons.foreach_set('material_index', [0 if trait_[list(p.vertices)].all() else 1 for p in H.data.polygons])
nn = np.zeros(len(H.data.vertices) * 3); H.data.attributes['nn'].data.foreach_get('vector', nn); H.data.normals_split_custom_set_from_vertices(nn.reshape(-1, 3).tolist()); H.data.attributes.remove(H.data.attributes['nn'])
H.modifiers.new('Squelette', 'ARMATURE').object = RIG; H.parent = RIG; a = co_(H); nb = [len(v.groups) for v in H.data.vertices]
log('JEU triangles', tris(H), 'points', len(a), 'os', len(JOS), 'os max par point', max(nb), 'sans poids', nb.count(0), 'hauteur', round(a[:, 2].max() - a[:, 2].min(), 3), 'materiaux', len(H.data.materials))
for q in list(bpy.data.objects):
    if q not in (H, RIG): bpy.data.objects.remove(q)
for q in (H, RIG): q.select_set(True)
bpy.context.view_layer.objects.active = RIG
bpy.ops.export_scene.fbx(filepath=os.path.join(EXP, 'heros-homme.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, use_armature_deform_only=False, mesh_smooth_type='OFF', bake_anim=False, path_mode='STRIP', use_tspace=False)
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, '..', 'heros-jeu.blend'), compress=True); log('export fait')
