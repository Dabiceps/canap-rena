"""Socle des animations de melee v6 : squelette calcule en Python (sans depsgraph, donc rapide), pistes de poses, garde, course, coup, export FBX.
Utilise par melee_dague.py, melee_lourde.py, melee_lance.py, melee_legere.py :
blender -b --factory-startup heros-jeu.blend -P v6/melee_<arme>.py -- [garde] [course] [coup]        (rien = les trois)

Repere : devant = -Y, main droite = -X, metres. Lacet positif = l'epaule droite avance. Penche positif = vers l'avant. Cote positif = vers la droite (-X).
Une pose est un dictionnaire de canaux :
  b (x, y, z)            bassin, ecart a la pose de repos
  bas, bu, te            bassin, buste, tete : (lacet, penche, cote) dans le monde ; la colonne et le cou se partagent l'ecart
  ep                     epaules : (droite en avant, droite en haut, gauche en avant, gauche en haut)
  pg, pd                 pieds : (x, y, hauteur) de l'avant du pied, lacet, talon leve (degres)
  a, axe, avant          arme : point tenu par la main droite, direction de la lame ou de la hampe, direction du tranchant
  cd, cg                 ou partent les coudes
  g, s                   main gauche sur l'arme (0 a 1), a quelle distance de la droite le long de l'arme
  main, dg               main gauche libre : poignet, direction
  ar, mr                 dans une cle ou une garde, a la place de a et main : la meme chose, comptee depuis le milieu des epaules (le bras suit le buste quand il bascule)
  dr, dl                 doigts (premiere phalange, deuxieme, pouce)
Dans un coup, chaque canal n'a de cles que la ou il est nomme : le bassin peut donc partir avant le buste, et le buste avant l'arme."""
import bpy, os, sys, math, shutil
import numpy as np
from mathutils import Vector, Matrix, Quaternion
from math import radians, degrees, sin, cos, pi
ICI = os.path.dirname(os.path.abspath(__file__)); PERSO = os.path.dirname(os.path.dirname(ICI)); EXP = os.path.join(PERSO, 'export')
JEU = os.path.join(PERSO, '..', '..', '..', 'game', 'Assets', '_Project', 'Art', 'Models', 'Characters', 'HerosHomme')
sc = bpy.context.scene; RIG = bpy.data.objects['HerosHomme']; CH = bpy.data.objects['Heros']
RESTE = {b.name: b.matrix_local.copy() for b in RIG.data.bones}; PARENT = {b.name: b.parent.name if b.parent else None for b in RIG.data.bones}
LONG = {b.name: b.length for b in RIG.data.bones}; ORDRE = [b.name for b in RIG.data.bones]; LOCAL = {n: (RESTE[p].inverted() @ RESTE[n] if p else RESTE[n].copy()) for n, p in PARENT.items()}
rz = lambda d: Quaternion((0, 0, 1), radians(d)); rx = lambda d: Quaternion((1, 0, 0), radians(d)); ry = lambda d: Quaternion((0, 1, 0), radians(d))
def tour(l): return ry(-l[2]) @ rx(l[1]) @ rz(l[0])
VERS = Matrix.Rotation(-pi / 2, 4, 'X')                                         # +Z de l'arme -> +Y de l'os
def pen(a, b): return Matrix.Rotation(radians(b), 4, 'Y') @ Matrix.Rotation(radians(a), 4, 'X')
PEN = {'lance': pen(-30, 10), 'lourde': pen(-30, 10), 'dague': pen(0, 10), 'legere': pen(15, 0)}   # inclinaison deja dans le modele de chaque arme
MIR = Matrix.Scale(-1, 4, (1, 0, 0)); PRISE = {'.R': RESTE['Hand.R'].inverted() @ RESTE['Weapon.R'], '.L': RESTE['Hand.L'].inverted() @ (MIR @ RESTE['Weapon.R'] @ MIR)}
def repere(axe, avant): z = Vector(axe).normalized(); x = Vector(avant); x = (x - z * x.dot(z)).normalized(); return Matrix((x, z.cross(x), z)).transposed()
class Sq:
    """Le squelette : matrices du monde, un os a la fois, du bassin vers les doigts."""
    def __init__(s): s.M = {}
    def porte(s, n): return s.M[PARENT[n]] @ LOCAL[n]                            # ou l'os serait s'il suivait seulement son parent
    def met(s, n, q, h=None):                                                    # q : rotation du monde depuis la pose de repos
        h = h if h is not None else s.porte(n).translation if PARENT[n] else RESTE[n].translation; s.M[n] = Matrix.Translation(h) @ (q.to_matrix() @ RESTE[n].to_3x3()).to_4x4()
    def bout(s, n): return s.M[n] @ Vector((0, LONG[n], 0))
    def vise(s, n, d):
        m = s.porte(n); q = (m.to_3x3() @ Vector((0, 1, 0))).rotation_difference(Vector(d)); s.M[n] = Matrix.Translation(m.translation) @ (q.to_matrix() @ m.to_3x3()).to_4x4()
    def membre(s, n1, n2, cible, pole):
        a = s.porte(n1).translation; l1, l2 = LONG[n1], LONG[n2]; d = Vector(cible) - a; loin = d.length; D = min(loin, (l1 + l2) * .9985); d.normalize()
        x = (l1 * l1 - l2 * l2 + D * D) / (2 * D); p = Vector(pole); p = (p - d * p.dot(d)).normalized(); k = a + d * x + p * math.sqrt(max(0, l1 * l1 - x * x))
        n = p.cross(d); s.charniere(n1, n1, n2, k - a, n, a); s.charniere(n2, n1, n2, a + d * D - k, n, k); return max(0, loin - D)
    def charniere(s, o, n1, n2, d, n, h):
        """Le coude et le genou plient autour de leur vrai axe, celui de la pose de repos : pas de vrille au milieu du membre."""
        u, l = (RESTE[x].to_3x3() @ Vector((0, 1, 0)) for x in (n1, n2)); n0 = u.cross(l).normalized(); d0 = u if o == n1 else l; d = d.normalized()
        f = lambda y, z: Matrix((y, z, y.cross(z))).transposed(); s.M[o] = Matrix.Translation(h) @ (f(d, n) @ f(d0, n0).transposed() @ RESTE[o].to_3x3()).to_4x4()
    def tourne_main(s, c, R3, suite=None):
        """La main prend l'orientation voulue ; l'avant-bras prend la moitie de la torsion, pour que la peau ne vrille pas au poignet."""
        av, ha = 'LowerArm' + c, 'Hand' + c; ax = (s.M[av].to_3x3() @ Vector((0, 1, 0))).normalized(); q = (R3 @ s.porte(ha).to_3x3().inverted()).to_quaternion()
        t = 2 * math.atan2(Vector((q.x, q.y, q.z)).dot(ax), q.w); t = (t + pi) % (2 * pi) - pi
        if suite is not None: a = suite.get('t' + c, t); t += 2 * pi * round((a - t) / (2 * pi)); suite['t' + c] = t   # d'une image a l'autre la torsion est continue : pas de demi-tour en passant 180
        h = s.M[av].translation.copy()
        s.M[av] = Matrix.Translation(h) @ (Matrix.Rotation(t * .5, 3, ax) @ s.M[av].to_3x3()).to_4x4(); s.M[ha] = Matrix.Translation(s.porte(ha).translation) @ R3.to_4x4()
        return degrees((R3 @ Vector((0, 1, 0))).angle(ax)), degrees(abs(t))
    def ferme(s, c, d):
        for n, x in (('Fingers1', d[0]), ('Fingers2', d[1]), ('Thumb1', d[2]), ('Thumb2', d[2])): s.M[n + c] = s.porte(n + c) @ Matrix.Rotation(radians(-x), 4, 'X')
    def bases(s):
        r = {}
        for n in ORDRE:
            if n not in s.M: s.M[n] = s.porte(n)
            r[n] = (s.porte(n) if PARENT[n] else RESTE[n]).inverted() @ s.M[n]
        return r
def os_arme(p, R3, arme): return Matrix.Translation(p) @ R3.to_4x4() @ PEN[arme].inverted() @ VERS.inverted()
AVANT_PIED = {c: RESTE['Toes' + c].translation.copy() for c in ('.L', '.R')}
def coude(a, b, pole, l1, l2):
    d = b - a; D = min(d.length, (l1 + l2) * .9985); d = d.normalized(); x = (l1 * l1 - l2 * l2 + D * D) / (2 * D); p = Vector(pole); p = (p - d * p.dot(d)).normalized(); return a + d * x + p * math.sqrt(max(0, l1 * l1 - x * x))
def tronc(S, k):
    h, bu, te = tour(k['bas']), tour(k['bu']), tour(k['te']); S.met('Hips', h, RESTE['Hips'].translation + Vector(k['b'])); S.met('Spine', h.slerp(bu, .5)); S.met('Chest', bu); S.met('Neck', bu.slerp(te, .5)); S.met('Head', te)
def epaules(S, k):
    e = k['ep']
    for c, s_, d, u in (('.R', 1, e[0], e[1]), ('.L', -1, e[2], e[3])):
        m = S.porte('Shoulder' + c); C = S.M['Chest'].to_3x3() @ RESTE['Chest'].to_3x3().inverted(); q = C @ (rz(s_ * d) @ ry(s_ * u)).to_matrix() @ C.inverted(); S.M['Shoulder' + c] = Matrix.Translation(m.translation) @ (q @ m.to_3x3()).to_4x4()
def jambes(S, k):
    """Pieds poses la ou la pose le dit ; si une jambe est trop courte, le bassin descend."""
    CI = {}
    for c, p in (('.L', k['pg']), ('.R', k['pd'])):
        ba = Vector((p[0], p[1], AVANT_PIED[c].z + p[2])); q = rz(p[3]) @ rx(p[4]); CI[c] = (ba + q @ (RESTE['Foot' + c].translation - AVANT_PIED[c]), q, rz(p[3]))
    bas = 0
    for c in CI:
        H = S.porte('UpperLeg' + c).translation; v = CI[c][0] - H; L = (LONG['UpperLeg' + c] + LONG['LowerLeg' + c]) * .985; r = math.hypot(v.x, v.y)
        if v.length > L: bas = max(bas, -v.z - math.sqrt(max(0, L * L - r * r)))
    if bas > 0:
        for n in S.M: S.M[n] = Matrix.Translation((0, 0, -bas)) @ S.M[n]
    for c in CI:
        an, q, l = CI[c]; f = l @ Vector((0, -1, 0)); g = S.M['Hips'].to_3x3() @ RESTE['Hips'].to_3x3().inverted() @ Vector((0, -1, 0)); S.membre('UpperLeg' + c, 'LowerLeg' + c, an, f * .75 + g * .25 + Vector((.12 if c == '.L' else -.12, 0, 0)))
        S.met('Foot' + c, q); S.met('Toes' + c, l @ rx(min(0, k['pg' if c == '.L' else 'pd'][4])))
    return bas
def _tour_du_buste():
    """Contour du buste au repos, tous les 3 cm de haut : demi-largeur, devant, derriere. Mesure sur le maillage."""
    N = {g.index: g.name for g in CH.vertex_groups}; T = {}
    for v in CH.data.vertices:
        if v.groups and N[max(v.groups, key=lambda g: g.weight).group] in ('Hips', 'Spine', 'Chest'): T.setdefault(int(v.co.z / .03), []).append((abs(v.co.x), v.co.y))
    return {z: (max(p[0] for p in l), min(p[1] for p in l), max(p[1] for p in l)) for z, l in T.items() if len(l) > 5}
BUSTE = _tour_du_buste()
def serre(S, c, rayon=.045):
    """De combien (m) le coude et l'avant-bras entrent dans le buste (0 = dehors)."""
    e = S.M['LowerArm' + c].translation; w = S.M['Hand' + c].translation; pire = 0; I = [(n, RESTE[n] @ S.M[n].inverted()) for n in ('Hips', 'Spine', 'Chest')]
    for f in (0, .2, .4, .6, .8, 1):
        p = e.lerp(w, f)
        for n, m in I:
            q = m @ p; z0 = RESTE[n].translation.z
            if n == 'Hips' and q.z > z0 + .17 or n == 'Spine' and not z0 - .02 < q.z < z0 + .20 or n == 'Chest' and q.z < z0: continue
            t = BUSTE.get(int(q.z / .03))
            if t: cy = (t[1] + t[2]) / 2; a, b = t[0] + rayon, (t[2] - t[1]) / 2 + rayon; r = math.hypot(q.x / a, (q.y - cy) / b); pire = max(pire, (1 - r) * min(a, b))
    return pire
def bras(S, k, arme, suite=None):
    """Main droite sur l'arme, puis main gauche sur l'arme ou libre. Renvoie les ecarts et les angles de poignet."""
    W = os_arme(Vector(k['a']), repere(k['axe'], k['avant']), arme); H = W @ PRISE['.R'].inverted(); ed = S.membre('UpperArm.R', 'LowerArm.R', H.translation, k['cd']); pd, td = S.tourne_main('.R', H.to_3x3().normalized(), suite); S.ferme('.R', k['dr'])
    S.M['Weapon.R'] = S.porte('Weapon.R'); A = S.M['Weapon.R'] @ VERS @ PEN[arme]; r = dict(droite=ed, poignetD=pd, torsionD=td, gauche=0, poignetG=0, torsionG=0, arme=A)
    S.membre('UpperArm.L', 'LowerArm.L', k['main'], k['cg']); S.vise('Hand.L', k['dg']); L = ('UpperArm.L', 'LowerArm.L', 'Hand.L'); libre = [S.M[n].to_quaternion() for n in L]
    if k['g'] > 0:
        ax = (A.to_3x3() @ Vector((0, 0, 1))).normalized(); P = A @ Vector((0, 0, k['s'])); sh = S.porte('UpperArm.L').translation; u = (P - sh); u = (u - ax * u.dot(ax)).normalized(); best = None; ref = A.to_3x3() @ suite['r'] if suite and 'r' in suite else None
        def reste_(a_): return 0 if ref is None else .35 * (Quaternion(ax, a_) @ u).angle(ref) ** 2
        def vrille(Hh):                                                         # torsion de l'avant-bras gauche au-dela de 70 degres
            S.membre('UpperArm.L', 'LowerArm.L', Hh.translation, k['cg']); y = (S.M['LowerArm.L'].to_3x3() @ Vector((0, 1, 0))).normalized(); q = (Hh.to_3x3().normalized() @ S.porte('Hand.L').to_3x3().inverted()).to_quaternion(); t = (2 * math.atan2(Vector((q.x, q.y, q.z)).dot(y), q.w) + pi) % (2 * pi) - pi
            return .8 * max(0, abs(t) - radians(70))
        for sens in ((1, -1) if k.get('inverse') else (1,)):
            for j in range(48):
                a_ = -pi + 2 * pi * j / 48; Wg = Matrix.Translation(P) @ repere(ax * sens, Quaternion(ax, a_) @ u).to_4x4() @ VERS.inverted(); Hh = Wg @ PRISE['.L'].inverted(); w = Hh.translation; e = coude(sh, w, k['cg'], LONG['UpperArm.L'], LONG['LowerArm.L'])
                m = (Hh.to_3x3() @ Vector((0, 1, 0))).angle(w - e) + max(0, (w - sh).length - (LONG['UpperArm.L'] + LONG['LowerArm.L']) * .99) * 25 + reste_(a_) + vrille(Hh)
                if best is None or m < best[0]: best = (m, a_, sens)
        # affine : la main ne saute pas d'un cran a l'autre entre deux images
        def cout(a_):
            Hh = Matrix.Translation(P) @ repere(ax * best[2], Quaternion(ax, a_) @ u).to_4x4() @ VERS.inverted() @ PRISE['.L'].inverted(); w = Hh.translation; e = coude(sh, w, k['cg'], LONG['UpperArm.L'], LONG['LowerArm.L']); return (Hh.to_3x3() @ Vector((0, 1, 0))).angle(w - e) + max(0, (w - sh).length - (LONG['UpperArm.L'] + LONG['LowerArm.L']) * .99) * 25 + reste_(a_) + vrille(Hh), Hh
        x, pas = best[1], pi / 24
        for _ in range(14):
            for y in (x - pas, x + pas):
                if cout(y)[0] < cout(x)[0]: x = y; break
            else: pas /= 2
        Hh = cout(x)[1]
        if suite is not None: suite['r'] = A.to_3x3().inverted() @ (Quaternion(ax, x) @ u)
        r['gauche'] = S.membre('UpperArm.L', 'LowerArm.L', Hh.translation, k['cg']); r['poignetG'], r['torsionG'] = S.tourne_main('.L', Hh.to_3x3().normalized())
        if k['g'] < 1:
            tenue = [S.M[n].to_quaternion() for n in L]
            for n, q0, q1 in zip(L, libre, tenue): S.M[n] = Matrix.Translation(S.porte(n).translation) @ q0.slerp(q1, k['g']).to_matrix().to_4x4()
    S.ferme('.L', k['dl']); return r
def sur_epaule(S, k, Y=Quaternion()):
    """L'arme repose sur l'epaule droite et la suit. pose : (ecart entre l'articulation de l'epaule et le point d'appui de la lame, distance de la main a cet appui)."""
    return tuple(S.porte('UpperArm.R').translation + Y @ Vector(k['pose'][:3]) - Vector(k['axe']).normalized() * k['pose'][3])
def milieu(k):
    S = Sq(); tronc(S, k); jambes(S, k); epaules(S, k); return (S.porte('UpperArm.L').translation + S.porte('UpperArm.R').translation) / 2
def depuis_epaules(k, d):
    """Remplace ar et mr par a et main, une fois la pose du corps connue."""
    d = dict(d); m = milieu(k) if 'ar' in d or 'mr' in d else None
    for x, y in (('ar', 'a'), ('mr', 'main')):
        if x in d: d[y] = tuple(m + Vector(d.pop(x)))
    return d
def corps(k, arme, suite=None):
    S = Sq(); tronc(S, k); bas = jambes(S, k); epaules(S, k)
    if 'pose' in k: k = {**k, 'a': sur_epaule(S, k)}
    r = bras(S, k, arme, suite); r['bas'] = bas; r['S'] = S; return r
def cherche(S, k, arme, tol, av=None, vrille=.8):
    """Tourne l'arme autour de son axe (de tol degres au plus) et le coude autour du bras, pour que le poignet droit plie et se torde le moins possible.
    av : le tranchant et le coude de la cle d'avant, pour ne pas changer de prise en route. Renvoie (tranchant, coude, cout). vrille : prix d'un degre de torsion ; bas, l'avant-bras tourne plutot que de casser le poignet."""
    H = S.porte('UpperArm.R').translation; W = Vector(k['a']); d = (W - H).normalized(); p0 = Vector(k['cd']); p0 = (p0 - d * p0.dot(d)).normalized(); R0 = repere(k['axe'], k['avant']); best = None; T = Sq()
    for e in range(-80, 81, 20):
        p = Quaternion(d, radians(e)) @ p0
        for j in range(-int(tol // 10), int(tol // 10) + 1):
            v = R0 @ Matrix.Rotation(radians(10 * j), 3, 'Z') @ Vector((1, 0, 0)); T.M = dict(S.M); r = bras(T, {**k, 'avant': v, 'cd': p, 'g': 0}, arme)
            m = max(0, r['poignetD'] - 35) + vrille * max(0, r['torsionD'] - 70) + abs(j) * .15 + abs(e) * .12 + 300 * r['droite'] + 900 * serre(T, '.R')
            if av is not None: m += .10 * degrees(v.angle(av[0])) + COUDE * degrees(p.angle(av[1]))
            if best is None or m < best[2]: best = (v, p, m, round(r['poignetD']), round(r['torsionD']))
    return best
COUDE = .06                                                                     # prix d un degre de coude tourne d une cle a l autre
def aise(k, arme, tol, av=None, vrille=.8): S = Sq(); tronc(S, k); jambes(S, k); epaules(S, k); return cherche(S, k, arme, tol, av, vrille)
def coude_gauche(k, arme, av=None):
    """Main gauche sur l'arme : cherche la place du coude gauche, hors du buste."""
    S = Sq(); tronc(S, k); jambes(S, k); epaules(S, k); H = S.porte('UpperArm.L').translation; M = os_arme(Vector(k['a']), repere(k['axe'], k['avant']), arme) @ VERS @ PEN[arme]; d = (M @ Vector((0, 0, k['s'])) - H).normalized(); p0 = Vector(k['cg']); p0 = (p0 - d * p0.dot(d)).normalized(); best = None; T = Sq()
    for e in range(-80, 81, 20):
        p = Quaternion(d, radians(e)) @ p0; T.M = dict(S.M); r = bras(T, {**k, 'cg': p}, arme); m = max(0, r['poignetG'] - 35) + .8 * max(0, r['torsionG'] - 70) + abs(e) * .15 + 900 * serre(T, '.L') + (.3 * degrees(p.angle(av)) if av else 0)
        if best is None or m < best[1]: best = (p, m)
    return best[0]
# ------------------------------------------------------------------ pistes
def pchip(T, V):
    T = np.array(T, float); V = np.array(V, float).reshape(len(T), -1)
    if len(T) == 1: return lambda x: V[0]
    h = np.diff(T)[:, None]; d = np.diff(V, axis=0) / h; m = np.zeros_like(V); m[0], m[-1] = d[0] * .3, 0
    for i in range(1, len(T) - 1):
        w1, w2 = 2 * h[i] + h[i - 1], h[i] + 2 * h[i - 1]; ok = d[i - 1] * d[i] > 0; m[i][ok] = ((w1 + w2) / (w1 / np.where(ok, d[i - 1], 1) + w2 / np.where(ok, d[i], 1)))[ok]
    def f(x):
        x = min(max(x, T[0]), T[-1]); i = min(int(np.searchsorted(T, x, 'right')) - 1, len(T) - 2); H = h[i][0]; u = (x - T[i]) / H
        return (2 * u**3 - 3 * u * u + 1) * V[i] + (u**3 - 2 * u * u + u) * H * m[i] + (3 * u * u - 2 * u**3) * V[i + 1] + (u**3 - u * u) * H * m[i + 1]
    return f
def pistes(base, cles, duree, fin=None):
    """Le coup part de la garde et y revient : chaque canal est ancre dans la garde a 0 et a la fin. fin : une autre pose d'arrivee, pour enchainer."""
    fin = fin or base
    T = {n: [(0, v)] for n, v in base.items()}
    for t, k in cles:
        for n, v in k.items():
            if n in ('tol', 'vrille'): continue
            if t <= 0: T[n][0] = (0, v)
            else: T[n].append((t, v))
    for n in T:
        if (len(T[n]) > 1 or fin is not base) and T[n][-1][0] < duree - 1e-6: T[n].append((duree, fin[n]))
    return {n: pchip([t for t, _ in l], [v for _, v in l]) for n, l in T.items()}
def lit(F, x): return {n: (lambda v: float(v[0]) if len(v) == 1 else tuple(map(float, v)))(f(x)) for n, f in F.items()}
def plus(k, osc, u):
    """Ajoute des balancements (canal, amplitudes, tours par boucle, phase) a une pose. u de 0 a 1 ; nul a u = 0 pour que le coup parte de la garde exacte."""
    k = dict(k)
    for n, amp, tours, ph in osc:
        v = sin(2 * pi * (tours * u + ph)) - sin(2 * pi * ph); k[n] = tuple(a + b * v for a, b in zip(k[n], amp)) if isinstance(k[n], tuple) else k[n] + amp * v
    return k
# ------------------------------------------------------------------ ecriture
def cuire(nom, S_, ips):
    """S_ : une liste de squelettes calcules, un par image."""
    sc.render.fps = ips; RIG.animation_data_clear(); ac = bpy.data.actions.new(nom); RIG.animation_data_create(); RIG.animation_data.action = ac; av = {}; Q = {n: [] for n in ORDRE}; L = []
    for b in RIG.pose.bones: b.rotation_mode = 'QUATERNION'; b.matrix_basis = Matrix()
    for S in S_:
        B = S.bases(); L.append(B['Hips'].translation.copy())
        for n in ORDRE: q = B[n].to_quaternion(); q = -q if n in av and q.dot(av[n]) < 0 else q; av[n] = q; Q[n].append(q)
    for n in ORDRE:                                                             # une cle par image, ecrites d'un bloc
        b = RIG.pose.bones[n]; b.rotation_quaternion = Q[n][0]; b.keyframe_insert('rotation_quaternion', frame=0)
        if n == 'Hips': b.location = L[0]; b.keyframe_insert('location', frame=0)
    from bpy_extras import anim_utils
    bag = anim_utils.action_get_channelbag_for_slot(ac, RIG.animation_data.action_slot)
    for fc in bag.fcurves:
        n = fc.data_path.split('"')[1]; V = L if fc.data_path.endswith('location') else Q[n]; fc.keyframe_points.add(len(V) - 1); fc.keyframe_points.foreach_set('co', [x for i, v in enumerate(V) for x in (i, v[fc.array_index])]); fc.update()
    sc.frame_start, sc.frame_end = 0, len(S_) - 1; sc.frame_set(0)
    for o in bpy.data.objects: o.select_set(o in (RIG, CH))
    bpy.context.view_layer.objects.active = RIG; f = os.path.join(EXP, f'heros-homme-{nom.lower()}.fbx')
    bpy.ops.export_scene.fbx(filepath=f, use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
        bake_anim=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False, bake_anim_simplify_factor=0)
    shutil.copy(f, os.path.join(JEU, os.path.basename(f))); print('LIVRE', os.path.basename(f), len(S_), 'images a', ips, 'i/s')
def dit(nom, R, ips):
    pire = lambda c: max((round(r[c], 3), i) for i, r in enumerate(R)); print(f'  {nom} : (pire, image) main droite trop loin (m)', pire('droite'), '; main gauche', pire('gauche'), '; poignets D', pire('poignetD'), 'G', pire('poignetG'), '; torsion D', pire('torsionD'), '; bassin baisse (m)', pire('bas'))
# ------------------------------------------------------------------ les trois clips
def regle(arme, base, tol):
    base = depuis_epaules(base, base)
    if 'pose' in base: S = Sq(); tronc(S, base); jambes(S, base); epaules(S, base); base = {**base, 'a': sur_epaule(S, base)}
    b = aise(base, arme, tol); print('  prise en garde : poignet, torsion', b[3:]); k = {**base, 'avant': tuple(b[0]), 'cd': tuple(b[1])}; return {**k, 'cg': tuple(coude_gauche(k, arme))} if k['g'] else k
def garde(arme, base, osc, duree):
    n = int(round(duree * 30)); su = {}; R = [corps(plus(base, osc, (i % n) / n), arme, su) for i in range(2 * n + 1)][n:]; dit('garde', R, 30); cuire('Garde-' + arme, [r['S'] for r in R], 30)
def suit_coude(K, tps, cles, arme):
    """Coude gauche entre deux cles : il tourne autour de la ligne epaule-poignee, transporte avec elle. Un pole interpole tel quel peut passer par cette ligne, et le coude saute."""
    def ligne(k): S = Sq(); tronc(S, k); epaules(S, k); return ((os_arme(Vector(k['a']), repere(k['axe'], k['avant']), arme) @ VERS @ PEN[arme]) @ Vector((0, 0, k['s'])) - S.porte('UpperArm.L').translation).normalized()
    D = [ligne(k) for k in K]; perp = lambda p, d: (p - d * p.dot(d)).normalized()
    for (t0, p0), (t1, p1) in zip(cles, cles[1:]):
        i0, i1 = (min(range(len(tps)), key=lambda i: abs(tps[i] - t)) for t in (t0, t1))
        av, ar = {i0: perp(Vector(p0), D[i0])}, {i1: perp(Vector(p1), D[i1])}
        for i in range(i0 + 1, i1 + 1): av[i] = perp(D[i - 1].rotation_difference(D[i]) @ av[i - 1], D[i])
        for i in range(i1 - 1, i0 - 1, -1): ar[i] = perp(D[i + 1].rotation_difference(D[i]) @ ar[i + 1], D[i])
        for i in range(i0, i1 + 1):
            u = (i - i0) / max(1, i1 - i0); g = math.atan2(D[i].dot(av[i].cross(ar[i])), av[i].dot(ar[i])); K[i]['cg'] = tuple(Quaternion(D[i], g * u * u * (3 - 2 * u)) @ av[i])
def coup(arme, nom, base, cles, duree, instants, tol=0, fin=None):
    base = {n: v for n, v in base.items() if n != 'pose'}; fin = fin or base
    F = pistes(base, [(t, {n: v for n, v in k.items() if n not in ('ar', 'mr')}) for t, k in cles], duree, fin); cles = [(t, depuis_epaules(lit(F, t), k)) for t, k in cles]; F = pistes(base, cles, duree, fin)
    if 'ou' in ARGS: print('  bras depuis le milieu des epaules', [(t, tuple(round(x, 2) for x in Vector(k['a']) - milieu(lit(F, t)))) for t, k in cles if 'a' in k]); return
    if tol:                                                                     # poignets d'abord ; 'tol' dans une cle limite l'ecart du tranchant
        A_ = [(0, Vector(base['avant']), Vector(base['cd']).normalized())]; dit_ = []
        for t, k in cles:
            if 'a' in k or 'axe' in k: b = aise(lit(F, t), arme, k.get('tol', tol), A_[-1][1:3], k.get('vrille', .8)); A_.append((t, b[0], b[1])); dit_.append((t, b[3], b[4]))
        A_.append((duree, Vector(fin['avant']), Vector(fin['cd']).normalized())); F['avant'] = pchip([x[0] for x in A_], [x[1] for x in A_]); F['cd'] = pchip([x[0] for x in A_], [x[2] for x in A_]); print('  cles (temps, poignet, torsion)', dit_)
        if base['g']:
            G_ = [(0, Vector(base['cg']).normalized())]
            for t, k in cles:
                if 'a' in k or 'axe' in k or 's' in k: G_.append((t, coude_gauche(lit(F, t), arme, G_[-1][1])))
            G_.append((duree, Vector(fin['cg']).normalized()))
    n = int(round(duree * 60)); tps = [min(duree, i / 60) for i in range(n + 1)]; tps[-1] = duree; K = [lit(F, x) for x in tps]
    if base['g']: suit_coude(K, tps, G_, arme)
    su = {}; R = [corps(k, arme, su) for k in K]; dit('coup', R, 60)
    print('  lacet du bassin pour HeroMotion.Twist (temps, degres Unity) :', ', '.join(f'{t:.4g}f, {-lit(F, t)["bas"][0]:.0f}f' for t in instants)); cuire(nom, [r['S'] for r in R], 60)
_course = None
def lire_course():
    """La course du jeu, telle quelle : rotations du monde de chaque os, a chaque image."""
    global _course
    if _course: return _course
    avant = set(bpy.data.objects); ip = sc.render.fps; bpy.ops.import_scene.fbx(filepath=os.path.join(EXP, 'heros-homme-course.fbx')); neuf = [o for o in bpy.data.objects if o not in avant]; A = next(o for o in neuf if o.type == 'ARMATURE')
    sc.render.fps = 60; f0, f1 = map(int, A.animation_data.action.frame_range); r3 = lambda m: m.to_3x3().normalized(); W = A.matrix_world; R0 = {b.name: r3(W @ b.matrix_local).inverted() for b in A.data.bones}; _course = []
    for f in range(f0, f1 + 1): sc.frame_set(f); _course.append({n: ((r3(W @ A.pose.bones[n].matrix) @ R0[n]).to_quaternion(), W @ A.pose.bones[n].head) for n in ORDRE})
    for o in neuf: bpy.data.objects.remove(o)
    return _course
BAS_DU_CORPS = ['Hips'] + [n + c for n in ('UpperLeg', 'LowerLeg', 'Foot', 'Toes') for c in ('.L', '.R')]
def course(arme, port, osc, buste=(0, 0, 0), garde_buste=.6, tete=(0, 0, 0), bras_gauche=False, tol=0, suit=1, foulee=((0, 0, 0), (0, 0, 0), 0), bassin=0):
    """Les pieds et la place du bassin sont ceux de la course du jeu : memes appuis, meme vitesse de pied. Le bassin s'incline, les genoux compensent. Le haut du corps porte l'arme.
    foulee : ((lacet, plongee, roulis) du buste, les memes pour le bassin, retard) ; le corps se couche vers le pied qui porte et s'enfonce a chaque appui (0,04 gauche, 0,54 droite), nul en moyenne sur un tour. bassin : de combien il plonge en plus, tout du long.
    port : pose des canaux ep, a, axe, avant, main, dg... depuis la base du buste ; les mains tournent avec le buste, la direction de l'arme en suit une part (suit), et rien ne penche avec lui.
    garde_buste : part du balancement d'epaules de la course gardee ; bras_gauche : le bras libre reste celui de la course."""
    C = lire_course(); n = len(C) - 1; moy = lambda o: Quaternion(sum(((q if q.dot(C[0][o][0]) > 0 else -q) for q in [c[o][0] for c in C[:-1]]), Quaternion((0, 0, 0, 0)))).normalized(); mb, mt = moy('Chest'), moy('Head'); R = []
    su = {}
    for i, c in enumerate([C[0]] * bool(tol) + C[:-1] + C):                      # un tour pour rien : la main gauche trouve sa place, puis la boucle se ferme
        i -= bool(tol); S = Sq()
        vit = lambda a, d: (a[0] * sin(2 * pi * (i / n - .29 - d)), a[1] * sin(2 * pi * (2 * i / n - .05 - 2 * d)), -a[2] * sin(2 * pi * (i / n + .10 - d)))
        h = tour(tuple(a + b for a, b in zip((0, bassin, 0), vit(foulee[1], 0)))) @ c['Hips'][0]; S.met('Hips', h, c['Hips'][1]); bu = tour(tuple(a + b for a, b in zip(buste, vit(foulee[0], foulee[2])))) @ mb.slerp(c['Chest'][0], garde_buste); S.met('Spine', h.slerp(bu, .5)); S.met('Chest', bu); te = tour(tete) @ mt.slerp(c['Head'][0], .5); S.met('Neck', bu.slerp(te, .5)); S.met('Head', te)
        for j in ('.L', '.R'):                                                  # le pied reste ou il est, le genou garde sa direction
            hj = c['UpperLeg' + j][1]; gj, pj = c['LowerLeg' + j][1], c['Foot' + j][1]; v = (pj - hj).normalized(); S.membre('UpperLeg' + j, 'LowerLeg' + j, pj, gj - hj - v * v.dot(gj - hj))
            for o in ('UpperLeg', 'LowerLeg'): S.met(o + j, (lambda d0, d1: d0.rotation_difference(d1))(c[o + j][0] @ (RESTE[o + j].to_3x3() @ Vector((0, 1, 0))), S.M[o + j].to_3x3() @ Vector((0, 1, 0))) @ c[o + j][0])   # memes torsions que dans la course du jeu
            for o in ('Foot', 'Toes'): S.met(o + j, c[o + j][0])
        k = plus(port, osc, i / n); O = S.M['Chest'].translation; v = bu @ Vector((0, -1, 0)); l_ = degrees(math.atan2(v.x, -v.y)); Y = rz(l_); k['a'] = tuple(O + Y @ Vector(k['a'])); k['main'] = tuple(O + Y @ Vector(k['main']))
        Y = rz(l_ * suit)
        for x in ('axe', 'avant', 'cd', 'cg', 'dg'): k[x] = tuple(Y @ Vector(k[x]))
        epaules(S, k)
        if 'pose' in k: k['a'] = sur_epaule(S, k, Y)
        if i < 0:                                                               # premier tour : on cherche le sens du manche le plus naturel, garde ensuite
            b = cherche(S, k, arme, tol); Yi = Y.inverted(); print('  prise en course : poignet, torsion', b[3:]); port = {**port, 'avant': tuple(Yi @ b[0]), 'cd': tuple(Yi @ b[1])}; continue
        r = bras(S, k, arme, su); r['bas'] = 0
        if bras_gauche:
            q = bu @ c['Chest'][0].inverted()
            for o in ('Shoulder.L', 'UpperArm.L', 'LowerArm.L', 'Hand.L'): S.met(o, q @ c[o][0])
            S.ferme('.L', k['dl'])
        r['S'] = S; R.append(r)
    R = R[n:]; dit('course', R, 60); cuire('Course-' + arme, [r['S'] for r in R], 60)
BASE = dict(b=(0, 0, -.1), bas=(0, 0, 0), bu=(0, 0, 0), te=(0, 0, 0), ep=(0, 0, 0, 0), pg=(.2, -.2, 0, 0, 0), pd=(-.2, .2, 0, 0, 0), a=(-.3, -.3, 1), axe=(0, -1, 0), avant=(0, 0, -1), cd=(-.6, .6, -.6), cg=(.6, .6, -.6), g=0, s=0, main=(.2, -.4, 1.2), dg=(0, -1, 0), dr=(62, 85, 22), dl=(30, 45, 8))
SERRE = (62, 85, 22)
ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
def veut(x): q = [a for a in ARGS if a in ('garde', 'course', 'coup', 'suite')]; return not q or x in q
