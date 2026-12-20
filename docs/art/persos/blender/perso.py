"""Perso commun homme : corps, visage, cheveux, matieres peintes, contour, squelette, rendus.
blender -b --factory-startup -P perso.py -- <dossier absolu> [face,profil,...] [sans-blend]
Enregistre corps-homme.blend a cote de ce script."""
import bpy, bmesh, math, sys, os
import numpy as np
ICI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, ICI)
import corps
from corps import HC, GT, tete, rayon_tete
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
from math import sin, cos, pi, radians

args = sys.argv[sys.argv.index('--') + 1:]
OUT = args[0]; VUES = args[1].split(',') if len(args) > 1 else ['face', 'tq', 'profil', 'dos', 'tete', 'jeu']
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; col = sc.collection

def lin(h):
    h = h.lstrip('#'); c = [int(h[i:i+2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c) + (1,)

# ------------------------------------------------------------------ matieres
def toon(nom, base, ombre, clair=None, brosse=.16, seuil=.30, haut=None, visage=False):
    """Deux tons francs, bord de l'ombre brosse, touche claire peinte, degrade de haut en bas."""
    m = bpy.data.materials.new(nom); nt = m.node_tree; nt.nodes.clear()
    N = nt.nodes.new; L = nt.links.new
    def math_(op, a, b, clamp=False):
        n = N('ShaderNodeMath'); n.operation = op; n.use_clamp = clamp
        for i, v in enumerate((a, b)):
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            else: L(v, n.inputs[i])
        return n.outputs[0]
    def mix(f, a, b):
        n = N('ShaderNodeMix'); n.data_type = 'RGBA'
        s = [i for i in n.inputs if i.enabled]
        L(f, s[0]) if not isinstance(f, (int, float)) else setattr(s[0], 'default_value', f)
        for i, v in ((1, a), (2, b)):
            if isinstance(v, tuple): s[i].default_value = v
            else: L(v, s[i])
        return [o for o in n.outputs if o.enabled][0]
    d = N('ShaderNodeBsdfDiffuse'); d.inputs['Color'].default_value = (1, 1, 1, 1)
    s2 = N('ShaderNodeShaderToRGB'); L(d.outputs[0], s2.inputs[0])
    bw = N('ShaderNodeRGBToBW'); L(s2.outputs[0], bw.inputs[0])
    lu = bw.outputs[0]
    co = N('ShaderNodeTexCoord')
    if visage:   # le visage ignore les ombres portees : lumiere calculee sur une forme simplifiee
        def vec(op, a, b=None):
            n = N('ShaderNodeVectorMath'); n.operation = op
            for i, v in enumerate((a, b)):
                if v is None: continue
                if isinstance(v, tuple): n.inputs[i].default_value = v
                else: L(v, n.inputs[i])
            return n
        ge = N('ShaderNodeNewGeometry'); ra = vec('NORMALIZE', vec('SUBTRACT', co.outputs['Object'], tuple(HC + Vector((0, .02, .015)))).outputs[0])
        sm = vec('ADD', vec('MULTIPLY', ge.outputs['Normal'], (.20,) * 3).outputs[0], vec('MULTIPLY', ra.outputs[0], (.80,) * 3).outputs[0])
        do = vec('DOT_PRODUCT', vec('NORMALIZE', sm.outputs[0]).outputs[0], (0, 0, 1)); do.name = 'SOLEIL'
        lu = math_('MULTIPLY', do.outputs['Value'], .95)
    mp = N('ShaderNodeMapping'); mp.inputs['Rotation'].default_value = (.3, .5, .4); mp.inputs['Scale'].default_value = (26, 26, 5)
    L(co.outputs['Object'], mp.inputs['Vector'])
    nz = N('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = 1.0; nz.inputs['Detail'].default_value = 3; L(mp.outputs[0], nz.inputs['Vector'])
    br = math_('MULTIPLY', math_('SUBTRACT', nz.outputs[0], .5), brosse)
    lum = math_('ADD', lu, br)
    t = math_('MULTIPLY', math_('SUBTRACT', lum, seuil), 55, True)
    c = mix(t, lin(ombre), lin(base))
    if clair:
        t2 = math_('MULTIPLY', math_('SUBTRACT', math_('ADD', lu, math_('MULTIPLY', br, .45)), haut or .80), 45, True)
        c = mix(t2, c, lin(clair))
    e = N('ShaderNodeEmission'); L(c, e.inputs[0])
    o = N('ShaderNodeOutputMaterial'); L(e.outputs[0], o.inputs[0])
    m.diffuse_color = lin(base)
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
    peau=toon('Peau', '#c98a62', '#8a4a44', '#dfa57a', .10, .30, .86),
    visage=toon('Visage', '#c98a62', '#8a4a44', '#dfa57a', .05, .20, .90, True),
    semelle=toon('Semelle', '#37262a', '#22161d', None, .06, .28), laniere=toon('Laniere', '#3b272a', '#261820', '#4f3636', .10, .30, .88),
    trait=plat('Trait peint', '#2a2436'), traitp=plat('Trait peau', '#8a4a44'), machoire=plat('Sous la machoire', '#743b3d'),
    combi=toon('Combinaison', '#4d4859', '#2b2538', '#625d70', .16, .34, .91),
    pan=toon('Panneau', '#5d5968', '#373146', '#7b7688', .16, .34, .91),
    botte=toon('Botte', '#54392f', '#321f25', '#735041', .20, .30, .76),
    ourlet=toon('Ourlet', '#b9b0a4', '#6f6673', None, .06, .28),
    cheveu=toon('Cheveux', '#45241f', '#25131b', '#6d3a2c', .22, .28, .70),
    blanc=plat('Oeil blanc', '#f1e8df'), iris=plat('Iris', '#8c4a22'), pup=plat('Pupille', '#1c1016'),
    cil=plat('Trait', '#24141a'), eclat=plat('Eclat', '#ffffff'), ombreoeil=plat('Ombre oeil', '#bda9a6'),
    levre=plat('Levre', '#a0605a'), pli=plat('Pli', '#9a5a4a'), contour=contour_mat())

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

# ------------------------------------------------------------------ corps
C = corps.objet()
for k in ('peau', 'combi', 'pan', 'botte', 'visage', 'semelle', 'machoire', 'laniere'): C.data.materials.append(M[k])
cage_tris = sum(len(p.vertices) - 2 for p in C.data.polygons)
subdiv(C)
dg = bpy.context.evaluated_depsgraph_get(); ev = C.evaluated_get(dg); me = ev.to_mesh()
BV = BVHTree.FromPolygons([v.co.copy() for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
# ourlets : bords entre deux matieres, sur la surface lissee
bords = {}
for p in me.polygons:
    for e in p.edge_keys: bords.setdefault(e, []).append(p.material_index)
def ourlet(nom, paire, ray):
    E_ = [e for e, m in bords.items() if len(m) == 2 and (set(m) == paire or (paire == {1, 3} and set(m) == {2, 3}))]
    adj = {}
    for a, b in E_: adj.setdefault(a, []).append(b); adj.setdefault(b, []).append(a)
    vus, chaines = set(), []
    for dep in sorted(adj, key=lambda k: len(adj[k])):
        if dep in vus: continue
        ch = [dep]; vus.add(dep)
        while True:
            n = [x for x in adj[ch[-1]] if x not in vus]
            if not n: break
            ch.append(n[0]); vus.add(n[0])
        ferme = ch[0] in adj[ch[-1]] and len(ch) > 3
        chaines.append((ch[::2] if ferme else ch[::2] + ([ch[-1]] if len(ch) % 2 == 0 else []), ferme))
    vs, fs = [], []
    for ch, ferme in chaines:
        n = len(ch); b0 = len(vs)
        for i, k in enumerate(ch):
            p = me.vertices[k].co; nr = me.vertices[k].normal
            a = me.vertices[ch[(i - 1) % n if ferme else max(i - 1, 0)]].co; b = me.vertices[ch[(i + 1) % n if ferme else min(i + 1, n - 1)]].co
            t = (b - a).normalized(); s = t.cross(nr).normalized()
            for u, w in ((-1, -.3), (-.75, .7), (.75, .7), (1, -.3)): vs.append(p + s * u * ray + nr * w * ray * .9)
        for i in range(n if ferme else n - 1):
            q = (i + 1) % n
            for k in range(3): fs.append((b0 + i*4 + k, b0 + q*4 + k, b0 + q*4 + k + 1, b0 + i*4 + k + 1))
    return objet(nom, vs, fs, M['ourlet'])
HEM = [ourlet('Ourlets', {0, 1}, .0052), ourlet('Ourlet chaussures', {1, 3}, .0062), ourlet('Coutures', {1, 2}, .0024)]

# ------------------------------------------------------------------ traits peints sur le corps (facon encre)
def trait(nom, P, larg, sens, mat='trait', miroir=True):
    obs = []
    for s in ((1, -1) if miroir else (1,)):
        vs, fs = [], []; n = 16; di = Vector(sens); di.x *= s
        def cr(t):
            m_ = len(P) - 1; i = min(int(t * m_), m_ - 1); f = t * m_ - i; q = [Vector(P[max(0, min(m_, k))]) for k in (i-1, i, i+1, i+2)]
            return .5 * ((2*q[1]) + (q[2]-q[0])*f + (2*q[0]-5*q[1]+4*q[2]-q[3])*f*f + (3*q[1]-q[0]-3*q[2]+q[3])*f**3)
        for i in range(n):
            t = i / (n - 1); p = cr(t); d = (cr(min(1, t + .02)) - cr(max(0, t - .02))).normalized(); no = Vector((-d.y, d.x))
            for k in (-1, 1):
                q = p + no * k * larg * .5 * (sin(pi * min(1, t * 1.02)) ** .7 + .04)
                lat = Vector((0, 0, 1)).cross(-di).normalized()
                ori = (Vector((s * q.x, 0, q.y)) if abs(di.y) > .5 else Vector((s * .3, q.x, q.y))) - di * .6
                h = BV.ray_cast(ori, di); hp = h[0] + h[1] * .0012 if h[0] else ori
                vs.append(hp)
        for i in range(n - 1): fs.append((2*i, 2*i+1, 2*i+3, 2*i+2))
        obs.append(objet(nom, vs, fs, M[mat]))
    return obs
F_, D_ = (0, 1, 0), (0, -1, 0)
TR = trait('Pectoral', [(.018, 1.448), (.060, 1.430), (.115, 1.436), (.158, 1.474)], .0075, F_)
TR += trait('Sternum', [(0, 1.555), (.001, 1.50), (0, 1.452)], .0050, F_, miroir=False)
TR += trait('Ventre', [(0, 1.395), (.0015, 1.32), (0, 1.22)], .0048, F_, miroir=False)
TR += trait('Cotes', [(.118, 1.395), (.098, 1.36), (.086, 1.31)], .0055, F_)
TR += trait('Aine', [(.128, 1.135), (.092, 1.075), (.058, 1.035)], .0060, F_)
TR += trait('Clavicule', [(.030, 1.640), (.075, 1.646), (.125, 1.640)], .0050, F_)
TR += trait('Genou', [(.080, .575), (.084, .535), (.112, .512), (.140, .535)], .0055, F_)
TR += trait('Cuisse', [(.080, .72), (.074, .66), (.080, .605)], .0055, F_)
TR += trait('Dos', [(0, 1.60), (.0015, 1.42), (0, 1.20)], .0075, D_, miroir=False)
TR += trait('Omoplate', [(.052, 1.54), (.062, 1.47), (.105, 1.435), (.140, 1.45)], .0070, D_)
TR += trait('Mollet', [(.108, .42), (.122, .375), (.120, .31)], .0055, D_)
TR += trait('Fessier', [(.030, .925), (.075, .905), (.125, .925)], .0075, D_)

# ------------------------------------------------------------------ visage peint, pose sur la peau
def pose(x, z, h=.0007):
    hit = BV.ray_cast(Vector((x, -.6, z)), Vector((0, 1, 0)))
    return Vector((x, hit[0].y - h, z)) if hit[0] else Vector((x, -.1, z))
def bande(nom, xs, hautf, basf, mat, h, rangs=3, miroir=True):
    obs = []
    for s in ((1, -1) if miroir else (1,)):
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
X0, X1, ZY = .0150, .0545, .0035                     # coin interieur, coin exterieur, hauteur des yeux
def u(x): return max(0, min(1, (x - X0) / (X1 - X0)))
def lidh(x): return ZY + .0040 * u(x) + .0115 * sin(pi * u(x) ** .80) ** .75
def lidb(x): return ZY + .0040 * u(x) - .0070 * sin(pi * u(x) ** 1.25) ** .9
XI, ZI, RI = .0345, ZY + .0040, .0094
def disque(cx, cz, rx, rz):
    f = lambda x: math.sqrt(max(0, 1 - ((x - cx) / rx) ** 2)) * rz
    return (lambda x: min(cz + f(x), lidh(x)), lambda x: max(cz - f(x), lidb(x)))
V = []
V += bande('Blanc', pts(X0, X1, 22), lidh, lidb, M['blanc'], .0006)
a, b = disque(XI, ZI, RI, RI * 1.12); V += bande('Iris', pts(XI - RI, XI + RI, 20), a, b, M['iris'], .0010)
a, b = disque(XI, ZI + .0005, RI * .50, RI * .62); V += bande('Pupille', pts(XI - RI * .5, XI + RI * .5, 14), a, b, M['pup'], .0013)
V += bande('Ombre', pts(X0, X1, 22), lidh, lambda x: lidh(x) - .0034 * sin(pi * u(x)), M['ombreoeil'], .0015, 1)
a, b = disque(XI - .0034, ZI + .0042, .0024, .0026); V += bande('Eclat', pts(XI - .0058, XI - .0010, 10), a, b, M['eclat'], .0019, 2)
def ext(x): return max(0, (x - X1) / .0061)
V += bande('Cil', pts(X0 - .002, X1 + .006, 28), lambda x: lidh(x) + (.0008 + .0036 * u(x) ** .8) * (1 - ext(x)) + .0028 * ext(x),
           lambda x: lidh(x) - .0012 * u(x) * (1 - ext(x)) + .0027 * ext(x), M['cil'], .0022, 2)
V += bande('Cil bas', pts(X0 + .016, X1 + .001, 14), lambda x: lidb(x) + .0004, lambda x: lidb(x) - .0015 * u(x), M['cil'], .0016, 1)
V += bande('Paupiere', pts(X0 + .006, X1 + .002, 16), lambda x: lidh(x) + .0082 - .002 * u(x), lambda x: lidh(x) + .0082 - .002 * u(x) - .0011 * sin(pi * u(x)), M['pli'], .0010, 1)
def sb(x): return ZY + .0225 + .0105 * min(1, (x - .011) / .036) - .0085 * max(0, (x - .047) / .015)
V += bande('Sourcil', pts(.0110, .0620, 22), lambda x: sb(x) + .0030 * min(1, (.0630 - x) / .020), lambda x: sb(x) - .0046 * min(1, (.0622 - x) / .030), M['cheveu'], .0016, 2)
bo = -.0635
V += bande('Bouche', pts(-.0235, .0235, 26), lambda x: bo + .0010 * cos(x / .0235 * pi * 1.5) + .0022 * (x / .0235) ** 2 + .0007,
           lambda x: bo + .0010 * cos(x / .0235 * pi * 1.5) + .0022 * (x / .0235) ** 2 - .0011 * (1 - (x / .0236) ** 2), M['cil'], .0009, 1, False)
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
def meche(P, w, e, vs, fs, nseg=12):
    """Meche en lame : arete centrale nette, pointe fine. P = points de controle (Vector)."""
    def cr(t):
        n = len(P) - 1; i = min(int(t * n), n - 1); f = t * n - i
        p0, p1, p2, p3 = P[max(i-1, 0)], P[i], P[i+1], P[min(i+2, n)]
        return .5 * ((2*p1) + (p2-p0)*f + (2*p0-5*p1+4*p2-p3)*f*f + (3*p1-p0-3*p2+p3)*f**3)
    b0 = len(vs)
    for i in range(nseg):
        t = i / nseg; p = cr(t); d = (cr(min(1, t + .03)) - cr(max(0, t - .03))).normalized()
        no = (p - (HC + Vector((0, .01, 0)))); no = (no - d * no.dot(d)).normalized(); la = d.cross(no).normalized()
        pr = (.62 + .38 * min(1, t / .30)) * (1 - max(0, (t - .30) / .70) ** 1.7)
        W, E_ = w * pr, e * (.5 + .5 * pr)
        for x, y in ((-1, 0), (-.50, .62), (0, 1), (.50, .62), (1, 0), (0, -.55)): vs.append(p + la * x * W + no * y * E_)
    vs.append(cr(1)); t_ = len(vs) - 1
    for i in range(nseg - 1):
        for k in range(6): fs.append((b0+i*6+k, b0+i*6+(k+1) % 6, b0+(i+1)*6+(k+1) % 6, b0+(i+1)*6+k))
    b = b0 + (nseg - 1) * 6
    for k in range(6): fs.append((b+k, b+(k+1) % 6, t_))
    fs.append(tuple(b0 + k for k in range(5, -1, -1)))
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
    return objet('Meches', vs, fs, M['cheveu'])
CAL = calotte(); ME = cheveux()
bpy.context.view_layer.objects.active = ME
for o in (ME,):
    bm = bmesh.new(); bm.from_mesh(o.data)
    for e in bm.edges:
        if len(e.link_faces) == 2 and e.calc_face_angle(0) > radians(38): e.smooth = False
    bm.to_mesh(o.data); bm.free()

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
    os_('UpperLeg' + c, f(.095, .004, .960), f(.112, -.008, .545), 'Hips', False); os_('LowerLeg' + c, f(.112, -.008, .545), f(.125, .014, .105), 'UpperLeg' + c)
    os_('Foot' + c, f(.125, .014, .105), f(.130, -.125, .030), 'LowerLeg' + c); os_('Toes' + c, f(.130, -.125, .030), f(.130, -.205, .025), 'Foot' + c)
bpy.ops.object.mode_set(mode='OBJECT')
C.modifiers.clear()
for o in bpy.data.objects: o.select_set(False)
C.select_set(True); RIG.select_set(True); bpy.context.view_layer.objects.active = RIG
bpy.ops.object.parent_set(type='ARMATURE_AUTO')
sans = [v.index for v in C.data.vertices if sum(g.weight for g in v.groups) < .5]
# la tete suit un seul os, avec fondu dans le cou
for v in C.data.vertices:
    if v.co.z > 1.795 or (v.co.z > 1.76 and v.co.y < -.06):
        for g_ in C.vertex_groups: g_.remove([v.index])
        C.vertex_groups['Head'].add([v.index], 1, 'REPLACE')
subdiv(C); contour(C, .0042)
RIGIDE = V + OR + [CAL, ME]
for o in RIGIDE:
    g_ = o.vertex_groups.new(name='Head'); g_.add(range(len(o.data.vertices)), 1, 'REPLACE')
    o.modifiers.new('Squelette', 'ARMATURE').object = RIG; o.parent = RIG
# les ourlets copient les poids de la peau la plus proche
from mathutils.kdtree import KDTree
kd = KDTree(len(C.data.vertices)); [kd.insert(v.co, v.index) for v in C.data.vertices]; kd.balance()
for o in HEM + TR:
    gs = {g.index: o.vertex_groups.new(name=g.name) for g in C.vertex_groups}
    for v in o.data.vertices:
        pr = kd.find_n(v.co, 3); tot = sum(1 / (d + 1e-5) for _, _, d in pr); acc = {}
        for _, i, d in pr:
            for g_ in C.data.vertices[i].groups: acc[g_.group] = acc.get(g_.group, 0) + g_.weight / (d + 1e-5) / tot
        for k, w in acc.items(): gs[k].add([v.index], w, 'REPLACE')
    o.modifiers.new('Squelette', 'ARMATURE').object = RIG; o.parent = RIG
subdiv(CAL)
for o, e in [(CAL, .0040), (ME, .0034)] + [(o, .0030) for o in OR]: contour(o, e)

def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
print('VERIF corps', cage_tris, 'cheveux', tris(CAL) + tris(ME), 'visage', sum(tris(o) for o in V), 'oreilles', sum(tris(o) for o in OR), 'ourlets', sum(tris(o) for o in HEM + TR),
      'total', sum(tris(o) for o in [C] + RIGIDE + HEM + TR), 'poids manquants', len(sans), 'os', len(arm.bones))

def tourne(n, axe, deg):
    """Tourne un os autour d'un axe du monde."""
    b = RIG.pose.bones[n]; bpy.context.view_layer.update()
    R_ = Matrix.Rotation(radians(deg), 4, axe); h = b.matrix.translation.copy()
    b.matrix = Matrix.Translation(h) @ R_ @ Matrix.Translation(-h) @ b.matrix; bpy.context.view_layer.update()
def repos():
    for b in RIG.pose.bones: b.matrix_basis = Matrix()
    bpy.context.view_layer.update()
def pose_calme():
    repos()
    for s, c in ((1, '.L'), (-1, '.R')):
        tourne('UpperArm' + c, 'Y', 28 * s); tourne('LowerArm' + c, 'X', -14); tourne('LowerArm' + c, 'Y', 6 * s)
        tourne('UpperLeg' + c, 'Y', -3 * s); tourne('Foot' + c, 'Y', 3 * s); tourne('UpperLeg' + c, 'Z', 8 * s)
def pose_test():
    repos(); tourne('Chest', 'Z', 18); tourne('Head', 'Z', -14)
    tourne('UpperArm.R', 'Y', 62); tourne('LowerArm.R', 'X', -70); tourne('UpperArm.L', 'X', -55); tourne('LowerArm.L', 'X', -65)
    tourne('UpperLeg.L', 'X', -62); tourne('LowerLeg.L', 'X', 72); tourne('UpperLeg.R', 'X', 24); tourne('LowerLeg.R', 'X', 20)

# ------------------------------------------------------------------ sol, lumiere, camera
def sol():
    vs, fs, mi = [], [], []
    m1 = toon('Dalle A', '#b98a5e', '#6d4a4c', None, .05, .25); m2 = toon('Dalle B', '#b08157', '#664548', None, .05, .25); j = toon('Joint', '#7c5238', '#523236', None, .02, .25)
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
si = [i for i in mx.inputs if i.enabled]; w.node_tree.links.new(lp.outputs['Is Camera Ray'], si[0]); si[1].default_value = (.05, .05, .06, 1); si[2].default_value = lin('#4d4861')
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
    M['visage'].node_tree.nodes['SOLEIL'].inputs[1].default_value = ds
CORPS = (0, 0, 1.0)
VUE = {'face': (0, 6, CORPS, 8, 110, (1000, 1500)), 'tq': (38, 8, CORPS, 8, 110, (1000, 1500)), 'profil': (90, 6, CORPS, 8, 110, (1000, 1500)),
       'dos': (200, 8, CORPS, 8, 110, (1000, 1500)), 'tete': (24, 4, (0, -.01, 1.85), 3, 170, (1200, 1200)), 'tface': (0, 2, (0, -.01, 1.85), 3, 170, (1200, 1200)),
       'jeu': (0, 50, (0, 0, .6), 14, 70, (1600, 900)), 'jeu0': (0, 50, (0, 0, .6), 14, 70, (1600, 900)), 'zoomjeu': (0, 50, (0, 0, .95), 14, 190, (1000, 1200)), 'test': (30, 10, (0, 0, 1.0), 8, 100, (1100, 1500))}
pose_calme()
if 'sans-blend' not in args: bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'corps-homme.blend'), compress=True)
for n in VUES:
    pose_test() if n == 'test' else pose_calme()
    for m_ in C.modifiers:
        if m_.type == 'SUBSURF': m_.render_levels = 0 if n == 'jeu0' else 1
    vise(*VUE[n]); sc.render.filepath = f'{OUT}/{n}.png'; bpy.ops.render.render(write_still=True)
