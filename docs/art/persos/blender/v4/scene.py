"""Matieres dessin anime, occlusion, contour, lumieres, cameras, rendus."""
sc = bpy.context.scene; VITE = 'vite' in args
def noeuds(nom):
    m = bpy.data.materials.new(nom); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); return m, nt, nt.nodes.new, nt.links.new
def outils(nt):
    N, L = nt.nodes.new, nt.links.new
    def ma(op, a, b=0, clamp=False):
        n = N('ShaderNodeMath'); n.operation = op; n.use_clamp = clamp
        for i, v in enumerate((a, b)): L(v, n.inputs[i]) if hasattr(v, 'node') else setattr(n.inputs[i], 'default_value', v)
        return n.outputs[0]
    def pal(x, a, b): n = N('ShaderNodeMapRange'); n.interpolation_type = 'SMOOTHSTEP'; L(x, n.inputs[0]); n.inputs[1].default_value = a; n.inputs[2].default_value = b; return n.outputs[0]
    def mix(f, a, b, mode='MIX'):
        n = N('ShaderNodeMix'); n.data_type = 'RGBA'; n.blend_type = mode; s = [i for i in n.inputs if i.enabled]
        for i, v in enumerate((f, a, b)): L(v, s[i]) if hasattr(v, 'node') else setattr(s[i], 'default_value', v)
        return next(o for o in n.outputs if o.enabled)
    def att(n, f=True): a = N('ShaderNodeAttribute'); a.attribute_name = n; return a.outputs['Fac' if f else 'Color']
    return ma, pal, mix, att
def matiere(nom, ombre, noir, seuil=(.30, .50), reflet=0, rug=.35, bord=.45, haut=.10, demi='#ece0e2'):
    m, nt, N, L = noeuds(nom); ma, pal, mix, att = outils(nt); T = mix(pal(att('filet'), -.00025, .00025), att('teinte', False), att('teinte2', False)); T = mix(ma('MULTIPLY', pal(att('bande'), -.00025, .00025), .62), T, mix(1.0, T, lin('#3a3a52'), 'MULTIPLY'))
    d = N('ShaderNodeBsdfDiffuse'); d.inputs[0].default_value = (1, 1, 1, 1); s2 = N('ShaderNodeShaderToRGB'); L(d.outputs[0], s2.inputs[0]); bw = N('ShaderNodeRGBToBW'); L(s2.outputs[0], bw.inputs[0]); AO, AR = att('ao'), att('arete')
    lu = ma('MULTIPLY', bw.outputs[0], ma('ADD', .5, ma('MULTIPLY', AO, .5))); k = pal(lu, *seuil); c = mix(pal(lu, seuil[1] - .02, .98), mix(1.0, T, lin(demi), 'MULTIPLY'), T); c = mix(k, mix(1.0, T, lin(ombre), 'MULTIPLY'), c)
    c = mix(ma('MULTIPLY', pal(lu, .5, 1.05), haut * 4, True), c, mix(1.0, c, (1.30, 1.22, 1.08, 1), 'MULTIPLY'))
    c = mix(ma('MULTIPLY', ma('SUBTRACT', 1, pal(AO, .08, .60)), .78), c, mix(1.0, T, lin(noir), 'MULTIPLY'))
    c = mix(ma('MULTIPLY', pal(AR, .56, .82), ma('MULTIPLY', k, .5)), c, mix(1.0, c, (1.5, 1.4, 1.25, 1), 'MULTIPLY')); c = mix(ma('MULTIPLY', ma('SUBTRACT', 1, pal(AR, .18, .46)), .45), c, mix(1.0, c, lin(ombre), 'MULTIPLY'))
    if reflet: g = N('ShaderNodeBsdfAnisotropic'); g.inputs['Roughness'].default_value = rug; s3 = N('ShaderNodeShaderToRGB'); L(g.outputs[0], s3.inputs[0]); b3 = N('ShaderNodeRGBToBW'); L(s3.outputs[0], b3.inputs[0]); c = mix(ma('MULTIPLY', pal(b3.outputs[0], .5, 1.1), reflet), c, (1, .96, .90, 1), 'SCREEN')
    lw = N('ShaderNodeLayerWeight'); lw.inputs[0].default_value = .5; ge = N('ShaderNodeNewGeometry'); bo = N('ShaderNodeVectorMath'); bo.operation = 'DOT_PRODUCT'; bo.name = 'BORD'; L(ge.outputs['Normal'], bo.inputs[0])
    c = mix(ma('MULTIPLY', ma('MULTIPLY', pal(lw.outputs['Facing'], .60, .80), pal(bo.outputs['Value'], .25, .55)), ma('MULTIPLY', pal(AO, .4, .8), bord)), c, lin('#aebcf5'), 'SCREEN')
    e = N('ShaderNodeEmission'); L(c, e.inputs[0]); o = N('ShaderNodeOutputMaterial'); L(e.outputs[0], o.inputs[0]); return m
def oeil():
    m, nt, N, L = noeuds('Oeil'); ma, pal, mix, att = outils(nt); a = N('ShaderNodeAttribute'); a.attribute_name = 'uv2'; s = N('ShaderNodeSeparateXYZ'); L(a.outputs['Vector'], s.inputs[0]); x, y = s.outputs[0], s.outputs[1]
    def ray(cx, cy, k=1): return ma('SQRT', ma('ADD', ma('POWER', ma('SUBTRACT', x, cx), 2), ma('POWER', ma('MULTIPLY', ma('SUBTRACT', y, cy), k), 2)))
    r = ray(0, 0); RI = .50; c = mix(pal(y, .10, .42), lin('#f3ece9'), lin('#b9a6b6')); ir = mix(pal(y, -.38, .22), lin('#8fd6ea'), lin('#1f5f96')); ir = mix(pal(r, RI - .13, RI - .05), ir, lin('#14264a')); ir = mix(ma('SUBTRACT', 1, pal(r, .17, .20)), ir, lin('#0b0f22')); ir = mix(pal(y, .16, .34), ir, mix(1.0, ir, lin('#6a6a90'), 'MULTIPLY'))
    c = mix(ma('SUBTRACT', 1, pal(r, RI - .015, RI + .015)), c, ir); c = mix(ma('SUBTRACT', 1, pal(ray(-.19, .17), .085, .105)), c, (1, 1, 1, 1)); c = mix(ma('MULTIPLY', ma('SUBTRACT', 1, pal(ray(.17, -.20), .05, .07)), .55), c, (1, 1, 1, 1))
    e = N('ShaderNodeEmission'); L(c, e.inputs[0]); o = N('ShaderNodeOutputMaterial'); L(e.outputs[0], o.inputs[0]); return m
def contour():
    m, nt, N, L = noeuds('Contour'); ma, pal, mix, att = outils(nt); g = N('ShaderNodeNewGeometry'); tr = N('ShaderNodeBsdfTransparent'); mx = N('ShaderNodeMixShader'); e = N('ShaderNodeEmission'); o = N('ShaderNodeOutputMaterial'); L(mix(.16, lin('#1a1226'), att('teinte', False)), e.inputs[0]); L(g.outputs['Backfacing'], mx.inputs[0]); L(e.outputs[0], mx.inputs[1]); L(tr.outputs[0], mx.inputs[2]); L(mx.outputs[0], o.inputs[0]); m.surface_render_method = 'DITHERED'; m.use_backface_culling = True; m.use_backface_culling_shadow = True; return m
MAT = dict(peau=matiere('Peau', '#cf9aa0', '#8a5562', (.30, .50), .05, .40, .40, .10, '#f0d3ca'), poil=matiere('Poil', '#a090b0', '#605070', bord=.1, haut=0), cheveu=matiere('Cheveux', '#8f82a8', '#5a4c70', (.22, .40), 0, .34, .18, .12), tissu=matiere('Tissu', '#8780b4', '#5b5078', (.30, .52), 0, .5, .45, .10), cuir=matiere('Cuir', '#8c7c9c', '#584860', (.28, .50), .07, .46, .45, .10), metal=matiere('Metal', '#8a6a78', '#5a4050', (.20, .38), .85, .22, .6, .15), oeil=oeil()); MC = contour()
OB = {}
for n, p in SCN.items():
    F = p.F; P = (p.P if getattr(p, 'posee', 0) else pose(p.P, p.W)) - (0, 0, SOLZ); o = objet(n, P, F); OB[n] = o; p.Q = P
def occlusion():
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 10 if VITE else 40; pr = bpy.context.preferences.addons['cycles'].preferences
    try:
        pr.compute_device_type = 'OPTIX'; pr.refresh_devices()
        for d in pr.devices: d.use = d.type == 'OPTIX'
        sc.cycles.device = 'GPU'
    except TypeError: pass
    w = bpy.data.worlds.new('AO'); sc.world = w; w.light_settings.distance = .15; sc.render.bake.target = 'VERTEX_COLORS'; nn = [len(p.Q) for p in SCN.values()]; dec = np.cumsum([0] + nn); T = objet('tout', np.concatenate([p.Q for p in SCN.values()]), [tuple(int(i) + d for i in f) for p, d in zip(SCN.values(), dec) for f in np.asarray(p.F)]); T.data.materials.append(MAT['tissu']); T.data.color_attributes.active_color = T.data.color_attributes.new('ao', 'FLOAT_COLOR', 'POINT')
    for o in OB.values(): o.hide_render = True
    for o in bpy.data.objects: o.select_set(o == T)
    bpy.context.view_layer.objects.active = T; bpy.ops.object.bake(type='AO'); A = np.zeros(dec[-1] * 4); T.data.color_attributes['ao'].data.foreach_get('color', A); bpy.data.objects.remove(T)
    for o in OB.values(): o.hide_render = False
    return {n: A.reshape(-1, 4)[a:b, 0] for n, a, b in zip(SCN, dec, dec[1:])}
AOC = occlusion()
def tete_lisse(p, F):
    tg = p.k[:, 2] > 1.50; f = F[tg[F].all(1)]; u = np.unique(f); mp = np.full(len(tg), -1); mp[u] = np.arange(len(u)); Q = lisse(p.Q[u], mp[f].tolist(), 1, 160, .9); G = normales(p.Q, F); G[u] = normales(Q, mp[f]); return G
for n, p in SCN.items():
    o, me = OB[n], OB[n].data; nv = len(p.Q); Fq = np.asarray(p.F); e, dg = voisins([tuple(f) for f in ()] or Fq.tolist(), nv)
    def flou(X, k, a=.6):
        X = X.copy()
        for _ in range(k): S = np.zeros_like(X); np.add.at(S, e[:, 0], X[e[:, 1]]); np.add.at(S, e[:, 1], X[e[:, 0]]); X += a * (S / dg - X)
        return X
    A = flou(AOC[n][:, None], 4)[:, 0]; Nn = normales(p.Q, Fq); L_ = np.linalg.norm(p.Q[e[:, 0]] - p.Q[e[:, 1]], axis=1).mean(); k = int(np.clip((.0065 / L_) ** 2, 2, 24)); cu = flou(((p.Q - flou(p.Q, k)) * Nn).sum(1)[:, None], 2)[:, 0]
    if n == 'Peau':
        v = (p.k[:, 1] < -.03) * sst(p.k[:, 2], 1.585, 1.60); A = A * (1 - .55 * v) + .9 * .55 * v; cu *= 1 - v * (.75 - .55 * cloche(p.k[:, 0], 0, .022) * sst(p.k[:, 2], 1.60, 1.61) * (1 - sst(p.k[:, 2], 1.69, 1.71)))
        # visage : lumiere calme sur joues et front, traits gardes
        X0, Y0, Z0 = np.abs(p.k[:, 0]), p.k[:, 1], p.k[:, 2]; w = v * .8 * (1 - cloche(X0, 0, .020) * sst(Z0, 1.60, 1.61) * (1 - sst(Z0, 1.70, 1.73))) * (1 - np.exp(-((X0 - .034) / .024) ** 4 - ((Z0 - 1.70) / .022) ** 4)); w = flou(w[:, None], 20); G = tete_lisse(p, Fq); NN = Nn * (1 - w) + G * w; NN /= np.linalg.norm(NN, axis=1)[:, None]; me.normals_split_custom_set_from_vertices(NN.tolist())
    def att(nom, typ, val, cle): me.attributes.new(nom, typ, 'POINT').data.foreach_set(cle, np.asarray(val, np.float32).ravel())
    un = np.ones((nv, 1)); T = getattr(p, 'T', np.full((nv, 3), .5)); T2 = np.array(lin(getattr(p, 'c2', '#cf9a45'))[:3])
    att('ao', 'FLOAT', A, 'value'); att('arete', 'FLOAT', np.clip(cu / .0022, -1, 1) * .5 + .5, 'value'); att('teinte', 'FLOAT_COLOR', np.hstack([T, un]), 'color'); att('teinte2', 'FLOAT_COLOR', np.hstack([np.tile(T2, (nv, 1)), un]), 'color'); att('filet', 'FLOAT', getattr(p, 'filet', np.full(nv, -1.)), 'value'); att('bande', 'FLOAT', getattr(p, 'bande', np.full(nv, -1.)), 'value')
    if hasattr(p, 'uv2'): att('uv2', 'FLOAT_VECTOR', p.uv2, 'vector')
    me.materials.append(MAT[p.mat]); ep = getattr(p, 'trait', {'oeil': 0, 'poil': 0, 'cheveu': .0012}.get(p.mat, .0017))
    if ep:
        me.materials.append(MC); s = o.modifiers.new('Contour', 'SOLIDIFY'); s.thickness = ep; s.offset = 1; s.use_flip_normals = True; s.material_offset = 1; s.use_rim = False
        if n == 'Peau':
            q = np.round((1 - .85 * v * (1 - sst(np.abs(p.k[:, 0]), .05, .065))) * 20).astype(int); g = o.vertex_groups.new(name='trait')
            for j in np.unique(q): g.add(np.flatnonzero(q == j).tolist(), float(j) / 20, 'REPLACE')
            s.vertex_group = 'trait'
sol = objet('Sol', [(-6, -6, 0), (6, -6, 0), (6, 6, 0), (-6, 6, 0)], [(0, 1, 2, 3)]); ms = bpy.data.materials.new('Sol'); ms.use_nodes = True; b = next(x for x in ms.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = lin('#4a4456'); b.inputs['Roughness'].default_value = .9; sol.data.materials.append(ms)
LA = []
for en, v, c, an in ((3.4, (-.55, -.62, .75), '#fff0dc', 3), (3.0, (.75, .75, .45), '#b9c4ff', 6), (.8, (.8, -.7, .2), '#cfd2ff', 60)): l = bpy.data.lights.new('l', 'SUN'); l.energy = en; l.angle = D(an); l.color = lin(c)[:3]; o = bpy.data.objects.new('l', l); sc.collection.objects.link(o); LA.append((o, v))
w = bpy.data.worlds.new('Fond'); sc.world = w; w.use_nodes = True; b = next(x for x in w.node_tree.nodes if x.type == 'BACKGROUND'); b.inputs[0].default_value = lin('#55506a'); b.inputs[1].default_value = .55
cam = bpy.data.objects.new('Camera', bpy.data.cameras.new('Camera')); sc.collection.objects.link(cam); sc.camera = cam; sc.render.engine = 'BLENDER_EEVEE'; sc.eevee.taa_render_samples = 16 if VITE else 48; sc.view_settings.view_transform = 'Standard'
HT = pose(np.array([[0, -.03, 1.775]]), np.eye(len(NOMS))[[IX['Head']]])[0] - (0, 0, SOLZ); C_ = (0, 0, .97)
VUE = {'face': (0, 4, C_, 8, 128, (1000, 1600)), 'tq': (33, 5, C_, 8, 128, (1000, 1600)), 'tqd': (-35, 5, C_, 8, 128, (1000, 1600)), 'profil': (90, 4, C_, 8, 128, (1000, 1600)), 'dos': (180, 6, C_, 8, 128, (1000, 1600)), 'tqdos': (215, 8, C_, 8, 128, (1000, 1600)), 'vface': (15, 1, HT, 3, 225, (1200, 1300)), 'vtq': (50, 2, HT, 3, 225, (1200, 1300)), 'vprofil': (105, 1, HT, 3, 225, (1200, 1300)), 'vdos': (195, 6, HT, 3, 200, (1200, 1300)), 'buste': (18, 4, (0, 0, 1.46), 5, 160, (1300, 1300)), 'jeu': (0, 50, (0, 0, .6), 14, 70, (1600, 900)), 'zoomjeu': (0, 50, (0, 0, .95), 14, 190, (1000, 1200)), 'mains': (10, 4, (0, -.1, .98), 5, 170, (1300, 1000)), 'pieds': (30, 12, (0, -.05, .25), 5, 170, (1300, 1000))}
def vise(n):
    az, el, c, d, f, t = VUE[n]; a, e = D(az), D(el); v = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))); cam.location = Vector(c) + v * d; cam.rotation_euler = v.to_track_quat('Z', 'Y').to_euler(); cam.data.lens = f; sc.render.resolution_x, sc.render.resolution_y = t; R = Matrix.Rotation(a, 3, 'Z')
    for o, u in LA: o.rotation_euler = (R @ Vector(u)).to_track_quat('Z', 'Y').to_euler()
    for m in bpy.data.materials:
        if m.node_tree and 'BORD' in m.node_tree.nodes: m.node_tree.nodes['BORD'].inputs[1].default_value = (R @ Vector((.75, .60, .30))).normalized()
def rend(n, f): vise(n); sc.render.filepath = f'{OUT}/{f}.png'; bpy.ops.render.render(write_still=True)
if 'blend' in args: bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'heros-v4.blend'), compress=True)
print('triangles', sum(len(o.data.polygons) * 2 for o in OB.values()), flush=True)
for n in VUES:
    if n in VUE: rend(n, n)
