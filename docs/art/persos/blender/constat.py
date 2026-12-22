"""Constat chiffre et planche image par image d'une animation exportee.
blender -b --factory-startup -P constat.py -- <dossier des fbx> <dossier des images> <anim> [vite]"""
import bpy, os, sys, math
import numpy as np
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
from math import radians, sin, cos, pi
ICI = os.path.dirname(os.path.abspath(__file__)); D_, OUT, NOM = sys.argv[sys.argv.index('--') + 1:][:3]; VITE = 'vite' in sys.argv
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.fps = 30 if NOM == 'garde' else 60
bpy.ops.import_scene.fbx(filepath=os.path.join(D_, f'heros-homme-{NOM}.fbx')); R = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); H = max((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
f0, f1 = map(int, R.animation_data.action.frame_range); F = list(range(f0, f1 + 1)); fps = sc.render.fps; BOUCLE = NOM in ('garde', 'course'); ARME = NOM in ('frappe', 'dash', 'chute', 'mort', 'garde', 'course', 'dague')
with bpy.data.libraries.load(os.path.join(ICI, '..', '..', 'armes', 'blender', 'epee-legere.blend' if NOM != 'dague' else 'armes.blend')) as (s, d): d.objects = [n for n in s.objects if n == ('Dague' if NOM == 'dague' else 'EpeeLegere')] or [n for n in s.objects if 'ontour' not in n and ('pee' in n)][:1]
A = d.objects[0]; sc.collection.objects.link(A); VERS = Matrix.Rotation(-pi / 2, 4, 'X')
def arme(): m = R.matrix_world @ R.pose.bones['Weapon.R'].matrix; return Matrix.Translation(m.translation) @ m.to_3x3().normalized().to_4x4() @ VERS
OS = ['Hips', 'Spine', 'Chest', 'Head', 'UpperArm.L', 'LowerArm.L', 'Hand.L', 'UpperArm.R', 'LowerArm.R', 'Hand.R', 'UpperLeg.L', 'LowerLeg.L', 'Foot.L', 'UpperLeg.R', 'LowerLeg.R', 'Foot.R']
Q = {n: [] for n in OS}; P = {n: [] for n in ('Hips', 'Head', 'Hand.L', 'Hand.R', 'Toes.L', 'Toes.R', 'Foot.L', 'Foot.R')}; PT = []; tr = {}; bas = []
def zone(n): n = n.lower(); return 'tete' if 'head' in n or 'neck' in n else 'jambes' if any(k in n for k in ('leg', 'foot', 'toe')) else 'bras' if any(k in n for k in ('arm', 'hand', 'thumb', 'finger', 'weapon', 'shoulder')) else 'tissu' if n.startswith(('pan', 'bout')) else 'tronc'
NG = {g.index: g.name for g in H.vertex_groups}; VZ = [zone(NG[max(v.groups, key=lambda g: g.weight).group]) if v.groups else 'tronc' for v in H.data.vertices]; FA = {z: [tuple(p.vertices) for p in H.data.polygons if VZ[p.vertices[0]] == z] for z in ('tete', 'jambes', 'tronc')}
AV = [v.co.copy() for v in A.data.vertices]; AF = [tuple(p.vertices) for p in A.data.polygons]; BG = [tuple(p.vertices) for p in H.data.polygons if VZ[p.vertices[0]] == 'bras' and any(NG[g.group].startswith(('LowerArm', 'Hand', 'Fingers')) for g in H.data.vertices[p.vertices[0]].groups if g.weight > .5)]
for f in F:
    sc.frame_set(f); W = R.matrix_world
    for n in OS: Q[n].append((W @ R.pose.bones[n].matrix).to_3x3().normalized().to_quaternion())
    for n in P: P[n].append(W @ R.pose.bones[n].head)
    m = arme(); PT.append(m @ Vector((0, 0, .9 if NOM != 'dague' else .55))); co = [H.matrix_world @ v.co for v in H.evaluated_get(bpy.context.evaluated_depsgraph_get()).data.vertices]; bas.append(min(c.z for c in co))
    B = {z: BVHTree.FromPolygons(co, t) for z, t in FA.items()}; wa = BVHTree.FromPolygons([m @ v for v in AV], AF); br = BVHTree.FromPolygons(co, BG)
    for z in B:
        if wa.overlap(B[z]): tr.setdefault('arme/' + z, []).append(f - f0)
        if br.overlap(B[z]): tr.setdefault('bras/' + z, []).append(f - f0)
def tours(q): return [math.degrees(a.rotation_difference(b).angle) for a, b in zip(q, q[1:])] if len(q) > 1 else []
n = len(F); sac = []
for o in OS:                                                                   # a-coup : la vitesse de rotation change d'un coup
    w = [2 * (a.inverted() @ (b if a.dot(b) > 0 else -b)).to_exponential_map() / 2 for a, b in zip(Q[o], Q[o][1:])]; w = [Vector(x) * 180 / pi for x in w]
    c = [((b - a).length, i + 1) for i, (a, b) in enumerate(zip(w, w[1:]))]
    if c: sac.append((round(max(c)[0], 1), o, max(c)[1]))
print('CONSTAT', NOM, n, 'images,', round((n - 1) / fps, 3), 's'); print('  a-coups (deg/image², os, image)', sorted(sac, reverse=True)[:6])
if BOUCLE: print('  raccord de boucle (deg)', round(max(math.degrees(Q[o][0].rotation_difference(Q[o][-1]).angle) for o in OS), 2), '; vitesse au raccord', sorted([(round(abs(tours(Q[o])[0] - tours(Q[o])[-1]), 2), o) for o in OS], reverse=True)[:3])
fige = [i for i in range(n - 1) if max(math.degrees(Q[o][i].rotation_difference(Q[o][i + 1]).angle) for o in OS) < .35]; print('  images figees', fige if len(fige) < 30 else len(fige))
print('  pointe : vitesse m/s', [round((b - a).length * fps, 1) for a, b in zip(PT, PT[1:])][:40])
for c in 'LR':
    t = P['Toes.' + c]; z0 = min(x.z for x in t); print('  pied', c, 'hauteur orteils cm', [round((x.z - z0) * 100) for x in t][:62:max(1, n // 30)], 'glisse cm/image', [round(math.hypot(b.x - a.x, b.y - a.y) * 100, 1) for a, b in zip(t, t[1:])][:62:max(1, n // 30)])
print('  tete hauteur', [round(x.z, 2) for x in P['Head']][::max(1, n // 12)], '; point bas', round(min(bas), 3), round(max(bas), 3)); print('  traverse', {k: (len(v), v[0], v[-1]) for k, v in tr.items()} or 'rien')
if not VITE:
    ct = open(os.path.join(ICI, 'controle.py'), encoding='utf8').read(); EXP = os.path.join(os.path.dirname(ICI), 'export'); exec(ct[ct.index('# look proche'):ct.index('def rot(')]); exec(ct[ct.index('def rendu('):ct.index('for n, L_ in P.items()')])
    sc.render.resolution_x = sc.render.resolution_y = 300; sc.eevee.taa_render_samples = 8; K = [F[round(i * (n - 1) / 11)] for i in range(12)]
    for k, f in enumerate(K): sc.frame_set(f); A.matrix_world = arme(); rendu(f'{NOM}_c{k}', 90, 5, (0, -.1, .95), 100); rendu(f'{NOM}_j{k}', 25, 50, (0, -.1, .8), 100)
