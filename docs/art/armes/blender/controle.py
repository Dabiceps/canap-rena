"""Controle de l'epee dans la main du perso : garde, course, impact de la frappe ; de cote et en vue du jeu ; traversees mesurees.
blender -b --factory-startup -P controle.py -- <dossier des images>"""
import bpy, os, sys, math
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

ICI = os.path.dirname(os.path.abspath(__file__)); OUT = sys.argv[sys.argv.index('--') + 1]; os.makedirs(OUT, exist_ok=True)
PERSO = os.path.join(ICI, '..', '..', 'persos'); EXPP = os.path.join(PERSO, 'export')
bpy.ops.wm.open_mainfile(filepath=os.path.join(PERSO, 'blender', 'heros-jeu.blend'))
sc = bpy.context.scene; A = next(o for o in sc.objects if o.type == 'ARMATURE'); BODY = next(o for o in sc.objects if o.type == 'MESH')
with bpy.data.libraries.load(os.path.join(ICI, 'epee-legere.blend')) as (src, dst): dst.objects = ['EpeeLegere']
E = dst.objects[0]; sc.collection.objects.link(E)
MJ = E.data.materials['Joueur']; bs = next(n for n in MJ.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
for l in list(bs.inputs[0].links): MJ.node_tree.links.remove(l)
bs.inputs[0].default_value = (.69, .05, .04, 1)   # #D8403A, joueur 1, pour les images seulement
# os parent : Blender pose l'enfant a la queue de l'os ; Unity a la tete. On recule de la longueur de l'os, et la lame (+Z) suit l'axe Y de l'os.
bone = A.data.bones['Weapon.R']; E.parent = A; E.parent_type = 'BONE'; E.parent_bone = 'Weapon.R'
E.matrix_parent_inverse = Matrix.Identity(4); E.location = (0, -bone.length, 0); E.rotation_euler = (-math.pi / 2, 0, 0)

ACT = {}
for nom in ('garde', 'course', 'frappe'):
    avant = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(EXPP, f'heros-homme-{nom}.fbx'))
    neufs = [o for o in bpy.data.objects if o not in avant]
    act = next(o.animation_data.action for o in neufs if o.animation_data and o.animation_data.action); act.use_fake_user = True; ACT[nom] = act
    for o in neufs: bpy.data.objects.remove(o)
    print('ACTION', nom, act.name, tuple(act.frame_range))
def joue(nom, f):
    ad = A.animation_data or A.animation_data_create(); ad.action = ACT[nom]
    if hasattr(ad, 'action_slot') and ACT[nom].slots: ad.action_slot = ACT[nom].slots[0]
    sc.frame_set(int(f)); bpy.context.view_layer.update()

# ---- traversees : faces du corps classees par os le plus lourd
groupes = {g.index: g.name for g in BODY.vertex_groups}
def zone(n):
    n = n.lower()
    return 'tete' if any(k in n for k in ('head', 'neck')) else 'jambes' if any(k in n for k in ('leg', 'foot', 'toe')) else 'main' if any(k in n for k in ('hand', 'weapon', 'thumb', 'finger')) else 'bras' if 'arm' in n or 'shoulder' in n else 'tronc'
vz = []
for v in BODY.data.vertices:
    g = max(v.groups, key=lambda g: g.weight, default=None); vz.append(zone(groupes[g.group]) if g else 'tronc')
def bvh(o, filtre=None):
    dg = bpy.context.evaluated_depsgraph_get(); oe = o.evaluated_get(dg); m = oe.to_mesh(); M = o.matrix_world
    P = [M @ v.co for v in m.vertices]; Fc = [tuple(p.vertices) for p in m.polygons]; keep = list(range(len(Fc))) if filtre is None else [i for i in range(len(Fc)) if filtre(m, i)]
    t = BVHTree.FromPolygons(P, [Fc[i] for i in keep]); oe.to_mesh_clear(); return t, keep, P
def lame_seule(m, i):   # garde et lame : la poignee (sous 8,5 cm, rayon 2,5 cm) doit toucher la main, le reste non
    return all(m.vertices[v].co.z > .085 or abs(m.vertices[v].co.x) > .03 for v in m.polygons[i].vertices)
def traversees():
    tc, keep, _ = bvh(BODY); te, _, P = bvh(E, lame_seule); r = {}
    for a, b in tc.overlap(te):
        z = vz[BODY.data.polygons[keep[a]].vertices[0]]; r[z] = r.get(z, 0) + 1
    return r
def tranchant():
    """Signe du tranchant (+X de l'epee) par rapport au mouvement de la lame."""
    return E.matrix_world.to_3x3() @ Vector((1, 0, 0)), E.matrix_world @ Vector((0, 0, .6))

# ---- mesures sur toutes les images
for nom in ACT:
    f0, f1 = map(int, ACT[nom].frame_range); pire = {}; av = []; prec = None
    for f in range(f0, f1 + 1):
        joue(nom, f); r = traversees()
        for z, n in r.items(): pire.setdefault(z, []).append(f)
        x, p = tranchant()
        if prec is not None: v = p - prec; av.append((round(v.length, 3), round(x.dot(v.normalized()) if v.length > 1e-4 else 0, 2), f))
        prec = p
    print('TRAVERSE', nom, {z: (len(fs), fs[:6]) for z, fs in pire.items()} or 'rien')
    if nom == 'frappe': print('TRANCHANT (vitesse, alignement +X, image)', sorted(av, reverse=True)[:5])

# ---- images
sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
sc.render.resolution_x, sc.render.resolution_y = 900, 900; sc.render.film_transparent = False
w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.09, .08, .13, 1); bg.inputs[1].default_value = 1.6
so = bpy.data.objects.new('S', bpy.data.lights.new('S', 'SUN')); so.data.energy = 6; so.rotation_euler = (math.radians(40), 0, math.radians(30)); sc.collection.objects.link(so)
cam = bpy.data.objects.new('C', bpy.data.cameras.new('C')); sc.collection.objects.link(cam); sc.camera = cam
def vue(nom, cible, d, az, el, lens=50, objets=None):
    cam.data.lens = lens; c = Vector(cible); r = math.radians
    cam.location = c + Vector((math.sin(r(az)) * math.cos(r(el)), -math.cos(r(az)) * math.cos(r(el)), math.sin(r(el)))) * d
    cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(OUT, nom + '.png'); bpy.ops.render.render(write_still=True)
# epee seule, face et trois-quarts (le perso cache)
BODY.hide_render = True; joue('garde', ACT['garde'].frame_range[0])
c = E.matrix_world @ Vector((0, -.13, .48)); up = E.matrix_world.to_3x3() @ Vector((0, -.259, .966))   # l'epee est penchee de 15 deg autour de X
for nom, az, el in (('epee-face', 0, 0), ('epee-tq', 35, 20)):
    nrm = E.matrix_world.to_3x3() @ Vector((0, -1, 0))
    cam.data.lens = 50; cam.location = c + (nrm * math.cos(math.radians(az)) + (E.matrix_world.to_3x3() @ Vector((1, 0, 0))) * math.sin(math.radians(az))).normalized() * 2.3
    # garder la lame verticale a l'image : on aligne l'axe haut de la camera sur la lame
    f = (c - cam.location).normalized(); x = f.cross(up).normalized(); y = x.cross(f)
    cam.matrix_world = Matrix(((x[0], y[0], -f[0], cam.location[0]), (x[1], y[1], -f[1], cam.location[1]), (x[2], y[2], -f[2], cam.location[2]), (0, 0, 0, 1)))
    sc.render.filepath = os.path.join(OUT, nom + '.png'); bpy.ops.render.render(write_still=True)
BODY.hide_render = False
# en main : garde, course (milieu), frappe (image la plus rapide de la lame)
fr = ACT['frappe'].frame_range; co = ACT['course'].frame_range
POSES = (('garde', ACT['garde'].frame_range[0]), ('course', (co[0] + co[1]) // 2), ('frappe', int(os.environ.get('IMPACT', 0)) or fr[0] + round((fr[1] - fr[0]) * .3)))
for nom, f in POSES:
    joue(nom, f); print('POSE', nom, f, traversees() or 'rien')
    vue(f'main-{nom}-cote', (0, 0, 1.1), 3.6, 90, 5)
    vue(f'main-{nom}-jeu', (0, 0, 1.0), 9, 30, 52, lens=85)
