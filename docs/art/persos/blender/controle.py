"""Reimporte l'export FBX dans un Blender vide : echelle, axes, triangles, poids, puis quelques poses rendues.
blender -b --factory-startup -P controle.py -- <dossier absolu>"""
import bpy, sys, os, math
import numpy as np
from mathutils import Vector, Matrix
from math import radians, sin, cos
OUT = sys.argv[sys.argv.index('--') + 1]; EXP = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'export')
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=os.path.join(EXP, 'heros-homme.fbx'))
sc = bpy.context.scene; H = next(o for o in bpy.data.objects if o.type == 'MESH'); R = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
def pts(o):
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); return np.array([o.matrix_world @ v.co for v in e.data.vertices])
a = pts(H); nb = [[g.weight for g in v.groups if g.weight > 1e-4] for v in H.data.vertices]; so = np.array([sum(x) for x in nb])
print('VERIF objets', [(o.name, o.type, tuple(round(s, 3) for s in o.scale)) for o in bpy.data.objects])
print('VERIF min', a.min(0).round(3), 'max', a.max(0).round(3), 'triangles', sum(len(p.vertices) - 2 for p in H.data.polygons), 'points', len(a))
print('VERIF os par point max', max(map(len, nb)), 'sans poids', sum(not x for x in nb), 'somme poids', so.min().round(3), so.max().round(3), 'UV', [u.name for u in H.data.uv_layers], 'materiaux', len(H.data.materials), 'os', len(R.data.bones))
uv = np.array([tuple(l.uv) for l in H.data.uv_layers[0].data]); print('VERIF UV min', uv.min(0).round(3), 'max', uv.max(0).round(3))
pied = R.matrix_world @ R.data.bones['Toes.L'].head_local; tal = R.matrix_world @ R.data.bones['Foot.L'].head_local; print('VERIF regarde vers', (pied - tal).normalized().to_tuple(2), 'main droite x', round((R.matrix_world @ R.data.bones['Hand.R'].head_local).x, 2), 'arme', tuple(round(x, 2) for x in R.matrix_world @ R.data.bones['Weapon.R'].head_local))
bords = {}
for p in H.data.polygons:
    for k in p.edge_keys: bords[k] = bords.get(k, 0) + 1
print('VERIF aretes a plus de 2 faces', sum(v > 2 for v in bords.values()), 'faces nulles', sum(p.area < 1e-9 for p in H.data.polygons))
# look proche de la version Unity : trois tons francs + contour
m = bpy.data.materials.new('toon'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; L = nt.links.new
t = N('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(EXP, 'heros-homme-couleur.png')); d = N('ShaderNodeBsdfDiffuse'); d.inputs[0].default_value = (1, 1, 1, 1); s = N('ShaderNodeShaderToRGB'); r = N('ShaderNodeValToRGB'); r.color_ramp.interpolation = 'CONSTANT'
r.color_ramp.elements[0].color = (.40, .38, .55, 1); r.color_ramp.elements[1].position = .12; r.color_ramp.elements[1].color = (.72, .68, .74, 1); q = r.color_ramp.elements.new(.45); q.color = (1.05, 1, .95, 1)
mx = N('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; i = [x for x in mx.inputs if x.enabled]; i[0].default_value = 1; e = N('ShaderNodeEmission'); o = N('ShaderNodeOutputMaterial')
L(d.outputs[0], s.inputs[0]); L(s.outputs[0], r.inputs[0]); 
eq = N('ShaderNodeMix'); eq.data_type = 'RGBA'; eq.blend_type = 'MULTIPLY'; j_ = [x for x in eq.inputs if x.enabled]; t.image.alpha_mode = 'CHANNEL_PACKED'; mr = N('ShaderNodeMapRange'); mr.inputs[1].default_value = .5; L(t.outputs[1], mr.inputs[0]); L(mr.outputs[0], j_[0]); L(t.outputs[0], j_[1]); j_[2].default_value = (.028, .212, .745, 1)   # couleur du joueur 2
L([x for x in eq.outputs if x.enabled][0], i[1]); L(r.outputs[0], i[2]); L([x for x in mx.outputs if x.enabled][0], e.inputs[0]); L(e.outputs[0], o.inputs[0]); m.use_backface_culling = True
c = bpy.data.materials.new('contour'); c.use_nodes = True; nt = c.node_tree; nt.nodes.clear(); g = nt.nodes.new('ShaderNodeNewGeometry'); tr = nt.nodes.new('ShaderNodeBsdfTransparent'); em = nt.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value = (.01, .008, .015, 1); w = nt.nodes.new('ShaderNodeMixShader'); ou = nt.nodes.new('ShaderNodeOutputMaterial')
nt.links.new(g.outputs['Backfacing'], w.inputs[0]); nt.links.new(em.outputs[0], w.inputs[1]); nt.links.new(tr.outputs[0], w.inputs[2]); nt.links.new(w.outputs[0], ou.inputs[0]); c.use_backface_culling_shadow = True
H.data.materials.clear(); H.data.materials.append(m); H.data.materials.append(c); k = H.modifiers.new('c', 'SOLIDIFY'); k.thickness = .005; k.offset = 1; k.use_flip_normals = True; k.material_offset = 1; k.use_rim = False
so = bpy.data.objects.new('S', bpy.data.lights.new('S', 'SUN')); so.data.energy = 3; sc.collection.objects.link(so); cam = bpy.data.objects.new('C', bpy.data.cameras.new('C')); sc.collection.objects.link(cam); sc.camera = cam
wo = bpy.data.worlds.new('W'); sc.world = wo; wo.use_nodes = True; next(n for n in wo.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (.06, .055, .075, 1)
sc.render.engine = 'BLENDER_EEVEE'; sc.eevee.taa_render_samples = 24; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x, sc.render.resolution_y = 500, 700
def rot(n, ax, deg):
    b = R.pose.bones[n]; bpy.context.view_layer.update(); W = R.matrix_world; M = W @ b.matrix; h = M.translation.copy()
    b.matrix = W.inverted() @ Matrix.Translation(h) @ Matrix.Rotation(radians(deg), 4, ax) @ Matrix.Translation(-h) @ M; bpy.context.view_layer.update()
P = {'repos': [], 'course': [('Spine', 'X', 14), ('Chest', 'Z', 14), ('Head', 'X', -8), ('UpperLeg.L', 'X', -62), ('LowerLeg.L', 'X', 70), ('UpperLeg.R', 'X', 34), ('LowerLeg.R', 'X', 62), ('UpperArm.R', 'X', -40), ('LowerArm.R', 'X', -60), ('UpperArm.L', 'X', 42), ('LowerArm.L', 'X', -55)],
     'bras': [('UpperArm.R', 'Y', 125), ('LowerArm.R', 'Y', 20), ('UpperArm.L', 'Y', -45), ('Chest', 'Z', 10)],
     'accroupi': [('Hips', 'X', 18), ('UpperLeg.L', 'X', -105), ('UpperLeg.R', 'X', -105), ('UpperLeg.L', 'Z', 18), ('UpperLeg.R', 'Z', -18), ('LowerLeg.L', 'X', 112), ('LowerLeg.R', 'X', 112), ('Foot.L', 'X', -22), ('Foot.R', 'X', -22), ('UpperArm.L', 'X', -40), ('UpperArm.R', 'X', -40)]}
def rendu(nom, az, el, cible, focale, dist=8):
    A, E = radians(az), radians(el); v = Vector((sin(A) * cos(E), -cos(A) * cos(E), sin(E))); cam.location = Vector(cible) + v * dist; cam.rotation_euler = v.to_track_quat('Z', 'Y').to_euler(); cam.data.lens = focale
    so.rotation_euler = (Matrix.Rotation(A, 3, 'Z') @ Vector((-.55, -.62, .74))).to_track_quat('Z', 'Y').to_euler(); sc.render.filepath = f'{OUT}/{nom}.png'; bpy.ops.render.render(write_still=True)
for n, L_ in P.items():
    for b in R.pose.bones: b.matrix_basis = Matrix()
    for q in L_: rot(*q)
    z = pts(H)[:, 2].min(); cz = .95 + z
    rendu('j_' + n, 30, 8, (0, 0, cz), 110)
    if n in ('repos', 'course', 'accroupi'): rendu('j_' + n + '_dos', 205, 25, (0, 0, cz), 110)
    if n == 'repos': rendu('j_tete', 18, 4, (0, 0, 1.76), 190, 3)
