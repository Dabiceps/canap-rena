"""Decor, lumiere, cameras, rendus."""
sc = bpy.context.scene; col = sc.collection
for o in OBJ: pose_co(o, co_(o) - (0, 0, SOLZ))
def argile_():
    a = bpy.data.materials.new('argile'); a.use_nodes = True; b = next(n for n in a.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (.40, .35, .32, 1); b.inputs['Roughness'].default_value = .5; return a
if ARGILE:
    a_ = argile_()
    for o in OBJ: o.data.materials.clear(); o.data.materials.append(a_)
else: charge('peinture')
me = bpy.data.meshes.new('Sol'); me.from_pydata([(-6, -6, 0), (6, -6, 0), (6, 6, 0), (-6, 6, 0)], [], [(0, 1, 2, 3)]); SOL = bpy.data.objects.new('Sol', me); col.objects.link(SOL); ms = bpy.data.materials.new('Sol'); ms.use_nodes = True
b_ = next(n for n in ms.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b_.inputs['Base Color'].default_value = lin('#4a4456'); b_.inputs['Roughness'].default_value = .9; me.materials.append(ms)
def lampe(nom, e, ang, coul):
    l = bpy.data.lights.new(nom, 'SUN'); l.energy = e; l.angle = radians(ang); l.color = lin(coul)[:3]; o = bpy.data.objects.new(nom, l); col.objects.link(o); return o
CLE, BORD, DOUX = lampe('Cle', 3.4, 4, '#fff0dc'), lampe('Bord', 3.0, 6, '#b9c4ff'), lampe('Doux', .7, 60, '#cfd2ff')
w = bpy.data.worlds.new('Fond'); sc.world = w; w.use_nodes = True; bg = next((n for n in w.node_tree.nodes if n.type == 'BACKGROUND'), None); bg.inputs[0].default_value = lin('#55506a'); bg.inputs[1].default_value = .55
cam = bpy.data.objects.new('Camera', bpy.data.cameras.new('Camera')); col.objects.link(cam); sc.camera = cam
sc.render.engine = 'BLENDER_EEVEE'; sc.eevee.taa_render_samples = 32; sc.view_settings.view_transform = 'Standard'; sc.render.image_settings.file_format = 'PNG'
try: sc.eevee.use_raytracing = True
except Exception: pass
def vise(az, el, cible, dist, focale, taille):
    a, e = radians(az), radians(el); d = Vector((sin(a)*cos(e), -cos(a)*cos(e), sin(e))); cam.location = Vector(cible) + d * dist; cam.rotation_euler = d.to_track_quat('Z', 'Y').to_euler(); cam.data.lens = focale; sc.render.resolution_x, sc.render.resolution_y = taille
    for o, v in ((CLE, (-.60, -.60, .75)), (BORD, (.75, .75, .45)), (DOUX, (.8, -.7, .2))): o.rotation_euler = (Matrix.Rotation(a, 3, 'Z') @ Vector(v)).to_track_quat('Z', 'Y').to_euler()
    for m in bpy.data.materials:
        if m.node_tree and 'BORD' in m.node_tree.nodes: m.node_tree.nodes['BORD'].inputs[1].default_value = (Matrix.Rotation(a, 3, 'Z') @ Vector((.75, .60, .30))).normalized()
C_ = (0, 0, .97); HT = matrice('Head') @ Vector((0, -.005, 1.79)) - Vector((0, 0, SOLZ))
VUE = {'face': (0, 4, C_, 8, 125, (1000, 1600)), 'tq': (32, 5, C_, 8, 125, (1000, 1600)), 'tqd': (-35, 5, C_, 8, 125, (1000, 1600)), 'profil': (90, 4, C_, 8, 125, (1000, 1600)), 'dos': (180, 6, C_, 8, 125, (1000, 1600)), 'tqdos': (215, 8, C_, 8, 125, (1000, 1600)),
       'vface': (9, 1, HT, 3, 230, (1200, 1300)), 'vtq': (42, 2, HT, 3, 230, (1200, 1300)), 'vprofil': (99, 1, HT, 3, 230, (1200, 1300)), 'vbas': (30, -18, HT, 3, 230, (1200, 1300)), 'vdos': (190, 6, HT, 3, 200, (1200, 1300)), 'buste': (22, 4, (0, 0, 1.48), 5, 160, (1300, 1300)), 'jeu': (0, 50, (0, 0, .6), 14, 70, (1600, 900)), 'zoomjeu': (0, 50, (0, 0, .95), 14, 190, (1000, 1200))}
if 'blend' in args: bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, '..', 'heros-v3.blend'), compress=True)
log('triangles', sum(len(o.data.polygons) * 2 for o in OBJ))
for n in VUES: vise(*VUE[n]); sc.render.filepath = f'{OUT}/{n}.png'; bpy.ops.render.render(write_still=True)
if 'couleurs' in args:                                                           # les quatre joueurs
    for k, h in enumerate(('#c9382f', '#2a62c4', '#e0a81c', '#22997a')):
        for o in OBJ:
            if o.name.split('.')[0] in ('Manteau', 'Pan', 'Col'):
                n = len(o.data.vertices); K = np.array(COUL[o.name][1]); m = n if o.name == 'Manteau' else n // 2; K[:m] = K[:m] / np.array(lin(JOUEUR)[:3]) * np.array(lin(h)[:3]); o.data.color_attributes['teinte'].data.foreach_set('color', np.concatenate([K, np.ones((n, 1))], 1).astype(F).ravel()); o.data.update()
        for v in ('tq', 'zoomjeu'): vise(*VUE[v]); sc.render.filepath = f'{OUT}/j{k + 1}_{v}.png'; bpy.ops.render.render(write_still=True)
log('rendus finis')
