"""Controle du corps seul, en argile."""
sc = bpy.context.scene
for n, p in PCS.items():
    o = objet(n, (p.P if 'repos' in args else pose(p.P, p.W)) - (0, 0, 0 if 'repos' in args else SOLZ), p.F); m = o.modifiers.new('s', 'SUBSURF'); m.levels = m.render_levels = 2
    a = bpy.data.materials.new(n); a.use_nodes = True; b = next(x for x in a.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = {'Eyes': (.7, .7, .7, 1), 'Eyebrows': (.03, .02, .02, 1)}.get(n, (.42, .27, .20, 1)); b.inputs['Roughness'].default_value = .55; o.data.materials.append(a)
LA = []
for e, v, c in ((3.2, (-.6, -.6, .75), (1, .95, .88)), (2.2, (.8, .7, .4), (.7, .78, 1)), (.5, (.8, -.7, .1), (.8, .85, 1))): l = bpy.data.lights.new('l', 'SUN'); l.energy = e; l.angle = D(6); l.color = c; o = bpy.data.objects.new('l', l); sc.collection.objects.link(o); LA.append((o, v))
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; b = next(x for x in w.node_tree.nodes if x.type == 'BACKGROUND'); b.inputs[0].default_value = (.09, .08, .13, 1); b.inputs[1].default_value = 1.4
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; sc.render.engine = 'BLENDER_EEVEE'; sc.eevee.taa_render_samples = 16; sc.view_settings.view_transform = 'Standard'
HT = pose(np.array([[0, -.03, 1.73]]), np.eye(len(NOMS))[[IX['Head']]])[0] - (0, 0, SOLZ)
if 'repos' in args: HT = np.array([0, -.03, 1.75])
C_ = (0, 0, .97)
VUE = {'face': (0, 4, C_, 8, 125), 'tq': (35, 5, C_, 8, 125), 'tqd': (-35, 5, C_, 8, 125), 'profil': (90, 4, C_, 8, 125), 'dos': (180, 6, C_, 8, 125), 'vface': (15, 1, HT, 3, 210), 'vtq': (50, 2, HT, 3, 210), 'vprofil': (105, 1, HT, 3, 210), 'buste': (15, 4, (0, 0, 1.45), 5, 150), 'jeu': (0, 50, (0, 0, .9), 14, 170)}
for n in VUES:
    az, el, c, d, f = VUE[n]; a, e = D(az), D(el); v = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))); cam.location = Vector(c) + v * d; cam.rotation_euler = v.to_track_quat('Z', 'Y').to_euler(); cam.data.lens = f; sc.render.resolution_x, sc.render.resolution_y = (700, 1120)
    for o, u in LA: o.rotation_euler = (Matrix.Rotation(a, 3, 'Z') @ Vector(u)).to_track_quat('Z', 'Y').to_euler()
    sc.render.filepath = f'{OUT}/{n}.png'; bpy.ops.render.render(write_still=True)
P = pose(PCS['SuperHero_Male'].P, PCS['SuperHero_Male'].W); R = PCS['SuperHero_Male'].P; ht = R[:, 2].max() - R[:, 2].min(); te = R[(np.abs(R[:, 0]) < .1)]; print('hauteur', ht)
