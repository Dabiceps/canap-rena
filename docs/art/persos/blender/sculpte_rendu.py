def pose_garde(): pass
pose_test = pose_garde
bas_ = min([co_(o)[:, 2].min() for o in OBJ if o.name.startswith('Semelle')] or [-.012])
for o in OBJ: pose_co(o, co_(o) - np.array((0, 0, bas_)))
exec(src[src.index('# ------------------------------------------------------------------ decor'):src.index("pose_garde()\nif 'argile'")])
VUE.update(gros=(24, 2, (.012, -.03, 1.775), 3, 260, (1200, 1200)), grosface=(4, 2, (.012, -.03, 1.775), 3, 260, (1200, 1200)), jambes=(28, 6, (0, 0, .5), 5, 150, (1000, 1100)), haut=(24, 4, (0, 0, 1.45), 5, 150, (1100, 1100)), thaut=(20, 45, (0, 0, 1.80), 3, 150, (1000, 1000)), tprof=(90, 2, (0, -.02, 1.80), 3, 150, (1000, 1000)), tdos=(200, 10, (0, -.02, 1.80), 3, 150, (1000, 1000)))
if 'argile' in args:
    a_ = bpy.data.materials.new('argile'); a_.use_nodes = True; b_ = next(n for n in a_.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b_.inputs['Base Color'].default_value = (.42, .38, .35, 1); b_.inputs['Roughness'].default_value = .55; si[1].default_value = (.25, .27, .32, 1)
    for o in OBJ: o.data.materials[0] = a_
else:
    # ---- creux et aretes, pour la peinture
    SOL.hide_render = True; w.light_settings.distance = .16; sc.render.engine = 'CYCLES'; sc.cycles.samples = 24
    pr_ = bpy.context.preferences.addons['cycles'].preferences                                  # carte graphique si possible
    for ty in ('OPTIX', 'CUDA', 'HIP', 'ONEAPI'):
        try: pr_.compute_device_type = ty; pr_.refresh_devices(); ok_ = [d for d in pr_.devices if d.type == ty]
        except TypeError: continue
        if ok_:
            for d in pr_.devices: d.use = d.type == ty
            sc.cycles.device = 'GPU'; log('ombrage sur', ty); break
    sc.render.bake.target = 'VERTEX_COLORS'
    # tout le perso en un seul maillage pour ce calcul : une scene a preparer au lieu de 29
    PV = [co_(o) for o in OBJ]; dec = np.cumsum([0] + [len(p) for p in PV]); tot = bpy.data.meshes.new('tout'); LV, LT = [], []
    for o, d_ in zip(OBJ, dec): m_ = o.data; LV.append(lit(m_.loops, 'vertex_index', len(m_.loops)).astype(np.int32) + d_); LT.append(lit(m_.polygons, 'loop_total', len(m_.polygons)).astype(np.int32)); o.hide_render = True
    LV, LT = np.concatenate(LV), np.concatenate(LT); tot.vertices.add(dec[-1]); tot.vertices.foreach_set('co', np.concatenate(PV).ravel().astype(F)); tot.loops.add(len(LV)); tot.loops.foreach_set('vertex_index', LV); tot.polygons.add(len(LT)); tot.polygons.foreach_set('loop_start', np.concatenate([[0], np.cumsum(LT)[:-1]]).astype(np.int32)); tot.polygons.foreach_set('use_smooth', [True] * len(LT)); tot.update(calc_edges=True)
    tot.materials.append(OBJ[0].data.materials[0]); TO = bpy.data.objects.new('tout', tot); col.objects.link(TO)
    for o in bpy.data.objects: o.select_set(False)
    tot.color_attributes.active_color = tot.color_attributes.new('ao', 'FLOAT_COLOR', 'POINT'); TO.select_set(True); bpy.context.view_layer.objects.active = TO; bpy.ops.object.bake(type='AO'); log('occlusion'); sc.render.engine = 'BLENDER_EEVEE'
    AO = lit(tot.color_attributes['ao'].data, 'color', dec[-1] * 4).reshape(-1, 4)[:, :1].astype(float); bpy.data.objects.remove(TO)
    for o in OBJ: o.hide_render = False
    for o, d_ in zip(OBJ, dec):
        me = o.data; nv = len(me.vertices); E_ = aretes(o); P = co_(o); n = no_(o); L_ = np.linalg.norm(P[E_[:, 0]] - P[E_[:, 1]], axis=1).mean()
        ao = lisse(AO[d_:d_ + nv], E_, 4, .6)[:, 0]; k = min(24, max(2, int((.0085 / L_) ** 2)))
        cu = lisse(((P - lisse(P, E_, k, .6)) * n).sum(1)[:, None], E_, 2, .5)[:, 0]
        if o is BU:                                                       # visage : ni taches ni aretes parasites, normales d'un oeuf lisse
            Rp = lit(me.attributes['repos'].data, 'vector', nv * 3).reshape(-1, 3); vis = sst(Rp[:, 2], 1.655, 1.675) * (1 - sst(Rp[:, 1], .0, .03)); ao = ao * (1 - .75 * vis) + .92 * .75 * vis; cu = cu * (1 - .92 * vis)
            g_ = (Rp - np.array((0, .012, 1.768))) / np.array((.068, .108, .150)) ** 2; g_ /= np.linalg.norm(g_, axis=1)[:, None]; g_ = g_ @ np.array(matrice('Head').to_3x3()).T; nez = np.exp(-(Rp[:, 0] / .010) ** 2 - ((Rp[:, 2] - 1.732) / .020) ** 2); k_ = (vis * (.88 - .45 * nez))[:, None]; nn = n * (1 - k_) + g_ * k_; nn /= np.linalg.norm(nn, axis=1)[:, None]; me.normals_split_custom_set_from_vertices(nn.astype(F).tolist())
        q = np.stack([ao, np.clip(cu / .0030, -1, 1) * .5 + .5, np.zeros(nv), np.ones(nv)], 1)
        me.color_attributes.new('peint', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', q.ravel().astype(F))
    # ---- visage peint a plat, projete de face sur le volume
    RX, RZ = 2048, 2048; gx = np.linspace(-.1, .1, RX); gz = np.linspace(1.65, 1.85, RZ); X, Zz = np.meshgrid(gx, gz); img = np.zeros((RZ, RX, 4)); px = .2 / RX
    hx = lambda h: np.array(lin(h)[:3])
    def pose_t(d, c, al=1, flou=1.3): a = np.clip(.5 - d / (px * flou), 0, 1) * al; img[..., :3] = img[..., :3] * (1 - a[..., None]) + hx(c) * a[..., None]; img[..., 3] = a + img[..., 3] * (1 - a)
    def deg(d, h0, h1, stops, flou=1.3):                                     # aplat en degrade vertical
        k = np.clip((Zz - h0) / (h1 - h0), 0, 1); a = np.clip(.5 - d / (px * flou), 0, 1); C_ = np.stack([hx(q) for q in stops]); p_ = np.linspace(0, 1, len(stops)); Q = np.stack([np.interp(k, p_, C_[:, i]) for i in range(3)], -1)
        img[..., :3] = img[..., :3] * (1 - a[..., None]) + Q * a[..., None]; img[..., 3] = a + img[..., 3] * (1 - a)
    for s in (1, -1):
        U = X * s; x0, x1 = .0165, .0545; T_ = np.clip((U - x0) / (x1 - x0), 0, 1); axe = 1.7585 + .0060 * T_; hors = np.maximum(x0 - U, U - x1)
        ht = axe + .0100 * np.sin(pi * T_ ** .72) ** .62; bs = axe - .0074 * np.sin(pi * T_ ** 1.35) ** .70; oeil = np.maximum(np.maximum(Zz - ht, bs - Zz), hors)
        pose_t(oeil, '#f3efe9'); pose_t(np.maximum(oeil, ht - .0042 - Zz), '#a9a6c4', .75, 9)
        ix, iz = .0352, 1.7618; ri = (np.hypot((U - ix) / .0092, (Zz - iz) / .0122) - 1) * .0100
        pose_t(np.maximum(ri, oeil), '#141331'); deg(np.maximum(ri + .0012, oeil), iz - .0100, iz + .0085, ('#a9f3ff', '#58c8f2', '#2a78c4', '#1c2f74')); pose_t(np.maximum((np.hypot((U - ix) / .0036, (Zz - iz) / .0052) - 1) * .0043, oeil), '#0f0d24')
        pose_t(np.maximum((np.hypot((X - s * ix + .0034) / .0024, (Zz - iz - .0050) / .0029) - 1) * .0026, oeil), '#ffffff'); pose_t(np.maximum(np.hypot(X - s * ix - .0034, Zz - iz + .0056) - .0012, oeil), '#e6fbff')
        ep = .0010 + .0032 * T_ ** 1.1; pose_t(np.maximum(np.maximum(ht - .0008 - Zz, Zz - ht - ep), hors - .0003), '#17122a')                    # trait du haut, epais vers le coin
        ex = np.clip((U - .0525) / .0085, 0, 1); pose_t(np.maximum(np.abs(Zz - (1.7668 + .0034 * ex)) - .0028 * (1 - ex) ** 1.2, np.maximum(.0525 - U, U - .0610)), '#17122a')
        tb = np.clip((T_ - .38) / .62, 0, 1); pose_t(np.maximum(np.abs(Zz - bs + .0003) - .0008 * np.sin(pi * np.clip(tb * .8 + .1, 0, 1)), np.maximum(x0 + .38 * (x1 - x0) - U, hors)), '#4a2230')
        tp = np.clip((U - .022) / .031, 0, 1); pose_t(np.maximum(np.abs(Zz - ht - .0058 - .0008 * tp) - .00050 * np.sin(pi * tp), np.maximum(.022 - U, U - .053)), '#8a4a40', .9)
        ts = np.clip((U - .0120) / .0520, 0, 1); m_ = 1.7805 + .0135 * np.sin(ts * 2.05) - .0010 * ts; ep = .0037 * (1 - ts ** 2.2) + .0002; so = np.maximum(np.abs(Zz - m_) - ep, np.maximum(.0120 + (Zz - m_) * .55 - U, U - .0640))
        if s < 0: so = np.maximum(so, .0013 - np.abs((U - .0440) * .90 + (Zz - 1.7925) * .44))                                                  # l'entaille
        pose_t(so, '#1d1735')
    bo_ = 1.6985 + .0022 * (np.abs(X) / .017) ** 2 + .0014 * X / .017; la_ = np.clip(1 - np.abs(X - .001) / .0175, 0, 1)
    pose_t(np.maximum(np.abs(Zz - bo_) - (.00055 + .0004 * np.abs(X) / .017), np.abs(X - .001) - .0170), '#4a1c22'); pose_t(np.maximum(np.abs(Zz - 1.6895) - .0011 * np.clip(1 - np.abs(X) / .0065, 0, 1) ** .6, np.abs(X) - .0065), '#a55a48', .85, 3)
    pose_t(np.maximum(np.abs(Zz - 1.7205 - .0003 * np.abs(X) / .004) - .0013 * np.clip(1 - np.abs(X + .0005) / .0062, 0, 1) ** .7, np.abs(X + .0005) - .0062), '#8a4336', .9, 2.5)
    I_ = bpy.data.images.new('visage', RX, RZ, float_buffer=True, alpha=True); I_.colorspace_settings.name = 'Linear Rec.709'; I_.alpha_mode = 'CHANNEL_PACKED'; I_.pixels.foreach_set(img.astype(F).ravel()); I_.pack()
    mv = M['peau'].copy(); mv.name = 'Peau visage'; nt = mv.node_tree; em = next(n for n in nt.nodes if n.type == 'EMISSION'); prec = em.inputs[0].links[0].from_socket; N = nt.nodes.new; L = nt.links.new
    at = N('ShaderNodeAttribute'); at.attribute_name = 'repos'; se = N('ShaderNodeSeparateXYZ'); L(at.outputs['Vector'], se.inputs[0]); cb = N('ShaderNodeCombineXYZ')
    def lie(o_, d, m_, j): q = N('ShaderNodeMath'); q.operation = 'MULTIPLY_ADD'; q.inputs[1].default_value = m_; q.inputs[2].default_value = d; L(o_, q.inputs[0]); L(q.outputs[0], cb.inputs[j])
    lie(se.outputs[0], .5, 5, 0); lie(se.outputs[2], -8.25, 5, 1); ti = N('ShaderNodeTexImage'); ti.image = I_; ti.extension = 'CLIP'; ti.interpolation = 'Cubic'; L(cb.outputs[0], ti.inputs[0])
    av = N('ShaderNodeMath'); av.operation = 'LESS_THAN'; av.inputs[1].default_value = -.018; L(se.outputs[1], av.inputs[0]); pr = N('ShaderNodeMath'); pr.operation = 'MULTIPLY'; L(av.outputs[0], pr.inputs[0]); L(ti.outputs['Alpha'], pr.inputs[1])
    mx_ = N('ShaderNodeMix'); mx_.data_type = 'RGBA'; s_ = [i for i in mx_.inputs if i.enabled]; L(pr.outputs[0], s_[0]); L(prec, s_[1]); L(ti.outputs['Color'], s_[2]); L([o for o in mx_.outputs if o.enabled][0], em.inputs[0]); BU.data.materials[0] = mv
    EPC = dict(Buste=.0024, Bras=.0028, Main=.0022, Cheveux=.0017, Calotte=.0012, Haut=.0030, Biais=.0012, Boucle=.0016, Sangles=.0018, Bout=.0014)
    for o in OBJ: contour(o, next((e for k, e in EPC.items() if o.name.startswith(k)), .0028))
    # contour affine sur le nez et la bouche : le trait y est dessine, pas herite du volume
    Rp = lit(BU.data.attributes['repos'].data, 'vector', len(BU.data.vertices) * 3).reshape(-1, 3); po = 1 - .93 * np.exp(-(Rp[:, 0] / .016) ** 4 - ((Rp[:, 2] - 1.722) / .032) ** 4) * (Rp[:, 1] < -.05); g_ = BU.vertex_groups.new(name='trait'); q_ = np.round(po * 20).astype(int)
    for k in np.unique(q_): g_.add(np.flatnonzero(q_ == k).tolist(), float(k) / 20, 'REPLACE')
    mo = next(m for m in BU.modifiers if m.type == 'SOLIDIFY'); mo.vertex_group = 'trait'
if 'blend' in args: bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'heros-v2.blend'), compress=True)
log('triangles', sum(len(o.data.polygons) * 2 for o in OBJ))
for n in VUES: vise(*VUE[n]); sc.render.filepath = f'{OUT}/{n}.png'; bpy.ops.render.render(write_still=True)
log('rendus finis')
