"""Heros commun homme : corps sculpte, tenue simple en tissu simule, couleur peinte, squelette, rendus.
blender -b --factory-startup -P heros.py -- <dossier absolu> [tq,face,...] [sans-blend] [argile]"""
import bpy, bmesh, math, sys, os, time
import numpy as np
ICI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, ICI)
import corps
from corps import HC, GT, tete, rayon_tete
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
from math import sin, cos, pi, radians, exp
T0 = time.time()
def log(*a): print('VERIF', round(time.time() - T0, 1), *a, flush=True)
args = sys.argv[sys.argv.index('--') + 1:]
CUIT = 'cuire' in args                                                        # version jeu : couleur sans lumiere, pour les textures
OUT = args[0]; VUES = args[1].split(',') if len(args) > 1 else ['tq', 'face', 'profil', 'dos', 'tete', 'jeu']
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; col = sc.collection
def lin(h):
    h = h.lstrip('#'); c = [int(h[i:i+2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c) + (1,)
def ss(x, a, b):
    t = max(0, min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t)
def pl(x, a, b, e): return ss(x, a - e, a + e) * (1 - ss(x, b - e, b + e))

# ------------------------------------------------------------------ matiere peinte : noir des creux, ombre, base, lumiere
def peint(nom, noir, ombre, base, clair, brosse=.16, seuil=.26, haut=.80, k_ao=1.0, k_ar=1.0, grad=.18, visage=False, rim=.55):
    m = bpy.data.materials.new(nom); nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; L = nt.links.new
    def ma(op, a, b=0, clamp=False):
        n = N('ShaderNodeMath'); n.operation = op; n.use_clamp = clamp
        for i, v in enumerate((a, b)):
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            else: L(v, n.inputs[i])
        return n.outputs[0]
    def mix(f, a, b):
        n = N('ShaderNodeMix'); n.data_type = 'RGBA'; s = [i for i in n.inputs if i.enabled]
        for i, v in enumerate((f, a, b)):
            if isinstance(v, (int, float, tuple)): s[i].default_value = v
            else: L(v, s[i])
        return [o for o in n.outputs if o.enabled][0]
    def vec(op, a, b=None):
        n = N('ShaderNodeVectorMath'); n.operation = op
        for i, v in enumerate((a, b)):
            if v is None: continue
            if isinstance(v, tuple): n.inputs[i].default_value = v
            else: L(v, n.inputs[i])
        return n
    def seuil_(v, s, d): return ma('MULTIPLY', ma('SUBTRACT', v, s), d, True)
    at = N('ShaderNodeAttribute'); at.attribute_name = 'peint'; sp = N('ShaderNodeSeparateColor'); L(at.outputs['Color'], sp.inputs[0])
    ao, ar = sp.outputs[0], ma('SUBTRACT', sp.outputs[1], .5)
    rp = N('ShaderNodeAttribute'); rp.attribute_name = 'repos'           # position au repos : la peinture suit le perso
    d = N('ShaderNodeBsdfDiffuse'); d.inputs['Color'].default_value = (1, 1, 1, 1)
    s2 = N('ShaderNodeShaderToRGB'); L(d.outputs[0], s2.inputs[0]); bw = N('ShaderNodeRGBToBW'); L(s2.outputs[0], bw.inputs[0]); lu = bw.outputs[0]
    ge = N('ShaderNodeNewGeometry')
    do = vec('DOT_PRODUCT', ge.outputs['Normal'], (0, 0, 1)); do.name = 'SOLEIL'
    if visage:
        ra = vec('NORMALIZE', vec('SUBTRACT', rp.outputs['Vector'], tuple(HC + Vector((0, .03, .01)))).outputs[0])
        sm = vec('ADD', vec('MULTIPLY', ge.outputs['Normal'], (.50,) * 3).outputs[0], vec('MULTIPLY', ra.outputs[0], (.50,) * 3).outputs[0])
        L(vec('NORMALIZE', sm.outputs[0]).outputs[0], do.inputs[0]); lu = ma('MULTIPLY', do.outputs['Value'], .95)
    if CUIT: sn = N('ShaderNodeSeparateXYZ'); L(ge.outputs['Normal'], sn.inputs[0]); lu = ma('ADD', .55, ma('MULTIPLY', sn.outputs[2], .20)); rim = 0
    mp = N('ShaderNodeMapping'); mp.inputs['Rotation'].default_value = (.3, .5, .4); mp.inputs['Scale'].default_value = (34, 34, 9); L(rp.outputs['Vector'], mp.inputs['Vector'])
    nz = N('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = 1; nz.inputs['Detail'].default_value = 4; L(mp.outputs[0], nz.inputs['Vector'])
    br = ma('MULTIPLY', ma('SUBTRACT', nz.outputs[0], .5), brosse)
    gn = N('ShaderNodeTexNoise'); gn.inputs['Scale'].default_value = 7; gn.inputs['Detail'].default_value = 2; L(rp.outputs['Vector'], gn.inputs['Vector'])
    v = ma('ADD', ma('ADD', lu, br), ma('MULTIPLY', ar, 1.1 * k_ar))
    v = ma('SUBTRACT', v, ma('MULTIPLY', ma('SUBTRACT', 1, ao), .55 * k_ao))
    v = ma('ADD', ma('SUBTRACT', v, ma('MULTIPLY', sp.outputs[2], 0 if CUIT else .8)), ma('MULTIPLY', ma('SUBTRACT', 1, at.outputs['Alpha']), 0 if CUIT else .5))          # ombres peintes a la main (visage)
    # nuances lentes dans chaque ton : taches de couleur et degrade du bas vers le haut
    sz = N('ShaderNodeSeparateXYZ'); L(rp.outputs['Vector'], sz.inputs[0])
    gr = ma('ADD', ma('MULTIPLY', ma('DIVIDE', sz.outputs[2], 1.9), .7), ma('MULTIPLY', ma('SUBTRACT', gn.outputs[0], .5), .9), True)
    cb = mix(ma('MULTIPLY', ma('SUBTRACT', 1, gr), grad * 2.2, True), lin(base), lin(ombre)); co = mix(ma('MULTIPLY', gr, .22), lin(ombre), lin(base))
    c = mix(seuil_(v, seuil, 16), co, cb)
    c = mix(seuil_(v, haut, 11), c, lin(clair))
    if CUIT: c = mix(ma('MULTIPLY', sp.outputs[2], .55), c, lin(ombre))
    # arete vive eclairee, puis encre dans les creux
    c = mix(ma('MULTIPLY', seuil_(ma('ADD', ar, ma('MULTIPLY', br, .5)), .17 / k_ar, 14), seuil_(lu, .25, 8)), c, lin(clair))
    creux = ma('ADD', ma('MULTIPLY', ma('SUBTRACT', 1, ao), k_ao), ma('ADD', ma('MULTIPLY', ar, -1.0 * k_ar), ma('MULTIPLY', br, .8)))
    c = mix(seuil_(creux, .58, 9), c, lin(noir))
    # lumiere de bord, cote oppose au soleil
    lw = N('ShaderNodeLayerWeight'); lw.inputs['Blend'].default_value = .5
    bo = vec('DOT_PRODUCT', ge.outputs['Normal'], (0, 0, 1)); bo.name = 'BORD'
    r_ = ma('MULTIPLY', seuil_(lw.outputs['Facing'], .62, 9), seuil_(bo.outputs['Value'], .35, 6))
    c = mix(ma('MULTIPLY', ma('MULTIPLY', r_, rim), seuil_(ao, .45, 6)), c, lin('#a9b7e8'))
    e = N('ShaderNodeEmission'); L(c, e.inputs[0]); o = N('ShaderNodeOutputMaterial'); L(e.outputs[0], o.inputs[0]); m.diffuse_color = lin(base)
    return m
def plat(nom, c):
    m = bpy.data.materials.new(nom); nt = m.node_tree; nt.nodes.clear()
    e = nt.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = lin(c)
    o = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(e.outputs[0], o.inputs[0]); m.diffuse_color = lin(c)
    return m

def contour_mat():
    """Coque inversee : visible seulement de dos, pas d'ombre portee."""
    m = plat('Contour', '#1a1420'); nt = m.node_tree
    g = nt.nodes.new('ShaderNodeNewGeometry'); tr = nt.nodes.new('ShaderNodeBsdfTransparent'); mx = nt.nodes.new('ShaderNodeMixShader')
    e = next(n for n in nt.nodes if n.type == 'EMISSION'); o = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL')
    nt.links.new(g.outputs['Backfacing'], mx.inputs[0]); nt.links.new(e.outputs[0], mx.inputs[1]); nt.links.new(tr.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], o.inputs[0])
    m.surface_render_method = 'DITHERED'; m.use_backface_culling = True; m.use_backface_culling_shadow = True
    return m

M = dict(
    peau=peint('Peau', '#3f1a22', '#82403a', '#cd8d62', '#f0bd8a', .08, .24, .80, .9, 1.0),
    visage=peint('Visage', '#3f1a22', '#82403a', '#cd8d62', '#f0bd8a', .04, .24, .90, .55, .30, visage=True),
    lin_=peint('Lin', '#37313f', '#857a89', '#c9bba8', '#f4ead6', .14, .34, .90, 1.2, 1.3),
    toile=peint('Toile', '#141320', '#2b2d42', '#48506b', '#7883a0', .16, .28, .82, 1.1, 1.1),
    pans=peint('Pans', '#171420', '#33303f', '#565261', '#8a8492', .16, .28, .82, 1.1, 1.1),
    cuir=peint('Cuir', '#170d10', '#3c221d', '#70432c', '#b27a4c', .22, .28, .80, 1.1, 1.2),
    semelle=peint('Semelle', '#100b0e', '#231a1c', '#3a2c2a', '#66534a', .12, .28, .80),
    bande=peint('Bandes', '#3a2f3a', '#85766f', '#c2b196', '#ece0c4', .12, .28, .82, 1.2, 1.2),
    biais=peint('Biais', '#1c1419', '#4a2f2b', '#86573a', '#c9945c', .08, .26, .78),
    metal=peint('Metal', '#1c1612', '#5c4327', '#b08a48', '#f7e3a4', .05, .40, .70, 1, 1.6),
    cheveu=peint('Cheveux', '#14090f', '#2d1418', '#5c2a20', '#ab5c3a', .18, .32, .86, 1.0, .9),
    blanc=plat('Oeil blanc', '#e9ddd2'), iris=plat('Iris', '#b8732c'), pup=plat('Pupille', '#1c1016'), cil=plat('Trait', '#20100f'),
    eclat=plat('Eclat', '#ffffff'), ombreoeil=plat('Ombre oeil', '#a98f8c'), pli=plat('Pli', '#8f4c3b'), traitp=plat('Trait peau', '#8a4a38'),
    sourcil=plat('Sourcil', '#2c1216'), contour=contour_mat())
def objet(nom, vs, fs, mat, lisse=True):
    me = bpy.data.meshes.new(nom); me.from_pydata([tuple(v) for v in vs], [], fs); me.update()
    for p in me.polygons: p.use_smooth = lisse
    for x in (mat if isinstance(mat, list) else [mat]): me.materials.append(x)
    ob = bpy.data.objects.new(nom, me); col.objects.link(ob)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    return ob

def subdiv(ob, n=1):
    s = ob.modifiers.new('Lissage', 'SUBSURF'); s.levels = s.render_levels = n; return s
def contour(ob, e):
    ob.data.materials.append(M['contour'])
    s = ob.modifiers.new('Contour', 'SOLIDIFY'); s.thickness = e; s.offset = 1; s.use_flip_normals = True
    s.material_offset = len(ob.data.materials); s.use_rim = False

def applique(ob):
    bpy.context.view_layer.objects.active = ob
    for o in bpy.data.objects: o.select_set(o == ob)
    for m in list(ob.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)
def lit(coll, nom, n, t=float): a = np.empty(n, t); coll.foreach_get(nom, a); return a
def co_(ob): return lit(ob.data.vertices, 'co', len(ob.data.vertices) * 3).reshape(-1, 3)
def no_(ob): return lit(ob.data.vertices, 'normal', len(ob.data.vertices) * 3).reshape(-1, 3)
def aretes(ob): return lit(ob.data.edges, 'vertices', len(ob.data.edges) * 2, int).reshape(-1, 2)
def pose_co(ob, a): ob.data.vertices.foreach_set('co', a.ravel()); ob.data.update()
def lisse(P, E, n, fac=1.0):
    P = P.copy(); d = np.bincount(E.ravel(), minlength=len(P)); seul = d == 0; d[seul] = 1
    for _ in range(n):
        S = np.stack([np.bincount(E[:, 0], P[E[:, 1], k], len(P)) + np.bincount(E[:, 1], P[E[:, 0], k], len(P)) for k in range(3)], 1) / d[:, None]
        S[seul] = P[seul]; P += (S - P) * fac
    return P

# ------------------------------------------------------------------ corps : cage, squelette, sculpture
C = corps.objet()
C.data.materials.append(M['peau']); C.data.materials.append(M['visage'])
cage_tris = sum(len(p.vertices) - 2 for p in C.data.polygons)
for p in C.data.polygons: p.material_index = 1 if p.material_index == corps.FACE else 0
# ------------------------------------------------------------------ squelette (noms compatibles Humanoid)
arm = bpy.data.armatures.new('Squelette'); RIG = bpy.data.objects.new('Squelette', arm); col.objects.link(RIG)
bpy.context.view_layer.objects.active = RIG; bpy.ops.object.mode_set(mode='EDIT')
def os_(n, a, b, par=None, lie=True):
    e = arm.edit_bones.new(n); e.head = a; e.tail = b
    if par: e.parent = arm.edit_bones[par]; e.use_connect = lie and (e.parent.tail - e.head).length < 1e-4
    return e
os_('Hips', (0, .01, 1.02), (0, .005, 1.14)); os_('Spine', (0, .005, 1.14), (0, .01, 1.31), 'Hips'); os_('Chest', (0, .01, 1.31), (0, .03, 1.62), 'Spine')
os_('Neck', (0, .03, 1.62), (0, .005, 1.765), 'Chest'); os_('Head', (0, .005, 1.765), (0, .005, 2.0), 'Neck')
for s, c in ((1, '.L'), (-1, '.R')):
    f = lambda x, y, z: (s * x, y, z)
    ep = (.203, .012, 1.585); co = (.203 + .300 * sin(radians(42)), .018, 1.592 - .300 * cos(radians(42)))
    a2 = Vector((sin(radians(37)), -.20, -cos(radians(37)))).normalized(); po = Vector((.203, .010, 1.592)) + Vector((sin(radians(42)), 0, -cos(radians(42)))) * .3 + a2 * .268
    os_('Shoulder' + c, f(.03, .0, 1.60), f(*ep), 'Chest', False); os_('UpperArm' + c, f(*ep), f(*co), 'Shoulder' + c); os_('LowerArm' + c, f(*co), f(*po), 'UpperArm' + c)
    os_('Hand' + c, f(*po), f(*(po + a2 * .17)), 'LowerArm' + c)
    ax = (a2 + Vector((-.04, -.02, -.10))).normalized(); F_ = Vector((0, -1, 0)); F_ = (F_ - ax * F_.dot(ax)).normalized(); T_ = F_.cross(ax).normalized(); T_ = T_ if T_.z > 0 else -T_
    d1 = (ax * cos(radians(22)) - T_ * sin(radians(22))).normalized(); d2 = (ax * cos(radians(55)) - T_ * sin(radians(55))).normalized(); k0 = corps.MAIN
    q0 = po + ax * .094 * k0; q1 = q0 + d1 * .036 * k0; q2 = q1 + d2 * .045 * k0; t0 = po + ax * .050 * k0 + F_ * .030; t1 = t0 + (F_ * .75 + ax * .75 - T_ * .42).normalized() * .048 * k0; t2 = t1 + (F_ * .25 + ax * .95 - T_ * .42).normalized() * .040 * k0
    for n_, a_, b_, pa_ in (('Fingers1', q0, q1, 'Hand'), ('Fingers2', q1, q2, 'Fingers1'), ('Thumb1', t0, t1, 'Hand'), ('Thumb2', t1, t2, 'Thumb1')):
        os_(n_ + c, f(*a_), f(*b_), pa_ + c, False).align_roll(Vector((s * T_.x, T_.y, T_.z)))
    MAIN_ = (po, ax, F_, T_, k0)
    os_('UpperLeg' + c, f(.095, .004, .960), f(.112, -.008, .545), 'Hips', False); os_('LowerLeg' + c, f(.112, -.008, .545), f(.125, .014, .105), 'UpperLeg' + c)
    os_('Foot' + c, f(.125, .014, .105), f(.130, -.125, .030), 'LowerLeg' + c); os_('Toes' + c, f(.130, -.125, .030), f(.130, -.205, .025), 'Foot' + c)
bpy.ops.object.mode_set(mode='OBJECT')
for o in bpy.data.objects: o.select_set(False)
C.select_set(True); RIG.select_set(True); bpy.context.view_layer.objects.active = RIG
bpy.ops.object.parent_set(type='ARMATURE_AUTO')
for v in C.data.vertices:
    if v.co.z > 1.795 or (v.co.z > 1.76 and v.co.y < -.06):
        for g_ in C.vertex_groups: g_.remove([v.index])
        C.vertex_groups['Head'].add([v.index], 1, 'REPLACE')
def poids_main():
    """Doigts ensemble (2 os) et pouce (2 os) : poids poses a la main, plus nets que l'automatique."""
    po, ax, F_, T_, k0 = MAIN_
    for v in C.data.vertices:
        c = '.L' if v.co.x > 0 else '.R'; e = Vector((abs(v.co.x), v.co.y, v.co.z)) - po; s = e.dot(ax) / k0; l = e.dot(F_) / k0
        if e.length > .30 or s < .012 or abs(v.co.x) < .3: continue
        po_ = ss(l, .046, .062) * ss(s, .030, .060)
        if po_ > .5 or (l > .046 and s < .10): t = ss(s, .030, .075) * ss(l, .040, .062); b = ss(s + l, .150, .180); W = {'Hand': 1 - t, 'Thumb1': t * (1 - b), 'Thumb2': t * b}
        else: t = ss(s, .085, .112); b = ss(s - .4 * e.dot(T_) / k0, .128, .152); W = {'Hand': 1 - t, 'Fingers1': t * (1 - b), 'Fingers2': t * b}
        for g_ in C.vertex_groups: g_.remove([v.index])
        for n, x in W.items():
            if x > 0: C.vertex_groups[n + c].add([v.index], x, 'REPLACE')
poids_main()
CAGE = C.copy(); CAGE.data = C.data.copy()                       # garde la cage legere pour le jeu
CAGE.name = 'Corps_cage_jeu'; col.objects.link(CAGE); CAGE.hide_render = True; CAGE.hide_viewport = True
C.modifiers.clear(); subdiv(C, 2); applique(C)

EP = Vector((.203, .010, 1.592)); HA_ = Vector((sin(radians(42)), 0, -cos(radians(42)))); AV_ = Vector((sin(radians(37)), -.20, -cos(radians(37)))).normalized()
CO_ = EP + HA_ * .300; PO_ = CO_ + AV_ * .268
def rel(a, b): return (a - b + 180) % 360 - 180
def arete3(p, A, B, w, amp, w2=None):
    """Cordon (tendon, os) entre deux points."""
    A, B = Vector(A), Vector(B); d = B - A; t = max(0, min(1, (p - A).dot(d) / d.dot(d))); q = (p - (A + d * t)).length
    ww = w if w2 is None else w + (w2 - w) * t
    return amp * exp(-(q / ww) ** 2)
def bras(p):
    """Muscles du bras en plans : s le long du membre, a l'angle (0 dehors, 90 devant, 180 dedans, 270 derriere)."""
    s1 = (p - EP).dot(HA_)
    if s1 < .300: ax, o, s = HA_, EP, s1
    else: ax, o, s = AV_, CO_, .300 + (p - CO_).dot(AV_)
    F = Vector((0, -1, 0)); F = (F - ax * F.dot(ax)).normalized(); T = F.cross(ax); T = T if T.z > 0 else -T
    q = p - o; a = math.degrees(math.atan2(q.dot(F), q.dot(T))) % 360
    h = 0
    w = 78 * (1 - ss(s, .03, .175)) + 12                                       # deltoide en pointe
    h += .0095 * pl(abs(rel(a, 8)), -1, w, 14) * pl(s, .02, .150, .022)
    h += .0105 * pl(abs(rel(a, 92)), -1, 34, 16) * pl(s, .145, .262, .030)     # biceps
    h += .0100 * pl(abs(rel(a, 250)), -1, 40, 16) * pl(s, .085, .215, .030)    # triceps
    h += .0050 * pl(abs(rel(a, 300)), -1, 18, 10) * pl(s, .120, .235, .020)
    h -= .0050 * exp(-(rel(a, 35) / 14) ** 2) * pl(s, .16, .27, .02)           # sillon biceps / triceps
    h += .0060 * exp(-(rel(a, 270) / 26) ** 2) * exp(-((s - .302) / .020) ** 2)  # coude
    h += .0100 * pl(abs(rel(a, 55 - 60 * (s - .30))), -1, 30, 14) * pl(s, .262, .405, .030)   # long supinateur
    h += .0070 * pl(abs(rel(a, 170)), -1, 42, 16) * pl(s, .315, .430, .030)
    h += .0060 * pl(abs(rel(a, 325)), -1, 22, 10) * pl(s, .310, .450, .030)
    h -= .0045 * exp(-(rel(a, 8) / 12) ** 2) * pl(s, .33, .47, .03)
    h += .0045 * exp(-(rel(a, 300) / 24) ** 2) * exp(-((s - .556) / .012) ** 2)
    return h
def sculpte():
    me = C.data; N_ = [v.normal.copy() for v in me.vertices]
    for v, n in zip(me.vertices, N_):
        sg = 1 if v.co.x >= 0 else -1; p = Vector((abs(v.co.x), v.co.y, v.co.z)); h = 0
        if p.z > 1.742:                                                        # tete : on revient a la forme taillee
            d = (p - HC) / GT; an = math.atan2(d.x, -d.y); ph = math.asin(max(-1, min(1, d.z / d.length)))
            w = ss(ph, radians(-44), radians(-34))
            if w > 0: t = tete(an, ph); v.co = v.co.lerp(Vector((t.x * sg, t.y, t.z)), w * .85)
            continue
        haut_ = 1 - ss(p.z, 1.700, 1.742)                                      # le relief s'efface vers la tete
        if 1.56 < p.z:                                                         # cordons du cou, gorge, clavicules, fossette
            h += arete3(p, (.062, .010, 1.775), (.014, -.050, 1.645), .0125, .0090, .0085)
            h += arete3(p, (0, -.052, 1.738), (0, -.056, 1.722), .010, .0055)
            h += arete3(p, (.016, -.078, 1.628), (.135, -.056, 1.655), .0095, .0085)
            h -= arete3(p, (0, -.07, 1.640), (0, -.07, 1.632), .012, .0075)
            h -= arete3(p, (.050, -.060, 1.672), (.110, -.045, 1.685), .016, .0060)
        if p.x > .19 and p.z < 1.66: h += bras(p) * ss(p.x, .185, .225)
        elif p.y < 0 and 1.42 < p.z < 1.60: h += .006 * pl(p.z, 1.455, 1.575, .020) * pl(p.x, .022, .140, .016)
        v.co += n * h * haut_
    me.update()
sculpte()
a = co_(C); b_ = lisse(a, aretes(C), 3, .5); m_ = np.where(a[:, 2] < 1.70, 1.0, .0)
zt = (a[:, 2] - HC.z) / GT; m_ = np.maximum(m_, np.exp(-((zt + .041) / .011) ** 2) * (np.abs(a[:, 0]) < .045) * (a[:, 1] < -.05))   # dessous du nez adouci
m_ = m_[:, None]; pose_co(C, a + (lisse(b_, aretes(C), 4, .5) * (a[:, 2:] > 1.72) + b_ * (a[:, 2:] <= 1.72) - a) * m_); log('corps sculpte', len(C.data.polygons))
def arbre(o): return BVHTree.FromObject(o, bpy.context.evaluated_depsgraph_get())
BV = arbre(C)

# ------------------------------------------------------------------ vetements : patrons tires du corps, puis tissu simule
def morceau(nom, garde, decal, mat):
    """Copie une zone du corps et l'ecarte. garde(centre de face) -> bool ; decal(p) -> metres."""
    me = C.data; fs = [p for p in me.polygons if garde(p.center)]; ids = sorted({i for p in fs for i in p.vertices}); mp = {i: k for k, i in enumerate(ids)}
    vs = [me.vertices[i].co + me.vertices[i].normal * decal(me.vertices[i].co) for i in ids]
    return objet(nom, vs, [tuple(mp[i] for i in p.vertices) for p in fs], mat)
def collision(ob, ep):
    ob.modifiers.new('Collision', 'COLLISION'); ob.collision.thickness_outer = ep; ob.collision.cloth_friction = 12
def tissu(ob, epingle, n, grandit=0.0, raide=12, pli=.35, masse=.35):
    g_ = ob.vertex_groups.new(name='Epingle')
    for v in ob.data.vertices:
        w = epingle(v.co)
        if w > 0: g_.add([v.index], w, 'REPLACE')
    m = ob.modifiers.new('Tissu', 'CLOTH'); s = m.settings; s.quality = 7; s.mass = masse
    s.tension_stiffness = s.compression_stiffness = raide; s.shear_stiffness = raide * .5; s.bending_stiffness = pli
    s.vertex_group_mass = 'Epingle'; s.shrink_min = -grandit; s.air_damping = 3
    k = m.collision_settings; k.collision_quality = 3; k.distance_min = .003; k.use_self_collision = True; k.self_distance_min = .003
    m.point_cache.frame_start = 1; m.point_cache.frame_end = n + 5
    for f in range(1, n + 1): sc.frame_set(f)
    e = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()); a = co_(e)
    ob.modifiers.clear(); sc.frame_set(1); pose_co(ob, a); ob.vertex_groups.clear()
    log(ob.name, 'tissu', len(a), 'z', round(a[:, 2].min(), 3), round(a[:, 2].max(), 3))
collision(C, .004)
ZC = 1.135                                                                     # hauteur de la ceinture
def ecart_pantalon(p):
    t = ss(p.z, .30, .42) * (1 - ss(p.z, .84, 1.06)); t *= .30 + .70 * ss(abs(p.x), .085, .125) if p.z < .93 else 1; return .009 + .036 * t + .010 * pl(p.z, .42, .62, .08)
PA = morceau('Pantalon', lambda c: .325 < c.z < 1.175 and abs(c.x) < .24 and (c.z < 1.05 or abs(c.x) < .2), ecart_pantalon, M['toile'])
tissu(PA, lambda p: max(ss(p.z, 1.10, 1.14), 1 - ss(p.z, .335, .350)), 34, .085, 14, .45)
collision(PA, .004)
def v_col(c): return c.y < 0 and c.z > 1.455 and abs(c.x) < .010 + (c.z - 1.455) * .42
def est_haut(c):
    if not 1.105 < c.z < 1.700 or abs(c.x) > .205 + .02 * ss(c.z, 1.55, 1.62) or v_col(c): return False
    return c.z < 1.64 or math.hypot(c.x, c.y - .006) > .098
HA = morceau('Haut', est_haut, lambda p: .009 + .020 * pl(p.z, 1.16, 1.42, .04), M['lin_'])
tissu(HA, lambda p: max(1 - ss(p.z, 1.125, 1.15), ss(p.z, 1.60, 1.63)), 34, .130, 14, .22)
collision(HA, .004)
def pans():
    n, r = 176, 30; vs, fs = [], []
    for i in range(r + 1):
        t = i / r
        for k in range(n):
            a = 2 * pi * k / n; lo = .255 + .055 * max(0, cos(a)) ** 2 - .02 * max(0, -cos(a)) + .02 * sin(a * 2)
            rx = .166 + .100 * t ** .75; ry = .122 + .120 * t ** .75; on = 1 + .035 * t * sin(a * 11 + 1.3 * sin(a * 2)) + .02 * t * sin(a * 17 + .7)
            vs.append((rx * sin(a) * on, -.002 - ry * cos(a) * on, ZC + .012 - lo * t))
    for i in range(r):
        for k in range(n):
            a = math.degrees(2 * pi * (k + .5) / n)
            if i > 3 and (abs(rel(a, 62)) < 3 + 5 * i / r or abs(rel(a, 262)) < 3 + 5 * i / r): continue     # fentes
            fs.append((i*n + k, i*n + (k+1) % n, (i+1)*n + (k+1) % n, (i+1)*n + k))
    return objet('Pans', vs, fs, M['pans'])
PN = pans()
bm = bmesh.new(); bm.from_mesh(PN.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS'); bm.to_mesh(PN.data); bm.free()
tissu(PN, lambda p: ss(p.z, ZC - .012, ZC + .004), 26, .02, 12, .6, .3)
for o in (C, PA, HA): o.modifiers.remove(o.modifiers['Collision'])
for o in (PA, HA, PN): pose_co(o, lisse(co_(o), aretes(o), 4, .5))
for o in (PA, HA): subdiv(o, 1); applique(o)
def plis(o, L):
    """Grands plis dessines entre deux points de tension : crete nette d'un cote, pente douce de l'autre, creux a cote."""
    a = co_(o); n = no_(o); b = arbre(o)
    for A, B, w, amp in L:
        dv = Vector((0, 1, 0)) if A[2] > 0 else Vector((0, -1, 0))
        pa, pb = [(b.ray_cast(Vector((q[0], -dv.y * .6, q[1])), dv)[0] or Vector((q[0], 0, q[1]))) for q in (A, B)]
        A_, B_ = np.array(pa), np.array(pb); d = B_ - A_; l = np.linalg.norm(d); u = np.clip(((a - A_) @ d) / l ** 2, 0, 1)
        c = A_ + u[:, None] * d + np.array([.018, 0, 0]) * np.sin(u * pi)[:, None] * (1 if A[0] < B[0] else -1)
        e = a - c; lat = np.cross(d / l, n); s = (e * lat).sum(1); r = np.linalg.norm(e, axis=1); face = (n[:, 1] * dv.y < .25)
        f = np.sin(np.clip(u * .86 + .10, 0, 1) * pi) ** .7 * face * (r < w * 6)
        h = np.exp(-np.where(s > 0, s / (w * .75), s / (w * 1.7)) ** 2) - .55 * np.exp(-((s - w * 1.7) / (w * .8)) ** 2)
        a += n * (amp * f * h)[:, None]
    pose_co(o, lisse(a, aretes(o), 4, .5))
# haut : le tissu tire de l'epaule vers la ceinture, et se pince au-dessus de la ceinture (1 = devant, -1 = dos)
plis(HA, [((-.150, 1.50, 1), (-.030, 1.22, 1), .011, .0125), ((.155, 1.49, 1), (.050, 1.20, 1), .011, .0125), ((-.165, 1.43, 1), (-.085, 1.20, 1), .010, .0105), ((.165, 1.40, 1), (.112, 1.19, 1), .011, .0110),
          ((-.010, 1.42, 1), (.010, 1.19, 1), .012, .0110), ((-.125, 1.31, 1), (-.130, 1.18, 1), .010, .0090),
          ((.135, 1.54, -1), (.045, 1.21, -1), .012, .0125), ((-.135, 1.53, -1), (-.060, 1.21, -1), .012, .0125), ((.150, 1.42, -1), (.105, 1.19, -1), .011, .0115), ((-.150, 1.40, -1), (-.115, 1.19, -1), .011, .0115),
          ((.015, 1.50, -1), (-.010, 1.21, -1), .013, .0110), ((-.110, 1.60, -1), (.020, 1.47, -1), .012, .0080), ((.110, 1.60, -1), (-.030, 1.50, -1), .012, .0070)])
# pantalon : plis en travers du genou et du haut de la cuisse
plis(PA, [((.070, .86, 1), (.150, .70, 1), .012, .0110), ((-.150, .84, 1), (-.080, .68, 1), .012, .0110), ((.075, .60, 1), (.165, .52, 1), .010, .0120), ((-.165, .62, 1), (-.085, .53, 1), .010, .0120), ((.080, .50, 1), (.155, .42, 1), .010, .0105), ((-.150, .50, 1), (-.085, .43, 1), .010, .0105),
          ((.170, .57, -1), (.075, .50, -1), .015, .0070), ((-.170, .57, -1), (-.075, .50, -1), .015, .0070)])
a = co_(PA); g_ = np.exp(-((a[:, 2] - .51) / .07) ** 4) * (a[:, 1] > .02); pose_co(PA, a + (lisse(a, aretes(PA), 14, .5) - a) * g_[:, None])   # arriere du genou propre
# le pantalon reste sous les pans
bp = arbre(PN); a = co_(PA)
for i, p in enumerate(a):
    if p[2] > .80:
        d = Vector((p[0], p[1], 0)).normalized(); h = bp.ray_cast(Vector((p[0], p[1], p[2])) + d * .20, -d, .32)
        if h[0]:
            lim = Vector((h[0].x, h[0].y)).length - .020; r = math.hypot(p[0], p[1])
            if r > lim: a[i][:2] = p[:2] * lim / r
a = lisse(a, aretes(PA), 2, .5); g_ = np.exp(-(a[:, 0] / .065) ** 4) * np.array([pl(z, .70, .97, .04) for z in a[:, 2]])   # entrejambe apaise
pose_co(PA, a + (lisse(a, aretes(PA), 40, .6) - a) * g_[:, None])

# ------------------------------------------------------------------ pieces dures et bandes
def tuyau(nom, vs, rangs, n, mat): return objet(nom, vs, [(i*n + k, i*n + (k+1) % n, (i+1)*n + (k+1) % n, (i+1)*n + k) for i in range(rangs) for k in range(n)], mat)
def bandes(nom, A, B, tours, mat, n=40, rangs=72, larg=.0045):
    """Bande enroulee : la surface monte puis casse a chaque tour, en spirale."""
    A, B = Vector(A), Vector(B); d = (B - A).normalized(); vs = []
    F = Vector((0, -1, 0)); F = (F - d * F.dot(d)).normalized(); T = F.cross(d).normalized()
    for i in range(rangs + 1):
        t = i / rangs; c = A.lerp(B, t)
        for k in range(n):
            a = 2 * pi * k / n; di = F * cos(a) + T * sin(a)
            h = BV.ray_cast(c, di, .12); r = h[3] if h[0] else .04
            ph = (t * tours + k / n + .05 * sin(a * 2 + t * 9)) % 1
            vs.append(c + di * (r + .003 + larg * (ph if ph < .86 else (1 - ph) / .14 * .86)))
    return tuyau(nom, vs, rangs, n, mat)
def miroir(o, nom):
    q = o.copy(); q.data = o.data.copy(); q.name = nom; col.objects.link(q)
    a = co_(q); a[:, 0] *= -1; q.data.flip_normals(); pose_co(q, a); return q
BA = bandes('Bandes bras.L', CO_ + AV_ * .085, CO_ + AV_ * .280, 6, M['bande']); BA2 = miroir(BA, 'Bandes bras.R')
BJ = bandes('Bandes jambe.L', (.1215, .010, .365), (.125, .016, .120), 6, M['bande'], 44, 84, .006); BJ2 = miroir(BJ, 'Bandes jambe.R')
def chaussure():
    """Peau du pied ecartee, bout rapporte, semelle qui deborde."""
    o = morceau('Chaussures', lambda c: c.z < .132, lambda p: .0045, M['cuir']); o.data.materials.append(M['semelle'])
    a = co_(o); n = no_(o)
    for i in range(len(a)):
        p = a[i].copy(); s = 1 - ss(p[2], .020, .0235)
        a[i] = p + np.array([n[i][0], n[i][1], 0]) * (.0075 * s) + (n[i] * .0035 * ss(-p[1], .128, .134) * (1 - s) if p[1] < -.10 else 0)
        a[i][2] = max(0, p[2])
    pose_co(o, lisse(a, aretes(o), 3, .5))
    for p in o.data.polygons:
        if p.center.z < .0215: p.material_index = 1
    return o
CH = chaussure()
def sangle(nom, garde, e=.0085, mat='biais'):
    o = morceau(nom, garde, lambda p: e, M[mat]); a = co_(o); a[:, 2] = np.maximum(a[:, 2], .004); a = lisse(a, aretes(o), 3, .5)
    bm = bmesh.new(); bm.from_mesh(o.data); Eb = np.array([[v.index for v in e.verts] for e in bm.edges if e.is_boundary]); bm.free()
    pose_co(o, lisse(lisse(a, Eb, 16, .5), aretes(o), 2, .4))
    s = o.modifiers.new('Epaisseur', 'SOLIDIFY'); s.thickness = .005; s.offset = 0; applique(o); return o
SA = [sangle('Sangle pied', lambda c: c.z < .12 and .052 < -c.y - .25 * (c.z - .05) < .084), sangle('Sangle cheville', lambda c: .100 < c.z + .25 * c.y < .128 and c.z < .16),
      sangle('Bout renforce', lambda c: .022 < c.z < .10 and -c.y + .35 * c.z > .168, .0065, 'semelle'), sangle('Talon', lambda c: .022 < c.z < .085 and c.y > .040, .0065, 'semelle')]
def anneau(nom, z0, z1, ecart, mat, inc, cible, n=120, rangs=8, bombe=.004):
    """Ceinture posee sur les vetements."""
    vs = []
    for i in range(rangs + 3):
        t = max(0, min(1, (i - 1) / rangs)); rentre = .010 if i in (0, rangs + 2) else 0
        for k in range(n):
            a = 2 * pi * k / n; d = Vector((sin(a), -cos(a), 0)); z = z0 + (z1 - z0) * t + inc * sin(a)
            hs = [b.ray_cast(d * .4 + Vector((0, 0, z)), -d, .4) for b in cible]; r = max([.4 - h[3] for h in hs if h[0]] + [.1])
            vs.append(d * (r + ecart + bombe * sin(pi * t) - rentre) + Vector((0, 0, z)))
    o = tuyau(nom, vs, rangs + 2, n, mat); a = co_(o).reshape(rangs + 3, n, 3)
    for _ in range(10): a = (np.roll(a, 1, 1) + a * 2 + np.roll(a, -1, 1)) / 4
    pose_co(o, a); return o
cib = [arbre(o) for o in (C, HA, PN)]
CT = anneau('Ceinture tissu', 1.100, 1.186, .011, M['pans'], .004, cib, bombe=.006, rangs=24)
a = co_(CT); n_ = no_(CT)
for i, p in enumerate(a):                                                      # plis serres dans la large ceinture de tissu
    th = math.atan2(p[0], -p[1]); a[i] = p + n_[i] * .0030 * sin((p[2] - 1.14) * 330 + 1.6 * sin(th * 2) + .8 * sin(th * 5))
pose_co(CT, a)
CE = anneau('Ceinture cuir', 1.118, 1.152, .009, M['cuir'], -.010, cib + [arbre(CT)], bombe=.003)
def tube(nom, P, r, mat, plat_=1.0, ferme=False, nor=None, n=8):
    vs, fs = [], []; m = len(P)
    for i, p in enumerate(P):
        a, b = P[(i - 1) % m if ferme else max(0, i - 1)], P[(i + 1) % m if ferme else min(m - 1, i + 1)]; d = (b - a).normalized()
        u = nor[i] if nor else Vector((0, -1, 0)); u = (u - d * u.dot(d)).normalized(); w = d.cross(u)
        for k in range(n): t = 2 * pi * k / n; vs.append(p + w * cos(t) * r + u * sin(t) * r * plat_)
    for i in range(m if ferme else m - 1):
        for k in range(n): fs.append((i*n + k, i*n + (k+1) % n, ((i+1) % m)*n + (k+1) % n, ((i+1) % m)*n + k))
    if not ferme: fs += [tuple(range(n)), tuple((m-1)*n + k for k in range(n))]
    return objet(nom, vs, fs, mat)
yb = arbre(CE).ray_cast(Vector((.02, -.5, 1.135)), Vector((0, 1, 0)))[0]        # boucle et bout de ceinture qui pend
BO = tube('Boucle', [yb + Vector((.027 * x, -.004, .025 * z)) for x, z in [(1, .6), (.6, 1), (-.6, 1), (-1, .6), (-1, -.6), (-.6, -1), (.6, -1), (1, -.6)]], .0048, M['metal'], .9, True)
AR = tube('Ardillon', [yb + Vector((.026, -.007, 0)), yb + Vector((-.026, -.008, 0))], .0032, M['metal'])
bvpn = arbre(PN)
def pend(x0, dx, z0, L, w, mat, nom, ep=.0022):
    P = []; y = None
    for i in range(22):
        t = i / 21; z = z0 - L * t; x = x0 + dx * t + .008 * sin(t * 5); h = bvpn.ray_cast(Vector((x, -.6, z)), Vector((0, 1, 0)), 1)
        yy = (h[0].y if h[0] else (y or -.14)) - .013; y = yy if y is None else min(y * .75 + yy * .25, yy); P.append(Vector((x, y, z)))
    vs, fs = [], []
    for i, p in enumerate(P):
        t = i / 21; l = w * (1 if t < .9 else 1 - (t - .9) / .1 * .55)
        for a, b in ((-l, 0), (-l * .8, -ep), (0, -ep * 1.3), (l * .8, -ep), (l, 0), (0, ep)): vs.append(p + Vector((a, b, 0)))
    for i in range(21):
        for k in range(6): fs.append((i*6 + k, i*6 + (k+1) % 6, (i+1)*6 + (k+1) % 6, (i+1)*6 + k))
    return objet(nom, vs, fs + [tuple(range(6)), tuple(21*6 + k for k in range(6))], mat)
PE = pend(-.022, -.030, 1.128, .200, .0150, M['cuir'], 'Bout ceinture')
def bords(ob, r, mat, nom, zmin=-9, zmax=9):
    """Lisere cousu sur les bords ouverts ; le bord du tissu est lisse au passage."""
    bm = bmesh.new(); bm.from_mesh(ob.data); adj = {}
    for e in bm.edges:
        if e.is_boundary and all(zmin < v.co.z < zmax for v in e.verts):
            a, b = e.verts; adj.setdefault(a, []).append(b); adj.setdefault(b, []).append(a)
    vus, obs = set(), []
    for dep in sorted(adj, key=lambda v: (len(adj[v]), v.index)):
        if dep in vus: continue
        ch = [dep]; vus.add(dep)
        while True:
            nx = [v for v in adj[ch[-1]] if v not in vus]
            if not nx: break
            ch.append(nx[0]); vus.add(nx[0])
        if len(ch) < 12: continue
        fer = ch[0] in adj[ch[-1]]; P = np.array([v.co for v in ch]); Nn = [v.normal.copy() for v in ch]
        for _ in range(14):
            Q = (np.roll(P, 1, 0) + 2 * P + np.roll(P, -1, 0)) / 4
            if not fer: Q[0], Q[-1] = P[0], P[-1]
            P = Q
        for v, q in zip(ch, P): v.co = Vector(q)
        obs.append(tube(nom, [Vector(q) for q in P], r, mat, .62, fer, Nn))
    bm.to_mesh(ob.data); ob.data.update(); bm.free(); return obs
BI = bords(HA, .0084, M['biais'], 'Biais haut', 1.2) + bords(PN, .0048, M['biais'], 'Biais pans', -9, 1.10)
def double(o, nom): q = o.copy(); q.data = o.data.copy(); q.name = nom; col.objects.link(q); return q
if CUIT: FINS = {o.name: double(o, 'Fin ' + o.name) for o in (HA, PA, PN)}      # coques simples, avant l'epaisseur
for o in (HA, PA, PN):
    s_ = o.modifiers.new('Epaisseur', 'SOLIDIFY'); s_.thickness = .0035; s_.offset = 0; applique(o)
log('tenue faite')
bm = bmesh.new(); bm.from_mesh(C.data)                                         # la peau cachee sous les vetements disparait
def cache(c):
    if abs(c.x) > .24 and (c - Vector((math.copysign(CO_.x, c.x), CO_.y, CO_.z))).length < .52: return False
    return (c.z < 1.40 and abs(c.x) < .19) or c.z < 1.02 or (c.z < 1.60 and abs(c.x) < .17 and c.y > 0)
bmesh.ops.delete(bm, geom=[f for f in bm.faces if cache(f.calc_center_median())], context='FACES'); bm.to_mesh(C.data); bm.free()
# ------------------------------------------------------------------ visage peint, pose sur la peau
def pose(x, z, h=.0007):
    hit = BV.ray_cast(Vector((x, -.6, z)), Vector((0, 1, 0)))
    return Vector((x, hit[0].y - h, z)) if hit[0] else Vector((x, -.1, z))
def bande(nom, xs, hautf, basf, mat, h, rangs=3, miroir=True):
    global COTE
    obs = []
    for s in ((1, -1) if miroir else (1,)):
        COTE = s
        vs, fs = [], []
        for x in xs:
            a, b = hautf(x), basf(x); b = min(a, b)
            for k in range(rangs + 1): vs.append(pose(s * x, HC.z + a + (b - a) * k / rangs, h))
        for i in range(len(xs) - 1):
            for k in range(rangs):
                q = i * (rangs + 1) + k; fs.append((q, q + 1, q + rangs + 2, q + rangs + 1))
        obs.append(objet(nom, vs, fs, mat))
    return obs
def pts(a, b, n): return [a + (b - a) * i / (n - 1) for i in range(n)]
X0, X1, ZY = .0160, .0520, .0030                     # coin interieur, coin exterieur, hauteur des yeux
def u(x): return max(0, min(1, (x - X0) / (X1 - X0)))
def lidh(x): return ZY + .0056 * u(x) + .0076 * sin(pi * u(x) ** .78) ** .75
def lidb(x): return ZY + .0056 * u(x) - .0046 * sin(pi * u(x) ** 1.25) ** .9
XI, ZI, RI = .0340, ZY + .0052, .0084
def disque(cx, cz, rx, rz):
    f = lambda x: math.sqrt(max(0, 1 - ((x - cx) / rx) ** 2)) * rz
    return (lambda x: min(cz + f(x), lidh(x)), lambda x: max(cz - f(x), lidb(x)))
V = []
V += bande('Blanc', pts(X0, X1, 22), lidh, lidb, M['blanc'], .0006)
a, b = disque(XI, ZI, RI, RI * 1.12); V += bande('Iris', pts(XI - RI, XI + RI, 20), a, b, M['iris'], .0010)
a, b = disque(XI, ZI + .0005, RI * .50, RI * .62); V += bande('Pupille', pts(XI - RI * .5, XI + RI * .5, 14), a, b, M['pup'], .0013)
V += bande('Ombre', pts(X0, X1, 22), lidh, lambda x: lidh(x) - .0034 * sin(pi * u(x)), M['ombreoeil'], .0015, 1)
a, b = disque(XI - .0034, ZI + .0042, .0024, .0026); V += bande('Eclat', pts(XI - .0058, XI - .0010, 10), a, b, M['eclat'], .0019, 2)
def sourire(x): return .0030 * max(0, (x + .006) / .0295) ** 2
def ext(x): return max(0, (x - X1) / .0061)
V += bande('Cil', pts(X0 - .002, X1 + .006, 28), lambda x: lidh(x) + (.0008 + .0036 * u(x) ** .8) * (1 - ext(x)) + .0028 * ext(x),
           lambda x: lidh(x) - .0012 * u(x) * (1 - ext(x)) + .0027 * ext(x), M['cil'], .0022, 2)
V += bande('Cil bas', pts(X0 + .016, X1 + .001, 14), lambda x: lidb(x) + .0004, lambda x: lidb(x) - .0015 * u(x), M['cil'], .0016, 1)
V += bande('Paupiere', pts(X0 + .006, X1 + .002, 16), lambda x: lidh(x) + .0060 - .002 * u(x), lambda x: lidh(x) + .0060 - .002 * u(x) - .0010 * sin(pi * u(x)), M['pli'], .0010, 1)
def sb(x): m = min(1, (x - .010) / .036); return ZY + .0140 + .0125 * m - .0085 * max(0, (x - .046) / .015) + (.0034 * m if COTE > 0 else 0)   # un sourcil plus haut que l'autre
V += bande('Sourcil', pts(.0100, .0610, 22), lambda x: sb(x) + .0040 * min(1, (.0630 - x) / .020), lambda x: sb(x) - .0066 * min(1, (.0612 - x) / .034), M['sourcil'], .0016, 2)
bo = -.0635
V += bande('Bouche', pts(-.0235, .0235, 26), lambda x: bo + .0010 * cos(x / .0235 * pi * 1.5) + .0022 * (x / .0235) ** 2 + .0009 + sourire(x),
           lambda x: bo + .0010 * cos(x / .0235 * pi * 1.5) + .0022 * (x / .0235) ** 2 + sourire(x) - .0015 * (1 - (x / .0236) ** 2), M['cil'], .0009, 1, False)
V += bande('Levre', pts(-.0100, .0100, 12), lambda x: bo - .0085, lambda x: bo - .0085 - .0021 * (1 - (x / .01) ** 2), M['pli'], .0008, 1, False)
V += bande('Nez', pts(-.0125, .0125, 20), lambda x: -.0318 + .0030 * (abs(x) / .0125) ** 2, lambda x: -.0318 + .0030 * (abs(x) / .0125) ** 2 - .0042 * (1 - (abs(x) / .0126) ** 2) ** .6, M['traitp'], .0009, 2, False)
V += bande('Arete', pts(.0085, .0125, 6), lambda x: -.004 - (.0125 - x) * 1.2, lambda x: -.004 - (.0125 - x) * 1.2 - .020 * sin(pi * (x - .0084) / .0042) , M['traitp'], .0009, 4, False)

# ------------------------------------------------------------------ oreilles
def oreille(s):
    cen = Vector((s * .0850 * GT, .004, HC.z - .014)); n = 14
    nx = Vector((s * .80, -.42, 0)).normalized(); hz = Vector((0, .22, 1)).normalized(); fy = nx.cross(hz).normalized()
    if fy.y > 0: fy = -fy
    vs, fs = [], []
    prof = [(1.00, -.016), (1.06, .004), (.98, .011), (.74, .010), (.60, .003), (.25, .001)]
    for k, h in prof:
        for i in range(n):
            a = 2 * pi * i / n
            larg = .0175 * (1 + .28 * sin(a)); vs.append(cen + fy * cos(a) * larg * k + hz * sin(a) * .0320 * k + nx * h)
    for q in range(len(prof) - 1):
        for i in range(n): fs.append((q*n + i, q*n + (i+1) % n, (q+1)*n + (i+1) % n, (q+1)*n + i))
    fs.append(tuple((len(prof) - 1) * n + i for i in range(n)))
    return objet('Oreille', vs, fs, M['peau'])
OR = [oreille(1), oreille(-1)]

# ------------------------------------------------------------------ cheveux : calotte + grandes meches taillees
def ligne(an):
    """Bas de la calotte selon l'angle (degres depuis le front)."""
    return float(np.interp(abs(an), [0, 18, 34, 46, 58, 70, 84, 96, 112, 140, 180], [50, 51, 47, 36, 14, -6, -4, 10, -14, -36, -40]))
def tp(an, ph, k=1.0):
    d = Vector((sin(radians(an)) * cos(radians(ph)), -cos(radians(an)) * cos(radians(ph)), sin(radians(ph))))
    return HC + d * rayon_tete(d) * GT * k
def calotte():
    A = list(range(-180, 180, 10)); n = len(A); K = [0, .05, .16, .3, .45, .6, .75, .9]
    vs, fs = [], []
    for q, t in enumerate(K):
        for an in A:
            l = ligne(an); ph = l + (88 - l) * t
            vs.append(tp(an, ph, [.985, 1.045, 1.075, 1.085, 1.09, 1.09, 1.085, 1.08][q]))
    for q in range(len(K) - 1):
        for i in range(n): fs.append((q*n+i, q*n+(i+1) % n, (q+1)*n+(i+1) % n, (q+1)*n+i))
    vs.append(tp(0, 90, 1.08)); b = (len(K) - 1) * n
    for i in range(n): fs.append((b+i, b+(i+1) % n, len(vs)-1))
    return objet('Calotte', vs, fs, M['cheveu'])
SEC = [(-1, 0), (-.80, .50), (-.52, .66), (-.40, .52), (-.14, 1), (.16, .98), (.40, .56), (.54, .68), (.82, .48), (1, 0), (.5, -.35), (-.5, -.35)]
NSEG = 16
def meche(P, w, e, vs, fs):
    """Meche en lame : arete centrale nette, pointe fine. P = points de controle (Vector)."""
    def cr(t):
        n = len(P) - 1; i = min(int(t * n), n - 1); f = t * n - i
        p0, p1, p2, p3 = P[max(i-1, 0)], P[i], P[i+1], P[min(i+2, n)]
        return .5 * ((2*p1) + (p2-p0)*f + (2*p0-5*p1+4*p2-p3)*f*f + (3*p1-p0-3*p2+p3)*f**3)
    b0 = len(vs); nseg = NSEG; ns = len(SEC)
    for i in range(nseg):
        t = i / nseg; p = cr(t); d = (cr(min(1, t + .03)) - cr(max(0, t - .03))).normalized()
        no = (p - (HC + Vector((0, .01, 0)))); no = (no - d * no.dot(d)).normalized(); la = d.cross(no).normalized()
        pr = (.62 + .38 * min(1, t / .30)) * (1 - max(0, (t - .30) / .70) ** 1.7)
        W, E_ = w * pr, e * (.5 + .5 * pr)
        for x, y in SEC: vs.append(p + la * x * W + no * y * E_)
    vs.append(cr(1)); t_ = len(vs) - 1
    for i in range(nseg - 1):
        for k in range(ns): fs.append((b0+i*ns+k, b0+i*ns+(k+1) % ns, b0+(i+1)*ns+(k+1) % ns, b0+(i+1)*ns+k))
    b = b0 + (nseg - 1) * ns
    for k in range(ns): fs.append((b+k, b+(k+1) % ns, t_))
    if ns > 6: fs.append(tuple(b0 + k for k in range(ns - 1, -1, -1)))
def cheveux():
    vs, fs = [], []
    m = lambda L, w, e: meche([tp(*q) for q in L], w, e, vs, fs)
    # dessus : balayees vers l'arriere, volume au front
    m([(6, 36, .90), (3, 54, 1.20), (2, 78, 1.22), (178, 62, 1.18), (174, 36, 1.27)], .036, .020)
    m([(-16, 39, .90), (-20, 56, 1.19), (-40, 76, 1.19), (-150, 66, 1.16), (-160, 40, 1.29)], .036, .019)
    m([(25, 38, .90), (32, 55, 1.18), (60, 70, 1.18), (140, 62, 1.15), (152, 38, 1.28)], .036, .019)
    m([(-36, 34, .90), (-50, 50, 1.14), (-84, 56, 1.15), (-128, 48, 1.14), (-143, 22, 1.28)], .035, .018)
    m([(44, 30, .90), (58, 47, 1.14), (88, 53, 1.15), (126, 44, 1.14), (142, 18, 1.28)], .035, .018)
    # cotes
    m([(-54, 22, .90), (-70, 33, 1.09), (-96, 34, 1.11), (-124, 22, 1.12), (-138, 2, 1.23)], .030, .015)
    m([(56, 20, .90), (72, 32, 1.09), (98, 33, 1.11), (124, 20, 1.12), (138, -1, 1.23)], .030, .015)
    m([(-74, 6, .90), (-90, 16, 1.07), (-112, 12, 1.10), (-134, -4, 1.12), (-146, -22, 1.24)], .026, .013)
    m([(74, 6, .90), (90, 16, 1.07), (112, 12, 1.10), (134, -4, 1.12), (146, -22, 1.24)], .026, .013)
    # nuque
    m([(180, 40, 1.05), (178, 18, 1.15), (180, -6, 1.15), (176, -27, 1.12), (182, -45, 1.28)], .034, .016)
    m([(160, 36, 1.05), (157, 14, 1.15), (158, -10, 1.14), (160, -29, 1.10), (157, -44, 1.24)], .030, .015)
    m([(-160, 36, 1.05), (-158, 14, 1.15), (-157, -10, 1.14), (-160, -29, 1.10), (-158, -44, 1.24)], .030, .015)
    # pattes devant l'oreille
    m([(-68, 16, 1.03), (-66, 2, 1.05), (-65, -10, 1.04), (-62, -22, 1.02)], .012, .007)
    m([(68, 16, 1.03), (66, 2, 1.05), (65, -10, 1.04), (62, -22, 1.02)], .012, .007)
    # deux meches qui retombent sur le front
    m([(-10, 52, 1.12), (-17, 47, 1.24), (-28, 34, 1.21), (-33, 17, 1.13)], .017, .009)
    m([(-4, 52, 1.12), (-7, 46, 1.21), (-14, 36, 1.18), (-15, 24, 1.11)], .011, .007)
    m([(14, 40, .90), (16, 55, 1.24), (28, 74, 1.27), (160, 66, 1.23), (166, 44, 1.36)], .014, .012)
    m([(-5, 42, .90), (-10, 58, 1.25), (-20, 78, 1.28), (-168, 64, 1.23), (-172, 42, 1.38)], .013, .012)
    m([(-26, 40, .90), (-34, 54, 1.21), (-62, 68, 1.22), (-138, 58, 1.20), (-150, 34, 1.36)], .013, .011)
    m([(35, 38, .90), (45, 52, 1.20), (74, 63, 1.21), (134, 54, 1.20), (148, 30, 1.36)], .013, .011)
    m([(-46, 30, .90), (-62, 41, 1.14), (-92, 45, 1.16), (-126, 35, 1.17), (-140, 12, 1.32)], .012, .010)
    m([(50, 28, .90), (66, 40, 1.14), (94, 43, 1.16), (126, 32, 1.17), (140, 8, 1.32)], .012, .010)
    m([(-13, 50, 1.14), (-24, 50, 1.26), (-40, 38, 1.22), (-47, 20, 1.13)], .010, .007)
    m([(8, 46, 1.10), (12, 47, 1.22), (20, 38, 1.19), (22, 27, 1.10)], .009, .006)
    return objet('Meches', vs, fs, M['cheveu'])
CAL = calotte(); ME = cheveux()
bpy.context.view_layer.objects.active = ME
for o in (ME,):
    bm = bmesh.new(); bm.from_mesh(o.data)
    for e in bm.edges:
        if len(e.link_faces) == 2 and e.calc_face_angle(0) > radians(70): e.smooth = False
    bm.to_mesh(o.data); bm.free()


# ------------------------------------------------------------------ peinture : occlusion et aretes calculees sur la sculpture
VET = [PA, HA, PN, CT, CE, CH, BA, BA2, BJ, BJ2, BO, AR, PE] + SA + BI
PEINTS = [C] + VET + OR + [CAL, ME]
subdiv(CAL, 1); applique(CAL); subdiv(ME, 1); applique(ME)
w = bpy.data.worlds.new('Occlusion'); sc.world = w; w.light_settings.distance = .16
sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.cycles.device = 'CPU'
for o in PEINTS:
    me = o.data
    me.attributes.new('repos', 'FLOAT_VECTOR', 'POINT').data.foreach_set('vector', co_(o).ravel())
    me.color_attributes.new('ao', 'FLOAT_COLOR', 'POINT'); me.color_attributes.active_color = me.color_attributes['ao']
for o in V: o.hide_render = True
for o in bpy.data.objects: o.select_set(o in PEINTS)
bpy.context.view_layer.objects.active = C
bpy.ops.object.bake(type='AO', target='VERTEX_COLORS'); log('occlusion calculee')
for o in V: o.hide_render = False
def sous_nez(P):
    q = (P - np.array(HC)) / GT; return np.exp(-(q[:, 0] / .030) ** 4 - ((q[:, 2] + .046) / .0125) ** 4) * (q[:, 1] < -.05)
def ombres_visage(P):
    """Plans du visage poses au pinceau : creux de joue, tempe, coin de l'oeil, sous la levre, sous la machoire."""
    q = (P - np.array(HC)) / GT; x, y, z = np.abs(q[:, 0]), q[:, 1], q[:, 2]; r = np.zeros(len(P))
    def tr(A, B, w0, w1, f):
        a, d = np.array(A), np.array(B) - np.array(A); t = np.clip(((x - a[0]) * d[0] + (z - a[1]) * d[1]) / (d @ d), 0, 1)
        return f * np.exp(-((np.hypot(x - a[0] - t * d[0], z - a[1] - t * d[1])) / (w0 + (w1 - w0) * t)) ** 4)
    for a in ((.082, -.030), (.047, -.058), .017, .005, .70), ((.084, .030), (.074, .000), .011, .006, .50), ((.0135, .016), (.0150, .004), .0055, .004, .55), ((.0, -.0775), (.009, -.0765), .0038, .0025, .55):
        r = np.maximum(r, tr(*a) * (y < 0))
    return np.clip(r, 0, 1)
for o in PEINTS:
    me = o.data; nv = len(me.vertices); ao = np.repeat(lit(me.color_attributes['ao'].data, 'color', nv * 4).reshape(-1, 4)[:, :1], 3, 1)
    E_ = aretes(o); P = co_(o); n = no_(o); L_ = np.linalg.norm(P[E_[:, 0]] - P[E_[:, 1]], axis=1).mean()
    ao = lisse(ao, E_, 2, .5)[:, 0]
    k = min(40, max(2, int((.011 / L_) ** 2))); cu = ((P - lisse(P, E_, k, .6)) * n).sum(1); cu = lisse(np.repeat(cu[:, None], 3, 1), E_, 1, .5)[:, 0]
    q = np.stack([ao, np.clip(cu / .0032, -1, 1) * .5 + .5, ombres_visage(P) if o is C else np.zeros(nv), 1 - sous_nez(P) if o is C else np.ones(nv)], 1)
    me.color_attributes.remove(me.color_attributes['ao']); me.color_attributes.new('peint', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', q.ravel())

# ------------------------------------------------------------------ peau du squelette (4 os au plus par point, limite d'Unity)
kd = KDTree(len(CAGE.data.vertices)); [kd.insert(v.co, v.index) for v in CAGE.data.vertices]; kd.balance()
def rigge(o, os_seul=None, bassin=0):
    o.vertex_groups.clear()
    if os_seul: o.vertex_groups.new(name=os_seul).add(range(len(o.data.vertices)), 1, 'REPLACE')
    else:
        gs = {g.index: o.vertex_groups.new(name=g.name) for g in CAGE.vertex_groups}
        for v in o.data.vertices:
            pr = kd.find_n(v.co, 6); acc = {}; tot = sum(1 / (d * d + 1e-5) for _, _, d in pr)
            for _, i, d in pr:
                for g_ in CAGE.data.vertices[i].groups: acc[g_.group] = acc.get(g_.group, 0) + g_.weight / (d * d + 1e-5) / tot
            if bassin: acc = {k: x * (1 - bassin) for k, x in acc.items()}; hi = CAGE.vertex_groups['Hips'].index; acc[hi] = acc.get(hi, 0) + bassin
            for k, x in sorted(acc.items(), key=lambda t: -t[1])[:4]: gs[k].add([v.index], x, 'REPLACE')
    o.modifiers.new('Squelette', 'ARMATURE').object = RIG; o.parent = RIG
def rigge_pans(o):
    """Les pans suivent la cuisse du meme cote : la jambe ne passe plus au travers quand le genou monte."""
    o.vertex_groups.clear(); g3 = [o.vertex_groups.new(name=n) for n in ('Hips', 'UpperLeg.L', 'UpperLeg.R')]
    for v in o.data.vertices:
        j = .94 * (1 - ss(v.co.z, .915, 1.105)); g_ = ss(v.co.x, -.065, .065)
        for g, x in zip(g3, (1 - j, j * g_, j * (1 - g_))):
            if x > 0: g.add([v.index], x, 'REPLACE')
    o.modifiers.new('Squelette', 'ARMATURE').object = RIG; o.parent = RIG
if CUIT:
    exec(compile(open(os.path.join(ICI, 'jeu.py'), encoding='utf8').read(), 'jeu.py', 'exec')); sys.stdout.flush(); os._exit(0)
C.modifiers.clear(); C.modifiers.new('Squelette', 'ARMATURE').object = RIG
for o in [PA, HA, CH, BA, BA2, BJ, BJ2, PN] + SA + BI: rigge_pans(o) if o is PN or o.name.startswith('Biais pans') else rigge(o)
for o in [CT, CE, BO, AR, PE]: rigge(o, 'Hips')
for o in V + OR + [CAL, ME]: rigge(o, 'Head')
for o, e in [(C, .0036), (PA, .0040), (HA, .0030), (PN, .0036), (CH, .0040), (CAL, .0036), (ME, .0032), (CT, .003), (CE, .0030), (PE, .0028), (BO, .002), (BA, .003), (BA2, .003), (BJ, .003), (BJ2, .003)] + [(o, .0026) for o in OR + SA]: contour(o, e)
def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
log('triangles sculpture', sum(tris(o) for o in PEINTS + V), 'cage jeu', cage_tris)

def tourne(n, axe, deg):
    b = RIG.pose.bones[n]; bpy.context.view_layer.update()
    R_ = Matrix.Rotation(radians(deg), 4, axe); h = b.matrix.translation.copy()
    b.matrix = Matrix.Translation(h) @ R_ @ Matrix.Translation(-h) @ b.matrix; bpy.context.view_layer.update()
def enchaine(L):
    for b in RIG.pose.bones: b.matrix_basis = Matrix()
    for n, axe, d in L: tourne(n, axe, d)
    RIG.location.z = 0; bpy.context.view_layer.update()
    RIG.location.z = -co_(CH.evaluated_get(bpy.context.evaluated_depsgraph_get()))[:, 2].min() - .003
def rep(n): return RIG.pose.bones[n]
def oriente(n, d):
    b = rep(n); bpy.context.view_layer.update(); a = (b.tail - b.head).normalized(); R_ = a.rotation_difference(Vector(d).normalized()).to_matrix().to_4x4(); h = b.matrix.translation.copy()
    b.matrix = Matrix.Translation(h) @ R_ @ Matrix.Translation(-h) @ b.matrix; bpy.context.view_layer.update()
def membre(n1, n2, cible, pole):
    """Place le bout d'un membre a deux os sur une cible ; pole = cote ou part le coude ou le genou."""
    b1, b2 = rep(n1), rep(n2); bpy.context.view_layer.update(); a = b1.head.copy(); l1, l2 = b1.length, b2.length; d = Vector(cible) - a; D = min(d.length, (l1 + l2) * .9995); d.normalize()
    x = (l1 * l1 - l2 * l2 + D * D) / (2 * D); p = Vector(pole); p = (p - d * p.dot(d)).normalized(); k = a + d * x + p * math.sqrt(max(0, l1 * l1 - x * x))
    oriente(n1, k - a); oriente(n2, a + d * D - k)
def pied(c, lacet):
    b = rep('Foot' + c); bpy.context.view_layer.update(); h = b.matrix.translation.copy(); b.matrix = Matrix.Translation(h) @ (Matrix.Rotation(radians(lacet), 4, 'Z') @ b.bone.matrix_local.to_3x3().to_4x4()); bpy.context.view_layer.update()
def ferme(c, d1, d2, p=0):
    for n, d in (('Fingers1', d1), ('Fingers2', d2), ('Thumb1', p), ('Thumb2', p)): rep(n + c).matrix_basis = Matrix.Rotation(radians(-d), 4, 'X')
    bpy.context.view_layer.update()
def pose_garde():
    """Poids sur la jambe droite : bassin et epaules penches en sens inverse, buste tourne, une main a la ceinture."""
    enchaine([('Hips', 'Y', 6), ('Hips', 'Z', 12), ('Spine', 'Y', -8), ('Spine', 'X', -3), ('Chest', 'Z', -22), ('Chest', 'Y', -5), ('Chest', 'X', 2), ('Neck', 'X', 6), ('Head', 'Z', 18), ('Head', 'X', -2), ('Head', 'Y', 5)])
    rep('Hips').matrix = Matrix.Translation((-.050, 0, -.022)) @ rep('Hips').matrix; bpy.context.view_layer.update()
    tourne('UpperLeg.L', 'Z', 18); tourne('UpperLeg.R', 'Z', -22)
    membre('UpperLeg.R', 'LowerLeg.R', (-.100, .035, .105), (-.15, -1, 0)); pied('.R', -16); membre('UpperLeg.L', 'LowerLeg.L', (.235, -.150, .108), (.55, -1, 0)); pied('.L', 32)
    membre('UpperArm.L', 'LowerArm.L', (.215, -.130, 1.175), (1, .55, -.1)); oriente('Hand.L', (-.55, -.28, -.75)); ferme('.L', 12, 22)
    membre('UpperArm.R', 'LowerArm.R', (-.375, -.100, 1.060), (-.5, 1, 0)); oriente('Hand.R', (-.12, -.35, -1)); ferme('.R', 62, 85, 22)
def pose_test():
    enchaine([('Chest', 'Z', 18), ('Head', 'Z', -14), ('UpperArm.R', 'Y', 62), ('LowerArm.R', 'X', -70), ('UpperArm.L', 'X', -45), ('LowerArm.L', 'X', -65),
        ('UpperLeg.L', 'X', -48), ('LowerLeg.L', 'X', 62), ('UpperLeg.R', 'X', 20), ('LowerLeg.R', 'X', 18)])

# ------------------------------------------------------------------ decor, lumiere, camera
def toon_sol(nom, ombre, base):
    m = plat(nom, base); nt = m.node_tree; e = next(n for n in nt.nodes if n.type == 'EMISSION'); d = nt.nodes.new('ShaderNodeBsdfDiffuse'); d.inputs[0].default_value = (1, 1, 1, 1)
    s = nt.nodes.new('ShaderNodeShaderToRGB'); rp = nt.nodes.new('ShaderNodeValToRGB'); rp.color_ramp.elements[0].position = .30; rp.color_ramp.elements[1].position = .42
    rp.color_ramp.elements[0].color = lin(ombre); rp.color_ramp.elements[1].color = lin(base); nt.links.new(d.outputs[0], s.inputs[0]); nt.links.new(s.outputs[0], rp.inputs[0]); nt.links.new(rp.outputs[0], e.inputs[0]); return m
def sol():
    vs, fs, mi = [], [], []
    m1 = toon_sol('Dalle A', '#3d3140', '#8d7363'); m2 = toon_sol('Dalle B', '#382d3c', '#85695b'); j = toon_sol('Joint', '#1f1824', '#4a3836')
    for i in range(-3, 4):
        for k in range(-3, 4):
            b = len(vs); e = .012
            vs += [(i+e-.5, k+e-.5, 0), (i+1-e-.5, k+e-.5, 0), (i+1-e-.5, k+1-e-.5, 0), (i+e-.5, k+1-e-.5, 0)]; fs.append((b, b+1, b+2, b+3)); mi.append((i + k) % 2)
    b = len(vs); vs += [(-3.5, -3.5, -.006), (3.5, -3.5, -.006), (3.5, 3.5, -.006), (-3.5, 3.5, -.006)]; fs.append((b, b+1, b+2, b+3)); mi.append(2)
    o = objet('Sol', vs, fs, [m1, m2, j], False)
    for p, m in zip(o.data.polygons, mi): p.material_index = m
    return o
SOL = sol()
so = bpy.data.lights.new('Soleil', 'SUN'); so.energy = 3.0; so.angle = radians(1.5); so.use_shadow = True
SO = bpy.data.objects.new('Soleil', so); col.objects.link(SO); SO.rotation_euler = Vector((-.52, -.62, .78)).to_track_quat('Z', 'Y').to_euler()
w = bpy.data.worlds.new('Fond'); sc.world = w
bg = next((n for n in w.node_tree.nodes if n.type == 'BACKGROUND'), None) or w.node_tree.nodes.new('ShaderNodeBackground')
if not any(n.type == 'OUTPUT_WORLD' for n in w.node_tree.nodes):
    wo = w.node_tree.nodes.new('ShaderNodeOutputWorld'); w.node_tree.links.new(bg.outputs[0], wo.inputs[0])
# fond vu par la camera seulement, pour ne pas laver les ombres
lp = w.node_tree.nodes.new('ShaderNodeLightPath'); mx = w.node_tree.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'
si = [i for i in mx.inputs if i.enabled]; w.node_tree.links.new(lp.outputs['Is Camera Ray'], si[0]); si[1].default_value = (.05, .05, .06, 1); si[2].default_value = lin('#35323f')
w.node_tree.links.new([o for o in mx.outputs if o.enabled][0], bg.inputs[0])
cam = bpy.data.objects.new('Camera', bpy.data.cameras.new('Camera')); col.objects.link(cam); sc.camera = cam
sc.render.engine = 'BLENDER_EEVEE'; sc.eevee.taa_render_samples = 48
sc.view_settings.view_transform = 'Standard'; sc.render.image_settings.file_format = 'PNG'

def vise(az, el, cible, dist, focale, taille, sol_=True):
    a, e = radians(az), radians(el); d = Vector((sin(a)*cos(e), -cos(a)*cos(e), sin(e)))
    cam.location = Vector(cible) + d * dist; cam.rotation_euler = d.to_track_quat('Z', 'Y').to_euler(); cam.data.lens = focale
    sc.render.resolution_x, sc.render.resolution_y = taille; SOL.hide_render = not sol_
    # le soleil reste a gauche de la camera
    ds = (Matrix.Rotation(a, 3, 'Z') @ Vector((-.55, -.62, .74))).normalized()
    SO.rotation_euler = ds.to_track_quat('Z', 'Y').to_euler()
    bo = (Matrix.Rotation(a, 3, 'Z') @ Vector((.80, .50, .35))).normalized()
    for m in bpy.data.materials:
        if m.node_tree and 'SOLEIL' in m.node_tree.nodes: m.node_tree.nodes['SOLEIL'].inputs[1].default_value = ds; m.node_tree.nodes['BORD'].inputs[1].default_value = bo
CORPS = (0, 0, .99)
VUE = {'face': (0, 5, CORPS, 8, 118, (1100, 1600)), 'tq': (32, 6, CORPS, 8, 118, (1100, 1600)), 'profil': (90, 5, CORPS, 8, 118, (1100, 1600)), 'dos': (205, 8, CORPS, 8, 118, (1100, 1600)),
       'tete': (30, 3, (0, -.02, 1.80), 3, 150, (1200, 1200)), 'tface': (2, 2, (0, -.02, 1.80), 3, 150, (1200, 1200)), 'buste': (24, 4, (0, 0, 1.45), 5, 130, (1200, 1400)), 'bas': (28, 12, (0, 0, .55), 5, 130, (1200, 1400)),
       'jeu': (0, 50, (0, 0, .6), 14, 70, (1600, 900)), 'zoomjeu': (0, 50, (0, 0, .95), 14, 190, (1000, 1200)), 'test': (30, 10, CORPS, 8, 100, (1100, 1500))}
pose_garde()
if 'argile' in args:
    g_ = bpy.data.materials.new('argile'); b_ = next(n for n in g_.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b_.inputs['Base Color'].default_value = (.45, .42, .4, 1); b_.inputs['Roughness'].default_value = .6
    for o in PEINTS:
        if 'Contour' in o.modifiers: o.modifiers.remove(o.modifiers['Contour'])
        for i in range(len(o.data.materials)): o.data.materials[i] = g_
if 'sans-blend' not in args: bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'heros-homme.blend'), compress=True)
for n in VUES:
    pose_test() if n == 'test' else pose_garde()
    vise(*VUE[n]); sc.render.filepath = f'{OUT}/{n}.png'; bpy.ops.render.render(write_still=True)
log('rendus finis')
