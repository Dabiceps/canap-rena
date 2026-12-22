"""Corps : base anatomique CC0 (Quaternius), remodelee en repos, puis posee par ses propres os.
Repere : le perso regarde -Y, sa gauche est +X, metres."""
import bpy, os, math
import numpy as np
from mathutils import Matrix, Vector
ICI = BASE4; D = math.radians
def sst(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def cloche(x, c, l): return np.exp(-((x - c) / l) ** 2)
def voisins(F, n):
    e = np.unique(np.sort(np.concatenate([np.stack([np.array([f[i] for f in F]), np.array([f[(i + 1) % len(f)] for f in F])], 1) for F in ([f for f in F if len(f) == 4], [f for f in F if len(f) == 3]) if F for i in range(len(F[0]))]), 1), axis=0); return e, np.maximum(np.bincount(e.ravel(), minlength=n), 1)[:, None]
def lisse(P, F, w, k, a=.5):
    P = P.copy(); e, d = voisins(F, len(P)); w = np.broadcast_to(np.asarray(w, float).reshape(-1, 1), (len(P), 1))
    for _ in range(k): S = np.zeros_like(P); np.add.at(S, e[:, 0], P[e[:, 1]]); np.add.at(S, e[:, 1], P[e[:, 0]]); P += a * w * (S / d - P)
    return P
class Piece:
    """Un maillage en pose de repos : points, faces, poids d'os."""
    def __init__(s, P, F, W, mat='peau', **k): s.P, s.F, s.W, s.mat = np.asarray(P, float), F, W, mat; s.__dict__.update(k)
def charge():
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=os.path.join(ICI, '..', '..', 'base-corps', 'base-homme-quaternius.fbx'))
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); arm.rotation_euler = (0, 0, 0); bpy.context.view_layer.update(); MA = arm.matrix_world
    noms = [b.name for b in arm.data.bones]; ix = {n: i for i, n in enumerate(noms)}; os_ = {b.name: (np.array(MA @ b.head_local), np.array(MA @ b.tail_local), b.parent.name if b.parent else None) for b in arm.data.bones}; R = {}
    for o in [o for o in bpy.data.objects if o.type == 'MESH']:
        me = o.data; M = o.matrix_world; P = np.array([M @ v.co for v in me.vertices]); W = np.zeros((len(P), len(noms))); g = {v.index: ix.get(v.name) for v in o.vertex_groups}
        for v in me.vertices:
            for e in v.groups:
                if g[e.group] is not None: W[v.index, g[e.group]] += e.weight
        W /= np.maximum(W.sum(1), 1e-9)[:, None]; uv = np.zeros(len(me.loops) * 2); me.uv_layers[0].data.foreach_get('uv', uv)
        R[o.name] = Piece(P, [tuple(p.vertices) for p in me.polygons], W, uv=uv.reshape(-1, 2))
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    return R, noms, os_
PCS, NOMS, OS = charge(); IX = {n: i for i, n in enumerate(NOMS)}
def remodele(P):
    """Stylisation du corps, appliquee pareil a la peau, aux yeux, aux sourcils et aux os."""
    P = P.copy(); X, Y, Z = P.T; s = np.sign(X); A = np.abs(X)
    # avant-bras et bras : moins de bosses, poignet moins fin
    for x0, l, ky in ((.530, .062, REG['avantbras']), (.36, .07, REG['bras']), (.69, .05, REG['poignet'])):
        k = 1 + (ky - 1) * cloche(A, x0, l) * (A > .24); Y += (Y - .068) * (k - 1); Z += (Z - 1.456) * (k - 1)
    # epaules : un peu plus larges
    X += s * REG['epaules'] * sst(A, .10, .24) * sst(Z, 1.22, 1.42)
    # trapezes : la pente descend, le cou se degage
    Z -= REG['trap'] * cloche(A, .115, .050) * sst(Z, 1.49, 1.55) * (1 - sst(Z, 1.60, 1.66))
    # taille et bassin
    X *= 1 + (REG['taille'] - 1) * cloche(Z, 1.13, .10) * (A < .24); X *= 1 + (REG['bassin'] - 1) * cloche(Z, .93, .11) * (A < .24)
    # pectoraux : un vrai volume, bord bas net
    Y -= REG['pecs'] * cloche(A, .085, .062) * np.where(Z > 1.375, cloche(Z, 1.375, .075), cloche(Z, 1.375, .040)) * (Y < 0)
    # jambes plus longues sous le bassin
    Z += (REG['jambes'] - 1) * np.minimum(Z - .95, 0) + (REG['jambes'] - 1) * .95
    # mains
    m = sst(A, .70, .76) * (REG['mains'] - 1); X += s * (A - .72) * m; Y += (Y - .065) * m; Z += (Z - 1.456 - (REG['jambes'] - 1) * .95) * m
    # tete
    zc = 1.585 + (REG['jambes'] - 1) * .95; t = sst(Z, zc - .035, zc + .055) * (A < .2) * (REG['tete'] - 1); X += X * t; Y += (Y - .0) * t; Z += (Z - zc) * t
    return np.stack([X, Y, Z], 1)
def visage(P):
    """Visage stylise, sur les cotes d'origine : yeux agrandis, nez plus court, menton et machoire plus presents."""
    P = P.copy(); X, Y, Z = P.T; s = np.sign(X); A = np.abs(X); av = (Y < -.015) & (Z > 1.55) & (A < .09)
    r = np.sqrt((A - .0338) ** 2 + (Z - 1.698) ** 2); g = (1 - sst(r, .017, .034)) * av; X += s * (A - .0325) * g * (FAC['oeil_x'] - 1); Z += (Z - 1.6975) * g * (FAC['oeil_z'] - 1)
    n = cloche(A, 0, .016) * cloche(Z, 1.661, .017) * av; Y += FAC['nez'] * n; Z += .004 * n; X *= 1 - .10 * cloche(A, .012, .012) * cloche(Z, 1.658, .013) * av
    Y -= FAC['menton'] * cloche(A, 0, .034) * cloche(Z, 1.590, .020) * av; Z -= .002 * cloche(A, 0, .03) * cloche(Z, 1.585, .015) * av
    X *= 1 + FAC['machoire'] * cloche(Z, 1.612, .022) * cloche(A, .052, .022) * (Y < .03)
    Y -= .0035 * cloche(A, .046, .016) * cloche(Z, 1.672, .012) * av                                        # pommette
    return np.stack([X, Y, Z], 1)
FAC = dict(oeil_x=1.17, oeil_z=1.20, nez=.007, menton=.009, machoire=.045)
REG = dict(pecs=.010, avantbras=.78, bras=.95, poignet=1.06, epaules=.012, trap=.016, taille=.97, bassin=.98, jambes=1.045, mains=1.07, tete=1.13)
_s = PCS['Eyebrows']; _z = _s.P[:, 2]; _s.P[:, 2] = 1.7245 + (_z - 1.7245) * .92 - .0022; _a = np.abs(_s.P[:, 0]); _s.P[:, 2] -= .0032 * (1 - sst(_a, .008, .034)); _s.P[:, 2] += .0018 * cloche(_a, .046, .012)
for p in PCS.values(): p.P = remodele(visage(p.P))
_b = PCS['SuperHero_Male']; _A = np.abs(_b.P[:, 0]); _b.P = lisse(_b.P, _b.F, cloche(_A, .475 + .012, .055), 14)                      # coude : bosses adoucies
OS = {n: (*remodele(np.stack([a, b])), q) for n, (a, b, q) in OS.items()}
POSE = {  # rotations en degres (x, y, z), axes du monde au repos, dans l'ordre des os
    'pelvis': (0, 3.5, 8), 'spine_01': (2, -3, -3), 'spine_02': (1, -3.5, -5), 'spine_03': (-2, -1.5, -5), 'neck_01': (3, 1, 6), 'Head': (0, 2, 9),
    'clavicle_l': (0, 9, 3), 'upperarm_l': (18, 64, 6), 'lowerarm_l': (-10, 0, -26), 'hand_l': (-6, 4, -4),
    'clavicle_r': (0, -10, 2), 'upperarm_r': (18, -64, 2), 'lowerarm_r': (-14, 0, 34), 'hand_r': (-8, -4, 4),
    'thigh_r': (-1, 2.5, -8), 'calf_r': (4, 0, 0), 'foot_r': (-3, -5, 0), 'thigh_l': (-13, -13, 26), 'calf_l': (17, 0, 0), 'foot_l': (-4, 10, 0)}
for c, a, b in (('l', 1, .26), ('r', -1, 1.0)):
    for j, f in enumerate(('index', 'middle', 'ring', 'pinky')):
        for k, q in enumerate((52, 78, 48)): POSE[f'{f}_0{k + 1}_{c}'] = (0, a * q * (b + (.05 * j if b < 1 else 0)), 0)
    POSE[f'thumb_01_{c}'] = (0, a * 14 * b, a * 46 * b); POSE[f'thumb_02_{c}'] = (0, 0, a * 66 * b); POSE[f'thumb_03_{c}'] = (0, 0, a * 58 * b)
if 'cuire' in args:                                                               # version jeu : pose neutre, celle du squelette
    POSE = {k: tuple(a * .12 for a in v) if any(f in k for f in ('index', 'middle', 'ring', 'pinky', 'thumb')) else (0, 0, 0) for k, v in POSE.items()}
    POSE.update(upperarm_l=(0, 48, 0), upperarm_r=(0, -48, 0), lowerarm_l=(0, 0, -10), lowerarm_r=(0, 0, 10), thigh_l=(-2, -6, 6), thigh_r=(-2, 6, -6), foot_l=(0, 6, 0), foot_r=(0, -6, 0))
    for c in 'lr': POSE['pinky_01_' + c] = POSE['ring_01_' + c] = POSE['middle_01_' + c] = POSE['index_01_' + c]
def mats(pose=None):
    pose = POSE if pose is None else pose; M = {}
    for n in NOMS:
        h, _, q = OS[n]; r = pose.get(n, (0, 0, 0)); L = Matrix.Translation(h) @ (Matrix.Rotation(D(r[2]), 4, 'Z') @ Matrix.Rotation(D(r[1]), 4, 'Y') @ Matrix.Rotation(D(r[0]), 4, 'X')) @ Matrix.Translation(-Vector(h)); M[n] = (M[q] @ L) if q else L
    return np.array([np.array(M[n]) for n in NOMS])
MP = mats()
def pose(P, W, M=None):
    M = MP if M is None else M; T = np.einsum('nb,bij->nij', W, M); return np.einsum('nij,nj->ni', T[:, :3, :3], P) + T[:, :3, 3]
SOLZ = pose(PCS['SuperHero_Male'].P, PCS['SuperHero_Male'].W)[:, 2].min()
def objet(nom, P, F, lisse=True):
    me = bpy.data.meshes.new(nom); me.from_pydata(np.asarray(P).tolist(), [], [tuple(int(i) for i in f) for f in F]); me.update(); o = bpy.data.objects.new(nom, me); bpy.context.scene.collection.objects.link(o)
    if lisse: me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
    return o

def dense(p, niv):
    """Subdivise une piece en gardant ses poids."""
    o = objet('tmp', p.P, p.F); g = [o.vertex_groups.new(name=n) for n in NOMS]; W = np.round(p.W, 4)
    for b in range(len(NOMS)):
        for v in np.unique(W[:, b]):
            if v > 0: g[b].add(np.flatnonzero(W[:, b] == v).tolist(), float(v), 'REPLACE')
    m = o.modifiers.new('s', 'SUBSURF'); m.levels = niv; e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = e.to_mesh(); n = len(me.vertices); P = np.zeros(n * 3); me.vertices.foreach_get('co', P); F = np.zeros(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', F); W = np.zeros((n, len(NOMS)))
    for v in me.vertices:
        for q in v.groups: W[v.index, q.group] = q.weight
    e.to_mesh_clear(); bpy.data.objects.remove(o); W /= np.maximum(W.sum(1), 1e-9)[:, None]; return Piece(P.reshape(-1, 3), F.reshape(-1, 4), W, p.mat)
def lin(h): h = h.lstrip('#'); return tuple(((c / 12.92) if c <= .04045 else ((c + .055) / 1.055) ** 2.4) for c in (int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))) + (1,)
def normales(P, F):
    F = np.asarray(F); n = np.cross(P[F[:, 2]] - P[F[:, 0]], P[F[:, 3]] - P[F[:, 1]]); N = np.zeros_like(P)
    for i in range(4): np.add.at(N, F[:, i], n)
    return N / np.maximum(np.linalg.norm(N, axis=1), 1e-12)[:, None]
SCN = {}                                                                          # nom -> Piece prete a rendre (repos, ou posee si p.posee)
