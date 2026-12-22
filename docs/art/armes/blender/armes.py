"""Les 6 autres armes du style Large (set G de src-v2/acier.js), version jeu. L'epee legere a son script : epee.py.
Repere commun, comme l'epee : la main a l'origine, l'axe du poing vers +Z (axe Y de l'os Weapon.R), l'avant (tranchant, tir) vers +X, epaisseur en Y.
blender -b --factory-startup -P armes.py [-- <dossier des apercus>]  ->  ../export/<arme>.fbx, ../export/armes-couleurs.png, armes.blend
Materiaux : 'Acier' (texture peinte), 'Joueur' (case blanche, a teinter), 'Tranchant' (a allumer a la couleur de l'element).
Chaque arme a une copie lissee '<nom>_Contour', pour le contour du look C seulement."""
import bpy, bmesh, os, sys, math
import numpy as np
from mathutils import Vector, Matrix
from mathutils.geometry import tessellate_polygon

ICI = os.path.dirname(os.path.abspath(__file__)); EXP = os.path.join(os.path.dirname(ICI), 'export'); os.makedirs(EXP, exist_ok=True)
OUT = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else None
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; PI = math.pi
mix = lambda a, b, t: a + (b - a) * t
CASES = ['#e9eef6', '#b3bfd1', '#8592aa', '#5d6880', '#4a2f2c', '#ffffff', '#3b3f52', '#cfd6e2', '#5a3a35', '#f3e6cf']
HI, ST, SD, SP, LEA, PL, DK, LT, BOIS, CREME = range(10); W, H = 512, 64

# ---- texture : une case par couleur, coups de pinceau en long
rng = np.random.default_rng(7); px = np.ones((H, W, 4), np.float32)
for i, c in enumerate(CASES):
    base = np.array([int(c[k:k + 2], 16) / 255 for k in (1, 3, 5)]); blk = np.ones((H, 32))
    for _ in range(26):
        y, x0, L, w = rng.integers(0, H), rng.integers(-10, 30), rng.integers(8, 28), rng.integers(1, 4)
        blk[y:y + w, max(0, x0):x0 + L] *= 1 + rng.choice([-1, 1]) * rng.uniform(.03, .07)
    px[:, 32 * i:32 * i + 32, :3] = np.clip(base[None, None] * blk[..., None], 0, 1)
img = bpy.data.images.new('armes-couleurs', W, H); img.pixels = px[::-1].ravel(); img.filepath_raw = os.path.join(EXP, 'armes-couleurs.png'); img.file_format = 'PNG'; img.save()
def mat(nom):
    m = bpy.data.materials.new(nom); m.use_nodes = True; nt = m.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = img; t.interpolation = 'Closest'; nt.links.new(t.outputs[0], b.inputs[0]); b.inputs['Roughness'].default_value = .6; return m
MATS = [mat('Acier'), mat('Joueur'), mat('Tranchant')]; mat_de = lambda case: 1 if case == PL else 2 if case == HI else 0

def inset(p, b):
    """Polygone rentre de b (onglet), quel que soit son sens."""
    n = len(p); a = sum(p[i][0] * p[(i + 1) % n][1] - p[(i + 1) % n][0] * p[i][1] for i in range(n)); s = 1 if a > 0 else -1; r = []
    for i in range(n):
        A, B, C = Vector(p[i - 1]), Vector(p[i]), Vector(p[(i + 1) % n]); u, v = (B - A).normalized(), (C - B).normalized()
        n1, n2 = Vector((-u.y, u.x)) * s, Vector((-v.y, v.x)) * s; m = (n1 + n2).normalized(); r.append(tuple(B + m * min(b / max(.35, m.dot(n1)), 2 * b)))
    return r
def bez(*P):
    P = [Vector(p) for p in P]
    def f(t):
        q = P[:]
        while len(q) > 1: q = [a.lerp(b, t) for a, b in zip(q, q[1:])]
        return q[0]
    return f

class Arme:
    def __init__(s): s.V, s.F = [], []
    def pt(s, p): s.V.append(Vector(p)); return len(s.V) - 1
    def face(s, ids, case): s.F.append((list(ids), case))
    def lame(s, repere, rang, ts, cols):
        """repere(t) = (point, direction de la largeur) ; rang(t) = [(largeur, demi-epaisseur)], du dos au tranchant (epaisseur 0)."""
        R = []
        for t in ts:
            o, d = repere(t); d = Vector(d); q = {k: [s.pt(Vector(o) + d * x + Vector((0, k * y, 0))) for x, y in rang(t)[:-1]] for k in (1, -1)}
            e = s.pt(Vector(o) + d * rang(t)[-1][0]); q[1].append(e); q[-1].append(e); R.append(q)
        for A, B in zip(R, R[1:]):
            for k in (1, -1):
                for j, c in enumerate(cols): s.face([A[k][j], A[k][j + 1], B[k][j + 1], B[k][j]], c)
            s.face([A[-1][0], A[1][0], B[1][0], B[-1][0]], DK)
        for q in (R[0], R[-1]): s.face(q[1] + q[-1][-2::-1], SP)
    def plaque(s, poly, d, b, case=ST, trous=()):
        """Polygone (x, z) epais de d en Y, chanfrein b ; trous possibles."""
        lt, sd = (LT, SD) if case == ST else (ST, SP) if case == SD else (case, case); out = []
        for c, sg in [(list(poly), 1)] + [(list(t), -1) for t in trous]:
            i = inset(c, b * sg) if b else c; n = len(c); h = d / 2
            r = [[s.pt((x, y, z)) for x, z in q] for q, y in ((i, h), (c, h - b), (c, b - h), (i, -h))]; out.append((i, r))
            for a, bb, cc in ((0, 1, lt), (1, 2, sd), (2, 3, lt)):
                if a != 1 and not b: continue
                for k in range(n): m = (k + 1) % n; s.face([r[a][k], r[a][m], r[bb][m], r[bb][k]], cc)
        tris = tessellate_polygon([[Vector((x, z, 0)) for x, z in i] for i, _ in out])
        for f in (0, 3):
            ids = [v for _, r in out for v in r[f]]
            for t in tris: s.face([ids[k] for k in t], case)
    def barre(s, P, w, h, case, n=8, cotes=8, t0=0, t1=1, N=(0, 1, 0)):
        """Section le long de P : largeur w dans le plan, h suivant N. cotes=4 : boite ; 8 : boite chanfreinee ; sinon tube rond."""
        f = lambda v: v if callable(v) else (lambda t: v); w, h = f(w), f(h); R = []; N = Vector(N)
        S = {4: [(1, 1), (-1, 1), (-1, -1), (1, -1)], 8: [(1, .45), (.55, 1), (-.55, 1), (-1, .45), (-1, -.45), (-.55, -1), (.55, -1), (1, -.45)]}.get(cotes) or [(math.cos(2 * PI * j / cotes), math.sin(2 * PI * j / cotes)) for j in range(cotes)]
        for i in range(n + 1):
            t = mix(t0, t1, i / n); p = Vector(P(t)); d = (Vector(P(min(1, t + .01))) - Vector(P(max(0, t - .01)))).normalized(); a = d.cross(N).normalized(); c = a.cross(d)
            R.append([s.pt(p + a * u * w(t) + c * v * h(t)) for u, v in S])
        m = len(S)
        for A, B in zip(R, R[1:]):
            for j in range(m): s.face([A[j], A[(j + 1) % m], B[(j + 1) % m], B[j]], case)
        s.face(R[0], case); s.face(R[-1], case)
    def poignee(s, a, b, r=.02, larg=.011, case=LEA):
        s.barre(lambda t: (0, 0, mix(a, b, t)), r, r, case, 2, 9)
        s.lacets(lambda t: (0, 0, mix(a, b, t)), b - a, r, larg)
    def lacets(s, P, L, r, larg):
        """Deux lacets croises : rubans plats a la couleur du joueur, le long de Z."""
        T = L / .085; n = max(8, round(T * 9))
        for sg in (1, -1):
            R = []
            for i in range(n + 1):
                t = i / n; q = sg * t * T * 2 * PI; o = Vector(P(t)); u = Vector((math.cos(q), math.sin(q), 0))
                R.append([s.pt(o + u * (r * .9) + Vector((0, 0, -larg))), s.pt(o + u * (r + .0065)), s.pt(o + u * (r * .9) + Vector((0, 0, larg)))])
            for A, B in zip(R, R[1:]):
                for j in range(3): s.face([A[j], A[(j + 1) % 3], B[(j + 1) % 3], B[j]], PL)
            s.face(R[0], PL); s.face(R[-1], PL)
    def bague(s, z, r, h, case=PL, n=9, x=0, y=0): s.barre(lambda t: (x, y, z + (t - .5) * h), r, r, case, 1, n)
    def tore(s, c, R, r, case, n=12, m=5, plan='XZ', arc=2 * PI):
        ferme = arc > 6; A = []
        for i in range(n if ferme else n + 1):
            q = arc * i / n; e = Vector((math.cos(q), 0, math.sin(q))) if plan == 'XZ' else Vector((math.cos(q), math.sin(q), 0)); up = Vector((0, 1, 0)) if plan == 'XZ' else Vector((0, 0, 1))
            A.append([s.pt(Vector(c) + e * (R + r * math.cos(2 * PI * j / m)) + up * r * math.sin(2 * PI * j / m)) for j in range(m)])
        for i in range(n):
            B, C = A[i], A[(i + 1) % len(A)]
            for j in range(m): s.face([B[j], B[(j + 1) % m], C[(j + 1) % m], C[j]], case)
    def fini(s, nom, M=Matrix.Identity(4), contour=True):
        me = bpy.data.meshes.new(nom); me.from_pydata([tuple(v) for v in s.V], [], [f[0] for f in s.F]); me.update()
        for m in MATS: me.materials.append(m)
        uv = me.uv_layers.new(name='UV')
        for p, (ids, case) in zip(me.polygons, s.F):
            p.material_index = mat_de(case); n = p.normal; ax = Vector((0, 0, 1)) if abs(n.z) < .8 else Vector((1, 0, 0)); bx = n.cross(ax).normalized() if n.length > .5 else Vector((1, 0, 0))
            q = [(s.V[i].dot(bx), s.V[i].dot(ax)) for i in ids]; u0, v0 = min(a for a, _ in q), min(b for _, b in q)
            du = 1 / max(.2, max(a for a, _ in q) - u0); dv = 1 / max(.5, max(b for _, b in q) - v0)            # jamais de couture dans une face
            for li, (a, b) in zip(p.loop_indices, q): uv.data[li].uv = ((case * 32 + 3 + (a - u0) * du * 26) / W, (3 + (b - v0) * dv * 58) / H)
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-5); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bmesh.ops.triangulate(bm, faces=bm.faces)
        bord = sum(1 for e in bm.edges if len(e.link_faces) != 2); bm.to_mesh(me); bm.free(); me.transform(M); vide = [i for i in range(3) if not any(p.material_index == i for p in me.polygons)]
        o = bpy.data.objects.new(nom, me); sc.collection.objects.link(o); objs = [o]
        if contour:
            c = me.copy(); c.name = nom + '_Contour'; c.materials.clear(); c.materials.append(MATS[0]); b2 = bmesh.new(); b2.from_mesh(c); bmesh.ops.remove_doubles(b2, verts=b2.verts, dist=1e-4); b2.to_mesh(c); b2.free()
            for p in c.polygons: p.use_smooth = True; p.material_index = 0
            oc = bpy.data.objects.new(nom + '_Contour', c); oc.hide_render = True; sc.collection.objects.link(oc); objs.append(oc)
        bb = [Vector(v.co) for v in me.vertices]; dim = [round(max(v[i] for v in bb) - min(v[i] for v in bb), 2) for i in range(3)]
        print('ARME', nom, len(me.polygons), 'triangles, x y z', dim, 'haut', round(max(v.z for v in bb), 2), 'bas', round(min(v.z for v in bb), 2), 'aretes ouvertes', bord, 'materiaux vides', vide); return objs

def profil(L, large, th, c, inv=False, crans=(), p=1.0):
    """gBlade de acier.js : dos droit, tranchant qui s'elargit, bout coupe en biais (inv : pointe cote tranchant)."""
    bk, b, s = large
    def f(t):
        u = max(0, (t - c) / (1 - c)); l = -bk
        for a, z in crans:
            if a < t < z: l += min(1, (t - a) / .012, (z - t) / ((z - a) * .7)) * bk * .42
        r = mix(b, s, (t / c) ** p) if t < c else s
        if inv: l = mix(l, s - .003, u)
        elif u: r = mix(s, -bk + .003, u ** 1.15)
        e = min((r - l) * .42, .2 * b + .126 * s); m = mix(l, r - e, .34)
        return [(l, th * .75), (l + (m - l) * .5, th), (m, th * .94), (r - e, th * .8), (max(r, l + .0008), 0)]
    return f
droit = lambda z0, L: (lambda t: ((0, 0, z0 + t * L), (1, 0, 0)))
COL = [SP, SD, ST, HI]; dep = lambda P, dz: [(x, z + dz) for x, z in P]
PENCHE = {}                                   # inclinaison dans la main (deg autour de X, puis de Y), reglee par controle_armes.py
if os.path.exists(os.path.join(ICI, 'penche.txt')): PENCHE = {l.split()[0]: tuple(map(float, l.split()[1:3])) for l in open(os.path.join(ICI, 'penche.txt'), encoding='utf-8') if l.strip() and l[0] != '#'}
def tourne(n): a, b = PENCHE.get(n, (0, 0)); return Matrix.Rotation(math.radians(b), 4, 'Y') @ Matrix.Rotation(math.radians(a), 4, 'X')
LOT = {}

# ---- epee lourde : cadre ouvert, lame en couperet, pommeau en masse
a = Arme(); a.poignee(-.27, .1, .024, .019)
a.plaque([(-.105, .09), (.125, .09), (.165, .13), (.165, .3), (.125, .345), (-.075, .345), (-.125, .295), (-.125, .11)], .082, .012, ST, [[(-.066, .15), (-.066, .265), (-.048, .283), (.088, .283), (.106, .265), (.106, .15)]])
for q in ([(.119, .14), (.153, .14), (.153, .29), (.119, .29)], [(-.113, .14), (-.079, .14), (-.079, .285), (-.113, .285)]): a.plaque(q, .098, .005, PL)
a.plaque(dep([(-.045, -.42), (.045, -.42), (.058, -.40), (.058, -.345), (.045, -.325), (-.045, -.325), (-.058, -.345), (-.058, -.40)], .05), .09, .014, SD)
a.lame(droit(.33, 1.12), profil(1.12, (.085, .1, .15), .026, .87, True, [(.1, .17), (.21, .28)]), [0, .1, .112, .121, .17, .21, .222, .231, .28, .5, .7, .87, .93, .97, 1], COL)
LOT['epee-lourde'] = a.fini('EpeeLourde', tourne('epee-lourde'))

# ---- dague : tout l'inverse de l'epee legere, courte et tres large. Lame en coin, gros anneau devant le poing, talon en coin
z = .045; a = Arme(); a.poignee(-.075, .1, .023, .018)
a.plaque(dep([(-.092, .042), (.1, .042), (.135, .066), (.122, .118), (-.088, .118), (-.112, .09)], z), .062, .01)
a.plaque(dep([(-.082, .054), (.084, .054), (.1, .106), (-.08, .106), (-.094, .09)], z), .076, .005, PL)
cer = lambda x, zz, r, n: [(x + r * math.cos(2 * PI * i / n), zz + r * math.sin(2 * PI * i / n)) for i in range(n)]
a.plaque(cer(.112, .04, .078, 14), .038, .007, ST, [cer(.112, .04, .046, 14)])
a.plaque([(-.036, -.07), (.036, -.07), (.028, -.115), (-.016, -.17), (-.036, -.115)], .048, .008, SD)
a.lame(droit(.112 + z, .43), profil(.43, (.035, .15, .185), .024, .3, False, [(.08, .26)]), [0, .08, .1, .13, .19, .26, .3, .45, .6, .75, .88, 1], COL)
LOT['dague'] = a.fini('Dague', tourne('dague'))

# ---- lance : deux crochets inegaux, manchons du joueur, talon lourd
a = Arme(); a.barre(lambda t: (0, 0, mix(-.86, .6, t)), .0175, .0175, BOIS, 4, 9)
for zz, h in ((.38, .2), (-.66, .12)): a.bague(zz, .028, h, PL, 10)
for zz in (.27, .49, -.59, -.73): a.bague(zz, .032, .022, ST, 10)
a.barre(lambda t: (0, 0, mix(-.965, -.835, t)), lambda t: mix(.047, .036, t), lambda t: mix(.047, .036, t), SD, 1, 6)
a.plaque([(-.036, .55), (.036, .55), (.088, .50), (.125, .415), (.152, .425), (.142, .53), (.095, .605), (.046, .665), (-.042, .665), (-.075, .615), (-.105, .55), (-.1, .49), (-.078, .485), (-.062, .53)], .05, .009)
a.plaque([(-.03, .575), (.034, .575), (.07, .585), (.036, .645), (-.032, .645), (-.056, .6)], .06, .004, PL)
a.lame(droit(.65, .565), profil(.565, (.04, .05, .072), .017, .3), [0, .15, .3, .4, .5, .6, .7, .8, .9, 1], COL)
LOT['lance'] = a.fini('Lance', tourne('lance'))

# ---- fleche commune (objet a part : le jeu la montre, la tire ou la cache)
def fleche(a, X0, X1, y, zz, larg=.034):
    """Le long de +X."""
    a.barre(lambda t: (mix(X0, X1 - .07, t), y, zz), .007, .007, BOIS, 1, 5)
    p = [a.pt((X1 - .08, y + dy, zz + dz)) for dy, dz in ((0, .026), (.014, 0), (0, -.026), (-.014, 0))]; b = a.pt((X1 + .03, y, zz))
    for i in range(4): a.face([p[i], p[(i + 1) % 4], b], HI)
    a.face(p, HI)
    for sg in (1, -1):
        q = [(X0 + .02, zz + sg * .004), (X0 - .005, zz + sg * larg), (X0 + .06, zz + sg * larg), (X0 + .11, zz + sg * .004)]; r = [[a.pt((x, y + e, w)) for x, w in q] for e in (.003, -.003)]
        a.face(r[0], PL); a.face(r[1], PL)
        for i in range(4): a.face([r[0][i], r[0][(i + 1) % 4], r[1][(i + 1) % 4], r[1][i]], PL)

# ---- arc : branches le long de Z, tir vers +X ; corde et fleche a part. Branches en lames d'acier larges, bouts en crochet
def arc():
    a = Arme(); c = Arme(); bouts = []
    for S in (1, -1):
        P = bez(*[(y, 0, S * x) for x, y in ((.06, .01), (.3, .13), (.52, .07), (.66, -.1), (.74, -.3))]); g = lambda t: math.sin(PI * min(1, max(0, (t - .1) / .9))) ** .8
        a.barre(P, lambda t: .038 + .05 * g(t), lambda t: mix(.05, .042, t), LT, 12, 8, .14, 1)
        a.barre(P, .036, .036, BOIS, 2, 8, 0, .16)
        for t0, t1, k, cc in ((.14, .24, .05, DK), (.36, .66, 0, PL), (.8, .87, 0, DK)): a.barre(P, (lambda t, k=k: k or .046 + .05 * g(t)), .058, cc, 4 if cc == PL else 1, 8, t0, t1)
        a.plaque([(x, S * zz) for x, zz in ((-.215, .69), (-.17, .60), (-.07, .655), (-.105, .74), (-.2, .82), (-.30, .845), (-.255, .76))], .088, .012, ST)
        bouts.append(P(.955))
    a.barre(bez((.012, 0, -.1), (.03, 0, 0), (.012, 0, .1)), .036, .032, LEA, 4, 8)
    for zz in (-.088, .1): a.bague(zz, .043, .022, PL, 10, x=.018)
    c.barre(lambda t: bouts[1].lerp(bouts[0], t), .008, .008, CREME, 2, 4)
    f = Arme(); fleche(f, -.2, .72, .03, .0); return a, c, f
a, c, f = arc(); M = tourne('arc') @ Matrix.Scale(.85, 4); LOT['arc'] = a.fini('Arc', M) + c.fini('Arc_Corde', M, False) + f.fini('Arc_Fleche', M)          # 1,25 m : plus grand, il traverse les jambes

# ---- arbalete : tenue par la poignee-pistolet (le long de Z), fut vers +X, arc a plat suivant Y
a = Arme(); zf = .135
crosse = bez((-.17, 0, zf - .012), (.0, 0, zf), (.3, 0, zf), (.74, 0, zf)); a.barre(crosse, lambda t: .026 + .008 * (1 - t) ** 2.2, lambda t: mix(.034, .024, min(1, t * 2)), BOIS, 9, 8)
a.barre(lambda t: (mix(.04, .72, t), 0, zf + .03), .009, .013, SD, 1, 4)
a.plaque([(.0, zf - .042), (.095, zf - .042), (.1, zf + .048), (.012, zf + .052)], .066, .008)
a.poignee(-.085, zf - .02, .021, .016)
a.barre(bez((.075, 0, zf - .035), (.1, 0, zf - .1), (.03, 0, zf - .095)), .006, .007, SD, 4, 4)
for k in (.03, .1, .17): p = Vector(crosse(k)); a.barre(lambda t, p=p: p + Vector((.02 * (t - .5), 0, 0)), .04, .041, PL, 1, 8)
a.plaque([(.565, zf - .046), (.675, zf - .046), (.675, zf + .044), (.565, zf + .044)], .11, .01, PL)
c = Arme(); bouts = []
for S in (1, -1):
    P = bez(*[(.12 + y, S * x, zf) for x, y in ((.04, .5), (.2, .53), (.36, .46), (.44, .32))]); a.barre(P, lambda t: mix(.04, .026, t), lambda t: mix(.03, .018, t), SD, 7, 8, N=(0, 0, 1))
    for t0, t1, w0, h0 in ((.3, .42, .042, .032), (.88, 1, .036, .027)): a.barre(P, w0, h0, ST, 1, 8, t0, t1, N=(0, 0, 1))
    bouts.append(Vector(P(.95)))
m = Vector((.1, 0, zf + .045))                    # corde tendue jusqu'a la noix
for b in bouts: c.barre(lambda t, b=b: b.lerp(m, t), .0045, .0045, CREME, 1, 4, N=(0, 0, 1))
M = tourne('arbalete'); LOT['arbalete'] = a.fini('Arbalete', M) + c.fini('Arbalete_Corde', M, False)
for i, (y, x0, x1) in enumerate(((0, .12, .88), (-.046, .16, .8), (.046, .16, .8))): f = Arme(); fleche(f, x0, x1, y, zf + .056, .03); LOT['arbalete'] += f.fini(f'Arbalete_Carreau{i}', M)     # un objet par carreau : le chargeur se lit

# ---- disque : 1 m de large, poignee droite, tranchant dehors
R, al = .445, .46; cx, Y = R * math.cos(al), R * math.sin(al); dz = .015; a = Arme()
def rep(t): q = -PI + al + t * 2 * (PI - al); return (cx + R * math.cos(q), 0, dz + R * math.sin(q)), (math.cos(q), 0, math.sin(q))
def rg(t):
    k = math.sin(t * PI); w = mix(.036, .082, k * k); l = -w
    for zz in (.27, .73):
        if abs(t - zz) < .022: l += w * .5 * min(1, (.022 - abs(t - zz)) / .007)
    r = .043 + .012 * k; return [(l, .013), (l + (r - .036 - l) * .32, .02), (r - .036, .017), (r, 0)]
ts = sorted(set([i / 36 for i in range(37)] + [zz + e for zz in (.27, .73) for e in (-.022, -.015, .015, .022)])); ts = [t for i, t in enumerate(ts) if i == 0 or t - ts[i - 1] > .003]
a.lame(rep, rg, ts, [SD, ST, HI])
for S in (1, -1):
    B = lambda P: [(x, dz + S * (zz + Y)) for x, zz in P]
    a.plaque(B([(-.05, -.035), (.04, -.035), (.062, 0), (.05, .05), (-.02, .062), (-.058, .02)]), .066, .011, SD); a.plaque(B([(-.036, -.02), (.03, -.02), (.044, .002), (.036, .036), (-.014, .044), (-.04, .014)]), .078, .005, PL)
a.poignee(dz - Y + .01, dz + Y - .01, .021, .017)
LOT['disque'] = a.fini('Disque', tourne('disque'))

# ---- export
for nom, objs in LOT.items():
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=os.path.join(EXP, nom + '.fbx'), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', path_mode='STRIP', use_tspace=False, bake_space_transform=True)
bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'armes.blend'), compress=True)

# ---- apercu : chaque arme de face et de trois-quarts, couleurs des planches
if OUT:
    os.makedirs(OUT, exist_ok=True); PC = [(.044, .212, .745), (.887, .485, .013), (.028, .462, .258), (.687, .051, .042), (.044, .212, .745), (.887, .485, .013)]
    sc.render.engine = next(e for e in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT') if e in str(bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items.keys()) or e == 'BLENDER_EEVEE')
    sc.view_settings.view_transform = 'Standard'; w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.5, .5, .62, 1); bg.inputs[1].default_value = .75
    sc.render.film_transparent = True; so = bpy.data.objects.new('S', bpy.data.lights.new('S', 'SUN')); so.data.energy = 2.6; so.rotation_euler = (math.radians(55), 0, math.radians(-35)); sc.collection.objects.link(so)
    cam = bpy.data.objects.new('C', bpy.data.cameras.new('C')); cam.data.type = 'ORTHO'; sc.collection.objects.link(cam); sc.camera = cam; tout = [o for l in LOT.values() for o in l]
    for (nom, objs), pc in zip(LOT.items(), PC):
        for o in tout: o.hide_render = o not in objs or o.name.endswith('_Contour')
        nt = MATS[1].node_tree; bs = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
        for l in list(bs.inputs[0].links): nt.links.remove(l)
        bs.inputs[0].default_value = (*pc, 1); bb = [v.co for o in objs for v in o.data.vertices]; c = Vector([(max(v[i] for v in bb) + min(v[i] for v in bb)) / 2 for i in range(3)])
        cam.data.ortho_scale = max(max(v[i] for v in bb) - min(v[i] for v in bb) for i in range(3)) * 1.12; sc.render.resolution_x = sc.render.resolution_y = 620
        for vue, d in (('face', (.12, -1, .08)), ('tq', (.75, -.8, .45))):
            d = Vector(d).normalized(); cam.location = c + d * 5; cam.rotation_euler = d.to_track_quat('Z', 'Y').to_euler(); sc.render.filepath = os.path.join(OUT, f'{nom}-{vue}.png'); bpy.ops.render.render(write_still=True)
