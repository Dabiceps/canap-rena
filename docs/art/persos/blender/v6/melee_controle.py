"""Relit les FBX livres : mesures, puis images cote / jeu / face pour les planches et la video.
blender -b --factory-startup -P v6/melee_controle.py -- <arme> <dossier des fbx> <dossier des images> [garde] [course] [coup] [vite] [video] [silhouette] [avant] [centre] [grand]
avant : mesure et rend les anciens clips (garde et course communes) avec la meme arme.
suite=dague-ouvre,dague-a,dague-b : ces clips bout a bout (raccords, voyage du corps, une image sur deux ; mesure : les controles de chaque clip en plus) ; tour=course-legere:0+14,frappe:4 : ces images vues de quatre cotes de la camera de jeu."""
import bpy, os, sys, math
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
from math import radians, degrees, sin, cos, pi
ICI = os.path.dirname(os.path.abspath(__file__)); PERSO = os.path.dirname(os.path.dirname(ICI)); ARG = sys.argv[sys.argv.index('--') + 1:]; ARME, FBX, OUT = ARG[:3]; OPT = ARG[3:]; os.makedirs(OUT, exist_ok=True)
QUOI = [x for x in ('garde', 'course', 'coup') if x in OPT or any(o.startswith('sil=') and x + ':' in o for o in OPT)] or ['garde', 'course', 'coup']; AVANT = 'avant' in OPT
SUITE = next((x[6:].split(',') for x in OPT if x.startswith('suite=')), None); TOUR = next((x[5:].split(',') for x in OPT if x.startswith('tour=')), None)
COUP = dict(legere='frappe', lourde='lourde', dague='dague', lance='lance')[ARME]; FICH = dict(garde='garde' if AVANT else f'garde-{ARME}', course='course' if AVANT else f'course-{ARME}', coup=COUP)
if SUITE or TOUR: QUOI = list(dict.fromkeys(SUITE or [x.split(':')[0] for x in TOUR])); FICH = {q: q for q in QUOI}
TEMPS = dict(legere=(.06, .16), lourde=(.30, .45), dague=(.05, .1167), lance=(.15, .25))[ARME]                       # armement, fin du coup : HeroMotion.Gesture
MODELE = dict(legere='EpeeLegere', lourde='EpeeLourde', dague='Dague', lance='Lance')[ARME]; BOUT = dict(legere=1.12, lourde=1.45, dague=.58, lance=1.20)[ARME]
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
with bpy.data.libraries.load(os.path.join(PERSO, '..', 'armes', 'blender', 'epee-legere.blend' if ARME == 'legere' else 'armes.blend')) as (s, d): d.objects = [MODELE]
A = d.objects[0]; sc.collection.objects.link(A); VERS = Matrix.Rotation(-pi / 2, 4, 'X'); pen = lambda a, b: Matrix.Rotation(radians(b), 4, 'Y') @ Matrix.Rotation(radians(a), 4, 'X'); PEN = dict(lance=pen(-30, 10), lourde=pen(-30, 10), dague=pen(0, 10), legere=pen(15, 0))[ARME]
RECUL = 0 if AVANT or 'centre' in OPT else dict(lance=.72 if 'talon' in OPT else .08).get(ARME, 0); DEC = Matrix.Translation(PEN @ Vector((0, 0, RECUL))); BOUT += RECUL   # prise reculee le long de la hampe (melee-temps.md) ; centre : l'ancienne prise, pour comparer
AV = [v.co.copy() for v in A.data.vertices]; AF = [tuple(p.vertices) for p in A.data.polygons]
def zone(n):
    n = n.lower(); return 'tete' if 'head' in n or 'neck' in n else 'jambes' if any(k in n for k in ('leg', 'foot', 'toe')) else 'avantbras' + n[-2:] if any(k in n for k in ('lowerarm', 'hand', 'thumb', 'finger', 'weapon')) else 'haut' if any(k in n for k in ('arm', 'shoulder')) else 'tissu' if n.startswith(('pan', 'bout')) else 'tronc'
CIBLES = dict(lourde=(-15, 30, 55, 35), lance=(-12, 35, 45, 35), legere=(-8, 22, 35, 25), dague=(8, 38, 45, 25))   # POSTURES.md : bascule du buste a la charge, a l'impact, a la fin (+ = vers l'avant), voyage de la tete en cm
SC = {}
for q in QUOI:                                                                 # un perso par clip
    av = set(bpy.data.objects); sc.render.fps = 30 if q.startswith('garde') else 60; bpy.ops.import_scene.fbx(filepath=os.path.join(FBX, f'heros-homme-{FICH[q]}.fbx')); neuf = [o for o in bpy.data.objects if o not in av]
    R = next(o for o in neuf if o.type == 'ARMATURE'); H = max((o for o in neuf if o.type == 'MESH'), key=lambda o: len(o.data.vertices)); SC[q] = (R, H, tuple(map(int, R.animation_data.action.frame_range)), sc.render.fps)
REF = None
if 'course' in QUOI and not AVANT and not any(o.startswith('sil=') for o in OPT):
    av = set(bpy.data.objects); sc.render.fps = 60; bpy.ops.import_scene.fbx(filepath=os.path.join(FBX, 'heros-homme-course.fbx')); REF = next(o for o in bpy.data.objects if o not in av and o.type == 'ARMATURE')
    for o in bpy.data.objects: o.hide_render = o.hide_render or o not in av
OS = ['Hips', 'Spine', 'Chest', 'Head'] + [n + c for c in ('.L', '.R') for n in ('UpperArm', 'LowerArm', 'Hand', 'UpperLeg', 'LowerLeg', 'Foot')]
def profond(P, B):
    """De combien (cm) les points P entrent sous la surface B."""
    d = 0
    for p in P:
        r = B.find_nearest(p, .12)
        if r[0] is not None and r[3] > d and (Vector(p) - r[0]).dot(r[1]) < 0 and all(B.ray_cast(p, v, .6)[0] is not None for v in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0))): d = r[3]
    return round(d * 100, 1)
def mesure(q):
    PROF = {}
    for x, (r_, h_, _, _) in SC.items(): h_.hide_viewport = x != q
    R, H, (f0, f1), ips = SC[q]; N = f1 - f0 + 1; W = R.matrix_world; r3 = lambda m: m.to_3x3().normalized(); R0 = {o: r3(W @ R.data.bones[o].matrix_local).inverted() for o in OS}
    NG = {g.index: g.name for g in H.vertex_groups}; VZ = [zone(NG[max(v.groups, key=lambda g: g.weight).group]) if v.groups else 'tronc' for v in H.data.vertices]; FA = {}
    for p in H.data.polygons: FA.setdefault(VZ[p.vertices[0]], []).append(tuple(p.vertices))
    FA = {z: ([v for v in sorted({i for f in t for i in f})], t) for z, t in FA.items()}
    Q = {o: [] for o in OS}; PT = []; OR = {'.L': [], '.R': []}; MA = []; tr = {}; bas = []; pointe = []; HA = []; TE = []; pas = 1 if q == 'coup' or SUITE else 2
    for i in range(N):
        sc.frame_set(f0 + i); dg = bpy.context.evaluated_depsgraph_get(); P = R.pose.bones
        for o in OS: Q[o].append((r3(W @ P[o].matrix) @ R0[o]).to_quaternion())
        m = W @ P['Weapon.R'].matrix; m = Matrix.Translation(m.translation) @ r3(m).to_4x4() @ VERS; I = m @ PEN; m = m @ DEC; b = I @ Vector((0, 0, BOUT)); PT.append(b); HA.append(I.translation); TE.append((W @ P['Head'].head).copy())
        for c in OR: OR[c].append((W @ P['Toes' + c].head).copy())
        # la paume gauche : le meme point que l'os d'arme, en miroir ; distance a l'axe du manche, et ou elle est le long du manche
        g = W @ P['Hand.L'].matrix @ (W @ R.data.bones['Hand.L'].matrix_local).inverted() @ Matrix.Scale(-1, 4, (1, 0, 0)) @ (W @ R.data.bones['Weapon.R'].matrix_local); l = I.inverted() @ g.translation; MA.append((math.hypot(l.x, l.y), l.z))
        if i % pas and 'complet' not in OPT: continue
        me = H.evaluated_get(dg).data; co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', co); w_ = np.array(H.matrix_world); co = co.reshape(-1, 3) @ w_[:3, :3].T + w_[:3, 3]; bas.append(float(co[:, 2].min())); co = co.tolist(); B = {z: BVHTree.FromPolygons(co, t) for z, (_, t) in FA.items()}; wa = BVHTree.FromPolygons([m @ v for v in AV], AF); zmin = min((m @ v).z for v in AV)
        if zmin < 0: tr.setdefault('arme sous le sol', []).append(i)
        for z in ('tete', 'tronc', 'haut', 'jambes', 'tissu', 'avantbras.l'):
            if z != 'avantbras.l' and wa.overlap(B[z]): tr.setdefault('arme/' + z, []).append(i); PROF['arme/' + z] = max(PROF.get('arme/' + z, 0), profond([co[j] for j in FA[z][0]], wa))
        for b_ in ('avantbras.l', 'avantbras.r'):
            for z in ('tete', 'tronc', 'jambes', 'tissu'):
                if B[b_].overlap(B[z]): tr.setdefault(b_ + '/' + z, []).append(i); PROF[b_ + '/' + z] = max(PROF.get(b_ + '/' + z, 0), profond([co[j] for j in FA[b_][0]], B[z]))
    lacet = lambda o, i: degrees(math.atan2(*(lambda v: (v.x, -v.y))(Q[o][i] @ Vector((0, -1, 0)))))
    print(f'MESURE {ARME} {q} ({FICH[q]}) : {N} images, {(N - 1) / ips:.4g} s')
    glisse = {}
    for c in OR:
        z0 = min(p.z for p in OR[c]); pose = [i for i in range(1, N) if max(OR[c][i].z, OR[c][i - 1].z) < z0 + .012]; glisse[c] = max((round(math.hypot(OR[c][i].x - OR[c][i - 1].x, OR[c][i].y - OR[c][i - 1].y) * 100, 2), i) for i in pose) if pose else None
    if q != 'course': print('  pied pose, glissement max (cm par image, image)', glisse)
    elif REF:
        e = []
        for i in range(N): sc.frame_set(f0 + i); e += [((R.matrix_world @ R.pose.bones[o].head) - (REF.matrix_world @ REF.pose.bones[o].head)).length * 1000 for o in ('Hips', 'Foot.L', 'Foot.R', 'Toes.L', 'Toes.R')]
        print('  bassin et pieds : ecart max a la course du jeu', round(max(e), 2), 'mm')
    if q != 'coup': print('  boucle : ecart de pose', round(max(degrees(Q[o][0].rotation_difference(Q[o][-1]).angle) for o in OS), 2), 'deg ; vitesse au raccord', round(max(abs(degrees(Q[o][0].rotation_difference(Q[o][1]).angle) - degrees(Q[o][-2].rotation_difference(Q[o][-1]).angle)) for o in OS), 2), 'deg/image')
    am = lambda V: round(max(V) - min(V), 1); print('  amplitude : lacet bassin', am([lacet('Hips', i) for i in range(N)]), 'buste', am([lacet('Chest', i) for i in range(N)]), 'deg ; bassin avance', am([(W @ R.data.bones['Hips'].head_local).y * 0 + p.y * 100 for p in TE]), 'cm (tete), pointe', am([p.y * 100 for p in PT]), 'cm')
    if ARME in ('lourde', 'lance'): print('  main gauche : ecart au manche max (cm)', round(max(a for a, _ in MA) * 100, 1), 'image', max(range(N), key=lambda i: MA[i][0]), '; le long du manche (m)', round(min(z for _, z in MA), 2), round(max(z for _, z in MA), 2))
    sac = []
    for o in OS:
        w = [(a.inverted() @ (b if a.dot(b) > 0 else -b)).to_exponential_map() * 180 / pi for a, b in zip(Q[o], Q[o][1:])]; w and sac.append((round(max((b - a).length for a, b in zip(w, w[1:])), 1), o))
    print('  lame : lacet de l axe (0 = devant, - = vers la droite), extremes', [round(f(degrees(math.atan2((b - h).x, -(b - h).y)) for b, h in zip(PT, HA))) for f in (min, max)], '; pente', [round(f(degrees(math.asin((b - h).normalized().z)) for b, h in zip(PT, HA))) for f in (min, max)])
    print('  lacet du buste, extremes', round(min(lacet('Chest', i) for i in range(N))), round(max(lacet('Chest', i) for i in range(N))), '; penche du buste', round(np.mean([degrees(math.atan2(-(Q['Chest'][i] @ Vector((0, 0, 1))).y, (Q['Chest'][i] @ Vector((0, 0, 1))).z)) for i in range(N)])));  print('  a-coups max (deg/image2)', sorted(sac, reverse=True)[:4], '; point bas du corps (m)', round(min(bas), 3), round(max(bas), 3)); print('  traverse', {k: (len(v), v[0], v[-1], f'{PROF.get(k, 0)} cm') for k, v in tr.items()} or 'rien')
    haut_ = [Q['Chest'][i] @ Vector((0, 0, 1)) for i in range(N)]; PE = [degrees(math.atan2(-v.y, v.z)) for v in haut_]; CO = [degrees(math.atan2(-v.x, math.hypot(v.y, v.z))) for v in haut_]; pb = [(lambda v: degrees(math.atan2(-v.y, v.z)))(Q['Hips'][i] @ Vector((0, 0, 1))) for i in range(N)]
    ou = lambda L, f: (round(f(L)), L.index(f(L))); ty = [-p.y * 100 for p in TE]; ep_ = [(sc.frame_set(f0 + i), ((W @ R.pose.bones['UpperArm.R'].head).z - (W @ R.pose.bones['UpperArm.L'].head).z) * 100)[1] for i in range(N)]
    print('  BUSTE (deg, image) bascule arriere', ou(PE, min), 'avant', ou(PE, max), '; cote gauche', ou(CO, min), 'droite', ou(CO, max), '; bassin bascule', ou(pb, min), ou(pb, max), '; courbure buste - bassin', round(min(a - b for a, b in zip(PE, pb))), round(max(a - b for a, b in zip(PE, pb))))
    print('  TETE voyage', round(max(ty) - min(ty)), 'cm vers l avant, de l image', ty.index(min(ty)), 'a', ty.index(max(ty)), ';', round((max(p.z for p in TE) - min(p.z for p in TE)) * 100), 'cm de haut ;', round((max(p.x for p in TE) - min(p.x for p in TE)) * 100), 'cm de cote ; epaule droite - gauche en hauteur (cm)', ou(ep_, min), ou(ep_, max))
    if q == 'coup': c_ = CIBLES[ARME]; j_ = round(TEMPS[0] * ips); print('  CIBLES', ARME, ': charge', c_[0], '->', round(min(PE[:j_ + 1])), '; impact', c_[1], '->', round(PE[j_]), '; fin', c_[2], '->', round(max(PE)), '; tete', c_[3], 'cm ->', round(max(ty) - min(ty)))
    if q == 'coup':
        T = lambda x: min(N - 1, round(x * ips))
        for nom, i in (('depart', 0), ('degats', T(TEMPS[0])), ('fin du coup', T(TEMPS[1])), ('fin', N - 1)):
            d = PT[i]; print(f'  {nom} image {i} : pointe a {degrees(math.atan2(d.x, -d.y)):.0f} deg de l avant, {math.hypot(d.x, d.y):.2f} m, haut {d.z:.2f} ; main droite {-HA[i].y:.2f} m devant ; lacet bassin {lacet("Hips", i):.0f} buste {lacet("Chest", i):.0f} tete {lacet("Head", i):.0f}')
        v = lambda L: [round((b - a).length * ips, 1) for a, b in zip(L, L[1:])]; print('  vitesse pointe m/s', v(PT)); print('  lacet bassin', [round(lacet('Hips', i)) for i in range(N)]); print('  lacet buste ', [round(lacet('Chest', i)) for i in range(N)])
PRES = next((x[5:] for x in OPT if x.startswith('pres=')), None)                 # pres=coup:16,course:0 : vues de pres, sans mesure
SIL = next((x[4:] for x in OPT if x.startswith('sil=')), None)                 # sil=garde:0,coup:10 : silhouettes pleines, de cote (sc) et en vue de jeu (sj)
if not PRES and not SIL and not SUITE and not TOUR and 'silhouette' not in OPT and 'video' not in OPT:
    for q in QUOI: mesure(q)
def raccords():
    """La suite, image par image : ecart de pose a chaque raccord, puis ce qui bouge du deuxieme coup a l'avant-dernier."""
    L = []; av = None
    for k, q in enumerate(SUITE):
        R, _, (f0, f1), ips = SC[q]; W = R.matrix_world; P = R.pose.bones
        for i in range(f0, f1 + 1):
            sc.render.fps = ips; sc.frame_set(i); M = {o: W @ P[o].matrix for o in OS + ['Weapon.R']}
            if i == f0 and av: e = [(round(degrees(M[o].to_quaternion().rotation_difference(av[o].to_quaternion()).angle), 2), round((M[o].translation - av[o].translation).length * 100, 2), o) for o in M]; print('  raccord', SUITE[k - 1], '->', q, ': angle max', max(e)[:1], max(e)[2], '; place max (cm)', max(x[1] for x in e))
            m = M['Weapon.R']; b = m.translation + m.to_3x3().normalized() @ VERS.to_3x3() @ PEN.to_3x3() @ Vector((0, 0, BOUT)); L.append((k, i - f0, M['Hips'].translation.copy(), M['Head'].translation.copy(), M['Foot.L'].translation.copy(), M['Foot.R'].translation.copy(), b))
        av = M
    for k, q in enumerate(SUITE):
        l = [x for x in L if x[0] == k]; am = lambda j: tuple(round((max(x[j][a] for x in l) - min(x[j][a] for x in l)) * 100) for a in range(3))
        print(f'  {k} {q} : cm (cote, avant, haut) bassin {am(2)} tete {am(3)} pied G {am(4)} D {am(5)} ; pointe', [(i, round(degrees(math.atan2(l[i][6].x, -l[i][6].y))), round(math.hypot(l[i][6].x, l[i][6].y), 2), round(l[i][6].z, 2)) for i in (0, 3, 7, len(l) - 1)])
if SUITE and not PRES:
    raccords()
    if 'mesure' in OPT:
        for q in QUOI: mesure(q)
if 'vite' in OPT: sys.exit()
# ------------------------------------------------------------------ images : le meme rendu que controle.py
ct = open(os.path.join(ICI, '..', 'controle.py'), encoding='utf8').read(); EXP = os.path.join(PERSO, 'export'); R, H, _, _ = SC[QUOI[0]]; exec(ct[ct.index('# look proche'):ct.index('def rot(')]); exec(ct[ct.index('def rendu('):ct.index('for n, L_ in P.items()')])
for q in QUOI[1:]: h = SC[q][1]; h.data.materials.clear(); h.data.materials.append(m); h.data.materials.append(c); k2 = h.modifiers.new('c', 'SOLIDIFY'); k2.thickness = .005; k2.offset = 1; k2.use_flip_normals = True; k2.material_offset = 1; k2.use_rim = False
for mt in A.data.materials:                                                    # l'arme en gris clair, lisible sans la couleur du joueur
    n_ = mt.node_tree; n_.nodes.clear(); e_ = n_.nodes.new('ShaderNodeEmission'); e_.inputs[0].default_value = (.12, .06, .04, 1) if 'oueur' in mt.name else (.62, .70, .80, 1); n_.links.new(e_.outputs[0], n_.nodes.new('ShaderNodeOutputMaterial').inputs[0])
bpy.ops.mesh.primitive_circle_add(vertices=64, radius=.55, fill_type='NGON', location=(0, 0, -.004)); so_ = bpy.context.object; ms = bpy.data.materials.new('sol'); ms.use_nodes = True; ms.node_tree.nodes.clear(); e_ = ms.node_tree.nodes.new('ShaderNodeEmission'); e_.inputs[0].default_value = (.10, .09, .16, 1); ms.node_tree.links.new(e_.outputs[0], ms.node_tree.nodes.new('ShaderNodeOutputMaterial').inputs[0]); so_.data.materials.append(ms)
sc.eevee.taa_render_samples = 6; sc.render.image_settings.file_format = 'PNG'
VUES = dict(c=(90, 6, (0, -.38, .85), 128), j=(25, 50, (0, -.32, .75), 128), f=(-20, 12, (0, -.2, .88), 128)) if ARME == 'dague' else dict(c=(90, 6, (0, -.40, 1.0), 88), j=(25, 50, (0, -.35, .85), 88), f=(-20, 12, (0, -.2, 1.05), 92))
if ARME == 'lance': VUES = dict(c=(90, 6, (0, -.95, 1.0), 66), j=(25, 50, (0, -.95, .85), 66), f=(-20, 12, (0, -.6, 1.05), 70))   # plus large : 2,7 m devant
def montre(q, i):
    for x, (r_, h_, _, _) in SC.items(): h_.hide_render = h_.hide_viewport = x != q                # cache aussi a l'ecran : Blender ne calcule que le clip montre
    R, H, (f0, _), ips = SC[q]; sc.render.fps = ips; sc.frame_set(f0 + i); m_ = R.matrix_world @ R.pose.bones['Weapon.R'].matrix; A.matrix_world = Matrix.Translation(m_.translation) @ m_.to_3x3().normalized().to_4x4() @ VERS @ DEC
if SUITE and not PRES:
    sc.render.resolution_x = sc.render.resolution_y = 300; j = 0
    for k, q in enumerate(SUITE):
        for i in range(0, SC[q][2][1] - SC[q][2][0], 1 if 'complet' in OPT else 2):
            montre(q, i); rendu(f's_c{j:03d}', 90, 6, (0, -.45, 1.0), 95); rendu(f's_j{j:03d}', 25, 50, (0, -.45, .85), 95); j += 1
elif TOUR:
    sc.render.resolution_x = sc.render.resolution_y = 300; j = 0
    for x in TOUR:
        q, l = x.split(':')
        for i in l.split('+'):
            montre(q, int(i))
            for v, az in enumerate((25, 115, 205, 295)): rendu(f't{v}_{j:02d}', az, 50, (0, -.2, .9), 88)
            j += 1
elif PRES:
    sc.render.resolution_x = sc.render.resolution_y = 420; j = 0
    for x in PRES.split(','):
        q, i = x.split(':'); montre(q, int(i)); z = (SC[q][0].matrix_world @ SC[q][0].pose.bones['Chest'].head)
        for v, az, el in (('a', -35, 10), ('b', 30, 15), ('c', 100, 10), ('d', -100, 15)): rendu(f'pres_{v}{j}', az, el, tuple(z + Vector((0, -.1, 0))), 220)
        j += 1
elif SIL:                                                                       # l'image normale (cc, cj), puis l'aplat (sc, sj)
    b = bpy.data.materials.new('aplat'); b.use_nodes = True; t = b.node_tree; t.nodes.clear(); e_ = t.nodes.new('ShaderNodeEmission'); e_.inputs[0].default_value = (.85, .85, .85, 1); t.links.new(e_.outputs[0], t.nodes.new('ShaderNodeOutputMaterial').inputs[0]); sc.render.resolution_x = sc.render.resolution_y = 300; y_, fo = dict(lance=(-.85, 60), lourde=(-.45, 70), dague=(-.45, 95), legere=(-.45, 86))[ARME]
    for j, x in enumerate(SIL.split(',')):
        q, i = x.split(':'); montre(q, int(i))
        for p, mat in (('c', None), ('s', b)) if 'aplat' not in OPT else (('s', b),):
            bpy.context.view_layer.material_override = mat; so_.hide_render = p == 's'; rendu(f'{p}c{j:02d}', 90, 6, (0, y_, 1.0), fo); rendu(f'{p}j{j:02d}', 25, 50, (0, y_, .85), fo)
elif 'silhouette' in OPT:                                                        # aplat clair, vue de jeu, meme echelle pour toutes les armes : garde, course, impact
    b = bpy.data.materials.new('aplat'); b.use_nodes = True; t = b.node_tree; t.nodes.clear(); e_ = t.nodes.new('ShaderNodeEmission'); e_.inputs[0].default_value = (.85, .85, .85, 1); t.links.new(e_.outputs[0], t.nodes.new('ShaderNodeOutputMaterial').inputs[0]); bpy.context.view_layer.material_override = b; so_.hide_render = True; sc.render.resolution_x = sc.render.resolution_y = 300
    for q, i in (('garde', 0), ('course', 14), ('coup', round(TEMPS[0] * 60)), ('coup', round(TEMPS[1] * 60))): montre(q, i); rendu(f'sil{(q, i) == ("coup", round(TEMPS[1] * 60)) and 3 or QUOI.index(q)}', 25, 50, (0, -.75, .85), 72)
elif 'video' in OPT:                                                             # meme cadre que les silhouettes ; course puis garde, puis le coup a vitesse reelle et au ralenti ; images numerotees par clip
    sc.render.resolution_x = sc.render.resolution_y = 360
    for q in QUOI:
        N = SC[q][2][1] - SC[q][2][0]
        for i in range(N + (q == 'coup')):
            montre(q, i)
            y_, fo = dict(lance=(-.85, 60), lourde=(-.45, 70), dague=(-.45, 95), legere=(-.45, 86))[ARME]
            for v, a in dict(c=(90, 6, (0, y_, 1.0), fo), j=(25, 50, (0, y_, .85), fo)).items(): rendu(f'{q}_{v}{i:03d}', *a)
else:
    G_ = 1.8 if 'grand' in OPT else 1; sc.render.resolution_x = sc.render.resolution_y = round(270 * G_); VUES = VUES if G_ == 1 else dict(c=(90, 6, (0, -.45, 1.0), 88), j=(25, 50, (0, -.45, .85), 88), f=(-20, 12, (0, -.2, 1.05), 92)) if ARME != "dague" else dict(c=(90, 6, (0, -.35, .85), 110), j=(25, 50, (0, -.35, .8), 110), f=(-20, 12, (0, -.2, .88), 110))
    for q in QUOI:
        N = SC[q][2][1] - SC[q][2][0]; n = 9 if 'complet' in OPT else 5; K = [round(j * N / n) for j in range(n)] if q != 'coup' else sorted({round(x * 60) for x in dict(legere=(0, .033, .06, .08, .1, .13, .16, .25, .33), dague=(0, .0167, .0333, .05, .0667, .0833, .1167, .165, .2), lance=(0, .06, .1, .13, .15, .1833, .25, .38, .5), lourde=(0, .12, .2, .25, .3, .35, .45, .65, .82))[ARME]})
        for j, i in enumerate(K):
            montre(q, i)
            for v in 'cjf': rendu(f'{q}_{v}{j}', *VUES[v])
