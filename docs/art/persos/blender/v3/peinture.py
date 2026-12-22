"""Couleur : une teinte peinte par point, ombre coloree et nette mais douce, reflet, lumiere de bord, contour fin."""
def matiere(nom, ombre, noir, seuil=(.16, .34), reflet=0, rug=.35, bord=.5, haut=.12, sature=1.0):
    m = bpy.data.materials.new(nom); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; L = nt.links.new
    def ma(op, a, b=0, clamp=False):
        n = N('ShaderNodeMath'); n.operation = op; n.use_clamp = clamp
        for i, v in enumerate((a, b)): L(v, n.inputs[i]) if hasattr(v, 'node') else setattr(n.inputs[i], 'default_value', v)
        return n.outputs[0]
    def pal(x, a, b): n = N('ShaderNodeMapRange'); n.interpolation_type = 'SMOOTHSTEP'; L(x, n.inputs[0]); n.inputs[1].default_value = a; n.inputs[2].default_value = b; return n.outputs[0]
    def mix(f, a, b, mode='MIX'):
        n = N('ShaderNodeMix'); n.data_type = 'RGBA'; n.blend_type = mode; s = [i for i in n.inputs if i.enabled]
        for i, v in enumerate((f, a, b)): L(v, s[i]) if hasattr(v, 'node') else setattr(s[i], 'default_value', v)
        return next(o for o in n.outputs if o.enabled)
    at = N('ShaderNodeAttribute'); at.attribute_name = 'teinte'; fi = N('ShaderNodeAttribute'); fi.attribute_name = 'filet'; T = mix(pal(fi.outputs['Fac'], -.0003, .0003), at.outputs['Color'], lin('#c8923e')); ao = N('ShaderNodeAttribute'); ao.attribute_name = 'ao'; sp = N('ShaderNodeSeparateColor'); L(ao.outputs['Color'], sp.inputs[0]); AO, AR = sp.outputs[0], sp.outputs[1]
    d = N('ShaderNodeBsdfDiffuse'); d.inputs[0].default_value = (1, 1, 1, 1); s2 = N('ShaderNodeShaderToRGB'); L(d.outputs[0], s2.inputs[0]); bw = N('ShaderNodeRGBToBW'); L(s2.outputs[0], bw.inputs[0]); lu = bw.outputs[0]
    lu = ma('MULTIPLY', lu, ma('ADD', .45, ma('MULTIPLY', AO, .55))); k = pal(lu, *seuil); omb = mix(1.0, T, lin(ombre), 'MULTIPLY'); c = mix(k, omb, T)
    c = mix(ma('MULTIPLY', pal(lu, .45, 1.0), haut * 4, True), c, mix(1.0, c, (1.32, 1.24, 1.10, 1), 'MULTIPLY'))
    c = mix(ma('MULTIPLY', ma('SUBTRACT', 1, pal(AO, .10, .62)), .80), c, mix(1.0, T, lin(noir), 'MULTIPLY'))                                                       # creux
    c = mix(ma('MULTIPLY', pal(AR, .56, .80), ma('MULTIPLY', k, .55)), c, mix(1.0, c, (1.55, 1.45, 1.30, 1), 'MULTIPLY'))                                                                # aretes
    c = mix(ma('MULTIPLY', ma('SUBTRACT', 1, pal(AR, .20, .47)), .50), c, mix(1.0, c, lin(ombre), 'MULTIPLY'))                                                         # plis et sillons
    if reflet:
        g = N('ShaderNodeBsdfGlossy') if hasattr(bpy.types, 'ShaderNodeBsdfGlossy') else N('ShaderNodeBsdfAnisotropic'); g.inputs['Roughness'].default_value = rug; s3 = N('ShaderNodeShaderToRGB'); L(g.outputs[0], s3.inputs[0]); b3 = N('ShaderNodeRGBToBW'); L(s3.outputs[0], b3.inputs[0]); c = mix(ma('MULTIPLY', pal(b3.outputs[0], .55, 1.15), reflet), c, (1, .96, .90, 1), 'SCREEN')
    lw = N('ShaderNodeLayerWeight'); lw.inputs[0].default_value = .5; ge = N('ShaderNodeNewGeometry'); bo = N('ShaderNodeVectorMath'); bo.operation = 'DOT_PRODUCT'; bo.name = 'BORD'; L(ge.outputs['Normal'], bo.inputs[0])
    c = mix(ma('MULTIPLY', ma('MULTIPLY', pal(lw.outputs['Facing'], .60, .82), pal(bo.outputs['Value'], .25, .55)), ma('MULTIPLY', pal(AO, .4, .8), bord)), c, lin('#aebcf5'), 'SCREEN')
    e = N('ShaderNodeEmission'); L(c, e.inputs[0]); o = N('ShaderNodeOutputMaterial'); L(e.outputs[0], o.inputs[0]); return m
MA = dict(visage=matiere('Visage', '#cd9fa8', '#8a5562', (.10, .34), .04, .46, .16, .09), peau=matiere('Peau', '#cd9fa8', '#8a5562', (.32, .60), .03, .46, .40, .10), poil=matiere('Poil', '#a090b0', '#605070', bord=.1, haut=0), cheveu=matiere('Cheveux', '#8f82a8', '#5a4c70', (.14, .32), 0, .34, .40, .12),
          tissu=matiere('Tissu', '#8b84b4', '#5b5078', (.34, .60), 0, .5, .45, .10), cuir=matiere('Cuir', '#8c7c9c', '#584860', (.30, .54), .07, .46, .45, .10), metal=matiere('Metal', '#8a6a78', '#5a4050', (.20, .38), .85, .22, .6, .15))
def oeil_mat():
    m = bpy.data.materials.new('Oeil'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); a = nt.nodes.new('ShaderNodeAttribute'); a.attribute_name = 'teinte'; e = nt.nodes.new('ShaderNodeEmission'); o = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(a.outputs['Color'], e.inputs[0]); nt.links.new(e.outputs[0], o.inputs[0]); return m
MA['oeil'] = oeil_mat()
def contour_mat():
    m = bpy.data.materials.new('Contour'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; g = N('ShaderNodeNewGeometry'); tr = N('ShaderNodeBsdfTransparent'); mx = N('ShaderNodeMixShader'); e = N('ShaderNodeEmission'); o = N('ShaderNodeOutputMaterial'); at = N('ShaderNodeAttribute'); at.attribute_name = 'teinte'
    mu = N('ShaderNodeMix'); mu.data_type = 'RGBA'; s = [i for i in mu.inputs if i.enabled]; s[0].default_value = .16; s[1].default_value = lin('#1a1226'); nt.links.new(at.outputs['Color'], s[2]); nt.links.new(next(q for q in mu.outputs if q.enabled), e.inputs[0])
    nt.links.new(g.outputs['Backfacing'], mx.inputs[0]); nt.links.new(e.outputs[0], mx.inputs[1]); nt.links.new(tr.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], o.inputs[0]); m.surface_render_method = 'DITHERED'; m.use_backface_culling = True; m.use_backface_culling_shadow = True; return m
MC = contour_mat()
def ombrage():
    """Creux, calcules d'un coup sur tout le perso."""
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 12 if VITE else 32; pr = bpy.context.preferences.addons['cycles'].preferences
    try:
        pr.compute_device_type = 'OPTIX'; pr.refresh_devices()
        for d in pr.devices: d.use = d.type == 'OPTIX'
        sc.cycles.device = 'GPU'
    except TypeError: pass
    w = bpy.data.worlds.new('AO'); sc.world = w; w.light_settings.distance = .14; sc.render.bake.target = 'VERTEX_COLORS'; PV = [co_(o) for o in OBJ]; dec = np.cumsum([0] + [len(p) for p in PV]); LV = np.concatenate([lit(o.data.loops, 'vertex_index', len(o.data.loops), np.int32) + d for o, d in zip(OBJ, dec)]); T = brut('tout', np.concatenate(PV), LV.reshape(-1, 4), False)
    for o in OBJ: o.hide_render = True
    T.data.materials.append(MA['tissu']); T.data.color_attributes.active_color = T.data.color_attributes.new('ao', 'FLOAT_COLOR', 'POINT')
    for o in bpy.data.objects: o.select_set(o == T)
    bpy.context.view_layer.objects.active = T; bpy.ops.object.bake(type='AO'); A = lit(T.data.color_attributes['ao'].data, 'color', dec[-1] * 4).reshape(-1, 4)[:, :1]; bpy.data.objects.remove(T); log('occlusion', dec[-1])
    for o in OBJ: o.hide_render = False
    return [A[a:b] for a, b in zip(dec[:-1], dec[1:])]
EPC = dict(Tete=.0011, Oeil=0, Cils=0, Sourcil=0, Meche=.0011, Calotte=0, Main=.0014)
for o, A in zip(OBJ, ombrage()):
    me = o.data; n = len(me.vertices); E_ = aretes(o); P = co_(o); L_ = np.linalg.norm(P[E_[:, 0]] - P[E_[:, 1]], axis=1).mean(); A = lisse(A, E_, 5, .6)[:, 0]; k = int(min(24, max(2, (.0065 / L_) ** 2))); cu = lisse(((P - lisse(P, E_, k, .6)) * no_(o)).sum(1)[:, None], E_, 2, .5)[:, 0]
    if o.name.startswith('Tete'):                                                 # joues et machoire : lumiere plus calme, traits intacts
        rz = lit_repos(o); N0 = no_(o); Q = lisse(P, E_, 220, .9); pose_co(o, Q); N1 = no_(o); pose_co(o, P); bn = np.interp(rz[:, 2], [1.742, 1.750], [.0185, .0115]); w = .88 * sst(np.abs(rz[:, 0]) - bn, 0, .009) * (1 - sst(rz[:, 2], 1.752, 1.766)) * sst(rz[:, 2], 1.664, 1.690) * sst(-rz[:, 1], -.005, .02); w = lisse(w[:, None], E_, 20, .8); NN = N0 * (1 - w) + N1 * w; NN /= np.linalg.norm(NN, axis=1)[:, None]; me.normals_split_custom_set_from_vertices(NN.astype(F).tolist())
    if o.name.startswith('Tete'): rz = lit_repos(o); v = sst(-rz[:, 1], .02, .05) * sst(rz[:, 2], 1.66, 1.68); A = A * (1 - .55 * v) + .90 * .55 * v; cu = cu * (1 - .8 * v)
    me.color_attributes.new('ao', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', np.stack([A, np.clip(cu / .0022, -1, 1) * .5 + .5, np.zeros(n), np.ones(n)], 1).astype(F).ravel())
    g_, K, *fl = COUL.get(o.name) or COUL.get(o.name.split('.')[0]) or ('peau', PEAU); me.attributes.new('filet', 'FLOAT', 'POINT').data.foreach_set('value', np.asarray(fl[0] if fl else np.full(n, -1), F)); K = np.tile(np.array(lin(K)[:3]), (n, 1)) if isinstance(K, str) else K
    me.color_attributes.new('teinte', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', np.concatenate([K, np.ones((n, 1))], 1).astype(F).ravel()); me.materials.clear(); me.materials.append(MA[g_]); e = next((v for q, v in EPC.items() if o.name.startswith(q)), .0017)
    if e: me.materials.append(MC); s = o.modifiers.new('Contour', 'SOLIDIFY'); s.thickness = e; s.offset = 1; s.use_flip_normals = True; s.material_offset = 1; s.use_rim = False
    if e and o.name in ('Tete', 'Torse'):                                            # pas de trait a la jonction du cou
        rz = lit_repos(o); p_ = sst(rz[:, 2], 1.668, 1.690) if o.name == 'Tete' else 1 - sst(rz[:, 2], 1.590, 1.610) * (np.abs(rz[:, 0]) < .1)
        if o.name == 'Tete': X_, Y_, Z_ = np.abs(rz.T); p_ = p_ * (1 - .97 * sst(-rz[:, 1], -.030, -.010) * sst(Z_, 1.685, 1.695) * (1 - sst(Z_, 1.766, 1.772)) * sst(X_, .024, .030)) * (1 - .97 * sst(-rz[:, 1], .045, .055) * sst(Z_, 1.764, 1.770) * (1 - sst(Z_, 1.800, 1.806)) * sst(X_, .012, .018))
        q_ = np.round(np.maximum(p_, .02) * 20).astype(int); g_ = o.vertex_groups.new(name='trait')
        for k in np.unique(q_): g_.add(np.flatnonzero(q_ == k).tolist(), float(k) / 20, 'REPLACE')
        s.vertex_group = 'trait'
