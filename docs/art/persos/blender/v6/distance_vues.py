"""Relit les FBX livres dans une scene vide, pose l'arme dans la main comme Unity, mesure, et rend les vues (jeu et cote).
blender -b --factory-startup -P distance_vues.py -- <dossier des fbx> <dossier des images> <clip>[,<clip>] [avant] [mesures | film | images | pas=N] [silhouette] [vue=c]   (images : sans les traversees, plus rapide)
avant : anciens clips (l'arme est tenue a plat, comme HeroWeapon.cs le faisait en garde et au tir)."""
import bpy, os, sys, math, json
import numpy as np
from math import radians, degrees, sin, cos, pi
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
ICI = os.path.dirname(os.path.abspath(__file__)); BL = os.path.dirname(ICI); A_ = sys.argv[sys.argv.index('--') + 1:]; DOS, OUT, CLIPS = A_[:3]; OPT = A_[3:]; AVANT = 'avant' in OPT; os.makedirs(OUT, exist_ok=True)
sys.dont_write_bytecode = True; sys.path.insert(0, ICI); import distance_reperes as DR
VERS = Matrix.Rotation(-pi / 2, 4, 'X'); ct = open(os.path.join(BL, 'controle.py'), encoding='utf8').read(); EXP = os.path.join(os.path.dirname(BL), 'export')
def arme_de(c): return next(a for a in ('arc', 'arbalete', 'disque') if c.endswith(a) or DR.ARME_DE.get(c) == a)
PIECES = {'arc': ['Arc', 'Arc_Corde', 'Arc_Fleche'], 'arbalete': ['Arbalete', 'Arbalete_Corde', 'Arbalete_Carreau0', 'Arbalete_Carreau1', 'Arbalete_Carreau2'], 'disque': ['Disque']}
def zone(n): n = n.lower(); return 'tete' if 'head' in n or 'neck' in n else 'jambes' if any(k in n for k in ('leg', 'foot', 'toe')) else ('brasG' if n.endswith('.l') else 'brasD') if any(k in n for k in ('arm', 'hand', 'thumb', 'finger', 'weapon', 'shoulder')) else 'tissu' if n.startswith(('pan', 'bout')) else 'tronc'
for CLIP in CLIPS.split(','):
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; GARDE = CLIP.startswith('garde'); fps = sc.render.fps = 30 if GARDE else 60; BOUCLE = CLIP.startswith(('garde', 'course')); ARME = OPT[OPT.index('avant') + 1] if AVANT and BOUCLE else arme_de(CLIP)
    f_ = CLIP.split('-')[0] if AVANT and BOUCLE else CLIP; bpy.ops.import_scene.fbx(filepath=os.path.join(DOS, f'heros-homme-{f_}.fbx')); R = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); H = max((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
    kc = H.data.materials.find('contour')                                       # anciens FBX : coque de contour cuite dans le maillage, a retirer
    if kc >= 0: import bmesh; bm = bmesh.new(); bm.from_mesh(H.data); bmesh.ops.delete(bm, geom=[q for q in bm.faces if q.material_index == kc], context='FACES'); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS'); bm.to_mesh(H.data); bm.free()
    f0, f1 = map(int, R.animation_data.action.frame_range); F = list(range(f0, f1 + 1)); n = len(F)
    with bpy.data.libraries.load(os.path.join(BL, '..', '..', 'armes', 'blender', 'armes.blend')) as (s, d): d.objects = list(PIECES[ARME])
    OB = {o.name: o for o in d.objects}; [sc.collection.objects.link(o) for o in OB.values()]; TEN = Matrix() if AVANT and not BOUCLE and ARME == 'arc' else DR.TENUE[ARME]
    CORDE = [v.co.copy() for v in OB['Arc_Corde'].data.vertices] if ARME == 'arc' else None; LACHE = DR.LACHE.get(CLIP)
    def main(): m = R.matrix_world @ R.pose.bones['Weapon.R'].matrix; return Matrix.Translation(m.translation) @ m.to_3x3().normalized().to_4x4() @ VERS
    def pose(f):
        sc.frame_set(f); m = main() @ TEN; t = (f - f0) / fps
        if AVANT and BOUCLE and ARME != 'disque' and CLIP.startswith('garde'): m = Matrix.Translation(m.translation) @ Matrix.Rotation(-pi / 2, 4, 'Z')
        for o in OB.values(): o.matrix_world = m
        if ARME == 'arc':
            p = DR.corde(t) if CLIP == 'arc' else -1; OB['Arc_Fleche'].hide_render = p < 0; OB['Arc_Fleche'].matrix_world = m @ Matrix.Translation((-max(0, p), 0, 0))
            for v, q in zip(OB['Arc_Corde'].data.vertices, CORDE): v.co = q - Vector((max(0, p), 0, 0)) if abs(q.z) < .1 else q
        if ARME == 'disque': OB['Disque'].hide_render = (CLIP == 'disque' and t > LACHE + 1e-3) or (CLIP == 'rattrape' and t < LACHE - 1e-3)
        if CLIP == 'arbalete': OB['Arbalete_Carreau0'].hide_render = t >= LACHE - 1e-3
        if CLIP == 'recharge':
            for i, x in enumerate(DR.CARREAUX): OB[f'Arbalete_Carreau{i}'].hide_render = t < x
        return m
    # ------------------------------------------------ mesures
    OS = ['Hips', 'Spine', 'Chest', 'Head', 'UpperArm.L', 'LowerArm.L', 'Hand.L', 'UpperArm.R', 'LowerArm.R', 'Hand.R', 'UpperLeg.L', 'LowerLeg.L', 'Foot.L', 'UpperLeg.R', 'LowerLeg.R', 'Foot.R']; BU = []; Q = {o: [] for o in OS}; P = {o: [] for o in ('Head', 'Toes.L', 'Toes.R', 'Hips')}; tr = {}; bas = []; LAC = {'Hips': [], 'Chest': [], 'Head': []}; EC = []; COUCHE = []; SOL = {}
    NG = {g.index: g.name for g in H.vertex_groups}; VZ = [zone(NG[max(v.groups, key=lambda g: g.weight).group]) if v.groups else 'tronc' for v in H.data.vertices]; POLY = [tuple(p.vertices) for p in H.data.polygons]; FA = {z: [t for t in POLY if VZ[t[0]] == z] for z in ('tete', 'jambes', 'tronc', 'brasG')}
    def fam(v): return max(H.data.vertices[v].groups, key=lambda g: g.weight).group
    AB = {c: [t for t in POLY if NG[fam(t[0])] in ('LowerArm' + c, 'Hand' + c, 'Fingers1' + c, 'Fingers2' + c)] for c in ('.L', '.R')}; rep0 = {o: (R.matrix_world @ R.data.bones[o].matrix_local).to_3x3().normalized() for o in LAC}; GEO = [([v.co.copy() for v in OB[p].data.vertices], [tuple(q.vertices) for q in OB[p].data.polygons]) for p in PIECES[ARME] if p in ('Arc', 'Arbalete', 'Disque')]
    mx = H.matrix_world
    for f in F:
        m = pose(f); i = f - f0; W = R.matrix_world; b_ = m.to_3x3() @ Vector((0, 0, 1)); COUCHE.append((round(degrees(math.asin(max(-1, min(1, b_.z))))), round(degrees(math.atan2(b_.y, b_.x)))))
        for o in OS: Q[o].append((W @ R.pose.bones[o].matrix).to_3x3().normalized().to_quaternion())
        for o in P: P[o].append(W @ R.pose.bones[o].head)
        for o in LAC: v = (W @ R.pose.bones[o].matrix).to_3x3().normalized() @ rep0[o].inverted() @ Vector((0, -1, 0)); LAC[o].append(degrees(math.atan2(v.x, -v.y)))
        # buste : ligne bassin-cou, vers la cible (+ = avant) et vers sa droite ; epaule droite basse (+) ; angles propres du bassin et du haut du buste ; tete
        p_ = lambda b: W @ R.pose.bones[b].head; L_ = p_('Neck') - p_('Hips'); e_ = p_('UpperArm.L') - p_('UpperArm.R'); inc = lambda b: (W @ R.pose.bones[b].matrix).to_3x3().normalized() @ rep0[b].inverted() @ Vector((0, 0, 1))
        BU.append((degrees(math.atan2(-L_.y, L_.z)), degrees(math.atan2(-L_.x, L_.z)), degrees(math.asin(e_.z / e_.length)), *(degrees(math.atan2(-inc(b).y, inc(b).z)) for b in ('Hips', 'Chest')), degrees(inc('Chest').angle(Vector((0, 0, 1)))), *(100 * x for x in p_('Head'))))
        hl = W @ R.pose.bones['Hand.L'].matrix; hl = Matrix.Translation(hl.translation) @ hl.to_3x3().normalized().to_4x4(); c_ = DR.contact(CLIP, i / fps) if not AVANT else None
        if c_: EC.append(((hl @ Vector(DR.PAUME_L)) - m @ Vector(c_)).length * 100)
        if 'images' in OPT or n > 40 and i % 2 and 'fin' not in OPT: continue                       # une image sur deux suffit pour les traversees
        e = H.evaluated_get(bpy.context.evaluated_depsgraph_get()); co = np.empty(len(e.data.vertices) * 3, 'f'); e.data.vertices.foreach_get('co', co); co = co.reshape(-1, 3) @ np.array(mx.to_3x3()).T + np.array(mx.translation); bas.append(float(co[:, 2].min())); co = [Vector(x) for x in co.tolist()]
        B = {z: BVHTree.FromPolygons(co, t) for z, t in FA.items()}; cache = OB[PIECES[ARME][0]].hide_render
        for v, fa in GEO:
            w = [m @ x for x in v]; T = BVHTree.FromPolygons(w, fa); z = min(x.z for x in w)
            if cache: continue
            if z < 0: SOL[i] = round(z * 100)
            for k in B:
                nb = len(T.overlap(B[k]))
                if nb and not (k == 'brasG' and c_): tr.setdefault('arme/' + k, {})[i] = nb
        for c, t in AB.items():
            b = BVHTree.FromPolygons(co, t)
            for k in ('tete', 'jambes', 'tronc'):
                nb = len(b.overlap(B[k]))
                if nb: tr.setdefault('avant-bras' + c + '/' + k, {})[i] = nb
    rot = lambda q: [Vector((a.inverted() @ (b if a.dot(b) > 0 else -b)).to_exponential_map()) * 180 / pi for a, b in zip(q, q[1:])]; sac = []
    for o in OS:
        w = rot(Q[o]); c = [((b - a).length, i + 1) for i, (a, b) in enumerate(zip(w, w[1:]))]; sac.append((round(max(c)[0], 1), o, max(c)[1]))
    print('MESURE', CLIP, 'AVANT' if AVANT else '', n, 'images', round((n - 1) / fps, 4), 's ; a-coups deg/image2', sorted(sac, reverse=True)[:4])
    lac = {o: [round(x) for x in l] for o, l in LAC.items()}; print('  lacet (gauche +) min/max', {o: (min(l), max(l)) for o, l in lac.items()}, '; ecart buste-bassin', (min(a - b for a, b in zip(lac['Chest'], lac['Hips'])), max(a - b for a, b in zip(lac['Chest'], lac['Hips']))))
    if ARME == 'arc': print('  branches de l arc : pente deg', [c[0] for c in COUCHE][::1 if n < 40 else 5], 'cap deg', (min(c[1] for c in COUCHE), max(c[1] for c in COUCHE)) if BOUCLE else '')
    if BOUCLE: print('  boucle : ecart de pose deg', round(max(degrees(Q[o][0].rotation_difference(Q[o][-1]).angle) for o in OS), 3), 'ecart de vitesse deg/image', round(max((rot(Q[o])[0] - rot(Q[o])[-1]).length for o in OS), 2))
    for c in 'LR':
        t = P['Toes.' + c]; z0 = min(x.z for x in t)
        if CLIP.startswith('course'):
            po = [i for i in range(n - 1) if max(t[i - 1].z if i else t[-2].z, t[i].z, t[i + 1].z) < z0 + .02]; v = [(t[i + 1].y - (t[i - 1] if i else t[-2]).y) * fps / 2 for i in po]; print('  pied', c, 'pose images', po[0], '-', po[-1], len(po), 'vitesse', round(float(np.mean(v)), 2), 'm/s, glissement moyen', round(float(np.mean([abs(x - DR.V_COURSE) for x in v])), 2))
        else: g = [math.hypot(b.x - a.x, b.y - a.y) * 100 for a, b in zip(t, t[1:])]; print('  pied', c, 'plante : glisse max cm/image', round(max(g), 2), 'total cm', round(sum(g), 1), 'leve max cm', round((max(x.z for x in t) - z0) * 100, 1))
    print('  tete z', round(min(x.z for x in P['Head']), 2), round(max(x.z for x in P['Head']), 2), '; bassin parcours cm', [round((max(getattr(x, a) for x in P['Hips']) - min(getattr(x, a) for x in P['Hips'])) * 100, 1) for a in 'xyz'], '; point bas cm', *(round(f_(bas) * 100, 1) for f_ in (min, max) if bas), '; main gauche-arme cm max', round(max(EC), 2) if EC else '-', f'({len(EC)} images)')
    print('  traverse', {k: f'{len(v)} im. {min(v)}-{max(v)} max {max(v.values())}' for k, v in tr.items()} or 'rien', '; sous le sol', SOL or 'non')
    bz = list(zip(*BU)); mm = lambda i: f'{min(bz[i]):.0f} a {max(bz[i]):.0f}'; te = [Vector(b[6:9]) for b in BU]
    print('  buste vers la cible', mm(0), '; vers sa droite', mm(1), '; epaule droite basse', mm(2), '; bassin', mm(3), '; haut du buste', mm(4), '; inclinaison totale', mm(5), '; courbure max', round(max(abs(a - b) for a, b in zip(bz[3], bz[4]))), '; tete cm : voyage', round(max((a - b).length for a in te for b in te)), 'avant/arriere', round(max(bz[7]) - min(bz[7])), 'haut/bas', round(max(bz[8]) - min(bz[8])))
    if 'detail' in OPT: print('  t cible droite epaule bassin haut total tete(avance hauteur)', *(f'\n   {i / fps:.3f} ' + ' '.join(f'{x:4.0f}' for x in b[:6]) + f' {-b[7]:4.0f} {b[8]:4.0f}' for i, b in enumerate(BU) if i % (1 if n < 30 else 4) == 0))
    if 'mesures' in OPT: continue
    # ------------------------------------------------ images
    exec(ct[ct.index('# look proche'):ct.index('def rot(')])
    gm = bpy.data.meshes.new('sol'); gm.from_pydata([(-3, -3, 0), (3, -3, 0), (3, 3, 0), (-3, 3, 0)], [], [(0, 1, 2, 3)]); gs = bpy.data.objects.new('sol', gm); sc.collection.objects.link(gs); mt = bpy.data.materials.new('sol'); mt.use_nodes = True; next(x for x in mt.node_tree.nodes if x.type == 'BSDF_PRINCIPLED').inputs[0].default_value = (.20, .19, .27, 1); gm.materials.append(mt)
    n = len(F); sc.eevee.taa_render_samples = 4; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 90; T_ = 300 if 'film' not in OPT else 480; sc.render.resolution_x = sc.render.resolution_y = T_; cam.data.lens = 96 if ARME == 'arbalete' else 80; next(x for x in sc.world.node_tree.nodes if x.type == 'BACKGROUND').inputs[0].default_value = (.16, .15, .2, 1)
    if 'silhouette' in OPT:                                                       # corps plein noir, arme grise, fond clair
        def uni(nm, c): q_ = bpy.data.materials.new(nm); q_.use_nodes = True; t_ = q_.node_tree; t_.nodes.clear(); a_, b_ = t_.nodes.new('ShaderNodeEmission'), t_.nodes.new('ShaderNodeOutputMaterial'); a_.inputs[0].default_value = (*c, 1); t_.links.new(a_.outputs[0], b_.inputs[0]); return q_
        H.modifiers.remove(H.modifiers['c'])
        for o, q_ in [(H, uni('noir', (.004, .004, .006)))] + [(o, uni('gris', (.16, .10, .06))) for o in OB.values()] + [(gs, uni('fond', (.55, .55, .58)))]: o.data.materials.clear(); o.data.materials.append(q_)
        next(x for x in sc.world.node_tree.nodes if x.type == 'BACKGROUND').inputs[0].default_value = (.72, .72, .75, 1)
    VUES = {'j': (25, 50), 'c': (90, 5)} if 'dos' not in OPT else {'d': (205, 50), 'f': (-40, 8)}
    VUES = {v: x for v, x in VUES.items() if not any(o.startswith('vue=') and v not in o[4:] for o in OPT)}
    pas = next((int(o[4:]) for o in OPT if o.startswith('pas=')), 1); IM = F[::1] if 'film' in OPT else [F[round(i * (n - 1) / 11)] for i in range(12)] if pas == 1 else F[::pas]
    for v, (az, el) in VUES.items():
        A, E = radians(az), radians(el); u = Vector((sin(A) * cos(E), -cos(A) * cos(E), sin(E))); cam.location = Vector((0, -.16, .96)) + u * 5.6; cam.rotation_euler = u.to_track_quat('Z', 'Y').to_euler(); so.rotation_euler = (Matrix.Rotation(A, 3, 'Z') @ Vector((-.55, -.62, .74))).to_track_quat('Z', 'Y').to_euler()
        for k, f in enumerate(IM): pose(f); sc.render.filepath = f"{OUT}/{'avant_' if AVANT else ''}{CLIP}{'_' + ARME if AVANT else ''}_{v}{k:03d}.jpg"; bpy.ops.render.render(write_still=True)
