"""Les armes de armes.blend dans la main du perso : traversees du corps et du sol, sur garde, course, frappe et dash.
blender -b --factory-startup -P controle_armes.py -- <dossier> [cherche [armes...] | jeu] [blend=<fichier>]
cherche : essaie des inclinaisons dans la main (penche.txt doit etre vide au moment de lancer armes.py). Sinon : verifie toutes les images et rend les planches."""
import bpy, os, sys, math
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
ICI = os.path.dirname(os.path.abspath(__file__)); ARG = sys.argv[sys.argv.index('--') + 1:]; OUT = ARG[0]; CHERCHE = 'cherche' in ARG; SEULES = [a for a in ARG[1:] if a != 'cherche']; os.makedirs(OUT, exist_ok=True)
PERSO = os.path.join(ICI, '..', '..', 'persos'); bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
ARMES = {'epee-lourde': ['EpeeLourde'], 'dague': ['Dague'], 'lance': ['Lance'], 'arc': ['Arc', 'Arc_Corde', 'Arc_Fleche'], 'arbalete': ['Arbalete', 'Arbalete_Corde', 'Arbalete_Carreau0', 'Arbalete_Carreau1', 'Arbalete_Carreau2'], 'disque': ['Disque']}
LIB = next((a[6:] for a in ARG if a.startswith('blend=')), os.path.join(ICI, 'armes.blend'))
DANS_UNITY = {'arc': (-30, 30), 'disque': (10, -30)}                   # inclinaisons posees par HeroWeapon.cs (arc : seulement en course)
with bpy.data.libraries.load(LIB) as (src, dst): dst.objects = [n for l in ARMES.values() for n in l]
OB = {o.name: o for o in dst.objects}
VERS_OS = Matrix.Rotation(-math.pi / 2, 4, 'X')                       # +Z de l'arme -> +Y de l'os
def zone(n): n = n.lower(); return 'tete' if 'head' in n or 'neck' in n else 'jambes' if any(k in n for k in ('leg', 'foot', 'toe')) else 'main' if n.endswith('.r') and any(k in n for k in ('hand', 'thumb', 'finger', 'weapon', 'lowerarm')) else 'bras' if any(k in n for k in ('arm', 'hand', 'thumb', 'finger')) else 'tronc'
RIG = {}
for nom in ('garde', 'course', 'frappe', 'dash'):                      # chaque FBX apporte son perso anime
    av = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(PERSO, 'export', f'heros-homme-{nom}.fbx')); n = [o for o in bpy.data.objects if o not in av]
    A = next(o for o in n if o.type == 'ARMATURE'); B = max((o for o in n if o.type == 'MESH'), key=lambda o: len(o.data.vertices)); RIG[nom] = (A, B, tuple(map(int, A.animation_data.action.frame_range)))
VISE = ('arc', 'arbalete')                                             # dans le jeu, au repos et au tir : pointees vers la visee, pas suivant le poing
AIM = Matrix(((0, 1, 0, 0), (-1, 0, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1)))     # +X de l'arme vers l'avant du perso (-Y), +Z vers le haut
def base(A): m = A.matrix_world @ A.pose.bones['Weapon.R'].matrix; return Matrix.Translation(m.translation) @ m.to_3x3().normalized().to_4x4()
B0 = RIG['garde'][1]; NG = {g.index: g.name for g in B0.vertex_groups}
VZ = [zone(NG[max(v.groups, key=lambda g: g.weight).group]) if v.groups else 'tronc' for v in B0.data.vertices]; FZ = [VZ[p.vertices[0]] for p in B0.data.polygons]; FG = [i for i, z in enumerate(FZ) if z != 'main']
if 'jeu' in ARG:
    # taille du jeu : 62 pixels par metre, camera a 50 degres ; en couleur sur le sol de la rue, puis en aplat noir
    with bpy.data.libraries.load(os.path.join(ICI, 'epee-legere.blend')) as (src, dst): dst.objects = ['EpeeLegere']
    OB['EpeeLegere'] = dst.objects[0]; TOUT = {'epee-legere': ['EpeeLegere'], **ARMES}; N = 176
    for o in OB.values(): sc.collection.objects.link(o)
    bpy.ops.mesh.primitive_plane_add(size=30); sol = bpy.context.object; ms = bpy.data.materials.new('sol'); ms.use_nodes = True; next(n for n in ms.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs[0].default_value = (.30, .25, .45, 1); sol.data.materials.append(ms)
    w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.5, .5, .62, 1); bg.inputs[1].default_value = .75
    so = bpy.data.objects.new('S', bpy.data.lights.new('S', 'SUN')); so.data.energy = 2.6; so.rotation_euler = (math.radians(45), 0, math.radians(35)); sc.collection.objects.link(so)
    cam = bpy.data.objects.new('C', bpy.data.cameras.new('C')); cam.data.type = 'ORTHO'; cam.data.ortho_scale = N / 62; sc.collection.objects.link(cam); sc.camera = cam; sc.render.resolution_x = sc.render.resolution_y = N
    for m in bpy.data.materials:
        if m.name.startswith('Joueur'): bs = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); [m.node_tree.links.remove(x) for x in list(bs.inputs[0].links)]; bs.inputs[0].default_value = (.044, .212, .745, 1)
    for i in bpy.data.images:
        if 'couleurs' in i.filepath: i.filepath = os.path.join(ICI, '..', 'export', bpy.path.basename(i.filepath)); i.reload()
    tex = bpy.data.images.load(os.path.join(PERSO, 'export', 'heros-homme-couleur.png')); tex.alpha_mode = 'CHANNEL_PACKED'
    for A, B, _ in RIG.values():
        for m in B.data.materials: m.use_nodes = True; q = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = tex; m.node_tree.links.new(t.outputs[0], q.inputs[0])
    for m in bpy.data.materials:                                       # l'alpha de la texture du heros est un masque, pas une transparence
        for q in [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'] if m.node_tree else []: [m.node_tree.links.remove(x) for x in list(q.inputs['Alpha'].links)]; q.inputs['Alpha'].default_value = 1
    sc.view_settings.view_transform = 'Standard'
    for j, (an, f, az) in enumerate((('garde', 1, 30), ('garde', 1, -50), ('course', 1, 30))):
        sc.frame_set(f); A = RIG[an][0]; m0 = base(A) @ VERS_OS
        for k, (_, b, _) in RIG.items(): b.hide_render = k != an
        sol.location.z = -.02
        e = math.radians(50); a_ = math.radians(az); d = Vector((math.sin(a_) * math.cos(e), -math.cos(a_) * math.cos(e), math.sin(e))); cam.location = Vector((0, 0, .95)) + d * 12; cam.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
        for nom, l in TOUT.items():
            m = m0
            if nom in VISE and an == 'garde': m = Matrix.Translation(m0.translation) @ AIM
            elif nom in DANS_UNITY: a, b = DANS_UNITY[nom]; m = m0 @ Matrix.Rotation(math.radians(b), 4, 'Y') @ Matrix.Rotation(math.radians(a), 4, 'X')
            for o in OB.values(): o.hide_render = o.name not in l or o.name == 'Arc_Fleche'; o.matrix_world = m
            for mode in ('couleur', 'noir'):
                sol.hide_render = mode == 'noir'; sc.render.engine = 'BLENDER_EEVEE' if mode == 'couleur' else 'BLENDER_WORKBENCH'; sc.render.film_transparent = mode == 'noir'
                sh = sc.display.shading; sh.light = 'FLAT'; sh.color_type = 'SINGLE'; sh.single_color = (0, 0, 0)
                sc.render.filepath = os.path.join(OUT, f'{mode}-{j}-{nom}.png'); bpy.ops.render.render(write_still=True)
    sys.exit()
IMG = []                                                               # par image : corps dans le repere de l'arme
for nom, (A, B, (f0, f1)) in RIG.items():
    for f in range(f0, f1 + 1, 3 if CHERCHE else 1):
        sc.frame_set(f); m = base(A) @ VERS_OS; e = B.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = e.to_mesh(); T = Matrix.Translation(m.translation) @ AIM
        for n2, m2 in ((nom, m), ('vise', T)) if nom == 'garde' else ((nom, m),):
            mw = m2.inverted() @ B.matrix_world; IMG.append((n2, f, BVHTree.FromPolygons([mw @ v.co for v in me.vertices], [tuple(B.data.polygons[i].vertices) for i in FG]), m2))
        e.to_mesh_clear()
print('IMAGES', len(IMG), 'taille du perso', round(max((B0.matrix_world @ v.co).z for v in B0.data.vertices), 2))
def essai(objs, a=0, b=0, arme=''):
    R = Matrix.Rotation(math.radians(b), 4, 'Y') @ Matrix.Rotation(math.radians(a), 4, 'X'); T = []; P = []
    for o in objs: v = [R @ x.co for x in o.data.vertices]; T.append(BVHTree.FromPolygons(v, [tuple(p.vertices) for p in o.data.polygons])); P += v
    r = {}
    for nom, f, t, m in IMG:
        if nom in (('garde', 'frappe') if arme in VISE else ('vise',)) or (arme == 'disque' and nom == 'frappe' and f > 3): continue     # le disque est parti
        z = {FZ[FG[i]] for w in T for i, _ in t.overlap(w)}; bas = min((m @ p).z for p in P[::3])
        if bas < -.03: z.add('sol')
        for k in z: r.setdefault((nom, k), []).append(f)
    return r
if CHERCHE:
    for nom, l in ARMES.items():
        if SEULES and nom not in SEULES: continue
        l = [n for n in l if n != 'Arc_Fleche']; PAS = 10          # on ne court pas avec une fleche encochee
        # une image a la tete compte plus qu'une au bras
        POIDS = {'tete': 3, 'tronc': 2, 'jambes': 2, 'sol': 1.5, 'bras': 1}; S = {}
        for a in range(-40, 41, PAS):
            for b in range(-30, 31, PAS): S[a, b] = essai([OB[n] for n in l], a, b, nom)
        note = lambda r: sum(POIDS[k[1]] * len(f) for k, f in r.items())
        for (a, b), r in sorted(S.items(), key=lambda q: note(q[1]) + (abs(q[0][0]) + abs(q[0][1])) * .03)[:4]: print('ESSAI', nom, a, b, round(note(r), 1), {f'{k[0]}/{k[1]}': len(f) for k, f in r.items()})
        if nom in VISE:
            for q in range(-60, 61, 15): r = essai([OB[n] for n in l], q, 0, nom); print('VISE', nom, q, {k[1]: len(f) for k, f in r.items() if k[0] == 'vise'})
            for (a, b), r in sorted(S.items(), key=lambda q: sum(POIDS[k[1]] * len(f) for k, f in q[1].items() if k[0] != 'vise') + (abs(q[0][0]) + abs(q[0][1])) * .03)[:4]: print('COURSE', nom, a, b, {f'{k[0]}/{k[1]}': len(f) for k, f in r.items() if k[0] != 'vise'})
        print('DROIT', nom, round(note(S[0, 0]), 1), {f'{k[0]}/{k[1]}': len(f) for k, f in S[0, 0].items()})
    sys.exit()
for nom, l in ARMES.items(): r = essai([OB[n] for n in l if n != 'Arc_Fleche'], a=DANS_UNITY.get(nom, (0, 0))[0], b=DANS_UNITY.get(nom, (0, 0))[1], arme=nom); print('TRAVERSE', nom, {f'{k[0]}/{k[1]}': (len(f), f[0], f[-1]) for k, f in r.items()} or 'rien')
# ---- planches : garde de cote, garde, course et frappe en vue du jeu
sc.render.engine = 'BLENDER_EEVEE'; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x = sc.render.resolution_y = 420
w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.105, .091, .162, 1); bg.inputs[1].default_value = 1
so = bpy.data.objects.new('S', bpy.data.lights.new('S', 'SUN')); so.data.energy = 5; so.rotation_euler = (math.radians(45), 0, math.radians(35)); sc.collection.objects.link(so)
cam = bpy.data.objects.new('C', bpy.data.cameras.new('C')); cam.data.type = 'ORTHO'; cam.data.ortho_scale = 3.3; sc.collection.objects.link(cam); sc.camera = cam
bs = next(n for n in bpy.data.materials['Joueur'].node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); [bpy.data.materials['Joueur'].node_tree.links.remove(x) for x in list(bs.inputs[0].links)]; bs.inputs[0].default_value = (.044, .212, .745, 1)
tex = bpy.data.images.load(os.path.join(PERSO, 'export', 'heros-homme-couleur.png'))
for A, B, _ in RIG.values():
    for m in B.data.materials:
        m.use_nodes = True; q = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = tex; m.node_tree.links.new(t.outputs[0], q.inputs[0])
for o in OB.values(): sc.collection.objects.link(o)
VUES = [('garde', 1, 90, 5), ('garde', 1, 30, 50), ('course', 1, 30, 50), ('course', 29, 30, 50), ('frappe', 7, 30, 50)]
for nom, l in ARMES.items():
    for i, (an, f, az, el) in enumerate(VUES):
        sc.frame_set(f); A, B, _ = RIG[an]; m = base(A) @ VERS_OS
        for k, (_, b, _) in RIG.items(): b.hide_render = k != an
        for o in OB.values(): o.hide_render = o.name not in l; o.matrix_world = m
        az, el = math.radians(az), math.radians(el); c = Vector((0, 0, 1.05)); d = Vector((math.sin(az) * math.cos(el), -math.cos(az) * math.cos(el), math.sin(el))); cam.location = c + d * 12; cam.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(OUT, f'main-{nom}-{i}.png'); bpy.ops.render.render(write_still=True)
