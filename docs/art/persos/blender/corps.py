"""Corps commun homme, une seule surface continue faite par boucles (moitie gauche + miroir).
Regard vers -Y, hauteur Z, metres. Chaque boucle de membre a 20 points, le torse et la tete 28."""
import bpy, bmesh, math
from mathutils import Vector, noise
from math import sin, cos, pi, radians, exp

SKIN, SUIT, PANEL, BOOT, FACE, SOLE, JAW, STRAP = range(8)

def spow(v, e): return math.copysign(abs(v) ** e, v)
def g(x, s): return exp(-(x / s) ** 2)

def table(rows, t):
    """Interpolation lisse (Catmull-Rom) d'un tableau [(t, a, b, ...)]."""
    n = len(rows)
    if t <= rows[0][0]: return rows[0][1:]
    if t >= rows[-1][0]: return rows[-1][1:]
    i = next(k for k in range(n - 1) if rows[k + 1][0] >= t)
    p1, p2 = rows[i], rows[i + 1]
    p0, p3 = rows[max(i - 1, 0)], rows[min(i + 2, n - 1)]
    h = p2[0] - p1[0]; u = (t - p1[0]) / h
    out = []
    for c in range(1, len(p1)):
        m1 = (p2[c] - p0[c]) / (p2[0] - p0[0]) * h
        m2 = (p3[c] - p1[c]) / (p3[0] - p1[0]) * h
        out.append((2*u**3-3*u*u+1)*p1[c] + (u**3-2*u*u+u)*m1 + (-2*u**3+3*u*u)*p2[c] + (u**3-u*u)*m2)
    return out

# z, demi-largeur, avant, arriere, centre y, carrure (2 = rond, 3 = carre)
TORSE = [
    (0.955, .152, .086, .108, .004, 2.3),
    (1.000, .160, .094, .120, .004, 2.4),
    (1.050, .161, .098, .118, .000, 2.5),
    (1.100, .155, .097, .101, -.002, 2.6),
    (1.160, .143, .093, .082, -.004, 2.6),
    (1.215, .139, .091, .073, -.004, 2.5),
    (1.270, .147, .098, .078, -.002, 2.5),
    (1.330, .168, .111, .093, .000, 2.6),
    (1.390, .190, .123, .108, .002, 2.7),
    (1.450, .206, .124, .118, .004, 2.8),
    (1.520, .213, .127, .122, .006, 2.8),
    (1.590, .208, .115, .114, .008, 2.7),
    (1.640, .190, .084, .098, .012, 2.5),
]
TZ = [.955, .990, 1.030, 1.070, 1.115, 1.160, 1.205, 1.250, 1.295, 1.340, 1.385, 1.430,
      1.468, 1.504, 1.540, 1.576, 1.608, 1.636]
HOLE0 = 11          # premiere rangee du trou de l'epaule (6 faces de haut)
COLS = 15           # colonnes 0 (devant) a 14 (dos)

# tete : angles des colonnes, resserres devant pour le visage
HA = [0, 7.5, 16, 25.5, 36, 48, 61, 75, 90, 105, 120, 135, 150, 165, 180]
HC = Vector((0, -.024, 1.862))
GT = 1.09

def plans_tete():
    """La tete est taillee par des plans (normale, distance au centre), puis adoucie."""
    P = []
    def p(nx, ny, nz, d):
        v = Vector((nx, ny, nz)).normalized(); P.append((v, d))
        if abs(nx) > 1e-6: P.append((Vector((-v.x, v.y, v.z)), d))
    p(0, -1, .02, .104)        # face
    p(0, -1, .62, .123)        # front
    p(0, -.25, 1, .128)        # dessus avant
    p(0, .45, 1, .134)         # dessus arriere
    p(0, 1, .12, .124)         # arriere du crane
    p(0, 1, -.75, .100)        # nuque
    p(0, .42, -1, .1060)       # la machoire remonte vers l'oreille
    p(1, .15, -.95, .1110)     # angle de la machoire
    p(1, 0, .06, .0835)        # cotes
    p(1, -.95, .10, .0965)     # pommette et tempe
    p(1, -.42, -.50, .0905)    # machoire
    p(.70, -1, -.62, .1130)    # joue basse
    p(.42, -1, -.80, .1290)   # cote du menton
    p(0, -.22, -1, .1365)      # dessous du menton
    p(1, -.1, .9, .111)        # haut du crane cote
    p(1, .9, .2, .099)         # arriere cote
    return P
PLANS = plans_tete()

def rayon_tete(d):
    k = 26.0
    s = 0
    for n, dist in PLANS:
        c = n.dot(d)
        if c > 0: s += (c / dist) ** k
    r = s ** (-1 / k)
    return r

def tete(ang, phi):
    d = Vector((sin(ang) * cos(phi), -cos(ang) * cos(phi), sin(phi)))
    p = d * rayon_tete(d)
    x, z = p.x, p.z
    if p.y < 0:
        f = -p.y / .10
        dy = 0
        # nez : arete droite, bout net
        if -.036 < z < .030:
            t = (.030 - z) / .062
            w = .0075 + .0065 * t
            dy -= (.004 + .0185 * max(t, 0) ** 1.15) * max(0, 1 - (abs(x) / (w * 2.0)) ** 1.6)
        # arcade : creux des yeux sous une ligne de sourcils
        dy += .0100 * g(abs(x) - .034, .021) * g(z - .006, .016)
        dy -= .0045 * g(z - .031, .010) * g(abs(x) - .026, .030)
        # pommettes, creux des joues
        dy -= .003 * g(abs(x) - .050, .016) * g(z + .022, .014)
        dy += .003 * g(abs(x) - .046, .015) * g(z + .058, .016)
        # bouche et menton
        dy -= .0042 * g(x, .022) * g(z + .062, .009)
        dy += .0040 * g(x, .022) * g(z + .079, .006)
        dy -= .0070 * g(x, .022) * g(z + .100, .014)
        p.y += dy * min(1, f)
    return HC + p * GT

class Corps:
    def __init__(s):
        s.bm = bmesh.new(); s.mats = {}
    def v(s, p): return s.bm.verts.new(p)
    def f(s, vs, m):
        u = []
        for q in vs:
            if q not in u: u.append(q)
        if len(u) < 3: return
        face = s.bm.faces.new(u); face.material_index = m; face.smooth = True
        return face
    def pont(s, a, b, m, ferme=True):
        n = len(a)
        for k in range(n if ferme else n - 1):
            s.f([a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]], m)

def relief_torse(a, z, p):
    """Muscles en grands plans, pas en boules."""
    x = p.x; dev = p.y < 0
    d = 0
    if dev:
        # pectoraux : plan qui coupe net en bas
        bas = 1.437 + .020 * (x / .12)
        h = max(0, min(1, (z - bas + .014) / .022)) * max(0, min(1, (1.600 - z) / .085))
        d += .013 * h * (1 / (1 + (max(0, abs(x - .085) - .045) / .045) ** 4))
        d -= .009 * g(x, .014) * g(z - 1.50, .07)
        d -= .008 * g(x, .016) * g(z - 1.27, .10)
        d += .006 * g(x - .050, .030) * g(z - 1.26, .085)
        d -= .009 * g(x - .115, .030) * g(z - 1.375, .035)
    else:
        d -= .018 * g(x, .022) * g(z - 1.32, .20)
        d += .014 * g(x - .100, .045) * g(z - 1.53, .065)
        d += .010 * g(x - .145, .050) * g(z - 1.43, .060)
        d += .012 * g(x - .085, .050) * g(z - .99, .045)
        d -= .008 * g(x, .020) * g(z - .99, .05)
    return d

def construire():
    c = Corps()
    # ---- torse
    R = []
    for i, z in enumerate(TZ):
        w, av, ar, cy, n = table(TORSE, z)
        ring = []
        for j in range(COLS):
            a = j * pi / 14
            x = w * spow(sin(a), 2 / n); ca = cos(a)
            y = cy - (av if ca > 0 else ar) * spow(ca, 2 / n)
            if j in (0, 14): x = 0
            p = Vector((x, y, z))
            if i < 4: p.z += (1 - i / 4) * (.040 * sin(a) - .010)         # pli de l'aine
            if i >= HOLE0 + 3:                                             # clavicules plus basses devant
                p.z -= (i - HOLE0 - 2) / 4 * .030 * max(0, ca)
            nrm = Vector((x / w, (y - cy) / av, 0)); nrm.normalize()
            p += nrm * relief_torse(a, z, p)
            if j in (0, 14): p.x = 0
            ring.append(c.v(p))
        R.append(ring)
    top = HOLE0 + 6
    for i in range(len(R) - 1):
        for j in range(COLS - 1):
            if HOLE0 <= i < top and 5 <= j < 9: continue
            m = PANEL if (i < HOLE0 and 5 <= j < 9) else SUIT
            c.f([R[i][j], R[i][j + 1], R[i + 1][j + 1], R[i + 1][j]], m)
    # ---- trapezes et cou
    cou = [  # z cote, demi-largeur, avant, arriere, centre y, descente devant
        (1.672, .146, .064, .080, .014, .034, 2.3),
        (1.696, .100, .056, .069, .012, .030, 2.1),
        (1.716, .069, .055, .065, .008, .020, 2.0),
        (1.738, .055, .048, .061, .001, .008, 2.0),
        (1.762, .050, .044, .061, -.004, .000, 2.0)]
    prev = R[-1]
    for q, (z, w, av, ar, cy, desc, n) in enumerate(cou):
        ring = []
        for j in range(COLS):
            a = j * pi / 14; ca = cos(a)
            x = 0 if j in (0, 14) else w * spow(sin(a), 2 / n)
            y = cy - (av if ca > 0 else ar) * spow(ca, 2 / n)
            zz = z - desc * max(0, ca) + .012 * max(0, -ca)
            # muscles du cou vers le sternum
            y -= .005 * g(x - (.020 + .012 * q / 2), .014) if ca > 0 else 0
            ring.append(c.v((x, y, zz)))
        c.pont(prev, ring, SUIT if q < 3 else (SKIN if q == 3 else JAW), False)
        prev = ring
    # ---- tete
    phis = [-62, -55, -48.5, -42.5, -37, -31.5, -26, -20.5, -15, -9, -3, 3, 9, 16, 24, 33, 44, 57, 72]
    for q, ph in enumerate(phis):
        ring = []
        for j in range(COLS):
            an = radians(HA[j])
            # sous la machoire, les rangees remontent vers la nuque
            back = (1 - cos(an)) / 2
            lo = max(0, (-ph - 20) / 42)
            phi = radians(ph + lo * (30 * back))
            p = tete(an, phi)
            if q == 0:                                       # raccord au cou
                p = p.lerp(Vector(prev[j].co) + Vector((0, 0, .012)), .55)
            if j in (0, 14): p.x = 0
            ring.append(c.v(p))
        c.pont(prev, ring, FACE if q > 2 else JAW, False); prev = ring
    som = c.v(tete(0, pi / 2)); som.co.x = 0
    for j in range(COLS - 1): c.f([prev[j], prev[j + 1], som], FACE)

    # ---- jambe : moitie de la boucle du bassin + bande d'entrejambe
    yb = [R[0][14].co.y, R[0][0].co.y]
    bande = []
    for k in range(1, 6):
        t = k / 6
        y = yb[0] + (yb[1] - yb[0]) * t
        bande.append(c.v((0, y, .945 - .030 * sin(pi * t) ** .7)))
    hole = list(R[0]) + bande
    # z, centre x, centre y, dehors, dedans, avant, arriere, carrure, pente
    J = [
        (.900, .090, .006, .085, .082, .092, .104, 2.3),
        (.840, .096, .002, .087, .076, .096, .096, 2.3),
        (.760, .102, -.002, .084, .068, .094, .083, 2.4),
        (.680, .107, -.005, .075, .061, .083, .072, 2.4),
        (.610, .111, -.006, .061, .055, .069, .062, 2.5),
        (.560, .113, -.008, .056, .053, .064, .054, 2.7),
        (.515, .115, -.006, .053, .050, .060, .053, 2.7),
        (.460, .118, .000, .058, .052, .054, .070, 2.5),
        (.390, .121, .006, .062, .055, .052, .080, 2.4),
        (.310, .123, .010, .055, .049, .049, .068, 2.4),
        (.230, .124, .014, .043, .040, .044, .052, 2.4),
        (.165, .125, .016, .039, .037, .044, .044, 2.3)]
    Jr = [(-r[0],) + r[1:] for r in J]
    prev = hole
    zs = [.900, .850, .795, .740, .690, .645, .605, .573, .545, .517, .488, .450, .405, .355, .300, .245, .195, .160]
    for q, z in enumerate(zs):
        cx, cy, ro, ri, av, ar, n = table(Jr, -z)
        ring = []
        for k in range(20):
            a = radians(270 + (k - 17) * 18)
            x = spow(sin(a), 2 / n); y = -spow(cos(a), 2 / n)
            x *= ro if x > 0 else ri; y *= av if y < 0 else ar
            p = Vector((cx + x, cy + y, z))
            dev = cos(a)
            if dev > 0:                                     # rotule et arete du tibia
                p.y -= .008 * g(z - .545, .022) * g(x, .026)
                p.y -= .007 * g(x + .006, .012) * max(0, min(1, (.46 - z) / .06)) * max(0, min(1, (z - .18) / .06))
                p.x += .006 * g(z - .70, .08) * (1 if x > 0 else 0)
            # bas incline : la premiere boucle suit l'aine
            if q < 3: p.z += (3 - q) / 3 * .045 * x / .09
            ring.append(c.v(p))
        n0 = len(c.bm.faces); c.pont(prev, ring, BOOT if z < .19 else SUIT)
        if z >= .19:                                        # la bande de cote descend jusqu'a la cheville
            c.bm.faces.ensure_lookup_table()
            for k in range(5, 9): c.bm.faces[n0 + k].material_index = PANEL
        prev = ring
    # ---- pied : les boucles tournent du vertical vers l'avant
    P = [  # centre y, centre z, inclinaison, demi-largeur, dessus/avant, dessous/arriere
        (.014, .128, 8, .041, .046, .048),
        (.004, .094, 28, .043, .058, .070),
        (-.018, .070, 54, .047, .062, .076),
        (-.056, .056, 76, .053, .053, .060),
        (-.096, .046, 87, .060, .043, .048),
        (-.134, .040, 91, .063, .038, .042),
        (-.168, .036, 93, .060, .034, .038),
        (-.196, .032, 95, .049, .029, .034),
        (-.212, .028, 97, .032, .018, .024)]
    for q, (cy, cz, inc, w, up, dn) in enumerate(P):
        t = radians(inc)
        U = Vector((0, -cos(t), sin(t)))
        ring = []
        for k in range(20):
            a = radians(270 + (k - 17) * 18)
            s_, c_ = spow(sin(a), .85), spow(cos(a), .85)
            p = Vector((.125 + w * s_ * (1 if s_ > 0 else .92), cy, cz)) + U * (c_ * (up if c_ > 0 else dn))
            av = max(0, (-cy - .02) / .17)
            p.x += .012 * av - .010 * av * av * (1 if s_ > 0 else -.2)   # pied legerement ouvert
            p.z = max(p.z, .0 if q < 6 else .004 * (q - 5))
            ring.append(c.v(p))
        c.pont(prev, ring, STRAP if q == 3 else BOOT); prev = ring
    m = sum((v.co for v in prev), Vector()) / 20
    e = c.v(m + Vector((0, -.004, 0)))
    for k in range(20): c.f([prev[k], prev[(k + 1) % 20], e], BOOT)

    # ---- bras
    b, t = HOLE0, top
    trou = [R[t][7], R[t][6], R[t][5]] + [R[i][5] for i in range(t - 1, b, -1)] + \
           [R[b][j] for j in range(5, 10)] + [R[i][9] for i in range(b + 1, t)] + [R[t][9], R[t][8]]
    ep = Vector((.203, .010, 1.592))
    A = radians(42)                                  # angle du bras avec la verticale
    haut = Vector((sin(A), 0, -cos(A)))
    av_ = Vector((sin(radians(37)) , -.20, -cos(radians(37)))).normalized()
    L1, L2 = .300, .268
    coude = ep + haut * L1; poignet = coude + av_ * L2
    # s, dehors, dedans, devant, derriere, carrure
    B = [
        (.030, .080, .080, .074, .078, 2.3),
        (.075, .078, .066, .072, .073, 2.3),
        (.120, .070, .056, .066, .065, 2.3),
        (.165, .057, .051, .060, .057, 2.3),
        (.215, .050, .049, .060, .053, 2.3),
        (.262, .045, .044, .050, .048, 2.4),
        (.300, .044, .042, .046, .049, 2.6),
        (.345, .051, .044, .055, .050, 2.5),
        (.395, .050, .043, .056, .047, 2.5),
        (.450, .041, .038, .048, .041, 2.5),
        (.505, .031, .030, .039, .035, 2.6),
        (.545, .026, .025, .035, .033, 2.7),
        (.568, .0245, .024, .036, .034, 2.8)]
    ss = [.030, .064, .098, .130, .162, .195, .226, .254, .278, .300, .322, .350, .385, .425, .465, .503, .538, .568]
    prev = trou
    for q, s_ in enumerate(ss):
        o, i_, f_, k_, n = table(B, s_)
        w = max(0, min(1, (s_ - .24) / .12)); w = w * w * (3 - 2 * w)
        ax = haut.lerp(av_, w).normalized()
        if q < 4: ax = Vector((1, 0, -.12)).normalized().lerp(ax, (q + .9) / 4.9).normalized()
        cen = ep + haut * s_ if s_ < L1 else coude + av_ * (s_ - L1)
        cen += Vector((0, .006, 0)) * g(s_ - .30, .05)
        F = Vector((0, -1, 0)); F = (F - ax * F.dot(ax)).normalized()
        T = F.cross(ax).normalized()
        if T.z < 0: T = -T
        ring = []
        for k in range(20):
            a = radians(k * 18)
            u, v_ = spow(cos(a), 2 / n), spow(sin(a), 2 / n)
            ring.append(c.v(cen + T * u * (o if u > 0 else i_) + F * v_ * (f_ if v_ > 0 else k_)))
        c.pont(prev, ring, SUIT if s_ < .17 else SKIN); prev = ring
    main(c, prev, poignet, av_)

    bm = c.bm
    for v in [v for v in bm.verts if not v.link_faces]: bm.verts.remove(v)
    for f in bm.faces:                                  # semelle
        if f.material_index in (BOOT, STRAP) and max(v.co.z for v in f.verts) < .030: f.material_index = SOLE
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

MAIN = 1.12
def main(c, prev, o, ax):
    """Main a cinq doigts, soudee au poignet. Boucle : dessus 0-4/16-19, devant 5, paume 6-14, derriere 15."""
    ax = (ax + Vector((-.04, -.02, -.10))).normalized()
    F = Vector((0, -1, 0)); F = (F - ax * F.dot(ax)).normalized()
    T = F.cross(ax).normalized()
    if T.z < 0: T = -T
    idx = [(-4 + i) % 20 for i in range(9)]            # dessus, de l'auriculaire a l'index
    K = MAIN; rangs = [(.020, .038, .034, .0215, .019), (.044, .045, .038, .020, .021), (.068, .047, .042, .0185, .020), (.092, .0475, .044, .0165, .0165)]
    rangs = [(s_ * K if q else s_, a_ * (1 + (K - 1) * (q + 1) / 4), b2 * (1 + (K - 1) * (q + 1) / 4), c2 * (1 + (K - 1) * (q + 1) / 4), d2 * (1 + (K - 1) * (q + 1) / 4)) for q, (s_, a_, b2, c2, d2) in enumerate(rangs)]
    R = [prev]
    for s, fw, bk, up, dn in rangs:
        ring = [None] * 20
        for i in range(9):
            t = i / 8 * 2 - 1
            lat = t * (fw if t > 0 else bk)
            arc = 1 - .30 * t * t
            av = -.010 * (1 - t) * .5 * s / .09           # l'auriculaire commence plus bas
            base = o + ax * (s + av) + F * lat
            ring[idx[i]] = c.v(base + T * up * arc)
            ring[(14 - i) % 20] = c.v(base - T * dn * arc)
        ring[5] = c.v(o + ax * s + F * (fw + .006)); ring[15] = c.v(o + ax * (s - .010 * s / .09) - F * (bk + .006))
        R.append(ring)
    for q in range(4):
        a, b_ = R[q], R[q + 1]
        for k in range(20):
            if q in (1, 2) and k in (4, 5): continue       # emplacement du pouce
            c.f([a[k], a[(k + 1) % 20], b_[(k + 1) % 20], b_[k]], SKIN)
    # doigts
    last = R[-1]
    top = [last[idx[i]] for i in range(9)]; bot = [last[(14 - i) % 20] for i in range(9)]
    mid = [last[15]] + [c.v((top[2 * i].co + bot[2 * i].co) / 2 - ax * .002) for i in (1, 2, 3)] + [last[5]]
    lon = [K * v for v in (.060, .076, .082, .074)]; ray = [K * v for v in (.0106, .0121, .0125, .0123)]
    for i in range(4):
        base = [top[2*i], top[2*i+1], top[2*i+2], mid[i+1], bot[2*i+2], bot[2*i+1], bot[2*i], mid[i]]
        cen = sum((v.co for v in base), Vector()) / 8
        ec = (i - 1.6) * .045
        d0 = (ax + F * ec).normalized()
        pos, ang, r = cen.copy(), radians(10 + (3 - i) * 3), ray[i]
        prevr = base; L = lon[i]
        seg = [(.16, 4, 1.0), (.22, 12, .98), (.10, 14, 1.04), (.18, 10, .93), (.09, 10, .95), (.15, 6, .84), (.08, 3, .62)]
        for fr, da, k_ in seg:
            ang += radians(da)
            d = (d0 * cos(ang) - T * sin(ang)).normalized(); up = F.cross(d).normalized()
            if up.dot(T) < 0: up = -up
            pos = pos + d * L * fr
            rr = r * k_
            co = [(-.78, .80), (0, 1), (.78, .80), (1, 0), (.78, -.80), (0, -.95), (-.78, -.80), (-1, 0)]
            ring = [c.v(pos + F * x * rr + up * y * rr) for x, y in co]
            c.pont(prevr, ring, SKIN); prevr = ring
        e = c.v(pos + d * r * .30)
        for k in range(8): c.f([prevr[k], prevr[(k + 1) % 8], e], SKIN)
    # pouce
    a, m, b_ = R[1], R[2], R[3]
    base = [a[4], a[5], a[6], m[6], b_[6], b_[5], b_[4], m[4]]
    cen = sum((v.co for v in base), Vector()) / 8
    d0 = (F * .80 + ax * .72 - T * .42).normalized()
    d1 = (F * .22 + ax * .95 - T * .42).normalized()
    side = ax; prevr = base; pos = cen.copy(); L = .078 * K
    for fr, w, rr in [(a1, b1, c1 * K) for a1, b1, c1 in [(.16, 0, .0175), (.22, .25, .0155), (.18, .55, .0135), (.16, .8, .0132), (.17, 1, .0118), (.09, 1, .0082)]]:
        d = d0.lerp(d1, w).normalized(); pos = pos + d * L * fr
        X = (-ax + d * d.dot(ax)).normalized(); Y = d.cross(X).normalized()
        if Y.dot(T) < 0: Y = -Y
        # ordre de base : T+,ax- ; F,ax- ; T-,ax- ; T- ; T-,ax+ ; F,ax+ ; T+,ax+ ; T+
        co = [(.75, .8), (1, 0), (.75, -.8), (0, -1), (-.75, -.8), (-1, 0), (-.75, .8), (0, 1)]
        ring = [c.v(pos + X * x * rr + Y * y * rr * .88) for x, y in co]
        c.pont(prevr, ring, SKIN); prevr = ring
    e = c.v(pos + d * .004)
    for k in range(8): c.f([prevr[k], prevr[(k + 1) % 8], e], SKIN)

def relacher(bm, zone, n, fac):
    for _ in range(n):
        new = {}
        for v in bm.verts:
            w = zone(v.co)
            if w <= 0: continue
            nb = [e.other_vert(v).co for e in v.link_edges]
            m = sum(nb, Vector()) / len(nb)
            # au bord du miroir, on compte aussi les voisins de l'autre cote
            if abs(v.co.x) < 1e-5: m.x = 0
            new[v] = v.co.lerp(m, fac * w)
        for v, p in new.items(): v.co = p

def objet():
    bm = construire()
    ep = Vector((.205, .006, 1.575)); ha = Vector((.06, .0, .935))
    relacher(bm, lambda p: max(0, 1 - ((p - ep).length / .125) ** 2), 8, .5)
    relacher(bm, lambda p: max(0, 1 - ((p - ha).length / .14) ** 2), 6, .5)
    relacher(bm, lambda p: max(0, 1 - abs(p.z - 1.755) / .035) if p.x < .1 else 0, 4, .4)
    relacher(bm, lambda p: max(0, 1 - abs(p.z - 1.66) / .05) if p.x < .16 else 0, 3, .4)
    geo = bm.verts[:] + bm.edges[:] + bm.faces[:]
    r = bmesh.ops.duplicate(bm, geom=geo)
    nv = [x for x in r['geom'] if isinstance(x, bmesh.types.BMVert)]
    nf = [x for x in r['geom'] if isinstance(x, bmesh.types.BMFace)]
    for v in nv: v.co.x *= -1
    bmesh.ops.reverse_faces(bm, faces=nf)
    bmesh.ops.remove_doubles(bm, verts=[v for v in bm.verts if abs(v.co.x) < 1e-4], dist=1e-4)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new('Corps'); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new('Corps', me)
    bpy.context.scene.collection.objects.link(ob)
    return ob
