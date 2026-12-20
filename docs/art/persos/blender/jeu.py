"""Version jeu : maillage leger, UV, texture cuite depuis la sculpture, poids, export FBX. Lance par heros.py avec l'argument "cuire".
blender -b --factory-startup -P heros.py -- <dossier des controles> tq cuire   ->  ../export/heros-homme.fbx + heros-homme-couleur.png"""
EXP = os.path.join(os.path.dirname(ICI), 'export'); os.makedirs(EXP, exist_ok=True); TAILLE = 2048
BAS = []                                                                       # (objet leger, sculptures a projeter, regle de poids, echelle UV)
def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
def allege(o, n):
    """Reduit a environ n triangles, symetrique si possible."""
    m = o.modifiers.new('Reduit', 'DECIMATE'); m.ratio = min(1, n / tris(o)); m.use_collapse_triangulate = True; applique(o); return o
def coupe(o, garde):
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if not garde(f.calc_center_median())], context='FACES'); bm.to_mesh(o.data); bm.free(); return o
def colle(o, cible, n=1):
    """Ramene la cage sur la surface sculptee."""
    b = arbre(cible); a = co_(o)
    for i, p in enumerate(a):
        h = b.find_nearest(Vector(p), .03)
        if h[0]: a[i] = h[0]
    pose_co(o, a); return o
# corps : la cage, sans la peau cachee ; la tete et les mains gardent leur dessin
CAGE.hide_viewport = False
PB = double(CAGE, 'Corps jeu'); PB.modifiers.clear(); g0 = {i: [(CAGE.vertex_groups[g.group].name, g.weight) for g in v.groups] for i, v in enumerate(CAGE.data.vertices)}
def cache_bandes(c): return abs(c.x) > .3 and .020 < (Vector((abs(c.x), c.y, c.z)) - CO_).dot(AV_) - .085 < .165
def crane(c): d = c - HC; return d.z > .045 and d.y > -.045 or (d.y > .03 and d.z > -.035 and abs(d.x) < .075)   # sous les cheveux
coupe(PB, lambda c: not cache(c) and not cache_bandes(c) and not crane(c)); colle(PB, C); BAS.append((PB, [C] + V, None, 1.0))
for o, n, h in ((FINS['Haut'], 1250, [HA] + [b for b in BI if b.name.startswith('Biais haut')]), (FINS['Pantalon'], 1500, [PA])):
    if n == 1500: coupe(o, lambda c: c.z < 1.0)
    BAS.append((allege(o, n), h, None, .9))
PJ = allege(FINS['Pans'], 560); BAS.append((PJ, [PN] + [b for b in BI if b.name.startswith('Biais pans')], 'pans', .9))
# dessous des pans : memes faces retournees, sur une zone UV minuscule partagee avec le dessus
for nom, o, n in (('Chaussures', CH, 820),): q = allege(double(o, 'Chaussures jeu'), n); BAS.append((q, [CH] + SA, None, .9))
GRILLE = {}
def cyl(nom, src, rangs_src, n_src, pasr, pasn, mat):
    a = co_(src).reshape(rangs_src + 1, n_src, 3); ir = list(range(0, rangs_src + 1, pasr)); ir = ir if ir[-1] == rangs_src else ir + [rangs_src]; a = a[ir][:, ::pasn].copy(); m, n = a.shape[:2]; ce = a.mean(1, keepdims=True); di = a - ce; a += di / np.linalg.norm(di, axis=2, keepdims=True) * .0032
    GRILLE[nom] = n
    return objet(nom, a.reshape(-1, 3), [(i*n + k, i*n + (k+1) % n, (i+1)*n + (k+1) % n, (i+1)*n + k) for i in range(m - 1) for k in range(n)], mat)
for s, n, p, r in ((BA, 40, 12, 72), (BA2, 40, 12, 72), (BJ, 44, 14, 84), (BJ2, 44, 14, 84)): BAS.append((cyl(s.name + ' jeu', s, r, n, p, 4, M['bande']), [s], None, .9))
def ceinture(nom, src, rg, n, pasn, rs):
    a = co_(src).reshape(rg, n, 3)[rs][:, ::pasn]; m, n = a.shape[:2]; GRILLE[nom] = n; return objet(nom, a.reshape(-1, 3), [(i*n + k, i*n + (k+1) % n, (i+1)*n + (k+1) % n, (i+1)*n + k) for i in range(m - 1) for k in range(n)], M['cuir'])
BAS.append((ceinture('Ceinture tissu jeu', CT, 27, 120, 5, [0, 3, 13, 23, 26]), [CT], 'Hips', .9)); BAS.append((ceinture('Ceinture cuir jeu', CE, 11, 120, 5, [0, 2, 8, 10]), [CE, BO, AR], 'Hips', 1.2))
BAS.append((allege(double(BO, 'Boucle jeu'), 64), [BO], 'Hips', 1.2)); BAS.append((allege(double(PE, 'Bout jeu'), 60), [PE], 'Hips', 1.0))
for o in OR: BAS.append((allege(double(o, 'Oreille jeu'), 60), [o], 'Head', 1.2))
SEC = [(-1, 0), (-.45, .78), (.15, 1), (.62, .70), (1, 0)]; NSEG = 6; MJ = cheveux(); MJ.name = 'Meches jeu'; GRILLE['Meches jeu'] = 5
CJ = allege(double(CAL, 'Calotte jeu'), 260); BAS += [(CJ, [CAL], 'Head', .7), (MJ, [ME], 'Head', .8)]
for o, *_ in BAS: log(o.name, tris(o))
# ------------------------------------------------------------------ poids
for o, _, regle, _ in BAS:
    if o is PB:                                                                # la cage garde ses poids exacts ; 4 os au plus
        kc = KDTree(len(CAGE.data.vertices)); [kc.insert(v.co, v.index) for v in CAGE.data.vertices]; kc.balance()
        bpy.context.view_layer.objects.active = o
        for v in o.data.vertices:
            ws = sorted([(g.weight, g.group) for g in v.groups], reverse=True); t = sum(w for w, _ in ws[:4])
            for k, (w, g) in enumerate(ws): o.vertex_groups[g].remove([v.index]) if k > 3 else o.vertex_groups[g].add([v.index], w / t, 'REPLACE')
    elif regle == 'pans': rigge_pans(o)
    else: rigge(o, regle)
    for m in list(o.modifiers): o.modifiers.remove(m)
    o.parent = None
# ------------------------------------------------------------------ UV : visage deplie d'un bloc, le reste en projection
def editer(obs, f):
    for x in bpy.data.objects: x.select_set(x in obs)
    bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); f(); bpy.ops.object.mode_set(mode='OBJECT')
for x in bpy.data.objects: x.hide_viewport = False
for o, *_ in BAS:
    while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
    o.data.uv_layers.new(name='UVMap'); editer([o], lambda: bpy.ops.uv.smart_project(angle_limit=radians(62), island_margin=.004, scale_to_bounds=False))
    if o.name in GRILLE:                                                       # tubes et meches : une seule bande depliee chacun
        n = GRILLE[o.name]; mq = o.name == 'Meches jeu'; pas = NSEG * 5 + 1 if mq else 10 ** 9; a = co_(o); U = o.data.uv_layers[0].data
        for p in o.data.polygons:
            vs = list(p.vertices); b = min(vs) // pas; loc = [v - b * pas for v in vs]; ks = [q % n for q in loc if not (mq and q == NSEG * 5)]; tour = 0 in ks and n - 1 in ks; r = b * pas
            larg = np.linalg.norm(a[r + n * (1 if mq else 0): r + n * (2 if mq else 1)] - np.roll(a[r + n * (1 if mq else 0): r + n * (2 if mq else 1)], 1, 0), axis=1).mean()
            for i, q in zip(p.loop_indices, loc):
                if mq and q == NSEG * 5: ku = sum((k + n if tour and k == 0 else k) for k in ks) / len(ks); rg = NSEG
                else: k = q % n; ku = k + n if tour and k == 0 else k; rg = q // n
                ln = sum(np.linalg.norm(a[r + (j + 1) * n + (0 if not (mq and j + 1 == NSEG) else 0)] - a[r + j * n]) for j in range(rg))
                U[i].uv = (ku * larg + b * .5, ln)
    me = o.data; uv = me.uv_layers[0].data; A3 = sum(p.area for p in me.polygons)
    def aire(p): q = [uv[i].uv for i in p.loop_indices]; return abs(sum(q[i].x * q[(i+1) % len(q)].y - q[(i+1) % len(q)].x * q[i].y for i in range(len(q)))) / 2
    k = math.sqrt(A3 / max(1e-9, sum(aire(p) for p in me.polygons)))
    for l in uv: l.uv = l.uv * k                                               # 1 unite UV = 1 metre, avant rangement
    if o is PB:
        for p in me.polygons:
            c = p.center
            if c.z > 1.755 and (c.z > 1.775 or c.y < -.03):                    # visage et cou haut : cylindre devant
                for i in p.loop_indices:
                    q = me.vertices[me.loops[i].vertex_index].co - HC; an = math.atan2(q.x, -q.y)
                    if c.x < 0 and an > 2.5: an -= 2 * pi
                    if c.x > 0 and an < -2.5: an += 2 * pi
                    uv[i].uv = Vector((an * .095, q.z)) * 2.3 + Vector((5, 5))
    e = next(x[3] for x in BAS if x[0] is o)
    for l in uv: l.uv = l.uv * e
def ranger():
    bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=.006, shape_method='CONCAVE')
editer([x[0] for x in BAS], ranger)
# ------------------------------------------------------------------ cuisson, piece par piece pour ne rien melanger
img = bpy.data.images.new('heros-homme-couleur', TAILLE, TAILLE, alpha=True); img.generated_color = (0, 0, 0, 0)
MJEU = bpy.data.materials.new('Heros'); MJEU.use_nodes = True; tx = MJEU.node_tree.nodes.new('ShaderNodeTexImage'); tx.image = img; MJEU.node_tree.nodes.active = tx
bs = next(n for n in MJEU.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
sc.render.engine = 'CYCLES'; sc.cycles.samples = 4; sc.render.bake.use_selected_to_active = True; sc.render.bake.margin = 5; sc.render.bake.use_clear = False
total = np.zeros((TAILLE, TAILLE, 4), np.float32)
for x in bpy.data.objects:
    if x.type == 'MESH': x.hide_render = True
for o, hauts, _, _ in BAS:
    o.data.materials.clear(); o.data.materials.append(MJEU)
    for p in o.data.polygons: p.material_index = 0; p.use_smooth = True
    img.pixels.foreach_set(np.zeros(TAILLE * TAILLE * 4, np.float32)); img.update()
    for x in bpy.data.objects: x.select_set(x is o or x in hauts)
    for x in [o] + hauts: x.hide_render = False
    bpy.context.view_layer.objects.active = o
    sc.render.bake.cage_extrusion = .014; sc.render.bake.max_ray_distance = .030
    bpy.ops.object.bake(type='EMIT')
    for x in [o] + hauts: x.hide_render = True
    a = np.empty(TAILLE * TAILLE * 4, np.float32); img.pixels.foreach_get(a); a = a.reshape(TAILLE, TAILLE, 4); ok = a[..., :3].sum(2) > 1e-4
    total[ok] = np.concatenate([a[..., :3], np.ones((TAILLE, TAILLE, 1), np.float32)], 2)[ok]; log('cuit', o.name, int(ok.sum()))
for _ in range(40):                                                            # on etale les bords dans le vide
    v = total[..., 3] == 0
    if not v.any(): break
    s = np.zeros_like(total)
    for d, ax in ((1, 0), (-1, 0), (1, 1), (-1, 1)): s += np.roll(total, d, ax)
    k = v & (s[..., 3] > 0); total[k] = s[k] / s[k][:, 3:4]
total[..., 3] = 1; log('texture remplie', round(float((total[..., :3].sum(2) > 0).mean()), 3))
q = total.reshape(TAILLE // 2, 2, TAILLE // 2, 2, 4).mean((1, 3)); fin = bpy.data.images.new('couleur1024', TAILLE // 2, TAILLE // 2); fin.pixels.foreach_set(q.ravel())
fin.filepath_raw = os.path.join(EXP, 'heros-homme-couleur.png'); fin.file_format = 'PNG'; fin.save(); tx.image = fin
MJEU.node_tree.links.new(tx.outputs[0], bs.inputs['Base Color']); bs.inputs['Roughness'].default_value = 1
# ------------------------------------------------------------------ assemblage, dessous des pans, export
bm = bmesh.new(); bm.from_mesh(PJ.data); r = bmesh.ops.duplicate(bm, geom=bm.faces[:] + bm.verts[:] + bm.edges[:])
nf = [f for f in r['geom'] if isinstance(f, bmesh.types.BMFace)]; bmesh.ops.reverse_faces(bm, faces=nf)
for v in {v for f in nf for v in f.verts}: v.co += v.normal * .002
bm.to_mesh(PJ.data); bm.free()
for x in bpy.data.objects: x.select_set(x in [y[0] for y in BAS])
bpy.context.view_layer.objects.active = PB; bpy.ops.object.join(); H = PB; H.name = 'Heros'; H.data.name = 'Heros'
m = H.modifiers.new('Triangles', 'TRIANGULATE'); applique(H)
for g in list(H.vertex_groups):
    if g.name not in RIG.data.bones: H.vertex_groups.remove(g)
bpy.context.view_layer.objects.active = RIG; bpy.ops.object.mode_set(mode='EDIT')    # point d'attache de l'arme : paume droite, lame vers le pouce
po, ax, F_, T_, k0 = MAIN_; w0 = po + ax * .088 * k0 - T_ * .034; f = lambda v: (-v.x, v.y, v.z)
e = os_('Weapon.R', f(w0), f(w0 + F_ * .12), 'Hand.R', False); e.use_deform = False; e.align_roll(Vector(f(T_))); bpy.ops.object.mode_set(mode='OBJECT')
H.modifiers.new('Squelette', 'ARMATURE').object = RIG; H.parent = RIG; H.hide_render = False
for v in H.data.vertices:
    t = sum(g.weight for g in v.groups)
    for g in v.groups: g.weight /= t
nb = [len([g for g in v.groups if g.weight > 0]) for v in H.data.vertices]; a = co_(H)
log('JEU triangles', tris(H), 'points', len(H.data.vertices), 'os max', max(nb), 'sans poids', nb.count(0), 'hauteur', round(a[:, 2].max() - a[:, 2].min(), 3), 'materiaux', len(H.data.materials))
for x in list(bpy.data.objects):
    if x not in (H, RIG): bpy.data.objects.remove(x)
for b in RIG.pose.bones: b.matrix_basis = Matrix()
RIG.location = (0, 0, 0); RIG.name = 'HerosHomme'
for x in (H, RIG): x.select_set(True)
bpy.context.view_layer.objects.active = RIG
bpy.ops.export_scene.fbx(filepath=os.path.join(EXP, 'heros-homme.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
    add_leaf_bones=False, use_armature_deform_only=False, mesh_smooth_type='OFF', bake_anim=False, path_mode='STRIP', use_tspace=False)
bpy.ops.outliner.orphans_purge(do_recursive=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'heros-jeu.blend'), compress=True); log('export fait')
