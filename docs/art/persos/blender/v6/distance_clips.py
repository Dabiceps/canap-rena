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
def fixe(P, arme):
    """Remplace ar et mr (mains depuis l'epaule) par leurs positions."""
    return depuis_epaule({'a': REPOS['a'], 'ml': REPOS['ml'], **{n: v for n, v in P.items() if n not in ('ar', 'mr')}}, arme, [(0, P)])[0][1]
AB = fixe(D(REPOS, dict(b=(-.03, .075, -.215), h=(-36, 13, 0), c=incl(-40, 21, 5), t=(-4, 9, -6), el=(4, 16), er=(4, 4), pg=(.13, -.38, 2, 0, 0), pd=(-.19, .28, -54, 5, 0),
    ar=(.11, -.80, -.55, .45), av=(.12, -1, -.36), ht=(.05, 0, 1), cd=(-.75, .35, -.8), cg=(.55, .1, -1), g=1, lp=DR.FUT, la=(.79, .44, .44), lr=-112, dr=(62, 85, 22), dl=(48, 60, 14))), 'arbalete')
GESTES = {}
# tir : tout le corps s'engage sur l'arme, joue sur le fut ; le choc repousse l'arme et l'epaule, puis le buste passe derriere le bassin, la jambe arriere s'ecrase ; il repasse devant avant de se reposer
GESTES['arbalete'] = (AB, .2667, depuis_epaule(AB, 'arbalete', [
    (0, {}),
    (.0667, dict(b=(.01, -.125, -.225), h=incl(-30, 18, 0), pd=(-.19, .28, -46, 28, 0))),
    (.0833, dict(ar=(.10, -.94, -.26, .37), av=(0, -1, 0), ht=(0, 0, 1), c=incl(-30, 29, 0), t=(-4, 7, 4), er=(14, 10), el=(6, 14), cd=(-1, .35, -.45))),
    (.1167, dict(ar=(-.40, -.90, -.02, .45), av=(-.03, -1, .30), c=incl(-68, -6, 6), h=(-42, 2, 0), b=(-.02, .06, -.165), t=(-6, 0, -4), er=(20, -22), pd=(-.19, .28, -58, 0, 0))),
    (.15, dict(ar=(-.36, -.93, .04, .50), av=(-.01, -1, .22), c=incl(-70, -21, 9), h=incl(-54, -9, 2), b=(-.07, .235, -.205), t=(-4, 3, -9), er=(12, -14))),
    (.2167, dict(ar=(.12, -.82, -.52, .43), av=AB['av'], c=incl(-36, 27, 3), h=(-34, 16, 0), b=(-.01, -.01, -.240), pd=(-.19, .28, -50, 14, 0), t=(-4, 9, -7), er=(4, 8))),
    (.2667, AB)]))
def garde(P, arme, resp, N=60):
    """Souffle et poids : resp(k, s, w, m) modifie la pose ; s = inspiration 0-1, w = balancement -1 a 1, m = mains, en retard."""
    L = []
    k0 = canaux([(0, {})], P)(0)
    for f in range(N + 1):
        a = 2 * pi * f / N; k = dict(k0); s = .5 - .5 * cos(a - .0); w = sin(a); m = .5 - .5 * cos(a - .6); resp(k, s, w, m); L.append(pose(k, arme))
    return L
def plus(v, *d): return tuple(x + y for x, y in zip(v, d))
def r_arbalete(k, s, w, m):
    """Il guette : le poids va d'un pied a l'autre, le buste plonge et se releve, le talon arriere respire."""
    k['b'] = plus(k['b'], .035 * w, -.050 * w, .018 * s - .030 * w * w); k['h'] = plus(k['h'], 4 * w, -2 * w, 3 * w); k['c'] = plus(k['c'], 7 * w, -5 * s - 5 * w, -4 * w); k['t'] = plus(k['t'], -2 * w, 1.5 * s, 1.5 * w); k['el'] = plus(k['el'], 4 * s, 0); k['er'] = plus(k['er'], 4 * s, 0); k['pd'] = plus(k['pd'], 0, 0, 0, 5 + 7 * w, 0)
    k['a'] = plus(k['a'], .030 * w, -.050 * w, .012 - .018 * w * w + .034 * (m - .5)); k['q'] = (Quaternion((0, 0, 1), radians(4.0 * w)) @ Quaternion((1, 0, 0), radians(-4.0 * (m - .5)))) @ k['q']
# recharge : la crosse se cale contre la hanche, le nez descend ; la main gauche va chercher la corde au bout et la ramene avec tout le dos ; puis les carreaux
def prise(lp, la, lr): return dict(lp=lp, la=la, lr=lr)
P0, P1, P2, P3 = prise(DR.FUT, AB['la'], AB['lr']), prise((.40, .03, .175), (-.05, .71, .70), 110), prise((.13, .03, .175), (.28, .71, .65), 140), prise((.24, .03, .20), (-.05, .71, .70), 112)
GESTES['recharge'] = (AB, 1.25, depuis_epaule(AB, 'arbalete', [                      # la prise de la main gauche ne change que main ouverte (g = 0)
    (0, {}),                                                                       # le corps plonge sur la corde, puis se jette en arriere pour la tirer, assis sur la jambe arriere ; il tourne la hanche vers la main, puis pese sur les carreaux
    (.12, dict(P0, g=.0, mr=(.02, -.76, -.65, .39), ld=(-.35, -.8, -.2), lpn=(-.2, -.2, -1), dl=(20, 25, 5))),
    (.125, dict(P1, g=0)),
    (.20, dict(ar=(.02, -.10, -1, .285), av=(.34, -1, -.36), ht=(-.1, 0, 1), h=(-18, 24, 0), c=incl(-10, 40, -4), t=(8, 32, 0), b=(.02, -.12, -.265), el=(-2, 26), er=(2, 4), cd=(-.8, .7, -.3), cg=(.9, .1, -.5), pd=(-.19, .28, -46, 26, 0))),
    (.27, dict(P1, g=1, dl=(74, 66, 34))),
    (.34, dict(P1, ar=(.02, .02, -1, .27), h=(-14, 27, 0), c=incl(-10, 46, -5), t=(4, 32, 0), b=(.02, -.155, -.285), cg=(.9, .3, -.3), pd=(-.19, .28, -44, 34, 0))),
    (.43, dict(lp=(.36, .03, .175), c=incl(-22, 27, 0), ar=(.05, -.45, -.88, .33), h=(-26, 10, 0), b=(-.02, .02, -.215), pd=(-.19, .28, -54, 6, 0))),
    (.62, dict(P2, ar=(-.26, -.89, -.34, .54), av=(.30, -1, -.12), h=incl(-52, -11, 2), c=incl(-68, -24, 10), t=(2, 12, -6), b=(-.075, .225, -.225), el=(12, -22), er=(4, 6), cg=(.9, .8, .1), pd=(-.19, .28, -58, 0, 0))),
    (.68, dict(P2, g=1, dl=(74, 66, 34), ar=(-.15, -.89, -.42, .50), c=incl(-58, -8, 6), h=incl(-46, -3, 0), b=(-.06, .19, -.255))),
    (.77, dict(P2, g=0)), (.775, dict(P3, g=0)),
    (.80, dict(ar=(-.13, -.55, -.83, .40), mr=(.23, .24, -.94, .345), ld=(.08, .0, -1), lpn=(-1, -.2, 0), dl=(35, 45, 8), c=incl(-24, 20, -11), h=(-26, 10, 4), t=(18, 28, 0), b=(.03, .04, -.190), el=(-4, -6), cg=(.8, 1, 0))),
    (.86, dict(mr=(.24, .46, -.85, .38), t=(18, 30, 0), g=0)),
    (.96, dict(P3, g=1, dl=(55, 60, 24), c=incl(-22, 34, 0), h=(-30, 17, 0), b=(.01, -.05, -.255), t=(4, 26, 0), el=(4, 16), av=(.24, -1, -.24), ar=(.11, -.55, -.83, .345), cg=(.8, .1, -.8), pd=(-.19, .28, -52, 18, 0))),
    (1.02, dict(g=1, lp=(.20, .03, .19), la=P3['la'], lr=P3['lr'], dl=(55, 60, 24))),
    (1.12, dict(prise((.20, .03, .19), P3['la'], P3['lr']), g=0, ar=(.06, -.83, -.55, .47), mr=(-.02, -.65, -.76, .41), ld=(-.5, -.6, .5), lpn=(0, 0, 1), dl=(30, 35, 5), c=incl(-46, 10, 5), h=(-40, 7, 0), b=(-.04, .11, -.185), t=(-2, 12, -4), pd=(-.19, .28, -54, 0, 0))),
    (1.125, dict(P0, g=0)),
    (1.25, AB)]))
# ---------------------------------------------------------------- arc : epaule droite vers la cible (l'arc est dans la main droite), corde tiree par la gauche
# au repos l'arc est couche devant les hanches, corde vers le ventre, branche haute vers sa gauche (main droite en pronation) ; il se redresse avec le buste a l'encochage
AR = D(REPOS, dict(b=(.01, .015, -.185), h=(34, 11, 0), c=incl(14, 19, 3), t=(3, 9, 0), el=(4, 24), er=(-4, 20), pd=(-.06, -.36, 4, 0, 0), pg=(.13, .27, 62, 5, 0),
    ar=(.38, -.74, -.54, .475), av=(0, -1, -.20), ht=(1, 0, -.08), cd=(-1, .5, -.6), cg=(1, .5, -.1), g=1, lp=(-.225, 0, -.02), la=(.30, 0, .95), lr=182, dr=(62, 85, 22), dl=(58, 60, 20)))
AR = fixe(AR, 'arc')
def corde_droite(f):
    """La main gauche suit exactement la corde du jeu (droite en fonction de la charge)."""
    def g(t):
        k = f(t)
        if t <= .8001: u = min(1, t / .10); k['lp'] = (-.225 - (DR.corde(t) if t >= .10 else DR.TIRE * DR.ENCOCHE * u), 0, -.02)
        return k
    return g
GESTES['arc'] = (AR, 1.15, [
    (0, {}),
    (.05, dict(h=(42, 7, 0), b=(0, .0, -.15), a=(-.02, -.51, 1.21), av=(.02, -1, -.06), ht=(.70, 0, .72))),
    (.10, dict(la=(.0, -.50, .86), lr=138, b=(0, .02, -.105), h=(47, 3, 0), a=(.035, -.53, 1.41), av=(.02, -1, .05), ht=(-.14, 0, 1), c=(34, 4, 0), t=(3, 4, 0), el=(8, 24), er=(2, 10), cd=(-1, .1, -.5), cg=(1, .5, .1))),
    (.42, dict(la=(.10, -.48, .87), lr=150, a=(.050, -.60, 1.425), av=(0, -1, .02), c=(58, -2, 2), h=(55, 0, 1), b=(0, .035, -.110), el=(8, 0), cg=(.9, .9, .25))),
    (.80, dict(la=(.13, -.48, .87), lr=165, a=(.065, -.655, 1.43), av=(0, -1, 0), ht=(-.10, 0, 1), c=(78, -9, 6), h=(62, -4, 4), b=(.0, .075, -.105), t=(4, 4, 3), el=(6, -24), er=(-2, 24), cd=(-1, .1, -.4), cg=(.5, 1, .28), g=1, ml=(.09, .10, 1.43), ld=(-.1, -1, 0), lpn=(-1, 0, 0), dl=(58, 60, 20))),
    (.8167, dict(g=0, dl=(30, 35, 5))),
    (.8667, dict(a=(.085, -.555, 1.46), av=(.04, -1, -.16), c=incl(92, -17, -3), h=incl(68, -8, 0), ml=(.31, .46, 1.40), ld=(-.35, -.5, .75), lpn=(-.8, -.4, 0), dl=(12, 16, 0), el=(6, -34), cg=(.9, .8, -.2), b=(0, .125, -.125), t=(4, 1, 3), pd=(-.06, -.36, 4, 0, 0))),
    (.95, dict(la=(.13, -.48, .87), lr=165, ht=(-.10, 0, 1), ml=(.30, .40, 1.41), ld=(.1, -.3, .9), dl=(18, 24, 4), a=(.05, -.64, 1.375), av=(.05, -1, -.10), c=incl(80, 4, -2), h=(60, 4, 2), b=(.0, .03, -.150), pg=(.13, .27, 58, 14, 0), g=0)),
    (1.0, dict(la=AR['la'], lr=AR['lr'], g=0, ml=(.40, .08, 1.24), ld=(.1, -.8, .4))),
    (1.05, dict(c=incl(42, 24, 2), h=(46, 15, 0), b=(.01, -.035, -.215), pg=(.13, .27, 56, 24, 0), t=(3, 8, 0), a=(.0, -.60, 1.20), av=(.02, -1, -.18), ht=(.74, 0, .68), ml=(.27, -.24, 1.15), ld=(-.3, -.9, .1), lpn=(-.8, .1, -.6), g=0)),
    (1.15, AR)])
def buste_de(k, S):
    """Place du haut du buste une fois le bassin et le buste inclines."""
    return pose({**k, 'g': 0}, 'disque', {n: S[n] for n in JAMBES})[0]['Chest'].translation
def bras_course(ampl, dl=(50, 70, 20)):
    """Bras libre de la course d'origine, reporte sur le nouveau buste."""
    def f(k, S, ph, c):
        T = mat(rz(k['c'][0]) @ rx(k['c'][1]) @ ry(k['c'][2]) @ R3['Chest'], buste_de(k, S)) @ S['Chest'].inverted(); m = T @ S['Hand.L']; y = m.to_3x3().normalized()
        k['ml'] = tuple(m.translation); k['ld'] = tuple(y @ Vector((0, 1, 0))); k['lpn'] = tuple(y @ PAUME['.L']); a, b = T @ S['UpperArm.L'].translation, T @ S['LowerArm.L'].translation; k['cg'] = tuple(b - (a + m.translation) / 2); k['g'] = 0; k['dl'] = dl
    return f
CA = D(AR, dict(c=(8, 23, 0), t=(0, 8, 0), el=(4, 30), a=(-.01, -.575, 1.095), av=(0, -1, -.16), ht=(1, 0, -.04)))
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
# garde deja chargee : le lancer n'a que 0,05 s d'elan
DI = D(REPOS, dict(b=(-.02, .115, -.255), h=(-52, 14, 0), c=incl(-62, 23, 16), t=(-8, 8, -4), el=(2, 14), er=(-8, -6), pg=(.10, -.36, 6, 0, 0), pd=(-.17, .30, -62, 8, 0),
    ar=(-.35, .62, -.72, .50), av=(-.965, -.209, -.162), ht=(.204, -.978, .044), cd=(.3, .7, -.5), cg=(.8, .3, -.7), g=0, mr=(-.10, -.80, -.34, .40), ld=(-.55, -.75, .30), lpn=(-.3, .3, -.9), dl=(38, 48, 10)))
DI = fixe(DI, 'disque')
def gd(cles): return accorde(DI, 'disque', depuis_epaule(DI, 'disque', cles))
# Muybridge 1887 : ramasse sur la jambe arriere, bras loin derriere ; une ligne du pied arriere a la tete au depart ; puis le corps passe par-dessus la jambe avant et l'autre jambe s'envole
GESTES['disque'] = (DI, .45, gd([
    (0, dict(av=DI['av'], ht=DI['ht'])),
    (.0333, dict(h=incl(-66, -10, 9), b=(-.05, .19, -.345))),                             # le bassin est au plus bas et repart avant les epaules
    (.05, dict(c=incl(-100, -30, 28), t=(-12, 10, -8), ar=(-.16, 1, -.14, .55), av=(-.30, .95, -.02), ht='auto', plat=50, ecart=30, pouce=(-.45, -.45, .75), er=(-14, -24), el=(8, 20), cd=(0, .5, -1), mr=(-.45, -.80, -.15, .42), ld=(-.35, -.9, .2), pd=(-.17, .30, -58, 2, 0))),
    (.0833, dict(h=(6, 10, 0), b=(-.01, -.03, -.235), c=incl(-44, 0, 16), t=(-6, 6, -4), ar=(-1, .45, .05, .57), av=(-1, .05, 0), ht='auto', plat=90, ecart=30, pouce=(.1, -.9, .4), mr=(.85, -.40, .0, .46), ld=(-.15, -.9, .0), lpn=(-.8, 0, -.6), cg=(.7, .7, -.2), el=(6, -4), pd=(-.17, .30, -40, 34, 0))),
    (.10, dict(ar=(-.80, -.75, .15, .53), av='auto', plat=30)),
    (.1167, dict(h=incl(36, 22, 0), b=(.03, -.25, -.115), c=incl(30, 12, -12), t=(-2, 3, 6), ar=(-.05, -1, .22, .57), av=(-.30, -1, .04), ht='auto', plat=130, ecart=25, er=(16, 22), dr=(56, 78, 20), cd=(-1, .1, -.5), mr=(.75, .45, -.35, .42), ld=(.5, -.7, -.4), lpn=(-1, 0, -.2), cg=(.6, 1, .2), dl=(62, 80, 22), pd=(-.17, .30, -22, 62, 0))),
    (.15, dict(dr=(14, 20, 0), ar=(.15, -1, .05, .55), av='auto')),
    (.20, dict(h=incl(62, 32, -4), b=(.05, -.33, -.165), c=incl(78, 30, -8), ar=(.45, -.85, -.35, .52), av='auto', mr=(.25, 1, -.10, .45), ld=(0, .6, -.7), lpn=(-1, 0, 0), dl=(30, 40, 8), pd=(-.10, .40, -10, 74, .13), t=(6, 8, 0))),
    (.27, dict(h=incl(68, 36, -4), b=(.05, -.34, -.225), c=incl(96, 41, -4), ar=(.60, -.60, -.70, .46), cd=(-1, -.1, -.1), av='auto', pd=(-.08, .42, -8, 80, .20), er=(0, 28), t=(8, 8, 0))),
    (.31, dict(mr=(.85, .10, -.55, .42), ar=(.15, -.75, -.75, .44), av='auto')),
    (.36, dict(cd=(-1, .3, -.3), h=incl(14, 20, 0), b=(.02, -.10, -.255), c=incl(16, 27, 6), t=(0, 9, 0), ar=(-.35, -.55, -.75, .42), av='auto', dr=(35, 45, 8), pd=(-.16, .31, -40, 38, .015), mr=(.10, -.70, -.60, .42), ld=(-.2, -.9, .1), lpn=(-.6, 0, -.8), dl=(35, 45, 8))),
    (.3833, dict(pd=(-.17, .30, -48, 26, 0))),
    (.41, dict(ar=(-.65, .15, -.75, .46), av='auto', h=(-26, 15, 0), b=(-.01, .05, -.265))),
    (.45, D(DI, dict(dr=(50, 70, 16))))]))
# rattrapage : la main part au-devant, le disque emporte tout le corps en arriere, la jambe arriere l'ecrase
GESTES['rattrape'] = (DI, .40, gd([
    (0, dict(dr=(35, 45, 8), av=DI['av'], ht=DI['ht'])),
    (.06, dict(ar=(-.85, -.30, -.10, .50), av='auto', h=(-18, 12, 0), b=(0, -.06, -.150))),
    (.12, dict(c=incl(12, 25, -4), h=(0, 15, 0), b=(.02, -.20, -.120), t=(-2, 8, 0), ar=(0, -1, .12, .56), dr=(8, 10, 0), er=(8, 26), cd=(-1, .2, -.5), mr=(.80, -.10, -.45, .42), ld=(.5, -.7, -.4), pd=(-.17, .30, -40, 40, 0))),
    (.15, dict(c=incl(4, 20, -2), b=(.02, -.17, -.125), ar=(-.05, -1, .10, .55), av=(-.30, -1, 0), ht='auto', plat=60, ecart=60, dr=(62, 85, 22))),
    (.185, dict(ar=(-.80, -.55, .05, .55), av=(-.85, -.5, 0), ht='auto', plat=50, ecart=60)),
    (.22, dict(ar=(-1, .25, -.05, .56), av=(-1, -.05, -.10), ht='auto', plat=60, ecart=20, c=incl(-66, -18, 12), h=incl(-46, -8, 2), b=(-.02, .13, -.150), er=(2, -6), mr=(.10, -1, .05, .45), ld=(-.4, -.85, .2), t=(-8, 4, 0), pd=(-.17, .30, -62, 0, 0))),
    (.30, dict(ar=(-.25, 1, -.40, .52), av='auto', plat=35, c=incl(-98, -8, 32), h=(-68, 6, 0), b=(-.05, .20, -.335), t=(-12, 8, -6), er=(-10, -20), mr=(-.35, -.85, -.20, .42))),
    (.40, DI)]))
# course : coude rentre, disque a plat sur le cote ; tenue trouvee par recherche (poignet 27 deg au plus sur le cycle, disque a 10 cm des jambes)
CD = D(DI, dict(c=(-24, 19, 0), t=(0, 8, 0), ml=(.17, -.37, 1.12), a=(-.531, .093, 1.118), av=(-.816, -.555, -.162), ht=(.556, -.830, .044), er=(0, -6), el=(0, 0), cd=(.292, .805, -.789)))
# ---------------------------------------------------------------- course : bassin et jambes de heros-homme-course.fbx, au bit pres ; le haut du corps porte l'arme
def lit_course():
    avant = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(JEU, 'heros-homme-course.fbx')); neuf = [o for o in bpy.data.objects if o not in avant]; S = next(o for o in neuf if o.type == 'ARMATURE'); W = S.matrix_world; L = []
    sc.render.fps = 60; f0, f1 = map(int, S.animation_data.action.frame_range); off = {n: (lambda m: m.to_3x3().normalized().inverted() @ R3[n])(W @ S.data.bones[n].matrix_local) for n in ORDRE}
    for i in range(f1 - f0 + 1):
        sc.frame_set(f0 + i); d = {}
        for n in ORDRE: m = W @ S.pose.bones[n].matrix; d[n] = mat(m.to_3x3().normalized() @ off[n], m.translation)
        L.append(d)
    for o in neuf: bpy.data.objects.remove(o)
    return L
JAMBES = ('Hips',) + tuple(n + c for n in ('UpperLeg', 'LowerLeg', 'Foot', 'Toes') for c in ('.L', '.R'))
def course(P, arme, o):
    """Bassin et buste vivent a chaque foulee, epaules contre bassin ; les pieds ne bougent pas d'un poil. o : penche = (moyenne, elan) vers la cible, plus fort juste apres
    chaque appui ; swing = lacet des epaules ; roulis ; retard de l'arme (images), rebond, part du mouvement du buste transmise a l'arme (suit, plat) ; `bras` anime le bras libre."""
    S = lit_course(); N = len(S) - 1; k0 = canaux([(0, {})], P)(0); L = []; C = []; H = []; APPUI = N / 8                   # pied gauche au sol a 0,04 du tour, corps au plus bas a 0,125 ; pied droit une demi-foulee apres
    for i in range(N):
        a = 2 * pi * (i - APPUI) / N; cc = cos(a); sw = o['swing'] * cc; cible = o['penche'][0] + o['penche'][1] * cos(2 * a); H.append((-9 * cc, 9 + 3 * cos(2 * a), 4.5 * sin(a + .5)))
        C.append(incl(P['c'][0] + sw, cible, -o['roulis'] * cos(a - .35)))
    B = [(0, -.02, -.015 - .010 * cos(4 * pi * (i - APPUI) / N)) for i in range(N)]
    f = []                                                                        # epaules sans l'arme : l'arme les suit avec un temps de retard
    for i in range(N): W = pose({**k0, 'c': C[i], 'hc': H[i], 'bc': B[i]}, arme, {n: S[i][n] for n in JAMBES})[0]; f.append(W['Chest'].translation.copy())
    zm = sum(f, Vector()) / N; g = [math.exp(-(d / o.get('sigma', 2.5)) ** 2 / 2) for d in range(-7, 8)]; sg = sum(g); cm = [sum(c[j] for c in C) / N for j in range(3)]
    for i in range(N + 1):
        i %= N; k = dict(k0); k['c'], k['hc'], k['bc'] = C[i], H[i], B[i]; J = [((i - o['retard'] + d) % N, w / sg) for d, w in zip(range(-7, 8), g)]
        p = sum((f[j] * w for j, w in J), Vector()) - zm; yaw, pt, rl = (sum(C[j][x] * w for j, w in J) - cm[x] for x in range(3))
        o_ = o.get('plat', 1); Q = (rz(yaw * o['suit']) @ rx(pt * o_) @ ry(rl * o_)).to_quaternion(); k['a'] = tuple(zm + Q @ (Vector(k['a']) - zm) + Vector((p.x, p.y, p.z * o['rebond']))); k['q'] = Q @ k['q']
        ph = 2 * pi * i / N; k['t'] = (P['t'][0] + (C[i][0] - cm[0]) * .12, P['t'][1] + (C[i][1] - cm[1]) * .4, P['t'][2] + (C[i][2] - cm[2]) * .25)
        if 'bras' in o: o['bras'](k, S[i], ph, C[i])
        L.append(pose(k, arme, {n: S[i][n] for n in JAMBES}))
    return L
CB = D(AB, dict(c=(-24, 24, 0), t=(-2, 9, 0), a=(-.175, -.290, 1.125), av=(.33, -1, -.30), ht=(.05, 0, 1), el=(2, 26), er=(4, 2), cd=(-.9, .5, -.5)))
COURSES = {'course-arc': (CA, dict(penche=(25, 5), swing=15, roulis=8, suit=.6, retard=2, rebond=1.1, plat=.15)),
    'course-disque': (CD, dict(penche=(26, 5), swing=23, roulis=9, suit=.4, retard=3, rebond=1.1, bras=bras_course(1))),
    'course-arbalete': (CB, dict(penche=(26, 5), swing=17, roulis=9, suit=.75, retard=2, rebond=1.1))}
def r_arc(k, s, w, m):
    k['b'] = plus(k['b'], .030 * w, -.045 * w, .018 * s - .028 * w * w); k['h'] = plus(k['h'], 4 * w, -2 * w, 3 * w); k['c'] = plus(k['c'], 3 * w, -5 * s - 5 * w, -4 * w); k['pg'] = plus(k['pg'], 0, 0, 0, 5 + 7 * w, 0); k['t'] = plus(k['t'], -2 * w, 1.5 * s, 0); k['el'] = plus(k['el'], 4 * s, 0); k['er'] = plus(k['er'], 4 * s, 0)
    k['a'] = plus(k['a'], .024 * w, -.045 * w, .010 - .016 * w * w + .028 * (m - .5)); k['q'] = (Quaternion((0, 0, 1), radians(2.5 * w)) @ Quaternion((1, 0, 0), radians(-3.0 * (m - .5)))) @ k['q']
def r_disque(k, s, w, m):
    """Le poids passe d'un pied a l'autre, le buste suit en se penchant de l'autre cote, le talon arriere respire."""
    k['b'] = plus(k['b'], .035 * w, .055 * w, .016 * s - .034 * w * w); k['h'] = plus(k['h'], 4 * w, 2 * w, 3 * w); k['c'] = plus(k['c'], 8 * w, -5 * s + 6 * w, -5 * w); k['t'] = plus(k['t'], -2 * w, 1.5 * s, 1.5 * w); k['el'] = plus(k['el'], 4 * s, 0); k['er'] = plus(k['er'], 4 * s, 0); k['pd'] = plus(k['pd'], 0, 0, 0, 5 - 7 * w, 0)
    k['a'] = plus(k['a'], .022 * w, .040 * w, .010 + .034 * (m - .5)); k['q'] = (Quaternion((0, 0, 1), radians(5 * w)) @ Quaternion((1, 0, 0), radians(4.0 * (m - .5)))) @ k['q']; k['ml'] = plus(k['ml'], .030 * w, .034 * w, .010 + .036 * (m - .5))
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
