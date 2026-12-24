"""Outils communs des mouvements du corps (v6) : meme squelette, memes poses cles que gestes.py, avec en plus le corps qui penche de cote,
la tete qui roule et le pied qui bascule. Execute par les autres scripts corps_*.py :
blender -b --factory-startup ../heros-jeu.blend -P corps_xxx.py -- <dossier des .glb> <dossier des images> [clips separes par des virgules | tout] [vite]"""
import os, sys, bpy
V6 = os.path.dirname(os.path.abspath(__file__)); __file__ = os.path.join(os.path.dirname(V6), 'gestes.py')
_g = open(__file__, encoding='utf8').read(); exec(_g[:_g.index('# ---- lance : ')])
OB['EpeeLegere'] = None
with bpy.data.libraries.load(os.path.join(ICI, '..', '..', 'armes', 'blender', 'epee-legere.blend')) as (s_, d_): _n = [n for n in s_.objects if 'ontour' not in n]; d_.objects = _n
OB['EpeeLegere'] = max((o for o in d_.objects if o and o.type == 'MESH'), key=lambda o: len(o.data.vertices)); sc.collection.objects.link(OB['EpeeLegere'])
ARME = 'legere'; PEN['legere'] = pen(0, 10); TRANCHANT['legere'] = .1; EPEE = [OB['EpeeLegere']]
BASE.update(hy=0, sy=0, ny=0, nx=0, fg=0, fd=0)                                  # roulis du bassin, du buste, de la tete ; bascule des pieds (pointe en bas)
_garde = open(os.path.join(ICI, 'garde.py'), encoding='utf8').read(); _d = dict(globals()); exec(_garde[_garde.index('K_ = '):_garde.index('sc.render.fps = 30')], _d); _d['garde'](0, 0, -.85); bpy.context.view_layer.update()
_W = rep('Weapon.R').matrix.copy(); _q = (_W @ VERS @ PEN[ARME]).to_quaternion()
G = dict(BASE, a=tuple(_W.translation / K_), axe=tuple(_q @ Vector((0, 0, 1))), avant=tuple(_q @ Vector((1, 0, 0))))   # la garde commune, arme en main
print('VERIF garde', [round(x, 2) for x in G['a']], 'axe', [round(x, 2) for x in G['axe']], 'devant', [round(x, 2) for x in G['avant']])
def bascule(c, deg):
    """Pointe du pied vers le bas, autour de la cheville."""
    if abs(deg) < .1: return
    b = rep('Foot' + c); bpy.context.view_layer.update(); h = b.matrix.translation.copy(); ax = (b.matrix.to_3x3() @ Vector((1, 0, 0))).normalized(); f = (b.tail - b.head)
    s = 1 if (Matrix.Rotation(.1, 3, ax) @ f).z < f.z else -1; b.matrix = Matrix.Translation(h) @ Matrix.Rotation(radians(deg) * s, 4, ax) @ Matrix.Translation(-h) @ b.matrix; bpy.context.view_layer.update()
def poser(k):
    for b in RIG.pose.bones: b.matrix_basis = Matrix()
    bpy.context.view_layer.update(); RIG.location.z = 0
    for n, axe, d in [('Hips', 'Z', k['hz']), ('Hips', 'X', k['hx']), ('Hips', 'Y', k['hy']), ('Spine', 'X', k['sx']), ('Chest', 'X', k['cx']), ('Spine', 'Y', k['sy'] * .45), ('Chest', 'Y', k['sy'] * .55), ('Spine', 'Z', k['cz'] * .4), ('Chest', 'Z', k['cz'] * .6), ('Neck', 'X', -4 + k['nx']),
                      ('Neck', 'Z', -(k['hz'] + k['cz']) * .4 + k['ty'] * .4), ('Head', 'Z', -(k['hz'] + k['cz']) * .6 + k['ty'] * .6), ('Head', 'Y', k['ny'] - (k['hy'] + k['sy']) * .5), ('Head', 'X', -(k['hx'] + k['sx'] + k['cx']) * .6 + k['tx'])]: tourne(n, axe, d)
    rep('Hips').matrix = Matrix.Translation(Vector(k['b']) * K_) @ rep('Hips').matrix; bpy.context.view_layer.update()
    for c, p, l, s, u, f in (('.L', k['pg'], k['lg'], -6, .35, k['fg']), ('.R', k['pd'], k['ld'], -44, -.65, k['fd'])):
        tourne('UpperLeg' + c, 'Z', s); membre('UpperLeg' + c, 'LowerLeg' + c, (p[0] * K_, p[1] * K_, CH_ + p[2]), (u, -1, 0) if k['hx'] < 50 else (u * .4, -.3, -1)); pied(c, l); bascule(c, f)
    M = Matrix.Translation(Vector(k['a']) * K_) @ k['q'].to_matrix().to_4x4(); k['M'] = M; k['ed'], k['fd_'] = bras('.R', os_arme(M.translation, k['q']), k['cd']); ferme('.R', *k['dr'])
    membre('UpperArm.L', 'LowerArm.L', Vector(k['main']) * K_, k['cg']); oriente('Hand.L', k['dg']); ferme('.L', *k['dl'])
def sol(P, marge=-.012):
    """Le corps se pose sur le sol, il ne s'y enfonce pas : remonte bassin, mains et pieds ensemble, sans a-coup."""
    H = []
    for i, k in enumerate(P): poser(k); bpy.context.view_layer.update(); H.append(max(0, marge - float(co_(CH.evaluated_get(bpy.context.evaluated_depsgraph_get()))[:, 2].min())))
    H = [max(H[max(0, i - 2):i + 3]) for i in range(len(H))]; H = [sum(H[max(0, i - 2):i + 3]) / len(H[max(0, i - 2):i + 3]) for i in range(len(H))]
    for k, h in zip(P, H):
        for n in ('b', 'a', 'main'): v = k[n]; k[n] = (v[0], v[1], v[2] + h / K_)
        for n in ('pg', 'pd'): v = k[n]; k[n] = (v[0], v[1], v[2] + h * (1 if k['hx'] > 50 else 0))
    print('VERIF sol : remontee max', round(max(H), 3), 'm')
def a_portee(P):
    """Une main ne peut pas etre plus loin que le bras : la cible revient vers l'epaule, sans a-coup."""
    for k in P:
        for _ in range(3):
            poser(k); e = k['ed']
            if e < .004: break
            d = (Vector(k['a']) * K_ - rep('UpperArm.R').head).normalized() * (e + .012 * min(1, e / .02)); k['a'] = tuple(Vector(k['a']) - d / K_)
def pellicule(nom, P, images, large=100):
    """Une image vue du jeu et une de profil par moment."""
    LA.hide_render = True; sc.render.resolution_x = sc.render.resolution_y = 300
    for o in OB.values(): o.hide_render = o not in EPEE
    for n, i in enumerate(images):
        i = min(i, len(P) - 1); sc.frame_set(i); m = arme(P[i])
        for o in EPEE: o.matrix_world = m
        rendu(f'{nom}_c{n:02d}', 90, 5, (0, -.1, .85), large); rendu(f'{nom}_j{n:02d}', 25, 50, (0, -.1, .75), large)
def a_coups(nom, P):
    """La plus forte acceleration d'un os, en degres par image au carre : un pic isole se voit comme un saut."""
    R = {}
    for i in range(len(P)):
        sc.frame_set(i)
        for b in RIG.pose.bones:
            if not b.name.startswith(('Pan', 'Bout', 'Thumb', 'Finger')): R.setdefault(b.name, []).append(b.matrix.to_quaternion())
    an = lambda a, b: min(x := a.rotation_difference(b).angle, 2 * pi - x) * 57.3
    pire = max((abs(an(q[i], q[i + 1]) - an(q[i - 1], q[i])), n, i) for n, q in R.items() for i in range(1, len(q) - 1))
    print('VERIF', nom, len(P), 'images ; pire a-coup', round(pire[0]), 'deg/image2', pire[1], 'image', pire[2], '; main droite loin de sa cible (cm)', round(max(k['ed'] for k in P) * 100, 1), '; poignet droit max', *max((round(k['fd_']), 'image', i) for i, k in enumerate(P)))
def lance(CLIPS):
    """CLIPS : nom -> (fichier, cles, images de la planche, au sol ?)"""
    for nom in (CLIPS if QUOI == ['tout'] else [q for q in QUOI if q in CLIPS]):
        cles, images, pose_au_sol = CLIPS[nom]; P = fini(cles); a_portee(P)
        if pose_au_sol: sol(P)
        cuire(nom, P); a_coups(nom, P)
        if not VITE: pellicule(nom, P, images)
