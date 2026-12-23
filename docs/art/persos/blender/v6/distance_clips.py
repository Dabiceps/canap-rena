"""Clips a distance : garde, course et gestes de l'arbalete, de l'arc et du disque. Ecrit les FBX dans le dossier du jeu.
blender -b --factory-startup ../heros-jeu.blend -P distance_clips.py -- garde-arbalete,course-arbalete,arbalete,recharge,..."""
import os, sys, math
sys.dont_write_bytecode = True; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from distance_base import *
import distance_reperes as DR
def D(*l):
    r = {}
    for d in l: r.update(d)
    return r
# ---------------------------------------------------------------- arbalete : pied gauche devant, crosse a l'epaule droite, main gauche sous le fut
AB = D(REPOS, dict(b=(-.02, .06, -.135), h=(-36, 6, 0), c=(-38, 13, -2), t=(-4, 9, -5), el=(4, 16), er=(4, 4), pg=(.13, -.38, 2, 0, 0), pd=(-.19, .25, -54, 0, 0),
    a=(-.202, -.170, 1.105), av=(.12, -1, -.40), ht=(.05, 0, 1), cd=(-.75, .35, -.8), cg=(.55, .1, -1), g=1, lp=DR.FUT, la=(.79, .44, .44), lr=-112, dr=(62, 85, 22), dl=(48, 60, 14)))
GESTES = {}
# tir : le poids passe sur la jambe avant (bassin d'abord), la crosse monte a l'epaule ; le choc recule l'arme et l'epaule, puis le buste, puis le bassin, que la jambe arriere encaisse
GESTES['arbalete'] = (AB, .2667, [
    (0, {}),
    (.0667, dict(b=(.005, -.07, -.150), h=(-32, 9, 0), pd=(-.19, .25, -50, 14, 0))),
    (.0833, dict(a=(-.212, -.320, 1.285), av=(0, -1, 0), ht=(0, 0, 1), c=(-32, 21, -5), t=(-4, 9, -6), er=(14, 10), el=(6, 14), cd=(-1, .35, -.45))),
    (.1167, dict(a=(-.225, -.110, 1.345), av=(-.03, -1, .28), c=(-66, 0, -6), h=(-42, 1, 0), b=(-.02, .05, -.140), t=(-6, 2, -10), er=(18, -20), pd=(-.19, .25, -58, 0, 0))),
    (.15, dict(a=(-.240, -.015, 1.270), av=(-.01, -1, .16), c=(-64, -9, -6), h=(-50, -3, 0), b=(-.055, .175, -.190), t=(-4, 5, -9), er=(12, -12))),
    (.2667, AB)])
def garde(P, arme, resp, N=60):
    """Souffle et poids : resp(k, s, w, m) modifie la pose ; s = inspiration 0-1, w = balancement -1 a 1, m = mains, en retard."""
    L = []
    k0 = canaux([(0, {})], P)(0)
    for f in range(N + 1):
        a = 2 * pi * f / N; k = dict(k0); s = .5 - .5 * cos(a - .0); w = sin(a); m = .5 - .5 * cos(a - .6); resp(k, s, w, m); L.append(pose(k, arme))
    return L
def plus(v, *d): return tuple(x + y for x, y in zip(v, d))
def r_arbalete(k, s, w, m):
    k['b'] = plus(k['b'], .020 * w, -.020 * w, .024 * s); k['h'] = plus(k['h'], 3 * w, 0, 2 * w); k['c'] = plus(k['c'], 4 * w, -5 * s, -1.5 * w); k['t'] = plus(k['t'], -2 * w, 1.5 * s, 0); k['el'] = plus(k['el'], 4 * s, 0); k['er'] = plus(k['er'], 4 * s, 0)
    k['a'] = plus(k['a'], .014 * w, -.016 * w, .012 + .034 * (m - .5)); k['q'] = (Quaternion((0, 0, 1), radians(2.0 * w)) @ Quaternion((1, 0, 0), radians(-3.0 * (m - .5)))) @ k['q']
# recharge : la crosse se cale contre la hanche, le nez descend ; la main gauche va chercher la corde au bout et la ramene avec tout le dos ; puis les carreaux
def prise(lp, la, lr): return dict(lp=lp, la=la, lr=lr)
P0, P1, P2, P3 = prise(DR.FUT, AB['la'], AB['lr']), prise((.40, .03, .175), (-.05, .71, .70), 110), prise((.13, .03, .175), (.28, .71, .65), 140), prise((.24, .03, .20), (-.05, .71, .70), 112)
GESTES['recharge'] = (AB, 1.25, [                                                  # la prise de la main gauche ne change que main ouverte (g = 0)
    (0, {}),                                                                       # le corps plonge sur la corde, puis s'assoit en arriere pour la tirer ; il tourne la hanche vers la main, puis appuie sur les carreaux
    (.12, dict(P0, g=.0, ml=(.15, -.55, 1.04), ld=(-.35, -.8, -.2), lpn=(-.2, -.2, -1), dl=(20, 25, 5))),
    (.125, dict(P1, g=0)),
    (.20, dict(a=(-.260, -.200, 1.02), av=(.34, -1, -.42), ht=(-.1, 0, 1), h=(-20, 18, 0), c=(-12, 31, 4), t=(8, 30, 0), b=(.0, -.08, -.185), el=(-2, 26), er=(2, 4), cd=(-.8, .7, -.3), cg=(.9, .1, -.5), pd=(-.19, .25, -48, 14, 0))),
    (.27, dict(P1, g=1, dl=(74, 66, 34))),
    (.34, dict(P1, a=(-.255, -.225, 1.015), h=(-16, 21, 0), c=(-12, 35, 5), t=(4, 30, 0), b=(.005, -.115, -.200), cg=(.9, .3, -.3), pd=(-.19, .25, -46, 20, 0))),
    (.43, dict(lp=(.36, .03, .175), h=(-26, 10, 0), b=(-.02, .0, -.175), pd=(-.19, .25, -54, 4, 0))),
    (.62, dict(P2, a=(-.275, -.055, 1.120), av=(.30, -1, -.20), h=(-50, 0, 0), c=(-62, -10, -6), t=(2, 16, -4), b=(-.05, .150, -.160), el=(12, -22), er=(4, 6), cg=(.9, .8, .1), pd=(-.19, .25, -58, 0, 0))),
    (.68, dict(P2, g=1, dl=(74, 66, 34), a=(-.270, -.080, 1.080), c=(-54, 2, -5), b=(-.045, .130, -.195))),
    (.77, dict(P2, g=0)), (.775, dict(P3, g=0)),
    (.80, dict(ml=(.29, .02, 1.00), ld=(.08, .0, -1), lpn=(-1, -.2, 0), dl=(35, 45, 8), c=(-26, 15, 7), h=(-28, 7, 3), t=(18, 27, 0), b=(.01, .04, -.145), el=(-4, -6), cg=(.8, 1, 0))),
    (.86, dict(ml=(.285, .03, .99), t=(18, 28, 0), g=0)),
    (.96, dict(P3, g=1, dl=(55, 60, 24), c=(-24, 24, 1), h=(-32, 11, 0), b=(.0, -.02, -.170), t=(4, 24, 0), el=(4, 16), av=(.24, -1, -.28), a=(-.245, -.205, 1.05), cg=(.8, .1, -.8), pd=(-.19, .25, -54, 7, 0))),
    (1.02, dict(g=1, lp=(.20, .03, .19), la=P3['la'], lr=P3['lr'], dl=(55, 60, 24))),
    (1.12, dict(prise((.20, .03, .19), P3['la'], P3['lr']), g=0, ml=(.07, -.38, 1.06), ld=(-.5, -.6, .5), lpn=(0, 0, 1), dl=(30, 35, 5), c=(-42, 9, -3), h=(-40, 5, 0), b=(-.03, .09, -.135), t=(-2, 12, -4), pd=(-.19, .25, -54, 0, 0))),
    (1.125, dict(P0, g=0)),
    (1.25, AB)])
# ---------------------------------------------------------------- arc : epaule droite vers la cible (l'arc est dans la main droite), corde tiree par la gauche
# au repos l'arc est couche devant les hanches, corde vers le ventre, branche haute vers sa gauche (main droite en pronation) ; il se redresse avec le buste a l'encochage
AR = D(REPOS, dict(b=(0, .02, -.10), h=(34, 4, 0), c=(12, 5, 0), t=(3, 8, 0), el=(4, 24), er=(-4, 20), pd=(-.06, -.36, 4, 0, 0), pg=(.13, .27, 62, 0, 0),
    a=(-.01, -.480, 1.09), av=(0, -1, -.20), ht=(1, 0, -.08), cd=(-1, .5, -.6), cg=(1, .5, -.1), g=1, lp=(-.225, 0, -.02), la=(.30, 0, .95), lr=182, dr=(62, 85, 22), dl=(58, 60, 20)))
def corde_droite(f):
    """La main gauche suit exactement la corde du jeu (droite en fonction de la charge)."""
    def g(t):
        k = f(t)
        if t <= .8001: u = min(1, t / .10); k['lp'] = (-.225 - (DR.corde(t) if t >= .10 else DR.TIRE * DR.ENCOCHE * u), 0, -.02)
        return k
    return g
GESTES['arc'] = (AR, 1.15, [
    (0, {}),
    (.05, dict(h=(42, 5, 0), b=(0, .0, -.11), a=(-.02, -.50, 1.24), av=(.02, -1, -.06), ht=(.70, 0, .72))),
    (.10, dict(la=(.0, -.50, .86), lr=138, a=(.035, -.53, 1.41), av=(.02, -1, .05), ht=(-.14, 0, 1), c=(34, 4, 0), t=(3, 4, 0), el=(8, 24), er=(2, 10), cd=(-1, .1, -.5), cg=(1, .5, .1))),
    (.42, dict(la=(.10, -.48, .87), lr=150, a=(.050, -.60, 1.425), av=(0, -1, .02), c=(58, -1, 2), h=(55, 0, 1), b=(0, .03, -.105), el=(8, 0), cg=(.9, .9, .25))),
    (.80, dict(la=(.13, -.48, .87), lr=165, a=(.065, -.665, 1.43), av=(0, -1, 0), ht=(-.10, 0, 1), c=(76, -5, 5), h=(62, -2, 3), b=(.0, .06, -.10), t=(4, 4, 3), el=(6, -24), er=(-2, 12), cd=(-1, .1, -.4), cg=(.5, 1, .28), g=1, ml=(.09, .10, 1.43), ld=(-.1, -1, 0), lpn=(-1, 0, 0), dl=(58, 60, 20))),
    (.8167, dict(g=0, dl=(30, 35, 5))),
    (.8667, dict(a=(.070, -.675, 1.425), av=(.03, -1, -.10), c=(86, -8, 7), h=(65, -3, 3), ml=(.24, .38, 1.46), ld=(-.35, -.5, .75), lpn=(-.8, -.4, 0), dl=(12, 16, 0), el=(6, -34), cg=(.9, .8, -.2), b=(0, .045, -.105))),
    (.95, dict(la=(.13, -.48, .87), lr=165, ht=(-.10, 0, 1), ml=(.30, .40, 1.41), ld=(.1, -.3, .9), dl=(18, 24, 4), a=(.05, -.655, 1.38), av=(.05, -1, -.16), c=(83, -6, 6), g=0)),
    (1.0, dict(la=AR['la'], lr=AR['lr'], g=0)),
    (1.05, dict(a=(.0, -.54, 1.27), av=(.02, -1, -.18), ht=(.74, 0, .68), ml=(.27, -.08, 1.26), ld=(-.3, -.9, .1), lpn=(-.8, .1, -.6), g=0)),
    (1.15, AR)])
def bras_course(ampl, dl=(50, 70, 20)):
    """Bras libre de la course d'origine, reporte sur le nouveau buste."""
    def f(k, S, ph, c):
        T = mat(rz(k['c'][0]) @ rx(k['c'][1]) @ ry(k['c'][2]) @ R3['Chest'], S['Chest'].translation) @ S['Chest'].inverted(); m = T @ S['Hand.L']; y = m.to_3x3().normalized()
        k['ml'] = tuple(m.translation); k['ld'] = tuple(y @ Vector((0, 1, 0))); k['lpn'] = tuple(y @ PAUME['.L']); a, b = T @ S['UpperArm.L'].translation, T @ S['LowerArm.L'].translation; k['cg'] = tuple(b - (a + m.translation) / 2); k['g'] = 0; k['dl'] = dl
    return f
CA = D(AR, dict(c=(8, 17, 0), t=(0, 8, 0), el=(4, 30), a=(-.01, -.53, 1.10), av=(0, -1, -.16), ht=(1, 0, -.04)))
# ---------------------------------------------------------------- disque : pied gauche devant, corps de profil, enroule vers la droite ; lancer de discobole
SPHERE = [Vector((cos(i * 2.39996) * math.sqrt(1 - z * z), sin(i * 2.39996) * math.sqrt(1 - z * z), z)) for i, z in ((i, 1 - (2 * i + 1) / 90) for i in range(90))]
def accorde(P, arme, cles):
    """Choisit l'orientation de l'arme la ou elle est libre, pour que le poignet reste credible. ht='auto' : l'axe `av` est tenu, on cherche
    le tour ; av='auto' : main vide ou presque, tout est libre. pouce : cote ou l'on voudrait le pouce. plat : envie d'avoir le disque a plat (visible de haut)."""
    if not any(m in ' '.join(sys.argv) for m in ('disque', 'rattrape')): return [(t, {**k, 'av': (0, -1, 0), 'ht': (0, 0, 1)}) for t, k in cles]
    f = canaux([(t, {n: v for n, v in k.items() if n not in ('av', 'ht', 'plat', 'ecart', 'pouce')}) for t, k in cles], {n: v for n, v in P.items() if n not in ('av', 'ht')} | {'av': (0, -1, 0), 'ht': (0, 0, 1)}); av_ = None; R = []
    for t, k in cles:
        k = dict(k); p, e, z0 = k.pop('plat', 25), k.pop('ecart', 0), k.pop('pouce', None)
        if 'auto' in (k.get('av'), k.get('ht')):
            x = f(t); best = None; dirs = SPHERE if k.get('av') == 'auto' else [Vector(k['av']).normalized()] + ([v for v in SPHERE if v.angle(Vector(k['av'])) < radians(e)] if e else [])
            for d in dirs:
                o = d.orthogonal()
                for j in range(24):
                    q = base(d, Quaternion(d, 2 * pi * j / 24) @ o).to_quaternion(); i = pose({**x, 'q': q}, arme)[1]; c = max(0, i['poignet.R'] - 25) + .5 * max(0, abs(i['vrille.R']) - 30) + (max(0, abs(i['vrille.R']) - 110)) * 3 + p * (1 - abs((q @ Vector((0, 1, 0))).z)) + (.25 * degrees(av_.rotation_difference(q).angle) if av_ else 0) + (.3 * degrees((q @ Vector((0, 0, 1))).angle(Vector(z0))) if z0 else 0) + (.5 * degrees(d.angle(Vector(k['av']))) if e else 0)
                    if best is None or c < best[0]: best = (c, q, i)
            q = best[1]; k['av'], k['ht'] = tuple(q @ Vector((1, 0, 0))), tuple(q @ Vector((0, 0, 1))); print('POSE accord', t, 'poignet', round(best[2]['poignet.R']), 'vrille', round(best[2]['vrille.R']), 'av', [round(v, 2) for v in k['av']], 'ht', [round(v, 2) for v in k['ht']])
        if 'av' in k: av_ = base(k['av'], k['ht']).to_quaternion()
        R.append((t, k))
    return R
DI = D(REPOS, dict(b=(-.01, .08, -.175), h=(-44, 9, 0), c=(-46, 21, 4), t=(-10, 7, 0), el=(2, 4), er=(-2, -8), pg=(.10, -.36, 6, 0, 0), pd=(-.15, .27, -60, 3, 0),
    a=(-.465, .275, 1.05), av=(-.965, -.209, -.162), ht=(.204, -.978, .044), cd=(.57, .64, -.79), cg=(.8, .3, -.7), g=0, ml=(.17, -.37, 1.12), ld=(-.55, -.75, .30), lpn=(-.3, .3, -.9), dl=(38, 48, 10)))
GESTES['disque'] = (DI, .45, accorde(DI, 'disque', [                                  # le bassin repart vers la cible pendant que le buste finit de s'enrouler ; bras gauche en contrepoids
    (0, dict(av=DI['av'], ht=DI['ht'])),
    (.0333, dict(h=(-54, 7, 0), b=(-.02, .145, -.185))),
    (.05, dict(c=(-96, 17, 4), a=(-.50, .47, 1.19), av=(-.70, .70, -.02), ht='auto', plat=50, ecart=25, pouce=(-.45, -.45, .75), er=(4, -20), cd=(-.6, .3, -1), ml=(.05, -.42, 1.26), ld=(-.35, -.9, .2), pd=(-.15, .27, -54, 6, 0))),
    (.0833, dict(h=(8, 8, 0), c=(-40, 16, -3), a=(-.70, .06, 1.25), av=(-1, .05, 0), ht='auto', plat=90, ecart=30, pouce=(.1, -.9, .4), ml=(.34, -.32, 1.24), ld=(-.15, -.9, .0), lpn=(-.8, 0, -.6), cg=(.7, .7, -.2))),
    (.1167, dict(h=(30, 8, 0), b=(.02, -.13, -.150), c=(26, 16, -6), t=(-2, 8, 0), a=(-.27, -.71, 1.32), av=(-.30, -1, .04), ht='auto', plat=130, ecart=25, er=(8, 22), dr=(56, 78, 20), cd=(-1, .1, -.5), ml=(.38, .02, 1.17), ld=(-.15, -.9, -.15), lpn=(-1, 0, -.2), cg=(.6, 1, .2), dl=(62, 80, 22), pd=(-.15, .27, -30, 34, 0))),
    (.15, dict(dr=(14, 20, 0))),
    (.20, dict(h=(46, 10, 0), b=(.03, -.19, -.175), c=(68, 21, 0), a=(.23, -.62, 1.20), av='auto', ml=(.40, .18, 1.15), ld=(-.2, -.6, -.7), pd=(-.15, .27, -10, 54, 0), t=(4, 9, 0))),
    (.27, dict(h=(52, 10, 0), c=(86, 25, 4), a=(.36, -.52, 1.08), cd=(-1, -.1, -.1), av='auto', pd=(-.15, .27, -8, 56, 0), er=(6, 26))),
    (.36, dict(cd=(-1, .3, -.3), a=(-.18, -.48, 1.06), av='auto', dr=(35, 45, 8), pd=(-.15, .27, -36, 24, 0), h=(4, 7, 0), c=(8, 17, 2), ml=(.32, -.14, 1.14), ld=(-.2, -.9, .1), lpn=(-.6, 0, -.8), dl=(35, 45, 8), b=(.01, -.03, -.165))),
    (.41, dict(a=(-.43, -.08, 1.01), av='auto')),
    (.45, D(DI, dict(dr=(50, 70, 16))))]))
GESTES['rattrape'] = (DI, .40, accorde(DI, 'disque', [
    (0, dict(dr=(35, 45, 8), av=DI['av'], ht=DI['ht'])),
    (.06, dict(a=(-.54, -.04, 1.16), av='auto', h=(-20, 7, 0), b=(0, -.02, -.10))),
    (.12, dict(a=(-.28, -.555, 1.28), dr=(8, 10, 0), c=(4, 13, 0), h=(-8, 7, 0), b=(.01, -.08, -.10), t=(-2, 8, 0), er=(6, 24), cd=(-1, .2, -.5), ml=(.34, -.22, 1.20), pd=(-.15, .27, -44, 16, 0))),
    (.15, dict(a=(-.28, -.545, 1.28), av=(-.30, -1, 0), ht='auto', plat=110, ecart=25, dr=(62, 85, 22), b=(.01, -.07, -.11))),
    (.22, dict(a=(-.62, -.12, 1.17), av=(-1, -.05, -.10), ht='auto', plat=60, ecart=20, c=(-46, 13, 2), h=(-34, 6, 0), b=(-.02, .06, -.16), er=(0, 0), ml=(.24, -.40, 1.20), t=(-8, 7, 0), pd=(-.15, .27, -60, 0, 0))),
    (.30, dict(a=(-.42, .40, 1.05), av=(-.90, .35, -.15), ht='auto', plat=50, ecart=35, c=(-80, 16, 4), h=(-54, 6, 0), b=(-.02, .15, -.195), er=(-2, -16))),
    (.40, DI)]))
# course : coude rentre, disque a plat sur le cote ; tenue trouvee par recherche (poignet 27 deg au plus sur le cycle, disque a 10 cm des jambes)
CD = D(DI, dict(c=(-24, 19, 0), t=(0, 8, 0), a=(-.531, .093, 1.118), av=(-.816, -.555, -.162), ht=(.556, -.830, .044), er=(0, -6), el=(0, 0), cd=(.292, .805, -.789)))
# ---------------------------------------------------------------- course : bassin et jambes de heros-homme-course.fbx, au bit pres ; le haut du corps porte l'arme
def lit_course():
    avant = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(JEU, 'heros-homme-course.fbx')); neuf = [o for o in bpy.data.objects if o not in avant]; S = next(o for o in neuf if o.type == 'ARMATURE'); W = S.matrix_world; L = []
    sc.render.fps = 60; f0 = int(S.animation_data.action.frame_range[0]); off = {n: (lambda m: m.to_3x3().normalized().inverted() @ R3[n])(W @ S.data.bones[n].matrix_local) for n in ORDRE}
    for i in range(57):
        sc.frame_set(f0 + i); d = {}
        for n in ORDRE: m = W @ S.pose.bones[n].matrix; d[n] = mat(m.to_3x3().normalized() @ off[n], m.translation)
        L.append(d)
    for o in neuf: bpy.data.objects.remove(o)
    return L
def euler_zxy(r):
    """(lacet, penche, cote) tels que r = rz rx ry."""
    x = math.asin(max(-1, min(1, r[2][1]))); return degrees(math.atan2(-r[0][1], r[1][1])), degrees(x), degrees(math.atan2(-r[2][0], r[2][2]))
JAMBES = ('Hips',) + tuple(n + c for n in ('UpperLeg', 'LowerLeg', 'Foot', 'Toes') for c in ('.L', '.R'))
def course(P, arme, o):
    """o : lacet et penche ajoutes au buste, part du balancement gardee, retard de l'arme (images), rebond, part du roulis du buste transmise a l'arme (plat) ; `bras` anime le bras libre."""
    S = lit_course(); N = 56; E = [euler_zxy(s['Chest'].to_3x3() @ R3['Chest'].inverted()) for s in S[:N]]; my = [sum(e[j] for e in E) / N for j in range(3)]; k0 = canaux([(0, {})], P)(0); L = []
    C = []
    for i in range(N): e = E[i]; C.append((P['c'][0] + (e[0] - my[0]) * o['swing'], P['c'][1] + (e[1] - my[1]) * .8, P['c'][2] + (e[2] - my[2]) * .7))
    zs = [s['Chest'].translation for s in S[:N]]; zm = sum(zs, Vector()) / N; g = [math.exp(-(d / o.get('sigma', 2.5)) ** 2 / 2) for d in range(-7, 8)]; sg = sum(g)
    for i in range(N + 1):
        i %= N; k = dict(k0); k['c'] = C[i]; J = [((i - o['retard'] + d) % N, w / sg) for d, w in zip(range(-7, 8), g)]
        p = sum((zs[j] * w for j, w in J), Vector()) - zm; yaw = sum(C[j][0] * w for j, w in J) - P['c'][0]; pt = sum(C[j][1] * w for j, w in J) - P['c'][1]; rl = sum(C[j][2] * w for j, w in J) - P['c'][2]
        o_ = o.get('plat', 1); Q = (rz(yaw * o['suit']) @ rx(pt * o_) @ ry(rl * o_)).to_quaternion(); piv = zm; k['a'] = tuple(piv + Q @ (Vector(k['a']) - piv) + Vector((p.x, p.y, p.z * o['rebond']))); k['q'] = Q @ k['q']
        ph = 2 * pi * i / N; k['t'] = (P['t'][0] + (C[i][0] - P['c'][0]) * .15, P['t'][1] + (C[i][1] - P['c'][1]) * .3, P['t'][2])
        if 'bras' in o: o['bras'](k, S[i], ph, C[i])
        L.append(pose(k, arme, {n: S[i][n] for n in JAMBES}))
    return L
CB = D(AB, dict(c=(-24, 20, 0), t=(-2, 9, 0), a=(-.175, -.250, 1.13), av=(.33, -1, -.30), ht=(.05, 0, 1), el=(2, 26), er=(4, 2), cd=(-.9, .5, -.5)))
COURSES = {'course-arc': (CA, dict(swing=.25, suit=.75, retard=2, rebond=1.1, plat=.15)), 'course-disque': (CD, dict(swing=.32, suit=.35, retard=3, rebond=1.15, bras=bras_course(1))),
    'course-arbalete': (CB, dict(swing=.25, suit=.75, retard=2, rebond=1.15))}
def r_arc(k, s, w, m):
    k['b'] = plus(k['b'], .008 * w, .016 * w, .018 * s); k['h'] = plus(k['h'], 2 * w, 0, 1.2 * w); k['c'] = plus(k['c'], 2.5 * w, -4 * s, 1.2 * w); k['t'] = plus(k['t'], -2 * w, 1.5 * s, 0); k['el'] = plus(k['el'], 4 * s, 0); k['er'] = plus(k['er'], 4 * s, 0)
    k['a'] = plus(k['a'], .006 * w, .012 * w, .010 + .028 * (m - .5)); k['q'] = (Quaternion((0, 0, 1), radians(1.5 * w)) @ Quaternion((1, 0, 0), radians(-3.0 * (m - .5)))) @ k['q']
def r_disque(k, s, w, m):
    k['b'] = plus(k['b'], .014 * w, .024 * w, .016 * s - .012 * sin(w * pi / 2) ** 2); k['h'] = plus(k['h'], 2.5 * w, 0, 1.5 * w); k['c'] = plus(k['c'], 3.5 * w, -4 * s, 0); k['t'] = plus(k['t'], -2 * w, 1.5 * s, 0); k['el'] = plus(k['el'], 4 * s, 0); k['er'] = plus(k['er'], 4 * s, 0)
    k['a'] = plus(k['a'], .0, .020 * w, .010 + .034 * (m - .5)); k['q'] = (Quaternion((0, 0, 1), radians(4 * w)) @ Quaternion((1, 0, 0), radians(4.0 * (m - .5)))) @ k['q']; k['ml'] = plus(k['ml'], .016 * w, .014 * w, .010 + .036 * (m - .5))
GARDES = {'garde-arc': (AR, r_arc), 'garde-disque': (DI, r_disque), 'garde-arbalete': (AB, r_arbalete)}
def cherche(P, arme, cles, temps, axe):
    """Cherche, a chaque instant donne, la prise de la main gauche (axe autour de `axe`, tour) qui casse le moins le poignet."""
    f = canaux(cles, P); f = corde_droite(f) if arme == 'arc' and len(cles) > 1 else f; ax0 = Vector(axe).normalized(); u = ax0.orthogonal().normalized(); w = ax0.cross(u)
    for t in temps:
        k = f(t); R = []
        for inc in (0, 15, 30, 45):
            for tour in range(0, 360, 30 if inc else 360):
                la = Quaternion(u * cos(radians(tour)) + w * sin(radians(tour)), radians(inc)) @ ax0
                for lr in range(-180, 180, 15): i = pose({**k, 'la': tuple(la), 'lr': lr, 'g': 1}, arme)[1]; R.append((round(i['poignet.L'] + .5 * abs(i['vrille.L']) + .3 * inc), [round(x, 2) for x in la], lr, round(i['poignet.L']), round(i['vrille.L']), round(i['bras.L'], 2)))
        for r in sorted(R, key=lambda r: r[0])[:6]: print('POSE prise', t, r)
if __name__ == '__main__':
    print('PAUME', [round(x, 4) for x in PRISE['.L'].translation])
    for nom in sys.argv[sys.argv.index('--') + 1].split(','):
        if nom.startswith('?'):
            nom, t_, x_ = nom[1:].split('@'); arme = DR.ARME_DE.get(nom, nom.split('-')[-1]); P, dur, cles = GESTES[nom] if nom in GESTES else (GARDES[nom][0], 0, [(0, {})]); cherche(P, arme, cles, map(float, t_.split('/')), tuple(map(float, x_.split('/')))); continue
        arme = DR.ARME_DE.get(nom, nom.split('-')[-1])
        if nom in GARDES: P, r = GARDES[nom]; X = garde(P, arme, r); fps = 30
        elif nom in COURSES: X = course(COURSES[nom][0], arme, COURSES[nom][1]); fps = 60
        elif nom in GESTES:
            P, dur, cles = GESTES[nom]; f = canaux(cles, P); fps = 60; N = round(dur * 60); f = corde_droite(f) if nom == 'arc' else f; X = [pose(f(min(dur, i / 60)), arme) for i in range(N + 1)]
        if nom in GESTES: print('POSE torsion', nom, ', '.join(f'{t:g}f, {-euler_zxy(X[round(t * 60)][0]["Hips"].to_3x3() @ R3["Hips"].inverted())[0]:.0f}f' for t in sorted({c[0] for c in cles if 'h' in c[1]} | {0, dur})))
        bilan(nom, [x[1] for x in X]); 'detail' in sys.argv and print('POSE detail', nom, [(i, round(x[1]['poignet.R']), round(x[1]['vrille.R'])) for i, x in enumerate(X)][::2 if len(X) < 40 else 6]); cuire(nom, [x[0] for x in X], fps)
