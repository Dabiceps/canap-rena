"""Dague v7 : chaine de cinq gestes en corps entier. blender -b --factory-startup heros-jeu.blend -P v7/dague7.py -- [apercu=dossier] [livre]
1 taille horizontale (pied droit), 2 revers remontant (pied gauche), 3 estoc (pied droit), 4 plongeon en prise inversee (pied gauche), 5 tour complet avec un bond."""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from base7 import *
G = dict(BASE, b=(.0, .05, -.26), bas=(-34, 18, 3), bu=(-42, 39, 4), te=(-6, 8, 2), ep=(2, 4, 8, 2), pg=(.13, -.44, 0, 4, 0), pd=(-.17, .34, 0, -44, 28),
         a=(-.39, -.20, .91), axe=(-.04, -1, .14), avant=(.6, -.2, -.75), cd=(-.8, 1, -.2), main=(.27, -.42, 1.03), dg=(-.25, -.75, .55), cg=(.8, .1, -.7), dl=(18, 30, 0))
G = regle('dague', G, 10)                                                       # la garde v6, inchangee
Z = dict(G, dl=(40, 58, 12)); D_, T_ = .2167, .1167
# poses d'arme, communes a deux coups. Pieds depuis le joueur.
P0 = prise('dague', Z, 30, b=(-.02, -.07, -.26), bas=(-28, 16, 4), bu=(-50, 28, 8), te=(-4, 8, 0), ep=(-14, 6, 10, 0), pg=(.20, -.36, 0, 6, 0), pd=(-.20, .22, 0, -48, 22), ar=(-.53, .04, -.12), axe=ax(-100, 8), avant=(0, 0, -1), cd=(-.6, .8, -.5), mr=(.20, -.36, -.18), dg=(-.3, -.9, .2), cg=(.8, .1, -.7))
P1 = prise('dague', Z, 30, b=(.0, -.15, -.27), bas=(20, 20, -5), bu=(42, 34, -8), te=(2, 8, 0), ep=(22, -4, -12, 2), pd=(-.22, -.46, 0, -10, 0), pg=(.25, .16, .02, 34, 48), ar=(.24, -.33, -.32), axe=ax(98, -18), avant=(0, 0, -1), cd=(-.7, -.2, -.7), mr=(.34, .20, -.22), dg=(.3, -.4, -.8), cg=(.7, .7, -.2))
P2 = prise('dague', Z, 30, b=(.0, -.16, -.25), bas=(-26, 18, 3), bu=(-46, 28, 6), te=(-2, 8, 0), ep=(-14, 2, 12, 0), pg=(.22, -.48, 0, 8, 0), pd=(-.25, .14, .02, -42, 48), ar=(-.36, .10, -.28), axe=ax(2, 4), avant=(.7, 0, -.7), cd=(-.6, 1, -.1), mr=(.18, -.38, -.16), dg=(-.3, -.9, .2), cg=(.8, .1, -.7))
P3 = prise('dague', Z, 40, b=(-.01, -.20, -.25), bas=(-10, 12, 5), bu=(-34, 22, 9), te=(0, 8, 0), ep=(-10, 22, 8, -4), pd=(-.22, -.54, 0, -14, 0), pg=(.25, .06, .02, 30, 48), ar=(-.45, -.02, .20), axe=(.45, .75, .25), avant=(-.6, .3, -.6), inv=1., cd=(-.9, .3, -.3), mr=(.20, -.38, -.14), dg=(-.2, -.9, .3), cg=(.8, .1, -.7))
P4 = prise('dague', Z, 40, b=(.02, -.22, -.29), bas=(22, 22, -5), bu=(44, 36, -10), te=(2, 8, 0), ep=(20, -8, -10, 4), pg=(.23, -.54, 0, 12, 0), pd=(-.25, .06, .02, -28, 48), ar=(.25, -.34, -.26), axe=ax(100, 0), avant=(0, 0, -1), inv=0., cd=(-.7, -.2, -.7), mr=(.36, .16, -.20), dg=(.3, -.4, -.8), cg=(.7, .7, -.2))
CG = (.7, .7, -.2)
geste('dague', 'dague-ouvre', P0, [                                             # taille horizontale, de droite a gauche ; le pied droit passe devant
    (.0167, dict(bas=(-16, 18, 3), bu=(-44, 28, 7), pg=P0['pg'], pd=(-.25, -.12, .10, -20, 16), ar=(-.52, -.12, -.12), axe=ax(-92, 6))),
    (.0333, dict(bas=(6, 20, 0), bu=(-16, 30, 2), pd=(-.24, -.52, .06, -12, -6), ar=(-.40, -.40, -.12), axe=ax(-58, 3))),
    (.05, dict(b=(0, -.16, -.29), pg=P0['pg'], bas=(18, 21, -4), bu=(14, 32, -4), te=(0, 8, 0), pd=(-.21, -.76, 0, -10, 0), ar=(-.10, -.57, -.13), axe=ax(-2, 0), ep=(18, 0, -4, 0), mr=(.36, -.02, -.18), cg=CG)),
    (.0667, dict(bas=(24, 22, -5), bu=(36, 33, -7), ar=(.16, -.52, -.13), axe=ax(52, 0))),
    (.0833, dict(b=(.01, -.18, -.30), pg=(.23, -.28, .05, 18, 50), bas=(27, 22, -6), bu=(48, 34, -9), ep=(28, -2, -14, 2), ar=(.38, -.40, -.10), axe=ax(84, 4), mr=(.33, .24, -.18))),
    (.1333, dict(b=(.01, -.18, -.29), bas=(28, 22, -6), bu=(52, 35, -10), ep=(28, -2, -14, 2), ar=(.42, -.34, -.10), axe=ax(98, 5), mr=(.32, .26, -.18), pg=(.26, -.10, .10, 26, 62), pd=(-.21, -.76, 0, -10, 0)))], D_, .3, T_, tol=60, fin=P1)
geste('dague', 'dague-a', P1, [                                                 # revers, du bas gauche au haut droit ; le pied gauche passe devant
    (.0167, dict(bas=(10, 20, -3), bu=(34, 34, -6), pd=P1['pd'], pg=(.27, -.20, .10, 22, 20), ar=(.16, -.42, -.32), axe=ax(80, -16))),
    (.0333, dict(bas=(-6, 19, 0), bu=(10, 32, -2), pg=(.26, -.58, .06, 10, -6), ar=(.05, -.50, -.22), axe=ax(44, -10))),
    (.05, dict(b=(0, -.17, -.27), bas=(-16, 18, 2), bu=(-10, 28, 2), te=(0, 7, 0), pd=P1['pd'], pg=(.22, -.78, 0, 8, 0), ar=(-.15, -.53, -.09), axe=ax(2, 4), ep=(8, 4, 4, 0), mr=(.36, -.06, -.18), cg=CG)),
    (.0667, dict(bas=(-24, 16, 4), bu=(-30, 24, 6), ar=(-.44, -.44, .06), axe=ax(-48, 20))),
    (.0833, dict(b=(-.01, -.18, -.23), pd=(-.24, -.36, .05, -26, 50), bas=(-29, 14, 5), bu=(-44, 20, 9), ep=(-6, 16, 12, -4), ar=(-.58, -.24, .16), axe=ax(-80, 32), mr=(.30, -.18, -.24))),
    (.1333, dict(b=(-.01, -.18, -.23), bas=(-30, 14, 5), bu=(-48, 19, 10), ep=(-8, 18, 12, -4), ar=(-.60, -.18, .19), axe=ax(-88, 36), mr=(.28, -.20, -.24), pd=(-.26, -.14, .10, -38, 62), pg=(.22, -.78, 0, 8, 0)))], D_, .3, T_, tol=60, fin=P2)
geste('dague', 'dague-b', P2, [                                                 # estoc court, bras droit et epaule dans la ligne ; pied droit
    (.0167, dict(bas=(-12, 19, 2), bu=(-40, 30, 5), pg=P2['pg'], pd=(-.26, -.22, .10, -24, 20), ar=(-.36, .06, -.26))),
    (.0333, dict(bas=(12, 21, -1), bu=(-6, 34, 0), pd=(-.25, -.62, .06, -12, -6), ar=(-.24, -.34, -.18), axe=ax(1, 2))),
    (.05, dict(b=(0, -.22, -.28), bas=(26, 23, -4), bu=(30, 37, -6), te=(0, 9, 0), pg=P2['pg'], pd=(-.22, -.84, 0, -14, 0), ar=(-.03, -.66, -.10), axe=ax(0, 1), ep=(28, 0, -8, 0), mr=(.38, .12, -.18), cg=CG)),
    (.0667, dict(b=(0, -.25, -.29), pg=(.23, -.44, .03, 16, 46), bas=(30, 24, -5), bu=(42, 39, -8), ar=(.0, -.71, -.09), axe=ax(0, 1), ep=(34, 0, -14, 0), mr=(.32, .30, -.14))),
    (.1167, dict(b=(0, -.26, -.29), pg=(.26, -.14, .13, 24, 66), pd=(-.22, -.84, 0, -14, 0), bas=(31, 24, -5), bu=(45, 39, -8), ar=(.0, -.71, -.09), axe=ax(0, 1), ep=(34, 0, -14, 0), mr=(.31, .32, -.14), inv=0.)),
    (.15, dict(bas=(18, 19, 0), bu=(14, 30, 1), ar=(-.24, -.52, .06), axe=(.02, -.5, .85), inv=.25)),
    (.1833, dict(inv=.85, ar=(-.42, -.20, .19), axe=(.40, .35, .85), pg=(.26, -.20, .06, 28, 54), pd=(-.22, -.84, 0, -14, 0)))], D_, .3, T_, tol=60, fin=P3)
geste('dague', 'dague-c', P3, [                                                 # prise inversee : plongeon en diagonale, du haut droit au bas gauche ; pied gauche
    (.0167, dict(bas=(0, 14, 4), bu=(-28, 20, 9), pd=P3['pd'], pg=(.27, -.26, .10, 22, 20), ar=(-.44, -.12, .22))),
    (.0333, dict(bas=(12, 18, 0), bu=(0, 27, 2), pg=(.26, -.64, .06, 14, -6), ar=(-.28, -.42, .12), axe=(.12, .92, .30))),
    (.05, dict(b=(0, -.20, -.28), bas=(22, 22, -4), bu=(24, 36, -6), te=(0, 8, 0), pd=P3['pd'], pg=(.23, -.84, 0, 12, 0), ar=(-.04, -.58, -.10), axe=(-.02, .90, .42), ep=(22, 0, -4, 0), mr=(.38, .02, -.16), cg=CG)),
    (.0667, dict(bas=(28, 25, -6), bu=(42, 38, -9), ar=(.16, -.50, -.30), axe=(-.42, .66, .62))),
    (.0833, dict(b=(.02, -.23, -.31), pd=(-.24, -.42, .04, -20, 48), bas=(31, 25, -7), bu=(54, 38, -12), ep=(28, -10, -14, 6), ar=(.25, -.36, -.38), axe=(-.70, .36, .62), mr=(.34, .24, -.10))),
    (.1167, dict(b=(.02, -.23, -.31), bas=(32, 25, -7), bu=(57, 39, -12), ep=(28, -10, -14, 6), ar=(.26, -.33, -.39), axe=(-.78, .24, .58), mr=(.32, .26, -.09), inv=1., tour=0., pd=(-.26, -.20, .11, -26, 62), pg=(.23, -.84, 0, 12, 0))),
    (.1667, dict(axe=(-.1, -.95, .1), inv=.5, ar=(.27, -.40, -.34)))], D_, .3, T_, tol=60, fin={**P4, 'tour': 0.})
# 5 : un tour complet vers la droite, lame sortie. Tout est donne depuis le corps, puis tourne avec lui.
def tourne(v, a): return tuple(rz(a) @ Vector(v))
def tour5():
    L = .8; y0, y1 = P4['bu'][0], P0['bu'][0] - 360; h0, h1 = P4['bas'][0], P0['bas'][0] - 360; n = 13; C = []
    Y = [0, .01, .022, .055, .15, .28, .42, .57, .72, .85, .94, .985, 1, 1]; Hh = [0, .02, .05, .115, .23, .36, .50, .64, .78, .89, .96, 1, 1, 1]
    haut = [0, 0, .01, .05, .10, .13, .13, .10, .05, .0, 0, 0, 0, 0]; bas_ = [-.30, -.33, -.31, -.25, -.15, -.13, -.13, -.16, -.22, -.31, -.33, -.31, -.28, -.25]
    m4, m0 = milieu(P4), milieu(P0); loc = lambda P, m, v, y: Vector(tourne(v, -y)); w = lambda i, a, b: min(1, max(0, (i - a) / (b - a)))
    r = lambda P, m, y: dict(ar=loc(P, m, Vector(P['a']) - m, y), mr=loc(P, m, Vector(P['main']) - m, y), **{c: loc(P, m, P[c], y) for c in ('axe', 'avant', 'cd', 'dg', 'cg')})
    A, O = r(P4, m4, P4['bu'][0]), r(P0, m0, P0['bu'][0])
    MI = dict(ar=Vector((-.60, -.26, -.10)), mr=Vector((.42, -.06, -.16)), axe=Vector(ax(-72, 0)), avant=None, cd=Vector((-.6, .7, -.5)), dg=Vector((.3, -.7, -.6)), cg=Vector((.8, .5, -.4)))   # bras tendu a droite du corps, l'autre plie
    for i in range(1, n):
        y = y0 + (y1 - y0) * Y[i]; h = h0 + (h1 - h0) * Hh[i]; u, v = w(i, 1, 5), w(i, 9, 13); u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); d = {}
        for c in ('ar', 'mr', 'axe', 'cd', 'dg', 'cg', 'avant'):
            q = MI[c] if MI[c] is not None else A[c].lerp(O[c], .5); x = A[c].lerp(q, u).lerp(O[c], v); d[c] = tourne(x, y)
        s = sin(pi * w(i, 1, 9)); f = i / n; X = avance(i / 60, L, T_); z = haut[i]
        d.update(b=tuple(a + (b - a) * w(i, 2, 11) for a, b in zip(P4['b'][:2], P0['b'][:2])) + (bas_[i],), bas=(h, 20 - 8 * s, 0), bu=(y, 34 - 14 * s, -6 * (1 - 2 * f)), ep=tuple(a + (b - a) * f for a, b in zip(P4['ep'], P0['ep'])))
        # la tete garde la cible, puis passe d'un coup avec le tour
        T5 = [0, 0, 0, 0, -20, -80, -170, -260, -325, -352, -360, -362, -363, -364]; d['te'] = (T5[i], 8, 0)
        # pieds : appui sur le gauche, bond, retombee sur le gauche puis le droit
        def pied(P, i0, i1, cote):
            a = P4[P]; b = P0[P]; bw = (b[0], b[1] - L)
            if i <= i0: return (a[0], a[1], 0, a[3] + (h - h0) * .55 * (cote == 'g'), a[4] + (30 * i / max(1, i0) if cote == 'g' else 0))
            if i >= i1: return (*bw, 0, b[3] - 360, b[4])
            y_ = a[1] + avance(i0 / 60, L, T_); c = Vector((0, y_ + (b[1] - y_) * w(i, i0, i1) - X, 0)); q = h; o = Vector(tourne((.17 if cote == 'g' else -.17, -.10 if cote == 'g' else .16, 0), q)); e = Vector((a[0], 0, 0)).lerp(o, min(1, w(i, i0, i0 + 2))); e = e.lerp(Vector((bw[0], bw[1] - c.y, 0)), max(0, w(i, i1 - 2, i1)))
            return (e.x, c.y + e.y, z + .05 * sin(pi * w(i, i0, i1)), h + (12 if cote == 'g' else -14), 20)
        d['pg'] = pied('pg', 3, 9, 'g'); d['pd'] = pied('pd', 1, 10, 'd'); C.append((min(i / 60, D_), d))
    return C
P0t = {**P0, **{c: (P0[c][0] - 360, *P0[c][1:]) for c in ('bas', 'bu', 'te')}, 'te': (-364, 8, 0), 'pg': (*P0['pg'][:3], P0['pg'][3] - 360, P0['pg'][4]), 'pd': (*P0['pd'][:3], P0['pd'][3] - 360, P0['pd'][4])}
geste('dague', 'dague-d', P4, tour5(), D_, .8, T_, tol=0, fin=P0t)
for nom, P in (('dague-ouvre-fin', P1), ('dague-fin-a', P2), ('dague-fin-b', P3), ('dague-c-fin', P4), ('dague-d-fin', P0)): retour('dague', nom, P, G, cles=[(.09, dict(ar=(-.40, -.18, .02), axe=(-.25, -.1, 1), inv=.5))] if nom == 'dague-fin-b' else ())
raccords([('dague-ouvre', 'dague-a'), ('dague-a', 'dague-b'), ('dague-b', 'dague-c'), ('dague-c', 'dague-d'), ('dague-d', 'dague-ouvre'), ('dague-ouvre', 'dague-ouvre-fin'), ('dague-a', 'dague-fin-a'), ('dague-b', 'dague-fin-b'), ('dague-c', 'dague-c-fin'), ('dague-d', 'dague-d-fin')]); sauts()
montre([n for n in ('dague-ouvre', 'dague-a', 'dague-b', 'dague-c', 'dague-d') if n in CLIPS] or None)
