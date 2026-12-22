"""Course et frappe : mouvements Quaternius (CC0) transferes sur notre squelette, stylises, exportes pour Unity, mesures.
blender -b --factory-startup heros-jeu.blend -P mouvement.py -- <dossier des .glb> <dossier des images> [course,frappe]"""
import bpy, os, sys, math
import numpy as np
from mathutils import Vector, Matrix, Quaternion
from math import radians, sin, cos, pi
ICI = os.path.dirname(os.path.abspath(__file__)); EXP = os.path.join(os.path.dirname(ICI), 'export'); sc = bpy.context.scene
GLB, OUT = sys.argv[sys.argv.index('--') + 1:][:2]; QUOI = (sys.argv[sys.argv.index('--') + 3:] or ['course,frappe'])[0].split(',')
RIG = bpy.data.objects['HerosHomme']; CH = bpy.data.objects['Heros']; sc.render.fps = 60
def co_(ob): a = np.empty(len(ob.data.vertices) * 3); ob.data.vertices.foreach_get('co', a); return a.reshape(-1, 3)
src = open(os.path.join(ICI, 'heros.py'), encoding='utf8').read(); exec(src[src.index('def tourne('):src.index('def pose_garde():')])
def ss(x, a, b): t = max(0, min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t)
def charge(f):
    avant = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=os.path.join(GLB, f)); sc.render.fps = 60; neuf = [o for o in bpy.data.objects if o not in avant]
    for o in neuf: o.hide_render = True
    return next(o for o in neuf if o.type == 'ARMATURE')
# os cible : (os source, enfant source, enfant cible) ; sans enfants, on transfere la rotation telle quelle
COR = [('Hips', 'pelvis'), ('Spine', 'spine_02'), ('Chest', 'spine_03'), ('Neck', 'neck_01'), ('Head', 'Head')]
for c, s in (('.L', '_l'), ('.R', '_r')):
    COR += [('Shoulder' + c, 'clavicle' + s), ('UpperArm' + c, 'upperarm' + s, 'lowerarm' + s, 'LowerArm' + c), ('LowerArm' + c, 'lowerarm' + s, 'hand' + s, 'Hand' + c), ('Hand' + c, 'hand' + s, 'middle_01' + s, 'Fingers1' + c),
            ('UpperLeg' + c, 'thigh' + s, 'calf' + s, 'LowerLeg' + c), ('LowerLeg' + c, 'calf' + s, 'foot' + s, 'Foot' + c), ('Foot' + c, 'foot' + s), ('Toes' + c, 'ball' + s)]
HC_, CH_ = (RIG.data.bones[n].head_local.z for n in ('UpperLeg.L', 'Foot.L')); E_ = (HC_ - CH_) / (.932 - .104)                                             # nos jambes / les leurs
def lire(S, clip, images):
    """Pour chaque image source (a 24 i/s) : rotations monde voulues, bassin, chevilles, genoux, sans le deplacement de la racine."""
    a = bpy.data.actions[next(n for n in bpy.data.actions.keys() if n == clip)]; S.animation_data_create(); S.animation_data.action = a; S.animation_data.action_slot = a.slots[0]
    W = S.matrix_world; q = lambda m: m.to_3x3().normalized().to_quaternion(); T = []
    h = lambda n: W @ S.data.bones[n].head_local
    R0 = {}
    for l in COR:
        r = q(RIG.data.bones[l[0]].matrix_local)
        if len(l) > 2: r = (RIG.data.bones[l[3]].head_local - RIG.data.bones[l[0]].head_local).rotation_difference(h(l[2]) - h(l[1])) @ r
        R0[l[0]] = q(W @ S.data.bones[l[1]].matrix_local).inverted() @ r
    for f in images:
        f *= sc.render.fps / 24; sc.frame_set(int(f), subframe=f - int(f)); P = lambda n: W @ S.pose.bones[n].head; ra = P('root') * 1; ra.z = 0
        T.append(dict(r={l[0]: q(W @ S.pose.bones[l[1]].matrix) @ R0[l[0]] for l in COR}, h=(P('pelvis') - ra - h('pelvis')) * E_,
            **{k + c: (P(n + s) - ra) * E_ for k, n in (('p', 'foot'), ('g', 'calf')) for c, s in (('.L', '_l'), ('.R', '_r'))}))
    for t in T:
        for c in ('.L', '.R'): t['p' + c].z += CH_ - .104 * E_
    return T
def moyenne(Q):
    m = Q[0].copy()
    for _ in range(4):
        v = sum(((m.inverted() @ (q if q.dot(m) > 0 else -q)).to_exponential_map() for q in Q), Vector()) / len(Q); m = m @ Quaternion(v)
    return m
def amplifie(T, n, par, k):
    """Exagere le mouvement d'un os autour de sa pose moyenne, par rapport a son parent."""
    R = [(t['r'][par].inverted() @ t['r'][n]) for t in T]; m = moyenne(R)
    return [m @ Quaternion((m.inverted() @ (r if r.dot(m) > 0 else -r)).to_exponential_map() * k) for r in R]
ORDRE = ['Hips', 'Spine', 'Chest', 'Neck', 'Head', 'Shoulder.L', 'Shoulder.R', 'UpperArm.L', 'UpperArm.R', 'LowerArm.L', 'LowerArm.R', 'Hand.L', 'Hand.R']
def poser(t):
    for b in RIG.pose.bones: b.matrix_basis = Matrix()
    bpy.context.view_layer.update()
    for n in ORDRE:
        b = rep(n); h = b.bone.head_local + t['h'] if n == 'Hips' else b.matrix.translation.copy(); b.matrix = Matrix.Translation(h) @ t['r'][n].to_matrix().to_4x4(); bpy.context.view_layer.update()
    for c in ('.L', '.R'):
        for n in ('UpperLeg', 'LowerLeg'): b = rep(n + c); b.matrix = Matrix.Translation(b.matrix.translation) @ t['r'][n + c].to_matrix().to_4x4(); bpy.context.view_layer.update()
        a = rep('UpperLeg' + c).head.copy(); membre('UpperLeg' + c, 'LowerLeg' + c, t['p' + c], t['g' + c] - (a + t['p' + c]) / 2)
        for n in ('Foot', 'Toes'): b = rep(n + c); b.matrix = Matrix.Translation(b.matrix.translation) @ t['r'][n + c].to_matrix().to_4x4(); bpy.context.view_layer.update()
    ferme('.R', 62, 85, 22); ferme('.L', 50, 70, 14)
# ------------------------------------------------------------------ raccords : la garde, dans le meme format que les clips
def lire_garde():
    g = open(os.path.join(ICI, 'garde.py'), encoding='utf8').read(); d = dict(globals()); exec(g[g.index('K_ = '):g.index('sc.render.fps = 30')], d); d['garde'](0, 0, -.85); bpy.context.view_layer.update()
    q = lambda n: rep(n).matrix.to_quaternion()
    return dict(r={l[0]: q(l[0]) for l in COR}, h=rep('Hips').head - rep('Hips').bone.head_local, **{'p' + c: rep('Foot' + c).head.copy() for c in ('.L', '.R')}, **{'g' + c: rep('LowerLeg' + c).head.copy() for c in ('.L', '.R')})
def vers(t, g, y, leve=0):
    """Melange la pose t vers la pose g ; les pieds font un petit pas (leve, en m) au lieu de glisser."""
    S_, D_ = g.setdefault('signe', {}), g.setdefault('dernier', {})              # le sens de rotation est choisi une fois : sinon la main bascule en route
    for n, q in t['r'].items():
        q = -q if n in D_ and q.dot(D_[n]) < 0 else q; D_[n] = q.copy()
        if y <= 0: continue
        if n not in S_: S_[n] = g['r'][n] if q.dot(g['r'][n]) > 0 else -g['r'][n]
        t['r'][n] = q.slerp(S_[n], y)
    for k in ('h', 'p.L', 'p.R', 'g.L', 'g.R'): t[k] = t[k].lerp(g[k], y)
    for k in ('p.L', 'p.R'): t[k].z += leve * 4 * y * (1 - y)
def lisse(T, cles, a, b, k=2, boucle=False):
    """Moyenne glissante des os et des points donnes, entre les images a et b : enleve les a-coups du clip source."""
    n = len(T); av = [dict(r={o: q.copy() for o, q in t['r'].items()}, **{c: t[c].copy() for c in ('h', 'p.L', 'p.R', 'g.L', 'g.R')}) for t in T]
    for i in range(a, b + 1):
        J = [(i + d) % n if boucle else min(max(i + d, 0), n - 1) for d in range(-k, k + 1)]
        for c in cles:
            if c in T[i]['r']: T[i]['r'][c] = moyenne([av[j]['r'][c] for j in J])
            else: T[i][c] = sum((av[j][c] for j in J), Vector()) / len(J)
JAMBES = [n + c for n in ('UpperLeg', 'LowerLeg', 'Foot', 'Toes') for c in ('.L', '.R')]
def cuire(nom, T):
    RIG.animation_data_clear(); ac = bpy.data.actions.new(nom); RIG.animation_data_create(); RIG.animation_data.action = ac; av = {}
    for b in RIG.pose.bones: b.rotation_mode = 'QUATERNION'
    for i, t in enumerate(T):
        sc.frame_set(i); poser(t)
        for b in RIG.pose.bones:
            q = b.matrix_basis.to_quaternion(); q = -q if b.name in av and q.dot(av[b.name]) < 0 else q; av[b.name] = q; b.rotation_quaternion = q
            b.keyframe_insert('rotation_quaternion', frame=i)
            if b.name == 'Hips': b.keyframe_insert('location', frame=i)
    sc.frame_start, sc.frame_end = 0, len(T) - 1
    for o in bpy.data.objects: o.select_set(o in (RIG, CH))
    bpy.context.view_layer.objects.active = RIG
    bpy.ops.export_scene.fbx(filepath=os.path.join(EXP, f'heros-homme-{nom.lower()}.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
        bake_anim=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False, bake_anim_simplify_factor=0)
def traj(n, N):
    r = []
    for i in range(N): sc.frame_set(i); r.append((RIG.matrix_world @ rep(n).head).copy())
    return r
# ------------------------------------------------------------------ images
ct = open(os.path.join(ICI, 'controle.py'), encoding='utf8').read(); H, R = CH, RIG; exec(ct[ct.index('# look proche'):ct.index('def rot(')]); exec(ct[ct.index('def rendu('):ct.index('for n, L_ in P.items()')])
lame = bpy.data.meshes.new('lame'); lame.from_pydata([(-.03, 0, 0), (.03, 0, 0), (.03, .95, 0), (0, 1.1, 0), (-.03, .95, 0)], [], [(0, 1, 2, 3, 4)]); LA = bpy.data.objects.new('lame', lame); sc.collection.objects.link(LA)
em = bpy.data.materials.new('acier'); em.use_nodes = True; em.node_tree.nodes.clear(); e1 = em.node_tree.nodes.new('ShaderNodeEmission'); e1.inputs[0].default_value = (.8, .9, 1, 1); o1 = em.node_tree.nodes.new('ShaderNodeOutputMaterial'); em.node_tree.links.new(e1.outputs[0], o1.inputs[0]); lame.materials.append(em)
def planche(nom, images, arme):
    LA.hide_render = not arme; sc.render.resolution_x, sc.render.resolution_y = 420, 420
    for k, i in enumerate(images):
        sc.frame_set(i); LA.matrix_world = RIG.matrix_world @ rep('Weapon.R').matrix
        rendu(f'{nom}_c{k}', 90, 5, (0, -.1, .95), 100); rendu(f'{nom}_j{k}', 25, 50, (0, -.1, .8), 100)
# ------------------------------------------------------------------ course
if 'course' in QUOI:
    S = charge('UAL1_Standard_RM.glb'); N = 56; DUR = 22.4 / 24; V = 5.0 * E_ / DUR; T = lire(S, 'Jog_Fwd_Loop', [22.4 * i / N for i in range(N)])
    LB = {n: amplifie(T, n, p, k) for n, p, k in (('Spine', 'Hips', 1.2), ('Chest', 'Spine', 1.35), ('UpperArm.L', 'Chest', 1.25), ('UpperArm.R', 'Chest', 1.25), ('LowerArm.L', 'UpperArm.L', 1.15), ('LowerArm.R', 'UpperArm.R', 1.15))}
    av = {c: [t['r']['LowerArm' + c].inverted() @ t['r']['Hand' + c] for t in T] for c in ('.L', '.R')}; te = [t['r']['Head'].copy() for t in T]
    for i, t in enumerate(T):                                                  # buste penche et epaules qui tournent, tete stable vers l'avant
        r = t['r']; px = lambda d: Quaternion((1, 0, 0), radians(d))
        r['Spine'] = px(4) @ r['Hips'] @ LB['Spine'][i]; r['Chest'] = px(4) @ r['Spine'] @ LB['Chest'][i]; r['Neck'] = r['Neck'].slerp(te[i], .3); r['Head'] = px(-6) @ moyenne(te).slerp(te[i], .35)
        for c in ('.L', '.R'): r['UpperArm' + c] = r['Chest'] @ LB['UpperArm' + c][i]; r['LowerArm' + c] = r['UpperArm' + c] @ LB['LowerArm' + c][i]; r['Hand' + c] = r['LowerArm' + c] @ av[c][i]
    hz = float(np.mean([t['h'].z for t in T]))
    for t in T: t['h'].z = hz + (t['h'].z - hz) * .65                            # la tete monte et descend moins : plus lisible de loin
    lisse(T, ['Foot.L', 'Foot.R', 'Toes.L', 'Toes.R', 'p.L', 'p.R', 'g.L', 'g.R'], 0, N - 1, 1, True)
    cuire('Course', T + [T[0]])
    Vp = []
    for c in ('.L', '.R'):
        p = traj('Toes' + c, N); zm = min(q.z for q in p); Vp += [(p[(i + 1) % N].y - p[i - 1].y) * 30 for i in range(N) if max(p[i - 1].z, p[i].z, p[(i + 1) % N].z) < zm + .02]
    print('VERIF vitesse racine', round(V, 2)); V = float(np.mean(Vp))                  # la vitesse du pied pose fait foi, pas celle de la racine
    g = {}
    for c in ('.L', '.R'):
        p = traj('Toes' + c, N); zm = min(q.z for q in p); print('VERIF orteils', c, 'hauteur', round(zm, 3), round(max(q.z for q in p), 3)); g[c] = [abs((p[(i + 1) % N].y - p[i - 1].y) * 60 / 2 - V) for i in range(N) if max(p[i - 1].z, p[i].z, p[(i + 1) % N].z) < zm + .02]
    print('VERIF course : cycle', round(DUR, 3), 's, vitesse naturelle', round(V, 2), 'm/s, lecture a 6 m/s x', round(6 / V, 3), '; glissement moyen / pire m/s', {c: (round(float(np.mean(x)), 2), round(max(x), 2), f'{len(x)} images posees') for c, x in g.items()})
    z = []
    for i in range(0, N, 2): sc.frame_set(i); z.append(co_(CH.evaluated_get(bpy.context.evaluated_depsgraph_get()))[:, 2].min())
    print('VERIF course : point le plus bas, min / max', round(min(z), 3), round(max(z), 3)); planche('course', [0, 7, 14, 21, 28, 42], False)
# ------------------------------------------------------------------ frappe : 0,06 preparation, 0,10 coup, 0,20 retour
if 'frappe' in QUOI:
    S = charge('UAL2_Standard_RM.glb'); k = 10.4 / 12
    CLE = [(0, 5.2), (.03, 5.86), (.06, 6.5), (.08, 6.75), (.10, 6.95), (.13, 7.15), (.16, 7.28), (.24, 7.5), (.36, 8.2)]; tps = [min(.36, i / 60) for i in range(22)] + [.36]
    T = lire(S, 'Sword_Regular_A', [float(np.interp(t, *zip(*CLE))) * k for t in tps])
    for x, t in zip(tps, T):                                                   # le buste accompagne la lame vers la gauche, puis tient la pose
        y = ss(x, .045, .13)
        for n in ORDRE[2:]: t['r'][n] = Quaternion((0, 0, 1), radians((34 if n not in ('Neck', 'Head') else 8) * y)) @ t['r'][n]
        for n in ('UpperArm.R', 'LowerArm.R', 'Hand.R'): t['r'][n] = Quaternion((0, 1, 0), radians(14 * y)) @ t['r'][n]
    for x, t in zip(tps, T): t['h'].z *= .62 - .14 * (1 - ss(x, .02, .10))          # accroupi moins profond : pas de plongeon au depart
    for i in range(9):                                                          # les pieds sont deja plantes, ils ne glissent plus sous le coup
        for k_ in ('p.L', 'p.R'): T[i][k_].x, T[i][k_].y = T[9][k_].x, T[9][k_].y
    G_ = lire_garde()
    for x, t in zip(tps, T):
        q_ = {n: t['r'][n].copy() for n in ORDRE}; vers(t, G_, ss(x, .19, .35), .05)
        t['r'].update(q_)                                                       # seules les jambes reviennent : la lame remonte par le haut, a plat devant le retour se lirait comme un second coup                      # les jambes finissent dans la garde
    cuire('Frappe', T); p = traj('Weapon.R', len(T)); an = []
    for i in range(len(T)):
        sc.frame_set(i); m = RIG.matrix_world @ rep('Weapon.R').matrix; b = m @ Vector((0, 1.0, 0)); an.append((round(tps[i], 3), round(math.degrees(math.atan2(b.x, -b.y))), round(b.z, 2), round(math.hypot(b.x, b.y), 2)))
    ep = []
    for x in (0, 2, 4, 5, 6, 8, 10, 14, 21): sc.frame_set(x); d = rep('UpperArm.L').head - rep('UpperArm.R').head; ep.append((round(x / 60, 3), round(-math.degrees(math.atan2(d.y, d.x)))))
    print('VERIF frappe, angle des epaules pour HeroMotion (temps, degres Unity) :', ep)
    print('VERIF frappe (temps, angle de la pointe, hauteur, distance) :', an); planche('frappe', [0, 4, 6, 8, 10, 15], True)
# ------------------------------------------------------------------ dash, sort, chute, mort : temps du jeu -> fraction du clip source
SRC = {}
def source(f):
    if f not in SRC: SRC[f] = charge(f)
    return SRC[f]
def tire(f, clip, CLE, dur):
    S = source(f); n0, n1 = bpy.data.actions[clip].frame_range; tps = [min(dur, i / 60) for i in range(int(round(dur * 60)) + 1)]
    return tps, lire(S, clip, [(n0 + (n1 - n0) * float(np.interp(x, *zip(*CLE)))) * 24 / sc.render.fps for x in tps])
def bas(n):
    r = []
    for i in range(n): sc.frame_set(i); r.append(min(co_(CH.evaluated_get(bpy.context.evaluated_depsgraph_get()))[:, 2]))
    return r
if 'dash' in QUOI:                                                             # glissade fendue : 0,15 s de dash, puis 0,15 s de reprise
    tps, T = tire('UAL2_Standard_RM.glb', 'Sword_Dash', [(0, .1), (.03, .22), (.07, .32), (.15, .5), (.22, .58), (.30, .62)], .30); G_ = lire_garde()
    for x, t in zip(tps, T):
        y = ss(x, 0, .05) * (1 - ss(x, .15, .30))                                 # plus bas et plus etire pendant le dash
        t['h'].z -= .12 * y
        for n in ('Spine', 'Chest'): t['r'][n] = Quaternion((1, 0, 0), radians(10 * y)) @ t['r'][n]
        v = ss(x, .03, .17)                                                       # la glissade vit : les bras trainent puis reviennent, le buste se redresse
        for n in ('UpperArm.R', 'LowerArm.R', 'Hand.R'): t['r'][n] = Quaternion((1, 0, 0), radians(-24 * v)) @ t['r'][n]
        for n in ('UpperArm.L', 'LowerArm.L', 'Hand.L'): t['r'][n] = Quaternion((1, 0, 0), radians(20 * v)) @ t['r'][n]
        for n in ('Chest', 'Neck', 'Head'): t['r'][n] = Quaternion((1, 0, 0), radians(-9 * v)) @ t['r'][n]
        vers(t, G_, ss(x, .14, .30), .06)
    cuire('Dash', T); z = bas(len(T)); h = [round((RIG.matrix_world @ rep('Head').head).z, 2) for i in range(1) for _ in [sc.frame_set(9)]]
    print('VERIF dash : images', len(T), ', pied le plus bas min / max', round(min(z), 3), round(max(z), 3), ', tete a 0,15 s', h); planche('dash', [0, 2, 4, 9, 13, 18], True)
if 'sort' in QUOI:                                                             # le tir part a 0 : la main est deja tendue, puis recul et retour
    tps, T = tire('UAL1_Standard_RM.glb', 'Spell_Simple_Shoot', [(0, 0), (.06, .25), (.2, .6), (.4, 1)], .4)
    LB = {n: amplifie(T, n, p, 2.2) for n, p in (('UpperArm.L', 'Chest'), ('LowerArm.L', 'UpperArm.L'), ('UpperArm.R', 'Chest'), ('LowerArm.R', 'UpperArm.R'))}
    for i, t in enumerate(T):
        for c in ('.L', '.R'): hd = t['r']['LowerArm' + c].inverted() @ t['r']['Hand' + c]; t['r']['UpperArm' + c] = t['r']['Chest'] @ LB['UpperArm' + c][i]; t['r']['LowerArm' + c] = t['r']['UpperArm' + c] @ LB['LowerArm' + c][i]; t['r']['Hand' + c] = t['r']['LowerArm' + c] @ hd
    cuire('Sort', T); sc.frame_set(0); print('VERIF sort : images', len(T), ', main gauche / droite en avant (m)', round(-(RIG.matrix_world @ rep('Hand.L').head).y, 2), round(-(RIG.matrix_world @ rep('Hand.R').head).y, 2))
    planche('sort', [0, 4, 8, 12, 18, 24], False)
if 'chute' in QUOI:                                                            # perd pied : bras en l'air, puis tient la pose
    tps, T = tire('UAL2_Standard_RM.glb', 'Hit_Knockback', [(0, .04), (.12, .2), (.3, .36), (.5, .41), (.9, .45)], .9); G_ = lire_garde()
    for x, t in zip(tps, T): t['h'].z += .15 * ss(x, .05, .3)                  # les pieds quittent le sol
    for x, t in zip(tps, T):                                                   # il se debat tant qu'il tombe
        a = ss(x, .15, .35)
        for c, s_ in (('.L', 0), ('.R', pi * .8)):
            w = 2 * pi * 2.4 * x + s_
            for n in ('UpperArm', 'LowerArm', 'Hand'): t['r'][n + c] = Quaternion((1, 0, 0), radians(24 * a * sin(w + (.5 if n != 'UpperArm' else 0)))) @ t['r'][n + c]
            t['p' + c] += Vector((0, -.12 * cos(w), .09 * sin(w))) * a
        vers(t, G_, 1 - ss(x, -.03, .12))
    lisse(T, list(ORDRE) + ['p.L', 'p.R', 'g.L', 'g.R', 'h'], 6, len(T) - 1, 2)
    cuire('Chute', T); print('VERIF chute : images', len(T)); planche('chute', [0, 6, 14, 24, 38, 54], True)
if 'mort' in QUOI:                                                             # tombe sur le dos, reste au sol
    tps, T = tire('UAL1_Standard_RM.glb', 'Death01', [(0, .03), (.08, .12), (.28, .29), (.40, .37), (.54, .45), (.72, .53), (1.0, .6)], 1.0); G_ = lire_garde()
    for x, t in zip(tps, T):
        e = ss(x, .22, .34) * (1 - ss(x, .5, .7))                              # les bras s'ecartent, ils ne traversent plus les jambes
        for c, s_ in (('.L', 1), ('.R', -1)):
            for n in ('UpperArm', 'LowerArm', 'Hand'): t['r'][n + c] = Quaternion((0, 1, 0), radians(-22 * e * s_)) @ t['r'][n + c]
        vers(t, G_, 1 - ss(x, -.03, .10))
    lisse(T, list(ORDRE) + JAMBES + ['p.L', 'p.R', 'g.L', 'g.R', 'h'], 4, len(T) - 1, 3)
    cuire('Mort', T); z = bas(len(T))
    for i, t in enumerate(T): t['h'].z += max(0, -.012 - z[i])                  # le dos se pose sur le sol, il ne s'y enfonce pas
    for i, t in enumerate(T):
        for c in ('.L', '.R'): t['p' + c].z += max(0, -.012 - z[i])
    cuire('Mort', T); z = bas(len(T)); print('VERIF mort : images', len(T), ', point le plus bas a la fin', round(z[-1], 3), ', hauteur du corps a la fin', round(max(co_(CH.evaluated_get(bpy.context.evaluated_depsgraph_get()))[:, 2]), 2))
    planche('mort', [0, 6, 15, 24, 36, 60], True)
# ------------------------------------------------------------------ essai brut : VOIR=fichier:clip,... montre 8 poses sans retouche
if 'voir' in QUOI:
    sc.render.resolution_x = sc.render.resolution_y = 300; LA.hide_render = True; vus = {}
    for paire in os.environ['VOIR'].split(','):
        f, clip = paire.split(':')
        if f not in vus: vus[f] = charge(f)
        a = bpy.data.actions[clip]; n0, n1 = a.frame_range; T = lire(vus[f], clip, [(n0 + (n1 - n0) * i / 7) * 24 / sc.render.fps for i in range(8)])
        for k, t in enumerate(T): poser(t); rendu(f"voir_{clip}_c{k}", 90, 5, (0, -.3, .8), 85); rendu(f"voir_{clip}_j{k}", 25, 50, (0, -.3, .6), 85)
