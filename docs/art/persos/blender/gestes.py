"""Gestes propres aux armes : poses cles (bassin, buste, pieds, arme) et bras places sur l'arme, exportes pour Unity, mesures.
blender -b --factory-startup heros-jeu.blend -P gestes.py -- - <dossier des images> lance,lourde,... [sans images : ajouter vite]
Repere : devant = -Y, main droite = -X. Chaque arme est posee dans le monde ; les deux mains la suivent."""
import bpy, os, sys
ICI = os.path.dirname(os.path.abspath(__file__)); VITE = 'vite' in sys.argv
t_ = open(os.path.join(ICI, 'mouvement.py'), encoding='utf8').read(); exec(t_[:t_.index('# ------------------------------------------------------------------ course')])
from mathutils.bvhtree import BVHTree
K_ = RIG.data.bones['UpperLeg.L'].head_local.z / .960; bpy.context.view_layer.update()
ARMES = {'lance': ['Lance'], 'lourde': ['EpeeLourde'], 'arc': ['Arc', 'Arc_Corde', 'Arc_Fleche'], 'arbalete': ['Arbalete', 'Arbalete_Corde', 'Arbalete_Carreau0', 'Arbalete_Carreau1', 'Arbalete_Carreau2'], 'disque': ['Disque']}
ARMES['dague'] = ['Dague']; ARMES['recharge'] = ARMES['arbalete']; ARMES['rattrape'] = ARMES['disque']
with bpy.data.libraries.load(os.path.join(ICI, '..', '..', 'armes', 'blender', 'armes.blend')) as (s_, d_): d_.objects = sorted({n for l in ARMES.values() for n in l})
OB = {o.name: o for o in d_.objects}
for o in OB.values(): sc.collection.objects.link(o); o.hide_render = True
VERS = Matrix.Rotation(-pi / 2, 4, 'X')                                         # +Z de l'arme -> +Y de l'os
def pen(a, b): return Matrix.Rotation(radians(b), 4, 'Y') @ Matrix.Rotation(radians(a), 4, 'X')
PEN = {'lance': pen(-30, 10), 'lourde': pen(-30, 10), 'dague': pen(0, 10), 'disque': Matrix(), 'arc': Matrix(), 'arbalete': Matrix()}; PEN['recharge'] = PEN['arbalete']; PEN['rattrape'] = PEN['disque']   # penche.txt : deja dans le modele
DM = {'disque': pen(10, -30)}; DM['rattrape'] = DM['disque']                      # applique par HeroWeapon
# prise de chaque main au repos : l'os Weapon.R, et son symetrique pour la gauche
RB = lambda n: RIG.data.bones[n].matrix_local; MIR = Matrix.Scale(-1, 4, (1, 0, 0)); g_ = MIR @ RB('Weapon.R') @ Matrix.Scale(-1, 4, (1, 0, 0))
PRISE = {'.R': RB('Hand.R').inverted() @ RB('Weapon.R'), '.L': RB('Hand.L').inverted() @ g_}
def repere(axe, avant): z = Vector(axe).normalized(); x = Vector(avant); x = (x - z * x.dot(z)).normalized(); return Matrix((x, z.cross(x), z)).transposed()
def bras(c, W, coude, prise=None):
    """W : os d'arme voulu dans le monde. Le poignet s'en deduit, puis le coude."""
    H = W @ PRISE[c].inverted(); membre('UpperArm' + c, 'LowerArm' + c, H.translation, coude); b = rep('Hand' + c); h = b.matrix.translation.copy()
    b.matrix = Matrix.Translation(h) @ H.to_3x3().to_4x4(); bpy.context.view_layer.update(); return (h - H.translation).length, degrees_(b, 'LowerArm' + c)
def degrees_(b, n): return math.degrees((b.tail - b.head).angle(rep(n).tail - rep(n).head))
def pchip(T, V):
    T = np.array(T, float); V = np.array(V, float); V = V.reshape(len(T), -1); h = np.diff(T)[:, None]; d = np.diff(V, axis=0) / h; m = np.zeros_like(V); m[0], m[-1] = d[0], d[-1]
    for i in range(1, len(T) - 1):
        w1, w2 = 2 * h[i] + h[i - 1], h[i] + 2 * h[i - 1]; ok = d[i - 1] * d[i] > 0; m[i][ok] = ((w1 + w2) / (w1 / np.where(ok, d[i - 1], 1) + w2 / np.where(ok, d[i], 1)))[ok]
    def f(x):
        x = min(max(x, T[0]), T[-1]); i = min(int(np.searchsorted(T, x, 'right')) - 1, len(T) - 2); H = h[i][0]; u = (x - T[i]) / H
        return (2 * u**3 - 3 * u * u + 1) * V[i] + (u**3 - 2 * u * u + u) * H * m[i] + (3 * u * u - 2 * u**3) * V[i + 1] + (u**3 - u * u) * H * m[i + 1]
    return f
# garde : memes valeurs que garde.py
BASE = dict(b=(0, .01, -.085), hz=24, hx=4, sx=6, cx=4, cz=-8, ty=0, tx=0, pg=(.190, -.215, 0), pd=(-.215, .190, 0), lg=14, ld=-42, cd=(-.6, 1, -.2), cg=(.9, .2, -.8), g=0, main=(.235, -.330, 1.270), dg=(-.45, -.75, .30), dr=(62, 85, 22), dl=(30, 45, 8))
def fini(cles):
    """Chaque cle ne dit que ce qui change ; le reste continue. -> liste de poses a 60 i/s"""
    L = []; av = dict(BASE)
    for t, k in cles: av = {**av, **k}; L.append((t, dict(av)))
    T = [t for t, _ in L]; F = {n: pchip(T, [k[n] for _, k in L]) for n in L[0][1] if n not in ('axe', 'avant')}
    Q = []
    for _, k in L:                                                              # l'arme tourne autour de son axe pour que le poignet droit plie le moins possible
        q0 = repere(k['axe'], k['avant']).to_quaternion(); poser({**k, 'q': q0, 'g': 0}); sh = rep('UpperArm.R').head.copy(); best = None
        for j in range(-18, 18):
            q = q0 @ Quaternion((0, 0, 1), pi * j / 18); H = os_arme(Vector(k['a']) * K_, q) @ PRISE['.R'].inverted(); w = H.translation; f = (w - e_(sh, w, k['cd'])).angle(H.to_3x3() @ Vector((0, 1, 0)))
            m = max(0, f - .6) * 1.0 + abs(j) * pi / 18 * TRANCHANT.get(ARME, .1) + (.25 * q.rotation_difference(Q[-1]).angle if Q else 0)
            if best is None or m < best[0]: best = (m, q)
        Q.append(best[1])
    for i in range(1, len(Q)):
        if Q[i].dot(Q[i - 1]) < 0: Q[i] = -Q[i]
    def rot(x): x = min(max(x, 0), T[-1]); i = min(int(np.searchsorted(T, x, 'right')) - 1, len(T) - 2); return Q[i].slerp(Q[i + 1], (x - T[i]) / (T[i + 1] - T[i]))
    P = []
    for i in range(int(round(T[-1] * 60)) + 1):
        x = i / 60; q = Quaternion((0, 0, 0, 0))
        for d, w in ((-.012, .25), (0, .5), (.012, .25)): r = rot(x + d); q = q + r * (w if r.dot(rot(x)) > 0 else -w)
        P.append({**{n: (lambda v: float(v[0]) if len(v) == 1 else tuple(map(float, v)))(f(x)) for n, f in F.items()}, 'q': q.normalized(), 't': x})
    return P
TRANCHANT = {'lourde': .45, 'arc': 9, 'arbalete': 9, 'recharge': 9, 'disque': 9, 'rattrape': 9}                                                      # combien le sens du tranchant compte face au poignet
def os_arme(p, q): return Matrix.Translation(p) @ q.to_matrix().to_4x4() @ PEN[ARME].inverted() @ DM.get(ARME, Matrix()).inverted() @ VERS.inverted()
def poser(k):
    for b in RIG.pose.bones: b.matrix_basis = Matrix()
    bpy.context.view_layer.update(); RIG.location.z = 0
    for n, axe, d in [('Hips', 'Z', k['hz']), ('Hips', 'X', k['hx']), ('Spine', 'X', k['sx']), ('Chest', 'X', k['cx']), ('Spine', 'Z', k['cz'] * .4), ('Chest', 'Z', k['cz'] * .6), ('Neck', 'X', -4), ('Neck', 'Z', -(k['hz'] + k['cz']) * .4 + k['ty'] * .4), ('Head', 'Z', -(k['hz'] + k['cz']) * .6 + k['ty'] * .6), ('Head', 'X', -(k['hx'] + k['sx'] + k['cx']) * .6 + k['tx'])]: tourne(n, axe, d)
    rep('Hips').matrix = Matrix.Translation(Vector(k['b']) * K_) @ rep('Hips').matrix; bpy.context.view_layer.update()
    for c, p, l, s, u in (('.L', k['pg'], k['lg'], -6, .35), ('.R', k['pd'], k['ld'], -44, -.65)): tourne('UpperLeg' + c, 'Z', s); membre('UpperLeg' + c, 'LowerLeg' + c, (p[0] * K_, p[1] * K_, CH_ + p[2]), (u, -1, 0)); pied(c, l)
    M = Matrix.Translation(Vector(k['a']) * K_) @ k['q'].to_matrix().to_4x4(); k['M'] = M; W = os_arme(M.translation, k['q'])
    k['ed'], k['fd'] = bras('.R', W, k['cd']); ferme('.R', *k['dr']); k['eg'] = k['fg'] = 0
    membre('UpperArm.L', 'LowerArm.L', Vector(k['main']) * K_, k['cg']); oriente('Hand.L', k['dg'])
    if k['g'] > 0:                                                              # main gauche : fermee sur l'arme au point voulu
        ax = k['q'] @ Vector(AXE_G); P0 = M @ Vector(PRISE_G(k)); lib = [rep(n).matrix_basis.copy() for n in ('UpperArm.L', 'LowerArm.L', 'Hand.L')]; best = None; e0 = rep('LowerArm.L').head
        sh = rep('UpperArm.L').head; vise = (P0 - sh).normalized(); av_ = k.get('roul')
        for j in range(36):                                                     # le poignet plie le moins possible
            r = Quaternion(ax, 2 * pi * j / 36) @ (vise - ax * vise.dot(ax)).normalized(); Wg = Matrix.Translation(P0) @ repere(ax, r).to_4x4() @ VERS.inverted(); Hh = Wg @ PRISE['.L'].inverted(); d = Hh.translation - sh
            m = (Hh.to_3x3() @ Vector((0, 1, 0))).angle((d.normalized() * 1.0 + (Hh.translation - e_(sh, Hh.translation, k['cg'])).normalized())) + max(0, d.length - L_B) * 20
            if best is None or m < best[0]: best = (m, Wg)
        k['eg'], k['fg'] = bras('.L', best[1], k['cg']); ferme('.L', *k['dl'])
        if k['g'] < 1:
            for n, m0 in zip(('UpperArm.L', 'LowerArm.L', 'Hand.L'), lib): b = rep(n); b.matrix_basis = Matrix.LocRotScale(None, m0.to_quaternion().slerp(b.matrix_basis.to_quaternion(), k['g']), None)
            bpy.context.view_layer.update()
    else: ferme('.L', *k['dl'])
L_B = (RIG.data.bones['UpperArm.L'].length + RIG.data.bones['LowerArm.L'].length) * .99
def e_(a, b, pole):
    l1, l2 = RIG.data.bones['UpperArm.L'].length, RIG.data.bones['LowerArm.L'].length; d = b - a; D = min(d.length, (l1 + l2) * .9995); d = d.normalized(); x = (l1 * l1 - l2 * l2 + D * D) / (2 * D); p = Vector(pole); p = (p - d * p.dot(d)).normalized(); return a + d * x + p * math.sqrt(max(0, l1 * l1 - x * x))
def zone(n): n = n.lower(); return 'tete' if 'head' in n or 'neck' in n else 'jambes' if any(k in n for k in ('leg', 'foot', 'toe')) else 'bras' if any(k in n for k in ('arm', 'hand', 'thumb', 'finger', 'weapon', 'shoulder')) else 'tissu' if n.startswith(('pan', 'bout')) else 'tronc'
NG = {g.index: g.name for g in CH.vertex_groups}; VZ = [zone(NG[max(v.groups, key=lambda g: g.weight).group]) if v.groups else 'tronc' for v in CH.data.vertices]; FZ = [i for i, p in enumerate(CH.data.polygons) if VZ[p.vertices[0]] in ('tete', 'jambes', 'tronc')]
def mesure(nom, P, objs, coup):
    """Le corps traverse par l'arme, l'arme sous le sol, les mains loin de l'arme, les poignets casses."""
    tr = {}; bas_ = {}; W = {o.name: ([v.co.copy() for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons]) for o in objs}
    for i, k in enumerate(P):
        sc.frame_set(i); m = arme(k); e = CH.evaluated_get(bpy.context.evaluated_depsgraph_get()); co = [CH.matrix_world @ v.co for v in e.data.vertices]; B = BVHTree.FromPolygons(co, [tuple(CH.data.polygons[j].vertices) for j in FZ])
        for v, f in W.values():
            w = [m @ x for x in v]
            for a, _ in B.overlap(BVHTree.FromPolygons(w, f)): tr.setdefault(VZ[CH.data.polygons[FZ[a]].vertices[0]], set()).add(i)
            z = min(x.z for x in w)
            if z < 0: bas_[i] = round(z, 2)
    print('VERIF', nom, len(P), 'images ; traverse', {z: sorted(v) for z, v in tr.items()} or 'rien', '; sous le sol', bas_ or 'jamais', '; main loin (cm) D', round(max(k['ed'] for k in P) * 100, 1), 'G', [(i, round(k['eg'] * 100, 1)) for i, k in enumerate(P) if k['eg'] > .015 and k['g'] > .9] or 'ok', '; poignets max D', max((round(k['fd']), i) for i, k in enumerate(P)), 'G', max((round(k['fg']), i) for i, k in enumerate(P)))
    print('VERIF', nom, 'tour du bassin (temps, degres Unity)', [(round(P[i]['t'], 3), round(-P[i]['hz'])) for i in sorted({0, *coup, len(P) - 1})])
def arme(k): return RIG.matrix_world @ rep('Weapon.R').matrix @ VERS @ DM.get(ARME, Matrix())
def planches(nom, P, objs, images):
    LA.hide_render = True; sc.render.resolution_x = sc.render.resolution_y = 420
    for o in OB.values(): o.hide_render = o not in objs
    for n, i in enumerate(images):
        sc.frame_set(i); m = arme(P[i])
        for o in objs: o.matrix_world = m
        if ARME == 'arc':
            tire = P[i]['tire']; OB['Arc_Fleche'].hide_render = tire < 0; OB['Arc_Fleche'].matrix_world = m @ Matrix.Translation((-max(0, tire), 0, 0)); co = OB['Arc_Corde'].data.vertices
            for v, q in zip(co, CORDE): v.co = q - Vector((max(0, tire), 0, 0)) if abs(q.z) < .1 else q
        rendu(f'{nom}_c{n}', 90, 5, (0, -.45, .95), 100); rendu(f'{nom}_f{n}', 0, 8, (0, -.1, 1.05), 100); rendu(f'{nom}_j{n}', 25, 50, (0, -.35, .8), 100)
GESTES = {}
# main gauche sur l'arme : sens de la prise, point tenu (repere de l'arme : +X devant, +Z le long de la poignee)
HAMPE = ((0, 0, 1), lambda k: (0, 0, k['s'])); SUITE = {'arc': ((0, 0, 1), lambda k: (-.225 - k['tire'], 0, -.02)), 'arbalete': ((1, 0, 0), lambda k: (k['s'], 0, .09)), 'recharge': ((1, 0, 0), lambda k: (k['s'], 0, .24))}
AXE_G, PRISE_G = (0, 0, 1), None; ARME = ''; CORDE = [v.co.copy() for v in OB['Arc_Corde'].data.vertices]
RET = dict(BASE, g=0)                                                            # retour a la garde
SERRE = dict(dl=(62, 85, 22))
# ---- lance : 0,15 armement, 0,10 estoc, 0,30 retour. La main gauche guide, la hampe coulisse dedans
GESTES['lance'] = ([
    (0, dict(SERRE, a=(-.28, -.16, 1.10), axe=(.20, -1, .10), avant=(0, .1, -1), s=.17, g=1, cz=-20, hz=14)),
    (.07, dict(a=(-.30, .12, 1.13), axe=(.19, -1, .03), s=.46, hz=-6, cz=-32, b=(0, .07, -.10), cd=(-.5, 1, .1))),
    (.105, dict(a=(-.30, .24, 1.15), axe=(.18, -1, .02), s=.58, hz=-12, cz=-34, b=(0, .09, -.11))),
    (.145, dict(a=(-.17, -.42, 1.20), axe=(.12, -1, -.01), s=.13, hz=26, cz=16, b=(.02, -.16, -.15), hx=9, sx=9, pg=(.170, -.50, .03), lg=6)),
    (.175, dict(a=(-.12, -.68, 1.21), axe=(.07, -1, -.01), s=-.13, hz=36, cz=26, b=(.03, -.24, -.18), hx=11, sx=10, pg=(.165, -.60, 0), lg=4)),
    (.27, dict(a=(-.12, -.69, 1.21), hz=37, cz=27)),
    (.38, dict(a=(-.22, -.40, 1.14), axe=(.12, -1, .04), s=.0, hz=26, cz=2, b=(.01, -.10, -.13), hx=6, sx=7, pg=(.180, -.40, .03), lg=10)),
    (.55, dict(RET, a=(-.33, -.24, 1.08), axe=(.10, -1, .10), s=.0, g=0, cz=-10, hz=22))], [0, 4, 6, 8, 9, 11, 16, 23, 30], (4, 6, 9, 11, 16, 23))
# ---- epee lourde : 0,30 armement, 0,15 coup, 0,45 retour. Deux mains, tout le buste tourne
GESTES['lourde'] = ([
    (0, dict(SERRE, a=(-.26, -.30, 1.12), axe=(-.25, -.45, .85), avant=(0, -1, -.4), s=-.19, g=1, cz=-14, hz=16)),
    (.12, dict(a=(-.28, -.22, 1.32), axe=(-.45, -.05, .9), avant=(-.5, -.8, 0), hz=-4, cz=-26, b=(-.02, .04, -.07))),
    (.19, dict(a=(-.34, -.10, 1.44), axe=(-.62, .60, .60), avant=(-.7, -.7, .1), hz=-22, cz=-40, b=(-.04, .10, -.11), cd=(-.7, .8, .1))),
    (.235, dict(a=(-.36, -.09, 1.43), axe=(-.75, .60, .45), hz=-24, cz=-42)),
    # les degats tombent au premier instant du coup, et l'arret sur image fige cette pose : la lame est deja devant
    (.27, dict(a=(-.38, -.42, 1.32), axe=(-.85, -.50, .15), avant=(.3, -1, 0), hz=-4, cz=-24, b=(-.01, .02, -.13), pg=(.19, -.33, .03))),
    (.30, dict(a=(-.14, -.67, 1.22), axe=(-.16, -1, -.02), avant=(1, -.2, 0), hz=14, cz=-6, b=(.02, -.06, -.17), hx=6, sx=7, pg=(.19, -.44, 0))),
    (.345, dict(a=(.08, -.68, 1.17), axe=(.50, -.86, -.06), avant=(.85, .5, 0), hz=30, cz=14, b=(.03, -.07, -.18))),
    (.41, dict(a=(.22, -.60, 1.14), axe=(.92, -.45, -.08), avant=(.4, .9, 0), hz=42, cz=32, b=(.04, -.07, -.19))),
    (.45, dict(a=(.25, -.56, 1.12), axe=(1, -.24, -.10), avant=(.1, 1, 0), hz=46, cz=36)),
    (.60, dict(a=(.25, -.52, 1.09), axe=(1, -.10, -.16), hz=48, cz=38, b=(.04, -.08, -.20))),
    # retour : la lame remonte a la verticale le long du corps, elle ne repasse pas devant
    (.72, dict(a=(.16, -.52, 1.10), axe=(.62, -.20, .75), avant=(.3, .9, 0), g=.0, hz=38, cz=20, b=(.02, -.05, -.14), hx=5, sx=7, pg=(.19, -.33, .03))),
    (.90, dict(RET, a=(-.24, -.36, 1.12), axe=(-.12, -.30, .95), avant=(0, -.9, -.4), g=0))], [0, 7, 11, 14, 16, 18, 20, 23, 27, 36, 43, 54], (11, 14, 16, 18, 21, 25, 27, 36, 43, 54))
# ---- dague : 0,05 armement, 0,0667 coup, 0,10 retour. Un coup de pointe sec, le bras libre en contrepoids
GESTES['dague'] = ([
    (0, dict(axe=(-.05, -1, .15), avant=(.2, -.2, -1), a=(-.36, -.10, 1.22), s=0, g=0, hz=2, cz=-26, b=(0, .04, -.10), main=(.24, -.36, 1.28), cd=(-.6, 1, -.2))),
    (.05, dict(axe=(.06, -1, .02), a=(-.12, -.66, 1.34), hz=32, cz=16, b=(.01, -.12, -.14), hx=8, sx=8, main=(.36, .02, 1.16), dg=(.1, -.5, -.8), pg=(.180, -.36, .02))),
    (.075, dict(a=(-.09, -.74, 1.35), hz=38, cz=22, b=(.02, -.16, -.15), main=(.38, .08, 1.14), pg=(.175, -.42, 0))),
    (.1167, dict(a=(-.10, -.71, 1.34), hz=37, cz=20)),
    (.2167, dict(RET, axe=(-.05, -1, .12), a=(-.32, -.32, 1.18), hz=26, cz=-4))], [0, 1, 2, 3, 4, 5, 7, 9, 11, 13], (2, 3, 5, 7, 13))
# ---- arc : 0,10 encoche, 0,70 tension (= la charge), 0,0667 lacher, 0,2833 retour. Tenu a droite, corde tiree a gauche
AR = dict(axe=(0, 0, 1), avant=(0, -1, 0))
GESTES['arc'] = ([
    (0, dict(SERRE, **AR, a=(-.18, -.50, 1.28), tire=0, s=0, g=1, hz=20, cz=-8, cg=(1, .5, -.2), b=(0, .0, -.08))),
    (.10, dict(a=(-.14, -.55, 1.38), tire=.02, hz=24, cz=-6, cg=(1, .7, .2), hx=2, sx=3, cx=1)),
    (.40, dict(a=(-.11, -.63, 1.41), tire=.19, hz=40, cz=10)),
    (.80, dict(a=(-.09, -.69, 1.42), tire=.36, hz=54, cz=24, cg=(1, 1, .3), b=(0, .03, -.09), hx=0, sx=1, cx=-1)),
    (.8167, dict(tire=.37)),
    (.8667, dict(a=(-.09, -.70, 1.41), g=0, main=(.32, .22, 1.42), dg=(.5, .5, .5), dl=(10, 15, 0), hz=56, cz=28, tire=-1)),
    (.95, dict(main=(.38, .20, 1.36), hz=54, cz=26)),
    (1.15, dict(RET, a=(-.22, -.56, 1.24), hz=30, cz=0, tire=-1))], [0, 6, 20, 34, 48, 52, 58, 69], (6, 48, 52, 69))
# ---- arbalete : 0,0833 epaule, 0,0667 tir et recul, 0,1167 retour
AB = dict(axe=(0, 0, 1), avant=(0, -1, 0))
GESTES['arbalete'] = ([
    (0, dict(SERRE, **AB, a=(-.19, -.30, 1.20), s=.17, g=1, hz=8, cz=-18, cd=(-1, .5, -.5), cg=(.6, .2, -1))),
    (.0833, dict(a=(-.15, -.34, 1.32), hz=4, cz=-22, hx=6, sx=8, b=(0, -.02, -.10), tx=4)),
    (.1167, dict(a=(-.15, -.25, 1.36), avant=(0, -1, .24), hz=-2, cz=-26, hx=1, sx=2, b=(0, .05, -.10))),
    (.15, dict(a=(-.15, -.27, 1.35), avant=(0, -1, .14))),
    (.2667, dict(a=(-.18, -.31, 1.25), avant=(0, -1, 0), hx=4, sx=6, hz=8, cz=-18, b=(0, .01, -.085), tx=0))], [0, 5, 7, 9, 12, 16], (5, 7, 16))
# ---- recharge : 1,25 s (= la recharge du jeu), haut du corps. Deux allers a la ceinture, puis la corde
AP = dict(main=(.23, -.10, 1.00), dg=(-.35, -.2, -.9), dl=(35, 45, 8), g=0)
GESTES['recharge'] = ([
    (0, dict(axe=(0, 0, 1), avant=(0, -1, 0), a=(-.19, -.30, 1.18), s=.14, g=1, dl=(62, 85, 22), cd=(-1, .5, -.5), cg=(.8, .3, -.8), hz=8, cz=-18)),
    (.16, dict(AP, axe=(-.25, -.35, 1), avant=(.45, -1, -.25), a=(-.17, -.31, 1.08), tx=12, ty=6)),
    (.40, dict(g=1, s=.20, dl=(45, 60, 10), tx=16)), (.48, dict(g=1, s=.16)),
    (.64, dict(AP)), (.86, dict(g=1, s=.20, dl=(45, 60, 10))), (.92, dict(g=1, s=.22)),
    (1.04, dict(g=1, s=.06, dl=(62, 85, 22), a=(-.17, -.36, 1.10), cz=-24, tx=10)),
    (1.25, dict(RET, axe=(0, 0, 1), avant=(0, -1, 0), a=(-.24, -.32, 1.15)))], [0, 10, 24, 29, 38, 52, 62, 75], (10, 62))
# ---- disque : 0,1167 arme a gauche, puis lache a plat et accompagne jusqu'a 0,45
LI = dict(main=(.34, .10, 1.12), dg=(.2, -.3, -.9))
GESTES['disque'] = ([
    (0, dict(LI, axe=(.5, .7, .2), avant=(.8, -.6, -.1), a=(-.02, -.40, 1.12), s=0, hz=34, cz=6, cd=(-.8, -.2, -.6))),
    (.075, dict(axe=(.15, 1, .05), avant=(1, -.15, .05), a=(.17, -.40, 1.18), hz=50, cz=34, b=(.02, .03, -.11))),
    (.1167, dict(axe=(.75, .65, .05), avant=(.65, -.75, .05), a=(.04, -.60, 1.24), hz=26, cz=8, b=(0, -.06, -.13), hx=7, sx=8)),
    (.15, dict(axe=(1, -.05, .05), avant=(-.05, -1, .05), a=(-.24, -.68, 1.29), hz=4, cz=-14, b=(0, -.10, -.14), dr=(62, 85, 22))),
    (.20, dict(axe=(.55, -.85, .05), avant=(-.85, -.55, .05), a=(-.56, -.42, 1.33), hz=-8, cz=-30, dr=(12, 18, 0), cd=(-.6, .6, -.6))),
    (.28, dict(a=(-.60, -.34, 1.32), hz=-10, cz=-32)),
    (.45, dict(RET, axe=(.2, -1, .2), avant=(-1, -.2, 0), a=(-.42, -.27, 1.12), dr=(40, 55, 10)))], [0, 4, 7, 9, 12, 17, 27], (4, 7, 9, 12, 27))
# ---- rattrapage : 0,15 main tendue, prise a 0,15, amorti jusqu'a 0,40
GESTES['rattrape'] = ([
    (0, dict(axe=(.4, -1, .3), avant=(-1, -.4, 0), a=(-.42, -.27, 1.12), dr=(30, 40, 8), s=0)),
    (.12, dict(axe=(1, -.25, .15), avant=(-.25, -1, .1), a=(-.30, -.64, 1.36), dr=(8, 12, 0), hz=8, cz=-14, b=(0, -.05, -.10), hx=6, sx=7)),
    (.15, dict(a=(-.31, -.62, 1.36), dr=(62, 85, 22))),
    (.23, dict(axe=(.55, -.85, .1), avant=(-.85, -.55, .1), a=(-.52, -.14, 1.26), hz=2, cz=-30, b=(-.02, .06, -.12), hx=2, sx=2)),
    (.40, dict(RET, axe=(.3, -1, .2), avant=(-1, -.3, 0), a=(-.42, -.26, 1.12), dr=(62, 85, 22)))], [0, 4, 8, 9, 12, 14, 18, 24], (7, 14, 24))
print('VERIF prise gauche dans la main', [round(x, 4) for x in PRISE['.L'].translation], 'droite', [round(x, 4) for x in PRISE['.R'].translation])
if __name__ == '__main__':
    for nom in QUOI:
        cles, images, coup = GESTES[nom]; ARME = nom; AXE_G, PRISE_G = SUITE.get(nom, HAMPE); objs = [OB[n] for n in ARMES[nom]]
        P = fini(cles); cuire(nom.capitalize(), P); mesure(nom, P, objs, coup)
        if not VITE: planches(nom, P, objs, images)
