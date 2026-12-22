"""Animation « garde » (respiration, 2 s, en boucle) pour Unity, a partir de heros-jeu.blend.
blender -b --factory-startup heros-jeu.blend -P garde.py   ->  ../export/heros-homme-garde.fbx"""
import bpy, os, math
import numpy as np
from mathutils import Vector, Matrix
from math import radians
ICI = os.path.dirname(os.path.abspath(__file__)); EXP = os.path.join(os.path.dirname(ICI), 'export'); sc = bpy.context.scene
RIG = bpy.data.objects['HerosHomme']; CH = bpy.data.objects['Heros']
def co_(ob): a = np.empty(len(ob.data.vertices) * 3); ob.data.vertices.foreach_get('co', a); return a.reshape(-1, 3)
src = open(os.path.join(ICI, 'heros.py'), encoding='utf8').read(); exec(src[src.index('def tourne('):src.index('def pose_garde():')])
K_ = RIG.data.bones['UpperLeg.L'].head_local.z / .960; CH_ = RIG.data.bones['Foot.L'].head_local.z                 # la pose a ete reglee sur un heros aux hanches a 0,96 m
def garde(s, w=0, m=0):
    """s = 0 expire, 1 inspire ; w = -1 a 1, le poids passe d'une jambe a l'autre ; m = -1 a 1, les mains, en retard sur le buste."""
    enchaine([('Hips', 'Z', 24 + 2 * w), ('Hips', 'X', 4), ('Hips', 'Y', 1.5 * w), ('Spine', 'X', 7 - 3 * s), ('Spine', 'Y', -1.5 * w), ('Chest', 'X', 5 - 4 * s), ('Chest', 'Z', -8 + 2 * w), ('Neck', 'X', -4 + 2 * s), ('Head', 'Z', -14 - 4 * w), ('Head', 'X', -6 + 4 * s)])
    RIG.location.z = 0; rep('Hips').matrix = Matrix.Translation(Vector((.016 * w, .01 - .012 * w, -.095 + .028 * s)) * K_) @ rep('Hips').matrix; bpy.context.view_layer.update()
    tourne('UpperLeg.L', 'Z', -6); tourne('UpperLeg.R', 'Z', -44)
    membre('UpperLeg.L', 'LowerLeg.L', (.190 * K_, -.215 * K_, CH_), (.35, -1, 0)); pied('.L', 14); membre('UpperLeg.R', 'LowerLeg.R', (-.215 * K_, .190 * K_, CH_), (-.65, -1, 0)); pied('.R', -42)
    membre('UpperArm.R', 'LowerArm.R', Vector((-.385 + .010 * w, -.150 - .014 * m, 1.085 + .030 * m)) * K_, (-.6, 1, -.2)); oriente('Hand.R', (.10 + .05 * w, -.80, -.45 + .07 * m)); ferme('.R', 62, 85, 22)
    membre('UpperArm.L', 'LowerArm.L', Vector((.235 + .012 * w, -.330 - .016 * m, 1.270 + .036 * m)) * K_, (.9, .2, -.8)); oriente('Hand.L', (-.45, -.75, .30)); ferme('.L', 30, 45, 8)
sc.render.fps = 30; sc.frame_start, sc.frame_end = 0, 60
for b in RIG.pose.bones: b.rotation_mode = 'QUATERNION'
for f in range(61):
    a = 2 * math.pi * f / 60; sc.frame_set(f); garde(.5 - .5 * math.cos(a), math.sin(a), -math.cos(a - .55)); RIG.location.z = 0
    for b in RIG.pose.bones: b.keyframe_insert('rotation_quaternion', frame=f); b.keyframe_insert('location', frame=f)
RIG.animation_data.action.name = 'Garde'
for o in bpy.data.objects: o.select_set(o in (RIG, CH))
bpy.context.view_layer.objects.active = RIG
bpy.ops.export_scene.fbx(filepath=os.path.join(EXP, 'heros-homme-garde.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False, bake_anim_simplify_factor=0)
for n in ('Hips', 'Foot.L'): print('VERIF', n, (RIG.matrix_world @ rep(n).head).to_tuple(3))
sc.frame_set(0); bpy.context.view_layer.update(); e = CH.evaluated_get(bpy.context.evaluated_depsgraph_get()); a = co_(e); print('VERIF garde min', a.min(0).round(3), 'max', a.max(0).round(3))
