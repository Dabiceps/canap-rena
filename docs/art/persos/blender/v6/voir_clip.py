"""Bande d'images d'un clip exporte, vite fait (Workbench) : blender -b --factory-startup -P voir_clip.py -- <fbx> <sortie.png> [images]"""
import bpy, sys, os, math, subprocess, tempfile
f, out, n = (sys.argv[sys.argv.index('--') + 1:] + ['12'])[:3]; n = int(n); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps = 60; bpy.ops.import_scene.fbx(filepath=f); sc = bpy.context.scene
A = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); f0, f1 = A.animation_data.action.frame_range; sc.render.engine = 'BLENDER_WORKBENCH'; sc.render.resolution_x = sc.render.resolution_y = 300
sc.display.shading.light = 'STUDIO'; sc.display.shading.show_cavity = True; cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = 2.5; T = tempfile.mkdtemp(); k = 0
from mathutils import Vector
for d in (Vector((-1, 0, .1)), Vector((-.55, -.55, .95))):
    d.normalize(); cam.location = Vector((0, 0, .9)) + d * 10; cam.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
    for i in range(n): sc.frame_set(round(f0 + (f1 - f0) * i / n)); sc.render.filepath = os.path.join(T, f'{k:03d}.png'); bpy.ops.render.render(write_still=True); k += 1
subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-framerate', '1', '-i', os.path.join(T, '%03d.png'), '-vf', f'scale=170:-1,tile={n}x2', '-frames:v', '1', out])
