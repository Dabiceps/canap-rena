"""Coup recu (4 cotes, leger et lourd), parade, parade reussie, attaquant pare, lancer de sort (projete, pose au sol), victoire.
Les coups recus et le buste des sorts sont AJOUTES a la pose en jeu (HeroPose) : leur image 0 est la garde, seul l'ecart compte."""
import os; exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'corps_commun.py'), encoding='utf8').read())
def plus(p, *d): return tuple(a + b for a, b in zip(p, d))
C = {}
# ---- coup recu. p = sens de la poussee (x : vers sa gauche, y : vers son dos). Le buste part, le bassin suit, la tete et les bras trainent
def recu(p, lourd):
    x, y = p; f = 1.0 if lourd else .8; T = (0, .034, .10, .22, .36, .56) if lourd else (0, .034, .09, .18, .29, .42)
    o = 1 if y >= 0 else -1; tw = -16 * f if y > 0 else (14 * f if y < 0 else 26 * f * x)                                    # l'epaule touchee s'ouvre
    a, m = G['a'], G['main']
    choc = dict(b=(.07 * f * x, .01 + .09 * f * y, -.085 - .05 * f), hx=4 - 12 * f * y, sx=6 - 20 * f * y, cx=4 - 20 * f * y, hy=8 * f * x, sy=26 * f * x, cz=-8 + tw, hz=24 + tw * .4,
                tx=22 * f * y, nx=8 * f * y, ny=-20 * f * x, main=plus(m, .12 * f + .05 * f * x, -.02 * f, .10 * f), dg=(.3, -.7, .5), a=plus(a, -.12 * f + .05 * f * x, .02 * f, .12 * f))
    fond = dict(b=(.15 * f * x, .01 + .17 * f * y, -.085 - .13 * f), hx=4 - 6 * f * y, sx=6 - 14 * f * y, cx=4 - 10 * f * y, hy=10 * f * x, sy=30 * f * x, cz=-8 + tw * 1.2, hz=24 + tw * .6,
                tx=-16 * f * y, nx=-8 * f * y, ny=16 * f * x, main=plus(m, .20 * f + .08 * f * x, .16 * f * y, .02), a=plus(a, -.16 * f + .06 * f * x, .14 * f * y, .02))
    if lourd: plie = dict(b=(.12 * x, .01 + .15 * y, -.085 - .20), hx=16, sx=18, cx=14, hy=5 * x, sy=12 * x, cz=-8 + tw * .4, hz=24 + tw * .3, tx=14, nx=6, ny=6 * x, main=plus(m, .06, .08 if y >= 0 else -.14, -.22 if y >= 0 else -.12), dg=(-.2, -.7, -.5) if y >= 0 else (0, -.8, 0), cg=(1, .3, -.5), a=plus(a, -.05, .06 if y >= 0 else -.18, -.10 if y >= 0 else -.02))
    else: plie = dict(fond, sx=6 + 4, cx=4 + 3, hx=6, sy=10 * f * x, hy=4 * f * x, tx=4, nx=0, ny=0, b=(.08 * f * x, .01 + .09 * f * y, -.085 - .08 * f), main=plus(m, .05, .03, -.05), a=plus(a, -.03, .03, -.03))
    leve = dict(plie, b=(.04 * x * f, .01 + .05 * f * y, -.085 - .06 * f), hx=8, sx=9, cx=7, sy=3 * x, hy=0, tx=3, nx=0, ny=0, cz=-8, hz=24, main=plus(m, .02, .02, -.06), a=plus(a, -.02, .01, -.03))
    for k in (choc, fond, plie, leve):                                                                                       # l'arme part avec le buste, le poignet ne se casse pas
        e = lambda *n: radians(sum(k[i] - G[i] for i in n) * .6); r = Matrix.Rotation(e('hz', 'cz') * .4, 3, 'Z') @ Matrix.Rotation(e('hy', 'sy'), 3, 'Y') @ Matrix.Rotation(e('hx', 'sx', 'cx'), 3, 'X')
        k['axe'], k['avant'] = tuple(r @ Vector(G['axe'])), tuple(r @ Vector(G['avant']))
    return ([(0, G), (T[1], choc), (T[2], fond), (T[3], plie), (T[4], leve), (T[5], G)], [0, 2, 4, 6, 10, 14, 20, 30], False)
for l, pre in ((False, 'Touche'), (True, 'Touche-lourd')):
    for n, p in (('avant', (0, 1)), ('arriere', (0, -1)), ('droite', (1, 0)), ('gauche', (-1, 0))): C[f'{pre}-{n}'] = recu(p, l)   # du cote d'ou vient le coup
# ---- parade : l'arme en travers devant le visage en 3 images, tenue 0,2 s, puis la garde s'ouvre 0,25 s si rien n'est venu
HAUT = dict(a=(-.26, -.50, 1.36), axe=(.80, -.12, .58), avant=(-.2, -1, 0), cd=(-1, .1, -.5), main=(.20, -.47, 1.50), dg=(-.15, -.35, 1), dl=(8, 10, 0), cg=(1, .1, -.7),
            b=(0, .05, -.20), hz=14, hx=6, sx=5, cx=2, cz=-10, tx=6, pg=(.20, -.34, 0), pd=(-.23, .26, 0))
C['Parade'] = ([(0, G), (.05, HAUT), (.085, dict(b=(0, .07, -.215), a=(-.25, -.47, 1.37))), (.20, dict(b=(0, .06, -.21), a=(-.26, -.48, 1.36))),
    (.27, dict(a=(-.50, -.30, 1.16), axe=(-.55, -.75, .15), avant=(.3, -.6, -.5), main=(.38, -.24, 1.16), dg=(.35, -.9, .3), dl=(25, 35, 5), cz=-30, hz=6, b=(0, -.01, -.13), hx=8, sx=12, cx=8, tx=0)),
    (.35, dict(a=(-.50, -.22, 1.08), axe=(-.35, -.85, .10), main=(.36, -.22, 1.12))), (.45, G)], [0, 2, 3, 6, 12, 15, 18, 22, 27], False)
# ---- parade reussie : le choc rentre dans les bras, puis il repousse
C['Contre'] = ([(0, HAUT), (.034, dict(a=(-.22, -.36, 1.40), b=(0, .12, -.25), sx=-4, cx=-6, main=(.18, -.34, 1.48))), (.10, dict(a=(-.24, -.66, 1.42), axe=(.88, -.25, .38), b=(0, -.10, -.17), hx=10, sx=12, cx=10, hz=20, cz=2, main=(.20, -.62, 1.46), pg=(.20, -.42, 0))),
    (.17, dict(a=(-.25, -.64, 1.38), b=(0, -.09, -.16))), (.34, G)], [0, 1, 2, 4, 6, 8, 12, 16, 20], False)
# ---- attaquant pare : l'arme repart en arriere avec le bras, le corps bascule, un pas pour se rattraper
C['Paree'] = ([(0, dict(G, a=(-.12, -.60, 1.30), axe=(.2, -1, .2), avant=(1, .2, 0), hz=30, cz=14, b=(.01, -.08, -.14), hx=8, sx=8)),
    (.05, dict(a=(-.42, -.22, 1.66), axe=(-.55, .25, .85), avant=(-.4, -.9, 0), cd=(-1, .3, -.3), hz=4, cz=-28, hx=-8, sx=-14, cx=-10, sy=-10, b=(-.03, .10, -.12), tx=14, main=(.40, -.40, 1.40), dg=(.3, -.8, .4))),
    (.13, dict(a=(-.56, .10, 1.62), axe=(-.60, .70, .40), avant=(-.7, -.6, .2), hz=-10, cz=-42, hx=-10, sx=-16, cx=-12, sy=-16, b=(-.05, .20, -.16), tx=8, ny=8, main=(.44, -.30, 1.42), dg=(.4, -.7, .5), dl=(8, 10, 0), pg=(.20, -.20, .10), fg=-18)),
    (.22, dict(a=(-.58, .10, 1.36), axe=(-.70, .65, .05), hz=-4, cz=-36, hx=2, sx=0, cx=0, sy=-10, b=(-.03, .19, -.21), pg=(.24, -.02, .02), fg=0, main=(.46, -.12, 1.24))),
    (.36, dict(a=(-.52, -.05, 1.12), axe=(-.45, -.60, .10), avant=(-.2, -.6, -.5), hz=12, cz=-20, hx=12, sx=12, cx=8, sy=-2, b=(0, .10, -.18), tx=0, ny=0, main=(.34, -.24, 1.14), dl=(25, 40, 6), pg=(.20, -.12, .03))),
    (.52, G)], [0, 2, 3, 5, 8, 11, 14, 20, 26, 31], False)
# ---- sorts. L'image 0 : bras deja lance (couche du bras gauche), buste encore en garde (il est ajoute)
C['Sort'] = ([(0, dict(G, main=(.16, -.60, 1.42), dg=(-.1, -1, .5), dl=(6, 8, 0), cg=(1, .1, -.6))),
    (.04, dict(main=(.12, -.74, 1.44), dg=(-.1, -.8, .7), hz=4, cz=-34, hx=9, sx=11, cx=10, b=(.02, -.11, -.13), a=(-.46, .02, 1.12), tx=-2)),
    (.09, dict(main=(.12, -.73, 1.46), b=(.02, -.12, -.135), cz=-37)),
    (.17, dict(main=(.18, -.56, 1.54), dg=(0, -.5, 1), hz=14, cz=-20, hx=0, sx=-2, cx=-3, b=(.01, .04, -.10), a=(-.42, -.10, 1.12))),        # le recul
    (.28, dict(main=(.23, -.42, 1.36), dl=(20, 30, 5), hz=21, cz=-11, hx=3, sx=5, cx=3)), (.40, G)], [0, 2, 3, 5, 8, 10, 14, 18, 24], False)
C['Sort-sol'] = ([(0, dict(G, main=(.18, -.50, .95), dg=(0, -.7, -.7), dl=(6, 8, 0), cg=(1, .3, -.1))),
    (.06, dict(main=(.12, -.58, .44), dg=(0, -.95, -.25), hz=2, cz=-26, hx=24, sx=22, cx=16, sy=8, b=(.02, -.10, -.36), a=(-.50, .10, 1.16), tx=-14, pg=(.20, -.36, 0), pd=(-.22, .30, .04), fd=30)),
    (.13, dict(main=(.12, -.60, .40), b=(.02, -.11, -.385), hx=26)),
    (.20, dict(main=(.14, -.58, .56), dg=(0, -.8, .5), b=(.02, -.07, -.32), hx=19, sx=17, cx=12, tx=-10)),                                         # la paume releve ce qui sort du sol
    (.30, dict(main=(.21, -.42, 1.02), dl=(20, 30, 5), hz=16, cz=-14, hx=9, sx=10, cx=7, b=(.01, -.02, -.17), a=(-.42, -.06, 1.10), pd=(-.215, .19, .02), fd=0)), (.40, G)], [0, 2, 4, 6, 8, 12, 15, 18, 24], False)
# ---- victoire : il ramasse le poids, puis l'arme au ciel ; de 1,0 a 1,6 il respire (repris en boucle, aller et retour)
CIEL = dict(a=(-.38, -.10, 1.93), axe=(-.22, -.04, .97), avant=(0, -1, -.2), cd=(-1, .4, 0), main=(.37, -.02, 1.02), dg=(-.5, -.5, -.6), dl=(62, 80, 20), cg=(1, .7, .1), b=(.03, -.02, -.035), hz=4, hx=-3, sx=-6, cx=-10, sy=4, cz=2, tx=-10, ty=-4,
            pg=(.20, -.12, 0), pd=(-.22, .10, 0), lg=20, ld=-26)
C['Victoire'] = ([(0, G), (.22, dict(a=(-.42, -.02, .92), axe=(-.35, -.75, -.35), avant=(0, -.5, -1), b=(0, .02, -.19), hx=14, sx=14, cx=10, cz=-20, tx=6, main=(.32, -.30, 1.05), dl=(50, 65, 15))),
    (.31, dict(a=(-.46, -.34, 1.42), axe=(-.35, -.70, .60), avant=(0, -.7, -.7), cd=(-1, .2, -.3), b=(.01, 0, -.12), hx=6, sx=5, cx=2, cz=-10)),
    (.40, dict(CIEL, a=(-.38, -.12, 1.99), b=(.03, -.04, -.005), cx=-14, sx=-8)), (.55, dict(CIEL, a=(-.38, -.09, 1.90), b=(.03, -.01, -.055))), (.80, CIEL), (1.0, CIEL),
    (1.6, dict(CIEL, a=(-.38, -.08, 1.915), b=(.035, -.015, -.045), cx=-7, sx=-5, tx=-7, main=(.365, -.03, 1.00)))], [0, 8, 13, 20, 24, 33, 48, 70, 96], False)
lance(C)
