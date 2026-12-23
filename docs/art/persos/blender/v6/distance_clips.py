"""Clips a distance : garde, course et gestes de l'arbalete, de l'arc et du disque. Ecrit les FBX dans le dossier du jeu.
blender -b --factory-startup ../heros-jeu.blend -P distance_clips.py -- garde-arbalete,course-arbalete,arbalete,recharge,..."""
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from distance_base import *
import distance_reperes as DR
def D(*l):
    r = {}
    for d in l: r.update(d)
    return r
# ---------------------------------------------------------------- arbalete : pied gauche devant, crosse a l'epaule droite, main gauche sous le fut
AB = D(REPOS, dict(b=(-.01, .02, -.12), h=(-36, 6, 0), c=(-38, 14, -2), t=(-4, 9, -5), el=(4, 16), er=(4, 4), pg=(.13, -.38, 2, 0, 0), pd=(-.19, .25, -54, 0, 0),
    a=(-.188, -.228, 1.135), av=(.12, -1, -.36), ht=(.05, 0, 1), cd=(-.75, .35, -.8), cg=(.55, .1, -1), g=1, lp=DR.FUT, la=(.79, .44, .44), lr=-112, dr=(62, 85, 22), dl=(48, 60, 14)))
GESTES = {}
GESTES['arbalete'] = (AB, .2667, [
    (0, {}),
    (.05, dict(h=(-36, 7, 0), b=(-.005, -.01, -.13))),
    (.0833, dict(a=(-.196, -.205, 1.330), av=(0, -1, 0), ht=(0, 0, 1), c=(-40, 12, -4), t=(-4, 9, -9), er=(12, 8), el=(6, 14), cd=(-1, .35, -.45), pd=(-.19, .25, -54, 4, 0))),
    (.1167, dict(a=(-.196, -.120, 1.362), av=(-.02, -1, .17), c=(-55, -1, -5), h=(-42, 0, 0), b=(-.03, .09, -.14), t=(-5, 1, -12), er=(16, -14), pd=(-.19, .25, -54, 0, 0))),
    (.16, dict(a=(-.194, -.150, 1.332), av=(0, -1, .05), c=(-45, 6, -4), b=(-.03, .085, -.15), t=(-3, 6, -10), er=(10, -4))),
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
    k['b'] = plus(k['b'], .014 * w, -.010 * w, .020 * s); k['h'] = plus(k['h'], 2 * w, 0, 1.5 * w); k['c'] = plus(k['c'], 2.5 * w, -4 * s, -1.0 * w); k['t'] = plus(k['t'], -2 * w, 1.5 * s, 0); k['el'] = plus(k['el'], 4 * s, 0); k['er'] = plus(k['er'], 4 * s, 0)
    k['a'] = plus(k['a'], .010 * w, -.006 * w, .012 + .030 * (m - .5)); k['q'] = (Quaternion((0, 0, 1), radians(2.0 * w)) @ Quaternion((1, 0, 0), radians(-3.0 * (m - .5)))) @ k['q']
# recharge : la crosse se cale contre la hanche, le nez descend ; la main gauche va chercher la corde au bout et la ramene avec tout le dos ; puis les carreaux
def prise(lp, la, lr): return dict(lp=lp, la=la, lr=lr)
P0, P1, P2, P3 = prise(DR.FUT, AB['la'], AB['lr']), prise((.40, .03, .175), (-.05, .71, .70), 110), prise((.13, .03, .175), (.28, .71, .65), 140), prise((.24, .03, .20), (-.05, .71, .70), 112)
GESTES['recharge'] = (AB, 1.25, [                                                  # la prise de la main gauche ne change que main ouverte (g = 0)
    (0, {}),
    (.12, dict(P0, g=.0, ml=(.15, -.55, 1.04), ld=(-.35, -.8, -.2), lpn=(-.2, -.2, -1), dl=(20, 25, 5))),
    (.125, dict(P1, g=0)),
    (.20, dict(a=(-.265, -.17, 1.04), av=(.34, -1, -.40), ht=(-.1, 0, 1), h=(-22, 16, 0), c=(-16, 27, 3), t=(8, 30, 0), b=(-.01, -.03, -.17), el=(-2, 24), er=(2, 4), cd=(-.8, .7, -.3), cg=(.9, .1, -.5))),
    (.27, dict(P1, g=1, dl=(74, 66, 34))),
    (.34, dict(P1, a=(-.26, -.185, 1.045), h=(-20, 18, 0), c=(-18, 30, 3), t=(4, 30, 0), b=(-.01, -.05, -.18), cg=(.9, .3, -.3), pd=(-.19, .25, -54, 8, 0))),
    (.43, dict(lp=(.36, .03, .175), h=(-26, 10, 0), b=(-.02, .02, -.17))),
    (.62, dict(P2, a=(-.262, -.13, 1.125), av=(.30, -1, -.26), h=(-44, 2, 0), c=(-50, -5, -4), t=(2, 18, -4), b=(-.03, .10, -.14), el=(12, -22), er=(4, 6), cg=(.9, .8, .1), pd=(-.19, .25, -54, 0, 0))),
    (.68, dict(P2, g=1, dl=(74, 66, 34), a=(-.262, -.135, 1.11), c=(-48, 0, -4))),
    (.77, dict(P2, g=0)), (.775, dict(P3, g=0)),
    (.80, dict(ml=(.27, -.01, .99), ld=(.05, -.1, -1), lpn=(-1, -.2, 0), dl=(35, 45, 8), c=(-30, 14, 2), h=(-36, 6, 0), t=(16, 26, 0), b=(-.01, .03, -.13), el=(0, -4), cg=(.8, 1, 0))),
    (.86, dict(ml=(.265, 0, .98), t=(16, 27, 0), g=0)),
    (.96, dict(P3, g=1, dl=(55, 60, 24), c=(-26, 18, 0), t=(4, 22, 0), el=(4, 14), av=(.24, -1, -.24), a=(-.245, -.18, 1.09), cg=(.8, .1, -.8))),
    (1.02, dict(g=1, lp=(.20, .03, .19), la=P3['la'], lr=P3['lr'], dl=(55, 60, 24))),
    (1.12, dict(prise((.20, .03, .19), P3['la'], P3['lr']), g=0, ml=(.07, -.40, 1.08), ld=(-.5, -.6, .5), lpn=(0, 0, 1), dl=(30, 35, 5), c=(-36, 14, -2), h=(-36, 6, 0), t=(-2, 12, -4))),
    (1.125, dict(P0, g=0)),
    (1.25, AB)])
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
    """o : lacet et penche ajoutes au buste, part du balancement gardee, retard de l'arme (images), rebond ; `bras` anime le bras libre."""
    S = lit_course(); N = 56; E = [euler_zxy(s['Chest'].to_3x3() @ R3['Chest'].inverted()) for s in S[:N]]; my = [sum(e[j] for e in E) / N for j in range(3)]; k0 = canaux([(0, {})], P)(0); L = []
    C = []
    for i in range(N): e = E[i]; C.append((P['c'][0] + (e[0] - my[0]) * o['swing'], P['c'][1] + (e[1] - my[1]) * .8, P['c'][2] + (e[2] - my[2]) * .7))
    zs = [s['Chest'].translation for s in S[:N]]; zm = sum(zs, Vector()) / N; g = [math.exp(-(d / o.get('sigma', 2.5)) ** 2 / 2) for d in range(-7, 8)]; sg = sum(g)
    for i in range(N + 1):
        i %= N; k = dict(k0); k['c'] = C[i]; J = [((i - o['retard'] + d) % N, w / sg) for d, w in zip(range(-7, 8), g)]
        p = sum((zs[j] * w for j, w in J), Vector()) - zm; yaw = sum(C[j][0] * w for j, w in J) - P['c'][0]; pt = sum(C[j][1] * w for j, w in J) - P['c'][1]; rl = sum(C[j][2] * w for j, w in J) - P['c'][2]
        Q = (rz(yaw * o['suit']) @ rx(pt) @ ry(rl)).to_quaternion(); piv = zm; k['a'] = tuple(piv + Q @ (Vector(k['a']) - piv) + Vector((p.x, p.y, p.z * o['rebond']))); k['q'] = Q @ k['q']
        ph = 2 * pi * i / N; k['t'] = (P['t'][0] + (C[i][0] - P['c'][0]) * .15, P['t'][1] + (C[i][1] - P['c'][1]) * .3, P['t'][2])
        if 'bras' in o: o['bras'](k, S[i], ph, C[i])
        L.append(pose(k, arme, {n: S[i][n] for n in JAMBES}))
    return L
CB = D(AB, dict(c=(-24, 20, 0), t=(-2, 9, 0), a=(-.175, -.250, 1.13), av=(.33, -1, -.30), ht=(.05, 0, 1), el=(2, 26), er=(4, 2), cd=(-.9, .5, -.5)))
COURSES = {'course-arbalete': (CB, dict(swing=.25, suit=.75, retard=2, rebond=1.15))}
GARDES = {'garde-arbalete': (AB, r_arbalete)}
def cherche(P, arme, cles, temps, axe):
    """Cherche, a chaque instant donne, la prise de la main gauche (axe autour de `axe`, tour) qui casse le moins le poignet."""
    f = canaux(cles, P); ax0 = Vector(axe).normalized(); u = ax0.orthogonal().normalized(); w = ax0.cross(u)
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
            P, dur, cles = GESTES[nom]; f = canaux(cles, P); fps = 60; N = round(dur * 60); X = [pose(f(min(dur, i / 60)), arme) for i in range(N + 1)]
        if nom in GESTES: print('POSE torsion', nom, ', '.join(f'{t:g}f, {-euler_zxy(X[round(t * 60)][0]["Hips"].to_3x3() @ R3["Hips"].inverted())[0]:.0f}f' for t in sorted({c[0] for c in cles if 'h' in c[1]} | {0, dur})))
        bilan(nom, [x[1] for x in X]); cuire(nom, [x[0] for x in X], fps)
