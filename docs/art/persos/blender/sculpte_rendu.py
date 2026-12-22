def pose_garde(): pass
pose_test = pose_garde
bas_ = min(co_(o)[:, 2].min() for o in OBJ if o.name.startswith('Semelle'))
for o in OBJ: pose_co(o, co_(o) - np.array((0, 0, bas_)))
exec(src[src.index('# ------------------------------------------------------------------ decor'):src.index("pose_garde()\nif 'argile'")])
VUE.update(jambes=(28, 6, (0, 0, .5), 5, 150, (1000, 1100)), haut=(24, 4, (0, 0, 1.45), 5, 150, (1100, 1100)), thaut=(20, 45, (0, 0, 1.80), 3, 150, (1000, 1000)), tprof=(90, 2, (0, -.02, 1.80), 3, 150, (1000, 1000)), tdos=(200, 10, (0, -.02, 1.80), 3, 150, (1000, 1000)))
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
        cu = lisse(((P - lisse(P, E_, k, .6)) * n).sum(1)[:, None], E_, 2, .5)[:, 0]; q = np.stack([ao, np.clip(cu / .0030, -1, 1) * .5 + .5, np.zeros(nv), np.ones(nv)], 1)
        me.color_attributes.new('peint', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', q.ravel().astype(F))
    # ---- visage peint a plat, projete de face sur le volume
    RX, RZ = 2048, 2048; gx = np.linspace(-.1, .1, RX); gz = np.linspace(1.65, 1.85, RZ); X, Zz = np.meshgrid(gx, gz); img = np.zeros((RZ, RX, 4)); px = .2 / RX
    hx = lambda h: np.array(lin(h)[:3])
    def pose_t(d, c, al=1, flou=1.3): a = np.clip(.5 - d / (px * flou), 0, 1) * al; img[..., :3] = img[..., :3] * (1 - a[..., None]) + hx(c) * a[..., None]; img[..., 3] = a + img[..., 3] * (1 - a)
    for s in (1, -1):
        U = X * s; T_ = np.clip((U - .0150) / .0375, 0, 1); axe = 1.7690 + .0042 * T_; ht = axe + .0097 * np.sin(pi * T_ ** .74) ** .66; bs = axe - .0062 * np.sin(pi * T_ ** 1.3) ** .80; hors = np.maximum(.0150 - U, U - .0525)
        oeil = np.maximum(np.maximum(Zz - ht, bs - Zz), hors); pose_t(oeil, '#efe4da')
        ix, iz = .0335, 1.7726; ri = np.hypot(U - ix, (Zz - iz) * .92)
        pose_t(np.maximum(ri - .0098, oeil), '#3a1c10'); pose_t(np.maximum(ri - .0086, oeil), '#a85f22'); pose_t(np.maximum(np.hypot(U - ix, Zz - iz + .0030) - .0050, oeil), '#e8a83e', .85, 14); pose_t(np.maximum(ri - .0040, oeil), '#1c0e0c')
        pose_t(np.maximum(oeil, ht - .0030 - Zz), '#4a2420', .80, 12)
        pose_t(np.hypot(X - s * ix + .0026, Zz - iz - .0034) - .0019, '#fffaf0'); pose_t(np.hypot(X - s * ix - .0030, Zz - iz + .0036) - .0009, '#fff0d0', .8)
        e_ = .0011 + .0025 * T_ ** .9; pose_t(np.maximum(np.maximum(ht - .0004 - Zz, Zz - ht - e_), hors - .0004), '#1f0f10')                       # cils du haut
        ex = np.clip((U - .0500) / .0050, 0, 1); pose_t(np.maximum(np.abs(Zz - (1.7738 + .0030 * ex)) - .0017 * (1 - ex), np.maximum(.0495 - U, U - .0565)), '#1f0f10')
        pose_t(np.maximum(np.abs(Zz - bs + .0002) - .00055 * np.clip(T_ * 1.6 - .3, 0, 1), hors), '#5a2a26')
        tp = np.clip((U - .020) / .030, 0, 1); pose_t(np.maximum(np.abs(Zz - ht - .0040 - .0008 * tp) - .00045 * np.sin(pi * tp), np.maximum(.020 - U, U - .050)), '#8a4638', .9)
        ts = np.clip((U - .0095) / .0500, 0, 1); m_ = 1.7826 + .0185 * np.sin(ts * 1.75) - .0060 * ts ** 4 + (.0020 * ts if s > 0 else 0); ep = .0042 * (1 - ts) ** .55 * np.clip(ts * 7 + .5, 0, 1) + .0003
        pose_t(np.maximum(np.abs(Zz - m_) - ep * (1 + .10 * np.sin((U * 1.6 + Zz) * 2600)), np.maximum(.0095 - U, U - .0590)), '#30130f')
    bo_ = 1.7052 + .0028 * (np.abs(X) / .024) ** 2 + .0016 * X / .024 - .0007 * np.exp(-(X / .004) ** 2); la_ = np.clip(1 - np.abs(X - .0006) / .0245, 0, 1)
    pose_t(np.abs(Zz - bo_) - .00095 * la_ ** .5, '#4a1c1c'); pose_t(np.maximum(np.abs(Zz - bo_ + .0052) - .0030 * la_ ** .7, np.abs(X) - .014), '#c4705a', .38, 10)
    I_ = bpy.data.images.new('visage', RX, RZ, float_buffer=True, alpha=True); I_.colorspace_settings.name = 'Linear Rec.709'; I_.alpha_mode = 'CHANNEL_PACKED'; I_.pixels.foreach_set(img.astype(F).ravel()); I_.pack()
    mv = M['peau'].copy(); mv.name = 'Peau visage'; nt = mv.node_tree; em = next(n for n in nt.nodes if n.type == 'EMISSION'); prec = em.inputs[0].links[0].from_socket; N = nt.nodes.new; L = nt.links.new
    at = N('ShaderNodeAttribute'); at.attribute_name = 'repos'; se = N('ShaderNodeSeparateXYZ'); L(at.outputs['Vector'], se.inputs[0]); cb = N('ShaderNodeCombineXYZ')
    def lie(o_, d, m_, j): q = N('ShaderNodeMath'); q.operation = 'MULTIPLY_ADD'; q.inputs[1].default_value = m_; q.inputs[2].default_value = d; L(o_, q.inputs[0]); L(q.outputs[0], cb.inputs[j])
    lie(se.outputs[0], .5, 5, 0); lie(se.outputs[2], -8.25, 5, 1); ti = N('ShaderNodeTexImage'); ti.image = I_; ti.extension = 'CLIP'; ti.interpolation = 'Cubic'; L(cb.outputs[0], ti.inputs[0])
    av = N('ShaderNodeMath'); av.operation = 'LESS_THAN'; av.inputs[1].default_value = -.055; L(se.outputs[1], av.inputs[0]); pr = N('ShaderNodeMath'); pr.operation = 'MULTIPLY'; L(av.outputs[0], pr.inputs[0]); L(ti.outputs['Alpha'], pr.inputs[1])
    mx_ = N('ShaderNodeMix'); mx_.data_type = 'RGBA'; s_ = [i for i in mx_.inputs if i.enabled]; L(pr.outputs[0], s_[0]); L(prec, s_[1]); L(ti.outputs['Color'], s_[2]); L([o for o in mx_.outputs if o.enabled][0], em.inputs[0]); BU.data.materials[0] = mv
    EPC = dict(Buste=.0024, Bras=.0028, Main=.0022, Cheveux=.0026, Haut=.0030, Biais=.0012, Boucle=.0016, Sangles=.0018, Bout=.0014)
    for o in OBJ: contour(o, next((e for k, e in EPC.items() if o.name.startswith(k)), .0028))
if 'blend' in args: bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'heros-v2.blend'), compress=True)
log('triangles', sum(len(o.data.polygons) * 2 for o in OBJ))
for n in VUES: vise(*VUE[n]); sc.render.filepath = f'{OUT}/{n}.png'; bpy.ops.render.render(write_still=True)
log('rendus finis')
