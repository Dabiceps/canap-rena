"""Outils communs aux clips a distance (arc, arbalete, disque) : squelette calcule sans bpy, poses par canaux independants, export.
Repere : devant = -Y, sa gauche = +X, sa droite = -X, haut = +Z. Unites : metres, degres, secondes.
Difference avec gestes.py : bassin, buste et tete ont chacun leur orientation absolue et leurs propres cles (ils peuvent se
suivre avec un temps de retard), les clavicules bougent, les pieds pivotent sur la plante, la torsion se repartit dans l'avant-bras."""
import bpy, math, os
import numpy as np
from math import radians, degrees, sin, cos, pi
from mathutils import Matrix, Quaternion, Vector
ICI = os.path.dirname(os.path.abspath(__file__)); RACINE = os.path.normpath(os.path.join(ICI, *['..'] * 5))
JEU = os.path.join(RACINE, 'game', 'Assets', '_Project', 'Art', 'Models', 'Characters', 'HerosHomme')
sc = bpy.context.scene; RIG = bpy.data.objects['HerosHomme']; CH = bpy.data.objects['Heros']
RO = {b.name: b.matrix_local.copy() for b in RIG.data.bones}; PARENT = {b.name: b.parent.name if b.parent else None for b in RIG.data.bones}
LOC = {n: (RO[p].inverted() @ RO[n] if p else RO[n]) for n, p in PARENT.items()}; ORDRE = list(PARENT)                    # parents d'abord
TETE = {n: RO[n].translation.copy() for n in RO}; LONG = {b.name: b.length for b in RIG.data.bones}
rx, ry, rz = (lambda d: Matrix.Rotation(radians(d), 3, 'X')), (lambda d: Matrix.Rotation(radians(d), 3, 'Y')), (lambda d: Matrix.Rotation(radians(d), 3, 'Z'))
R3 = {n: m.to_3x3() for n, m in RO.items()}
VERS = Matrix.Rotation(-pi / 2, 4, 'X')                                         # +Z de l'arme -> +Y de l'os Weapon.R
def pen(a, b): return Matrix.Rotation(radians(b), 4, 'Y') @ Matrix.Rotation(radians(a), 4, 'X')
TENUE = {'arbalete': Matrix(), 'arc': pen(-30, 30), 'disque': pen(10, -30)}      # inclinaisons deja dans HeroWeapon.cs : l'arme suit l'os
MIR = Matrix.Scale(-1, 4, (1, 0, 0))
PRISE = {'.R': RO['Hand.R'].inverted() @ RO['Weapon.R'], '.L': RO['Hand.L'].inverted() @ (MIR @ RO['Weapon.R'] @ MIR)}
def base(x, z):
    """Repere d'axe x exact, z au plus pres."""
    x = Vector(x).normalized(); z = Vector(z); z = (z - x * z.dot(x)).normalized(); return Matrix((x, z.cross(x), z)).transposed()
def basez(z, x):
    z = Vector(z).normalized(); x = Vector(x); x = (x - z * x.dot(z)).normalized(); return Matrix((x, z.cross(x), z)).transposed()
def mat(r, p): m = r.to_4x4(); m.translation = p; return m
# paume : cote ou l'arme tient dans la main
def _paume(c):
    v = PRISE[c].translation.copy(); v.y = 0; return v.normalized()
PAUME = {c: _paume(c) for c in ('.L', '.R')}
def main_libre(c, pos, doigts, paume):
    """Main orientee par la direction des doigts et celle de la paume."""
    d = Vector(doigts).normalized(); p = Vector(paume); p = (p - d * p.dot(d)).normalized(); q = PAUME[c]; e = Vector((0, 1, 0))
    A = Matrix((e, q, e.cross(q))).transposed(); B = Matrix((d, p, d.cross(p))).transposed(); return mat(B @ A.inverted(), Vector(pos))
# ---------------------------------------------------------------- pose
def charniere(n1, n2, fin):
    a, b = TETE[n2] - TETE[n1], fin - TETE[n2]; return a.cross(b).normalized()
CHARN = {}
for c in ('.L', '.R'): CHARN['UpperArm' + c] = charniere('UpperArm' + c, 'LowerArm' + c, TETE['Hand' + c]); CHARN['UpperLeg' + c] = charniere('UpperLeg' + c, 'LowerLeg' + c, TETE['Foot' + c])
def tourne_vers(n, d, normale, norm_repos, dose):
    """Rotation absolue de l'os n : son axe va sur d, et la charniere du coude ou du genou s'aligne (dose 0-1) sur la normale du pli."""
    a = (RO[n].to_3x3() @ Vector((0, 1, 0))).normalized(); d = d.normalized(); q = a.rotation_difference(d); u = q @ norm_repos; u = (u - d * u.dot(d)).normalized(); v = (normale - d * normale.dot(d)).normalized()
    t = math.atan2(d.dot(u.cross(v)), u.dot(v)); return (Quaternion(d, t * dose) @ q).to_matrix() @ R3[n]
def membre(W, n1, n2, n3, cible, pole, dose=.8):
    a = W[n1].translation; l1, l2 = (TETE[n2] - TETE[n1]).length, (TETE[n3] - TETE[n2]).length; d = Vector(cible) - a; plein = d.length / (l1 + l2); D = min(d.length, (l1 + l2) * .998); d.normalize()
    x = (l1 * l1 - l2 * l2 + D * D) / (2 * D); p = Vector(pole); p = (p - d * p.dot(d)).normalized(); k = a + d * x + p * math.sqrt(max(0, l1 * l1 - x * x)); bout = a + d * D
    nm = (k - a).cross(bout - k); nm = nm.normalized() if nm.length > 1e-5 else d.cross(p)
    W[n1] = mat(tourne_vers(n1, k - a, nm, CHARN[n1], dose), a)
    q0 = W[n1].to_3x3() @ LOC[n2].to_3x3(); y = q0 @ Vector((0, 1, 0)); W[n2] = mat(y.rotation_difference((bout - k).normalized()).to_matrix() @ q0, k); W[n3 + '_vise'] = bout; return plein
def bras(W, c, H, pole):
    r = membre(W, 'UpperArm' + c, 'LowerArm' + c, 'Hand' + c, H.translation, pole); av = W['LowerArm' + c]; y = (av.to_3x3() @ Vector((0, 1, 0))).normalized()
    rel = (av.to_3x3() @ LOC['Hand' + c].to_3x3()).inverted() @ H.to_3x3(); q = rel.to_quaternion(); ax = (LOC['Hand' + c].to_3x3().inverted() @ Vector((0, 1, 0))).normalized()   # torsion main / avant-bras
    t = 2 * math.atan2(Vector((q.x, q.y, q.z)).dot(ax), q.w); t = (t + pi) % (2 * pi) - pi
    W['LowerArm' + c] = mat(Quaternion(y, t * .55).to_matrix() @ av.to_3x3(), av.translation); W['Hand' + c] = mat(H.to_3x3(), W['Hand' + c + '_vise']); d = H.to_3x3() @ Vector((0, 1, 0))
    return r, degrees(d.angle(y)), degrees(t)
PLANTE = {c: TETE['Toes' + c].copy() for c in ('.L', '.R')}
def jambe(W, c, p, ouvre=.12):
    x, y, lacet, talon, leve = p; Z = rz(lacet); F = Z @ rx(max(talon, 0)); b = Vector((x, y, PLANTE[c].z + leve)); ch = b + F @ (TETE['Foot' + c] - PLANTE[c]); s = 1 if c == '.L' else -1
    r = membre(W, 'UpperLeg' + c, 'LowerLeg' + c, 'Foot' + c, ch, Z @ Vector((ouvre * s, -1, 0)), .8); W['Foot' + c] = mat(F @ R3['Foot' + c], W['Foot' + c + '_vise']); W['Toes' + c] = mat(Z @ R3['Toes' + c], W['Foot' + c] @ LOC['Toes' + c].translation); return r
def suit(W, n): W[n] = W[PARENT[n]] @ LOC[n]
def doigts(W, c, d1, d2, p):
    for n, d in (('Fingers1', d1), ('Fingers2', d2), ('Thumb1', p), ('Thumb2', p)): suit(W, n + c); W[n + c] = W[n + c] @ Matrix.Rotation(radians(-d), 4, 'X')
REPOS = dict(b=(0, 0, -.06), h=(0, 0, 0), c=(0, 0, 0), t=(0, 0, 0), el=(0, 0), er=(0, 0), pg=(.18, -.25, 6, 0, 0), pd=(-.18, .15, -30, 0, 0), cd=(-.6, .6, -.6), cg=(.6, .6, -.6), g=0, lp=(0, 0, 0), la=(0, 0, 1), lr=0,
    ml=(.3, -.2, 1.1), ld=(0, -.6, -.8), lpn=(-1, 0, 0), dr=(62, 85, 22), dl=(30, 45, 8), tire=0, a=(-.3, -.3, 1.1), av=(0, -1, 0), ht=(0, 0, 1))
def pose(k, arme, jambes=None):
    """k : canaux ; h, c, t = (lacet, penche en avant, penche vers sa gauche) absolus du bassin, du buste, de la tete. jambes : bassin et jambes imposes (course)."""
    W = {}; O = lambda v: rz(v[0]) @ rx(v[1]) @ ry(v[2]); inf = {}
    if jambes:                                                                   # pieds de la course au bit pres ; si hc = (lacet, penche, cote) s'ajoute au bassin, les jambes sont recalculees jusqu'aux memes pieds
        W.update({n: m.copy() for n, m in jambes.items()})
        if 'hc' in k:
            W['Hips'] = mat(O(k['hc']) @ W['Hips'].to_3x3(), W['Hips'].translation + Vector(k.get('bc', (0, 0, 0))))
            for c in ('.L', '.R'):
                a, g_, f_ = (jambes[n + c].translation for n in ('UpperLeg', 'LowerLeg', 'Foot')); suit(W, 'UpperLeg' + c); inf['jambe' + c] = membre(W, 'UpperLeg' + c, 'LowerLeg' + c, 'Foot' + c, f_, g_ - (a + f_) / 2, .8); W['Foot' + c], W['Toes' + c] = jambes['Foot' + c].copy(), jambes['Toes' + c].copy()
    else: W['Hips'] = mat(O(k['h']) @ R3['Hips'], TETE['Hips'] + Vector(k['b']))
    h, b, t = (O(k[x]).to_quaternion() for x in 'hct')
    if jambes: h = (W['Hips'].to_3x3() @ R3['Hips'].inverted()).to_quaternion()
    for n, q in (('Spine', h.slerp(b, .45)), ('Chest', b), ('Neck', b.slerp(t, .45)), ('Head', t)): W[n] = mat(q.to_matrix() @ R3[n], (W[PARENT[n]] @ LOC[n]).translation)
    for c, e, s in (('.L', k['el'], 1), ('.R', k['er'], -1)):                     # clavicules : (monte, avance)
        n = 'Shoulder' + c; W[n] = mat(b.to_matrix() @ rz(-s * e[1]) @ ry(-s * e[0]) @ R3[n], (W['Chest'] @ LOC[n]).translation); suit(W, 'UpperArm' + c)
    if not jambes:
        for c, p in (('.L', 'pg'), ('.R', 'pd')): suit(W, 'UpperLeg' + c); inf['jambe' + c] = jambe(W, c, k[p])
    M = mat(k['q'].to_matrix(), Vector(k['a'])); W['arme'] = M; Hr = M @ TENUE[arme].inverted() @ VERS.inverted() @ PRISE['.R'].inverted(); inf['bras.R'], inf['poignet.R'], inf['vrille.R'] = bras(W, '.R', Hr, k['cd']); doigts(W, '.R', *k['dr']); suit(W, 'Weapon.R')
    L = main_libre('.L', k['ml'], k['ld'], k['lpn']); g = k['g']
    if g > 0:
        P = M @ Vector(k['lp']); z = (k['q'] @ Vector(k['la'])).normalized(); x0 = k['q'] @ (Vector((1, 0, 0)) if abs(k['la'][0]) < .7 else Vector((0, 0, 1))); F = Quaternion(z, radians(k['lr'])).to_matrix() @ basez(z, x0)
        T = mat(F, P) @ VERS.inverted() @ PRISE['.L'].inverted(); L = T if g >= 1 else Matrix.LocRotScale(L.translation.lerp(T.translation, g), L.to_quaternion().slerp(T.to_quaternion(), g), None)
    inf['bras.L'], inf['poignet.L'], inf['vrille.L'] = bras(W, '.L', L, k['cg']); doigts(W, '.L', *k['dl'])
    # ecart entre la main et le point qu'elle doit tenir
    inf['ecart.R'] = (W['Hand.R'].translation - Hr.translation).length * 100; inf['ecart.L'] = (W['Hand.L'].translation - L.translation).length * 100
    for n in ORDRE:
        if n not in W: suit(W, n)
    return W, inf
def euler_zxy(r):
    """(lacet, penche, cote) tels que r = rz rx ry."""
    x = math.asin(max(-1, min(1, r[2][1]))); return degrees(math.atan2(-r[0][1], r[1][1])), degrees(x), degrees(math.atan2(-r[2][0], r[2][2]))
def incl(lacet, cible, droite=0):
    """Inclinaison donnee dans le monde : vers la cible (+) ou en arriere (-), vers sa droite (+) ; rend (lacet, penche, cote) pour les canaux h et c."""
    v = Vector((-math.tan(radians(droite)), -math.tan(radians(cible)), 1)).normalized(); e = euler_zxy(Vector((0, 0, 1)).rotation_difference(v).to_matrix() @ rz(lacet)); return e[0] + 360 * round((lacet - e[0]) / 360), e[1], e[2]
def depuis_epaule(P, arme, cles):
    """ar et mr : prise de l'arme et main gauche donnees depuis l'epaule (direction x, y, z puis distance) ; elles suivent donc le buste quand il bascule."""
    f = canaux([(t, {n: v for n, v in k.items() if n not in ('ar', 'mr', 'av', 'ht', 'plat', 'ecart', 'pouce')}) for t, k in cles], {n: v for n, v in P.items() if n not in ('av', 'ht')} | {'av': (0, -1, 0), 'ht': (0, 0, 1)}); R = []
    for t, k in cles:
        k = dict(k); W = pose(f(t), arme)[0] if 'ar' in k or 'mr' in k else None
        for n, a, c in (('ar', 'a', '.R'), ('mr', 'ml', '.L')):
            if n in k: *d, l = k.pop(n); k[a] = tuple(W['UpperArm' + c].translation + Vector(d).normalized() * l)
        R.append((t, k))
    return R
# ---------------------------------------------------------------- cles
def pchip(T, V):
    T = np.array(T, float); V = np.array(V, float).reshape(len(T), -1)
    if len(T) == 1: return lambda x: V[0]
    h = np.diff(T)[:, None]; d = np.diff(V, axis=0) / h; m = np.zeros_like(V)                                                                                                 # depart et arrivee sans vitesse
    for i in range(1, len(T) - 1):
        w1, w2 = 2 * h[i] + h[i - 1], h[i] + 2 * h[i - 1]; ok = d[i - 1] * d[i] > 0; m[i][ok] = ((w1 + w2) / (w1 / np.where(ok, d[i - 1], 1) + w2 / np.where(ok, d[i], 1)))[ok]
    def f(x):
        x = min(max(x, T[0]), T[-1]); i = min(int(np.searchsorted(T, x, 'right')) - 1, len(T) - 2); H = h[i][0]; u = (x - T[i]) / H
        return (2 * u**3 - 3 * u * u + 1) * V[i] + (u**3 - 2 * u * u + u) * H * m[i] + (3 * u * u - 2 * u**3) * V[i + 1] + (u**3 - u * u) * H * m[i + 1]
    return f
def canaux(cles, depart):
    """cles : [(temps, {canal: valeur})]. Un canal absent d'une cle n'a pas de cle la : chaque partie du corps a son propre rythme."""
    K = {n: [] for n in depart}; K['q'] = []; av = dict(depart)
    for t, k in cles:
        if t == 0: k = {**depart, **k}
        av.update(k)
        for n, v in k.items():
            if n not in ('av', 'ht'): K[n].append((t, v))
        if 'av' in k or 'ht' in k:
            q = base(av['av'], av['ht']).to_quaternion(); q = -q if K['q'] and q.dot(Quaternion(K['q'][-1][1])) < 0 else q; K['q'].append((t, tuple(q)))
    F = {n: pchip(*zip(*l)) for n, l in K.items() if l}
    def lit(x):
        k = {n: (lambda v: float(v[0]) if len(v) == 1 else tuple(map(float, v)))(f(x)) for n, f in F.items()}; k['q'] = Quaternion(k['q']).normalized(); return k
    return lit
# ---------------------------------------------------------------- cuisson
def nom_clip(n): return '-'.join(x.capitalize() for x in n.split('-'))
def cuire(nom, L, fps=60):
    sc.render.fps = fps; RIG.animation_data_clear(); ac = bpy.data.actions.new(nom_clip(nom)); RIG.animation_data_create().action = ac; av = {}
    for b in RIG.pose.bones: b.rotation_mode = 'QUATERNION'
    for i, W in enumerate(L):
        for n in ORDRE:
            p = PARENT[n]; m = LOC[n].inverted() @ ((W[p].inverted() @ W[n]) if p else W[n]); b = RIG.pose.bones[n]; q = m.to_quaternion(); q = -q if n in av and q.dot(av[n]) < 0 else q; av[n] = q; b.rotation_quaternion = q; b.keyframe_insert('rotation_quaternion', frame=i)
            if n == 'Hips': b.location = m.translation; b.keyframe_insert('location', frame=i)
    sc.frame_start, sc.frame_end = 0, len(L) - 1
    for o in bpy.data.objects: o.select_set(o in (RIG, CH))
    bpy.context.view_layer.objects.active = RIG
    bpy.ops.export_scene.fbx(filepath=os.path.join(JEU, f'heros-homme-{nom}.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False, bake_anim_simplify_factor=0)
def bilan(nom, I):
    m = lambda c: (round(max(i[c] for i in I), 2), max(range(len(I)), key=lambda j: I[j][c]))
    print('POSE', nom, len(I), 'images ; extension', {c: m(c) for c in I[0] if c.startswith(('jambe', 'bras'))}, '; poignets', m('poignet.R'), m('poignet.L'), '; vrille', [round(max(abs(i['vrille' + c]) for i in I)) for c in ('.R', '.L')], '; ecart cm', m('ecart.R'), m('ecart.L'))
