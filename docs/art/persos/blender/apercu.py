"""Apercu argile rapide : blender -b --factory-startup -P apercu.py -- sortie.png [vues]"""
import bpy, sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import corps
from mathutils import Vector
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
out = sys.argv[sys.argv.index('--') + 1]
ob = corps.objet()
for c in [(.8,.6,.5,1),(.4,.42,.48,1),(.5,.52,.58,1),(.35,.3,.3,1)]:
    m = bpy.data.materials.new('m'); m.diffuse_color = c; ob.data.materials.append(m)
import bmesh
bm = bmesh.new(); bm.from_mesh(ob.data)
print('VERIF faces', len(bm.faces), 'tris', sum(len(f.verts)-2 for f in bm.faces), 'bords', sum(e.is_boundary for e in bm.edges), 'nonmanifold', sum(not e.is_manifold for e in bm.edges), 'haut', max(v.co.z for v in bm.verts))
s = ob.modifiers.new('s', 'SUBSURF'); s.levels = s.render_levels = 1
sc = bpy.context.scene
sc.render.engine = 'BLENDER_WORKBENCH'
sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'MATERIAL'; sh.show_cavity = True; sh.show_shadows = False
sc.render.film_transparent = False
w = bpy.data.worlds.new('w'); sc.world = w; w.color = (.5,.5,.5)
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'
V = {'face': (0, 3, (0,0,1.0), 2.1), 'tq': (35, 8, (0,0,1.0), 2.1), 'profil': (90, 0, (0,0,1.0), 2.1), 'dos': (180, 5, (0,0,1.0), 2.1),
     'tface': (0, 0, (0,0,1.84), .36), 'ttq': (40, 5, (0,0,1.84), .36), 'tprofil': (90, 0, (0,0,1.84), .36),
     'main': (60, 10, (.42,-.06,1.1), .36), 'main2': (-70, 10, (.42,-.06,1.1), .36), 'pied': (40, 20, (.12,-.05,.12), .5)}
noms = sys.argv[sys.argv.index('--') + 2].split(',')
for n in noms:
    a, e, t, sc_ = V[n]; a, e = math.radians(a), math.radians(e)
    d = Vector((math.sin(a)*math.cos(e), -math.cos(a)*math.cos(e), math.sin(e)))
    cam.location = Vector(t) + d * 5; cam.rotation_euler = d.to_track_quat('Z', 'Y').to_euler(); cam.data.ortho_scale = sc_
    carre = n[0] in 'tmp' and n not in ('tq', 'profil')
    sc.render.resolution_x = 560 if not carre else 620; sc.render.resolution_y = 1000 if not carre else 620
    if not carre: cam.data.ortho_scale = sc_
    sc.render.filepath = f'{out}/{n}.png'; bpy.ops.render.render(write_still=True)
# planche
import numpy as np
ims = []
for n in noms:
    i = bpy.data.images.load(f'{out}/{n}.png'); ims.append(np.array(i.pixels[:]).reshape(i.size[1], i.size[0], 4))
h = max(a.shape[0] for a in ims); L = [np.pad(a, ((0, h-a.shape[0]), (0, 0), (0, 0)), constant_values=1) for a in ims]
p = np.concatenate(L, 1); im = bpy.data.images.new('p', p.shape[1], p.shape[0]); im.pixels = p.ravel().tolist()
im.filepath_raw = f'{out}/planche-{noms[0]}.png'; im.file_format = 'PNG'; im.save()
