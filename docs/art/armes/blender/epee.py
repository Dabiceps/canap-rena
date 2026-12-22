"""Epee legere, style E (Large), version jeu. Repere de acier.js : main a l'origine, lame vers +Z (Blender), tranchant vers +X, epaisseur en Y.
blender -b --factory-startup -P epee.py   ->  ../export/epee-legere.fbx, ../export/epee-couleurs.png, epee-legere.blend
Trois materiaux : 'Acier' (texture peinte), 'Joueur' (meme texture, case blanche, teintee a la couleur du joueur dans Unity), 'Tranchant' (a allumer a la couleur de l'element)."""
import bpy, bmesh, os, math, random
import numpy as np
from mathutils import Vector

ICI = os.path.dirname(os.path.abspath(__file__)); EXP = os.path.join(os.path.dirname(ICI), 'export'); os.makedirs(EXP, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mix = lambda a, b, t: a + (b - a) * t
hx = lambda h: [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]

# ---- texture : une case par couleur, coups de pinceau en long
CASES = ['#e9eef6', '#b3bfd1', '#8592aa', '#5d6880', '#4a2f2c', '#ffffff', '#3b3f52', '#cfd6e2']   # tranchant, acier, acier sombre, dos, cuir, joueur, fer noir, acier clair
HI, ST, SD, SP, LEA, PL, DK, LT = range(8)
W, H = 32 * len(CASES), 64
rng = np.random.default_rng(7); px = np.zeros((H, W, 4), np.float32); px[..., 3] = 1
for i, c in enumerate(CASES):
    base = np.array(hx(c)); blk = np.ones((H, 32)) * 1.0
    for _ in range(26):                                        # traits de pinceau : bandes horizontales de valeur un peu differente
        y, x0, L, w = rng.integers(0, H), rng.integers(-10, 30), rng.integers(8, 28), rng.integers(1, 4)
        blk[y:y + w, max(0, x0):x0 + L] *= 1 + rng.choice([-1, 1]) * rng.uniform(.03, .07)
    px[:, 32 * i:32 * i + 32, :3] = np.clip(base[None, None, :] * blk[..., None], 0, 1)
img = bpy.data.images.new('epee-couleurs', W, H); img.pixels = px[::-1].ravel()   # ligne 0 de Blender = bas
img.filepath_raw = os.path.join(EXP, 'epee-couleurs.png'); img.file_format = 'PNG'; img.save()

def mat(nom):
    m = bpy.data.materials.new(nom); m.use_nodes = True; nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); t = nt.nodes.new('ShaderNodeTexImage'); t.image = img; t.interpolation = 'Closest'
    nt.links.new(t.outputs[0], b.inputs[0]); b.inputs['Roughness'].default_value = .6; return m
MA, MJ, MT = mat('Acier'), mat('Joueur'), mat('Tranchant')

# ---- construction : faces avec une case chacune ; l'UV etale la face dans sa case selon la position (les traits suivent la longueur)
V, F = [], []          # sommets, (indices, case, materiau)
def face(ids, case, m=0): F.append((ids, case, m))
def pt(p): V.append(Vector(p)); return len(V) - 1

# lame : profil de acier.js (eBlade), 5 points par cote de gauche (dos) a droite (tranchant)
bk, b, s, th, y0, L = .034, .034, .072, .014, .11, .98
def rang(t):
    c = .76; tip = max(0, (t - c) / (1 - c))
    q = min(1, (t - .5) / .012, (.585 - t) / .06) * bk * .42 if .5 < t < .585 else 0
    l = -bk + q; r = mix(b, s, (t / c) ** 1.5) if t < c else mix(s, -bk + .003, tip ** 1.25)
    e = min((r - l) * .42, .2 * b + .3 * (s * .42)); m = mix(l, r - e, .34)
    return [(l, th * .75), (l + (m - l) * .5, th), (m, th * .94), (r - e, th * .8), (max(r, l + .0008), 0)]
TS = [0, .14, .28, .42, .5, .512, .585, .67, .76, .82, .88, .94, 1]
R = []
for t in TS:
    z = y0 + t * L; ro = rang(t)
    R.append({k: [pt((x, k * y, z)) if y else None for x, y in ro] for k in (1, -1)})
    e = pt((ro[4][0], 0, z)); R[-1][1][4] = R[-1][-1][4] = e
CL = [SP, SD, ST, HI]
for i in range(len(TS) - 1):
    for k in (1, -1):
        for j in range(4):
            a, bb, c, d = R[i][k][j], R[i][k][j + 1], R[i + 1][k][j], R[i + 1][k][j + 1]
            face([a, bb, d, c] if k > 0 else [a, c, d, bb], CL[j])
    face([R[i][-1][0], R[i][1][0], R[i + 1][1][0], R[i + 1][-1][0]], DK)          # dos
face([R[-1][1][j] for j in range(5)] + [R[-1][-1][j] for j in (3, 2, 1, 0)], SP)  # bout

def prisme(poly, d, case, m=0, bev=0.0):
    """Polygone (x, z) extrude en epaisseur Y sur d, chanfrein bev."""
    out = []
    for sgn, dd in ((1, d / 2 - bev), (-1, d / 2 - bev)):
        out.append([pt((x, sgn * dd, z)) for x, z in poly])
    if bev:
        # contour elargi au milieu : chanfrein d'un segment
        cx, cz = sum(p[0] for p in poly) / len(poly), sum(p[1] for p in poly) / len(poly)
        n = len(poly); mid = []
        for i, (x, z) in enumerate(poly):
            a, c = Vector(poly[i - 1]) , Vector(poly[(i + 1) % n]); p = Vector((x, z))
            u = ((p - a).normalized() + (p - c).normalized()); u = u.normalized() if u.length > 1e-6 else Vector((p.x - cx, p.y - cz)).normalized()
            if u.dot(Vector((p.x - cx, p.y - cz))) < 0: u = -u
            mid.append((x + u.x * bev, z + u.y * bev))
        M1 = [pt((x, d / 2 - bev * .2, z)) for x, z in mid]; M2 = [pt((x, -d / 2 + bev * .2, z)) for x, z in mid]
        face(out[0][::-1], case, m); face(out[1], case, m)
        for i in range(n):
            j = (i + 1) % n
            face([out[0][i], out[0][j], M1[j], M1[i]], LT if m == 0 else case, m)
            face([M1[i], M1[j], M2[j], M2[i]], SD if m == 0 else case, m)
            face([M2[i], M2[j], out[1][j], out[1][i]], LT if m == 0 else case, m)
    else:
        face(out[0][::-1], case, m); face(out[1], case, m); n = len(poly)
        for i in range(n): j = (i + 1) % n; face([out[0][i], out[0][j], out[1][j], out[1][i]], case, m)

# garde : bloc d'acier avec crochet cote doigts, plaque a la couleur du joueur (eGuard, k = .9, y = .09)
k, y = .9, .09
GARDE = [(-.07, -.028), (.085, -.028), (.125, -.075), (.15, -.06), (.125, .02), (.085, .038), (-.07, .038), (-.095, .005)]
PLAQUE = [(-.062, -.02), (.078, -.02), (.106, .004), (.08, .03), (-.062, .03), (-.082, .005)]
f0 = len(F); prisme([(x * k, y + z * k) for x, z in GARDE], .062 * k, ST, 0, .011 * k)
prisme([(x * k, y + z * k) for x, z in PLAQUE], .078 * k, PL, 1)

def tube(path, rad, nseg, case, m=0, cap=True, flat=1.0):
    """Tube le long de path (liste de points), section a nseg cotes."""
    rings = []
    for i, p in enumerate(path):
        p = Vector(p); d = (Vector(path[min(i + 1, len(path) - 1)]) - Vector(path[max(i - 1, 0)])).normalized()
        a = d.cross(Vector((0, 0, 1)) if abs(d.z) < .9 else Vector((1, 0, 0))).normalized(); c = d.cross(a)
        rings.append([pt(p + a * math.cos(2 * math.pi * j / nseg) * rad + c * math.sin(2 * math.pi * j / nseg) * rad * flat) for j in range(nseg)])
    for i in range(len(rings) - 1):
        for j in range(nseg):
            jj = (j + 1) % nseg; face([rings[i][j], rings[i][jj], rings[i + 1][jj], rings[i + 1][j]], case, m)
    if cap: face(rings[0][::-1], case, m); face(rings[-1], case, m)

# poignee en cuir, deux lacets croises a la couleur du joueur, bague et anneau de pommeau
ga, gb, gr = -.1, .06, .02
tube([(0, 0, ga + (gb - ga) * i / 4) for i in range(5)], gr, 8, LEA)
Ltour = (gb - ga) / .085
for sg in (1, -1):
    tube([(math.cos(sg * t * Ltour * 2 * math.pi) * gr * 1.12, math.sin(sg * t * Ltour * 2 * math.pi) * gr * 1.12, ga + t * (gb - ga))
          for t in [i / 22 for i in range(23)]], .006, 3, PL, 1, flat=.6)
tube([(0, 0, -.1 - .0155), (0, 0, -.1 + .0155)], .027, 8, PL, 1)                                  # bague
cy = -.12 - .0315
tube([(math.cos(a) * .0315, 0, cy + math.sin(a) * .0315) for a in [2 * math.pi * i / 12 for i in range(13)]], .0105, 6, SD, 0, cap=False)   # anneau

# ---- maillage, UV par case
me = bpy.data.meshes.new('EpeeLegere'); me.from_pydata([tuple(v) for v in V], [], [f[0] for f in F]); me.update()
me.materials.append(MA); me.materials.append(MJ); me.materials.append(MT)
uv = me.uv_layers.new(name='UV')
for poly, (ids, case, m) in zip(me.polygons, F):
    poly.material_index = 2 if case == HI else m
    P = [V[i] for i in ids]; n = poly.normal
    ax = Vector((0, 0, 1)) if abs(n.z) < .8 else Vector((1, 0, 0)); bx = n.cross(ax).normalized() if n.cross(ax).length > 1e-6 else Vector((1, 0, 0))
    for li in poly.loop_indices:
        p = me.vertices[me.loops[li].vertex_index].co
        u = (p.dot(bx) * 2.5) % 1; v = (p.dot(ax) * 1.2) % 1
        uv.data[li].uv = ((case * 32 + 3 + u * 26) / W, (3 + v * 58) / H)
ob = bpy.data.objects.new('EpeeLegere', me); bpy.context.scene.collection.objects.link(ob)
bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
for p in me.polygons: p.use_smooth = False
from mathutils import Matrix
me.transform(Matrix.Translation((0, 0, .025)))   # le poing du perso va de -5 a +8 cm le long de l'os : la garde passe au-dessus du pouce
me.transform(Matrix.Rotation(math.radians(15), 4, 'X'))   # penchee de 15 deg hors du plan du coup : en course, la lame ne passe plus dans la tete (mesure, controle.py)
tri = len(me.polygons); bb = [Vector(c) for c in ob.bound_box]
print('EPEE triangles', tri, 'longueur', round(max(c.z for c in bb) - min(c.z for c in bb), 3), 'largeur', round(max(c.x for c in bb) - min(c.x for c in bb), 3),
      'pointe', round(max(c.z for c in bb), 3), 'materiaux', [m.name for m in me.materials])
# contour : meme forme, normales lissees (le contour du look C pousse le long des normales ; des faces dures l'ouvriraient aux aretes)
mc = me.copy(); mc.name = 'EpeeLegere_Contour'; mc.materials.clear(); mc.materials.append(MA)
for p in mc.polygons: p.use_smooth = True; p.material_index = 0
oc = bpy.data.objects.new('EpeeLegere_Contour', mc); bpy.context.scene.collection.objects.link(oc)
bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); oc.select_set(True); bpy.context.view_layer.objects.active = ob
bpy.ops.export_scene.fbx(filepath=os.path.join(EXP, 'epee-legere.fbx'), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                         mesh_smooth_type='FACE', path_mode='STRIP', use_tspace=False, bake_space_transform=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'epee-legere.blend'), compress=True)
if os.path.exists(os.path.join(ICI, 'epee-legere.blend1')): os.remove(os.path.join(ICI, 'epee-legere.blend1'))
