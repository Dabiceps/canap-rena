"""Dash (elan, etirement, freinage), mort en avant, chute dans le vide."""
import os; exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'corps_commun.py'), encoding='utf8').read())
C = {}
# ---- dash : 0,15 s de deplacement (etire sur la vraie distance par HeroMotion), puis 0,21 s de freinage et de reprise
C['Dash'] = ([(0, dict(G, b=(0, .07, -.24), hx=20, sx=16, cx=10, hz=10, cz=-14, a=(-.44, .02, .98), axe=(-.25, -.60, -.10), avant=(0, -.4, -1), main=(.32, -.10, 1.02), dg=(.1, -.7, -.7), dl=(45, 60, 14), pg=(.17, -.10, 0), pd=(-.18, .30, .02), fd=25)),   # elan : ramasse
    (.034, dict(b=(0, -.16, -.32), hx=34, sx=16, cx=6, hz=4, cz=-24, tx=-14, a=(-.46, .34, 1.02), axe=(-.22, 1, .16), avant=(-.2, .1, -1), cd=(-.9, .5, .3), main=(.26, -.62, 1.02), dg=(-.1, -1, -.1), dl=(12, 16, 0), pg=(.14, -.62, .05), pd=(-.13, .66, .10), fd=52, fg=-12)),
    (.075, dict(b=(0, -.27, -.40), hx=38, sx=16, cx=4, a=(-.44, .46, 1.00), main=(.20, -.78, .98), pg=(.13, -.82, .02), pd=(-.12, .80, .13), fd=62, fg=-8)),              # etirement : une ligne, du pied a la main
    (.125, dict(b=(0, -.22, -.40), hx=32, sx=14, cx=6, a=(-.46, .38, .98), main=(.24, -.70, .96), pg=(.14, -.80, 0), fg=-16)),
    (.155, dict(b=(0, -.06, -.34), hx=10, sx=4, cx=2, hz=10, cz=-14, a=(-.50, .16, 1.02), axe=(-.45, .80, .10), main=(.38, -.44, 1.18), dg=(.3, -.8, .4), pg=(.17, -.66, 0), pd=(-.17, .52, .05), fd=40, fg=-20)),   # freinage : le buste reste derriere, le pied avant tient
    (.21, dict(b=(0, .06, -.29), hx=-4, sx=-3, cx=-2, hz=20, cz=-6, tx=8, a=(-.50, -.08, 1.12), axe=(-.45, -.40, .55), avant=(-.2, -1, 0), cd=(-.8, 1, -.1), main=(.38, -.36, 1.30), pg=(.19, -.50, 0), pd=(-.21, .32, .02), fd=20, fg=-6)),
    (.28, dict(b=(0, .03, -.16), hx=6, sx=8, cx=5, tx=0, hz=24, cz=-8, a=(-.42, -.14, 1.10), main=(.28, -.34, 1.24), pg=(.19, -.32, .03), pd=(-.215, .20, 0), fd=0, fg=0)), (.36, G)], [0, 1, 2, 4, 7, 9, 11, 13, 17, 21], False)
# ---- mort en avant (coup dans le dos) : pousse, un genou, puis le ventre au sol. Finit couche, tete tournee
C['Mort-avant'] = ([(0, G), (.07, dict(b=(0, -.08, -.10), hx=0, sx=-14, cx=-16, tx=20, hz=16, cz=-14, a=(-.54, .06, 1.34), axe=(-.7, .3, .6), avant=(-.5, -.8, 0), main=(.50, .02, 1.36), dg=(.6, -.3, .4), dl=(10, 14, 0), pg=(.17, -.30, .02))),       # le choc arrive dans le dos
    (.20, dict(b=(.01, -.20, -.34), hx=16, sx=6, cx=4, tx=4, hz=12, a=(-.50, -.24, 1.02), axe=(-.75, -.45, .20), avant=(0, -.4, -1), main=(.42, -.46, 1.02), dg=(.2, -.9, 0), pg=(.17, -.30, 0), pd=(-.18, .34, .03), fd=45)),
    (.34, dict(b=(.01, -.27, -.56), hx=40, sx=12, cx=8, tx=-8, hz=8, cz=-6, a=(-.48, -.62, .52), axe=(-.75, -.65, .02), main=(.34, -.80, .52), pg=(.16, .10, .06), pd=(-.17, .44, .05), fd=75, fg=60)),
    (.47, dict(b=(.01, -.30, -.80), hx=78, sx=6, cx=2, tx=-20, hz=4, cz=-2, a=(-.46, -.86, .10), axe=(-.70, -.72, .02), avant=(-.7, .7, 0), main=(.34, -.98, .10), dg=(.1, -1, 0), pg=(.15, .46, .05), pd=(-.16, .56, .05), fd=88, fg=86)),
    (.56, dict(b=(.01, -.30, -.775), hx=84, sx=0, cx=-2, tx=-10, ty=36, a=(-.50, -.82, .11), main=(.38, -.92, .10))),                     # rebond
    (.70, dict(b=(.01, -.30, -.83), hx=87, sx=1, cx=1, tx=-6, ty=52, a=(-.52, -.80, .06), main=(.40, -.86, .06), pg=(.16, .52, .03), pd=(-.18, .56, .03))), (1.0, dict(ty=56, b=(.01, -.30, -.835)))], [0, 4, 8, 12, 16, 20, 25, 28, 33, 42, 60], True)
# ---- chute dans le vide : le sol manque, le corps bascule en arriere, les bras battent, les jambes cherchent un appui
L = [(0, G), (.06, dict(b=(0, -.02, -.16), hx=12, sx=10, cx=6, main=(.42, -.20, 1.30), a=(-.52, -.10, 1.28), dl=(8, 10, 0), tx=12))]
for i in range(7):
    t = .16 + i * .125; s = 1 if i % 2 else -1; r = min(1, .55 + i * .15)
    L.append((t, dict(b=(.03 * s, .04, .04), hx=-14 - 5 * r, sx=-6, cx=-8, hy=7 * s, sy=-9 * s, cz=-4 + 14 * s, tx=16, hz=18 - 8 * s, dg=(.5, -.2, .8 * s + .3), dl=(6, 8, 0), cg=(.6, .8, -.6), cd=(-.6, .8, -.6),
        main=(.50, -.16 - .12 * s, 1.52 + .26 * s * r), a=(-.54, -.12 + .12 * s, 1.50 - .24 * s * r), axe=(-.75, -.2, .62 - .3 * s), avant=(-.3, -.9, 0), pg=(.17, -.30 - .20 * s * r, .22 + .12 * s), pd=(-.18, .02 + .24 * s * r, .20 - .10 * s), fg=30, fd=34)))
C['Chute'] = (L, [0, 4, 8, 14, 20, 28, 36, 44, 54], False)
lance(C)
